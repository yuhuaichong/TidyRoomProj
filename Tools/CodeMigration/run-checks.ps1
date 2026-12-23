param([string]$UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.3.15f1/Editor/Unity.exe')
$ErrorActionPreference = 'Stop'
$repoPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$projectPath = Join-Path $repoPath 'TidyRoomProj'
$reportPath = Join-Path $repoPath 'Analysis/CodeMigration'
New-Item -ItemType Directory -Path $reportPath -Force | Out-Null
if (!(Test-Path -LiteralPath $UnityEditor)) { throw "Unity editor not found: $UnityEditor" }
$checks = @(
    @{ Name = 'references'; Method = 'LxHdCode.EditorTools.LxHdMigrationAudit.Verify'; Quit = $true },
    @{ Name = 'android'; Method = 'LxHdCode.EditorTools.LxHdMigrationAudit.CompileAndroid'; Quit = $true },
    @{ Name = 'core'; Method = 'LxHdCode.EditorTools.LxHdMigrationPlayAudit.Core'; Quit = $false },
    @{ Name = 'resume'; Method = 'LxHdCode.EditorTools.LxHdMigrationPlayAudit.Resume'; Quit = $false },
    @{ Name = 'protocol'; Method = 'LxHdCode.EditorTools.BackendProtocolValidation.RunEntryEntry'; Quit = $false },
    @{ Name = 'commerce'; Method = 'LxHdCode.EditorTools.LxHdMigrationPlayAudit.Commerce'; Quit = $false }
)
$results = @()
foreach ($check in $checks) {
    $logPath = Join-Path $reportPath ('unity-final-' + $check.Name + '.log')
    $unityArguments = '-batchmode -projectPath "' + $projectPath + '" -executeMethod ' + $check.Method + ' -logFile "' + $logPath + '"'
    if ($check.Quit) { $unityArguments += ' -quit' }
    Write-Output ('Running Unity check: ' + $check.Name)
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $UnityEditor -ArgumentList $unityArguments -WindowStyle Hidden -PassThru
    while (!$process.WaitForExit(1000)) {
        if ($timer.Elapsed.TotalSeconds -gt 300) {
            Stop-Process -Id $process.Id
            throw ('Unity check timed out: ' + $check.Name + '. Log: ' + $logPath)
        }
    }
    $process.Refresh()
    $entry = @{ check = $check.Name; exitCode = $process.ExitCode; seconds = [Math]::Round($timer.Elapsed.TotalSeconds, 2); log = $logPath }
    $results += $entry
    ConvertTo-Json -InputObject $results -Depth 4 | Set-Content -LiteralPath (Join-Path $reportPath 'final-checks.json') -Encoding utf8
    Write-Output ($check.Name + ': exit ' + $process.ExitCode + ', ' + $entry.seconds + ' seconds')
    if ($process.ExitCode -ne 0) { throw ('Unity check failed: ' + $check.Name + '. Log: ' + $logPath) }
}
Copy-Item -LiteralPath (Join-Path $repoPath 'Analysis/Validation/server-protocol.txt') -Destination (Join-Path $reportPath 'server-protocol.txt')
Write-Output 'All final Unity checks passed.'
