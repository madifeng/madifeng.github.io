#requires -Version 5.1
# Run from a trusted checkout. No installs, save edits, restores or game UI input.
[CmdletBinding()]
param(
    [ValidateSet('Package','Prepare','Observe','VerifyCopy')]
    [string]$Phase='Package',
    [string]$GameDir,
    [string]$RemoteDir,
    [string]$ReferenceSlot,
    [switch]$Launch
)
Set-StrictMode -Version 2
$ErrorActionPreference='Stop'

function Get-ReleaseInfo {
    $mods=(Get-Item -LiteralPath "$PSScriptRoot/../../..").FullName
    $raw=[IO.File]::ReadAllText((Join-Path $mods 'catalog.js'))
    $catalog=ConvertFrom-Json -InputObject ($raw -replace '^\s*window\.MDF_MODS\s*=\s*','' -replace ';\s*$','')
    $items=@($catalog | Where-Object { $_.id -eq 'greenhell-assistant' })
    if($items.Count -ne 1){throw 'Missing or ambiguous workshop entry.'}
    $v=$items[0].versions[0]
    $project=[xml][IO.File]::ReadAllText("$PSScriptRoot/../src/GreenHellAssistant.csproj")
    if($v.version -ne $project.Project.PropertyGroup.Version){throw 'Catalog and source versions differ.'}
    if($v.download -cnotmatch '^files/greenhell-assistant/greenhell-assistant-[a-f0-9]{16}\.zip$'){throw 'Unexpected download path.'}
    $file=Join-Path $mods $v.download
    if((Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash -ne $v.sha256){throw 'ZIP digest mismatch.'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead($file)
    try {
        $dll=$zip.GetEntry('BepInEx/plugins/GreenHellAssistant/GreenHellAssistant.dll')
        if($null -eq $dll -or $zip.Entries.Count -ne 2 -or $null -eq $zip.GetEntry('README.txt')){throw 'Unexpected package.'}
        $stream=$dll.Open()
        try { $hash=(Get-FileHash -Algorithm SHA256 -InputStream $stream).Hash }
        finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
    [pscustomobject]@{ Version=$v.version; DLL=$hash; Archive=$file }
}

function Copy-SaveSnapshot([string]$Source) {
    $src=Get-Item -LiteralPath $Source -Force
    if(!$src.PSIsContainer -or $src.FullName -notmatch '[\\/]userdata[\\/]\d+[\\/]815370[\\/]remote$'){
        throw 'Specify the active Green Hell Steam remote directory.'
    }
    if(!$env:LOCALAPPDATA){throw 'Local application data directory unavailable.'}
    $base=[IO.Path]::GetFullPath((Join-Path $env:LOCALAPPDATA 'GreenHellAssistant/WindowsQA'))
    $repo=(Get-Item -LiteralPath "$PSScriptRoot/../../../..").FullName
    if($base.StartsWith($repo,[StringComparison]::OrdinalIgnoreCase) -or
       $base.StartsWith($src.FullName,[StringComparison]::OrdinalIgnoreCase) -or
       $base -match '[\\/]userdata[\\/]'){throw 'Backup must be outside the checkout and Steam data.'}
    $dest=Join-Path $base ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N'))
    $pending=Join-Path $dest 'pending'
    # Reparse points are never followed. Keep failed copies separate from verified ones.
    function Get-SnapshotFiles([IO.DirectoryInfo]$Folder) {
        if($Folder.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked save directory.'}
        foreach($entry in $Folder.GetFileSystemInfos()){
            if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Linked save entry.'}
            if($entry -is [IO.DirectoryInfo]){Get-SnapshotFiles $entry}
            else {$entry}
        }
    }
    $files=@(Get-SnapshotFiles $src)
    if(!$files.Count){throw 'No files to back up. Check active Steam account or confirm a new, empty profile separately.'}
    $seen=@{}
    foreach($item in $files){
        $relative=$item.FullName.Substring($src.FullName.Length+1)
        $target=Join-Path $pending $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.File]::Copy($item.FullName,$target,$false)
        $seen[$relative]=(Get-FileHash -Algorithm SHA256 -LiteralPath $target).Hash
    }
    $after=@(Get-SnapshotFiles $src)
    if($after.Count -ne $seen.Count){throw 'Save file count changed. Do not launch.'}
    foreach($item in $after){
        $relative=$item.FullName.Substring($src.FullName.Length+1)
        if($seen[$relative] -ne (Get-FileHash -Algorithm SHA256 -LiteralPath $item.FullName).Hash){
            throw 'Save changed or copy failed verification. Do not launch.'
        }
    }
    [IO.Directory]::Move($pending,(Join-Path $dest 'remote'))
    Write-Output "SNAPSHOT verified files=$($seen.Count) local folder ID=$([IO.Path]::GetFileName($dest))"
}

function Test-SlotCopy([string]$Folder,[string]$Source) {
    $file=Get-Item -LiteralPath $Source
    if($file.FullName -match '[\\/]userdata[\\/]|[\\/]SaveBackups[\\/]|[\\/]pending[\\/]' -or
       ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Choose a verified independent snapshot, not live or pending data.'}
    if($file.Name -notmatch '^[SM]PSlot\d{1,4}\.sav$' -or $file.Length -eq 0){throw 'Use an independent, pre-operation copy of a nonempty slot.'}
    $original=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $pattern='^'+[regex]::Escape($file.BaseName)+'-\d{8}-\d{9}-'+$original.Substring(0,24)+'\.sav$'
    foreach($entry in (Get-ChildItem -LiteralPath $Folder -File -Filter '*.sav')){
        if($entry.Name -match $pattern -and $entry.Length -eq $file.Length -and
           (Get-FileHash -LiteralPath $entry.FullName -Algorithm SHA256).Hash -eq $original){
            Write-Output 'COPY same slot and SHA-256. Reused copies do not prove a new hook fired.'
            return
        }
    }
    throw 'No byte-matching prior slot copy. Stop overwrite testing.'
}

function Read-SessionEvidence([string]$Root,[datetime]$Started,[string]$Version) {
    $log=Get-Item -LiteralPath (Join-Path $Root 'BepInEx/LogOutput.log')
    if($log.LastWriteTimeUtc -lt $Started){throw 'Stale loader log.'}
    $reader=[IO.StreamReader]::new([IO.File]::Open($log.FullName,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite))
    try { $text=$reader.ReadToEnd() } finally { $reader.Dispose() }
    # A loader that appends logs may contain older sessions. Ignore earlier banners.
    $text=($text -split '(?im)^\[Message\s*:\s*BepInEx\s*\]\s*BepInEx\s+\d')[ -1 ]
    $startup='GreenHell Assistant '+[regex]::Escape($Version)+' \| target Steam \d+ \| Unity '
    if($text -notmatch $startup){throw 'No matching plugin start. Wait for the main menu and recheck.'}
    if($text -match '旧档备份入口 · 读 (\d+) · 写 (\d+)'){
        Write-Output "LOADER read/write hooks=$($Matches[1])/$($Matches[2])"
        if($Matches[1] -eq '0' -or $Matches[2] -eq '0'){throw 'Incomplete backup hooks in loader log.'}
    }
    $errors=@($text -split '\r?\n' | Where-Object {$_ -match '(?i)(error|exception|fatal)' -and $_ -match 'GreenHell\s*Assistant'})
    Write-Output "LOADER matching startup line found. Related error lines=$($errors.Count). Confirm the current session."
    if($errors.Count){throw 'Inspect loader errors locally before loading any save.'}
    $folder=Join-Path $Root 'BepInEx/config/GreenHellAssistant/Diagnostics'
    $fresh=@()
    if(Test-Path -LiteralPath $folder){
        $fresh=@(Get-ChildItem -LiteralPath $folder -File -Filter '*.txt' | Where-Object {
            if($_.Name -match '^(\d{8}-\d{6}-\d{3})-[a-f0-9]{32}\.txt$'){
                $time=[datetime]::ParseExact($Matches[1],'yyyyMMdd-HHmmss-fff',[Globalization.CultureInfo]::InvariantCulture)
                $time -ge $Started -and $time -le [datetime]::UtcNow -and $_.LastWriteTimeUtc -ge $Started
            }
        })
    }
    if($fresh.Count -ne 1){
        Write-Output 'UNKNOWN no unique new diagnostic. With F9 off, verify the loader log and observe the game before enabling F9.'
        return
    }
    $s=[IO.File]::ReadAllText($fresh[0].FullName)
    if(!$s.Contains("GreenHell Assistant $Version · Game ")){throw 'Wrong diagnostic version.'}
    # Output only known labels and numeric observations, never raw log lines or account data.
    $patterns=[ordered]@{
        'read/write hooks'='旧档备份入口 · 读 (\d+) · 写 (\d+)'
        'lookup/stack/shoulder requests'='按名找到 (\d+) 次 · 堆叠补位 (\d+) 次 · 肩扛补位 (\d+) 次'
        'alerts'='存读档检查 · [^\r\n]* · 风险 (\d+)'
        'rope count'='绳子观测 (\d+) 根'
        'bamboo peak'='竹材峰值 (\d+)'
    }
    foreach($key in $patterns.Keys){
        $hit=[regex]::Match($s,$patterns[$key])
        if($hit.Success){
            $values=@($hit.Groups | Select-Object -Skip 1 | ForEach-Object {$_.Value})
            Write-Output "$key=$($values -join '/')"
            if(($key -eq 'alerts' -and [int]$values[0] -gt 0) -or ($key -eq 'read/write hooks' -and $values -contains '0')){
                throw 'Save warning or incomplete hooks. Do not overwrite any existing save.'
            }
        }else{Write-Output "$key=UNKNOWN"}
    }
    if($s -match '最近一次检查 · 未备份'){Write-Output 'WARNING last backup was not confirmed. Check the slot independently.'}
    Write-Output 'OBSERVATIONS ONLY. Confirm actual inventory before and after a full restart.'
}

if($Launch -and $Phase -ne 'Prepare'){throw 'Launch only applies to Prepare.'}
$release=Get-ReleaseInfo
Write-Output "PACKAGE verified version=$($release.Version) DLL-SHA256=$($release.DLL)"
if($Phase -eq 'Package'){return}
if(!$GameDir){throw 'Supply the verified Steam game folder with -GameDir.'}
$root=(Get-Item -LiteralPath $GameDir).FullName
if($Phase -eq 'VerifyCopy'){
    Test-SlotCopy (Join-Path $root 'BepInEx/config/GreenHellAssistant/SaveBackups') $ReferenceSlot
    return
}
foreach($relative in 'GH.exe','GH_Data/Managed/Assembly-CSharp.dll','BepInEx/core/BepInEx.dll','winhttp.dll'){
    if(!(Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)){throw "Missing $relative"}
}
$plugins=@(Get-ChildItem -LiteralPath (Join-Path $root 'BepInEx/plugins') -File -Recurse -Filter 'GreenHellAssistant.dll')
if($plugins.Count -ne 1 -or (Get-FileHash -LiteralPath $plugins[0].FullName -Algorithm SHA256).Hash -ne $release.DLL){
    throw 'Expected one GreenHellAssistant.dll matching the published ZIP. Check the installation before launching.'
}
Write-Output 'INSTALL expected files and matching plugin present. Loader behavior still requires observation.'
$running=@(Get-Process -Name GH -ErrorAction SilentlyContinue)
if($Phase -eq 'Observe'){
    if($running.Count -ne 1 -or $running[0].Path -ne (Join-Path $root 'GH.exe')){throw 'No unique matching game process.'}
    Read-SessionEvidence $root $running[0].StartTime.ToUniversalTime() $release.Version
    return
}
if($running.Count){throw 'Game is running. Do not close it automatically.'}
if(!$RemoteDir){throw 'Supply the verified active Steam remote directory with -RemoteDir.'}
Copy-SaveSnapshot $RemoteDir
if($Launch){
    if($env:OS -ne 'Windows_NT' -or !(Get-Process -Name steam -ErrorAction SilentlyContinue)){throw 'Start Steam on Windows first.'}
    Start-Process -FilePath 'steam://rungameid/815370'
    Write-Output 'Requested Steam launch only. Do not load a real save.'
}
