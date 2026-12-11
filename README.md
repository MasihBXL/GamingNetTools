# Gaming Net Tools

A lightweight, zero-dependency Windows desktop utility for **League of Legends** and **Counter-Strike 2** players to diagnose packet loss, optimize background network usage, benchmark CS2 Valve SDR servers, and monitor devices on your local router.

## Features

- **Network Boost:** Safely stops unnecessary background updaters, telemetry, and sync services (`DoSvc`, `BITS`, `DiagTrack`, `OneDrive`, `CCleaner`, `AdobeARMservice`, `AsusUpdateCheck`, `LGHUBUpdaterService`, leftover `ExitLagPmService`) for the current session without modifying system files. Optional toggle to close Docker Desktop.
- **League of Legends Match Analyzer:** Reads Riot's `GameLogs` (`*_netstats.csv`) to calculate your real in-game average ping and UDP packet loss percentage.
- **Counter-Strike 2 Server Benchmark & Console Analyzer:** Fetches live Valve SDR relay IPs (`Dubai`, `Frankfurt`, `Vienna`, `Warsaw`, `Stockholm`, `Amsterdam`, `Paris`) from the Steam API and measures ping, jitter, and packet loss. Also analyzes CS2 `console.log` when `-condebug` is enabled.
- **LAN & Modem Monitor:** Auto-detects your router subnet, scans all active devices (IP, MAC, Hostname), and opens your modem admin panel in one click.
- **Ping Diagnostics:** Runs a 30-packet ping and packet loss test against `1.1.1.1`, `8.8.8.8`, or your router.

## Usage

1. Download `GamingNetTools.exe` (or build from source using `build.bat`).
2. Run `GamingNetTools.exe` (no installation required; `.NET Framework 4.x` is built into Windows 10/11).
3. Click **Boost Network Now** when you want to stop background network-heavy services (prompts for Admin once).

## Build from Source

Run `build.bat` on any Windows 10/11 PC (uses the built-in .NET Framework `csc.exe` compiler—no Visual Studio required):

```bat
build.bat
```

## License

MIT License
