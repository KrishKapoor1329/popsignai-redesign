# PopSignAI Redesign

CS 4605 Mobile and Ubiquitous Computing, Georgia Tech, Fall 2026.
Team: Moet Thu, Keaton Chong, Krish Kapoor, Kenny Ngo.

A redesign of the onboarding, aiming and level progression of PopSign, the ASL bubble-shooter game. Players watch a sign video and pop the bubbles with the matching English word.

**Play it on your phone:** https://krishkapoor1329.github.io/popsignai/

## What we changed

| Feature | What it does |
| --- | --- |
| Aim slider + trajectory line | One-thumb aiming at the bottom of the screen, with a live dotted line that shows wall bounces |
| Screen-fit grid | The bubble grid width is calculated from the screen so no bubble or label gets clipped |
| Skip button | 3 per level, gives a new word without using a move |
| "?" bubble | The loaded bubble hides its word, so you have to read the sign |
| 11 themes, 34 levels | Themes ordered Starter, Easy and Medium, with level select grouped by theme |
| Level intro + Review Signs | Preview every sign in a level before and after playing |
| Interactive tutorial + "?" help | Replaces the six static tutorial slides |
| Difficulty tuner | Simulated "careful" and "sloppy" bots pick each board and move budget so difficulty rises in steps |

## Repository layout

```
unity/   Main prototype (Unity 6000.6.10f1, uGUI built in code). This is the WebGL build hosted at the link above.
  Assets/_Project/Scripts/        Game, screens, vocabulary and level data
  Assets/_Project/Scripts/Editor/ PopSign menu: setup, self-check and web build
  Assets/StreamingAssets/signs/   Sign videos
expo/    React Native (Expo SDK) version of the same design, with on-device study logging
  src/game/logic.ts   Bubble grid, shooting, popping
  src/game/tune.ts    Difficulty tuner (careful and sloppy bots)
  src/game/sim.ts     Replays boards to validate the tuned levels
  src/data/vocab.ts   Themes and levels
```

Both versions generate boards with the same seeded random generator (Mulberry32), so a level gives the same board on either one.

## Running it

**Unity:** open `unity/` in Unity 6000.6.10f1, then run `PopSign > 1. Import TMP Essentials` and `PopSign > 2. Create App Scene`, and press Play. `PopSign > 3. Self-check` validates every level.

**Expo:**
```
cd expo
npm install
npx expo start
```
Scan the QR code with Expo Go. To retune levels, run `npx tsx src/game/tune.ts`.

## Credits

Sign videos come from the [PopSign ASL v2.1 dataset](https://signdata.cc.gatech.edu/view/datasets/popsign_v2_1/) (Georgia Tech and NTID), licensed CC BY 4.0. All clips are from one signer and were re-encoded to 360x480 H.264 without audio. The full list is in `expo/assets/signs/SOURCES.txt`.
