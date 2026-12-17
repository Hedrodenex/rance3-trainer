[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $SkipBuild) {
    & (Join-Path $projectRoot 'scripts\build.ps1')
    if (-not $? -or $LASTEXITCODE -ne 0) {
        throw '构建失败。'
    }
}

$checkExe = Join-Path $projectRoot 'build\R3Check.exe'
if (-not (Test-Path -LiteralPath $checkExe)) {
    throw "找不到测试所需文件：$checkExe"
}

$output = & $checkExe --selftest 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "R3Check 自检失败：$($output -join [Environment]::NewLine)"
}
$text = $output | Out-String
foreach ($expected in 'parser=OK', 'byteIsolation=OK', 'malformedInputs=OK', 'cliParser=OK', 'selftest=OK') {
    if ($text -notmatch ('(?m)^' + [regex]::Escape($expected) + '\r?$')) {
        throw "自检输出缺少：$expected"
    }
}

$assembly = [Reflection.Assembly]::LoadFrom($checkExe)
$programType = $assembly.GetType('R3Trainer.Check.Program', $true)
$formatType = $assembly.GetType('R3Trainer.Core.SaveFormat', $true)
$buildFixture = $programType.GetMethod(
    'BuildSyntheticSave',
    [Reflection.BindingFlags]'NonPublic,Static')
if (-not $buildFixture) {
    throw '找不到合成存档生成器。'
}

$tempRoot = [IO.Path]::GetFullPath((Join-Path ([IO.Path]::GetTempPath()) (
    'rance3-trainer-tests-' + [Guid]::NewGuid().ToString('N'))))
$systemTemp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
if (-not $tempRoot.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
    throw '临时测试目录校验失败。'
}

try {
    New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null
    $leftPath = Join-Path $tempRoot 'RANCE3SA.asd'
    $rightPath = Join-Path $tempRoot 'RANCE3SB.asd'
    $leftBytes = [byte[]]$buildFixture.Invoke(
        $null,
        @([Enum]::Parse($formatType, 'System38SaveData')))
    $rightBytes = [byte[]]$leftBytes.Clone()
    $pageOffset = [BitConverter]::ToInt32($rightBytes, 0x870)
    $moneyOffset = $pageOffset + 16 + 93 * 2
    $rightBytes[$moneyOffset] = [byte](888 -band 0xff)
    $rightBytes[$moneyOffset + 1] = [byte]((888 -shr 8) -band 0xff)
    [IO.File]::WriteAllBytes($leftPath, $leftBytes)
    [IO.File]::WriteAllBytes($rightPath, $rightBytes)
    $leftHash = (Get-FileHash -LiteralPath $leftPath -Algorithm SHA256).Hash

    $inspectText = (& $checkExe inspect $leftPath 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0) {
        throw "inspect 命令失败：$inspectText"
    }
    if ($inspectText -notmatch '(?m)^format=System38SaveData\r?$' -or
        $inspectText -notmatch '(?m)^VAR93=777 \[金钱; 静态确认\]\r?$' -or
        $inspectText -notmatch '(?m)^hasSystem38StackFooter=yes\r?$') {
        throw "inspect 输出不符合预期：$inspectText"
    }

    $roundTripText = (& $checkExe roundtrip $leftPath 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $roundTripText -notmatch '(?m)^roundtrip=OK\r?$') {
        throw "roundtrip 命令失败：$roundTripText"
    }
    if ((Get-FileHash -LiteralPath $leftPath -Algorithm SHA256).Hash -ne $leftHash) {
        throw 'roundtrip 命令修改了输入文件。'
    }

    $nonzeroText = (& $checkExe nonzero $leftPath 0 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $nonzeroText -notmatch '(?m)^VAR93=777 \[金钱\]\r?$') {
        throw "nonzero 命令失败：$nonzeroText"
    }

    $diffText = (& $checkExe diff $leftPath $rightPath --max 5 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or
        $diffText -notmatch '(?m)^page\[0\]\.VAR93: 777 -> 888 \[金钱\]\r?$' -or
        $diffText -notmatch '(?m)^differences=1\r?$') {
        throw "diff 命令失败：$diffText"
    }

    $diffVariants = @(
        @('diff', '--max', '5', $leftPath, $rightPath),
        @('diff', $leftPath, '--max', '5', $rightPath),
        @('diff', '--max=5', $leftPath, $rightPath),
        @('--max', '5', 'diff', $leftPath, $rightPath)
    )
    foreach ($variant in $diffVariants) {
        $variantText = (& $checkExe @variant 2>&1) -join "`n"
        if ($LASTEXITCODE -ne 0 -or
            $variantText -notmatch '(?m)^page\[0\]\.VAR93: 777 -> 888 \[金钱\]\r?$' -or
            $variantText -notmatch '(?m)^differences=1\r?$') {
            throw "参数顺序影响 diff 结果：$variantText"
        }
    }

    $helpText = (& $checkExe diff --help 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $helpText -notmatch 'R3Check diff') {
        throw "命令行帮助失败：$helpText"
    }

    $invalidCases = @(
        @('diff', $leftPath, $rightPath, '--max', '0'),
        @('diff', '--bogus', $leftPath, $rightPath),
        @('nonzero', $leftPath, '256'),
        @('inspect', $leftPath, '--max', '5'),
        @('unknown-command')
    )
    foreach ($invalidCase in $invalidCases) {
        $invalidText = (& $checkExe @invalidCase 2>&1) -join "`n"
        if ($LASTEXITCODE -ne 2 -or $invalidText -notmatch '参数错误：') {
            throw "非法参数没有以退出码 2 拒绝：$invalidText"
        }
    }
}
finally {
    if (Test-Path -LiteralPath $tempRoot) {
        $resolved = [IO.Path]::GetFullPath($tempRoot)
        if ($resolved.StartsWith($systemTemp, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

$global:LASTEXITCODE = 0
Write-Output 'R3Check tests passed.'

