# Atlas14

A replacement for the FFXIV main map, with search, lenses, travel cards, a Quest Log and, in the next step, world pins.

`/atlas` · Dalamud API 15 · .NET 10

> **Atlas14 is a remake of [Gratis](https://github.com/t3sco/Gratis) 0.1.4.0 by t3sco, which is itself based on
> [Mappy](https://github.com/harbingerftw/Mappy) 3.2.0.0 by MidoriKami and harbingerftw.** Its git history starts with
> Gratis's own. Bugs in Atlas14 belong here, not with the Gratis or Mappy authors.

## What it does

- **A flat ImGui map in place of the game's** — opened by your usual map key or `/atlas map`. Two looks: Atlas14
  (custom chrome) and Classic.
- **Search** — zones, aetherytes, quests, markers and NPCs, with distance, attunement and teleport cost. Browse by
  expansion and zone when you have no place in mind.
- **Lenses and filters** — presets that decide which marker groups show, are quiet or are loud (gathering, questing,
  minimal), switchable from the toolbar or `/atlas lens cycle`.
- **Remembers your view** — each zone keeps its own pan and zoom; small areas fit themselves; following your character
  springs back a moment after you drag.
- **Quest Log** — Accepted, Completed and Available quests beside the map, optionally in place of the game's Journal.
- **FATEs** — every FATE on the map with level, progress, time left and distance; EXP-bonus badge; Shared FATE progress.
- **Travel cards** — attuned or not, fare, nearest aetheryte for a quest; the Atlas14 Aethernet window with guided
  trips. A click starts the game's own Teleport; it never walks or flies your character.
- **Pins, flags and links** — map pins with share codes, flag history, a measuring tool, edge pointers to off-screen
  targets, and `<flag>` links copied for you to paste.
- **Settings** — window presets, colour presets, a circular map, settings profiles with undo, and an importer for Mappy's
  `System.config.json`. Settings profiles copied from Gratis (`GRATIS1:` codes) paste in too.
- **The family look** — the chrome takes its colours from KosLib's MaterialKos scheme in KosMos colours.
- **Readable text** — a Text size setting (Normal, Large, Larger) for the map's menus, cards and panels and the
  settings window; Large is the default.
- **No setup screen** — the first launch opens the map with the defaults; nothing to click through.

### What it is not meant to do

- **It does not move your character.** Travel buttons start the game's Teleport; the planned Lifestream buttons hand the
  trip to Lifestream on your click, and no path is ever walked for you.
- **It does not send chat.** `<flag>` links are copied; pasting and pressing Enter stays yours.
- **It does not talk to the internet.** Gratis's feedback button (which posted to its author's server) and its
  five-minute update check are removed; Dalamud's installer still shows updates.
- **It does not draw fog of war.** Mappy's fog needed a hook on the game's render thread, and Gratis removed it for
  steadily growing memory use. Atlas14 leaves it out by decision.
- **It does not replace the minimap.** It is a main-map plugin.

## How it works

The map is an ImGui window that takes over from the game's `AreaMap` addon. Three hooks on `AgentMap`
(`ShowMap`, `OpenMap`, `SetFlagMapMarker`) let the game's own open requests and flags reach it. Everything Gratis 0.1.4.0 did is carried over unchanged apart from the rename, the two
removals above and the palette.

| Part | Source |
| --- | --- |
| Map window, markers, search, lenses, Quest Log, travel | Gratis 0.1.4.0 (`49efcc9`) |
| Window, command and config helpers (`Compat/`) | KamiLib, as bundled by Mappy and Gratis |
| Chrome colours (`Rendering/AtlasPalette.cs`) | KosLib MaterialKos, KosMos dark scheme |
| Pin model and import scanners (`Pins/`) | Atlas14 |

## Commands

| Command | Effect |
| --- | --- |
| `/atlas` | Open settings |
| `/atlas map` | Open or close the map |
| `/atlas journal` | Open or close the Quest Log |
| `/atlas whatsnew` | Show what changed in the latest version |
| `/atlas link` | Print a clickable map link to the spot under your cursor (or to you) and copy it |
| `/atlas lens cycle` | Switch to the next lens |
| `/atlas fatelist`, `/atlas questlist`, `/atlas flaglist` | Open the FATE, quest or flag history list |
| `/atlas probe` | Read-only checks: Lifestream's IPC, and what a WukLamark or Gratis pin import would find |
| `/atlas perf` | Time Atlas14's own drawing while the map is open |
| `/atlas report` | Save a diagnostic report file (no character names) |

`/atlas help` lists the rest (diagnostics such as `/atlas pvp`, `/atlas glass`, `/atlas markers`).

## Settings

The settings window has seven tabs (`Windows/SettingsLayout.Tabs.cs`): **Essentials**, **Appearance**, **Map**,
**Controls**, **Tweaks**, **Advanced** and **Changelog**, with a search field over all of them. Setting profiles (save,
share, undo) and the Mappy settings import live there too. **Appearance → Style → Text size** sets the menu and
settings text: Normal (the original 14 px body / 12 px small), Large (16 / 14, default) or Larger (18 / 16).

Settings live in `pluginConfigs\Atlas14\`; Gratis's and Mappy's own files are never written.

## Build

Requires the .NET 10 SDK and the Dalamud dev distribution
(`%APPDATA%\XIVLauncher\addon\Hooks\dev`, or `DALAMUD_HOME`). KosLib is a git submodule:

```
git submodule update --init
dotnet build Atlas14/Atlas14.csproj -c Debug      # load Atlas14/bin/Debug/Atlas14.dll as a dev plugin
dotnet build Atlas14/Atlas14.csproj -c Release    # zip in Atlas14/bin/Release/Atlas14/latest.zip
```

## Install (dev plugin)

1. Disable Gratis and Mappy first: two map replacements fight over the map key.
2. `/xlsettings` → Experimental → Dev Plugin Locations → add `Atlas14\bin\Debug\Atlas14.dll`.
3. `/xlplugins` → Dev Tools → enable **Atlas14**.
4. `/atlas map` opens the map; `/atlas` opens settings.

## Tests

`Atlas14.Tests` compiles the pure files (pin model, visibility rule, WukLamark and Gratis import scanners, the palette,
the window edge zones, the text-size factors and KosLib's colour maths) without Dalamud and runs them under xUnit: the
world/ward/owner visibility rules, WukLamark's template resolution (Default, named and missing templates), import
ownership (shared, this character's personal markers, another character's skipped), field carry-over, skipped bad
files, Gratis pin counting, both owner-key formulas against values computed outside .NET, the resize corners and move
bands, the text sizes each setting lands on, and text contrast of the chrome over a white and a black map, with a
control that must fail.

```
dotnet test Atlas14.Tests/Atlas14.Tests.csproj -c Release    # 48 tests
```

## Limits

- Seen in game once (2026-12-17, `/atlas probe` ran and Lifestream answered). The larger text, the bigger resize
  corner and the missing setup screen are compiled and unit-tested only. Larger text can clip in a few fixed-width
  places (the 306 px context menu, toolbar labels); Normal restores the original sizes.
- World pins are planned (the pin model and the importers' read side exist; nothing creates, saves or draws a world pin
  yet). The Gratis-style map pins work as they did in Gratis. World pins use Atlas14's own format and owner key;
  WukLamark and Gratis pins come in once through the importer and are never written back in their formats. A
  WukLamark marker that is personal to another character is skipped at import, since it cannot be re-keyed.
- The Lifestream IPC prefix (`Lifestream.`) is confirmed: `Lifestream.IsBusy` answered in game through `/atlas probe`
  (Lifestream 2.6.2.0).
- The licence notice is at the bottom of Settings → Changelog; credits are in this README and NOTICE.md only.
- Gratis's visual tests and preview harness were never part of its repository, so the map drawing itself has no
  off-game test.

## Layout

```
Atlas14/Atlas14Plugin.cs      entry point: services, windows, commands, teardown
Atlas14/Classes/              commands and diagnostics (ProbeCommand.cs is Atlas14's)
Atlas14/Compat/               KamiLib helpers (AGPL-3.0, licences kept)
Atlas14/Controllers/          game-side state: map agent hooks, flags, quests, aethernet
Atlas14/MapRenderer/          the map renderer: map texture, colour, and per-kind marker layers
Atlas14/Pins/                 world pin model, visibility rule, WukLamark/Gratis import scanners
Atlas14/Rendering/            chrome, palette search, lenses, panels, AtlasPalette.cs
Atlas14/Windows/              map, settings, Aethernet, FATE/quest/flag list windows
KosLib/                       KosLib submodule (source-included)
Atlas14.Tests/                xUnit tests for the pure files
```

## Credits and licence

- Gratis by t3sco: the map, its chrome, search, lenses, Quest Log and travel, which Atlas14 is a remake of.
- Mappy by MidoriKami (original author) and harbingerftw (maintainer of the 3.2.0.0 fork), and KamiLib/MappyLib by
  MidoriKami and contributors.
- Geist by Vercel (SIL OFL 1.1), Lucide icons (ISC) and Phosphor icons (MIT), bundled as Gratis bundled them.
- [NOTICE.md](NOTICE.md) has the full list with licences. FINAL FANTASY XIV is a registered trademark of Square Enix;
  this is a fan project, not affiliated with or endorsed by Square Enix.

Licensed under AGPL-3.0-or-later, like Gratis and Mappy. See [LICENSE](LICENSE).
