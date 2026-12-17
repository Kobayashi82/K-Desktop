<div align="center">

# ⌨️ K-Desktop

**Windows automation: shortcuts, macros, menus and voice.**

Keyboard and mouse shortcuts, QuickMenus, macros, events, voice control<br>
and your commands from your phone too.

[Español](README.md) · **English**

![K-Desktop main window with the command list and a command editor](assets/images/k-desktop-en.png)

</div>

K-Desktop turns any key, mouse button or combination into a sequence of actions: open programs, arrange windows,
change the volume, take screenshots, call Home Assistant, type text, read text off the screen… The same commands can
be launched from a menu at the mouse, a search box, your voice, your phone, the network, or automatically when
something happens on the PC. And K-Desktop can say things out loud with a voice of its own.

K-Desktop 5 is a full rewrite of K-Desktop 4 (VB.NET / WinForms) in **C# / WPF / .NET 10**.

## Guide

One page per topic:

| Page | What it covers |
|---|---|
| [Getting started](site/en/k-desktop/getting-started.md) | Installing it and creating your first command |
| [Commands](site/en/k-desktop/commands.md) | Hotkeys, gestures, options and the If action |
| [Actions](site/en/k-desktop/actions.md) | What each one does |
| [QuickMenu and launcher](site/en/k-desktop/quickmenu-launcher.md) | The menu at the mouse and the search box |
| [Events](site/en/k-desktop/events.md) | Running commands when something happens |
| [Macros and K-Board](site/en/k-desktop/macros-kboard.md) | Recording what you do and remapping keys and buttons |
| [Texts](site/en/k-desktop/texts.md) | Abbreviations that turn into text |
| [Clipboard](site/en/k-desktop/clipboard.md) | The history of what you copy |
| [Layouts](site/en/k-desktop/arrangements.md) | Each program in its zone of the screen |
| [Panels](site/en/k-desktop/panels.md) | PC data on the desktop |
| [Voice](site/en/k-desktop/voice.md) | Orders, dictation and its own voice |
| [Phone and remote control](site/en/k-desktop/remote.md) | The web app, the Android app and calls from other machines |
| [Options](site/en/k-desktop/settings.md) | Every option, backups and privacy |

## Contents

- [Guide](#guide)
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
- **Launcher**: a search box with its own shortcut. It finds commands, programs, files and what you have copied from a few
  letters, searches the web and does maths. The most used come first.
- **Events**: "when X happens, run these commands". At a time or every N minutes, when a program opens or closes or
  comes to the foreground, after the PC has been idle, on lock or sleep, on battery, with a new file in a folder, when
  a controller, USB drive or audio device is connected, when the network changes, depending on CPU/GPU/memory usage,
  or when another computer (or Home Assistant) calls it by name. With conditions, a minimum time between runs and loop
  protection.
- **Macros**: record keyboard and mouse with their timings, edit the steps and play them back with repetitions, in a
  loop or at another speed. A game mode sends raw relative movement.
- **K-Board**: profiles that remap keys, mouse buttons and the wheel to other keys, combinations, text or commands,
  globally or per application, with modifier layers, edited on a drawn keyboard and mouse.
- **Texts**: abbreviations that turn into a longer text as you type them in any program (`;sign`), everywhere or only in
  some applications.
- **Clipboard history**: copied texts, images and files, with search, pinned items and paste as plain text. It can take the
  place of the Windows one (`Win + V`).
- **Layouts**: split your monitors into zones and put each program in its own, with a hotkey, a menu or an event.
- **Panels**: small windows on the desktop showing the network, processor, memory and graphics card, always in view.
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
| Run application | Control application | Send keys / text | Volume |
| Open folder | Window | Clipboard | Audio output |
| Open web page | Window layout | Play macro | Audio input |
| Run script | Always on top (on/off) | K-Board | Play sound |
|  |  | Dictate | Say out loud |
|  |  |  | Media |
|  |  |  | Record audio |

| Screen | Network and internet | System | Flow |
|---|---|---|---|
| Screenshot | Web request | Files and folders | Show message |
| Record video | Wake a computer | Hidden files (on/off) | Show notification |
| Copy text from the screen | Wi-Fi and Bluetooth | Power plan | If… |
| Colour picker | Send to phone | Keep awake | Wait |
| Ruler |  | Power | Commands |
| Magnifier |  |  | Open QuickMenu |
| Screen |  |  |  |
| Panel |  |  |  |
| Windows theme |  |  |  |

## Privacy

Speech recognition, wake words and the voice all run **on your PC**. Nothing you say is sent anywhere. K-Desktop
only goes online for what you ask of it: web requests in your commands, updates, and downloading the voice or the
models. The phone remote talks to the PC over your local network and needs pairing, even from the same PC.

## Requirements

- Windows 10 (1809 or later) or Windows 11, 64-bit.
- For the phone remote: the PC and the phone on the same network. The Android app needs Android 5.0 or later.

## Installation

Download the latest version (also in the [Gitea releases](https://gitea.kobayashi82.net/Kobayashi82/K-Desktop/releases)):

- **[KDesktop.exe](https://kobayashi82.net/kdesktop/KDesktop.exe)**: the program, a
  single portable executable. .NET does not need to be installed.
- **[KDesktop.apk](https://kobayashi82.net/kdesktop/KDesktop.apk)**: the Android app.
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
KDesktop.exe --clipboard            opens the clipboard history
KDesktop.exe --show | --exit        shows the window / closes K-Desktop
KDesktop.exe --page macros          opens the window on a page (commands, events, quickmenus, kboard, macros, snippets,
                                    panels, arrangements, history, achievements, stats, settings, about)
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
site/                         the guide, in English and Spanish (DocFX)
tools/                        release scripts, icon, APK
```

## Third-party licences

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

K-Desktop is released under the [MIT License](LICENSE).
