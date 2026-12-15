using System;
using System.Collections.Generic;
using SlotGame.Data;
using SlotGame.RNG;

namespace SlotGame.Core
{
    /// <summary>
    /// Selects symbols proportionally to their configured <see cref="SymbolData.SpawnWeight"/>
    /// using cumulative weight sampling over an <see cref="IRngProvider"/>.
    /// </summary>
    public sealed class WeightedSymbolSelector
    {
        private readonly IReadOnlyList<SymbolData> _symbols;
        private readonly int _totalWeight;

        public WeightedSymbolSelector(IReadOnlyList<SymbolData> symbols)
        {
            if (symbols == null || symbols.Count == 0)
            {
                throw new ArgumentException("Symbol list must contain at least one SymbolData.", nameof(symbols));
            }

            _symbols = symbols;
            int weightSum = 0;
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i] == null) continue;
                weightSum += Math.Max(1, symbols[i].SpawnWeight);
            }

            if (weightSum <= 0)
            {
                throw new InvalidOperationException("Total symbol spawn weight must be positive.");
            }

            _totalWeight = weightSum;
        }

        /// <summary>
        /// Draws a single symbol from the weighted distribution.
        /// </summary>
        public SymbolData PickSymbol(IRngProvider rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            int roll = rng.NextInt(0, _totalWeight);
            int cumulative = 0;
            for (int i = 0; i < _symbols.Count; i++)
            {
                SymbolData symbol = _symbols[i];
                if (symbol == null) continue;
                cumulative += Math.Max(1, symbol.SpawnWeight);
                if (roll < cumulative)
                {
                    return symbol;
                }
            }

            // Fallback (unreachable unless weights changed at runtime).
            return _symbols[_symbols.Count - 1];
        }
    }
}
