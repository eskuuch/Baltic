
param(
    [Parameter(Mandatory = $true)]
    [string]$UserSecretsId,

    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"

$secretsDirectory = Join-Path $env:APPDATA "Microsoft\UserSecrets"
$secretsFile = Join-Path $secretsDirectory "$UserSecretsId\secrets.json"

if (-not (Test-Path -LiteralPath $secretsFile)) {
    throw "Файл User Secrets не найден."
}

$secrets = Get-Content -LiteralPath $secretsFile -Raw | ConvertFrom-Json
$apiKey = [string]$secrets.Yandex.MapKitApiKey

if ([string]::IsNullOrWhiteSpace($apiKey)) {
    throw "Ключ Yandex MapKit не найден в User Secrets."
}

$escapedKey = $apiKey.Replace('\', '\\').Replace('"', '\"')

$source = @"
namespace BalticShore.Mobile;

internal static class YandexMapKitSettings
{
    internal const string ApiKey = "$escapedKey";
}
"@

$outputDirectory = Split-Path -Parent $OutputPath

New-Item -ItemType Directory -Force -Path $outputDirectory |
    Out-Null

[System.IO.File]::WriteAllText(
    $OutputPath,
    $source,
    [System.Text.UTF8Encoding]::new($false)
)

Write-Output "Ключ Yandex MapKit успешно получен из User Secrets."
