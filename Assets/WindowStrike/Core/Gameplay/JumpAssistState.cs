using System;

namespace WindowStrike.Gameplay
{
    /// <summary>
    /// Small, engine-free jump-feel helper: buffers a jump pressed shortly
    /// before landing and accepts a jump shortly after leaving the ground.
    /// The 6/5 frame windows match the 60 Hz fixed timestep used by the
    /// desktop prototype.
    /// </summary>
    public struct JumpAssistState
    {
        public const float JumpBufferSeconds = 6f / 60f;
        public const float CoyoteTimeSeconds = 5f / 60f;

        private float _jumpBufferRemaining;
        private float _coyoteRemaining;

        /// <summary>
        /// Advances the timers for one fixed frame and returns true when a
        /// buffered jump should be consumed.
        /// </summary>
        public bool Tick(float deltaTime, bool grounded, bool jumpPressed)
        {
            _jumpBufferRemaining = jumpPressed
                ? JumpBufferSeconds
                : Math.Max(0f, _jumpBufferRemaining - deltaTime);

            _coyoteRemaining = grounded
                ? CoyoteTimeSeconds
                : Math.Max(0f, _coyoteRemaining - deltaTime);

            if (_jumpBufferRemaining <= 0f || _coyoteRemaining <= 0f)
            {
                return false;
            }

            _jumpBufferRemaining = 0f;
            _coyoteRemaining = 0f;
            return true;
        }

        // Pause discards unconsumed input, not the character's ledge grace.
        public void CancelBufferedJump()
        {
            _jumpBufferRemaining = 0f;
        }

        public void Reset()
        {
            CancelBufferedJump();
            _coyoteRemaining = 0f;
        }
    }
}
