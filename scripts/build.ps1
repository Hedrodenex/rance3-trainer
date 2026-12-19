[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$buildDir = Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

$frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $frameworkCompiler)) {
    $frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $frameworkCompiler)) {
    $command = Get-Command csc.exe -ErrorAction SilentlyContinue
    if (-not $command) {
        throw '找不到 .NET Framework C# 编译器 csc.exe。请先安装 .NET Framework 4.x。'
    }
    $frameworkCompiler = $command.Source
}

$coreSources = @(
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

$checkOut = Join-Path $buildDir 'R3Check.exe'
$checkSources = @(
    (Join-Path $projectRoot 'src\Core\SaveContainer.cs'),
    (Join-Path $projectRoot 'src\R3Check\Program.cs')
)
$checkArguments = @(
    '/nologo',
    '/optimize+',
    '/codepage:65001',
    '/target:exe',
    '/platform:anycpu',
    "/out:$checkOut",
    '/r:System.dll',
    '/r:System.Core.dll'
) + $checkSources

& $frameworkCompiler @checkArguments
if ($LASTEXITCODE -ne 0) {
    throw "R3Check 编译失败，退出码 $LASTEXITCODE。"
}
Write-Output "已生成：$checkOut"

$trainerOut = Join-Path $buildDir 'R3Trainer.exe'
$trainerSources = @(
    (Join-Path $projectRoot 'src\AssemblyInfo.cs'),
    (Join-Path $projectRoot 'src\Program.cs'),
    (Join-Path $projectRoot 'src\UI\DpiLayout.cs'),
    (Join-Path $projectRoot 'src\UI\ChangePreviewDialog.cs'),
    (Join-Path $projectRoot 'src\UI\TrainerForm.cs')
) + $coreSources
$trainerArguments = @(
    '/nologo',
    '/optimize+',
    '/codepage:65001',
    '/target:winexe',
    '/platform:anycpu',
    "/out:$trainerOut",
    "/win32manifest:$(Join-Path $projectRoot 'src\app.manifest')",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
) + $trainerSources

& $frameworkCompiler @trainerArguments
if ($LASTEXITCODE -ne 0) {
    throw "R3Trainer 编译失败，退出码 $LASTEXITCODE。"
}
Write-Output "已生成：$trainerOut"

