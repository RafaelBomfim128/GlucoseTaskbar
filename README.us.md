# Glucose Taskbar ![Program Icon](docs/images/GlucoseTaskbarEmoji.png)

Para uma versão deste README em português, clique no seguinte ícone: [![it](https://img.shields.io/badge/lang-pt-green.svg)](https://github.com/RafaelBomfim128/GlucoseTaskbar/blob/main/README.md)

![Screenshot of Main Interface](docs/images/interface-principal.png)

## What is Glucose Taskbar?

**Glucose Taskbar** is a program created by Rafael Assis to provide a mirror of blood glucose readings on Windows, next to or on top of the taskbar, using the Nightscout API. It was inspired by [Floating Glucose](https://github.com/dabear/FloatingGlucose), but since Floating Glucose ceased support (archived), and I needed additional functionalities specific to my use (including translation to my language, Portuguese), I decided to create my own program and make the code available, which allowed me to practice programming skills.

Currently, it supports translation for two languages: Portuguese (PT-BR) and English (EN-US).

What it offers:
- A [main interface](#main-interface) with the current glucose, trend arrow, delta, time of the last reading, insulin and carbs on board (IOB/COB) and phone and/or transmitter battery.
- A [latest readings](#latest-readings) window with a chart and a list.
- [Notifications](#notifications) for high and low glucose, stale data, low battery and sensor change.
- [Settings](#settings) with a dark theme and an "i" icon on every field explaining what it does.

It accepts Nightscout authentication tokens. It has been tested with:
- **Freestyle Libre 1 + MiaoMiao 2 + xDrip**;
- **xDrip with two phones** (a main phone and a follower uploading to the same Nightscout);
- **AndroidAPS with an insulin pump** (IOB, COB, battery and sensor age).

Other setups (Bubble, AiDEX, Dexcom, Loop, etc.) should work if they upload to Nightscout, but have not been tested. See [contributions](#contributions) if you want to help.

> **Disclaimer:** Glucose Taskbar is not a medical device and does not replace your meter, sensor or the advice of your healthcare team. Do not make treatment decisions based on it alone.

## Installation

### Microsoft Store (recommended)

<a href="https://apps.microsoft.com/detail/9PLXLMTH2788?hl=en-us&gl=US"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Download from the Microsoft Store"/></a>

Installs without the SmartScreen warning and updates automatically. After installing, open the program once from the Start menu.

To update, the program closes and reopens by itself. It waits while there is a full-screen game or video, an open window of the program or an alert on the screen. Up to version 1.2.3, updates are not installed while the program is open: close it from the right-click menu and, in the Microsoft Store, open *Downloads* and check for updates.

If you already use the installer version, the Store version offers to uninstall it the first time it opens, so the two don't run side by side.

### GitHub installer

Download the installer for the latest version from [Releases](https://github.com/RafaelBomfim128/GlucoseTaskbar/releases) and run the .exe file. The installer already includes .NET, so there is nothing else to install.

#### Windows SmartScreen Warning

The GitHub installer is not digitally signed yet, so Windows may show a warning when you run it. The Microsoft Store version does not show this warning.

**Only if the warning appears**, follow these steps:

1. Click **"More info"** in the warning.
2. Click **"Run anyway"**.

The source code is publicly available on GitHub, and the installers are built from it by GitHub Actions.

## How to Use

Using Glucose Taskbar is simple. Just enter your **Nightscout URL**, a **read permission token** (if required, created in the "Admin Tools" section in Nightscout), and save. Optionally, there are extra settings that can be configured, such as the target range, transparency, program size, notifications, etc.

By **right-clicking** on the program, more options will appear, such as **Latest readings**, **Settings**, moving it to a position on the screen and exiting the program. **Double-clicking** the program opens the latest readings, and that window also has a **Settings** button.

### How to Get a Token in Nightscout?

If your Nightscout is secure against intruders, it likely won't allow access to blood glucose values without a token. To obtain a token with read permissions, follow the steps below:

Click on **"Admin Tools"**.
![Captura de tela da obter-token-1](docs/images/obter-token-1.png)

Click on **"Add new Subject"**.
![Captura de tela da obter-token-2](docs/images/obter-token-2.png)

In "Name," type any name to represent this token. In "Roles," type **"readable"** (without quotes) and click **"Save"**.
![Captura de tela da obter-token-3](docs/images/obter-token-3.png)

Copy the value generated in the **"Access Token"** field. This will be your token to input into the application. Please, **DO NOT SHARE IT WITH THIRD PARTIES**.
![Captura de tela da obter-token-4](docs/images/obter-token-4.png)

## Main Interface

The interface shows: glucose value, trend arrow, delta, time of the last update, insulin and carbs on board (optional) and phone and/or transmitter battery (customizable in the settings). The glucose color follows the target range: green inside the target and yellow outside it.

By default, it stays on top of most programs. There is also an option in the settings that lets it sit on the taskbar and forces it to always stay in front, so most games keep showing your glucose, even in full screen.

While you use a game, video or another program in **full screen** on the same monitor, the program doesn't respond to the mouse: clicks go through it and reach the game. To move the program or open its menu, leave full screen or switch to another window (Alt+Tab).

## Latest Readings

Open it from the right-click menu or by double-clicking the program. It shows a chart of the last 3, 6, 12 or 24 hours, with the target range highlighted, and a list of readings with time, value, arrow and delta. Hover over the chart to see each reading. The **Settings** button opens the program's settings. At the bottom, a summary shows time in, below and above range, plus the average, minimum and maximum for the period.

![Screenshot of Latest readings](docs/images/latest-readings-en.png)

*(Images use made-up data.)*

## Notifications

Alerts appear on a card next to the program **without taking focus** from what you are doing (including games and videos), and can be snoozed or dismissed. They are all **off by default**: turn on the ones you want in the settings.

- **Urgent low**, **low** and **high**, each with its own threshold. Urgent low can only be snoozed for up to 15 minutes.
- **No new readings** for a given time.
- **Phone battery** and **transmitter battery** below a percentage.
- **Sensor change**: reminds you before the sensor ends (by default, 24 h and 2 h before). The sensor start comes from Nightscout; if it has no record, or the date is wrong, enter the start manually.
- An optional **sound** for alerts and a button to see how an alert looks.

![Screenshot of an alert](docs/images/alert-en.png)

## Settings

The settings are split into pages: **Connection**, **Display**, **Notifications**, **Advanced**, **Logs** and **About**. Every field has an **"i"** icon: hover to see a summary or click for the full explanation. The language can be changed at the bottom of the side menu.

![Screenshot of Settings](docs/images/settings-display-en.png)

### Connection
<table>
  <tr>
    <th>Field</th>
    <th>Explanation</th>
  </tr>
  <tr>
    <td>Nightscout URL</td>
    <td>URL (website) used to access Nightscout.</td>
  </tr>
  <tr>
    <td>Token or API Secret</td>
    <td>Token with read permission, used for authentication on protected Nightscout instances. Leave it blank if your Nightscout is open for reading.</td>
  </tr>
</table>
<br>

### Display
<table>
  <tr>
    <th>Field</th>
    <th>Explanation</th>
  </tr>
  <tr>
    <td>Target range</td>
    <td>Minimum and maximum target glucose. Sets the glucose color (green inside the target and yellow outside it) and the range highlighted on the chart.</td>
  </tr>
  <tr>
    <td>Show insulin and carbs on board (IOB/COB)</td>
    <td>Shows the insulin and carbs on board calculated by Nightscout (AndroidAPS, Loop or Careportal treatments). Old values are shown struck through.</td>
  </tr>
  <tr>
    <td>Battery shown</td>
    <td>Transmitter, Phone (default), Both or None. "Transmitter" is for those who use an external transmitter, such as MiaoMiao or Bubble.</td>
  </tr>
  <tr>
    <td>Phone shown</td>
    <td>When more than one phone uploads to the same Nightscout (for example, a main phone and a follower), choose which battery to show. "Automatic" identifies the main phone.</td>
  </tr>
  <tr>
    <td>Opacity</td>
    <td>Transparency of the program, letting you see what is behind it.</td>
  </tr>
  <tr>
    <td>Program size</td>
    <td>Scale of the main interface, which can be increased or decreased.</td>
  </tr>
</table>
<br>

### Notifications

See the [Notifications](#notifications) section.

![Screenshot of notification settings](docs/images/settings-notifications-en.png)

### Advanced
<table>
  <tr>
    <th>Field</th>
    <th>Explanation</th>
  </tr>
  <tr>
    <td>Refresh interval</td>
    <td>Time (in seconds) between data fetches from Nightscout. Note: this does NOT mean your glucose will be read by the sensor at this interval (that is up to the sensor and transmitter).</td>
  </tr>
  <tr>
    <td>Fetch faster when glucose changes quickly</td>
    <td>Fetches data every 10 seconds while glucose is rising or falling quickly, instead of using the refresh interval.</td>
  </tr>
  <tr>
    <td>Force always on top, including over the taskbar</td>
    <td>Keeps the program in front of most others, including the taskbar and borderless full-screen games. The program comes back to the front as soon as another window is activated, without stealing focus.</td>
  </tr>
  <tr>
    <td>Open when Windows starts</td>
    <td>Starts the program with Windows.</td>
  </tr>
</table>
<br>

### Logs

Lets you view the logs the program emits and save them to attach to an Issue (see [issues](#issues)).

### About

Program version, license and a link to the documentation.

## Next Steps

- Digital signature for the GitHub installer, to remove the SmartScreen warning.
- Tested support for more sensors and transmitters, with help from users (see [contributions](#contributions)).

## Contributions

There are 2 main ways to contribute:
- Developers can submit Pull Requests with improvements, and if I find them suitable, I may include them in the repository.
- If you are not a developer, don't worry, your contribution is still very welcome! If you use a combination of sensor, transmitter and app different from the [ones already tested](#what-is-glucose-taskbar), you can help by providing data so I can adapt the program to those platforms. In short, I will need the Nightscout link and a read-only token, which can (and should) be removed from the Nightscout settings once testing is complete.

## Issues

In case of technical issues, open an Issue describing the problem, export the logs using the "Save logs" button, and attach them to the Issue. Please also include screenshots and as much information as possible. If you need to share confidential information (such as tokens or your Nightscout URL), please **DO NOT include it here**. Instead, contact me directly at rafael.developer150@gmail.com.

## Privacy and Data Security

This program was developed with user privacy as a priority. It only connects to the Nightscout configured in the settings, and only to read data. No personal information, usage data or settings are sent to or shared with project servers, third-party services or other devices. All user data is kept locally, exclusively in the environment where the program runs.

See the full [privacy policy](docs/privacy.md).

## Digital signature

The Microsoft Store version is signed by Microsoft. The GitHub installer is not signed.

Maintainers: see [docs/release-and-signing.md](docs/release-and-signing.md) to build a release and [docs/microsoft-store.md](docs/microsoft-store.md) to publish it on the Store.

## License

Distributed under the [GPL-3.0](./LICENSE) license, ensuring that this project will remain free and open source.
