using System;
using System.Collections.Generic;
using SlotGame.Data;
using SlotGame.RNG;
using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Pure domain service responsible for generating a randomized reel grid and
    /// evaluating center-payline matches, Wild substitutions, and Scatter Free Spins.
    /// </summary>
    public sealed class PaytableEvaluator
    {
        private readonly SlotGameConfig _config;
        private readonly WeightedSymbolSelector _selector;

        public PaytableEvaluator(SlotGameConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _selector = new WeightedSymbolSelector(config.Symbols);
        }

        /// <summary>
        /// Generates a fresh 3x3 symbol grid using the provided RNG and evaluates all win rules.
        /// Note: Within a single reel column, we avoid immediate duplicate Scatter stacking
        /// so bonus triggers feel fair and readable.
        /// </summary>
        public SpinOutcome GenerateAndEvaluate(IRngProvider rng, int betAmount, bool isFreeSpin)
        {
            int reels = _config.ReelCount;
            int rows = _config.VisibleRows;
            SymbolData[,] grid = new SymbolData[reels, rows];

            for (int r = 0; r < reels; r++)
            {
                bool reelHasScatter = false;
                for (int row = 0; row < rows; row++)
                {
                    SymbolData picked = _selector.PickSymbol(rng);
                    // Prevent more than one Scatter per vertical reel strip window for clean visual balance.
                    if (picked.IsScatter && reelHasScatter)
                    {
                        int guard = 0;
                        while (picked.IsScatter && guard++ < 12)
                        {
                            picked = _selector.PickSymbol(rng);
                        }
                    }

                    if (picked.IsScatter) reelHasScatter = true;
                    grid[r, row] = picked;
                }
            }

            return EvaluateGrid(grid, betAmount, isFreeSpin);
        }

        /// <summary>
        /// Evaluates an arbitrary symbol grid against the paytable and bonus rules.
        /// Separated from RNG generation so deterministic grids can be evaluated directly in tests.
        /// </summary>
        public SpinOutcome EvaluateGrid(SymbolData[,] grid, int betAmount, bool isFreeSpin)
        {
            int reels = grid.GetLength(0);
            int rows = grid.GetLength(1);
            int centerRow = _config.CenterRowIndex;
            int multiplier = isFreeSpin ? _config.FreeSpinsWinMultiplier : 1;

            // 1. Collect center payline symbols.
            SymbolData[] line = new SymbolData[reels];
            for (int r = 0; r < reels; r++)
            {
                line[r] = grid[r, centerRow];
            }

            bool[] winningReels = new bool[reels];
            SymbolData matchedSymbol = null;
            bool usedWild = false;
            float baseMultiplierPayout = 0f;
            bool isJackpot = false;

            // 2. Evaluate 3-of-a-kind on the active center payline (supporting Wild substitution).
            if (TryEvaluateThreeOfAKind(line, out SymbolData resolvedSymbol, out bool wildUsed))
            {
                matchedSymbol = resolvedSymbol;
                usedWild = wildUsed;
                baseMultiplierPayout = resolvedSymbol.PayoutThreeOfAKind;
                for (int r = 0; r < reels; r++) winningReels[r] = true;

                isJackpot = resolvedSymbol.IsWild || resolvedSymbol.SymbolType == SymbolType.Seven;
            }
            // 3. Fallback: evaluate optional 2-of-a-kind left-to-right consolation (e.g., Twin Cherries).
            else if (TryEvaluateTwoOfAKind(line, out SymbolData twoSymbol, out bool twoWildUsed))
            {
                matchedSymbol = twoSymbol;
                usedWild = twoWildUsed;
                baseMultiplierPayout = twoSymbol.PayoutTwoOfAKind;
                winningReels[0] = true;
                winningReels[1] = true;
            }

            int lineWinAmount = Mathf.RoundToInt(betAmount * baseMultiplierPayout * multiplier);
            bool isBigWin = lineWinAmount >= betAmount * 15;

            // 4. Evaluate Scatter Free Spins anywhere on the visible grid.
            bool[,] scatterCells = new bool[reels, rows];
            int scatterCount = 0;
            for (int r = 0; r < reels; r++)
            {
                for (int row = 0; row < rows; row++)
                {
                    if (grid[r, row] != null && grid[r, row].IsScatter)
                    {
                        scatterCells[r, row] = true;
                        scatterCount++;
                    }
                }
            }

            int awardedFreeSpins = 0;
            if (scatterCount >= 3)
            {
                awardedFreeSpins = _config.FreeSpinsForThreeScatters;
            }
            else if (scatterCount == 2)
            {
                awardedFreeSpins = _config.FreeSpinsForTwoScatters;
            }

            string message = BuildResultMessage(
                matchedSymbol,
                winningReels,
                usedWild,
                lineWinAmount,
                multiplier,
                awardedFreeSpins,
                isJackpot);

            return new SpinOutcome(
                grid,
                winningReels,
                scatterCells,
                betAmount,
                multiplier,
                lineWinAmount,
                scatterCount,
                awardedFreeSpins,
                matchedSymbol,
                usedWild,
                isBigWin,
                isJackpot,
                message);
        }

        private static bool TryEvaluateThreeOfAKind(
            SymbolData[] line,
            out SymbolData resolvedSymbol,
            out bool wildUsed)
        {
            resolvedSymbol = null;
            wildUsed = false;

            // Scatters do not form regular line payouts; they trigger Free Spins across the whole grid.
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == null || line[i].IsScatter)
                {
                    return false;
                }
            }

            SymbolData nonWildTarget = null;
            SymbolData wildTemplate = null;

            for (int i = 0; i < line.Length; i++)
            {
                SymbolData sym = line[i];
                if (sym.IsWild)
                {
                    wildUsed = true;
                    wildTemplate = sym;
                    continue;
                }

                if (nonWildTarget == null)
                {
                    nonWildTarget = sym;
                }
                else if (nonWildTarget.SymbolType != sym.SymbolType)
                {
                    // Two incompatible regular symbols on the payline => no 3-of-a-kind win.
                    return false;
                }
            }

            // Either all 3 were Wild (use Wild jackpot payout) or all non-Wilds matched a single symbol.
            resolvedSymbol = nonWildTarget != null ? nonWildTarget : wildTemplate;
            return resolvedSymbol != null && resolvedSymbol.PayoutThreeOfAKind > 0;
        }

        private static bool TryEvaluateTwoOfAKind(
            SymbolData[] line,
            out SymbolData resolvedSymbol,
            out bool wildUsed)
        {
            resolvedSymbol = null;
            wildUsed = false;

            if (line.Length < 2 || line[0] == null || line[1] == null)
            {
                return false;
            }

            if (line[0].IsScatter || line[1].IsScatter)
            {
                return false;
            }

            // Determine common target across first two reels (supporting Wild on reel 0 or reel 1).
            if (line[0].IsWild && !line[1].IsWild)
            {
                resolvedSymbol = line[1];
                wildUsed = true;
            }
            else if (!line[0].IsWild && line[1].IsWild)
            {
                resolvedSymbol = line[0];
                wildUsed = true;
            }
            else if (!line[0].IsWild && !line[1].IsWild && line[0].SymbolType == line[1].SymbolType)
            {
                resolvedSymbol = line[0];
            }

            return resolvedSymbol != null && resolvedSymbol.PayoutTwoOfAKind > 0f;
        }

        private static string BuildResultMessage(
            SymbolData matchedSymbol,
            IReadOnlyList<bool> winningReels,
            bool usedWild,
            int lineWinAmount,
            int multiplier,
            int awardedFreeSpins,
            bool isJackpot)
        {
            if (lineWinAmount <= 0 && awardedFreeSpins <= 0)
            {
                return "NO MATCH - SPIN AGAIN!";
            }

            List<string> parts = new List<string>(2);

            if (lineWinAmount > 0 && matchedSymbol != null)
            {
                int matchCount = 0;
                for (int i = 0; i < winningReels.Count; i++)
                {
                    if (winningReels[i]) matchCount++;
                }

                string prefix = isJackpot ? "JACKPOT! " : string.Empty;
                string wildTag = usedWild && !matchedSymbol.IsWild ? " + WILD" : string.Empty;
                string multTag = multiplier > 1 ? $" ({multiplier}x FREE SPIN)" : string.Empty;
                parts.Add($"{prefix}{matchCount}x {matchedSymbol.DisplayName.ToUpperInvariant()}{wildTag} +{lineWinAmount}{multTag}");
            }

            if (awardedFreeSpins > 0)
            {
                parts.Add($"BONUS! +{awardedFreeSpins} FREE SPINS");
            }

            return string.Join("  |  ", parts);
        }
    }
}
