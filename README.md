<div align="center">

# GlowUp

**Your Windows 11 PC, with a brand-new look.**<br>
A menu bar, a Dock, an island that reacts, liquid glass, widgets, your earbuds and your iPhone linked, inspired by the Mac.<br>
It is still your Windows: same apps, same files, nothing deleted. One double-click to undo.

<a href="docs/glowup-3.mp4?raw=true"><img src="docs/glowup-3.webp" width="360" alt="GlowUp 3 in 22 seconds: the Dynamic Island, the earbuds and headphones cards, a photo sent from an iPhone, a timer started by voice, and the wallpapers"></a>

*GlowUp 3 in 22 seconds, with words in French. Click it to download the [video with sound](docs/glowup-3.mp4?raw=true) (8 MB).*<br>
*Jarvis, the assistant you see in it, is my own and is [not in the download](#what-about-ai).*

[Français](README.fr.md) · [Install](#install) · [What changes](#what-changes) · [What about AI?](#what-about-ai) · [Wallpapers](docs/wallpapers.md) · [Undo](#undo) · [Questions](#questions)

</div>

## In short

- **What is it?** A small free program that changes how Windows 11 *looks*. It does not replace Windows.
- **Who is it for?** Anyone who finds their PC a bit dull, even an old or modest one.
- **Is it heavy?** The program is under 3 MB. Count on about 300 MB of memory while it runs.
- **Is it safe for my PC?** It installs no driver and changes no Windows file. It asks for no administrator rights, unless you link a phone (one firewall permission) or change the name on the PIN page. All the code is here for anyone to read.
- **Can I go back?** Yes, any time, with a double-click.

![Before: a regular Windows 11 desktop. After: the same PC with GlowUp](docs/before-after.png)

<div align="center">

**The same change, on video**

[![Before and after: a regular Windows 11 laptop turns into GlowUp, then back again](docs/glowup.webp)](docs/glowup.mp4?raw=true)

*Filmed on a real Windows 11 laptop, with the first version. Click it to download the [full-quality video](docs/glowup.mp4?raw=true) (3 MB).*

</div>

## Install

1. Download [**GlowUp.zip**](https://github.com/DigitalEliteSites/glowup/releases/latest/download/GlowUp.zip).
2. Unzip it in a folder you will keep, for example `Documents\GlowUp`.
3. Double-click **`install.cmd`**.

GlowUp starts right away, then opens by itself with Windows. Before changing anything, it saves your wallpaper, your pointer and your lock screen.

> **Windows shows a blue warning?** That is normal for a small free program without a paid certificate. Click *More info*, then *Run anyway*. Nothing is hidden: `install.cmd` builds the program on your own PC, in a few seconds, from the code you can read here.

**Already have GlowUp?** Unzip the new version into the same folder, replace the files, then double-click `install.cmd`. Your settings stay.

**You need:** Windows 11, 64-bit.

## What changes

![The desktop with GlowUp: menu bar, Dynamic Island, widgets, Control Center and Dock](docs/en/desktop.webp)

| | |
|---|---|
| **Menu bar** | At the top: the name of the app you are using, with menus that really control it. |
| **Dock** | Your favorite apps at the bottom. Icons grow under the pointer, and minimized windows wait there as live thumbnails. |
| **Red, yellow, green buttons** | On your windows, File Explorer included. Red closes, yellow minimizes, green goes full screen. |
| **Liquid Glass** | Panels are made of glass: their edges bend what is behind them, live. You set the tint, from clear to tinted. |

### The Dynamic Island, or the notch

Music, a timer, a photo coming in, a call, charging: it grows when something happens, then folds away. Pull it sideways to change track. Right-click it to switch from the island to the notch.

![The Dynamic Island with music, timer, volume and notifications, and the notch](docs/en/island.webp)

### Your earbuds say hello

When they connect, a small glass card shows up with their picture and their battery. Connecting or disconnecting takes one click, and you can give them any name you like.

In **System Settings…** → **Bluetooth**, pick the picture that looks like yours: earbuds with or without tips, black or white headphones.

![The earbuds card with the battery of each side and of the case, the cards of black and white headphones, and the Bluetooth list](docs/en/earbuds.webp)

The battery of each earbud shows when the earbuds share it (AirPods do). For others, you get a single battery level, or none.

### Your iPhone and your PC, together

Take a photo on the iPhone, it lands on the PC. Copy a text on one, paste it on the other. No app to install on the phone.

![Linking an iPhone in three steps: scan the code, compare the number, receive](docs/en/iphone.webp)

GlowUp menu → **System Settings…** → **General** → **Sharing with iPhone**. Each PC makes its own random code, and each phone gets its own key: nobody else sees your photos.

### Settings, rebuilt from scratch

Wi-Fi, Bluetooth, battery, display, sound, mouse, storage, updates and more. Everything is in one place, searchable, without going through Windows Settings. One exception: the permission to read notifications, which Windows only grants on its own page.

![GlowUp settings, in light and dark](docs/en/settings.webp)

### Control Center, calendar and Activity Monitor

Build your own Control Center: add, move and resize the controls. Click the clock for the calendar and your notifications. An app is stuck? Activity Monitor shows you which one, and lets you close it.

![Three glass panels: Control Center, the calendar with notifications, and Activity Monitor](docs/en/panels.webp)

### Search and right-click

<kbd>Alt</kbd> <kbd>Space</kbd> opens Spotlight: apps, files, actions and quick sums. The right-click menu is clear and tidy. *More Windows Options…* brings back the original one.

![Spotlight, and the right-click menus on a file and in a folder](docs/en/menus.webp)

### Widgets

Weather, calendar, clocks, music, photos, to-do list, notes, countdown, battery and more. Three sizes, four styles. Right-click the desktop → **Edit Widgets…**

![Choosing widgets](docs/en/widgets.webp)

### Wallpapers

GlowUp paints its own, at the size of your screen. **Surprise Me** makes one nobody has seen before, and a short code lets you share it. [**See them all, and where to find the Mac ones**](docs/wallpapers.md)

![Twelve wallpapers painted by GlowUp: tubes, silk, glass rings, mountains](docs/en/wallpapers.webp)

### Signing in

![Hello when you sign in, and the lock screen with a name](docs/en/hello.webp)

The clock on the lock screen and the PIN page are still the ones from Windows.

### Every window at once

Push the pointer into the bottom-right corner, or <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>↑</kbd>.

![Every open window at once](docs/en/windows.webp)

## What about AI?

I built my own: a personal agent, plugged into my own GlowUp. I call it Jarvis, sometimes Sara. I say its name, it answers out loud, opens my apps, writes, searches, and asks me before it sends anything.

![My personal agent: a conversation, a timer started by voice, and a message waiting for a yes before it is sent](docs/en/ai.webp)

**It is not in the download.** It is made for me and runs on my keys, so it stays home. GlowUp ships without AI: nothing listens to you, and nothing is sent.

**But you can build yours**, and its spot is ready:

1. Open [`src/IA.cs`](src/IA.cs) and give it a name.
2. Fill in the two functions: `Appeler`, when you call it, and `Demander`, when you ask it something in Spotlight. Plug in whatever you like: an AI running on your PC, a service with your key, or a simple program.
3. Set `Prete` to `true`, then double-click `install.cmd`.

Its icon joins the menu bar, and a double tap on <kbd>Ctrl</kbd> calls it. Keep your key in a separate file, never in code you share.

Never coded before? Give `src/IA.cs` to an AI that can code, and explain what you want.

## And what the pictures don't show

| | |
|---|---|
| **Touchpad gestures** | Three fingers up: every window. Down: the windows of this app. Sideways: the next desktop. Pinch with four fingers: all your apps; spread them: the desktop. Turn them on in **System Settings…** → **Trackpad**, then sign in again. |
| **Screenshots** | <kbd>Print Screen</kbd>: an area, a window with its round corners, or the whole screen. A thumbnail lands in the bottom-right corner. |
| **Switching apps** | <kbd>Alt</kbd> <kbd>Tab</kbd> shows a row of apps, one icon each. |
| **Quick look** | <kbd>Space</kbd> on a file: see what is inside without opening it. |
| **Emoji** | A palette with a search box. Click one, it lands where you were typing. |
| **Song lyrics** | One line at a time, in step with the music, when you open the player at the top of the screen. Off by default. |
| **Clipboard** | Your last 25 copies, ready in Spotlight. Turn it on in **System Settings…** → **Spotlight**. |
| **Icons** | Light, dark, clear or tinted. They follow dark mode. |
| **Green and orange dots** | An app is using your camera (green) or your microphone (orange): you see it right away. |
| **Private apps** | For a private messenger: the notification shows, never the name or the message. |
| **Hot corners** | Push the pointer into a corner of the screen: all your apps, all your windows… You choose. |

Almost everything can be turned on or off in the menu bar: GlowUp menu → **System Settings…**

## Undo

Double-click **`uninstall.cmd`**. Your wallpaper, pointer, lock screen and taskbar come back as they were. You can then delete the folder.

Just want a break? GlowUp menu → **Quit GlowUp** gives you Windows back as it was. <kbd>Ctrl</kbd> <kbd>Alt</kbd> <kbd>G</kbd> brings it back.

## Questions

<details>
<summary><b>Where did my taskbar go?</b></summary>

GlowUp tucks it away to make room for the Dock, using Windows' own "automatically hide the taskbar" setting. Press <kbd>Windows</kbd> <kbd>T</kbd> to see it. It comes back when GlowUp closes.
</details>

<details>
<summary><b>Does it collect anything about me?</b></summary>

No. No account, no ads, no statistics.

- **Internet:** GlowUp contacts [Open-Meteo](https://open-meteo.com) for the weather in the city you choose, or to find a city you type. If you turn on song lyrics, the title and the artist go to [lrclib.net](https://lrclib.net). That is all. If you start a web search, your browser opens Google.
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

So far it has been tested on a single Windows 11 laptop, with the display at 100 % scaling. With larger scaling it should work but look slightly soft, and screenshots go through the Windows tool. It only dresses the main screen. The phone link was tried with an iPhone, not with an Android phone. If something looks wrong, [tell us](https://github.com/DigitalEliteSites/glowup/issues) with your screen size and a picture.
</details>

<details>
<summary><b>My antivirus blocks GlowUp, what should I do?</b></summary>

It happened once, with a test version: Windows Defender flagged it automatically, without matching anything specific. The program is built on your PC and has no paid certificate, so an antivirus does not know it. Don't turn yours off: [write to us](https://github.com/DigitalEliteSites/glowup/issues) with the name of the alert, and we will look into it.
</details>

<details>
<summary><b>Why are the colored buttons on the right?</b></summary>

Because many Windows apps put their tabs or menus on the left. A few apps draw their own title bar or menus (the right-click menu inside Chrome, for example): GlowUp cannot change those.
</details>

<details>
<summary><b>What can I set up?</b></summary>

Most settings are in the menu bar: GlowUp menu → **System Settings…** A few more live in `app/reglages.txt`, one `name=value` per line (close GlowUp before editing):

| Line | Effect |
|---|---|
| `langue=en` | Language: `en` or `fr`. By default, the language of Windows. |
| `prenom=Alex` | The name shown under "hello" and on the lock screen. |
| `galerie=D:\Wallpapers` | Folder of the wallpaper gallery. Two pictures named `Lake - day` and `Lake - night` switch by themselves. |

For your own logo in the menu bar or your own File Explorer icon, put `marque.txt` (an SVG path on a 24×24 grid) or `explorateur.png` (128×128) in `app/perso/`. Your own photos of earbuds or headphones work too, as PNG files with a transparent background: `ecouteurs-embouts.png` (earbuds with tips), `ecouteurs-sans.png` (without tips), `casque-noir.png` (black headphones), `casque-blanc.png` (white headphones).
</details>

## Take part

Ideas, bug reports and code are welcome. You may use it, change it and share it. Did you plug in your own AI? [Show it to us](https://github.com/DigitalEliteSites/glowup/issues).

The code is C# 5 / WPF in [`src/`](src), one file per part of the desktop, with names and comments in French; `build.cmd` compiles it with the compiler already inside Windows. To add a language, start from [`src/Langue.cs`](src/Langue.cs).

If GlowUp makes your PC nicer to open, a ⭐ helps other people find it.

## License

[MIT](LICENSE). The [Inter](https://rsms.me/inter/) typeface is included under the [SIL Open Font License](app/polices/LICENCE-Inter.txt).

GlowUp is an independent project, not affiliated with or endorsed by Apple or Microsoft. It contains no Apple artwork: the pictures of the earbuds and headphones, for example, were made for GlowUp. Mac, iPhone, AirPods and Dynamic Island are trademarks of Apple Inc.; Windows is a trademark of Microsoft Corporation.
