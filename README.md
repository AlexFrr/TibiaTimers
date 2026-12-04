# TibiaTimers

Automatic timers for your Tibia action-bar slots (e.g. Berserk Potion → 10 min).

TibiaTimers never reads from or sends anything to the Tibia client. It only checks your own mouse button / key state, asks Windows where the Tibia window is, and reads screenshots Tibia itself saved.

## Setup
1. Start **TibiaTimers.exe** (tray icon: hourglass). Tray → *Start with Windows* if you like.
2. In Tibia, take a screenshot with Tibia's own screenshot hotkey so your action bars are on it.
3. Double-click the tray icon → your latest screenshot opens.
4. Drag a box around a slot → pick the item (or type a name) and the duration → *Save*. Repeat for every slot.
5. *Save & close*.

Now clicking that slot in Tibia (or pressing the key you set for it) starts the timer next to the slot. Timers are click-through.

- **Move timers** (tray): drag them anywhere, click *Move timers* again to save. *Reset timer positions* puts them back.
- **Recognition**: every icon you name is remembered. On a new screenshot (e.g. after changing your bars) it finds those items by itself – or press *Auto-detect known items*.
- If Tibia's window size changes, slots stick to the nearest window edges. If you rearrange your bars, just set up again from a fresh screenshot.

## Build
Push to `main` with a higher `AssemblyVersion` → GitHub builds `TibiaTimers.exe` and publishes a release. Local build: `BUILD.bat`.
