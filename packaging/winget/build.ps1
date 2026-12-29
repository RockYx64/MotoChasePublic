<#
.SYNOPSIS
  Writes the three files that winget needs to know a released version of the game. They end up in dist\winget.
.DESCRIPTION
  Sends nothing anywhere. How to hand the files in is described in docs/smartscreen.md.
#>
param(
  # A version that is already released, such as 0.10.0. Without it, the version in MotoChase.csproj is used.
  [string] $Version,
  # The download has to be public, so this can't be the private repo.
  [string] $Repository = 'RockYx64/MotoChasePublic'
)
$ErrorActionPreference = 'Stop'
function Get-Place([string] $path) { [IO.Path]::GetFullPath("$PSScriptRoot/../../$path") }

if (-not $Version) {
  $project = [xml](Get-Content (Get-Place 'src/MotoChase/MotoChase.csproj') -Raw)
  $Version = "$($project.Project.PropertyGroup.Version | Where-Object { $_ })".Trim()
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Unexpected version '$Version', expected something like 1.2.3" }

# winget compares the checksum with every download, so it has to be the one of the published file and not of a build on this PC.
$page = "https://github.com/$Repository"
try { $release = Invoke-RestMethod "https://api.github.com/repos/$Repository/releases/tags/v$Version" }
catch { throw "Can't find version $Version on $page/releases. Has it been released there already?" }
$game = $release.assets | Where-Object name -eq 'MotoChase.exe'
if ($game.digest -notmatch '^sha256:([0-9a-f]{64})$') { throw "GitHub shows no checksum for MotoChase.exe of version $Version." }
$hash = $Matches[1].ToUpper()

$folder = Get-Place "dist/winget/$Version"
New-Item -ItemType Directory $folder -Force | Out-Null
function Write-Manifest([string] $name, [string] $type, [string] $content) {
  $lines = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.$type.1.12.0.schema.json
PackageIdentifier: RockYx64.MotoChase
PackageVersion: $Version
$content
ManifestType: $type
ManifestVersion: 1.12.0

"@
  [IO.File]::WriteAllText((Join-Path $folder "RockYx64.MotoChase$name.yaml"), $lines)
}

Write-Manifest '' 'version' 'DefaultLocale: en-US'

# "Portable" means a program without an installer. winget copies it to a folder of its own and makes the command available.
Write-Manifest '.installer' 'installer' @"
InstallerType: portable
Commands:
- MotoChase
Installers:
- Architecture: x64
  InstallerUrl: $($game.browser_download_url)
  InstallerSha256: $hash
"@

Write-Manifest '.locale.en-US' 'defaultLocale' @"
PackageLocale: en-US
Publisher: RockYx64
PublisherUrl: https://github.com/$($Repository.Split('/')[0])
PublisherSupportUrl: $page/issues
PackageName: MotoChase
PackageUrl: $page
License: Proprietary
ShortDescription: Comical endless traffic game on a motorbike, in a car, in a tank or in a fighter jet.
Tags:
- game
- motorcycle
- racing
ReleaseNotesUrl: $page/releases/tag/v$Version
"@
Write-Output "Done: $folder"
