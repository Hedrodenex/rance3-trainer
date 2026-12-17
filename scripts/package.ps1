[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$version = (Get-Content -LiteralPath (Join-Path $projectRoot 'VERSION') -Raw).Trim()
if (-not $version) {
    throw 'VERSION 文件为空。'
}

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot 'build.ps1')
    if (-not $? -or $LASTEXITCODE -ne 0) {
        throw '构建失败，停止打包。'
    }
}

$trainer = Join-Path $projectRoot 'build\R3Trainer.exe'
if (-not (Test-Path -LiteralPath $trainer -PathType Leaf)) {
    throw "找不到构建产物：$trainer"
}

$packageName = "Rance3Trainer-v$version"
$packageRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot 'build\package'))
$stage = [IO.Path]::GetFullPath((Join-Path $packageRoot $packageName))
if (-not $stage.StartsWith(
    $packageRoot + [IO.Path]::DirectorySeparatorChar,
    [StringComparison]::OrdinalIgnoreCase)) {
    throw '打包暂存目录校验失败。'
}
if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
New-Item -ItemType Directory -Path $stage -Force | Out-Null

$filesToPackage = @(
    $trainer,
    (Join-Path $projectRoot 'README.md'),
    (Join-Path $projectRoot 'LICENSE'),
    (Join-Path $projectRoot 'PRIVACY.md'),
    (Join-Path $projectRoot 'DISCLAIMER.md'),
    (Join-Path $projectRoot 'CHANGELOG.md')
)
foreach ($file in $filesToPackage) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        throw "发布包缺少文件：$file"
    }
    Copy-Item -LiteralPath $file -Destination (Join-Path $stage (Split-Path -Leaf $file))
}

$checksumLines = foreach ($file in (Get-ChildItem -LiteralPath $stage -File | Sort-Object Name)) {
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $($file.Name)"
}
$utf8NoBom = New-Object Text.UTF8Encoding($false)
[IO.File]::WriteAllLines(
    (Join-Path $stage 'SHA256SUMS.txt'),
    $checksumLines,
    $utf8NoBom)

$distDir = Join-Path $projectRoot 'dist'
New-Item -ItemType Directory -Path $distDir -Force | Out-Null
$zipPath = Join-Path $distDir "$packageName.zip"
$zipHashPath = "$zipPath.sha256"
Compress-Archive `
    -Path (Join-Path $stage '*') `
    -DestinationPath $zipPath `
    -CompressionLevel Optimal `
    -Force

$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$zipLine = "$zipHash  $packageName.zip"
[IO.File]::WriteAllLines($zipHashPath, @($zipLine), $utf8NoBom)

Write-Output "已生成：$zipPath"
Write-Output "已生成：$zipHashPath"
Write-Output "SHA-256：$zipHash"
