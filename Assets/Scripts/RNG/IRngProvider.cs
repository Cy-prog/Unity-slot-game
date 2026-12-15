namespace SlotGame.RNG
{
    /// <summary>
    /// Abstraction for random number generation so slot outcomes can use
    /// cryptographically strong randomness in gameplay or seeded determinism in tests.
    /// </summary>
    public interface IRngProvider
    {
        /// <summary>
        /// Returns an unbiased integer in [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);

        /// <summary>
        /// Returns a uniformly distributed float in [0.0, 1.0).
        /// </summary>
        float NextFloat();
    }
}
