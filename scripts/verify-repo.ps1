[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$workspaceRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot '..')).TrimEnd('\', '/')
$forbiddenExtensions = @(
    '.exe', '.dll', '.pdb', '.asd', '.ald', '.bak', '.tmp', '.zip', '.7z', '.rar',
    '.dmp', '.log', '.dat', '.ogg', '.wav', '.mp3'
)

$sensitiveValues = New-Object Collections.Generic.List[string]
$sensitiveValues.Add($workspaceRoot)
$sensitiveValues.Add($projectRoot)
foreach ($environmentName in 'USERPROFILE', 'USERNAME', 'COMPUTERNAME') {
    $value = [Environment]::GetEnvironmentVariable($environmentName)
    if ($value -and $value.Length -ge 5) {
        $sensitiveValues.Add($value)
    }
}

$absolutePathPattern = '(?i)(?<![A-Za-z0-9])[A-Z]:\\'
$githubTokenPattern = '(?i)(?:gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,})'
$openAiTokenPattern = '\bsk-[A-Za-z0-9_-]{20,}\b'
$awsKeyPattern = '\bAKIA[0-9A-Z]{16}\b'
$bearerPattern = '(?i)\bAuthorization\s*:\s*Bearer\s+[A-Za-z0-9._-]{12,}'
$privateKeyPattern = '-----BEGIN ' + '(?:RSA |EC |OPENSSH )?' + 'PRIVATE KEY-----'
$sessionPattern = 'codex://' + 'threads/|(?i)\b(?:thread_id|session_id)\s*[:=]\s*[0-9a-f-]{8,}'

function Assert-TextSafe {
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
    foreach ($pattern in @(
        $githubTokenPattern,
        $openAiTokenPattern,
        $awsKeyPattern,
        $bearerPattern,
        $privateKeyPattern,
        $sessionPattern)) {
        if ([regex]::IsMatch($Text, $pattern)) {
            throw "$Label 检出疑似凭据或会话标识。"
        }
    }
}

$tracked = @(& git -C $projectRoot ls-files)
if ($LASTEXITCODE -ne 0) {
    throw '无法读取 Git 索引文件清单。'
}
foreach ($relativePath in $tracked) {
    $normalized = $relativePath.Replace('\', '/')
    if ($normalized -match '^(?:build|dist|bin|obj)/') {
        throw "Git 索引包含构建产物：$relativePath"
    }
    if ($forbiddenExtensions -contains [IO.Path]::GetExtension($relativePath).ToLowerInvariant()) {
        throw "Git 索引包含禁止文件：$relativePath"
    }
}

$repoFiles = @(& git -C $projectRoot ls-files --cached --others --exclude-standard)
if ($LASTEXITCODE -ne 0) {
    throw '无法读取仓库可见文件清单。'
}

$checked = 0
foreach ($relative in $repoFiles) {
    $file = Get-Item -LiteralPath (Join-Path $projectRoot $relative) -ErrorAction SilentlyContinue
    if (-not $file) {
        continue
    }
    $extension = $file.Extension.ToLowerInvariant()
    if ($forbiddenExtensions -contains $extension) {
        throw "仓库工作树包含禁止文件：$relative"
    }
    $text = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8)
    Assert-TextSafe -Label "仓库文件 $relative" -Text $text
    $checked++
}

if ($checked -lt 10) {
    throw "仓库文件数量异常：$checked"
}

Write-Output "repo.files=$checked"
Write-Output 'repo.fileTypes=OK'
Write-Output 'repo.tracked=OK'
Write-Output 'repo.privacy=OK'
Write-Output 'verifyRepo=OK'
