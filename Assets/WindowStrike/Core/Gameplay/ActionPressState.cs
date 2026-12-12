namespace WindowStrike.Gameplay
{
    /// <summary>Combines a polled key level and a same-frame press into a single action.</summary>
    public struct ActionPressState
    {
        private bool _wasHeld;

        public bool Sample(bool held, bool pressedThisFrame)
        {
            // A short tap can start and finish between two native polls.
            var pressed = !_wasHeld && (held || pressedThisFrame);
            _wasHeld = held;
            return pressed;
        }

        public void RequireRelease()
        {
            // Don't poll while suspended. On return a held key is not a new press.
            _wasHeld = true;
        }
    }
}
