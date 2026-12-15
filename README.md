# Lucky Crown Slots — Unity Slot Machine Assignment

A 3-reel, 3-row slot machine game built for **Unity (2022.3 LTS+)** featuring cryptographically unbiased RNG outcomes, smooth 3-phase vertical reel animations, ScriptableObject-driven symbol & paytable configuration, custom 2D UI artwork and procedural WAV sound effects, Wild substitution, Scatter Free Spins with a 2× win multiplier, Auto-Spin, and Turbo mode.

---

## Game Overview

- **Grid & Payline:** 3 spinning vertical reels showing 3 visible rows (`Top`, `Center`, `Bottom`). Wins are evaluated across the highlighted **Center Payline**, with **Scatter** bonus symbols evaluated anywhere on the 3×3 grid.
- **Core Winning Logic:** Match 3 identical symbols across the center payline to win `Bet × Symbol Multiplier`.
- **RNG Fairness:** Spin outcomes are determined upfront using `System.Security.Cryptography.RandomNumberGenerator` (`CryptoRngProvider`) with rejection sampling to eliminate modulo bias, weighted by each symbol's `SpawnWeight`. An interchangeable `SeededRngProvider` (`IRngProvider`) is included for deterministic QA testing.
- **Controls:**
  - `SPIN` button or **`Spacebar`** to spin
  - `BET -` / `BET +` / `MAX` (`10`, `25`, `50`, `100`, `250`)
  - `AUTO` toggle for hands-free continuous spins
  - `TURBO` toggle for faster reel spin and staggered stop pacing
  - `PAYTABLE` modal displaying live multipliers & bonus rules from `SlotGameConfig`
  - `SOUND` mute toggle & `REFILL +500` recovery button if balance drops below minimum bet

### Symbol Paytable

| Symbol | Role | Weight | 3-of-a-Kind | Special Rule |
| :--- | :--- | :---: | :---: | :--- |
| **Wild Crown** | Wild / Jackpot | 5 | **100× Bet** | Substitutes for any regular symbol on the payline |
| **Lucky 7** | High Symbol | 6 | **50× Bet** | Jackpot fanfare & highlight |
| **Diamond** | High Symbol | 10 | **25× Bet** | — |
| **Golden Bell** | Mid Symbol | 14 | **15× Bet** | — |
| **Clover** | Mid Symbol | 18 | **10× Bet** | — |
| **Plum** | Low Symbol | 22 | **6× Bet** | — |
| **Cherry** | Low Symbol | 26 | **4× Bet** | 2 left-to-right on payline pays **1.5× Bet** |
| **Bonus Star** | Scatter | 7 | — | 2 anywhere = **+3 Free Spins**, 3 anywhere = **+8 Free Spins** |

---

## Bonus Features

1. **WILD Crown Substitution:** Completes winning 3-of-a-kind center payline combinations (or 2-of-a-kind Cherry lines) when paired with matching regular symbols. Landing 3× WILD awards the **100× Jackpot**.
2. **Scatter Free Spins & 2× Multiplier:** Landing 2 or 3 `Bonus Star` Scatter symbols anywhere across the 3×3 visible grid awards **3 or 8 Free Spins**. During Free Spins, spins cost 0 credits and **all line wins are multiplied by 2×**.
3. **Auto-Spin & Turbo Spin:** Smooth automated spin chaining with win/loss pacing delays and an accelerated Turbo motion profile.
4. **Custom Procedural Audio & Visual Polish:** Custom 256×256 supersampled symbol icons, 9-sliced cabinet/modal UI assets, animated credit/win rollup counters, payline flash, and `WinPulse` symbol animations.

---

## Project Folder Structure

```text
Assets/
├── Animations/             # SymbolIdle.anim, WinPulse.anim, SymbolAnimator.controller
├── Prefabs/                # ReelPrefab.prefab, SymbolViewPrefab.prefab
├── Scenes/                 # MainSlotScene.unity
├── ScriptableObjects/      # SlotGameConfig.asset & Symbols/*.asset
├── Scripts/
│   ├── Audio/              # AudioManager.cs
│   ├── Core/               # SlotMachineController.cs, PaytableEvaluator.cs, SpinOutcome.cs, WeightedSymbolSelector.cs
│   ├── Data/               # SlotGameConfig.cs, SymbolData.cs, SymbolType.cs
│   ├── Editor/             # SlotBuildHelper.cs (Scene validator & one-click WebGL builder)
│   ├── Reels/              # Reel.cs, SymbolView.cs
│   ├── RNG/                # IRngProvider.cs, CryptoRngProvider.cs, SeededRngProvider.cs
│   └── UI/                 # SlotUIManager.cs, PaytableModal.cs
├── Sounds/                 # Custom WAV SFX (spin start, reel tick, reel stop, win chimes, bonus)
└── UI/                     # Symbols/, Panels/, Buttons/ PNG sprites
```

---

## Instructions to Build & Run the WebGL Build

> **Note:** Unity Editor was not installed in the authoring environment, so the `/Build/WebGL` compiled artifacts must be generated once from Unity Editor using the included build menu item:

### 1. Generate `/Build/WebGL` in Unity Editor
1. Open **Unity Hub** and add this project folder (target version: **Unity 2022.3.50f1** or newer LTS).
2. Open `Assets/Scenes/MainSlotScene.unity`.
3. Optionally verify wiring via top menu: **`Slot Game -> Validate Scene References`**.
4. Build directly into `/Build/WebGL` via **`Slot Game -> Build WebGL (Build/WebGL)`** (or **`File -> Build Settings -> WebGL -> Build`** and select `Build/WebGL`).

### 2. Run the WebGL Build Locally
Browsers block `file://` WebGL WASM/asset loading due to CORS, so serve `Build/WebGL` over HTTP:

```bash
cd Build/WebGL
python -m http.server 8080
```
Then open `http://localhost:8080` in Chrome, Edge, or Firefox.

---

## Thought Process & Technical Approach

1. **Decoupled Domain vs. Presentation:**
   `PaytableEvaluator`, `WeightedSymbolSelector`, `SpinOutcome`, and `IRngProvider` contain pure C# logic independent of `MonoBehaviour` and `Reel` animations. Outcome selection happens at spin initiation, ensuring cheat-resistant and deterministic reel targets.
2. **Drift-Free Virtual Tape Reel Animation (`Reel.cs`):**
   Instead of accumulating `RectTransform` offsets frame-by-frame (which causes floating-point drift over many spins), each reel maintains a 5-slot ring buffer positioned from a continuous `scrollSteps` parameter: `y = (virtualIndex - scrollSteps) * symbolHeight`.
   - **Phase 1 (Anticipation):** Subtle upward wind-up (`-0.25` steps).
   - **Phase 2 (Cruise):** High-speed continuous scroll with per-symbol mechanical tick audio.
   - **Phase 3 (Settle):** `EaseOutBack` deceleration curve that naturally overshoots slightly past the stop point and snaps smoothly to exact `0.0` center alignment.
3. **Data-Driven Configuration (`ScriptableObject`):**
   Every symbol's weight, multiplier, Wild/Scatter flags, sprite, and accent color live in `Assets/ScriptableObjects/Symbols/*.asset`, wired into `SlotGameConfig.asset`—making RTP tuning and Paytable UI updates automatic.
