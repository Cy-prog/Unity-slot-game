using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Data;
using SlotGame.RNG;
using UnityEngine;

namespace SlotGame.Reels
{
    /// <summary>
    /// Drives a single vertical slot reel using a 5-slot ring buffer and a 3-phase
    /// motion profile: anticipation wind-up -> high-speed spin -> EaseOutBack overshoot settle.
    /// </summary>
    public class Reel : MonoBehaviour
    {
        private const int SlotPoolSize = 5;

        [Header("Reel Layout")]
        [SerializeField] private int reelIndex;
        [SerializeField] private float symbolHeight = 140f;
        [SerializeField] private SymbolView[] symbolSlots = new SymbolView[SlotPoolSize];

        [Header("Spin Motion Tuning")]
        [SerializeField] private float anticipationDuration = 0.12f;
        [SerializeField] private float anticipationSteps = 0.25f;
        [SerializeField] private float baseSpinSpeedStepsPerSec = 18f;
        [SerializeField] private float settleDuration = 0.34f;
        [SerializeField] private float overshootBackStrength = 1.65f;

        private Coroutine _spinCoroutine;
        private SymbolData[] _tape;
        private int _totalSteps;
        private float _scrollSteps;
        private bool _isSpinning;

        public bool IsSpinning => _isSpinning;
        public int ReelIndex => reelIndex;

        /// <summary>
        /// Populates the initial resting symbols [top, center, bottom] without spinning.
        /// </summary>
        public void InitializeImmediate(IReadOnlyList<SymbolData> pool, IRngProvider rng)
        {
            WeightedSymbolSelector selector = new WeightedSymbolSelector(pool);
            _tape = new SymbolData[SlotPoolSize];
            for (int i = 0; i < SlotPoolSize; i++)
            {
                _tape[i] = selector.PickSymbol(rng);
            }

            _totalSteps = 0;
            _scrollSteps = 0f;
            ApplyScrollPosition(0f);
        }

        /// <summary>
        /// Starts spinning this reel and guarantees exact alignment onto
        /// <paramref name="targetColumn"/> ([0]=Top, [1]=Center, [2]=Bottom) after
        /// <paramref name="extraSpinSteps"/> symbol steps.
        /// </summary>
        public void SpinToTargets(
            SymbolData[] targetColumn,
            IReadOnlyList<SymbolData> symbolPool,
            IRngProvider rng,
            int extraSpinSteps,
            bool turboMode,
            AudioManager audioManager,
            Action<Reel> onStopped)
        {
            if (targetColumn == null || targetColumn.Length < 3)
            {
                throw new ArgumentException("Target column must contain 3 symbols (Top, Center, Bottom).", nameof(targetColumn));
            }

            ClearHighlights();

            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }

            BuildVirtualTape(targetColumn, symbolPool, rng, extraSpinSteps);
            _spinCoroutine = StartCoroutine(SpinRoutine(turboMode, audioManager, onStopped));
        }

        /// <summary>
        /// Highlights a specific visible row (0 = Top, 1 = Center, 2 = Bottom).
        /// </summary>
        public void SetRowHighlight(int visibleRowIndex, bool active, Color? color = null)
        {
            // At rest (_scrollSteps == _totalSteps):
            // Top (row 0) sits at tape index _totalSteps + 1
            // Center (row 1) sits at tape index _totalSteps
            // Bottom (row 2) sits at tape index _totalSteps - 1
            int offsetFromCenter = 1 - visibleRowIndex;
            int tapeIdx = _totalSteps + offsetFromCenter;
            int slotIdx = PositiveMod(tapeIdx, SlotPoolSize);

            if (slotIdx >= 0 && slotIdx < symbolSlots.Length && symbolSlots[slotIdx] != null)
            {
                symbolSlots[slotIdx].SetWinHighlight(active, color);
            }
        }

        public void ClearHighlights()
        {
            for (int i = 0; i < symbolSlots.Length; i++)
            {
                if (symbolSlots[i] != null)
                {
                    symbolSlots[i].SetWinHighlight(false);
                }
            }
        }

        private void BuildVirtualTape(
            SymbolData[] targetColumn,
            IReadOnlyList<SymbolData> symbolPool,
            IRngProvider rng,
            int spinSteps)
        {
            // Keep the currently visible 5 slots at indices [0..4] (shifted by +2 so index 2 is current center)
            // so the spin begins seamlessly from the exact current symbols on screen!
            int minIndex = -2;
            int maxIndex = spinSteps + 3;
            int tapeLength = maxIndex - minIndex + 1;
            _tape = new SymbolData[tapeLength];

            // Capture current resting symbols for indices -2..+2
            for (int offset = -2; offset <= 2; offset++)
            {
                int slotIdx = PositiveMod(_totalSteps + offset, SlotPoolSize);
                SymbolData current = symbolSlots[slotIdx] != null ? symbolSlots[slotIdx].CurrentSymbol : null;
                _tape[offset - minIndex] = current != null ? current : symbolPool[0];
            }

            WeightedSymbolSelector selector = new WeightedSymbolSelector(symbolPool);
            for (int t = 3; t <= maxIndex; t++)
            {
                _tape[t - minIndex] = selector.PickSymbol(rng);
            }

            // Stamp the exact RNG-determined landing symbols at the end of the tape:
            // When scrollSteps == spinSteps:
            //   tape[spinSteps + 1] -> +1 * symbolHeight (Top row 0)
            //   tape[spinSteps]     ->  0 * symbolHeight (Center payline row 1)
            //   tape[spinSteps - 1] -> -1 * symbolHeight (Bottom row 2)
            _tape[(spinSteps + 1) - minIndex] = targetColumn[0];
            _tape[spinSteps - minIndex] = targetColumn[1];
            _tape[(spinSteps - 1) - minIndex] = targetColumn[2];

            _totalSteps = spinSteps;
            _scrollSteps = 0f;
        }

        private IEnumerator SpinRoutine(bool turboMode, AudioManager audioManager, Action<Reel> onStopped)
        {
            _isSpinning = true;
            float speedScale = turboMode ? 1.85f : 1f;

            // Phase 1: Subtle anticipation wind-up (negative scroll steps moves strip slightly upward).
            float windupDur = anticipationDuration / speedScale;
            float elapsed = 0f;
            while (elapsed < windupDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / windupDur);
                float eased = Mathf.Sin(u * Mathf.PI * 0.5f);
                _scrollSteps = -anticipationSteps * eased;
                ApplyScrollPosition(_scrollSteps);
                yield return null;
            }

            // Phase 2: High-speed cruise up to (totalSteps - settleDistance).
            float settleSpanSteps = Mathf.Min(3.5f, _totalSteps * 0.35f);
            float cruiseEndSteps = _totalSteps - settleSpanSteps;
            float speed = baseSpinSpeedStepsPerSec * speedScale;
            int lastTickStep = 0;

            while (_scrollSteps < cruiseEndSteps)
            {
                _scrollSteps += speed * Time.deltaTime;
                if (_scrollSteps > cruiseEndSteps)
                {
                    _scrollSteps = cruiseEndSteps;
                }

                int currentStep = Mathf.FloorToInt(_scrollSteps);
                if (currentStep > lastTickStep)
                {
                    lastTickStep = currentStep;
                    if (audioManager != null && reelIndex == 0)
                    {
                        audioManager.PlayReelTick();
                    }
                }

                ApplyScrollPosition(_scrollSteps);
                yield return null;
            }

            // Phase 3: Smooth deceleration with EaseOutBack overshoot & mechanical settle onto exact _totalSteps.
            float settleDur = settleDuration / (turboMode ? 1.4f : 1f);
            float settleElapsed = 0f;
            float startSteps = _scrollSteps;
            float deltaSteps = _totalSteps - startSteps;

            while (settleElapsed < settleDur)
            {
                settleElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(settleElapsed / settleDur);
                float eased = EaseOutBack(u, overshootBackStrength);
                _scrollSteps = startSteps + deltaSteps * eased;
                ApplyScrollPosition(_scrollSteps);
                yield return null;
            }

            _scrollSteps = _totalSteps;
            ApplyScrollPosition(_scrollSteps);
            _isSpinning = false;

            if (audioManager != null)
            {
                audioManager.PlayReelStop();
            }

            onStopped?.Invoke(this);
        }

        private void ApplyScrollPosition(float scrollSteps)
        {
            if (_tape == null || _tape.Length == 0) return;

            int centerTapeIdx = Mathf.RoundToInt(scrollSteps);
            const int minVirtualIdx = -2;

            for (int offset = -2; offset <= 2; offset++)
            {
                int virtualIdx = centerTapeIdx + offset;
                int slotIdx = PositiveMod(virtualIdx, SlotPoolSize);
                SymbolView view = symbolSlots[slotIdx];
                if (view == null) continue;

                // Position slot cleanly along Y; y = (virtualIdx - scrollSteps) * symbolHeight
                float y = (virtualIdx - scrollSteps) * symbolHeight;
                RectTransform rt = view.transform as RectTransform;
                if (rt != null)
                {
                    Vector2 pos = rt.anchoredPosition;
                    pos.y = y;
                    rt.anchoredPosition = pos;
                }

                int arrayIdx = Mathf.Clamp(virtualIdx - minVirtualIdx, 0, _tape.Length - 1);
                if (view.CurrentSymbol != _tape[arrayIdx])
                {
                    view.SetSymbol(_tape[arrayIdx]);
                }
            }
        }

        private static float EaseOutBack(float t, float strength)
        {
            float c3 = strength + 1f;
            float shifted = t - 1f;
            return 1f + c3 * shifted * shifted * shifted + strength * shifted * shifted;
        }

        private static int PositiveMod(int value, int modulus)
        {
            int r = value % modulus;
            return r < 0 ? r + modulus : r;
        }
    }
}
