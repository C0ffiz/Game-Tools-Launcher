# Game Tools Launcher (GTL)

[Português](README.pt-BR.md)

A small Windows tray app for people who play Riot and Steam games: switch Riot accounts, open any installed game in one click, appear offline, and keep the PC light while you play. One exe, English and Portuguese.

![Build](https://github.com/C0ffiz/Game-Tools-Launcher/actions/workflows/build.yml/badge.svg)

## Download

Get `GameToolsLauncher.exe` from the [latest release](https://github.com/C0ffiz/Game-Tools-Launcher/releases/latest) and run it. There is no installer.

- Windows 10 or 11, 64-bit. The .NET Framework 4.8 it uses ships with Windows.
- The exe is not signed, so SmartScreen may warn the first time: *More info* → *Run anyway*.
- Each release also has a `.sha256` file if you want to check the download.

## What it does

**Accounts and games** (left-click the tray icon)
- Riot account switcher in the style of TcNo: it saves the "stay signed in" session of each account and swaps it, with the Riot Client closed. Accounts are named by their Riot login, highlighted when in use, and imported from TcNo Account Switcher on first run.
- Shows only the games that are installed: Riot (LoL, VALORANT, TFT, LoR, 2XKO) and Steam, plus the Riot Client or Steam alone. Pick an account, pick a game, click Open: the game opens directly.
- **Offline**: appear offline in the Riot chat, built in (no extra program).

**Game mode** (turns on by itself when a known game is open)
- While the game is in front, it freezes or holds the programs you chose and frees RAM. Alt-Tab out and everything is released at once.
- Each game can have its own profile; the default one starts empty, so nothing is touched until you pick.

**Optimize PC for gaming** (tray menu)
- One screen with the programs that are open (and what to do with them while playing: hold, freeze, close and reopen later), programs that start with Windows, other programs' services, and Windows services and drivers that are safe to turn off.
- Presets (recommended, maximum, light, none), a profile per game, checkboxes for bulk actions. Changes save on their own. Anything that needs administrator rights is applied in one go, with a single Windows prompt.

**Other tools**
- **Game performance**: a report per game (CPU, free RAM, ping to the router and to the internet, time in front). LoL adds FPS and frame times from its own logs; VALORANT adds a per-match report.
- **Logs**: one folder per game.
- **Resolution**: switch to stretched resolutions at the monitor's native refresh rate; creating new ones needs an NVIDIA card (other cards can use the resolutions Windows already offers).
- **Live network meter**: ping to your router and to the internet, to find the best spot for the router or the PC.
- **League of Legends**: open, show, restart and close; the client comes to the front when it opens; the tray icon shows the LoL icon in the color of the phase (yellow opening or in queue, blue in the menu, green in game). Optional *light client* (see below).
- **VALORANT**: open, restart and close; custom menu videos (the gallery comes with 7 videos made for the project, in `assets/galeria`, downloaded once in the background); the tray icon shows the VALORANT icon in the color of the game-mode state.

## Notes

- Everything the app stores is in `%LOCALAPPDATA%\GameToolsLauncher`. Saved Riot sessions are encrypted with your Windows user key (DPAPI) and never leave the PC.
- Nothing is injected into games and Vanguard is never touched. There is no automation in champion select or in matches.
- The **light client** is optional and off by default: it loads a small DLL into the LoL client interface (`LeagueClientUx`, not the game) to remove the store, events and animations, and can swap the home page for a minimal one. Turning it on asks for administrator rights. Use it at your own risk. The minimal page is in Portuguese only for now.
- Offline mode uses the technique of [Deceive](https://github.com/molenzwiebel/Deceive) and downloads the public certificate that the Deceive project publishes for its local chat address.
- Stopping services while playing uses two scheduled tasks in the *Game Tools Launcher* folder of Task Scheduler, created the first time you choose services, so Windows does not ask for permission every match.

## Build from source

```powershell
git clone https://github.com/C0ffiz/Game-Tools-Launcher.git
cd Game-Tools-Launcher
./build.ps1
```

The result is `bin\GameToolsLauncher.exe`. The C# part needs nothing beyond Windows. The light client DLL needs Visual Studio Build Tools with the C++ workload; without it, `build.ps1` builds the app without the light client (or use `./build.ps1 -NoLightClient`). GitHub Actions builds every push and publishes a release for every `v*` tag.

## Credits and license

- [Deceive](https://github.com/molenzwiebel/Deceive) (GPL-3.0): the offline chat technique, rewritten here.
- [TcNo Account Switcher](https://github.com/TCNOco/TcNo-Acc-Switcher): the account switching approach and the import of its saved accounts.
- [Chromium Embedded Framework](https://github.com/chromiumembedded/cef) C API headers (BSD), in `third_party/cef`.

Licensed under the [GPL-3.0](LICENSE). Not affiliated with or endorsed by Riot Games or Valve.
