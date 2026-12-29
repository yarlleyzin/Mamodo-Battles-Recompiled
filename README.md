<p align="center"><img src="docs/images/banner.jpg" alt="Mamodo Battles Recompiled" width="100%"></p>

<p align="center">
  <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases"><img src="https://img.shields.io/badge/version-0.0.10_pre--release-ffd628?style=for-the-badge&labelColor=150c2e" alt="Version 0.0.10 pre-release"></a>
  <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases"><img src="https://img.shields.io/github/downloads/yarlleyzin/Mamodo-Battles-Recompiled/total?style=for-the-badge&labelColor=150c2e&color=3fbf7f&label=downloads" alt="Total downloads"></a>
  <img src="https://img.shields.io/badge/platform-Windows_x64-4a7dff?style=for-the-badge&labelColor=150c2e" alt="Platform: Windows x64">
  <a href="LICEN%C3%87AS.md"><img src="https://img.shields.io/badge/license-MIT_%2B_GPL--3.0-e8233f?style=for-the-badge&labelColor=150c2e" alt="Licenses"></a>
</p>

<p align="center"><b>English</b> · <a href="README.pt-BR.md">Português (Brasil)</a> · <a href="https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases">Releases</a> · <a href="CHANGELOG.md">Changelog</a></p>

An unofficial, fan-made Windows version of the PlayStation 2 fighting game *Konjiki no Gash Bell!! Yuujou Tag Battle 2*. The game's code is translated ahead of time into a native Windows program, on your own computer, from **your own original copy**.

> [!IMPORTANT]
> **This project contains no game files.** No disc image, BIOS, game executable, textures, music or translations. Without your own copy of the supported version, there is nothing to play.

## What is a static recompilation?

A PS2 program is written for a processor your PC does not have. An emulator translates it while you play. A static recompilation translates it **once, beforehand**, and produces a regular Windows program.

This project is a **hybrid**, and it is fair to say so: the main processor code is recompiled, while graphics, sound and input/output chips are still emulated (the graphics part is PCSX2's renderer).

## Features

| | |
|---|---|
| **Launcher** | English, Portuguese and Japanese; keyboard, mouse or controller |
| **Widescreen** | 16:9 in fights and menus, or the original 4:3 |
| **Resolution** | internal image from 1280×896 up to 3840×2688 |
| **Optional remaster** | high resolution textures generated on your PC from your copy |
| **Controls** | × / A confirms and ○ / B goes back, and the screens show it that way |
| **Two players** | local versus with two controllers |
| **Lightweight** | the installer is about 0.8 MB; everything heavy is optional |

<p align="center">
  <img src="docs/images/launcher-home.jpg" alt="Launcher home screen" width="49%">
  <img src="docs/images/launcher-settings.jpg" alt="Launcher settings" width="49%">
</p>

## Requirements

| | |
|---|---|
| **Game** | your original copy of **SLPS-25479** (Japan, NTSC-J), as a disc image |
| **Image SHA-1** | `4e67651da723fbfd0cd06f8933093f11025a4c12` |
| **System** | Windows 11 64-bit (the only one tested) |
| **Graphics** | a DirectX 12 card |
| **Remaster only** | an NVIDIA card. Generation was tested on an RTX 4050 Laptop with 6 GB, 16 GB of RAM |

Other regions, including the Western *Zatch Bell! Mamodo Battles*, are different programs and do not work.

## Quick start

1. Download the **[installer](https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases/download/v0.0.10/MamodoBattlesRecompiled-v0.0.10-Setup.exe)** (0.8 MB).
2. Choose your own disc image of the game and the folder to install to.
3. If build tools are missing (Git, Python, CMake, Ninja, LLVM-MinGW), tick the box that lets it get them with winget. Windows may ask for permission.
4. Press **Install**. When it finishes, open the game from the shortcut and press **PLAY**.

The installer has no game files. It checks your copy, downloads the open-source base and builds the game on your PC. If it stops halfway, run it again and it reuses finished work. To remove the game, use Windows Settings → Apps; your saves stay.

> [!NOTE]
> The installer is **not digitally signed**, so Windows may warn about an unknown publisher. Download it only from this page. Its SHA-256 is in the release notes, and its source is in [`instalador/`](instalador).

<details>
<summary>Manual installation, without the installer</summary>

1. Download the kit from [Releases](https://github.com/yarlleyzin/Mamodo-Battles-Recompiled/releases) and extract it to a folder of its own.
2. Install the build tools, once. Open PowerShell and run:

   ```powershell
   winget install -e --id Git.Git
   winget install -e --id Python.Python.3.12
   winget install -e --id Kitware.CMake
   winget install -e --id Ninja-build.Ninja
   winget install -e --id MartinStorsjo.LLVM-MinGW.UCRT
   ```

3. Open a **new** PowerShell window in the kit's folder and point the script at your copy:

   ```powershell
   powershell -ExecutionPolicy Bypass -File preparar.ps1 -Iso "D:\path\to\your\game.iso"
   ```

   It checks your copy, downloads the open-source base and builds the game. This took 4 minutes on the test PC.
4. Open **`Mamodo Battles Recompiled.exe`** and press **PLAY**.

</details>

Your saves live in the `saves` folder. Removing or updating texture packs never touches it.

## Graphics profiles

Texture quality and internal resolution are **separate settings**. For example, you can play in 4K with the original PS2 textures and download nothing.

| Profile | Textures | Cards | Default internal image |
|---|---|---|---|
| **Original** | PS2 | PS2 | 1920×1344 |
| **Remastered HD** | high resolution | 1536×1536 | 1920×1344 |
| **Ultimate 4K** | high resolution | 3072×3072 | 3840×2688 |

Choose a remastered profile and the launcher shows the download, the space needed and your free space. **Nothing is downloaded until you press "Download and prepare"**, and you can pause, resume, update or remove a pack.

<p align="center"><img src="docs/images/launcher-remaster.jpg" alt="Remaster window in the launcher" width="70%"></p>

The download contains only open-source tools and AI models, never game textures. The remastered images are produced on your PC and stay there.

### Real sizes

Measured, in the units Windows shows.

| | Download | On disk |
|---|---|---|
| Installer | 0.8 MB | |
| Basic installation (Original) | build tools and open-source base | about 1.7 GB, including 1.2 GB of your disc image |
| Remastered HD | 2.7 GB of tools and models | 1.0 GB |
| Ultimate 4K, added to Remastered HD | nothing more, if the tools are still cached | + 0.9 GB |

Preparing the packs temporarily needs about 14 GB for Remastered HD, or 17 GB for both. The launcher can delete it afterwards. Ultimate stores only the extra layer of the cards and reads the rest from the HD pack, so nothing is saved twice.

## Settings

| Setting | Options |
|---|---|
| Graphics | Original, Remastered HD, Ultimate 4K |
| Internal resolution | Automatic, 1280×896, 1920×1344, 2560×1792, 3840×2688 |
| Display | Fullscreen, Window |
| Aspect ratio | 16:9, 4:3 |
| VSync | Default, On, Off |

**Languages.** The launcher speaks English, Brazilian Portuguese and Japanese. The game itself runs **in Japanese**: translations are derived from the original script and are not distributed here.

**Controllers.** Controllers supported by SDL2 are detected automatically, and a second one becomes player 2. In the game, press <kbd>F1</kbd> to see or change the controls. The DualSense and Xbox button pictures are not in the public kit.

## Performance

Measured with v0.0.8 in training mode for about 30 seconds, fullscreen at 1920×1080, 16:9, on an RTX 4050 Laptop. One run per profile:

| Profile | Average | 1% low | Slowest frame | Graphics card load |
|---|---|---|---|---|
| Original | 60.0 FPS | 59.6 | 17.0 ms | 31% |
| Remastered HD | 60.0 FPS | 59.7 | 16.9 ms | 30% |
| Ultimate 4K | 59.8 FPS | 59.3 | 16.9 ms | 31% |

60 FPS is the game's own speed. In earlier versions, 2 of 10 runs had isolated slow frames. Other game modes and other computers have not been measured.

## FAQ

**Can you send me the game?** No. Please don't ask for or share game files here.

**Is it an emulator?** Partly. See [What is a static recompilation?](#what-is-a-static-recompilation)

**Do I need the remaster?** No. The Original profile is complete and works on its own.

**Why do I have to build it?** The finished program contains the game's code, so it cannot be distributed. Your PC builds it from your copy.

**Does the remaster work on AMD or Intel graphics?** Generating the textures needs an NVIDIA card. The Original profile does not, but it has only been tested on NVIDIA.

**The launcher says my copy is not supported.** Compare the SHA-1 of your image with the one in [Requirements](#requirements).

## Known issues

- The game's movies stay at their original resolution.
- The first run may stutter while the graphics card prepares.
- In the kit's remastered profiles, the few images with changed buttons stay at the original resolution.
- Not yet verified: physical controllers, sound checked by ear, the complete story mode, and installation on a PC that never had the project.

## Roadmap to 1.0

- [ ] Installation test on a clean PC
- [ ] Complete remaster generated from zero and timed
- [ ] Physical controllers, sound and full story tested by people
- [ ] Performance measured in every mode
- [x] License chosen for the project's own code

## Credits

- [ps2-native-recomp](https://github.com/exoteric33/ps2-native-recomp): the recompiler and runtime this project is built on
- [PCSX2](https://pcsx2.net): graphics renderer
- [SDL](https://www.libsdl.org): window, sound and controllers
- [PyTorch](https://pytorch.org) and [spandrel](https://github.com/chaiNNer-org/spandrel): running the AI models
- [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN), PBRify Upscaler V4 and AnimeSharp: upscaling models

The logo, banner and launcher art are original to this project.

## Licenses and legal notice

Each component keeps its own license, listed in [LICENÇAS.md](LICEN%C3%87AS.md). The base and the renderer are GPL-3.0. The AnimeSharp model is for non-commercial use only (CC BY-NC-SA 4.0). The project's own code (launcher, scripts and texture generator) is under the [MIT license](LICENSE). MIT does not cover `release/runtime.patch` and `recursos/disc.py`, which come from the GPL-3.0 base, the logo and images, or anything from the game.

*Konjiki no Gash Bell!!*, *Zatch Bell!*, their characters, names, music and images belong to their respective owners. This is a non-commercial fan project, not affiliated with or endorsed by them, nor by Sony. "PlayStation" is a trademark of Sony Interactive Entertainment.
