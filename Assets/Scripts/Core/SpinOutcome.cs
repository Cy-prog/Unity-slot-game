using SlotGame.Data;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable snapshot of a single slot spin's RNG grid and evaluated payouts.
    /// </summary>
    public sealed class SpinOutcome
    {
        /// <summary>
        /// Symbol grid indexed as [reelIndex, rowIndex], where row 1 is the center payline.
        /// </summary>
        public SymbolData[,] Grid { get; }

        /// <summary>
        /// Flags indicating which reels (on the center payline) contributed to a line win.
        /// </summary>
        public bool[] WinningPaylineReels { get; }

        /// <summary>
        /// Flags [reelIndex, rowIndex] marking scatter cells that triggered Free Spins.
        /// </summary>
        public bool[,] ScatterCells { get; }

        public int BaseBet { get; }
        public int MultiplierApplied { get; }
        public int LineWinAmount { get; }
        public int ScatterCount { get; }
        public int AwardedFreeSpins { get; }
        public SymbolData MatchedSymbol { get; }
        public bool UsedWildSubstitution { get; }
        public bool IsBigWin { get; }
        public bool IsJackpot { get; }
        public string ResultMessage { get; }

        public bool IsWin => LineWinAmount > 0;
        public bool TriggeredBonus => AwardedFreeSpins > 0;

        public SpinOutcome(
            SymbolData[,] grid,
            bool[] winningPaylineReels,
            bool[,] scatterCells,
            int baseBet,
            int multiplierApplied,
            int lineWinAmount,
            int scatterCount,
            int awardedFreeSpins,
            SymbolData matchedSymbol,
            bool usedWildSubstitution,
            bool isBigWin,
            bool isJackpot,
            string resultMessage)
        {
            Grid = grid;
            WinningPaylineReels = winningPaylineReels;
            ScatterCells = scatterCells;
            BaseBet = baseBet;
            MultiplierApplied = multiplierApplied;
            LineWinAmount = lineWinAmount;
            ScatterCount = scatterCount;
            AwardedFreeSpins = awardedFreeSpins;
            MatchedSymbol = matchedSymbol;
            UsedWildSubstitution = usedWildSubstitution;
            IsBigWin = isBigWin;
            IsJackpot = isJackpot;
            ResultMessage = resultMessage;
        }
    }
}
