<#
.SYNOPSIS
    Provisions the SQL Server 2022 container for the insurance demo and loads the sample data.
.DESCRIPTION
    Uses the container if it is running, starts it if it is stopped and creates it if it is missing.
    Existing data is kept unless -Reset is used.
.PARAMETER Reset
    Drops the InsuranceDemo database and loads the sample data again. Does not ask for confirmation.
.EXAMPLE
    .\scripts\initialize-db.ps1
.EXAMPLE
    .\scripts\initialize-db.ps1 -Reset
#>
[CmdletBinding()]
param([switch]$Reset)

$ErrorActionPreference = 'Stop'

$container = 'insurance-sql'
$volume = 'insurance-sql-data'
$image = 'mcr.microsoft.com/mssql/server:2022-latest'
$port = 1433
$database = 'InsuranceDemo'
$startupTimeoutSeconds = 120
$envPath = Join-Path (Split-Path $PSScriptRoot -Parent) '.env'

function Invoke-Docker {
    param([string[]]$Arguments, [switch]$AllowFailure)

    # Windows PowerShell 5.1 turns native stderr output into errors when the preference is 'Stop'.
    $ErrorActionPreference = 'Continue'
    $output = & docker @Arguments 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0 -and -not $AllowFailure) {
        throw "docker $($Arguments[0]) failed: $($output -join [Environment]::NewLine)"
    }
    $output
}

function Invoke-ContainerSql {
    param([string[]]$Arguments, [switch]$AllowFailure)

    # '-e NAME' without a value passes the variable through, which keeps passwords off the command line.
    $base = 'exec', '-e', 'SQLCMDPASSWORD', '-e', 'INSURANCE_SQL_READER_PASSWORD', $container,
            '/opt/mssql-tools18/bin/sqlcmd', '-S', 'localhost', '-U', 'sa', '-C', '-b', '-I'
    Invoke-Docker -Arguments ($base + $Arguments) -AllowFailure:$AllowFailure
}

function Read-EnvFile {
    $values = @{}
    if (Test-Path $envPath) {
        foreach ($line in [IO.File]::ReadAllLines($envPath)) {
            if ($line -match '^\s*(?:set\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$') {
                $values[$Matches[1]] = $Matches[2]
            }
        }
    }
    $values
}

function Add-EnvValue {
    param([string]$Name, [string]$Value)

    $existing = if (Test-Path $envPath) { [IO.File]::ReadAllText($envPath) } else { '' }
    $separator = if ($existing -and -not $existing.EndsWith("`n")) { [Environment]::NewLine } else { '' }
    [IO.File]::AppendAllText($envPath, "${separator}set $Name=$Value$([Environment]::NewLine)")
    Write-Host "Saved $Name to .env."
}

function New-Password {
    # 64 characters, so masking a random byte with 63 picks each one equally often.
    $alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_'
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        do {
            $bytes = New-Object byte[] 24
            $generator.GetBytes($bytes)
            $password = -join ($bytes | ForEach-Object { $alphabet[$_ -band 63] })
        } until ($password -cmatch '[A-Z]' -and $password -cmatch '[a-z]' -and $password -match '[0-9]')
        $password
    }
    finally {
        $generator.Dispose()
    }
}

function Assert-PortFree {
    if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) {
        $owner = Invoke-Docker -Arguments 'ps', '--filter', "publish=$port", '--format', '{{.Names}}'
        $detail = if ($owner) { " by container '$($owner -join ', ')'" } else { '' }
        throw "Port $port is already in use$detail. Free the port, then run this script again."
    }
}

function Wait-SqlServer {
    Write-Host 'Waiting for SQL Server to accept connections...'
    $query = "IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '$database' AND state_desc <> 'ONLINE') " +
             "THROW 50000, 'The database is still starting.', 1;"
    $deadline = (Get-Date).AddSeconds($startupTimeoutSeconds)
    do {
        $output = Invoke-ContainerSql -Arguments '-l', '5', '-Q', $query -AllowFailure
        if ($LASTEXITCODE -eq 0) { return }
        Start-Sleep -Seconds 2
    } while ((Get-Date) -lt $deadline)

    throw "SQL Server was not ready after $startupTimeoutSeconds seconds. Check 'docker logs $container'. " +
          "Last error: $($output -join ' ')"
}

$previousEnvironment = @{}
foreach ($name in 'SQLCMDPASSWORD', 'MSSQL_SA_PASSWORD', 'INSURANCE_SQL_READER_PASSWORD') {
    $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name)
}

try {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'Docker is not installed or not on the PATH. Install Docker Desktop, then run this script again.'
    }
    $null = Invoke-Docker -Arguments 'version', '--format', '{{.Server.Version}}' -AllowFailure
    if ($LASTEXITCODE -ne 0) {
        throw 'Docker is not running. Start Docker Desktop, wait until it is ready, then run this script again.'
    }

    $state = Invoke-Docker -Arguments 'container', 'inspect', '--format', '{{.State.Status}}', $container -AllowFailure
    if ($LASTEXITCODE -ne 0) { $state = 'missing' }
    $null = Invoke-Docker -Arguments 'volume', 'inspect', $volume -AllowFailure
    $volumeExists = $LASTEXITCODE -eq 0

    $settings = Read-EnvFile
    foreach ($name in 'INSURANCE_SQL_SA_PASSWORD', 'INSURANCE_SQL_READER_PASSWORD') {
        if ($settings[$name]) { continue }
        if ($state -ne 'missing' -or $volumeExists) {
            throw "$name is missing from .env, but the container or its volume already exists, so a new password " +
                  "would not match. Restore the line in .env. To start again and lose the data, run: " +
                  "docker rm -f $container; docker volume rm $volume"
        }
        $settings[$name] = New-Password
        Add-EnvValue -Name $name -Value $settings[$name]
    }
    if (-not $settings['INSURANCE_SQL_CONNECTION_STRING']) {
        Add-EnvValue -Name 'INSURANCE_SQL_CONNECTION_STRING' -Value (
            "Server=127.0.0.1,$port;Database=$database;User ID=insurance_reader;" +
            "Password=$($settings['INSURANCE_SQL_READER_PASSWORD']);Encrypt=True;TrustServerCertificate=True")
    }

    $env:SQLCMDPASSWORD = $settings['INSURANCE_SQL_SA_PASSWORD']
    $env:MSSQL_SA_PASSWORD = $settings['INSURANCE_SQL_SA_PASSWORD']
    $env:INSURANCE_SQL_READER_PASSWORD = $settings['INSURANCE_SQL_READER_PASSWORD']

    switch ($state) {
        'running' {
            Write-Host "Container '$container' is already running."
        }
        'missing' {
            Assert-PortFree
            Write-Host "Creating container '$container'. The first run may download the SQL Server image..."
            $null = Invoke-Docker -Arguments 'run', '-d', '--name', $container,
                '-e', 'ACCEPT_EULA=Y', '-e', 'MSSQL_SA_PASSWORD',
                '-p', "127.0.0.1:${port}:1433", '-v', "${volume}:/var/opt/mssql", $image
        }
        default {
            Assert-PortFree
            Write-Host "Starting container '$container'..."
            $null = Invoke-Docker -Arguments 'start', $container
        }
    }

    Wait-SqlServer

    if ($Reset) {
        Write-Host "Dropping database '$database'..."
        $null = Invoke-ContainerSql -Arguments '-Q', ("IF DB_ID('$database') IS NOT NULL BEGIN " +
            "ALTER DATABASE $database SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE $database; END")
    }

    foreach ($file in '01_schema.sql', '02_seed.sql', '03_reader_login.sql') {
        Write-Host "Running $file..."
        $null = Invoke-Docker -Arguments 'cp', (Join-Path $PSScriptRoot $file), "${container}:/tmp/$file"
        Invoke-ContainerSql -Arguments '-f', '65001', '-i', "/tmp/$file" |
            Where-Object { $_ -and $_ -notmatch '^Changed database context' } |
            ForEach-Object { Write-Host "  $_" }
    }

    Write-Host 'Row counts:'
    foreach ($table in 'Customers', 'Policies', 'Claims') {
        $count = Invoke-ContainerSql -Arguments '-d', $database, '-h', '-1', '-W', '-Q',
            "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.$table;"
        Write-Host "  ${table}: $("$count".Trim())"
    }
    Write-Host 'The database is ready.' -ForegroundColor Green
}
catch {
    Write-Host "ERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
finally {
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name])
    }
}
