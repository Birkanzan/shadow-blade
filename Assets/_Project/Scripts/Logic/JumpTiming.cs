namespace ShadowBlade.Player
{
    // Unity bağımlılığı olmayan, tek zıplama hakkını ve zaman pencerelerini izleyen mantık.
    public sealed class JumpTiming
    {
        private double lastGroundedAt = double.NegativeInfinity;
        private double lastJumpPressedAt = double.NegativeInfinity;
        private bool wasGrounded;
        private bool jumpAvailable;
        private bool jumpPending;

        public bool Step(bool grounded, double now, float coyoteTime, float jumpBufferTime,
            bool jumpPressed, double pressedAt)
        {
            if (grounded)
            {
                lastGroundedAt = now;
                if (!wasGrounded)
                    jumpAvailable = true;
            }
            wasGrounded = grounded;

            if (jumpPressed)
            {
                lastJumpPressedAt = pressedAt;
                jumpPending = true;
            }

            // Sıfır tampon süresinde bile yeni basış ilk fizik adımında değerlendirilir.
            if (jumpPending && !jumpPressed && now - lastJumpPressedAt > jumpBufferTime)
                jumpPending = false;

            if (!jumpPending || !jumpAvailable ||
                (!grounded && now - lastGroundedAt > coyoteTime))
                return false;

            jumpPending = false;
            jumpAvailable = false;
            return true;
        }

        public void Reset()
        {
            lastGroundedAt = double.NegativeInfinity;
            lastJumpPressedAt = double.NegativeInfinity;
            wasGrounded = false;
            jumpAvailable = false;
            jumpPending = false;
        }
    }
}
