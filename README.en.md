# Weiqi AI — Human vs AI Go for Windows

A **fully offline** Go (Weiqi / Baduk) program for Windows. Unzip, double-click, play.
No installer, no network, no registry writes.

**Every feature is free** — no activation code, no trial limits, no account.

English | [简体中文](README.md)

![Main window](screenshots/01-main.png)

## What it is

A single-player Go trainer written by one person. Your opponent is the computer, with
10 difficulty levels from "just learned about liberties" to professional strength.

Built for people who want a game whenever they feel like it, without signing up or being
watched online. Also works well as a first opponent for kids — full games, no account, no ads.

- **Fully offline** — no network access, no account, no game records uploaded
- **Portable** — green build, unzip and run; delete the folder to uninstall
- **Windows 7+** — no .NET install required, the system runtime is enough
- **Tiny** — the main executable is 110 KB, the lite package is 4 MB

## Features

| Feature | Notes |
| --- | --- |
| 10 levels | Built-in engine, optionally KataGo (professional strength), all unlocked |
| Handicap 2–9 stones | Standard star points, White moves first, komi set to 0 |
| Komi 0–50 | 0.5 step, Chinese rules |
| Precise scoring | Territory ownership and dead stones marked directly on the board |
| Undo / pass / estimate | Take back a move, skip a turn, check who is ahead |
| Ladder rating | Every game updates your rating, rank and badges |
| 3 board skins | Beech / dark jade / celadon |
| Music & SFX | 21 self-made sound effects plus background music |
| Auto-resume | Unfinished games are saved and restored next launch |
| Cartoon avatars | Every dialog has a hand-drawn character (assets in `avatar/`) |
| No restrictions | No activation code, no locked features, no move or time limits |

| Handicap | Ladder result |
| --- | --- |
| ![Handicap](screenshots/02-handicap.png) | ![Ladder](screenshots/03-ladder.png) |

## Download

Grab a build from [Releases](https://github.com/alinwo/weiqi-ai/releases):

| File | Size | Contents |
| --- | --- | --- |
| `weiqi-ai-v2.5-full.zip` | ~105 MB | Includes KataGo engine and neural net weights (professional level) |
| `weiqi-ai-v2.5-lite.zip` | ~4 MB | Binary + sounds + avatars, built-in engine only |

Double-click `围棋人机对战.exe` (the file name is Chinese; it means "Human vs AI Go").

> Windows SmartScreen may warn about an unknown publisher on first run. The software is not
> code-signed (a certificate costs over a thousand dollars a year). Click **More info → Run anyway**;
> the prompt appears only once.

## How to play

```
Pick a level → click the board to place a stone → the computer answers automatically
Undo: takes back one move from each side
End game: both sides pass, then score — territory is marked on the board
```

Full manual (komi, handicap, ladder, FAQ) — in Chinese — is in [使用手册.txt](使用手册.txt).

| Donation window | About |
| --- | --- |
| ![Donate](screenshots/04-donate.png) | ![About](screenshots/05-about.png) |

## Build from source

Requires .NET Framework 4.x (bundled with Windows 10/11). **No Visual Studio needed.**

```powershell
pwsh -File tools/build.ps1
```

This produces `围棋人机对战.exe`. The full compiler command line is in [编译说明.txt](编译说明.txt).

Source layout: `src/` holds all C# code (15 files, ~10k lines), `tools/` the build and test
scripts, `avatar/` and `sound/` the art and audio assets.

## License

- **Personal use**: free, full feature set, no unlock code of any kind.
- **Fork and modify**: go ahead, just keep the original author credit.
- **Commercial use** (pre-installation, bundling, resale, app store distribution): separate license required.

This project is **source-available** under a non-commercial license — it is not an OSI-approved
open source license. See [LICENSE](LICENSE).

## Support the project

Every feature is free; you never have to pay anything. If you enjoy it and want to buy me a coffee:

👉 **https://github.com/alinwo/weiqi-ai**

There is an orange "buy me a coffee" button in the top-right corner of the main window —
its dialog shows a payment QR code or a link. Ignoring it changes nothing.

To use your own QR code (useful when redistributing):

- drop `donate.png` (or `.jpg`) next to the exe — the dialog will show it;
- or put a `http` URL on the first line of `donate.txt` — it becomes a clickable link;
- with neither present, the dialog falls back to the project page.

A ⭐ Star on GitHub helps too.

## Third-party components

KataGo engine and neural network weights are distributed under MIT / CC0.
See [第三方说明.txt](第三方说明.txt).

---

Version **v2.5** · December 2026 · Full development log in [DEVELOPMENT.md](DEVELOPMENT.md)
