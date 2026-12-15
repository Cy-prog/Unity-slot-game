using System;
using System.Collections;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Manages HUD readouts, smooth win/credit counter animations, and player controls.
    /// </summary>
    public class SlotUIManager : MonoBehaviour
    {
        [Header("HUD Text Fields")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text statusBannerText;

        [Header("Bonus Badge")]
        [SerializeField] private GameObject freeSpinsBadge;
        [SerializeField] private Text freeSpinsText;

        [Header("Payline & Win Visuals")]
        [SerializeField] private Image paylineHighlightImage;

        [Header("Interactive Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Text spinButtonLabel;
        [SerializeField] private Button betMinusButton;
        [SerializeField] private Button betPlusButton;
        [SerializeField] private Button maxBetButton;
        [SerializeField] private Button autoSpinButton;
        [SerializeField] private Text autoSpinLabel;
        [SerializeField] private Button turboButton;
        [SerializeField] private Text turboLabel;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteLabel;
        [SerializeField] private Button refillButton;

        [Header("Modals")]
        [SerializeField] private PaytableModal paytableModal;

        private Coroutine _creditsRollupCoroutine;
        private Coroutine _winRollupCoroutine;
        private Coroutine _paylineFlashCoroutine;
        private int _displayedCredits;

        public void BindActions(
            Action onSpin,
            Action onBetMinus,
            Action onBetPlus,
            Action onMaxBet,
            Action onToggleAuto,
            Action onToggleTurbo,
            Action onOpenPaytable,
            Action onToggleMute,
            Action onRefill)
        {
            if (spinButton != null) spinButton.onClick.AddListener(() => onSpin?.Invoke());
            if (betMinusButton != null) betMinusButton.onClick.AddListener(() => onBetMinus?.Invoke());
            if (betPlusButton != null) betPlusButton.onClick.AddListener(() => onBetPlus?.Invoke());
            if (maxBetButton != null) maxBetButton.onClick.AddListener(() => onMaxBet?.Invoke());
            if (autoSpinButton != null) autoSpinButton.onClick.AddListener(() => onToggleAuto?.Invoke());
            if (turboButton != null) turboButton.onClick.AddListener(() => onToggleTurbo?.Invoke());
            if (paytableButton != null) paytableButton.onClick.AddListener(() => onOpenPaytable?.Invoke());
            if (muteButton != null) muteButton.onClick.AddListener(() => onToggleMute?.Invoke());
            if (refillButton != null) refillButton.onClick.AddListener(() => onRefill?.Invoke());
        }

        public void InitializePaytable(SlotGameConfig config)
        {
            if (paytableModal != null)
            {
                paytableModal.Populate(config);
            }
        }

        public void ShowPaytable()
        {
            if (paytableModal != null) paytableModal.Show();
        }

        public void SetCreditsImmediate(int credits)
        {
            _displayedCredits = credits;
            if (creditsText != null) creditsText.text = $"CREDITS: {credits:N0}";
        }

        public void AnimateCreditsTo(int targetCredits)
        {
            if (_creditsRollupCoroutine != null) StopCoroutine(_creditsRollupCoroutine);
            _creditsRollupCoroutine = StartCoroutine(RollupCreditsRoutine(targetCredits));
        }

        public void SetBet(int bet)
        {
            if (betText != null) betText.text = $"BET: {bet:N0}";
        }

        public void SetWin(int winAmount, bool animate)
        {
            if (_winRollupCoroutine != null) StopCoroutine(_winRollupCoroutine);
            if (!animate || winAmount <= 0)
            {
                if (winText != null) winText.text = $"WIN: {winAmount:N0}";
                return;
            }
            _winRollupCoroutine = StartCoroutine(RollupWinRoutine(winAmount));
        }

        public void SetStatus(string message, Color color)
        {
            if (statusBannerText == null) return;
            statusBannerText.text = message;
            statusBannerText.color = color;
        }

        public void SetFreeSpins(int remaining, int multiplier)
        {
            bool active = remaining > 0;
            if (freeSpinsBadge != null) freeSpinsBadge.SetActive(active);
            if (freeSpinsText != null && active)
            {
                freeSpinsText.text = $"FREE SPINS: {remaining}  ({multiplier}x WIN!)";
            }
        }

        public void SetSpinInteractable(bool canSpin, bool isSpinning, bool isFreeSpinMode, bool needsRefill)
        {
            if (spinButton != null) spinButton.interactable = canSpin && !isSpinning;
            if (betMinusButton != null) betMinusButton.interactable = !isSpinning && !isFreeSpinMode;
            if (betPlusButton != null) betPlusButton.interactable = !isSpinning && !isFreeSpinMode;
            if (maxBetButton != null) maxBetButton.interactable = !isSpinning && !isFreeSpinMode;
            if (refillButton != null) refillButton.gameObject.SetActive(needsRefill && !isSpinning);

            if (spinButtonLabel != null)
            {
                if (isSpinning) spinButtonLabel.text = "SPINNING...";
                else if (isFreeSpinMode) spinButtonLabel.text = "FREE SPIN";
                else spinButtonLabel.text = "SPIN";
            }
        }

        public void SetAutoSpinState(bool active)
        {
            if (autoSpinLabel != null) autoSpinLabel.text = active ? "AUTO: ON" : "AUTO: OFF";
        }

        public void SetTurboState(bool active)
        {
            if (turboLabel != null) turboLabel.text = active ? "TURBO: ON" : "TURBO: OFF";
        }

        public void SetMuteState(bool muted)
        {
            if (muteLabel != null) muteLabel.text = muted ? "SOUND: OFF" : "SOUND: ON";
        }

        public void SetPaylineWinFlash(bool active)
        {
            if (_paylineFlashCoroutine != null) StopCoroutine(_paylineFlashCoroutine);
            if (paylineHighlightImage == null) return;

            if (!active)
            {
                paylineHighlightImage.color = new Color(1f, 0.85f, 0.28f, 0.35f);
                return;
            }

            _paylineFlashCoroutine = StartCoroutine(FlashPaylineRoutine());
        }

        private IEnumerator RollupCreditsRoutine(int target)
        {
            int start = _displayedCredits;
            float dur = 0.45f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                _displayedCredits = Mathf.RoundToInt(Mathf.Lerp(start, target, t));
                if (creditsText != null) creditsText.text = $"CREDITS: {_displayedCredits:N0}";
                yield return null;
            }
            SetCreditsImmediate(target);
        }

        private IEnumerator RollupWinRoutine(int targetWin)
        {
            float dur = 0.55f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                int val = Mathf.RoundToInt(Mathf.Lerp(0, targetWin, t));
                if (winText != null) winText.text = $"WIN: {val:N0}";
                yield return null;
            }
            if (winText != null) winText.text = $"WIN: {targetWin:N0}";
        }

        private IEnumerator FlashPaylineRoutine()
        {
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime * 6f;
                float alpha = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t));
                paylineHighlightImage.color = new Color(1f, 0.9f, 0.25f, alpha);
                yield return null;
            }
        }
    }
}
