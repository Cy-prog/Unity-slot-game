using System;
using System.Collections;
using SlotGame.Audio;
using SlotGame.Data;
using SlotGame.Reels;
using SlotGame.RNG;
using SlotGame.UI;
using UnityEngine;

namespace SlotGame.Core
{
    /// <summary>
    /// Top-level orchestrator for the slot machine game loop: manages credits, bets,
    /// Free Spins bonus state, Auto-Spin, Turbo mode, RNG outcome generation, and reel coordination.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [Header("Configuration & Scene References")]
        [SerializeField] private SlotGameConfig gameConfig;
        [SerializeField] private Reel[] reels;
        [SerializeField] private SlotUIManager uiManager;
        [SerializeField] private AudioManager audioManager;

        [Header("Spin Pacing")]
        [SerializeField] private int baseSpinSteps = 16;
        [SerializeField] private int reelStaggerSteps = 6;
        [SerializeField] private float autoSpinWinPauseSeconds = 1.25f;
        [SerializeField] private float autoSpinLossPauseSeconds = 0.45f;

        private IRngProvider _rng;
        private PaytableEvaluator _evaluator;

        private int _credits;
        private int _betIndex;
        private int _freeSpinsRemaining;
        private int _stoppedReelCount;
        private bool _isSpinning;
        private bool _autoSpinEnabled;
        private bool _turboEnabled;

        private SpinOutcome _pendingOutcome;
        private Coroutine _autoSpinCoroutine;

        private int CurrentBet =>
            gameConfig != null && gameConfig.BetOptions.Count > 0
                ? gameConfig.BetOptions[Mathf.Clamp(_betIndex, 0, gameConfig.BetOptions.Count - 1)]
                : 10;

        private int MinBet =>
            gameConfig != null && gameConfig.BetOptions.Count > 0 ? gameConfig.BetOptions[0] : 10;

        private void Awake()
        {
            if (gameConfig == null)
            {
                Debug.LogError("[SlotMachineController] Missing SlotGameConfig reference!", this);
                enabled = false;
                return;
            }

            _rng = gameConfig.UseCryptoRng
                ? new CryptoRngProvider()
                : new SeededRngProvider(gameConfig.DebugSeed);

            _evaluator = new PaytableEvaluator(gameConfig);
            _credits = gameConfig.StartingCredits;
            _betIndex = gameConfig.DefaultBetIndex;
        }

        private void Start()
        {
            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    reels[i].InitializeImmediate(gameConfig.Symbols, _rng);
                }
            }

            if (uiManager != null)
            {
                uiManager.BindActions(
                    onSpin: RequestSpin,
                    onBetMinus: DecreaseBet,
                    onBetPlus: IncreaseBet,
                    onMaxBet: SetMaxBet,
                    onToggleAuto: ToggleAutoSpin,
                    onToggleTurbo: ToggleTurbo,
                    onOpenPaytable: OpenPaytable,
                    onToggleMute: ToggleMute,
                    onRefill: RefillCredits);

                uiManager.InitializePaytable(gameConfig);
                uiManager.SetCreditsImmediate(_credits);
                uiManager.SetBet(CurrentBet);
                uiManager.SetWin(0, animate: false);
                uiManager.SetFreeSpins(0, gameConfig.FreeSpinsWinMultiplier);
                uiManager.SetAutoSpinState(_autoSpinEnabled);
                uiManager.SetTurboState(_turboEnabled);
                uiManager.SetMuteState(audioManager != null && audioManager.IsMuted);
                uiManager.SetPaylineWinFlash(false);
                uiManager.SetStatus("PRESS SPIN OR SPACE TO PLAY!", new Color(1f, 0.9f, 0.45f));
                RefreshControlInteractivity();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) && !_isSpinning)
            {
                RequestSpin();
            }
        }

        private void OnDestroy()
        {
            if (_rng is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        public void RequestSpin()
        {
            if (_isSpinning) return;

            bool isFreeSpin = _freeSpinsRemaining > 0;
            int bet = CurrentBet;

            if (!isFreeSpin && _credits < bet)
            {
                _autoSpinEnabled = false;
                uiManager?.SetAutoSpinState(false);
                uiManager?.SetStatus("INSUFFICIENT CREDITS - LOWER BET OR REFILL!", new Color(1f, 0.45f, 0.45f));
                RefreshControlInteractivity();
                return;
            }

            if (_autoSpinCoroutine != null)
            {
                StopCoroutine(_autoSpinCoroutine);
                _autoSpinCoroutine = null;
            }

            // Deduct cost or consume one Free Spin.
            if (isFreeSpin)
            {
                _freeSpinsRemaining--;
                uiManager?.SetFreeSpins(_freeSpinsRemaining, gameConfig.FreeSpinsWinMultiplier);
            }
            else
            {
                _credits -= bet;
                uiManager?.AnimateCreditsTo(_credits);
            }

            _isSpinning = true;
            _stoppedReelCount = 0;

            uiManager?.SetWin(0, animate: false);
            uiManager?.SetPaylineWinFlash(false);
            uiManager?.SetStatus(
                isFreeSpin ? $"FREE SPIN ACTIVE ({gameConfig.FreeSpinsWinMultiplier}x WIN MULTIPLIER)..." : "GOOD LUCK!",
                isFreeSpin ? new Color(0.55f, 0.92f, 1f) : Color.white);
            RefreshControlInteractivity();

            audioManager?.PlaySpinStart();

            // Determine outcome upfront via RNG so visual reel landing is deterministic and cheat-resistant.
            _pendingOutcome = _evaluator.GenerateAndEvaluate(_rng, bet, isFreeSpin);

            int speedStepScale = _turboEnabled ? 2 : 1;
            for (int r = 0; r < reels.Length; r++)
            {
                SymbolData[] targetColumn = new SymbolData[gameConfig.VisibleRows];
                for (int row = 0; row < gameConfig.VisibleRows; row++)
                {
                    targetColumn[row] = _pendingOutcome.Grid[r, row];
                }

                int steps = Mathf.Max(8, (baseSpinSteps + r * reelStaggerSteps) / speedStepScale);
                reels[r].SpinToTargets(
                    targetColumn,
                    gameConfig.Symbols,
                    _rng,
                    steps,
                    _turboEnabled,
                    audioManager,
                    HandleReelStopped);
            }
        }

        private void HandleReelStopped(Reel _)
        {
            _stoppedReelCount++;
            if (_stoppedReelCount < reels.Length) return;

            _isSpinning = false;
            ResolveSpinOutcome();
        }

        private void ResolveSpinOutcome()
        {
            SpinOutcome outcome = _pendingOutcome;
            if (outcome == null)
            {
                RefreshControlInteractivity();
                return;
            }

            if (outcome.IsWin)
            {
                _credits += outcome.LineWinAmount;
                uiManager?.AnimateCreditsTo(_credits);
                uiManager?.SetWin(outcome.LineWinAmount, animate: true);
                uiManager?.SetPaylineWinFlash(true);

                // Highlight winning center payline symbols.
                int centerRow = gameConfig.CenterRowIndex;
                for (int r = 0; r < reels.Length; r++)
                {
                    if (outcome.WinningPaylineReels[r])
                    {
                        reels[r].SetRowHighlight(centerRow, true);
                    }
                }

                if (outcome.IsBigWin)
                {
                    audioManager?.PlayWinBig();
                }
                else
                {
                    audioManager?.PlayWinSmall();
                }
            }

            if (outcome.TriggeredBonus)
            {
                _freeSpinsRemaining += outcome.AwardedFreeSpins;
                uiManager?.SetFreeSpins(_freeSpinsRemaining, gameConfig.FreeSpinsWinMultiplier);
                audioManager?.PlayBonusTrigger();

                // Highlight all scatter cells across the 3x3 grid.
                for (int r = 0; r < reels.Length; r++)
                {
                    for (int row = 0; row < gameConfig.VisibleRows; row++)
                    {
                        if (outcome.ScatterCells[r, row])
                        {
                            reels[r].SetRowHighlight(row, true, new Color(1f, 0.55f, 0.95f));
                        }
                    }
                }
            }

            Color statusColor = outcome.IsWin || outcome.TriggeredBonus
                ? new Color(1f, 0.9f, 0.3f)
                : new Color(0.78f, 0.8f, 0.88f);
            uiManager?.SetStatus(outcome.ResultMessage, statusColor);

            RefreshControlInteractivity();

            if (_autoSpinEnabled)
            {
                float delay = (outcome.IsWin || outcome.TriggeredBonus)
                    ? autoSpinWinPauseSeconds
                    : autoSpinLossPauseSeconds;
                _autoSpinCoroutine = StartCoroutine(AutoSpinNextRoutine(delay));
            }
        }

        private IEnumerator AutoSpinNextRoutine(float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);
            _autoSpinCoroutine = null;
            if (_autoSpinEnabled && !_isSpinning)
            {
                RequestSpin();
            }
        }

        private void IncreaseBet()
        {
            if (_isSpinning || _freeSpinsRemaining > 0) return;
            audioManager?.PlayButtonClick();
            _betIndex = Mathf.Min(_betIndex + 1, gameConfig.BetOptions.Count - 1);
            uiManager?.SetBet(CurrentBet);
            RefreshControlInteractivity();
        }

        private void DecreaseBet()
        {
            if (_isSpinning || _freeSpinsRemaining > 0) return;
            audioManager?.PlayButtonClick();
            _betIndex = Mathf.Max(_betIndex - 1, 0);
            uiManager?.SetBet(CurrentBet);
            RefreshControlInteractivity();
        }

        private void SetMaxBet()
        {
            if (_isSpinning || _freeSpinsRemaining > 0) return;
            audioManager?.PlayButtonClick();
            _betIndex = gameConfig.BetOptions.Count - 1;
            uiManager?.SetBet(CurrentBet);
            RefreshControlInteractivity();
        }

        private void ToggleAutoSpin()
        {
            audioManager?.PlayButtonClick();
            _autoSpinEnabled = !_autoSpinEnabled;
            uiManager?.SetAutoSpinState(_autoSpinEnabled);

            if (_autoSpinEnabled && !_isSpinning)
            {
                RequestSpin();
            }
            else if (!_autoSpinEnabled && _autoSpinCoroutine != null)
            {
                StopCoroutine(_autoSpinCoroutine);
                _autoSpinCoroutine = null;
            }
        }

        private void ToggleTurbo()
        {
            audioManager?.PlayButtonClick();
            _turboEnabled = !_turboEnabled;
            uiManager?.SetTurboState(_turboEnabled);
        }

        private void OpenPaytable()
        {
            audioManager?.PlayButtonClick();
            uiManager?.ShowPaytable();
        }

        private void ToggleMute()
        {
            if (audioManager == null) return;
            bool muted = audioManager.ToggleMute();
            uiManager?.SetMuteState(muted);
            if (!muted) audioManager.PlayButtonClick();
        }

        private void RefillCredits()
        {
            if (_isSpinning) return;
            audioManager?.PlayButtonClick();
            _credits += gameConfig.RefillAmount;
            uiManager?.AnimateCreditsTo(_credits);
            uiManager?.SetStatus($"CREDITS REFILLED +{gameConfig.RefillAmount}!", new Color(0.55f, 1f, 0.65f));
            RefreshControlInteractivity();
        }

        private void RefreshControlInteractivity()
        {
            if (uiManager == null) return;
            bool isFreeSpinMode = _freeSpinsRemaining > 0;
            bool canAffordCurrentBet = _credits >= CurrentBet;
            bool needsRefill = !isFreeSpinMode && _credits < MinBet;
            uiManager.SetSpinInteractable(
                canSpin: isFreeSpinMode || canAffordCurrentBet,
                isSpinning: _isSpinning,
                isFreeSpinMode: isFreeSpinMode,
                needsRefill: needsRefill);
        }
    }
}
