<#
.SYNOPSIS
  Builds GreasyBoys and publishes a GitHub release with a ready-to-install zip.

.DESCRIPTION
  The mod can't be built on GitHub's servers (it compiles against the game's own sts2.dll), so
  releases are built locally with this script:

    1. sets the version in GreasyBoys.json (if -Version is given) and commits it
    2. runs a Release build
    3. zips GreasyBoys.dll / GreasyBoys.json / GreasyBoys.pck inside a GreasyBoys\ folder, so
       players can extract it straight into their game's mods folder
    4. tags the commit, pushes, and creates the GitHub release with the zip attached

  Naming (versions have no "v" prefix; the codename appears ONLY in the release notes):
    title  GreasyBoys 0.1.0
    zip    GreasyBoys-0.1.0.zip
    tag    0.1.0
    notes  start with "**Codename:** <codename>"

  Every release needs a codename. Use -DryRun to build and zip without committing, tagging or
  publishing.

.EXAMPLE
  .\tools\release.ps1 -Version 0.1.0 -Codename "Liquor Run" -Notes "Ricky is playable."

.EXAMPLE
  .\tools\release.ps1 -DryRun
#>
param(
    [string]$Version,
    [string]$Codename,
    [string]$Notes = "",
    [switch]$Draft,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue) {
    throw "Close Slay the Spire 2 first: it locks the mod files during the build."
}

# Text that contains quotes is passed to git/gh through files: Windows PowerShell 5.1 splits
# straight double quotes inside arguments to native programs.
$utf8 = New-Object System.Text.UTF8Encoding($false)  # no BOM
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null

# ---- version
$manifestPath = Join-Path $root "GreasyBoys.json"
if ($Version) {
    $Version = $Version.TrimStart("v")
    $raw = [IO.File]::ReadAllText($manifestPath)
    $raw = [regex]::Replace($raw, '"version"\s*:\s*"[^"]*"', "`"version`": `"$Version`"")
    [IO.File]::WriteAllText($manifestPath, $raw, $utf8)
}
$manifest = [IO.File]::ReadAllText($manifestPath) | ConvertFrom-Json
$ver = $manifest.version
if ($ver -notmatch '^\d+\.\d+\.\d+$') { throw "Version in GreasyBoys.json must look like 1.2.3 (got '$ver')." }
if (-not $Codename -and -not $DryRun) { throw "Every release needs a codename: pass -Codename `"Something Fun`"." }
$Codename = "$Codename".Trim()
$title = "GreasyBoys $ver"
Write-Host "Releasing $title (codename: $Codename)" -ForegroundColor Cyan

if (-not $DryRun) {
    if (git tag --list $ver) { throw "Tag $ver already exists. Pass a new -Version." }
    $dirty = git status --porcelain | Where-Object { $_ -notmatch 'GreasyBoys\.json$' }
    if ($dirty) { throw "Commit or stash your other changes first:`n$($dirty -join "`n")" }
}

# ---- build
dotnet build -c Release | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
$out = Join-Path $root ".godot\mono\temp\bin\Release"
foreach ($f in "GreasyBoys.dll", "GreasyBoys.pck") {
    if (-not (Test-Path (Join-Path $out $f))) { throw "Build output missing: $f" }
}

# ---- package: GreasyBoys/{dll,json,pck}
$stage = Join-Path $dist "stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$modDir = New-Item -ItemType Directory -Force (Join-Path $stage "GreasyBoys")
Copy-Item (Join-Path $out "GreasyBoys.dll"), (Join-Path $out "GreasyBoys.pck"), $manifestPath -Destination $modDir
$zipName = "GreasyBoys-$ver.zip"
$zip = Join-Path $dist $zipName
if (Test-Path $zip) { Remove-Item $zip -Force }
# Build the zip by hand so entry paths use "/" (Compress-Archive on Windows PowerShell writes "\",
# which some unzip tools mishandle).
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem $modDir -File) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, "GreasyBoys/$($file.Name)") | Out-Null
    }
} finally { $archive.Dispose() }
Write-Host "Packaged $zip" -ForegroundColor Green

if ($DryRun) {
    Write-Host "Dry run: nothing committed, tagged or published." -ForegroundColor Yellow
    return
}

# ---- commit version, tag, push, release
if (git status --porcelain GreasyBoys.json) {
    git add GreasyBoys.json
    git commit -q -m "Release $ver"
    if ($LASTEXITCODE -ne 0) { throw "git commit failed." }
}
git tag -a $ver -m "GreasyBoys $ver"
if ($LASTEXITCODE -ne 0) { throw "git tag failed." }
git push -q
if ($LASTEXITCODE -ne 0) { throw "git push failed." }
git push -q origin $ver
if ($LASTEXITCODE -ne 0) { throw "Pushing tag $ver failed." }

$baseLib = ($manifest.dependencies | Where-Object { $_.id -eq "BaseLib" }).min_version
$body = @"
**Codename:** $Codename

$Notes

## Install
1. Install **BaseLib** $baseLib or newer (Steam Workshop ID ``3737335127``, or from its GitHub releases).
2. Download **$zipName** below.
3. Extract it into your game's ``mods`` folder so you end up with ``Slay the Spire 2\mods\GreasyBoys\``.
4. Launch the game on the **public beta branch** and accept the mods prompt.

Everyone in a co-op lobby needs the same version.
"@
$notesFile = Join-Path $dist "release-notes.md"
[IO.File]::WriteAllText($notesFile, $body, $utf8)
$ghArgs = @("release", "create", $ver, $zip, "--title", $title, "--notes-file", $notesFile, "--verify-tag")
if ($Draft) { $ghArgs += "--draft" }
gh @ghArgs
if ($LASTEXITCODE -ne 0) { throw "gh release create failed." }
Write-Host "Published $title" -ForegroundColor Green
