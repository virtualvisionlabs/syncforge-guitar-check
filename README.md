# SyncForge Guitar Check

**Windows · English / [Français](docs/francais.md) · Beta**

Check a guitar controller before launching a rhythm game. See which frets register, count upstrokes and downstrokes, and compare the USB and Bluetooth report streams over 20 seconds.

![SyncForge Guitar Check with a PS3 Guitar Hero guitar over USB and a Rock Band 4 Stratocaster over Bluetooth](docs/dashboard.png)

*Real capture: a PS3 guitar (USB) and a Rock Band 4 Stratocaster (Bluetooth), both active. The graph shows reports received by Windows.*

![Report after a 20-second test](docs/report.png)

*The 20 s report from the same session. Only the PS3 guitar was played during this test, so the Stratocaster shows its signal but no presses.*

## Quick check

1. Run `GuitarCheck.exe` on Windows with .NET Framework 4.7.2 or later. The app runs from a single file. The beta is not code-signed, so Windows SmartScreen may warn on first launch: choose **More info**, then **Run anyway**.
2. Turn on the guitar. Select its name, then press the five main frets and strum both ways. **7/7** means each of those controls registered at least once.
3. Choose **Run 20 s test**. Try five upstrokes and five downstrokes. Hold a chord for a few seconds. Each press should count once.
4. Choose **Report** to review both guitars. **Copy report** puts the summary on the clipboard. The reset arrow returns to live mode.

## Hardware tested

| Controller | Connection | Hardware ID | Checks |
| --- | --- | --- | --- |
| Guitar Hero for PlayStation 3 | USB receiver | `12BA:0100` | Five frets, up/down, Start, Select, whammy |
| Rock Band 4 Stratocaster for PS4 | Bluetooth | `0738:8261` | Five main frets, up/down, Options |

The beta reads one device per profile. Other hardware IDs and third-party adapters may expose different reports. The Stratocaster’s Share mapping is provisional. Its whammy and solo buttons have no separate meters.

## Intermittent input

A USB receiver can remain visible while its guitar stops responding. Try one run near the receiver and another at playing distance. Repeat the same inputs each time.

- **Reports/s** averages the reports received during the displayed window.
- **Max gap** shows the longest silence, including the time before the first report and after the last one.
- **> 50 ms** counts silences strictly longer than 50 ms. An amber bar marks the end of a gap. Each bar covers 200 ms.

Windows scheduling, receiver behavior and an idle guitar can all affect these numbers. A gap alone cannot establish a dropped note or a radio fault. The app cannot measure button-to-screen latency.

Live counters accumulate until reset. The graph covers up to 20 seconds. The timed test starts both guitars from zero and freezes its results. A guitar connected mid-test gets a shorter measurement window.

### Stage Tour

Try pressing green first on the title screen and check the player icon. In local testing the PS3 guitar navigated the menus and the Stratocaster played part of a song at normal speed. Stage Tour handled the controls directly.

Guitar Check reads the two supported HID interfaces. It runs offline, leaves game files and bindings untouched, and requires no driver installation. Reports contain model identifiers and aggregate measurements. They omit serial numbers, device paths, account names and raw inputs.

## Build and test

Use Windows with the .NET 8 SDK or later and the .NET Framework 4.7.2 targeting pack. Open `GuitarCheck.sln` or run these commands from the repository root in PowerShell.

```powershell
dotnet build GuitarCheck.sln -c Release
.\tests\bin\Release\net472\GuitarCheck.Tests.exe
```

The standalone application is `src\bin\Release\net472\GuitarCheck.exe`. Tests use synthetic input and run without an attached guitar. [Development notes](docs/development.md) cover timing, hardware profiles and manual checks.

---

SyncForge · VirtualVision Labs. Independent community utility, free and open source under the [MIT License](LICENSE). Not affiliated with or endorsed by the makers of Stage Tour, Guitar Hero or Rock Band. Product names identify the controllers and games used for testing.

Your guitar or game isn't listed, or something looks wrong? [Open an issue](../../issues) with the copied report.
