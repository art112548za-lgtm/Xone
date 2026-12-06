# XONE UNCROWNED KINGS

WPF (.NET 8) Windows optimization suite: Dashboard with live CPU/RAM/GPU/network monitoring,
PC Tweaks, Network, System Tools, FiveM, Settings with Restore Defaults, activity log.

## Build the EXE (on a Windows 10/11 x64 PC)
1. Install the **.NET 8 SDK** (build machine only): https://dotnet.microsoft.com/download/dotnet/8.0
2. Double-click `build.bat`
3. Output: `XONE UNCROWNED KINGS.exe` — self-contained, single file, x64. End users need no .NET runtime.

Equivalent command:
    dotnet publish XoneUncrownedKings.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish

## Notes
- The app requests Administrator rights (needed for HKLM registry, powercfg, netsh, DISM).
- Before changing any registry value the app saves the original to `%AppData%\XoneUncrownedKings\state.json`;
  each card has a Revert button and Settings > Restore defaults reverts everything.
- Log: `%AppData%\XoneUncrownedKings\activity.log`
- Deliberately NOT included: disabling UAC (a real security downgrade).
- Not sure about a tweak? Leave its toggle off; "Optimize All" skips hibernation, reserved storage and FiveM cache cleanup.
