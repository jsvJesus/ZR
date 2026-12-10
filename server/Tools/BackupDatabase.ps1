param(
    [string]$MariaDbBin = "",

    [string]$DatabaseUser = "root",

    [string]$BackupDirectory = (
        Join-Path $env:LOCALAPPDATA "GameServer\DatabaseBackups"
    )
)

$ErrorActionPreference = "Stop"

$configPath = Join-Path $PSScriptRoot "..\..\bin\server.json"

$config = Get-Content `
    -LiteralPath $configPath `
    -Raw | ConvertFrom-Json

$database = $config.database

if (-not $database.enabled) {
    throw "MariaDB is disabled."
}

$databaseName = [string]$database.databaseName

if ($databaseName -notmatch '^[a-zA-Z0-9_]+$') {
    throw "Invalid database name."
}

if ([string]::IsNullOrWhiteSpace($MariaDbBin)) {
    $dump = (
        Get-Command mariadb-dump.exe -ErrorAction Stop
    ).Source
}
else {
    $dump = Join-Path $MariaDbBin "mariadb-dump.exe"
}

if (-not (Test-Path -LiteralPath $dump)) {
    throw "mariadb-dump.exe was not found."
}

New-Item `
    -ItemType Directory `
    -Path $BackupDirectory `
    -Force | Out-Null

$BackupDirectory = (
    Resolve-Path -LiteralPath $BackupDirectory
).Path

$timestamp = [DateTime]::UtcNow.ToString("yyyyMMdd_HHmmss")

$uniqueId = [Guid]::NewGuid().ToString("N").Substring(0, 8)

$fileName = "${databaseName}_${timestamp}_${uniqueId}.sql"

$backupPath = Join-Path $BackupDirectory $fileName

$tempPath = "$backupPath.partial"

$manifestPath = "$backupPath.json"

$arguments = @(
    "--no-defaults"
    "--host=$($database.host)"
    "--port=$($database.port)"
    "--protocol=TCP"
    "--user=$DatabaseUser"
    "--password"
    "--single-transaction"
    "--quick"
    "--skip-lock-tables"
    "--skip-add-locks"
    "--skip-add-drop-table"
    "--hex-blob"
    "--default-character-set=utf8mb4"
    "--result-file=$tempPath"
    $databaseName
)

try {
    Write-Host "Creating database backup: $databaseName"

    & $dump @arguments

    if ($LASTEXITCODE -ne 0) {
        throw "MariaDB backup failed."
    }

    if (
        -not (Test-Path -LiteralPath $tempPath) -or
        (Get-Item -LiteralPath $tempPath).Length -eq 0
    ) {
        throw "Database backup is empty."
    }

    $hash = (
        Get-FileHash `
            -LiteralPath $tempPath `
            -Algorithm SHA256
    ).Hash

    Move-Item `
        -LiteralPath $tempPath `
        -Destination $backupPath

    $manifest = [ordered]@{
        database = $databaseName
        createdAtUtc = [DateTime]::UtcNow.ToString("o")
        fileName = $fileName
        size = (Get-Item -LiteralPath $backupPath).Length
        sha256 = $hash
    }

    $manifest |
        ConvertTo-Json |
        Set-Content `
            -LiteralPath $manifestPath `
            -Encoding UTF8

    Write-Host "[PASS] Database backup created" -ForegroundColor Green
    Write-Host "Backup: $backupPath"
    Write-Host "Manifest: $manifestPath"
    Write-Host "SHA256: $hash"
}
finally {
    if (Test-Path -LiteralPath $tempPath) {
        Remove-Item -LiteralPath $tempPath -Force
    }
}
