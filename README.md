<p align="center">
  <img src="src/KDesktop.Core/Web/icons/icon-192.png" width="96" alt="K-Desktop">
</p>

<h1 align="center">K-Desktop 5</h1>

<p align="center">
  <b>Keyboard and mouse shortcuts, QuickMenus, macros, events, voice control and a phone remote for Windows.</b>
</p>

<p align="center">
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="WPF" src="https://img.shields.io/badge/UI-WPF-5C2D91">
  <img alt="Languages" src="https://img.shields.io/badge/languages-en%20%7C%20es-F5C542">
  <img alt="Offline" src="https://img.shields.io/badge/voice-100%25%20local-2EA043">
</p>

<p align="center">
  <b>English</b> · <a href="README.es.md">Español</a> · <a href="https://kobayashi82.github.io/K-Desktop/en/">Documentation</a>
</p>

<p align="center">
  <img src="assets/images/k-desktop-en.png" alt="K-Desktop main window with the command list and a command being edited" width="900">
</p>

K-Desktop turns any key, mouse button or combination into a sequence of actions: open programs, arrange windows,
change the volume, take screenshots, call Home Assistant, type text, read text off the screen… The same commands can
be launched from a menu at the mouse, a search box, your voice, your phone, the network, or automatically when
something happens on the PC. And K-Desktop can say things out loud with a voice of its own.

K-Desktop 5 is a full rewrite of K-Desktop 4 (VB.NET / WinForms) in **C# / WPF / .NET 10**. The commands, QuickMenus and
icons of K-Desktop 4 are brought over once with a small program of their own, in `importer/`.

## Video tutorials

10 short videos on YouTube, one per feature, with English and Spanish subtitles.

<p align="center">
  <a href="https://www.youtube.com/playlist?list=PLQFpXsqJpvkw">
    <img src="https://img.youtube.com/vi/f06sQZm0lKY/maxresdefault.jpg" alt="K-Desktop video tutorials on YouTube" width="720">
  </a>
  <br>
  <a href="https://www.youtube.com/playlist?list=PLQFpXsqJpvkw"><b>Watch the whole playlist</b></a>
</p>

| # | Video | What it covers |
|---|---|---|
| 00 | [Introduction](https://www.youtube.com/watch?v=f06sQZm0lKY&list=PLQFpXsqJpvkw) | What K-Desktop is and the idea of the command |
| 01 | [Getting Started](https://www.youtube.com/watch?v=rcFQg4GorUI&list=PLQFpXsqJpvkw) | Download, first setup, a tour of the panel and your first command |
| 02 | [Commands](https://www.youtube.com/watch?v=pZaXtzw6Exg&list=PLQFpXsqJpvkw) | Hotkeys, mouse gestures, the action catalog and the If action |
| 03 | [QuickMenu & Launcher](https://www.youtube.com/watch?v=6-lqfZisFPY&list=PLQFpXsqJpvkw) | Menus at the mouse and a search box for commands, programs and files |
| 04 | [Macros & Texts](https://www.youtube.com/watch?v=5UdL3pLg1ds&list=PLQFpXsqJpvkw) | Record and replay what you do, and expand abbreviations into text |
| 05 | [K-Board](https://www.youtube.com/watch?v=Q28Oup9xspI&list=PLQFpXsqJpvkw) | Remap keys and mouse buttons, per app |
| 06 | [Events](https://www.youtube.com/watch?v=bkxjh44CqRQ&list=PLQFpXsqJpvkw) | Run commands when something happens on your PC |
| 07 | [Clipboard & Screen](https://www.youtube.com/watch?v=w0FJb7xV1_U&list=PLQFpXsqJpvkw) | Window layouts, clipboard history and copying text from the screen |
| 08 | [Voice](https://www.youtube.com/watch?v=JPq0OEYrd6g&list=PLQFpXsqJpvkw) | Spoken orders, dictation and wake words, all on your PC |
| 09 | [Phone Remote](https://www.youtube.com/watch?v=TsIQvWANW-c&list=PLQFpXsqJpvkw) | Commands, touchpad and media from your phone |

## Contents

- [Video tutorials](#video-tutorials)
- [Features](#features)
- [Actions](#actions)
- [Privacy](#privacy)
- [Requirements](#requirements)
- [Installation](#installation)
- [Getting started](#getting-started)
- [Command line](#command-line)
- [Building from source](#building-from-source)
- [Project structure](#project-structure)
- [Third-party licences](#third-party-licences)
- [License](#license)

## Features

### Automation

- **Commands**: sequences of actions bound to keyboard or mouse shortcuts (`CTRL + ALT + O`, `Mouse 5`,
  `Mouse 4 + Mouse 1`, `CTRL + Wheel Up`…). A command can be limited to certain applications; when a shortcut exists
  both globally and for one application, the specific one wins there. **If…** actions add conditions.
- **QuickMenu**: a cascading menu at the mouse position, with an acrylic background, icons and keyboard navigation.
  Left click runs and closes, right click runs and keeps it open, middle click edits the item.
- **Launcher**: a search box with its own shortcut. It finds commands and Start menu programs from a few letters,
  searches the web and does maths. The most used come first.
- **Events**: "when X happens, run these commands". At a time or every N minutes, when a program opens or closes or
  comes to the foreground, after the PC has been idle, on lock or sleep, on battery, with a new file in a folder, when
  a controller, USB drive or audio device is connected, when the network changes, depending on CPU/GPU/memory usage,
  or when another computer (or Home Assistant) calls it by name. With conditions, a minimum time between runs and loop
  protection.
- **Macros**: record keyboard and mouse with their timings, edit the steps and play them back with repetitions, in a
  loop or at another speed. A game mode sends raw relative movement.
- **K-Board**: profiles that remap keys, mouse buttons and the wheel to other keys, combinations, text or commands,
  globally or per application, with modifier layers, edited on a drawn keyboard and mouse.
- **With or without administrator rights**: K-Desktop runs elevated so its shortcuts also work over elevated windows,
  and each action decides whether its program starts as administrator or as a normal user.

### Voice

- **Wake words and push-to-talk**: record your own wake word in a few seconds from Settings, or hold a key.
- **Local recognition**: Parakeet (sherpa-onnx) transcribes, and the command is picked by its name or by its meaning
  (EmbeddingGemma). No internet needed.
- **Music orders** ("play music", "turn the volume up"…) and echo cancellation of whatever is playing.
- **Dictation**: hold a key and speak; the text is typed where the cursor is, with spoken line breaks and "delete
  that".
- **Say out loud**: K-Desktop says a text in your commands and events ("The backup has finished") with **Paradee**, a
  very light voice that runs on your PC (English only, four voices).

### Remote control

- **Phone**: an installable web app (PWA) and an Android app with your commands (favorites, events) and menus, a
  touchpad with gestures and keyboard, what plays on the PC and the volume of each app, zoom, and voice orders. Lock, sleep, restart or shut down the PC from the phone, and turn it
  on with Wake-on-LAN (also from away, through a URL). The Android app keeps several PCs, shares texts, links and files
  to the PC, and has a widget, Quick Settings tiles and a media notification. Devices pair with a QR code and can be
  revoked one by one.
- **UDP control**, compatible with the K-Desktop 4 protocol (port 2501).

### Everyday

- **History** of everything that ran, when, and from where (shortcut, menu, voice, web, event…).
- **Achievements and statistics**: over 100 achievements with animated notifications.
- **Icons**: a built-in vector set (any Windows 11 symbol in 15 colours), Windows icon libraries, any image or a
  website's favicon.
- **Modern interface** with light, dark or system theme and animations.
- **Two languages** (English and Spanish) built into the executable. Drop a JSON file in `%APPDATA%\K-Desktop 5\Languages` to add one or change texts.
- **Backups**: daily copies of the settings, full `.zip` backups every N days, export and import.
- **Automatic updates** of the program and the Android app.

## Actions

| Open and run | Windows | Keyboard and mouse | Sound |
|---|---|---|---|
| Run application | Control application (activate, close…) | Send keystroke / text | Volume (system, microphone or an app) |
| Open folder or special location | Window (snap, move, minimise…) | Clipboard | Audio output |
| Open web page | Always on top | Play macro | Play sound |
| | | | Say out loud |
| Run script (CMD / PowerShell) | | K-Board profile | Record audio |
| | | Dictate | |

| Screen | Network and internet | System | K-Desktop and flow |
|---|---|---|---|
| Screenshot | Web request (GET, POST…) | Hidden files | If… (conditions) |
| Copy text from the screen (OCR) | Wake computer (Wake-on-LAN) | Power plan | Wait |
| Magnifier | Wi-Fi and Bluetooth | Power (shut down, restart, lock…) | Run commands and events |
| Display (brightness, projection, off) | | | Open QuickMenu |
| Windows theme | | | Show message |

## Privacy

Speech recognition, wake words and the voice all run **on your PC**. Nothing you say is sent anywhere. K-Desktop
only goes online for what you ask of it: web requests in your commands, updates, and downloading the voice or the
models. The phone remote talks to the PC over your local network and needs pairing, even from the same PC.

## Requirements

- Windows 10 (1809 or later) or Windows 11, 64-bit.
- For the phone remote: the PC and the phone on the same network. The Android app needs Android 5.0 or later.

## Installation

Download the latest version from [Releases](https://github.com/Kobayashi82/K-Desktop/releases/latest):

- **[KDesktop.exe](https://github.com/Kobayashi82/K-Desktop/releases/latest/download/KDesktop.exe)**: the program, a
  single portable executable. .NET does not need to be installed.
- **[KDesktop.apk](https://github.com/Kobayashi82/K-Desktop/releases/latest/download/KDesktop.apk)**: the Android app.
  It can also be downloaded from K-Desktop itself, which keeps it up to date.

The first time it opens, K-Desktop registers itself to start with Windows (this can be turned off in Settings). Data
is stored in `%APPDATA%\K-Desktop 5`.

## Getting started

1. **Create a command**: *Commands → New command*, add a hotkey and one or more actions, and press **Run** to try it.
2. **Put it in a menu**: *QuickMenu* lets you build the menu that opens at the mouse, with its own shortcut.
3. **Talk to it**: *Settings → Voice* downloads the speech models and records your wake word. Then say
   "K-Desktop, *command name*".
4. **Use your phone**: *Settings → Web app*, scan the QR code with the phone, and the commands are there.
5. **Automate it**: *Events* runs commands at a time, when a program opens, when you leave the PC…

## Command line

```
KDesktop.exe --menu "Main"          opens a QuickMenu (in the running instance)
KDesktop.exe --run "Name"           runs a command
KDesktop.exe --event "Name"         runs an event's commands
KDesktop.exe --launcher             opens the launcher
KDesktop.exe --show | --exit        shows the window / closes K-Desktop
KDesktop.exe --page macros          opens the window on a page (commands, quickmenus, events, macros, kboard,
                                    achievements, stats, settings, about)
KDesktop.exe --data "C:\Folder"     uses another data folder (independent instance)
KDesktop.exe --no-hooks --no-udp --no-web --no-elevate   diagnostics
```

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet build KDesktop.slnx                       # Debug
dotnet build KDesktop.slnx -c Release            # Release + portable in artifacts\portable\KDesktop.exe
dotnet test tests\KDesktop.Core.Tests            # tests
```

A Release build also produces the portable executable: a single ReadyToRun `.exe` with languages, sounds and icons
inside (skip it with `-p:BuildPortable=false`). If JDK 17 and the Android SDK are installed, it also builds the Android
app (`tools\android\build-apk.ps1`). The build has no warnings, with the .NET analysers at `latest-recommended`.

## Project structure

```
src/KDesktop.Core             core without UI: model, storage, hooks, action engine, events, voice (and Paradee), web and UDP server
src/KDesktop                  WPF application: main window, QuickMenu, launcher, OSD, tray, themes
android/                      Android app (WebView of the PC's web app; native microphone, voice, widget, tiles…)
tests/                        core tests
site/                         documentation website (DocFX), published to the gh-pages branch with site/publish.ps1
tools/                        release scripts, icon, APK
```

## Third-party licences

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

K-Desktop is released under the [MIT License](LICENSE).
