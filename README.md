<div align="center">

# GlowUp

**Your Windows 11 PC, with a brand-new look.**<br>
A menu bar, a Dock, a notch, widgets and smooth animations, inspired by the Mac.<br>
It is still your Windows: same apps, same files, nothing deleted. One double-click to undo.

[![Before and after: a regular Windows 11 laptop turns into GlowUp, then back again](docs/glowup.webp)](docs/glowup.mp4)

*Filmed on a real Windows 11 laptop. Click it for the [full-quality video](docs/glowup.mp4).*

[Français](README.fr.md) · [Install](#install) · [What changes](#what-changes) · [Undo](#undo) · [Questions](#questions)

</div>

## In short

- **What is it?** A small free program that changes how Windows 11 *looks*. It does not replace Windows.
- **Who is it for?** Anyone who finds their PC a bit dull, even an old or modest one. It was made on a basic office laptop (Core i3, 1366×768).
- **Is it heavy?** No. The program is under 500 KB and uses a few percent of one processor core.
- **Is it safe for my PC?** It needs no administrator rights, installs no driver, and changes no Windows file. All the code is here for anyone to read.
- **Can I go back?** Yes, any time, with a double-click.

![Before: a regular Windows 11 desktop. After: the same PC with GlowUp](docs/before-after.png)

## Install

1. Download [**GlowUp.zip**](https://github.com/DigitalEliteSites/glowup/releases/latest/download/GlowUp.zip).
2. Unzip it in a folder you will keep, for example `Documents\GlowUp`.
3. Double-click **`install.cmd`**.

GlowUp starts right away, then opens by itself with Windows. Before changing anything, it saves your wallpaper, your pointer and your lock screen.

> **Windows shows a blue warning?** That is normal for a small free program without a paid certificate. Click *More info*, then *Run anyway*. Nothing is hidden: `install.cmd` builds the program on your own PC, in a few seconds, from the code you can read here.

**You need:** Windows 11, 64-bit.

## What changes

| | |
|---|---|
| **Menu bar** | At the top: the name of the app you are using, with menus that really control it. Battery, Wi-Fi, time. |
| **Dock** | Your favorite apps at the bottom. Icons grow under the pointer, and minimized windows wait there as live thumbnails. |
| **Notch** | Point at it: music player, calendar, timer, and a shelf to park files for later. |
| **Red, yellow, green buttons** | On your windows. Red closes, yellow sends the window into the Dock, green goes full screen or tiles your windows. |
| **Widgets** | 13 to choose from: weather, calendar, world clocks, music, photos, to-do list, notes, countdown, battery and more. Three sizes, several colors. Right-click the desktop → **Edit Widgets…** |
| **All windows** | See everything you have open at once: push the pointer into the bottom-right corner, or <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd>. |
| **Search** | <kbd>Alt</kbd> <kbd>Space</kbd>: find an app or a file, or do a quick sum. |
| **Quick look** | <kbd>Space</kbd> on a file: see what is inside without opening it. |
| **Control center** | Wi-Fi, Bluetooth, brightness, sound, dark mode, in one place. |
| **Wallpaper** | Gentle moving waves that follow the time of day, or your own photos. |

![Point at the notch for music, a calendar and a timer](docs/notch.png)

![Every open window at once](docs/windows.png)

![Choosing widgets](docs/widgets.png)

## Undo

Double-click **`uninstall.cmd`**. Your wallpaper, pointer, lock screen and taskbar come back as they were. You can then delete the folder.

## Questions

<details>
<summary><b>Where did my taskbar go?</b></summary>

GlowUp tucks it away to make room for the Dock, using Windows' own "automatically hide the taskbar" setting. Press <kbd>Windows</kbd> <kbd>T</kbd> to see it. It comes back when GlowUp closes.
</details>

<details>
<summary><b>Does it collect anything about me?</b></summary>

No. No account, no ads, no statistics. GlowUp contacts one service, [Open-Meteo](https://open-meteo.com), to show the weather for the city you choose, or to find a city you type for a clock. Remove the weather widget and nothing is sent.
</details>

<details>
<summary><b>Will it work on my PC?</b></summary>

So far it has been tested on one PC: Windows 11 Pro, 1366×768 at 100 % display scaling, one screen. With larger scaling it should work but look slightly soft, and it only dresses the main screen. If something looks wrong, [tell us](https://github.com/DigitalEliteSites/glowup/issues) with your screen size and a picture.
</details>

<details>
<summary><b>Why are the colored buttons on the right?</b></summary>

Because many Windows apps put their tabs or menus on the left. <kbd>Alt</kbd> <kbd>Tab</kbd> and the <kbd>Windows</kbd> key also keep working as usual.
</details>

<details>
<summary><b>What can I set up?</b></summary>

Most settings are in the menu bar: GlowUp menu → **GlowUp Settings**. A few more live in `app/reglages.txt`, one `name=value` per line (close GlowUp before editing):

| Line | Effect |
|---|---|
| `langue=en` | Language: `en` or `fr`. By default, the language of Windows. |
| `prenom=Alex` | The name shown under "hello". |
| `galerie=D:\Wallpapers` | Folder of the wallpaper gallery. Two pictures named `Lake - day` and `Lake - night` switch by themselves. |

For your own logo in the menu bar or your own File Explorer icon, put `marque.txt` (an SVG path on a 24×24 grid) or `explorateur.png` (128×128) in `app/perso/`.
</details>

## Take part

Ideas, bug reports and code are welcome. You may use it, change it and share it. The code is C# 5 / WPF in [`src/`](src), one file per part of the desktop, with names and comments in French; `build.cmd` compiles it with the compiler already inside Windows. To add a language, start from [`src/Langue.cs`](src/Langue.cs).

If GlowUp makes your PC nicer to open, a ⭐ helps other people find it.

## License

[MIT](LICENSE). The [Inter](https://rsms.me/inter/) typeface is included under the [SIL Open Font License](app/polices/LICENCE-Inter.txt).

GlowUp is an independent project, not affiliated with or endorsed by Apple or Microsoft. It contains no Apple artwork. Mac is a trademark of Apple Inc.; Windows is a trademark of Microsoft Corporation.
