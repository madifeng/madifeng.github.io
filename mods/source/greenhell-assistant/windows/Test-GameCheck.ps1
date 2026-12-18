#requires -Version 5.1
# Synthetic inputs in an isolated folder. Does not launch Steam or open personal saves.
$ErrorActionPreference='Stop'
$entry=Join-Path $PSScriptRoot 'Invoke-GameCheck.ps1'
$fixture=Join-Path ([IO.Path]::GetTempPath()) ('gha-qa-'+[guid]::NewGuid().ToString('N'))
$prior=$env:LOCALAPPDATA
function Expect-Failure([scriptblock]$Action,[string]$Reason) {
    try { & $Action | Out-Null }
    catch { if($_.Exception.Message -match $Reason){return}; throw }
    throw "Expected failure $Reason"
}
try {
    . $entry -Phase Package
    $env:LOCALAPPDATA=Join-Path $fixture 'local'
    $testGame=Join-Path $fixture 'Game [sample]'
    $remote=Join-Path $fixture 'userdata/100/815370/remote'
    $qa=Join-Path $testGame 'BepInEx/config/GreenHellAssistant'
    foreach($sub in "$remote/coop","$qa/Diagnostics","$qa/SaveBackups","$testGame/BepInEx/plugins","$testGame/BepInEx/core","$testGame/GH_Data/Managed"){
        [void][IO.Directory]::CreateDirectory($sub)
    }
    $baseline=Join-Path $remote 'SPSlot0.sav'
    [IO.File]::WriteAllText($baseline,'synthetic initial')
    [IO.File]::WriteAllText("$remote/coop/client.sav",'synthetic client')
    Expect-Failure {Copy-SaveSnapshot $fixture} 'active Green Hell'
    Copy-SaveSnapshot $remote
    $copies=@(Get-ChildItem -LiteralPath $env:LOCALAPPDATA -File -Recurse)
    if($copies.Count -ne 2 -or !(Test-Path -LiteralPath "$remote/coop/client.sav")){throw 'Incomplete snapshot.'}
    $before=($copies | Where-Object Name -eq 'SPSlot0.sav').FullName
    $hash=(Get-FileHash -LiteralPath $before -Algorithm SHA256).Hash
    [IO.File]::WriteAllText($baseline,'synthetic changed')
    $copy="$qa/SaveBackups/SPSlot0-20261218-111211123-$($hash.Substring(0,24)).sav"
    [IO.File]::Copy($before,$copy)
    & $entry -Phase VerifyCopy -GameDir $testGame -ReferenceSlot $before
    Expect-Failure { & $entry -Phase VerifyCopy -GameDir $testGame -ReferenceSlot $baseline } 'verified independent snapshot'
    [IO.File]::WriteAllText($copy,'bad')
    Expect-Failure { & $entry -Phase VerifyCopy -GameDir $testGame -ReferenceSlot $before } 'No byte-matching'
    foreach($file in 'GH.exe','GH_Data/Managed/Assembly-CSharp.dll','BepInEx/core/BepInEx.dll','winhttp.dll','BepInEx/plugins/GreenHellAssistant.dll'){
        [IO.File]::WriteAllText((Join-Path $testGame $file),'placeholder')
    }
    Expect-Failure { & $entry -Phase Prepare -GameDir $testGame -RemoteDir $remote } 'one GreenHellAssistant.dll'
    # Rehearse the real Prepare path against a dummy installation under the fixture.
    $zip=[IO.Compression.ZipFile]::OpenRead($release.Archive)
    try {
        $item=$zip.GetEntry('BepInEx/plugins/GreenHellAssistant/GreenHellAssistant.dll')
        [IO.Compression.ZipFileExtensions]::ExtractToFile($item,"$testGame/BepInEx/plugins/GreenHellAssistant.dll",$true)
    } finally { $zip.Dispose() }
    if(!(Get-Process -Name GH -ErrorAction SilentlyContinue)){
        $report=(& $entry -Phase Prepare -GameDir $testGame -RemoteDir $remote) -join ' '
        if($report -notmatch 'SNAPSHOT verified files=2'){throw 'Missing verified state.'}
        if((Get-FileHash -LiteralPath $before -Algorithm SHA256).Hash -ne $hash){throw 'Snapshot overwritten.'}
    }else{
        Expect-Failure {& $entry -Phase Prepare -GameDir $testGame -RemoteDir $remote} 'Game is running'
    }
    $start=[DateTime]::UtcNow.AddSeconds(-3)
    $log=Join-Path $testGame 'BepInEx/LogOutput.log'
    $version=$release.Version
    [IO.File]::WriteAllText($log,"GreenHell Assistant $version | target Steam 123 | Unity demo")
    [IO.File]::SetLastWriteTimeUtc($log,$start.AddMinutes(-1))
    Expect-Failure {Read-SessionEvidence $testGame $start $version} 'Stale'
    [IO.File]::SetLastWriteTimeUtc($log,[DateTime]::UtcNow)
    [IO.File]::AppendAllText($log,[Environment]::NewLine+'[Message:   BepInEx] BepInEx 5 demo')
    Expect-Failure {Read-SessionEvidence $testGame $start $version} 'No matching plugin'
    [IO.File]::AppendAllText($log,[Environment]::NewLine+"GreenHell Assistant $version | target Steam 123 | Unity demo")
    $stats=@"
GreenHell Assistant $version · Game synthetic
旧档备份入口 · 读 2 · 写 1
存读档检查 · 模拟 · 风险 0
绳子观测 11 根
竹材峰值 6
DO_NOT_EXPORT
"@
    $past="$qa/Diagnostics/20000101-000000-000-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.txt"
    [IO.File]::WriteAllText($past,$stats)
    $out=(Read-SessionEvidence $testGame $start $version) -join ' '
    if($out -notmatch 'UNKNOWN no unique'){throw 'Accepted evidence of previous session.'}
    $current="$qa/Diagnostics/$($start.AddSeconds(1).ToString('yyyyMMdd-HHmmss-fff'))-bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.txt"
    [IO.File]::WriteAllText($current,$stats)
    $out=(Read-SessionEvidence $testGame $start $version) -join ' '
    if($out -notmatch 'rope count=11' -or $out -notmatch 'read/write hooks=2/1' -or $out -match 'DO_NOT_EXPORT'){throw 'Incorrect or unfiltered summary.'}
    [IO.File]::WriteAllText($current,$stats.Replace('风险 0','风险 1'))
    Expect-Failure {Read-SessionEvidence $testGame $start $version} 'Save warning'
    [IO.File]::WriteAllText($current,$stats.Replace('写 1','写 0'))
    Expect-Failure {Read-SessionEvidence $testGame $start $version} 'incomplete hooks'
    [IO.File]::WriteAllText($current,$stats.Replace($version,'0.0.0'))
    Expect-Failure {Read-SessionEvidence $testGame $start $version} 'Wrong diagnostic'
    Write-Output 'PASS script fixtures only. No actual gameplay or Windows runtime result.'
} finally {
    $env:LOCALAPPDATA=$prior
    if(Test-Path -LiteralPath $fixture){[IO.Directory]::Delete($fixture,$true)}
}
