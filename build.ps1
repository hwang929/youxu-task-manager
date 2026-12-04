param([string]$OutputDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$rootDir = $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
$refs = @('System.dll','System.Core.dll','System.Web.Extensions.dll','System.Windows.Forms.dll','System.Drawing.dll','System.Xaml.dll', (Join-Path $wpfDir 'WindowsBase.dll'), (Join-Path $wpfDir 'PresentationCore.dll'), (Join-Path $wpfDir 'PresentationFramework.dll'))
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$argsList = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/utf8output',('/out:' + (Join-Path $OutputDirectory 'TaskSprite.exe')))
$assetDir = Join-Path $rootDir 'assets'
if (!(Test-Path -LiteralPath (Join-Path $assetDir 'youxu.ico'))) { $assetDir = $rootDir }
$argsList += '/win32icon:' + (Join-Path $assetDir 'youxu.ico')
foreach ($ref in $refs) { $argsList += '/reference:' + $ref }
$argsList += Get-ChildItem -LiteralPath $rootDir -Filter '*.cs' | ForEach-Object { $_.FullName }
& $compiler @argsList
if ($LASTEXITCODE -ne 0) { throw 'Build failed; check compiler output.' }
$runtimeAssets = Join-Path $OutputDirectory 'assets'
New-Item -ItemType Directory -Force $runtimeAssets | Out-Null
foreach ($name in 'mascot.png','youxu.png','youxu.ico') {
    $from = Join-Path $assetDir $name
    $to = Join-Path $runtimeAssets $name
    if ([IO.Path]::GetFullPath($from) -ne [IO.Path]::GetFullPath($to)) {
        Copy-Item -LiteralPath $from -Destination $to -Force
    }
}
Write-Output 'BUILD OK'
