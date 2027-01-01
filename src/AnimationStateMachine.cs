using System;

namespace ShakeCursor
{
    public enum AnimationPhase
    {
        Idle,
        Growing,
        Holding,
        Shrinking
    }

    public class AnimationStateMachine
    {
        public const double GrowDurationMs = 120.0;
        public const double HoldDurationMs = 450.0;
        public const double ShrinkDurationMs = 220.0;
        public const double FastShrinkDurationMs = 170.0;
        public const double PulseDurationMs = 360.0;

        private AnimationPhase _phase;
        private double _currentScale;
        private double _startScale;
        private double _targetScale;
        private long _phaseStartMs;
        private double _phaseDurationMs;
        private double _holdDurationMs = HoldDurationMs;
        private bool _useEaseOutShrink;
        private long _lastActivityMs;
        private long _pulseStartMs = -10000;
        private double _pulseProgress = 1.0;

        public AnimationPhase Phase
        {
            get { return _phase; }
        }

        public double CurrentScale
        {
            get { return _currentScale; }
        }

        public bool IsActive
        {
            get { return _phase != AnimationPhase.Idle; }
        }

        public double PulseProgress
        {
            get { return _pulseProgress; }
        }

        public void SetHoldDuration(double holdMs)
        {
            if (holdMs < 150.0) holdMs = 150.0;
            if (holdMs > 1500.0) holdMs = 1500.0;
            _holdDurationMs = holdMs;
        }

        public AnimationStateMachine()
        {
            _phase = AnimationPhase.Idle;
            _currentScale = 1.0;
            _startScale = 1.0;
            _targetScale = 1.0;
        }

        public void Trigger(long nowMs, double targetScale)
        {
            double clampedTarget = Math.Max(1.0, targetScale);
            _lastActivityMs = nowMs;

            if (_phase == AnimationPhase.Idle || _phase == AnimationPhase.Shrinking)
            {
                if (_phase == AnimationPhase.Idle)
                {
                    _pulseStartMs = nowMs;
                    _pulseProgress = 0.0;
                }

                double startScale = _phase == AnimationPhase.Idle ? 1.0 : _currentScale;
                double fullSpan = Math.Max(0.01, clampedTarget - 1.0);
                double remainingFraction = Math.Max(0.15, Math.Min(1.0, (clampedTarget - startScale) / fullSpan));

                _phase = AnimationPhase.Growing;
                _startScale = startScale;
                _currentScale = startScale;
                _targetScale = clampedTarget;
                _phaseStartMs = nowMs;
                _phaseDurationMs = Math.Max(20.0, GrowDurationMs * remainingFraction);
            }
            else
            {
                _targetScale = clampedTarget;
                if (_phase == AnimationPhase.Holding)
                {
                    if (Math.Abs(_currentScale - clampedTarget) > 0.01)
                    {
                        _phase = AnimationPhase.Growing;
                        _startScale = _currentScale;
                        _phaseStartMs = nowMs;
                        _phaseDurationMs = 80.0;
                    }
                }
            }
        }

        public void Sustain(long nowMs)
        {
            if (_phase == AnimationPhase.Growing || _phase == AnimationPhase.Holding)
            {
                _lastActivityMs = nowMs;
            }
        }

        public void BoostTarget(long nowMs, double desiredScale)
        {
            double clamped = Math.Max(1.0, desiredScale);
            if (_phase == AnimationPhase.Idle || _phase == AnimationPhase.Shrinking)
            {
                Trigger(nowMs, clamped);
                return;
            }

            _lastActivityMs = nowMs;
            if (clamped > _targetScale + 0.05)
            {
                _phase = AnimationPhase.Growing;
                _startScale = _currentScale;
                _targetScale = clamped;
                _phaseStartMs = nowMs;
                _phaseDurationMs = 90.0;
            }
        }

        public void DismissFast(long nowMs)
        {
            if (_phase == AnimationPhase.Growing || _phase == AnimationPhase.Holding)
            {
                double spanFrac = Math.Max(0.55, Math.Min(1.0, (_currentScale - 1.0) / 2.5));
                _phase = AnimationPhase.Shrinking;
                _startScale = _currentScale;
                _targetScale = 1.0;
                _phaseStartMs = nowMs;
                _phaseDurationMs = FastShrinkDurationMs * spanFrac;
                _useEaseOutShrink = true;
            }
        }

        public void CancelImmediately()
        {
            _phase = AnimationPhase.Idle;
            _currentScale = 1.0;
            _startScale = 1.0;
            _targetScale = 1.0;
            _phaseDurationMs = 0.0;
            _useEaseOutShrink = false;
            _pulseProgress = 1.0;
        }

        public double Update(long nowMs)
        {
            if (_phase == AnimationPhase.Idle)
            {
                _currentScale = 1.0;
                _pulseProgress = 1.0;
                return _currentScale;
            }

            if (_pulseStartMs >= 0)
            {
                double pElapsed = Math.Max(0.0, nowMs - _pulseStartMs);
                _pulseProgress = Math.Min(1.0, pElapsed / PulseDurationMs);
            }
            else
            {
                _pulseProgress = 1.0;
            }

            if (_phase == AnimationPhase.Growing)
            {
                double elapsed = Math.Max(0.0, nowMs - _phaseStartMs);
                double t = _phaseDurationMs <= 0.0 ? 1.0 : Math.Min(1.0, elapsed / _phaseDurationMs);
                double eased = EaseOutCubic(t);
                _currentScale = _startScale + (_targetScale - _startScale) * eased;

                if (t >= 1.0)
                {
                    _currentScale = _targetScale;
                    _phase = AnimationPhase.Holding;
                    _lastActivityMs = Math.Max(_lastActivityMs, nowMs);
                }

                return _currentScale;
            }

            if (_phase == AnimationPhase.Holding)
            {
                _currentScale = _targetScale;
                if ((nowMs - _lastActivityMs) >= _holdDurationMs)
                {
                    _phase = AnimationPhase.Shrinking;
                    _startScale = _currentScale;
                    _targetScale = 1.0;
                    _phaseStartMs = nowMs;
                    _phaseDurationMs = ShrinkDurationMs;
                    _useEaseOutShrink = false;
                }

                return _currentScale;
            }

            // Shrinking
            {
                double elapsed = Math.Max(0.0, nowMs - _phaseStartMs);
                double t = _phaseDurationMs <= 0.0 ? 1.0 : Math.Min(1.0, elapsed / _phaseDurationMs);
                double eased = _useEaseOutShrink ? EaseOutCubic(t) : EaseInOutCubic(t);
                _currentScale = _startScale + (1.0 - _startScale) * eased;

                if (t >= 1.0)
                {
                    _currentScale = 1.0;
                    _phase = AnimationPhase.Idle;
                }

                return _currentScale;
            }
        }

        public static double ComputeSpotlightOpacity(double scale, double maxScale)
        {
            if (scale <= 1.001)
            {
                return 0.0;
            }

            double denom = Math.Max(0.35, (Math.Max(1.35, maxScale) - 1.0) * 0.45);
            double t = (scale - 1.0) / denom;
            if (t < 0.0) t = 0.0;
            if (t > 1.0) t = 1.0;
            return t * t * (3.0 - 2.0 * t);
        }

        public static double ComputeRadialVeilFactor(double dist, double innerRadius, double outerRadius)
        {
            if (dist <= innerRadius)
            {
                return 0.0;
            }
            if (dist >= outerRadius || outerRadius <= innerRadius)
            {
                return 1.0;
            }

            double t = (dist - innerRadius) / (outerRadius - innerRadius);
            return t * t * (3.0 - 2.0 * t);
        }

        public static double ComputeCrosshairTipFactor(double distFromCenter, double gapRadius, double fadeLength)
        {
            if (distFromCenter <= gapRadius)
            {
                return 0.0;
            }
            if (fadeLength <= 0.0 || distFromCenter >= gapRadius + fadeLength)
            {
                return 1.0;
            }

            double t = (distFromCenter - gapRadius) / fadeLength;
            return t * t * (3.0 - 2.0 * t);
        }

        public static int MakePremulBgra(int a, int r, int g, int b)
        {
            if (a <= 0) return 0;
            if (a > 255) a = 255;
            if (r < 0) r = 0; else if (r > 255) r = 255;
            if (g < 0) g = 0; else if (g > 255) g = 255;
            if (b < 0) b = 0; else if (b > 255) b = 255;

            int pr = (r * a + 127) / 255;
            int pg = (g * a + 127) / 255;
            int pb = (b * a + 127) / 255;
            return (a << 24) | (pr << 16) | (pg << 8) | pb;
        }

        public static int CompositePremulBgra(int src, int dst)
        {
            int sa = (src >> 24) & 0xFF;
            if (sa == 0) return dst;
            if (sa == 255 || dst == 0) return src;

            int sr = (src >> 16) & 0xFF;
            int sg = (src >> 8) & 0xFF;
            int sb = src & 0xFF;

            int da = (dst >> 24) & 0xFF;
            int dr = (dst >> 16) & 0xFF;
            int dg = (dst >> 8) & 0xFF;
            int db = dst & 0xFF;

            int inv = 255 - sa;
            int oa = sa + (da * inv + 127) / 255;
            if (oa > 255) oa = 255;

            int or = sr + (dr * inv + 127) / 255;
            int og = sg + (dg * inv + 127) / 255;
            int ob = sb + (db * inv + 127) / 255;
            if (or > oa) or = oa;
            if (og > oa) og = oa;
            if (ob > oa) ob = oa;

            return (oa << 24) | (or << 16) | (og << 8) | ob;
        }

        public static byte ComputeSecondaryCurtainAlpha(byte spotlightConstAlpha, int maxDimAlpha)
        {
            int clampedMax = maxDimAlpha;
            if (clampedMax < 0) clampedMax = 0;
            if (clampedMax > 255) clampedMax = 255;
            return (byte)((clampedMax * spotlightConstAlpha + 127) / 255);
        }

        private static double EaseOutCubic(double t)
        {
            double inv = 1.0 - t;
            return 1.0 - (inv * inv * inv);
        }

        private static double EaseInOutCubic(double t)
        {
            if (t < 0.5)
            {
                return 4.0 * t * t * t;
            }

            double k = -2.0 * t + 2.0;
            return 1.0 - (k * k * k) / 2.0;
        }
    }
}
