using System;
using System.Collections.Generic;

namespace ShakeCursor
{
    public struct ShakeResult
    {
        public bool Triggered;
        public bool Sustained;
        public double Intensity;
    }

    public class ShakeDetector
    {
        private struct Segment
        {
            public double StartX;
            public double StartY;
            public double EndX;
            public double EndY;
            public double Length;
            public double Ux;
            public double Uy;
            public long TimestampMs;
        }

        private const long WindowMs = 400;
        private const long IdleGapResetMs = 500;
        private const double MinMicroStepPx = 4.0;
        private const double MinSegmentPx = 18.0;
        private const double ReversalCosThreshold = -0.35;
        private const int MinReversals = 3;
        private const double MinPathToDisplacementRatio = 2.2;
        private const long SustainRecentMs = 150;
        private const double SustainPathPx = 80.0;
        private const long SustainReversalWindowMs = 250;

        private readonly List<Segment> _segments = new List<Segment>(32);
        private bool _hasAnchor;
        private double _anchorX;
        private double _anchorY;
        private long _lastTimestampMs;

        public void Reset()
        {
            _segments.Clear();
            _hasAnchor = false;
            _anchorX = 0.0;
            _anchorY = 0.0;
            _lastTimestampMs = 0;
        }

        public static double GetMinPathThreshold(int sensitivity)
        {
            if (sensitivity < 1)
            {
                sensitivity = 1;
            }
            else if (sensitivity > 10)
            {
                sensitivity = 10;
            }

            if (sensitivity <= 5)
            {
                // 1 -> 850, 5 -> 450
                return 850.0 - (sensitivity - 1) * 100.0;
            }

            // 5 -> 450, 10 -> 220
            double t = (sensitivity - 5) / 5.0;
            return 450.0 - t * 230.0;
        }

        public ShakeResult Feed(double screenX, double screenY, double dpiScale, long timestampMs, int sensitivity, bool isCurrentlyActive)
        {
            ShakeResult result = new ShakeResult();
            double safeScale = dpiScale > 0.0 ? dpiScale : 1.0;
            double x = screenX / safeScale;
            double y = screenY / safeScale;

            if (!_hasAnchor || timestampMs < _lastTimestampMs || (timestampMs - _lastTimestampMs) > IdleGapResetMs)
            {
                _segments.Clear();
                _anchorX = x;
                _anchorY = y;
                _hasAnchor = true;
                _lastTimestampMs = timestampMs;
                return result;
            }

            _lastTimestampMs = timestampMs;
            PruneOldSegments(timestampMs);

            double dx = x - _anchorX;
            double dy = y - _anchorY;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist < MinMicroStepPx)
            {
                return result;
            }

            if (dist >= MinSegmentPx)
            {
                Segment seg = new Segment();
                seg.StartX = _anchorX;
                seg.StartY = _anchorY;
                seg.EndX = x;
                seg.EndY = y;
                seg.Length = dist;
                seg.Ux = dx / dist;
                seg.Uy = dy / dist;
                seg.TimestampMs = timestampMs;

                _segments.Add(seg);
                _anchorX = x;
                _anchorY = y;

                if (isCurrentlyActive)
                {
                    double sustainIntensity;
                    if (CheckSustain(timestampMs, sensitivity, out sustainIntensity))
                    {
                        result.Sustained = true;
                        result.Intensity = sustainIntensity;
                    }
                }

                double triggerIntensity;
                if (CheckTrigger(sensitivity, out triggerIntensity))
                {
                    result.Triggered = true;
                    if (triggerIntensity > result.Intensity)
                    {
                        result.Intensity = triggerIntensity;
                    }
                }
            }

            return result;
        }

        private void PruneOldSegments(long nowMs)
        {
            long cutoff = nowMs - WindowMs;
            int removeCount = 0;
            while (removeCount < _segments.Count && _segments[removeCount].TimestampMs < cutoff)
            {
                removeCount++;
            }

            if (removeCount > 0)
            {
                _segments.RemoveRange(0, removeCount);
            }
        }

        private bool CheckSustain(long nowMs, int sensitivity, out double intensity)
        {
            intensity = 0.0;
            double recentPath = 0.0;
            long recentCutoff = nowMs - SustainRecentMs;
            long reversalCutoff = nowMs - SustainReversalWindowMs;

            for (int i = _segments.Count - 1; i >= 0; i--)
            {
                Segment seg = _segments[i];
                if (seg.TimestampMs >= recentCutoff)
                {
                    recentPath += seg.Length;
                }
                else
                {
                    break;
                }
            }

            double minPath = GetMinPathThreshold(sensitivity);
            if (recentPath >= SustainPathPx)
            {
                intensity = Clamp(0.48 + 0.52 * (recentPath / Math.Max(1.0, minPath * 0.65)), 0.48, 1.0);
                return true;
            }

            for (int i = _segments.Count - 1; i >= 1; i--)
            {
                Segment curr = _segments[i];
                if (curr.TimestampMs < reversalCutoff)
                {
                    break;
                }

                Segment prev = _segments[i - 1];
                double dot = prev.Ux * curr.Ux + prev.Uy * curr.Uy;
                if (dot < ReversalCosThreshold)
                {
                    intensity = Clamp(0.48 + 0.52 * (recentPath / Math.Max(1.0, minPath * 0.65)), 0.48, 1.0);
                    return true;
                }
            }

            return false;
        }

        private bool CheckTrigger(int sensitivity, out double intensity)
        {
            intensity = 0.0;
            if (_segments.Count < MinReversals + 1)
            {
                return false;
            }

            int reversals = 0;
            double totalPath = _segments[0].Length;

            for (int i = 1; i < _segments.Count; i++)
            {
                Segment prev = _segments[i - 1];
                Segment curr = _segments[i];
                totalPath += curr.Length;

                double dot = prev.Ux * curr.Ux + prev.Uy * curr.Uy;
                if (dot < ReversalCosThreshold)
                {
                    reversals++;
                }
            }

            if (reversals < MinReversals)
            {
                return false;
            }

            double minPath = GetMinPathThreshold(sensitivity);
            if (totalPath < minPath)
            {
                return false;
            }

            Segment first = _segments[0];
            Segment last = _segments[_segments.Count - 1];
            double netDx = last.EndX - first.StartX;
            double netDy = last.EndY - first.StartY;
            double netDisp = Math.Sqrt(netDx * netDx + netDy * netDy);

            double ratio = totalPath / Math.Max(netDisp, 1.0);
            if (ratio >= MinPathToDisplacementRatio)
            {
                intensity = Clamp(0.48 + 0.52 * (((totalPath / minPath) - 1.0) / 1.15), 0.48, 1.0);
                return true;
            }

            return false;
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
