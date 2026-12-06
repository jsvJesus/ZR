# bin/dll layout implementation

Goal: retain bin/Client.exe, Editor.exe and Server.exe while putting the complete
.NET/native runtime output into bin/dll. User data remains in bin/packs,
bin/public-data, bin/server-data and bin/logs. Existing root configuration files
take priority over SDK-copied defaults inside dll. This is an output-layout change,
not removal of dependencies. Builds and all executable tests remain prohibited.

Approach: preserve the SDK's normal dependency layout in dll, then use its
CreateAppHost task to make additional root apphosts with dll/<application>.dll
as AppBinaryName. Retain the ordinary inner apphost for IDE and publish workflows.
Do not edit deps.json or introduce a custom managed assembly resolver.

- [x] Set output directories and generate root apphosts using Directory.Build.targets.
- [x] Resolve data/configuration relative to bin; initialize Windows native search
  before entering CefSharp code. Keep CefSharp resources/subprocess beside its DLLs.
- [x] Avoid duplicate development packs under dll; copy locally supplied FMOD files.
- [x] Supply a guarded migration script for old flat outputs, with backups and checks
  for rebuilt launchers. Do not relocate currently usable binaries before rebuilding.
- [x] Read SDK task signatures and runtime host source, parse C#/XML/PowerShell,
  review the changes independently and record verification limits.

The existing working bin directory will only be cleaned after the user rebuilds
all three executable projects. No build, apphost generation or runtime launch is
performed by the agent. A custom output directory retains a normal flat SDK layout.

Verification: tree-sitter parsed seven changed/new C# sources without syntax errors;
ElementTree parsed Directory.Build.props and Directory.Build.targets; the PowerShell
parser accepted the migration script without executing it. git diff --check passed.
CreateAppHost parameters and target ordering were compared to installed .NET 10 SDK
sources; relative AppBinaryName support was checked against dotnet/runtime HostWriter.
Independent read-only review found no remaining important issues after restricting
development-content suppression to the actual default runtime directory.

Deferred minor: SDK Clean does not track the extra root launcher/marker, so those
files can remain after runtime output is cleaned; rebuilding restores the runtime.
Current bin DLL count remains 83: no existing compiled files were moved or removed.

After user-reported MSB4092, normalized directories were moved from nested quoted
Condition expressions into separate evaluated properties. All three layout target
conditions now compare simple properties. Read-only `dotnet msbuild -getProperty`
(without targets or restore/build switches) evaluated World, Network, Client, Editor
and Server successfully: TargetDir=bin/dll and the layout flag=true. Evaluating World
with a custom OutDir left the flag unset as intended. No build targets executed.
