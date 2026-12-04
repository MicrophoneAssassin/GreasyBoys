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

  Every release has a version number and a codename:
    title  GreasyBoys v0.1.0 "Liquor Run"
    zip    GreasyBoys-v0.1.0-liquor-run.zip
    tag    v0.1.0   (plain, so versions sort; the codename is in the tag message and notes)

  Use -DryRun to build and zip without committing, tagging or publishing.

.EXAMPLE
  .\tools\release.ps1 -Version 0.1.0 -Codename "Liquor Run" -Notes "Ricky is playable."

.EXAMPLE
  .\tools\release.ps1 -Codename "Liquor Run" -DryRun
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

# ---- version
$manifestPath = Join-Path $root "GreasyBoys.json"
$utf8 = New-Object System.Text.UTF8Encoding($false)  # no BOM: keep the manifest byte-identical in style
if ($Version) {
    $Version = $Version.TrimStart("v")
    $raw = [IO.File]::ReadAllText($manifestPath)
    $raw = [regex]::Replace($raw, '"version"\s*:\s*"[^"]*"', "`"version`": `"v$Version`"")
    [IO.File]::WriteAllText($manifestPath, $raw, $utf8)
}
$manifest = [IO.File]::ReadAllText($manifestPath) | ConvertFrom-Json
$tag = $manifest.version
if ($tag -notmatch '^v\d+\.\d+\.\d+$') { throw "Version in GreasyBoys.json must look like v1.2.3 (got '$tag')." }
if (-not $Codename -and -not $DryRun) { throw "Every release needs a codename: pass -Codename `"Something Fun`"." }
$Codename = "$Codename".Trim()
$slug = ($Codename.ToLower() -replace "[^a-z0-9]+", "-").Trim("-")
# Curly quotes around the codename: Windows PowerShell 5.1 mangles straight double quotes inside
# arguments passed to native programs (git, gh), splitting them apart.
$lq = [char]0x201C; $rq = [char]0x201D
$quoted = "$lq$Codename$rq"
$title = if ($Codename) { "GreasyBoys $tag $quoted" } else { "GreasyBoys $tag" }
Write-Host "Releasing $title" -ForegroundColor Cyan

if (-not $DryRun) {
    if (git tag --list $tag) { throw "Tag $tag already exists. Pass a new -Version." }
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

# ---- package: GreasyBoys\{dll,json,pck}
$stage = Join-Path $root "dist\stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$modDir = New-Item -ItemType Directory -Force (Join-Path $stage "GreasyBoys")
Copy-Item (Join-Path $out "GreasyBoys.dll"), (Join-Path $out "GreasyBoys.pck"), $manifestPath -Destination $modDir
$zipName = if ($slug) { "GreasyBoys-$tag-$slug.zip" } else { "GreasyBoys-$tag.zip" }
$zip = Join-Path $root "dist\$zipName"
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
    git commit -q -m "Release $tag $quoted"
}
$tagMsg = Join-Path $root "dist	ag-message.txt"
[IO.File]::WriteAllText($tagMsg, $title, $utf8)
git tag -a $tag -F $tagMsg
if ($LASTEXITCODE -ne 0) { throw "git tag failed." }
git push -q
if ($LASTEXITCODE -ne 0) { throw "git push failed." }
git push -q origin $tag
if ($LASTEXITCODE -ne 0) { throw "Pushing tag $tag failed." }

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
$notesFile = Join-Path $root "distelease-notes.md"
[IO.File]::WriteAllText($notesFile, $body, $utf8)
$ghArgs = @("release", "create", $tag, $zip, "--title", $title, "--notes-file", $notesFile, "--verify-tag")
if ($Draft) { $ghArgs += "--draft" }
gh @ghArgs
if ($LASTEXITCODE -ne 0) { throw "gh release create failed." }
Write-Host "Published $tag" -ForegroundColor Green
