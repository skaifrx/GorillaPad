<div align="center">
  <img src="banner.png" alt="GorillaPad Banner" width="750" />
  <br /><br />
  <a href="https://github.com/skaifrx/GorillaPad/releases/latest">
    <img src="https://img.shields.io/github/v/release/skaifrx/GorillaPad?label=Version&color=red&style=flat-square" alt="Version" />
  </a>
  <a href="https://github.com/skaifrx/GorillaPad/releases">
    <img src="https://img.shields.io/github/downloads/skaifrx/GorillaPad/total?label=Downloads&color=brightgreen&style=flat-square" alt="Downloads" />
  </a>
  <a href="https://github.com/skaifrx/GorillaPad/blob/main/LICENSE">
    <img src="https://img.shields.io/github/license/skaifrx/GorillaPad?label=License&color=yellow&style=flat-square" alt="License" />
  </a>
</div>

<br />

# GorillaPad

A clean, client-side convenience and utility mod for **Gorilla Tag (PCVR)** that brings an interactive smartwatch-style pad straight to your wrist—making it effortless to check the time and headset battery, control your music, add friends, display pronouns, inspect players, and tweak map ambiance without ever taking off your headset.

## Features

- **Quick Wrist Clock & Headset Battery**: Glance at your wrist anytime to check the live local time (with an animated analog icon) and your VR headset battery percentage (when supported by SteamVR/XR).
- **Built-In Media Controller**: See what's currently playing on Windows—including album cover art, track name, album, and artist—and skip, pause, or play tracks directly from your wrist (easily toggled via the top-left icon).
- **Friends & Pronouns**: Add fellow GorillaPad users in the same room with incoming/outgoing friend requests, notification chimes, animated fur-color friend nametags, and a full Pronouns selector shown cleanly under in-game nametags.
- **Player Checker & Advanced Info**: Point at any player with the `GunPointer` to view their fur color, owned wardrobe cosmetic counts across all 12 categories, Content Creator badges, a through-wall `Locate` marker, and one-click `.txt` info exports.
- **Room Info & Quick Controls**: View live lobby details alongside quick `Mute All` / `Unmute All`, `Leave Room`, and room info export buttons.
- **Map Settings (Client-Side)**: Customize your local atmosphere with `Time of Day` (`Default`, `Morning`, `Day`, `Evening`, `Night`) and `Weather` (`Clear`, `Rain`, `Snow`).
- **Customizable Themes & Controls**: Choose between 6 themes (`Dark`, `Light`, `Midnight OLED`, `Nordic Slate`, `Forest Moss`, `Classic`), optional RGB header text, custom wrist offsets, and your preferred open gesture (`3x Tap`, `2x Tap`, or `Hold 1s`).

## Installation

1. Make sure **BepInEx 5** is installed in your Gorilla Tag directory.
2. Download `GorillaPad.dll` from [Releases](https://github.com/skaifrx/GorillaPad/releases/latest).
3. Place `GorillaPad.dll` into:
   `<Gorilla Tag>\BepInEx\plugins\GorillaPad\GorillaPad.dll`
4. Launch Gorilla Tag. Your settings and friends list are saved automatically inside the `GorillaPad/` folder (`options.txt`, `friends.txt`).

## Controls

| Input | Action |
| --- | --- |
| **Left `Y` / Right `B`** (`3x Tap` default) | Toggle the GorillaPad wrist menu ON / OFF (configurable in Settings: `3x Tap`, `2x Tap`, or `Hold 1s`) |
| **Index Trigger (pointing at pad)** | Click buttons and switch tabs on the wrist pad |
| **Player Checker Trigger / Grip** | Aim `GunPointer` at a player to inspect them |

## Configuration (`GorillaPad/options.txt`)

All preferences can be changed directly inside the in-game **Settings** tabs:

| Tab | Option | Default | Description |
| --- | --- | --- | --- |
| `General` | `Theme` | `Dark` | UI theme (`Dark`, `Light`, `Midnight OLED`, `Nordic Slate`, `Forest Moss`, `Classic`). |
| `General` | `RGB Menu Name` | `OFF` | Enables the flowing rainbow wave on the `GorillaPad` title. |
| `General` | `Friend Name Color` | `ON` | Animates friends' in-game nametags with a sweep of their fur color. |
| `Controls` | `Menu Trigger` | `3x Tap` | Gesture to open/close the pad (`3x Tap`, `2x Tap`, `Hold 1s`). |
| `Pronouns` | `Pronouns` | `NONE` | Displays your selected pronouns beneath your nametag for other GorillaPad users. |
| `Advanced` | `Position / Rotation Offset` | `Default` | Adjusts the pad's position and angle on your wrist. |

## Building from Source

1. Update your Gorilla Tag managed assembly references in `GorillaPad.csproj` to point to your Gorilla Tag installation folder.
2. Run: `dotnet build -c Release`

## License

Copyright (C) 2026 **skaifrx** — Licensed under the **GNU General Public License v3.0 (GPL-3.0)**.
