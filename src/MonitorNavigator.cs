using System;
using System.Collections.Generic;

namespace ShakeCursor
{
    public struct MonitorBounds
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public MonitorBounds(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }
    }

    public static class MonitorNavigator
    {
        public static bool TryGetAdjacentMonitorCenter(
            IList<MonitorBounds> monitors,
            int cursorX,
            int cursorY,
            int direction,
            out int targetX,
            out int targetY)
        {
            targetX = cursorX;
            targetY = cursorY;

            if (monitors == null || monitors.Count < 2)
            {
                return false;
            }

            List<MonitorBounds> sorted = new List<MonitorBounds>(monitors);
            sorted.Sort(delegate(MonitorBounds a, MonitorBounds b)
            {
                int cmp = a.Left.CompareTo(b.Left);
                if (cmp != 0)
                {
                    return cmp;
                }
                return a.Top.CompareTo(b.Top);
            });

            int currentIndex = -1;
            for (int i = 0; i < sorted.Count; i++)
            {
                MonitorBounds m = sorted[i];
                if (cursorX >= m.Left && cursorX < m.Right && cursorY >= m.Top && cursorY < m.Bottom)
                {
                    currentIndex = i;
                    break;
                }
            }

            if (currentIndex < 0)
            {
                double bestDistSq = double.MaxValue;
                currentIndex = 0;
                for (int i = 0; i < sorted.Count; i++)
                {
                    double cx = (sorted[i].Left + sorted[i].Right) / 2.0;
                    double cy = (sorted[i].Top + sorted[i].Bottom) / 2.0;
                    double dx = cursorX - cx;
                    double dy = cursorY - cy;
                    double d2 = dx * dx + dy * dy;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        currentIndex = i;
                    }
                }
            }

            int step = direction >= 0 ? 1 : -1;
            int nextIndex = (currentIndex + step + sorted.Count) % sorted.Count;
            MonitorBounds target = sorted[nextIndex];
            targetX = (int)(((long)target.Left + target.Right) / 2L);
            targetY = (int)(((long)target.Top + target.Bottom) / 2L);
            return true;
        }

        public static List<MonitorBounds> GetAllMonitors()
        {
            List<MonitorBounds> list = new List<MonitorBounds>();
            try
            {
                NativeMethods.MonitorEnumProc callback = delegate(IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData)
                {
                    list.Add(new MonitorBounds(lprcMonitor.Left, lprcMonitor.Top, lprcMonitor.Right, lprcMonitor.Bottom));
                    return true;
                };

                NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
            }
            catch
            {
                // Return whatever we gathered
            }

            return list;
        }
    }
}
