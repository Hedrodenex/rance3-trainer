[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$SavePath,

    [ValidateRange(0, 65535)]
    [int]$Variable = 93,

    [ValidateRange(0, 65535)]
    [int]$Value = 999
)

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$checkExe = Join-Path $projectRoot 'build\R3Check.exe'
if (-not (Test-Path -LiteralPath $checkExe)) {
    & (Join-Path $projectRoot 'scripts\build.ps1')
    if (-not $? -or $LASTEXITCODE -ne 0) {
        throw '构建失败。'
    }
}

$source = [IO.Path]::GetFullPath($SavePath)
if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
    throw "找不到存档：$source"
}
if ([IO.Path]::GetExtension($source) -ine '.asd') {
    throw '只接受 .asd 存档文件。'
}

$sourceHashBefore = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
[void][Reflection.Assembly]::LoadFrom($checkExe)

$systemTemp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$tempRoot = [IO.Path]::GetFullPath((Join-Path $systemTemp (
    'rance3-m0-probe-' + [Guid]::NewGuid().ToString('N'))))
if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
    throw '临时目录校验失败。'
}

try {
    New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
    $workingPath = Join-Path $tempRoot 'working.asd'
    $candidatePath = Join-Path $tempRoot 'candidate.tmp'
    $backupPath = Join-Path $tempRoot 'working.asd.bak'
    $restorePath = Join-Path $tempRoot 'restore.tmp'
    $restoreBackupPath = Join-Path $tempRoot 'working.before-restore.bak'

    [IO.File]::Copy($source, $workingPath, $false)
    $originalBytes = [IO.File]::ReadAllBytes($workingPath)
    $save = [R3Trainer.Core.SaveContainer]::Load($workingPath)
    $format = $save.Format.ToString()
    $oldValue = $save.GetValue(0, $Variable)
    if ($oldValue -eq $Value) {
        throw "VAR$Variable 已经是 $Value，请选择不同的测试值。"
    }

    $save.SetValue(0, $Variable, $Value)
    $candidateBytes = [byte[]]$save.ToArray()
    if ($candidateBytes.Length -ne $originalBytes.Length) {
        throw '改动后的文件长度发生变化。'
    }

    $pageOffset = [BitConverter]::ToInt32($originalBytes, 0x870)
    $targetOffset = $pageOffset + 16 + $Variable * 2
    for ($index = 0; $index -lt $originalBytes.Length; $index++) {
        if ($index -eq $targetOffset -or $index -eq ($targetOffset + 1)) {
            continue
        }
        if ($candidateBytes[$index] -ne $originalBytes[$index]) {
            throw "非目标字节在偏移 $index 被修改。"
        }
    }
    $candidateTarget = [BitConverter]::ToUInt16($candidateBytes, $targetOffset)
    if ($candidateTarget -ne $Value) {
        throw '目标变量写入后的字节值不正确。'
    }

    [IO.File]::WriteAllBytes($candidatePath, $candidateBytes)
    $reloaded = [R3Trainer.Core.SaveContainer]::FromBytes($candidateBytes)
    if ($reloaded.GetValue(0, $Variable) -ne $Value) {
        throw '改动候选重新解析失败。'
    }

    $candidateHash = (Get-FileHash -LiteralPath $candidatePath -Algorithm SHA256).Hash
    [IO.File]::Replace($candidatePath, $workingPath, $backupPath)
    if ((Get-FileHash -LiteralPath $workingPath -Algorithm SHA256).Hash -ne $candidateHash) {
        throw '替换后的工作副本与候选文件不一致。'
    }
    if ((Get-FileHash -LiteralPath $backupPath -Algorithm SHA256).Hash -ne $sourceHashBefore) {
        throw '自动备份与原始存档不一致。'
    }

    $roundTripText = (& $checkExe roundtrip $workingPath 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $roundTripText -notmatch '(?m)^roundtrip=OK\r?$') {
        throw "改动候选未通过 R3Check：$roundTripText"
    }

    [IO.File]::Copy($backupPath, $restorePath, $false)
    [IO.File]::Replace($restorePath, $workingPath, $restoreBackupPath)
    $restoredHash = (Get-FileHash -LiteralPath $workingPath -Algorithm SHA256).Hash
    if ($restoredHash -ne $sourceHashBefore) {
        throw '从备份恢复后的文件与原始存档不一致。'
    }

    $sourceHashAfter = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    if ($sourceHashAfter -ne $sourceHashBefore) {
        throw '探测过程修改了源存档。'
    }

    Write-Output "format=$format"
    Write-Output "variable=VAR$Variable"
    Write-Output "value=$oldValue->$Value"
    Write-Output 'candidateParse=OK'
    Write-Output 'nonTargetBytesUnchanged=yes'
    Write-Output 'replacedFileMatchesCandidate=yes'
    Write-Output 'backupMatchesOriginal=yes'
    Write-Output 'restoreMatchesOriginal=yes'
    Write-Output 'sourceUnchanged=yes'
    Write-Output 'probe=OK'
}
finally {
    if (Test-Path -LiteralPath $tempRoot) {
        $resolved = [IO.Path]::GetFullPath($tempRoot)
        if ($resolved.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

