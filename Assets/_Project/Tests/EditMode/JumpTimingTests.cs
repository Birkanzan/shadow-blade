using NUnit.Framework;
using ShadowBlade.Player;

namespace ShadowBlade.Tests
{
    public sealed class JumpTimingTests
    {
        [Test]
        public void JumpsWhenGrounded()
        {
            var j = new JumpTiming();
            Assert.IsTrue(j.Step(true, 1.0, 0.12f, 0.12f, true, 1.0));
        }

        [Test]
        public void CoyoteTimeAllowsLateJump()
        {
            var j = new JumpTiming();
            j.Step(true, 1.0, 0.12f, 0.12f, false, 0);
            Assert.IsTrue(j.Step(false, 1.1, 0.12f, 0.12f, true, 1.1));
        }

        [Test]
        public void NoJumpAfterCoyoteTime()
        {
            var j = new JumpTiming();
            j.Step(true, 1.0, 0.12f, 0.12f, false, 0);
            Assert.IsFalse(j.Step(false, 1.3, 0.12f, 0.12f, true, 1.3));
        }

        [Test]
        public void BufferedPressJumpsOnLanding()
        {
            var j = new JumpTiming();
            Assert.IsFalse(j.Step(false, 1.0, 0.12f, 0.12f, true, 1.0));
            Assert.IsTrue(j.Step(true, 1.08, 0.12f, 0.12f, false, 0));
        }

        [Test]
        public void OnlyOneJumpPerLanding()
        {
            var j = new JumpTiming();
            Assert.IsTrue(j.Step(true, 1.0, 0.12f, 0.12f, true, 1.0));
            Assert.IsFalse(j.Step(false, 1.05, 0.12f, 0.12f, true, 1.05));
        }
    }
}
