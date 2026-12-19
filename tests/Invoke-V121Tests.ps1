[CmdletBinding()]
param(
    [string]$RealSavePath,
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

$frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $frameworkCompiler)) {
    $frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $frameworkCompiler)) {
    throw '找不到 .NET Framework C# 编译器 csc.exe。'
}

$buildDir = Join-Path $projectRoot 'build'
$coreSources = @(
    (Join-Path $projectRoot 'tests\TestFixtures.cs'),
    (Join-Path $projectRoot 'src\Core\SaveContainer.cs'),
    (Join-Path $projectRoot 'src\Core\ProcessGuard.cs'),
    (Join-Path $projectRoot 'src\Core\SaveWriter.cs'),
    (Join-Path $projectRoot 'src\Core\BackupHistory.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Items.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Switches.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Equipment.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3StoryItems.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Profile.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Progress.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Diagnostics.cs')
)
$coreTestOut = Join-Path $buildDir 'R3CoreTests.exe'
$coreTestArgs = @(
    '/nologo', '/optimize+', '/codepage:65001', '/target:exe', '/platform:anycpu',
    "/out:$coreTestOut", '/r:System.dll', '/r:System.Core.dll',
    (Join-Path $projectRoot 'tests\CoreTests.cs')
) + $coreSources
& $frameworkCompiler @coreTestArgs
if ($LASTEXITCODE -ne 0) {
    throw '核心测试程序编译失败。'
}

$uiTestOut = Join-Path $buildDir 'R3UiSmoke.exe'
$uiSources = @(
    (Join-Path $projectRoot 'tests\TestFixtures.cs'),
    (Join-Path $projectRoot 'tests\UiSmoke.cs'),
    (Join-Path $projectRoot 'src\AssemblyInfo.cs'),
    (Join-Path $projectRoot 'src\Program.cs'),
    (Join-Path $projectRoot 'src\UI\DpiLayout.cs'),
    (Join-Path $projectRoot 'src\UI\ChangePreviewDialog.cs'),
    (Join-Path $projectRoot 'src\UI\TrainerForm.cs'),
    (Join-Path $projectRoot 'src\Core\SaveContainer.cs'),
    (Join-Path $projectRoot 'src\Core\ProcessGuard.cs'),
    (Join-Path $projectRoot 'src\Core\SaveWriter.cs'),
    (Join-Path $projectRoot 'src\Core\BackupHistory.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Items.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Switches.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Equipment.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3StoryItems.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Profile.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Progress.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Diagnostics.cs')
)
$uiTestArgs = @(
    '/nologo', '/optimize+', '/codepage:65001', '/target:exe', '/platform:anycpu',
    '/main:R3Trainer.Tests.UiSmoke', "/out:$uiTestOut",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
) + $uiSources
& $frameworkCompiler @uiTestArgs
if ($LASTEXITCODE -ne 0) {
    throw '界面烟雾测试程序编译失败。'
}

$coreOutput = (& $coreTestOut 2>&1) -join "`n"
if ($LASTEXITCODE -ne 0 -or $coreOutput -notmatch '(?m)^coreTests=OK\r?$') {
    throw "核心测试失败：$coreOutput"
}
Write-Output '核心测试通过。'

$screenshotPath = Join-Path $buildDir 'ui-smoke.png'
$uiOutput = (& $uiTestOut --screenshot $screenshotPath 2>&1) -join "`n"
if ($LASTEXITCODE -ne 0 -or $uiOutput -notmatch '(?m)^uiSmoke=OK\r?$') {
    throw "界面烟雾测试失败：$uiOutput"
}
if (-not (Test-Path -LiteralPath $screenshotPath)) {
    throw '界面烟雾测试没有生成截图。'
}
Write-Output '界面烟雾测试通过。'

$dpiTestOut = Join-Path $buildDir 'R3DpiSmoke.exe'
$dpiSources = @(
    (Join-Path $projectRoot 'tests\TestFixtures.cs'),
    (Join-Path $projectRoot 'tests\R3DpiSmoke.cs'),
    (Join-Path $projectRoot 'src\AssemblyInfo.cs'),
    (Join-Path $projectRoot 'src\Program.cs'),
    (Join-Path $projectRoot 'src\UI\DpiLayout.cs'),
    (Join-Path $projectRoot 'src\UI\ChangePreviewDialog.cs'),
    (Join-Path $projectRoot 'src\UI\TrainerForm.cs'),
    (Join-Path $projectRoot 'src\Core\SaveContainer.cs'),
    (Join-Path $projectRoot 'src\Core\ProcessGuard.cs'),
    (Join-Path $projectRoot 'src\Core\SaveWriter.cs'),
    (Join-Path $projectRoot 'src\Core\BackupHistory.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Items.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Switches.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Equipment.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3StoryItems.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Profile.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Progress.cs'),
    (Join-Path $projectRoot 'src\Rance3\R3Diagnostics.cs')
)
$dpiTestArgs = @(
    '/nologo', '/optimize+', '/codepage:65001', '/target:winexe', '/platform:anycpu',
    '/main:R3Trainer.Tests.DpiSmoke', "/out:$dpiTestOut",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
    "/win32manifest:$(Join-Path $projectRoot 'src\app.manifest')"
) + $dpiSources
& $frameworkCompiler @dpiTestArgs
if ($LASTEXITCODE -ne 0) {
    throw '真实 DPI 界面测试程序编译失败。'
}

$dpiResultPath = Join-Path $buildDir 'dpi-smoke.txt'
$dpiShotPrefix = Join-Path $buildDir 'dpi-shot'
$dpiArguments = '"{0}" "{1}"' -f $dpiShotPrefix, $dpiResultPath
$dpiProcess = Start-Process -FilePath $dpiTestOut -ArgumentList $dpiArguments -PassThru -Wait
$dpiText = if (Test-Path -LiteralPath $dpiResultPath) {
    Get-Content -LiteralPath $dpiResultPath -Raw
} else {
    ''
}
if ($dpiProcess.ExitCode -ne 0 -or $dpiText -notmatch '(?m)^dpi\.layout=OK\r?$') {
    throw "真实 DPI 界面测试失败：$dpiText"
}
Write-Output '真实 DPI 界面测试通过。'

$checkTest = Join-Path $projectRoot 'tests\Invoke-R3CheckTests.ps1'
& $checkTest -SkipBuild
if (-not $? -or $LASTEXITCODE -ne 0) {
    throw 'R3Check 回归测试失败。'
}

if ($RealSavePath) {
    $source = [IO.Path]::GetFullPath($RealSavePath)
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
        throw "找不到真实存档：$source"
    }
    $hashBefore = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    $realOutput = (& $coreTestOut --real-save $source 2>&1) -join "`n"
    if ($LASTEXITCODE -ne 0 -or $realOutput -notmatch '(?m)^realSaveTests=OK\r?$') {
        throw "真实存档副本测试失败：$realOutput"
    }
    $hashAfter = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    if ($hashBefore -ne $hashAfter) {
        throw '真实存档副本测试修改了源文件。'
    }
    Write-Output '真实存档副本测试通过，源文件未改动。'
}

Write-Output 'v1.2.1 tests passed.'

