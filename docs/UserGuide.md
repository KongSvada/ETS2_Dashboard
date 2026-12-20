# ETS2_Dashboard – user guide

*[Norsk versjon](Bruksanvisning.md)*

Turns a tablet or phone into a button box, instrument cluster, map and PC control for **Euro Truck Simulator 2**, **American Truck Simulator** and **Farming Simulator 25**.

## 1. Install on the PC
1. Download **ETS2_Dashboard_x.y.z_Setup.exe** from <https://github.com/kongsvada/ETS2_Dashboard/releases>.
2. Double-click the file. Windows will probably show a blue box: "Windows protected your PC". That is normal for small programs like this (see [Why are there warnings?](#why-are-there-warnings) at the end). Click **More info → Run anyway**, and follow the wizard.
3. The program sits as a small truck icon next to the clock, and the control panel opens in your browser.

The program updates itself from GitHub when a new version is out.

## 2. Connect a tablet or phone (once)
The device must be on the **same Wi-Fi** as the PC. Scan the QR code in the control panel with the device's camera.

**Android (tablet or phone)**
1. Tap **Download the app**, and open the file when it has downloaded.
2. The first time, Android says it cannot install apps from this source. Tap **Settings**, turn on **Allow from this source**, and go back.
3. Tap **Install**. If Play Protect warns you, tap **Install anyway** (it may be under **More details**).
4. Tap **Open the app** and give the device a name, for example "Cab".

**iPad and iPhone**
1. Tap **Open the app page**. The app opens in Safari.
2. Tap **Share** (the square with an arrow) → **Add to Home Screen**.
3. Open ETS2_Dashboard from the Home Screen, type the six-digit code from the control panel and give the device a name.
4. If the screen locks while you play: **Settings → Display & Brightness → Auto-Lock → Never**.

After that the device connects by itself. Another device later: right-click the icon next to the clock → **Pair a new tablet or phone**.

The app knows whether it runs on a tablet or a phone. On a phone you get bigger buttons, with the tabs at the bottom (portrait) or on the left (landscape).

## 3. The pages
| Page | What it does |
|---|---|
| **Buttons** | Lights, indicators, horn, engine brake, cruise, camera and more. A button lights up when its function is on. |
| **Instruments** | Speedometer, rev counter, gear and gauges. The style follows the vehicle – tap **Style** to change it. |
| **PC** | Microphone, volume, audio output, Spotify, Discord, screenshots and status for disk, GPU and ping. |
| **Media** | Map with the next turn, arrival time and Spotify. Pinch with two fingers to zoom, double-tap to reset. |
| **Settings** | Profiles, name, language, start page, career and help. |

Alerts pop up by themselves: fines, speed cameras, low fuel, rest, cargo damage and toll gates.

**Language:** The app follows the device's language. Change it under **Settings → Tablets → Language** (Automatic, Norsk or English). The control panel on the PC has its own choice under **Settings**.

## 4. When a button presses the wrong key
If you have changed keys in the game, the buttons need the same keys.

- **Fetch from the game:** **Settings → Edit buttons → Fetch keys from the game** (on a phone: **More → Edit** on the profile). The program reads the keys you have set in the game and updates the buttons. The control panel on the PC has the same under **Keys**.
- **Set one key yourself:** In **Edit buttons**, tap **Press on PC** next to the button, then press the key (or key combination) on the PC keyboard. No need to hunt for the key on the on-screen keyboard.

Tip: If you changed keys while the game is running, it is safest to go to the main menu or quit the game before you fetch them, so they are saved.

## 5. Farming Simulator 25
1. The mod **FS25_ETS2Dashboard** installs itself when the program finds the game. Otherwise: right-click the icon next to the clock → **Install the FS25 mod**.
2. When you start or load a savegame in FS25: tick **ETS2_Dashboard** in the mod list.
3. Multiplayer: the host (or the server) must have the mod enabled. Players who join get it downloaded automatically.
4. Choose the **Gården** (farm) profile on the tablet. It has buttons for lights, work lights, implements, helper (AI), cruise and more, and the **Tractor** instrument style shows speed, revs, fuel and your implements.

## 6. If it does not work
- Is the truck icon next to the clock? If not: start **ETS2_Dashboard** from the Start menu.
- Is the device on the same Wi-Fi? Is the Windows network set to **Private**?
- Tap **Settings → Help → Reconnect**.
- No data from ETS2/ATS? Close the game, right-click the icon → **Reinstall the telemetry plugin**, and start the game again. Click OK on the "SDK" message the game shows at start.
- No data from FS25? Check that **ETS2_Dashboard** is ticked in the mod list for that savegame.
- **Switch audio output** lands on the wrong output, or you hear nothing? Open the control panel on the PC → **Audio outputs** and tick only the outputs you want to switch between, for example headphones and speakers. Virtual devices from programs such as Voicemod are left out by default. Some games keep the old output until they are restarted.
- The first time you drive with a job, the program reads the map from the game. It takes a few minutes before turn alerts appear.
- Still stuck? The program writes a log in `%APPDATA%\ETS2_Dashboard\logs`. Attach it when you report a problem at <https://github.com/kongsvada/ETS2_Dashboard/issues>.

## Requirements
- **PC:** Windows 10 or 11 (64-bit) and at least one of the games: Euro Truck Simulator 2, American Truck Simulator or Farming Simulator 25. 4 GB free memory the first time the map is read.
- **Device:** Android 8 or newer (tablet or phone), or iPad/iPhone with Safari. Other devices work in the browser.
- **Network:** PC and device on the same home network.
- **Optional:** Nvidia graphics card (GPU status), Spotify for PC, Discord (set the same hotkeys in Discord as in the control panel).

## Why are there warnings?
Big companies buy a certificate that shows who made a program. ETS2_Dashboard is a free hobby project and does not have one. So Windows and Android cannot check who made the files, and they warn you to be safe:
- **Windows** says "Windows protected your PC" and "Unknown publisher". Click **More info → Run anyway**.
- **Android** warns because the app does not come from Google Play. Turn on **Allow from this source**, and tap **Install anyway** if Play Protect asks.

The warning does not mean anything is wrong with the program. But since no signature shows who made the file, where you get it from matters:
- Get the installer **only** from <https://github.com/kongsvada/ETS2_Dashboard/releases>.
- Get the Android app from **your own PC** through the QR code in the control panel.
- Do not install files that others send you or post elsewhere. Someone may have changed them.

## Disclaimer
- ETS2_Dashboard is a free, open-source hobby project (MIT licence). It is provided "as is", without any warranty, and you use it at your own risk.
- The project is not affiliated with or endorsed by SCS Software or GIANTS Software. Game names and trademarks belong to their owners.
- The program installs a telemetry plugin in ETS2/ATS and a mod in Farming Simulator 25. They only read values from the game. As with every mod, FS25 notes in the savegame that the mod is in use. The plugin and the mod are removed when you uninstall the program.
- The buttons send ordinary key presses to the PC, just like a keyboard. Follow the rules of the servers and communities you play in.
- Everything stays on your home network. The program sends no information about you or your playing out of the house. It only contacts GitHub to check for updates (can be turned off in the control panel), and pings the address you chose for the ping reading.
- The play-time reminders are a help, not a lock.
