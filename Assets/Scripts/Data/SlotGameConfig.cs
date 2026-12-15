using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// Central ScriptableObject holding machine parameters, bet tiers,
    /// bonus rules, and the active symbol catalog.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotGameConfig", menuName = "Slot Game/Game Config")]
    public class SlotGameConfig : ScriptableObject
    {
        [Header("Grid Layout")]
        [Min(3)]
        [SerializeField] private int reelCount = 3;
        [Min(3)]
        [SerializeField] private int visibleRows = 3;

        [Header("Economy & Bets")]
        [Min(10)]
        [SerializeField] private int startingCredits = 1000;
        [Min(10)]
        [SerializeField] private int refillAmount = 500;
        [SerializeField] private int[] betOptions = new[] { 10, 25, 50, 100, 250 };
        [SerializeField] private int defaultBetIndex = 1;

        [Header("Bonus Feature Settings")]
        [Min(1)]
        [SerializeField] private int freeSpinsForTwoScatters = 3;
        [Min(1)]
        [SerializeField] private int freeSpinsForThreeScatters = 8;
        [Min(1)]
        [SerializeField] private int freeSpinsWinMultiplier = 2;

        [Header("RNG Settings")]
        [Tooltip("Use cryptographically unbiased RNG in builds; uncheck to use fixed debugSeed.")]
        [SerializeField] private bool useCryptoRng = true;
        [SerializeField] private int debugSeed = 12345;

        [Header("Active Symbol Pool")]
        [SerializeField] private List<SymbolData> symbols = new List<SymbolData>();

        public int ReelCount => reelCount;
        public int VisibleRows => visibleRows;
        public int CenterRowIndex => visibleRows / 2;
        public int StartingCredits => startingCredits;
        public int RefillAmount => refillAmount;
        public IReadOnlyList<int> BetOptions => betOptions;
        public int DefaultBetIndex => Mathf.Clamp(defaultBetIndex, 0, Mathf.Max(0, betOptions.Length - 1));
        public int FreeSpinsForTwoScatters => freeSpinsForTwoScatters;
        public int FreeSpinsForThreeScatters => freeSpinsForThreeScatters;
        public int FreeSpinsWinMultiplier => freeSpinsWinMultiplier;
        public bool UseCryptoRng => useCryptoRng;
        public int DebugSeed => debugSeed;
        public IReadOnlyList<SymbolData> Symbols => symbols;
    }
}
