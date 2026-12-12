---
uid: guide-native-aot
title: Native AOT
description: Publish a .NET 11 Typhon host with statically registered schemas and verify its native executable.
---

# Native AOT

Use Native AOT for an embedded engine whose component types, archetypes and message contracts are known at build time.
Keep the CLI, Workbench and hosts that load arbitrary schema assemblies on the JIT runtime.

## Build the host

Reference `Typhon` in the application and keep its source generators enabled. Put the following properties in the
executable project. Applying `PublishAot` to the entire solution also targets the .NET Standard compiler extensions.

```xml
<PropertyGroup>
  <TargetFramework>net11.0</TargetFramework>
  <PublishAot>true</PublishAot>
  <TrimmerSingleWarn>false</TrimmerSingleWarn>
</PropertyGroup>
```

The generated module initializer registers components and archetypes. For explicit registration use
`DatabaseEngine.RegisterArchetype<T>()`. When a schema assembly cannot reference the engine, the host must call
`DatabaseEngine.RegisterComponentCollectionFactory<T>()` for each collection element type before opening the database.

The trimmer cannot infer every nested type reached through reflection. If a custom struct is inspected recursively,
preserve its instance fields, including private fields, with `DynamicDependency` on a reachable method.
Use `Utf8Text64` or `Utf8Text256` for subscription messages. Custom inline text layouts need separate native
validation because runtime marshalling metadata can be missing even when the publish step succeeds.

## Verify the executable

Install the [Native AOT build prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
for the host platform. Run these commands from the repository root with PowerShell 7 on a supported x64 host.

```powershell
./scripts/aot-compare.ps1 -Runs 3 -Ticks 300
$rid = [System.Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier
dotnet publish test/Typhon.Subscriptions.E2EHost -c Release -r $rid -p:TyphonNative=true
```

The script runs the same workload under JIT and Native AOT. It checks transactions, indexed and spatial queries,
pending writes, scheduled systems and persistence after reopening the database. Use longer runs to study sustained
throughput. The subscription host prints `PORT` and its bound port when ready, then shuts down on standard-input EOF.
Exercise your own schemas and query paths in the published binary before deployment.

## Profiling

The engine includes the base profiler. For EventPipe CPU sampling and Windows ETW scheduling in a JIT application,
reference the matching version of `Typhon.Diagnostics` and call `Typhon.Diagnostics.TyphonDiagnostics.Enable()`
before starting the profiler. Enable the desired providers in the telemetry configuration. Leave this package out
of native applications.

## Runtime Async

The .NET 11 engine, client and ASP.NET Core subscription transport opt in to
[Runtime Async](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/runtime#runtime-async).
To compare compiler behavior when building from source, pass `-p:TyphonRuntimeAsync=false` to `dotnet build`.
This setting has no effect on prebuilt NuGet assemblies or the .NET Standard client target.
