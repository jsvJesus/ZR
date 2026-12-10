param(
    [Parameter(Mandatory = $true)]
    [string]$BackupFile,

    [string]$MariaDbBin = "",

    [string]$DatabaseUser = "root"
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

$BackupFile = (
    Resolve-Path -LiteralPath $BackupFile
).Path

$manifestPath = "$BackupFile.json"

$manifest = Get-Content `
    -LiteralPath $manifestPath `
    -Raw | ConvertFrom-Json

$actualHash = (
    Get-FileHash `
        -LiteralPath $BackupFile `
        -Algorithm SHA256
).Hash

if ($actualHash -ne $manifest.sha256) {
    throw "Database backup SHA256 mismatch."
}

if ((Get-Item -LiteralPath $BackupFile).Length -ne $manifest.size) {
    throw "Database backup size mismatch."
}

$sourceDatabase = [string]$manifest.database

if (
    $sourceDatabase -notmatch '^[a-zA-Z0-9_]+$' -or
    $sourceDatabase -ne [string]$database.databaseName
) {
    throw "Backup database does not match server configuration."
}

$backupName = Split-Path -Leaf $BackupFile

if (
    $backupName -ne $manifest.fileName -or
    $backupName -notmatch '^[a-zA-Z0-9_]+\.sql$'
) {
    throw "Invalid backup file name."
}

Write-Host "[PASS] Backup integrity verified" -ForegroundColor Green

if ([string]::IsNullOrWhiteSpace($MariaDbBin)) {
    $client = (
        Get-Command mariadb.exe -ErrorAction Stop
    ).Source
}
else {
    $client = Join-Path $MariaDbBin "mariadb.exe"
}

if (-not (Test-Path -LiteralPath $client)) {
    throw "mariadb.exe was not found."
}

$timestamp = [DateTime]::UtcNow.ToString("yyyyMMdd_HHmmss")

$uniqueId = [Guid]::NewGuid().ToString("N").Substring(0, 8)

$restoreDatabase = "db_zr_restore_${timestamp}_${uniqueId}"

if ($restoreDatabase -eq $sourceDatabase) {
    throw "Restoring into the source database is forbidden."
}

$connectionArguments = @(
    "--no-defaults"
    "--host=$($database.host)"
    "--port=$($database.port)"
    "--protocol=TCP"
    "--user=$DatabaseUser"
    "--password"
    "--default-character-set=utf8mb4"
)

$createSql = @"
CREATE DATABASE $restoreDatabase
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
"@

& $client @connectionArguments "--execute=$createSql"

if ($LASTEXITCODE -ne 0) {
    throw "Unable to create restore database."
}

Write-Host "[PASS] Restore database created" -ForegroundColor Green

$backupDirectory = Split-Path -Parent $BackupFile

Push-Location -LiteralPath $backupDirectory

try {
    $sourceCommand = "SOURCE $backupName"

    & $client `
        @connectionArguments `
        "--database=$restoreDatabase" `
        "--abort-source-on-error" `
        "--execute=$sourceCommand"

    if ($LASTEXITCODE -ne 0) {
        throw "Database restoration failed."
    }
}
finally {
    Pop-Location
}

Write-Host "[PASS] Backup imported" -ForegroundColor Green

$tables = @(
    "schema_migrations"
    "accounts"
    "account_sessions"
    "game_tickets"
    "account_game_leases"
    "characters"
    "character_progress"
    "character_wallets"
    "character_states"
    "character_cosmetics"
    "character_appearance"
    "character_starter_appearance"
    "character_effects"
    "item_containers"
    "item_instances"
    "character_equipment"
    "character_quick_slots"
)

$queries = foreach ($table in $tables) {
    @"
SELECT
    '$table' AS table_name,
    (SELECT COUNT(*) FROM $sourceDatabase.$table) AS source_rows,
    (SELECT COUNT(*) FROM $restoreDatabase.$table) AS restored_rows,
    (
        SELECT COUNT(*)
        FROM
        (
            SELECT * FROM $sourceDatabase.$table
            EXCEPT
            SELECT * FROM $restoreDatabase.$table
        ) AS missing_rows
    ) AS missing_count,
    (
        SELECT COUNT(*)
        FROM
        (
            SELECT * FROM $restoreDatabase.$table
            EXCEPT
            SELECT * FROM $sourceDatabase.$table
        ) AS extra_rows
    ) AS extra_count
"@
}

$comparisonSql = ($queries -join "`nUNION ALL`n") + ";"

$result = @(
    & $client `
        @connectionArguments `
        "--batch" `
        "--skip-column-names" `
        "--execute=$comparisonSql"
)

if ($LASTEXITCODE -ne 0) {
    throw "Database comparison failed."
}

if ($result.Count -ne $tables.Count) {
    throw "Database comparison returned incomplete results."
}

foreach ($line in $result) {
    $columns = $line -split "`t"

    if (
        $columns.Count -ne 5 -or
        $columns[1] -ne $columns[2] -or
        $columns[3] -ne "0" -or
        $columns[4] -ne "0"
    ) {
        throw "Restored data mismatch: $line"
    }

    Write-Host `
        "[PASS] $($columns[0]): $($columns[1]) rows" `
        -ForegroundColor Green
}

Write-Host ""
Write-Host `
    "Database restore test completed successfully" `
    -ForegroundColor Green

Write-Host "Source database: $sourceDatabase"
Write-Host "Restore database: $restoreDatabase"
