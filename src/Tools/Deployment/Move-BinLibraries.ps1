[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$ProjectRoot
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    # Resolve script-scoped automatic variables after parameter binding.
    $deploymentDirectory = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($deploymentDirectory)) {
        $deploymentScriptPath = $PSCommandPath
        if ([string]::IsNullOrWhiteSpace($deploymentScriptPath)) {
            $deploymentScriptPath = $MyInvocation.MyCommand.Path
        }
        if (-not [string]::IsNullOrWhiteSpace($deploymentScriptPath)) {
            $deploymentDirectory = [IO.Path]::GetDirectoryName($deploymentScriptPath)
        }
    }
    if ([string]::IsNullOrWhiteSpace($deploymentDirectory)) {
        throw 'Cannot determine the script directory. Pass -ProjectRoot with the absolute project path.'
    }
    $ProjectRoot = Join-Path $deploymentDirectory '../../..'
}
$workspacePath = (Resolve-Path -LiteralPath $ProjectRoot).Path.TrimEnd('\', '/')
$binaryPath = [IO.Path]::GetFullPath((Join-Path $workspacePath 'bin'))
$runtimePath = [IO.Path]::GetFullPath((Join-Path $binaryPath 'dll'))
$backupPath = [IO.Path]::GetFullPath((Join-Path $workspacePath ('artifacts/bin-layout-backup/' + [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N'))))

function Assert-WorkspacePath([string]$Candidate) {
    $fullPath = [IO.Path]::GetFullPath($Candidate)
    if (-not $fullPath.StartsWith($workspacePath + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the workspace: $fullPath"
    }
    $currentPath = $fullPath
    while ($currentPath -and $currentPath -ne $workspacePath) {
        if (Test-Path -LiteralPath $currentPath) {
            $entry = Get-Item -LiteralPath $currentPath -Force
            if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                throw "Links/junctions are not supported by this migration: $currentPath"
            }
        }
        $currentPath = [IO.Path]::GetDirectoryName($currentPath)
    }
}

foreach ($directory in @($binaryPath, $runtimePath, $backupPath)) { Assert-WorkspacePath $directory }
if (-not (Test-Path -LiteralPath (Join-Path $binaryPath '.zonereborn-layout') -PathType Leaf)) {
    throw 'Rebuild Client, Editor and Server with the new bin/dll layout before migrating old files.'
}

# No file is moved until all three launchers are known to point into dll.
foreach ($application in @('Client', 'Editor', 'Server')) {
    $launcherPath = Join-Path $binaryPath ($application + '.exe')
    Assert-WorkspacePath $launcherPath
    if (-not (Test-Path -LiteralPath $launcherPath -PathType Leaf)) { throw "Missing launcher: $launcherPath" }
    $launcherBytes = [IO.File]::ReadAllBytes($launcherPath)
    $embeddedPath = 'dll/' + $application + '.dll' + [char]0
    if (-not [Text.Encoding]::ASCII.GetString($launcherBytes).Contains($embeddedPath)) {
        throw "$application.exe still uses the old flat layout. Rebuild all three applications first."
    }
    foreach ($suffix in @('.dll', '.deps.json', '.runtimeconfig.json')) {
        $requiredPath = Join-Path $runtimePath ($application + $suffix)
        Assert-WorkspacePath $requiredPath
        if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) { throw "Missing runtime file: $requiredPath" }
    }
}

$patterns = @('*.dll', '*.pdb', '*.deps.json', '*.runtimeconfig.json', '*.pak', 'icudtl.dat', 'v8_context_snapshot.bin', 'vk_swiftshader_icd.json', 'CefSharp.BrowserSubprocess.exe', 'NetworkProbe.exe')
$moves = @()
foreach ($file in Get-ChildItem -LiteralPath $binaryPath -File -Force) {
    if (-not ($patterns | Where-Object { $file.Name -like $_ })) { continue }
    Assert-WorkspacePath $file.FullName
    $destination = Join-Path $runtimePath $file.Name
    # Never overwrite a new build with an old dependency. Keep old copies for recovery.
    if ((Test-Path -LiteralPath $destination) -or $file.Name -like 'NetworkProbe.*') {
        $destination = Join-Path $backupPath $file.Name
    }
    Assert-WorkspacePath $destination
    $moves += [pscustomobject]@{ Source = $file.FullName; Destination = $destination }
}

foreach ($move in $moves) {
    if ($PSCmdlet.ShouldProcess($move.Source, "Move to $($move.Destination)")) {
        # Recheck literal paths immediately before mutating the filesystem.
        Assert-WorkspacePath $move.Source
        Assert-WorkspacePath $move.Destination
        $destinationDirectory = [IO.Path]::GetDirectoryName($move.Destination)
        New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
        Move-Item -LiteralPath $move.Source -Destination $move.Destination
    }
}

Write-Output "Runtime directory: $runtimePath"
Write-Output "Existing runtime files and application data are retained. Old duplicates, if any, are archived in $backupPath."
