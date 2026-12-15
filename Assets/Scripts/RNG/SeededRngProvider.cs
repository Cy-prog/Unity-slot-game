using System;

namespace SlotGame.RNG
{
    /// <summary>
    /// Deterministic seeded RNG wrapper around <see cref="System.Random"/> for
    /// reproducible debugging and automated verification.
    /// </summary>
    public sealed class SeededRngProvider : IRngProvider
    {
        private readonly Random _random;

        public SeededRngProvider(int seed)
        {
            _random = new Random(seed);
        }

        /// <inheritdoc />
        public int NextInt(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }

        /// <inheritdoc />
        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }
    }
}
