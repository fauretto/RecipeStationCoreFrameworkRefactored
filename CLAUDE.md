# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build / Run

- Solution file is `RecipeStationCore.sln`. All three projects are **legacy non-SDK csproj** targeting `.NET Framework 4.8` (`<TargetFrameworkVersion>v4.8</TargetFrameworkVersion>`) with `<LangVersion>latest</LangVersion>` so file-scoped namespaces, switch expressions, target-typed `new()`, and nullable annotations still compile. NuGet packages are managed via `packages.config` in `RecipeStation.App\` (the only project with a NuGet dependency: `Newtonsoft.Json 13.0.3`).
- **First-time setup:** `nuget.exe restore RecipeStationCore.sln` (creates the `packages\` folder beside the solution). VS does this automatically on Build via the right-click solution → "Restore NuGet Packages" command.
- **Build:** open the solution in VS 2019/2022 and build, or from a Developer prompt: `msbuild RecipeStationCore.sln -p:Configuration=Debug` (use `-p:` not `/p:` if calling from Git Bash, otherwise the `/` is mangled into a path).
- **Run:** `RecipeStation.App\bin\Debug\RecipeStation.App.exe`. The build copies `Newtonsoft.Json.dll`, `appsettings.json`, and `RecipeStation.App.exe.config` (generated from `App.config`) next to the exe.
- **Do not use `dotnet build` / `dotnet run`.** These are legacy MSBuild projects, not SDK-style; the .NET CLI cannot restore `packages.config` and may silently produce an unusable build graph.
- There is no test project, no lint config, and no CI in this repo.

## Configuration

`RecipeStation.App/appsettings.json` is loaded at startup and bound to `List<RecipeStationConfig>` from the `Stations` section. Each station declares **four** UDP ports:

- `LocalSendPort` / `LocalRecvPort` — bound on this side (`IPAddress.Any`).
- `RemoteSendPort` / `RemoteRecvPort` — destinations on `RemoteIP`.
- Outgoing datagrams go to `RemoteSendPort`; the local `_receiverRemote` is initialized to `RemoteRecvPort` but is a `ref` parameter to `UdpClient.Receive`, so it just records whoever last sent.
- The default `appsettings.json` is a loopback pair where Station2's remote ports mirror Station1's locals — useful for end-to-end testing on a single host.

## Architecture

Three projects, strict layering: `App` → `Client` → `Protocol` (no back-references).

### `RecipeStation.Protocol` — wire format

Two layers stacked together:

1. **BER (X.690) encoding** under `Ber/`. `BerTag` is the abstract base; identifier byte holds class (Universal/Application/Context/Private) + construction (Primitive/Constructed) + tag number. Length encoding handles both short form (≤127) and long form (high bit set + N length bytes). Tag numbers ≥ 31 use multi-byte form with the 0x80 continuation bit. `BerTag.Deserialize` is the dispatch point: it reads the identifier and instantiates the matching concrete class — `BerBoolean` / `BerInteger` / `BerVisibleString` for Universal primitives, `BerAppPrimitive` / `BerAppConstructed` for Application tags. `BerConstructed` is `IList<BerTag>` so children are added with `.Add(...)`.

2. **UDP framing** under `Udp/`. `UdpMsg.Serialize/Deserialize` wraps a `BerTag` with a 4-byte header: `[CRC hi][CRC lo][SEQ hi][SEQ lo]`. CRC is MODBUS-style (poly `0xA001`, init 0) computed over seq + BER payload; on deserialize a CRC mismatch returns `null` (silent drop). Tag-number constants for the application protocol live in `UdpMsgTagNumbers` (transport-level: Acknowledge=0, Ping=1, CommandFailed=6, …) and `StationMsgTagNumbers` (station commands/events: CopyRecipe=57, DeleteRecipe=58, GetRecipeQuantity=11, RecipeCopied=61, RecipeDeleted=62, SendRecipeQuantity=35, RecipeName=67).

### `RecipeStation.Client` — session + transport state machine

`RecipeStationClient` owns two `UdpClient` sockets (one bound for sending, one for receiving) plus two threads:

- **Receive thread** (`ReceiveLoop`) blocks on `Receive`, deserializes to `UdpMsg`, calls `TranslateIncoming` to fire typed events (`RecipeCopiedReceived`, `RecipeDeletedReceived`, `RecipeQuantityReceived`, `CommandFailedReceived`), then enqueues onto `_inQueue` and signals `_inReady`.
- **Send thread** (`SendLoop`) is a two-state machine:
  - `NewMessage` — drains `_inQueue` first (auto-acks any non-ack inbound via `AcknowledgeIncoming`), then pulls one tag off `_outQueue`, wraps in `UdpMsg(_seq, tag)`, sends, transitions to `WaitingForAck`.
  - `WaitingForAck` — waits up to `AckTimeoutMs` (20s). On matching `Acknowledge` tag: bumps `_seq`, returns to `NewMessage`. On any other inbound: handle it, return to `NewMessage` *without* incrementing seq (the original send is treated as having effectively been acked by virtue of receiving traffic — read carefully if changing this). On timeout: resend up to `MaxResendCount` (5), then give up and bump `_seq` anyway.

Key invariants worth knowing before changing things:

- Sequence number is reset to 0 on `SendPing()` and on `GoOnline()`. Ping also clears the outbound queue.
- Inbound sequencing in `AcknowledgeIncoming`: ACK is `Accepted` only when `msg.SequenceNumber == _seq`; otherwise `OutOfSeq`. The local `_seq` is shared between inbound and outbound numbering.
- All queue mutations are guarded by `lock(_outQueue)` / `lock(_inLock)`. `_online` is guarded by `_stateLock` and also marked `volatile` for the loop guards.
- `GoOffline` closes the receiver socket from another thread to unblock the blocking `Receive` call; `ReceiveLoop` swallows the resulting exception when `!_online`.

`RecipeStationHub` is just a `Dictionary<string, IRecipeStationClient>` with `GoOnlineAll` / `GoOfflineAll` / indexer. Construction is eager: every config produces a live `RecipeStationClient` (sockets bound) before `GoOnline` is called.

### `RecipeStation.App` — interactive console host

`Program.cs` has a classic `internal static class Program { static void Main(string[] args) }`. The `appsettings.json` file is deserialized with **Newtonsoft.Json** (`JsonConvert.DeserializeObject<AppSettings>`) — a deliberate choice over `Microsoft.Extensions.Configuration` to keep the `packages.config` dependency tree to a single package. Flow: load config → build hub → wire per-client event handlers that print to console → `GoOnlineAll` → REPL with `ping|copy|delete|count|quit <stationName> [args]`. This is the only place that touches `Console`; the library layer raises events and is UI-agnostic.

## Conventions observed in the existing code

- Nullable reference types are enabled on every project (`<Nullable>enable</Nullable>`). Note: net48's BCL has no nullable annotations, so expect some compile warnings around BCL APIs that wouldn't fire on net8.0 — they are not errors and the build succeeds.
- Implicit usings are NOT enabled (legacy projects don't support that property cleanly); each `.cs` file declares its own `using` directives explicitly.
- File-scoped namespaces, no `var` avoidance, `sealed` on leaf classes (`RecipeStationClient`, `RecipeStationHub`).
- `Properties\AssemblyInfo.cs` is hand-maintained per project (legacy convention — the SDK-style auto-generation is gone).
- When calling `string.Split` against a `char` separator, use `Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)`. The `Split(char, StringSplitOptions)` overload was added post-net48 (netstandard 2.1) and is not available here.
- Logging is event-based (`LogMessage` `EventHandler<string>`), not `ILogger`. Keep it that way unless explicitly asked — the host wires console output.
- Sequence numbers are formatted as `SEQ:{seq:X4}` everywhere; preserve that format in any new log lines so existing eyes/grep keep working.
