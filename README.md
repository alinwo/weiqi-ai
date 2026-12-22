# Weiqi AI — Human vs AI Go for Windows

**English** · [简体中文](README.zh.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

A **fully offline** Go (Weiqi / Baduk) program for Windows. Unzip, double-click, play.
No installer, no network, no registry writes.

**Every feature is free** — no activation code, no trial limits, no account.

**Single-file build**: the download is one exe that already contains the KataGo engine, the
neural net weights, all sounds and avatars. On first launch it unpacks them to your machine
(~5 s, with a progress bar), and every launch after that is instant.

**Four UI languages**: 中文 / English / 日本語 / 한국어, switchable from the main window at any
time. On first launch the program follows your Windows language and falls back to English for
anything unsupported.

![Main window](screenshots/en/01-main.png)

## What it is

A single-player Go trainer written by one person. Your opponent is the computer, with
10 difficulty levels from "just learned about liberties" to professional strength.

Built for people who want a game whenever they feel like it, without signing up or being
watched online. Also works well as a first opponent for kids — full games, no account, no ads.

- **Fully offline** — no network access, no account, no game records uploaded
- **One file** — a single ~102 MB exe containing the professional engine and weights
- **Portable** — no registry writes, no admin rights; delete the unpack folder to uninstall
- **Windows 7+** — no .NET install required, the system runtime is enough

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
| 4 UI languages | 中文 / English / 日本語 / 한국어, switchable from the main window; first launch follows the system language (English if unsupported) |

| Handicap | Ladder result |
| --- | --- |
| ![Handicap](screenshots/en/02-handicap.png) | ![Ladder](screenshots/en/03-ladder.png) |

## Download

Grab the latest build from [Releases](https://github.com/alinwo/weiqi-ai/releases):

| File | Size | Contents |
| --- | --- | --- |
| `weiqi-ai-v2.9-single.exe` | ~102 MB | **Single-file build (recommended)** — one exe with KataGo, weights, sounds, avatars |
| `weiqi-ai-v2.5-lite.zip` | ~4 MB | Lite package: binary + sounds + avatars, built-in engine only |

The single-file build needs no unzipping: just double-click it. On first run it prepares its
components in `%LOCALAPPDATA%\WeiqiAI` (~5 s, progress bar shown); ratings and settings live in
`%APPDATA%\GoApp`. Delete those two folders to remove everything.

> Windows SmartScreen may warn about an unknown publisher on first run. The software is not
> code-signed (a certificate costs over a thousand dollars a year). Click **More info → Run anyway**;
> the prompt appears only once. Some antivirus products flag self-extracting executables as a false
> positive; build from source if that bothers you.

## How to play

```
Pick a level → click the board to place a stone → the computer answers automatically
Undo: takes back one move from each side
End game: both sides pass, then score — territory is marked on the board
```

Changing the UI language: the drop-down at the right end of the status line. The whole window
follows immediately — buttons, dialogs, messages, rank and badge names, the ladder bar and the
board hints — without restarting and without clearing the game in progress.

Full manual (komi, handicap, ladder, FAQ) — in Chinese — is in [使用手册.txt](使用手册.txt).

| Donation window | About |
| --- | --- |
| ![Donate](screenshots/en/04-donate.png) | ![About](screenshots/en/05-about.png) |

## Build from source

Requires .NET Framework 4.x (bundled with Windows 10/11). **No Visual Studio needed.**

```powershell
pwsh -File tools/build.ps1        # main program -> 围棋人机对战.exe
pwsh -File tools/make_single.ps1  # single-file build (expects C:\KataGo on this machine)
```

`build.ps1` produces `围棋人机对战.exe`; `make_single.ps1` packs it together with KataGo, the
weights, sounds and avatars into a single exe (bootstrapper source: `src_boot/Boot.cs`).

Source layout: `src/` holds the main C# code (16 files, ~10k lines), `src_boot/` the single-file
bootstrapper, `tools/` the build scripts, `avatar/` and `sound/` the art and audio assets.

## License

This program is written by one person: the AI engine, the board, the ladder, the sounds and the
cartoon characters are all my own work. The source is published here for reading, learning and
further development.

- **Personal use**: free, full feature set, no unlock code of any kind.
- **Fork and modify**: go ahead, just keep the original author credit.
- **Commercial use** (pre-installation, bundling, resale, app store distribution): separate license required.

This project is **source-available** under a non-commercial license — it is not an OSI-approved
open source license. See [LICENSE](LICENSE).

## Support the project

Every feature is free; you never have to pay anything.

There is an orange "buy me a coffee" button in the top-right corner of the main window.
**Crypto only for now** — payment QR codes and payment links are not shown.

### Accepted

| Token | Network |
| --- | --- |
| USDT / USDC | Ethereum (ERC20) |
| USDT / USDC | Arbitrum One (ARB) |
| USDT / USDC | BNB Chain (BNB) |

All three networks share the same address — use the "copy address" button in the dialog:

```
0x7B2cC9257BD2cEC8D19ED577FAC69BAab56d1B29
```

> ⚠️ Send **USDT or USDC only**, and pick one of the three networks above.
> A wrong token or a wrong chain (e.g. Tron, Solana) cannot be recovered.

### Use your own address (when redistributing)

- put your wallet address on the first line of `donate_crypto.txt` next to the exe to override the default;
- otherwise the address above is shown.

A ⭐ Star on GitHub helps too.

## Third-party components

KataGo engine and neural network weights are distributed under MIT / CC0.
See [第三方说明.txt](第三方说明.txt).

---

Version **v2.9** · December 2026 · Full development log in [DEVELOPMENT.md](DEVELOPMENT.md)
