using System.Collections.Generic;
using System.Text;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Displays symbol multipliers, Wild substitution rules, and Scatter Free Spin rules
    /// generated dynamically from <see cref="SlotGameConfig"/>.
    /// </summary>
    public class PaytableModal : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text paytableBodyText;
        [SerializeField] private Button closeButton;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Populate(SlotGameConfig config)
        {
            if (config == null || paytableBodyText == null) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("PAYLINE: Match 3 symbols across the center row!\n");

            IReadOnlyList<SymbolData> symbols = config.Symbols;
            for (int i = 0; i < symbols.Count; i++)
            {
                SymbolData sym = symbols[i];
                if (sym == null) continue;

                if (sym.IsScatter)
                {
                    sb.AppendLine($"• {sym.DisplayName.ToUpperInvariant()} (SCATTER): 2 anywhere = +{config.FreeSpinsForTwoScatters} Free Spins | 3 anywhere = +{config.FreeSpinsForThreeScatters} Free Spins");
                }
                else if (sym.IsWild)
                {
                    sb.AppendLine($"• {sym.DisplayName.ToUpperInvariant()} (WILD): Substitutes for any regular symbol | 3x WILD = {sym.PayoutThreeOfAKind}x Bet");
                }
                else
                {
                    string twoNote = sym.PayoutTwoOfAKind > 0f ? $"  (2x = {sym.PayoutTwoOfAKind}x)" : string.Empty;
                    sb.AppendLine($"• {sym.DisplayName.ToUpperInvariant()}: 3x = {sym.PayoutThreeOfAKind}x Bet{twoNote}");
                }
            }

            sb.AppendLine($"\nFREE SPINS BONUS: All wins multiplied by {config.FreeSpinsWinMultiplier}x!");
            paytableBodyText.text = sb.ToString();
        }

        public void Show()
        {
            if (modalRoot != null) modalRoot.SetActive(true);
        }

        public void Hide()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
        }
    }
}
