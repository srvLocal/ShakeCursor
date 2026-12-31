namespace ShakeCursor
{
    public sealed class DoubleTapDetector
    {
        public const int VK_CONTROL = 0x11;
        public const int VK_LCONTROL = 0xA2;
        public const int VK_RCONTROL = 0xA3;

        public const long MaxTapDurationMs = 240;
        public const long MaxDoubleTapGapMs = 320;

        private bool _ctrlDown;
        private long _ctrlDownMs;
        private bool _contaminated;
        private long _lastCleanTapUpMs = -10000;

        public void Reset()
        {
            _ctrlDown = false;
            _ctrlDownMs = 0;
            _contaminated = false;
            _lastCleanTapUpMs = -10000;
        }

        public bool FeedKey(int vkey, bool isKeyUp, long nowMs)
        {
            bool isCtrl = (vkey == VK_CONTROL || vkey == VK_LCONTROL || vkey == VK_RCONTROL);

            if (!isCtrl)
            {
                // Any intervening key (e.g., Ctrl+C, Ctrl+V) cancels tap detection immediately.
                _contaminated = true;
                _lastCleanTapUpMs = -10000;
                return false;
            }

            if (!isKeyUp)
            {
                // Ignore auto-repeat keydown events while Ctrl is held.
                if (!_ctrlDown)
                {
                    _ctrlDown = true;
                    _ctrlDownMs = nowMs;
                    _contaminated = false;
                }
                return false;
            }

            // Ctrl key-up
            if (!_ctrlDown)
            {
                return false;
            }

            _ctrlDown = false;
            long heldMs = nowMs - _ctrlDownMs;
            if (_contaminated || heldMs < 0 || heldMs > MaxTapDurationMs)
            {
                _lastCleanTapUpMs = -10000;
                return false;
            }

            if (_lastCleanTapUpMs >= 0 && (nowMs - _lastCleanTapUpMs) <= MaxDoubleTapGapMs && (nowMs - _lastCleanTapUpMs) >= 0)
            {
                _lastCleanTapUpMs = -10000;
                return true;
            }

            _lastCleanTapUpMs = nowMs;
            return false;
        }
    }
}
