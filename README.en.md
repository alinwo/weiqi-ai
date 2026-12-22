# Weiqi AI — Human vs AI Go for Windows

A **fully offline** Go (Weiqi / Baduk) program for Windows. Unzip, double-click, play.
No installer, no network, no registry writes.

**Every feature is free** — no activation code, no trial limits, no account.

**Single-file build**: the download is one exe that already contains the KataGo engine, the
neural net weights, all sounds and avatars. On first launch it unpacks them to your machine
(~5 s, with a progress bar), and every launch after that is instant.

English | [简体中文](README.md)

![Main window](screenshots/01-main.png)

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

| Handicap | Ladder result |
| --- | --- |
| ![Handicap](screenshots/02-handicap.png) | ![Ladder](screenshots/03-ladder.png) |

## Download

Grab the latest build from [Releases](https://github.com/alinwo/weiqi-ai/releases):

| File | Size | Contents |
| --- | --- | --- |
| `weiqi-ai-v2.6-single.exe` | ~102 MB | **Single-file build (recommended)** — one exe with KataGo, weights, sounds, avatars |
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

Full manual (komi, handicap, ladder, FAQ) — in Chinese — is in [使用手册.txt](使用手册.txt).

| Donation window | About |
| --- | --- |
| ![Donate](screenshots/04-donate.png) | ![About](screenshots/05-about.png) |

## Build from source

Requires .NET Framework 4.x (bundled with Windows 10/11). **No Visual Studio needed.**

```powershell
pwsh -File tools/build.ps1        # main program -> 围棋人机对战.exe
pwsh -File tools/make_single.ps1  # single-file build (expects C:\KataGo on this machine)
```

`make_single.ps1` packs the program together with KataGo, the weights, sounds and avatars into
a single exe; the bootstrapper source is `src_boot/Boot.cs`.

Source layout: `src/` holds the main C# code (15 files, ~10k lines), `src_boot/` the single-file
bootstrapper, `tools/` the build scripts, `avatar/` and `sound/` the art and audio assets.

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
its dialog shows a payment QR code, a link, and a crypto address. Ignoring it changes nothing.

### Crypto

**USDC / USDT on Ethereum mainnet (ERC20)** — use the "copy address" button in the dialog:

```
0x7B2cC9257BD2cEC8D19ED577FAC69BAab56d1B29
```

> ⚠️ Ethereum mainnet only. Do **not** send via BSC, Tron (TRC20), Solana or any other chain —
> funds sent on a wrong chain cannot be recovered.

### Use your own payment channel (when redistributing)

- drop `donate.png` (or `.jpg`) next to the exe — the dialog will show it;
- or put a `http` URL on the first line of `donate.txt` — it becomes a clickable link;
- or put your wallet address on the first line of `donate_crypto.txt` to override the default;
- with none present, the dialog falls back to the project page and the address above.

A ⭐ Star on GitHub helps too.

## Third-party components

KataGo engine and neural network weights are distributed under MIT / CC0.
See [第三方说明.txt](第三方说明.txt).

---

Version **v2.7** · December 2026 · Full development log in [DEVELOPMENT.md](DEVELOPMENT.md)
