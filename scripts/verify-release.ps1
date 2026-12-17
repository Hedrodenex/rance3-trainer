[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$version = (Get-Content -LiteralPath (Join-Path $projectRoot 'VERSION') -Raw).Trim()
$packageName = "Rance3Trainer-v$version"
$zipPath = Join-Path $projectRoot "dist\$packageName.zip"
$zipHashPath = "$zipPath.sha256"

if (-not (Test-Path -LiteralPath $zipPath -PathType Leaf)) {
    throw "找不到发布包：$zipPath"
}
if (-not (Test-Path -LiteralPath $zipHashPath -PathType Leaf)) {
    throw "找不到发布包校验文件：$zipHashPath"
}

$expectedEntries = @(
    'CHANGELOG.md',
    'DISCLAIMER.md',
    'LICENSE',
    'PRIVACY.md',
    'R3Trainer.exe',
    'README.md',
    'SHA256SUMS.txt'
)
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $actualEntries = @($archive.Entries | ForEach-Object { $_.FullName } | Sort-Object)
} finally {
    $archive.Dispose()
}
$expectedSorted = @($expectedEntries | Sort-Object)
if (Compare-Object -ReferenceObject $expectedSorted -DifferenceObject $actualEntries) {
    throw "发布包文件清单不符合预期：$($actualEntries -join ', ')"
}

$forbiddenExtensions = '.asd', '.ald', '.dmp', '.bak', '.pdb', '.zip', '.tmp', '.log'
$badEntry = $actualEntries | Where-Object {
    $forbiddenExtensions -contains [IO.Path]::GetExtension($_).ToLowerInvariant()
}
if ($badEntry) {
    throw "发布包包含不允许的文件：$($badEntry -join ', ')"
}

$actualZipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$recordedLine = (Get-Content -LiteralPath $zipHashPath -TotalCount 1).Trim()
if ($recordedLine -ne "$actualZipHash  $packageName.zip") {
    throw '发布包外部 SHA-256 文件不匹配。'
}

$tempRoot = [IO.Path]::GetFullPath((Join-Path (
    [IO.Path]::GetTempPath()) (
    'rance3-trainer-verify-' + [Guid]::NewGuid().ToString('N'))))
$systemTemp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
    throw '临时校验目录校验失败。'
}

$sensitiveValues = New-Object Collections.Generic.List[string]
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot '..')).TrimEnd('\', '/')
$sensitiveValues.Add($workspaceRoot)
$sensitiveValues.Add($projectRoot)
foreach ($environmentName in 'USERPROFILE', 'USERNAME', 'COMPUTERNAME') {
    $value = [Environment]::GetEnvironmentVariable($environmentName)
    if ($value -and $value.Length -ge 5) {
        $sensitiveValues.Add($value)
    }
}
$absolutePathPattern = '(?i)(?<![A-Za-z0-9])[A-Z]:\\'

function Assert-PublicText {
    param(
        [string]$Label,
        [string]$Text
    )

    foreach ($value in $sensitiveValues) {
        if ($value -and $Text.IndexOf($value, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "$Label 检出本机隐私值。"
        }
    }
    if ([regex]::IsMatch($Text, $absolutePathPattern)) {
        throw "$Label 检出本机绝对路径。"
    }
}

try {
    [IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $tempRoot)

    foreach ($fileName in $actualEntries) {
        $path = Join-Path $tempRoot $fileName
        $bytes = [IO.File]::ReadAllBytes($path)
        $ascii = [Text.Encoding]::ASCII.GetString($bytes)
        $unicode = [Text.Encoding]::Unicode.GetString($bytes)
        $utf8 = [Text.Encoding]::UTF8.GetString($bytes)
        $haystack = $ascii + "`n" + $unicode + "`n" + $utf8
        Assert-PublicText -Label "发布文件 $fileName" -Text $haystack
    }

    $workspaceTextFiles = @()
    foreach ($directoryName in 'src', 'scripts', 'tests', 'docs') {
        $directory = Join-Path $projectRoot $directoryName
        if (Test-Path -LiteralPath $directory -PathType Container) {
            $workspaceTextFiles += Get-ChildItem -LiteralPath $directory -Recurse -File |
                Where-Object { $_.Extension -in '.cs', '.ps1', '.manifest', '.md' }
        }
    }
    foreach ($fileName in 'README.md', 'PRIVACY.md', 'DISCLAIMER.md', 'LICENSE',
        'CHANGELOG.md', 'VERSION', '.gitignore') {
        $workspaceTextFiles += Get-Item -LiteralPath (Join-Path $projectRoot $fileName)
    }
    foreach ($file in $workspaceTextFiles) {
        $text = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8)
        Assert-PublicText -Label "工程文件 $($file.Name)" -Text $text
    }

    $trainerPath = Join-Path $tempRoot 'R3Trainer.exe'
    $versionInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($trainerPath)
    if ($versionInfo.FileVersion -ne "$version.0" -or
        ($versionInfo.ProductVersion -ne $version -and $versionInfo.ProductVersion -ne "$version.0")) {
        throw "可执行文件版本元数据不符合 $version。"
    }
    if ($versionInfo.ProductName -ne 'Rance3 Save Trainer' -or
        $versionInfo.CompanyName -ne 'rance3-trainer contributors') {
        throw '可执行文件产品元数据不符合预期。'
    }
    $trainerBytes = [IO.File]::ReadAllBytes($trainerPath)
    $trainerText = [Text.Encoding]::UTF8.GetString($trainerBytes)
    if ($trainerText.IndexOf('asInvoker', [StringComparison]::Ordinal) -lt 0) {
        throw '可执行文件没有嵌入 asInvoker 权限清单。'
    }
    if ($trainerText.IndexOf('dpiAware', [StringComparison]::Ordinal) -lt 0) {
        throw '可执行文件没有嵌入 DPI 感知设置。'
    }

    $sumPath = Join-Path $tempRoot 'SHA256SUMS.txt'
    $sumLines = @(Get-Content -LiteralPath $sumPath)
    if ($sumLines.Count -ne ($expectedEntries.Count - 1)) {
        throw 'SHA256SUMS.txt 条目数量不符合预期。'
    }
    foreach ($line in $sumLines) {
        if ($line -notmatch '^([0-9a-f]{64})  (.+)$') {
            throw "无法解析校验行：$line"
        }
        $expectedHash = $Matches[1]
        $name = $Matches[2]
        if ($name -eq 'SHA256SUMS.txt') {
            throw 'SHA256SUMS.txt 不应包含自身。'
        }
        $target = Join-Path $tempRoot $name
        if (-not (Test-Path -LiteralPath $target -PathType Leaf)) {
            throw "校验清单引用了不存在的文件：$name"
        }
        $actualHash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actualHash -ne $expectedHash) {
            throw "文件校验失败：$name"
        }
    }

    Write-Output 'package.entries=OK'
    Write-Output 'privacy.scan=OK'
    Write-Output 'version.metadata=OK'
    Write-Output 'manifest.asInvoker=OK'
    Write-Output 'manifest.dpiAware=OK'
    Write-Output 'checksums=OK'
    Write-Output "zip.sha256=$actualZipHash"
} finally {
    if (Test-Path -LiteralPath $tempRoot) {
        if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
            throw '拒绝清理未通过路径校验的临时目录。'
        }
        Remove-Item -LiteralPath $tempRoot -Recurse -Force
    }
}
