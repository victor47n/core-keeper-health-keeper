# Changelog

## 1.0 - 2026-12-07 (Core Keeper 1.3.1)
- First public version, from the 0.12 prototype.
- `debugLogging` is off by default.

The versions below were prototypes, never published.

## 0.12
- The in-game menu now uses the shared options menu (`shared/ModOptionsMenu.cs`), the same as the other mods.
- New option: extra height of the bars.

## 0.11
- The settings are a "Health bars" submenu in Options > Interface, without Harmony. Texts in Brazilian Portuguese when the game is in Portuguese, English otherwise.
- On/off values show correctly.
- Ore boulders: health and drop progress are separate options and show together when both are on.

## 0.10
- Ore boulder bars are drawn above the drill dust, with an opaque background.

## 0.9
- Yellow shell bar on crystal snails.
- Mana bar on your own character while holding an item that uses mana (on by default).
- Optional health bar on your own character (off by default).
- PvP: players of another team show no bar.

## 0.8
- Ore boulders: health bar plus a thin blue bar with the progress to the next ore drop.
- Azeos' stone gets a bar.

## 0.7
- Works in co-op on both sides.
- Player bars use the same minimal style as enemy bars, hide at full health, and change color: green above 70%, yellow from 40% to 70%, red below 40%.

## 0.6
- Fixed settings: one file per option in `mods/HealthKeeper/`.
- Bars for other players.

## 0.1 to 0.5
- First prototypes: bars follow each creature's sprite, with a recent-damage segment, a gray bar for immune creatures, and no bar for bosses.
