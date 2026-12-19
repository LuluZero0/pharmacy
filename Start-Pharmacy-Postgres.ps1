param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5189,
    [switch]$ShowStaffPassword
)

$ErrorActionPreference = 'Stop'
$secretDirectory = Join-Path $env:LOCALAPPDATA 'PharmacySite/secrets'
$databaseSecret = Join-Path $secretDirectory 'postgres-password.dpapi'
$staffSecret = Join-Path $secretDirectory 'staff-password.dpapi'

function Read-LocalSecret {
    param([string]$Path)
    $secure = Get-Content -LiteralPath $Path | ConvertTo-SecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
        $secure.Dispose()
    }
}

if ($ShowStaffPassword) {
    Write-Output (Read-LocalSecret $staffSecret)
    return
}

if (-not (Test-Path -LiteralPath $databaseSecret)) {
    throw 'Не найден локальный пароль PostgreSQL. См. docs/storage.md.'
}
if (-not (Test-Path -LiteralPath $staffSecret)) {
    New-Item -ItemType Directory -Path $secretDirectory -Force | Out-Null
    $bytes = New-Object byte[] 24
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $random.GetBytes($bytes) } finally { $random.Dispose() }
    $newPassword = 'Aa1!' + [Convert]::ToBase64String($bytes)
    try {
        ConvertTo-SecureString $newPassword -AsPlainText -Force |
            ConvertFrom-SecureString | Set-Content -LiteralPath $staffSecret
    } finally { $newPassword = $null; [Array]::Clear($bytes, 0, $bytes.Length) }
}

$localSdk = Join-Path $env:LOCALAPPDATA 'AutoSalonDemo/dotnet'
if (Test-Path -LiteralPath (Join-Path $localSdk 'dotnet.exe')) {
    $env:DOTNET_ROOT = $localSdk
    $env:PATH = "$localSdk;$env:PATH"
}

try {
    $databasePassword = Read-LocalSecret $databaseSecret
    $env:ConnectionStrings__Pharmacy = "Host=127.0.0.1;Port=5432;Database=pharmacy_site;Username=pharmacy_app;Password=$databasePassword;Include Error Detail=false"
    $env:Staff__Username = 'local-demo-staff'
    $env:Staff__Password = Read-LocalSecret $staffSecret
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
    & dotnet run --project (Join-Path $PSScriptRoot 'sources/Pharmacy.Web') --configuration Release --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw "Запуск завершился с кодом $LASTEXITCODE." }
} finally {
    Remove-Item Env:ConnectionStrings__Pharmacy,Env:Staff__Username,Env:Staff__Password -ErrorAction SilentlyContinue
    $databasePassword = $null
}
