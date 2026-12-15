using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// Immutable configuration asset describing a single slot symbol's visuals,
    /// RNG spawn weight, payout multipliers, and special bonus behavior.
    /// </summary>
    [CreateAssetMenu(fileName = "SymbolData", menuName = "Slot Game/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [Header("Identity & Visuals")]
        [SerializeField] private string symbolId = "symbol";
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private SymbolType symbolType = SymbolType.Cherry;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = Color.white;

        [Header("RNG Probability Weight")]
        [Tooltip("Relative weight used by the weighted symbol selector. Higher = more frequent.")]
        [Min(1)]
        [SerializeField] private int spawnWeight = 10;

        [Header("Paytable Multipliers (x Bet)")]
        [Tooltip("Bet multiplier when 3 matching symbols land on the active payline.")]
        [Min(0)]
        [SerializeField] private int payoutThreeOfAKind = 5;

        [Tooltip("Optional bet multiplier when the first 2 left-to-right symbols match (0 = disabled).")]
        [Min(0)]
        [SerializeField] private float payoutTwoOfAKind = 0f;

        [Header("Bonus Capabilities")]
        [Tooltip("Wild symbols substitute for any regular symbol on the active payline.")]
        [SerializeField] private bool isWild = false;

        [Tooltip("Scatter symbols award Free Spins regardless of payline position.")]
        [SerializeField] private bool isScatter = false;

        public string SymbolId => symbolId;
        public string DisplayName => displayName;
        public SymbolType SymbolType => symbolType;
        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public int SpawnWeight => spawnWeight;
        public int PayoutThreeOfAKind => payoutThreeOfAKind;
        public float PayoutTwoOfAKind => payoutTwoOfAKind;
        public bool IsWild => isWild;
        public bool IsScatter => isScatter;

        /// <summary>
        /// Regular symbols can participate in standard 3-of-a-kind matching and Wild substitution.
        /// </summary>
        public bool IsRegular => !isWild && !isScatter;

        private void OnValidate()
        {
            if (spawnWeight < 1) spawnWeight = 1;
            if (payoutThreeOfAKind < 0) payoutThreeOfAKind = 0;
            if (payoutTwoOfAKind < 0f) payoutTwoOfAKind = 0f;
            if (isWild && isScatter)
            {
                Debug.LogWarning($"[SymbolData] {name} cannot be both Wild and Scatter; disabling Scatter.", this);
                isScatter = false;
            }
        }
    }
}
