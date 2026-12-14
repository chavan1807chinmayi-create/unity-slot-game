# Jackpot Slot Game (Unity)

## Game Overview
A 3-reel, single-payline slot machine. You win when all three reels show the same symbol.
You start with 1000 credits and can bet 10, 50 or 100. Spin with the SPIN button, the lever, or the Space key.

| Line | Weight (of 10) | Pays | Extra |
| --- | --- | --- | --- |
| Cherry x3 | 4 | bet x 5 | |
| Bell x3 | 3 | bet x 8 | 2 free spins |
| BAR x3 | 2 | bet x 20 | |
| Seven x3 | 1 | bet x 50 | 5 free spins, plus jackpot at max bet |

The chance of a winning line is 10% per spin. A 4,000,000-spin simulation of these rules gave a return to player of about 79% at bet 10 and 50, and about 85% at bet 100.

## Bonus Features
- **Free spins** from Bell and Seven lines, played at the bet that won them.
- **Progressive jackpot:** 5% of every paid bet is added; a Seven line at max bet wins it.
- Paytable popup, restart popup, lever animation and sounds generated in code.

## Setup (first time)
1. Open the folder with Unity 2022.3 LTS (install the **WebGL Build Support** module).
2. Menu **Slot Game > 1. Build Scene**, then press **Play**.
3. Menu **Slot Game > 2. Build WebGL**. The output goes to `Build/WebGL`.

## Running the WebGL Build
The build cannot be opened by double-clicking `index.html`. Serve it from a local web server:

    cd Build/WebGL
    python -m http.server 8000

Then open http://localhost:8000.

## Project Structure
    Assets/Scripts/Core    rules, RNG, payouts, config (no screen code)
    Assets/Scripts/Views   reels, lever, HUD
    Assets/Scripts/Game    controller joining rules and views
    Assets/Scripts/Audio   generated sound effects
    Assets/Editor          scene builder and WebGL build menu
    Assets/Art, Assets/UI  provided images
    Assets/Prefabs, Data, Scenes   created by the scene builder

## Approach
- **Rules are separate from visuals.** `SlotSession` owns credits and payouts; views only display.
- **Outcome first, animation second.** The RNG picks the result, then each reel animates to it, so frame rate cannot change the result.
- **Reels reuse five images** instead of building a long strip. The motion winds up, accelerates, cruises, slows and settles, and reels stop left to right.
- **Balancing is data.** Weights and payouts are in `Assets/Data/SlotConfig.asset`.
- **RNG:** `System.Random` with a new seed each session. A real-money game would need a certified server-side RNG.
