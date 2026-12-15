using System.Collections;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Reels
{
    /// <summary>
    /// Renders a single symbol cell on a reel strip and handles win glow / pulse feedback.
    /// </summary>
    public class SymbolView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image glowImage;
        [SerializeField] private Animator animator;

        private static readonly int WinPulseTriggerHash = Animator.StringToHash("WinPulse");
        private Coroutine _pulseCoroutine;
        private Vector3 _baseScale = Vector3.one;

        public SymbolData CurrentSymbol { get; private set; }

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (glowImage != null)
            {
                glowImage.enabled = false;
            }
        }

        /// <summary>
        /// Updates the displayed sprite and metadata for this cell.
        /// </summary>
        public void SetSymbol(SymbolData symbol)
        {
            CurrentSymbol = symbol;
            if (iconImage == null) return;

            if (symbol != null && symbol.Icon != null)
            {
                iconImage.sprite = symbol.Icon;
                iconImage.color = Color.white;
                iconImage.enabled = true;
            }
            else
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }
        }

        /// <summary>
        /// Toggles the golden win aura and scale pulse animation.
        /// </summary>
        public void SetWinHighlight(bool active, Color? overrideColor = null)
        {
            if (glowImage != null)
            {
                glowImage.enabled = active;
                if (active)
                {
                    Color c = overrideColor ?? (CurrentSymbol != null ? CurrentSymbol.AccentColor : Color.yellow);
                    c.a = 0.85f;
                    glowImage.color = c;
                }
            }

            if (active)
            {
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.SetTrigger(WinPulseTriggerHash);
                }
                else
                {
                    StartFallbackPulse();
                }
            }
            else
            {
                StopFallbackPulse();
            }
        }

        private void StartFallbackPulse()
        {
            StopFallbackPulse();
            _pulseCoroutine = StartCoroutine(PulseRoutine());
        }

        private void StopFallbackPulse()
        {
            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }
            transform.localScale = _baseScale;
        }

        private IEnumerator PulseRoutine()
        {
            float elapsed = 0f;
            while (true)
            {
                elapsed += Time.deltaTime * 6f;
                float scale = 1f + 0.09f * Mathf.Sin(elapsed);
                transform.localScale = _baseScale * scale;
                yield return null;
            }
        }
    }
}
