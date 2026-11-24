using NUnit.Framework;
using ShadowBlade.Player;

namespace ShadowBlade.Tests
{
    public sealed class ChargePoolTests
    {
        [Test]
        public void StartsFull()
        {
            var pool = new ChargePool(5, 4.5f);
            Assert.AreEqual(5, pool.Left(0));
            Assert.AreEqual(1f, pool.Progress(0));
        }

        [Test]
        public void CannotUseMoreThanMax()
        {
            var pool = new ChargePool(5, 4.5f);
            for (int i = 0; i < 5; i++)
                Assert.IsTrue(pool.TryUse(i * 0.5));
            Assert.IsFalse(pool.TryUse(2.6));
            Assert.AreEqual(0, pool.Left(2.6));
        }

        [Test]
        public void PartialUseRefillsCompletelyAfterIdleTime()
        {
            var pool = new ChargePool(5, 4.5f);
            pool.TryUse(0);
            pool.TryUse(0.3);
            Assert.AreEqual(3, pool.Left(4.0));
            Assert.AreEqual(5, pool.Left(0.3 + 4.5));
        }

        [Test]
        public void EachUseResetsRefillTimer()
        {
            var pool = new ChargePool(5, 4.5f);
            pool.TryUse(0);
            pool.TryUse(4.0); // süre dolmadan atış: sayaç sıfırlanır
            Assert.AreEqual(3, pool.Left(5.0));
            Assert.AreEqual(5, pool.Left(8.5));
        }

        [Test]
        public void ProgressGrowsWhileIdle()
        {
            var pool = new ChargePool(5, 4f);
            pool.TryUse(0);
            Assert.AreEqual(0.5f, pool.Progress(2.0), 1e-4f);
        }
    }
}
