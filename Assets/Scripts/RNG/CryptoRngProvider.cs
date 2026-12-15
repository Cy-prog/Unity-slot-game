using System;
using System.Security.Cryptography;

namespace SlotGame.RNG
{
    /// <summary>
    /// Cryptographically secure RNG implementation using <see cref="RandomNumberGenerator"/>.
    /// Uses rejection sampling to eliminate modulo bias on arbitrary integer ranges.
    /// </summary>
    public sealed class CryptoRngProvider : IRngProvider, IDisposable
    {
        private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();
        private readonly byte[] _buffer = new byte[4];

        /// <inheritdoc />
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxExclusive),
                    $"maxExclusive ({maxExclusive}) must be greater than minInclusive ({minInclusive}).");
            }

            uint range = (uint)(maxExclusive - minInclusive);
            if (range == 1)
            {
                return minInclusive;
            }

            // Rejection sampling: discard values >= largest multiple of `range` that fits in uint.MaxValue
            // so every bucket in [0, range) has identical probability.
            uint limit = uint.MaxValue - (uint.MaxValue % range);
            uint value;
            do
            {
                _rng.GetBytes(_buffer);
                value = BitConverter.ToUInt32(_buffer, 0);
            }
            while (value >= limit);

            return (int)(minInclusive + (value % range));
        }

        /// <inheritdoc />
        public float NextFloat()
        {
            _rng.GetBytes(_buffer);
            uint value = BitConverter.ToUInt32(_buffer, 0);
            // Divide by 2^32 (4294967296.0) so result lies strictly in [0.0f, 1.0f).
            return (float)(value / 4294967296.0);
        }

        public void Dispose()
        {
            _rng.Dispose();
        }
    }
}
