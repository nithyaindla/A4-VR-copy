# Ski Ball VR (Meta Quest)

A basic arcade ski ball game for Meta Quest, built in Unity 6000.6.6f1 with OpenXR.

## How to play
- Look to the **right of the lane**: grab a ball from the tray with **Grip** (or **Trigger**).
- Swing underhand and let go to roll it up the lane. The ramp at the end throws it into the cups.
- Points: gutter **10**, cups **20 / 30 / 40 / 50**, top corners **100**.
- You get **9 balls** per game. When it's over, press **A / X** or tap the green **NEW GAME** button on the left.
- Stand at the center of your play area facing forward. If you're facing the wrong way, hold the Meta button to recenter.

## Run it on the headset
1. Turn on Developer Mode for the headset (Meta Horizon app), then plug it in by USB and allow USB debugging.
2. Open this folder in Unity Hub (Unity 6000.6.6f1, with Android Build Support).
3. Menu **Ski Ball → 3. Build And Run on Quest (USB)**.
   You can also use **Ski Ball → 2. Build APK** and install `Builds/SkiBallVR.apk` with `adb install -r Builds/SkiBallVR.apk` or SideQuest.
4. On the headset, the game is under **Library → Unknown Sources**.

If the project settings ever get reset, run **Ski Ball → 1. Set Up Project for Meta Quest**. It turns on OpenXR with the Meta Quest feature and the Oculus Touch controller profile, and sets Android, IL2CPP/ARM64, Vulkan and Linear color space.

## Testing without a headset
Press Play in `Assets/Scenes/SkiBall.unity`. **Space** rolls a ball at a random speed and **R** restarts after game over.
**Ski Ball → Run Physics Test (log)** rolls balls at many speeds and prints where each one lands.

## Code
Everything is built procedurally at startup by `SkiBallSetup` (`Assets/SkiBall/Scripts`), so the scene only holds one GameObject.
- `SkiBallSetup`: builds the cabinet, lane, ramp, cups, tray, scoreboard and VR rig. The geometry can be tuned in the Inspector.
- `SkiBallGame`: score, balls left, high score, sounds and restart.
- `VRHand`: controller tracking, grab, and a throw based on the hand's velocity (`throwBoost`).
- `SkiBallBall`, `ScoreZone`, `LaneEntry`: ball state, cup/gutter scoring, and counting each throw.
