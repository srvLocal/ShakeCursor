using System;

namespace ShakeCursor
{
    public sealed class SystemCursorHider : IDisposable
    {
        private bool _initialized;
        private bool _isAvailable;
        private bool _isHidden;
        private bool _disposed;

        public bool IsAvailable
        {
            get { return _isAvailable; }
        }

        public bool IsHidden
        {
            get { return _isHidden; }
        }

        public SystemCursorHider()
        {
            try
            {
                if (NativeMethods.MagInitialize())
                {
                    _initialized = true;
                    _isAvailable = true;
                    // Crash recovery: ensure system cursor is visible on startup
                    // in case a previous instance was forcibly killed mid-animation.
                    NativeMethods.MagShowSystemCursor(true);
                    _isHidden = false;
                }
            }
            catch (DllNotFoundException)
            {
                _isAvailable = false;
            }
            catch (EntryPointNotFoundException)
            {
                _isAvailable = false;
            }
            catch
            {
                _isAvailable = false;
            }
        }

        public void Hide()
        {
            if (!_isAvailable || _isHidden || _disposed)
            {
                return;
            }

            try
            {
                if (NativeMethods.MagShowSystemCursor(false))
                {
                    _isHidden = true;
                }
            }
            catch
            {
                _isHidden = false;
            }
        }

        public void Show()
        {
            if (!_isAvailable || !_isHidden)
            {
                return;
            }

            try
            {
                NativeMethods.MagShowSystemCursor(true);
            }
            catch
            {
                // Best effort restore
            }
            finally
            {
                _isHidden = false;
            }
        }

        public void ForceRestore()
        {
            if (!_isAvailable)
            {
                return;
            }

            try
            {
                NativeMethods.MagShowSystemCursor(true);
            }
            catch
            {
                // Best effort restore
            }
            finally
            {
                _isHidden = false;
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ForceRestore();

            if (_initialized)
            {
                _initialized = false;
                try
                {
                    NativeMethods.MagUninitialize();
                }
                catch
                {
                    // Ignore shutdown errors
                }
            }
        }
    }
}
