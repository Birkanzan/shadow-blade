using System;

namespace ShadowBlade.Player
{
    /// <summary>
    /// Unity bağımlılığı olmayan şarj mantığı (kunai): en fazla <see cref="Max"/> kullanım.
    /// Her kullanım dolum süresini sıfırlar; son kullanımdan sonra <see cref="RefillTime"/>
    /// boyunca kullanılmazsa şarjların hepsi birden dolar.
    /// </summary>
    public sealed class ChargePool
    {
        private int left;
        private double lastUse = double.NegativeInfinity;

        public ChargePool(int max, float refillTime)
        {
            Max = Math.Max(1, max);
            RefillTime = Math.Max(0.01f, refillTime);
            left = Max;
        }

        public int Max { get; }
        public float RefillTime { get; }

        public int Left(double now)
        {
            if (now - lastUse >= RefillTime)
                left = Max;
            return left;
        }

        /// <summary>Dolum ilerlemesi: 0 = yeni kullanıldı, 1 = dolu.</summary>
        public float Progress(double now)
        {
            if (Left(now) >= Max)
                return 1f;
            return (float)Math.Min(1.0, Math.Max(0.0, (now - lastUse) / RefillTime));
        }

        /// <summary>Şarj varsa birini harcar ve dolum süresini sıfırlar.</summary>
        public bool TryUse(double now)
        {
            if (Left(now) <= 0)
                return false;
            left--;
            lastUse = now;
            return true;
        }

        public void Refill()
        {
            left = Max;
            lastUse = double.NegativeInfinity;
        }
    }
}
