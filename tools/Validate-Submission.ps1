param([string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $ProjectRoot).Path
function Relative($path) { $path.Substring($root.Length + 1).Replace('\','/') }
function ReadText($path) { [IO.File]::ReadAllText(('\\?\' + $path)) }
$assetFiles = @(Get-ChildItem -LiteralPath "$root/Assets" -Recurse -File)
$sources = @($assetFiles | Where-Object Extension -eq '.cs')
$metas = @($assetFiles | Where-Object Extension -eq '.meta')
$guidPaths = @{}
$duplicateGuids = @()
foreach ($meta in $metas) {
    $match = [regex]::Match((ReadText $meta.FullName), '(?m)^guid: ([a-f0-9]{32})')
    if (!$match.Success) { continue }
    $guid = $match.Groups[1].Value
    if ($guidPaths.ContainsKey($guid)) { $duplicateGuids += Relative $meta.FullName }
    $guidPaths[$guid] = $meta.FullName.Substring(0,$meta.FullName.Length-5)
}
$packageGuids = @{}
if (Test-Path -LiteralPath "$root/Library/PackageCache") {
    Get-ChildItem -LiteralPath "$root/Library/PackageCache" -Recurse -Filter '*.meta' -File | ForEach-Object {
        $match = [regex]::Match((ReadText $_.FullName), '(?m)^guid: ([a-f0-9]{32})')
        if ($match.Success) { $packageGuids[$match.Groups[1].Value] = $_.FullName }
    }
}
$serialized = @($assetFiles | Where-Object { $_.Extension -in '.unity','.prefab','.asset','.mat','.controller','.overrideController','.playable' })
$serialized += @(Get-ChildItem -LiteralPath "$root/ProjectSettings" -File | Where-Object Extension -eq '.asset')
$unresolved = @(); $missingScripts = @(); $localReferences = @(); $usedGuids = @{}
foreach ($file in $serialized) {
    $content = ReadText $file.FullName
    if (!$content.StartsWith('%YAML')) { continue }
    foreach ($match in [regex]::Matches($content, 'guid: ([a-f0-9]{32})')) {
        $guid = $match.Groups[1].Value; $usedGuids[$guid] = $true
        if ($guid -match '^0{16}' -or $guidPaths.ContainsKey($guid) -or $packageGuids.ContainsKey($guid)) { continue }
        $unresolved += [ordered]@{ file=(Relative $file.FullName); guid=$guid }
    }
    foreach ($match in [regex]::Matches($content, 'm_Script: \{fileID: ([^,}]+)(?:, guid: ([a-f0-9]{32}))?')) {
        $guid = $match.Groups[2].Value
        if ($match.Groups[1].Value -eq '0' -or ($guid -and !$guidPaths.ContainsKey($guid) -and !$packageGuids.ContainsKey($guid))) {
            $missingScripts += [ordered]@{ file=(Relative $file.FullName); guid=$guid; fileID=$match.Groups[1].Value }
        }
    }
    if ($file.Extension -notin '.unity','.prefab') { continue }
    $ids = @{}
    foreach ($match in [regex]::Matches($content, '(?m)^--- !u!\d+ &(-?\d+)')) { $ids[$match.Groups[1].Value] = $true }
    foreach ($match in [regex]::Matches($content, '\{fileID: (-?\d+)\}')) {
        $id = $match.Groups[1].Value
        if ($id -ne '0' -and !$ids.ContainsKey($id)) { $localReferences += [ordered]@{file=(Relative $file.FullName); fileID=$id} }
    }
}
$missingMetas = @($assetFiles | Where-Object { $_.Extension -ne '.meta' -and !(Test-Path -LiteralPath ($_.FullName+'.meta')) } | ForEach-Object { Relative $_.FullName })
$missingFolderMetas = @(Get-ChildItem -LiteralPath "$root/Assets" -Recurse -Directory | Where-Object { !(Test-Path -LiteralPath ($_.FullName+'.meta')) } | ForEach-Object { Relative $_.FullName })
$orphanMetas = @($metas | Where-Object { !(Test-Path -LiteralPath $_.FullName.Substring(0,$_.FullName.Length-5)) } | ForEach-Object { Relative $_.FullName })
$scriptInventory = @($sources | ForEach-Object {
    $metaPath = $_.FullName+'.meta'; $guid = ''
    if (Test-Path -LiteralPath $metaPath) { $guid = [regex]::Match((ReadText $metaPath),'(?m)^guid: ([a-f0-9]{32})').Groups[1].Value }
    [ordered]@{file=(Relative $_.FullName); serializedReference=$usedGuids.ContainsKey($guid)}
})
$largeFiles = @($assetFiles | Where-Object Length -ge 100MB | ForEach-Object { [ordered]@{file=(Relative $_.FullName); bytes=$_.Length} })
$secretFindings = @()
$scanFiles = @($assetFiles | Where-Object Extension -in '.cs','.json','.txt','.yaml','.yml','.xml','.config')
$scanFiles += @(Get-ChildItem -LiteralPath "$root/Packages","$root/ProjectSettings" -File)
$secretPattern = '(?i)(?:-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----|\bAKIA[0-9A-Z]{16}\b|\bgh[pousr]_[A-Za-z0-9]{30,}\b|\bgithub_pat_[A-Za-z0-9_]{40,}\b|\bsk-(?:proj-)?[A-Za-z0-9_-]{32,}\b|(?:api[_-]?key|password|secret|token)\s*[=:]\s*["''][^"'']{12,}["''])'
foreach ($file in $scanFiles) {
    if ([regex]::IsMatch((ReadText $file.FullName),$secretPattern)) { $secretFindings += Relative $file.FullName }
}
$report = [ordered]@{
    date='2026-12-16'; method='Static text inspection; package GUID resolution uses the installed Library/PackageCache. Does not prove runtime behavior or imported subasset fileIDs.'
    assetFiles=$assetFiles.Count; scripts=$sources.Count; scenes=@($assetFiles | Where-Object Extension -eq '.unity' | ForEach-Object {Relative $_.FullName}); prefabs=@($assetFiles | Where-Object Extension -eq '.prefab').Count
    duplicateGuids=$duplicateGuids; missingAssetMetas=$missingMetas; missingFolderMetas=$missingFolderMetas; orphanMetas=$orphanMetas
    unresolvedGuidReferences=@($unresolved | Sort-Object { $_.file + $_.guid } -Unique); missingScriptCandidates=$missingScripts
    unresolvedLocalFileIds=@($localReferences | Sort-Object { $_.file + $_.fileID } -Unique)
    filesAtLeast100MiB=$largeFiles; potentialSecretFiles=$secretFindings; secretScanFileCount=$scanFiles.Count
    scriptInventory=$scriptInventory
}
$json = ($report | ConvertTo-Json -Depth 8).Replace("`r`n", "`n") + "`n"
[IO.File]::WriteAllText("$root/docs/STATIC_VALIDATION.json", $json, (New-Object Text.UTF8Encoding($false)))
[ordered]@{scripts=$sources.Count; scenes=$report.scenes.Count; prefabs=$report.prefabs; duplicateGuids=$duplicateGuids.Count; missingAssetMetas=$missingMetas.Count; missingFolderMetas=$missingFolderMetas.Count; orphanMetas=$orphanMetas.Count; unresolvedGuids=$report.unresolvedGuidReferences.Count; missingScriptCandidates=$missingScripts.Count; unresolvedLocalFileIds=$report.unresolvedLocalFileIds.Count; largeFiles=$largeFiles.Count; potentialSecretFiles=$secretFindings.Count} | ConvertTo-Json
