<div align="center">

# GlowUp

**Your Windows 11 PC, with a brand-new look.**<br>
A menu bar, a Dock, a notch, liquid glass, widgets and your iPhone linked, inspired by the Mac.<br>
It is still your Windows: same apps, same files, nothing deleted. One double-click to undo.

[![Before and after: a regular Windows 11 laptop turns into GlowUp, then back again](docs/glowup.webp)](docs/glowup.mp4)

*Filmed on a real Windows 11 laptop, with the first version. Click it for the [full-quality video](docs/glowup.mp4).*

[Français](README.fr.md) · [Install](#install) · [What changes](#what-changes) · [Wallpapers](docs/wallpapers.md) · [Undo](#undo) · [Questions](#questions)

</div>

## In short

- **What is it?** A small free program that changes how Windows 11 *looks*. It does not replace Windows.
- **Who is it for?** Anyone who finds their PC a bit dull, even an old or modest one. It was made on a basic office laptop (Core i3, 1366×768).
- **Is it heavy?** No. The program is about 1 MB. On this small Core i3, at rest, it takes less than 1 % of the processor and about 200 MB of memory. A little more while a glass panel is open.
- **Is it safe for my PC?** It installs no driver and changes no Windows file. It asks for no administrator rights, unless you link a phone (one firewall permission) or change the name on the PIN page. All the code is here for anyone to read.
- **Can I go back?** Yes, any time, with a double-click.

![Before: a regular Windows 11 desktop. After: the same PC with GlowUp](docs/before-after.png)

## Install

1. Download [**GlowUp.zip**](https://github.com/DigitalEliteSites/glowup/releases/latest/download/GlowUp.zip).
2. Unzip it in a folder you will keep, for example `Documents\GlowUp`.
3. Double-click **`install.cmd`**.

GlowUp starts right away, then opens by itself with Windows. Before changing anything, it saves your wallpaper, your pointer and your lock screen.

> **Windows shows a blue warning?** That is normal for a small free program without a paid certificate. Click *More info*, then *Run anyway*. Nothing is hidden: `install.cmd` builds the program on your own PC, in a few seconds, from the code you can read here.

**Already have GlowUp?** Unzip the new version into the same folder, replace the files, then double-click `install.cmd`. Your settings stay.

**You need:** Windows 11, 64-bit.

## What changes

![The desktop with GlowUp: menu bar, notch, widgets, control center and Dock](docs/en/desktop.webp)

| | |
|---|---|
| **Menu bar** | At the top: the name of the app you are using, with menus that really control it. |
| **Dock** | Your favorite apps at the bottom. Icons grow under the pointer, and minimized windows wait there as live thumbnails. |
| **Red, yellow, green buttons** | On your windows, File Explorer and Settings included. Red closes, yellow minimizes, green goes full screen. |
| **Control center** | Wi-Fi, Bluetooth, brightness, sound, dark mode. Move the controls around as you like. |
| **Liquid Glass** | Panels are made of glass: their edges bend what is behind them, live. A slider sets how clear they are. |

### The notch, or the Dynamic Island

Both are here, you choose. Right-click it to switch from one to the other.

![The notch: music, Bluetooth, volume, charging, notifications and calls. The Dynamic Island: music, volume, timer](docs/en/notch.webp)

### Your iPhone and your PC, together

Take a photo on the iPhone, it lands on the PC. Copy a text on one, paste it on the other. No app to install on the phone.

![Linking an iPhone in three steps: scan the code, compare the number, receive](docs/en/iphone.webp)

GlowUp menu → **GlowUp Settings** → **iPhone**. Each PC makes its own random code, and each phone gets its own key: nobody else sees your photos.

### Right-click

Clear and tidy, on files and on the desktop. *More Windows Options…* brings back the original menu.

![The right-click menus, on a file and in a folder](docs/en/menus.webp)

### Wallpapers

GlowUp paints its own, at the size of your screen. **Surprise Me** makes one nobody has seen before, and a short code lets you share it. [**See them all, and where to find the Mac ones**](docs/wallpapers.md)

![Twelve wallpapers painted by GlowUp: tubes, silk, glass rings, mountains](docs/en/wallpapers.webp)

### Widgets

Weather, calendar, clocks, music, photos, to-do list, notes, countdown, battery and more. Three sizes, several colors. Right-click the desktop → **Edit Widgets…**

![Choosing widgets](docs/en/widgets.webp)

### Signing in

![Hello when you sign in, and the lock screen with a name](docs/en/hello.webp)

The clock on the lock screen and the PIN page are still the ones from Windows.

### Every window at once

Push the pointer into the bottom-right corner, or <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd>.

![Every open window at once](docs/en/windows.webp)

## And what the pictures don't show

| | |
|---|---|
| **Search** | <kbd>Alt</kbd> <kbd>Space</kbd>: apps, files, actions, quick sums, and what you copied. |
| **Touchpad gestures** | Three fingers up: every window. Down: the windows of this app. Sideways: the next desktop. Pinch with four fingers: all your apps; spread them: the desktop. Turn them on in **GlowUp Settings** → **Touchpad**, then sign in again. |
| **Screenshots** | <kbd>Print Screen</kbd>: an area, a window with its round corners, or the whole screen. A thumbnail lands in the bottom-right corner. |
| **Switching apps** | <kbd>Alt</kbd> <kbd>Tab</kbd> shows a row of apps, like on a Mac. |
| **Quick look** | <kbd>Space</kbd> on a file: see what is inside without opening it. |
| **Icons** | Light, dark, clear or tinted. They follow dark mode. |
| **Green and orange dots** | An app is using your camera (green) or your microphone (orange): you see it right away. |
| **Private apps** | For a private messenger: the notification shows, never the name or the message. |
| **Hot corners** | Push the pointer into the bottom-left corner for all your apps, the bottom-right corner for all your windows. |

Almost everything can be turned on or off in the menu bar: GlowUp menu → **GlowUp Settings**.

## Undo

Double-click **`uninstall.cmd`**. Your wallpaper, pointer, lock screen and taskbar come back as they were. You can then delete the folder.

## Questions

<details>
<summary><b>Where did my taskbar go?</b></summary>

GlowUp tucks it away to make room for the Dock, using Windows' own "automatically hide the taskbar" setting. Press <kbd>Windows</kbd> <kbd>T</kbd> to see it. It comes back when GlowUp closes.
</details>

<details>
<summary><b>Does it collect anything about me?</b></summary>

No. No account, no ads, no statistics.

- **Internet:** GlowUp contacts one service, [Open-Meteo](https://open-meteo.com), for the weather in the city you choose, or to find a city you type. If you start a web search, your browser opens Google.
- **Notifications:** they are read on your PC to be shown, and go nowhere else.
- **Your name:** nothing is taken from Windows. It only shows if you type it yourself.
- **Your folder:** `app` holds your settings and the keys of your phones. Don't share it; to show GlowUp to a friend, send them the link to this page.
</details>

<details>
<summary><b>Could someone take my photos with the iPhone code?</b></summary>

- The code is random on every PC. It works once and expires after 15 minutes.
- The phone and the PC show the same number, and you are the one who says yes on the PC.
- Each phone gets its own key, which works only on that phone. You can forget it with one click.
- Everything goes through your Wi-Fi, nothing over the Internet. On an unknown Wi-Fi, the door stays closed.

**Good to know:** on your Wi-Fi, the exchange is not encrypted. Use it at home, not on a café's Wi-Fi.
</details>

<details>
<summary><b>Will it work on my PC?</b></summary>

So far it has been tested on one PC: Windows 11 Pro, 1366×768 at 100 % display scaling, one screen. With larger scaling it should work but look slightly soft, and it only dresses the main screen. The phone link was tried with an iPhone, not with an Android phone. If something looks wrong, [tell us](https://github.com/DigitalEliteSites/glowup/issues) with your screen size and a picture.
</details>

<details>
<summary><b>Why are the colored buttons on the right?</b></summary>

Because many Windows apps put their tabs or menus on the left. A few apps draw their own title bar or menus (the right-click menu inside Chrome, for example): GlowUp cannot change those.
</details>

<details>
<summary><b>What can I set up?</b></summary>

Most settings are in the menu bar: GlowUp menu → **GlowUp Settings**. A few more live in `app/reglages.txt`, one `name=value` per line (close GlowUp before editing):

| Line | Effect |
|---|---|
| `langue=en` | Language: `en` or `fr`. By default, the language of Windows. |
| `prenom=Alex` | The name shown under "hello" and on the lock screen. |
| `galerie=D:\Wallpapers` | Folder of the wallpaper gallery. Two pictures named `Lake - day` and `Lake - night` switch by themselves. |

For your own logo in the menu bar or your own File Explorer icon, put `marque.txt` (an SVG path on a 24×24 grid) or `explorateur.png` (128×128) in `app/perso/`.
</details>

## Take part

Ideas, bug reports and code are welcome. You may use it, change it and share it. The code is C# 5 / WPF in [`src/`](src), one file per part of the desktop, with names and comments in French; `build.cmd` compiles it with the compiler already inside Windows. To add a language, start from [`src/Langue.cs`](src/Langue.cs).

If GlowUp makes your PC nicer to open, a ⭐ helps other people find it.

## License

[MIT](LICENSE). The [Inter](https://rsms.me/inter/) typeface is included under the [SIL Open Font License](app/polices/LICENCE-Inter.txt).

GlowUp is an independent project, not affiliated with or endorsed by Apple or Microsoft. It contains no Apple artwork. Mac is a trademark of Apple Inc.; Windows is a trademark of Microsoft Corporation.
