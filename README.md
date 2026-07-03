# DECKHAND

**Keep your Windows shipshape.** A free, honest Windows maintenance suite: driver updates
(Microsoft Update catalog, WHQL only), app updates (winget), disk cleanup, startup manager,
a repair toolbox and a starter pack for fresh installs. No ads. No telemetry. No PRO version.

Website, downloads and checksums: **https://promptowy.com/deckhand/**

## Don't trust us - build it yourself

The whole app is one C# file (`Program.cs`). With the free .NET SDK:

```
dotnet build deckhand.csproj -c Release
```

Output: `bin\Release\net48\DECKHAND.exe` - targets .NET Framework 4.8, which ships with
every Windows 10/11, so the exe has zero dependencies.

## What it does NOT do - verifiable in the source

- never touches password stores, browser history or bookmarks (cache folders only),
- makes no network connections of its own (only the Windows Update agent and winget talk to Microsoft),
- no "registry cleaning" - we consider it marketing theatre and say so openly,
- deletes nothing in Startup - disabling is reversible (`StartupApproved`, same as Task Manager).

## Admin rights

Needed for: driver installation (WUAPI), machine-wide app updates (winget), restore points,
cleaning `C:\Windows\Temp` and toggling HKLM startup entries. The same rights every installer asks for.

## License

MIT - do what you want.
