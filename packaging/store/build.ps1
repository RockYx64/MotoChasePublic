<#
.SYNOPSIS
  Packs the game from dist\MotoChase (made by "build package") into dist\MotoChase-<version>.msix for the Microsoft Store.
.DESCRIPTION
  The package is not signed on purpose: Microsoft signs it when it goes into the Store. See docs/smartscreen.md.
#>
param(
  # The three values under "Product identity" in Partner Center. Without them the package is only good for testing.
  [string] $Name,
  [string] $Publisher,
  [string] $PublisherName,
  # The folder with makeappx.exe and makepri.exe. If it is missing, the newest Windows SDK of this PC is used.
  [string] $Sdk
)
$ErrorActionPreference = 'Stop'
# Also turns every / into \, which the tools of the Windows SDK are used to.
function Get-Place([string] $path) { [IO.Path]::GetFullPath("$PSScriptRoot/../../$path") }
$game = Get-Place 'dist/MotoChase'
$layout = Get-Place 'dist/store'
if (-not (Test-Path "$game/MotoChase.exe")) { throw 'dist\MotoChase is missing, run "build package" first.' }

$Name, $Publisher, $PublisherName = foreach ($value in $Name, $Publisher, $PublisherName) { "$value".Trim() }
$given = @($Name, $Publisher, $PublisherName | Where-Object { $_ }).Count
$test = $given -eq 0
if ($test) {
  $Name, $Publisher, $PublisherName = 'MotoChase.Test', 'CN=MotoChase Test', 'MotoChase Test'
}
elseif ($given -lt 3) { throw 'Name, publisher and publisher name of the product are needed, all three or none.' }
if ($Name -notmatch '^[A-Za-z0-9.-]{3,50}$') { throw "'$Name' is not a package name. Copy Package/Identity/Name from Partner Center." }
if ($Publisher -notmatch '^CN=.') { throw "'$Publisher' is not a publisher. Copy Package/Identity/Publisher from Partner Center, it starts with CN=." }

# The Store refuses versions that start with 0 and wants 0 as the fourth number, so 0.10.0 becomes 1.10.0.0 and 1.2.3 will be 2.2.3.0.
$project = [xml](Get-Content (Get-Place 'src/MotoChase/MotoChase.csproj') -Raw)
$version = "$($project.Project.PropertyGroup.Version | Where-Object { $_ })".Trim()
if ($version -notmatch '^(\d+)\.(\d+)\.(\d+)$') { throw "Unexpected version '$version', expected something like 1.2.3" }
$storeVersion = "$(1 + $Matches[1]).$($Matches[2]).$($Matches[3]).0"

if (-not $Sdk) {
  $Sdk = Get-ChildItem "${env:ProgramFiles(x86)}/Windows Kits/10/bin/10.*/x64/makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 | ForEach-Object DirectoryName
  if (-not $Sdk) { throw 'The Windows SDK is missing. The workflow "Store package" on GitHub does not need one on your PC.' }
}
function Invoke-Tool([string] $tool) {
  & "$Sdk/$tool" @args
  if ($LASTEXITCODE) { throw "$tool failed with exit code $LASTEXITCODE" }
}

if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
New-Item -ItemType Directory $layout | Out-Null
Copy-Item (Get-Place 'packaging/store/Assets') $layout -Recurse

# Start menu and taskbar get the sizes of icon.ico. A list of 16 byte entries follows its header, the pictures themselves are PNG files.
# "Unplated" keeps Windows from putting a coloured square behind them, once for the dark and once for the light taskbar.
$icon = [IO.File]::ReadAllBytes((Get-Place 'src/MotoChase/icon.ico'))
for ($i = 0; $i -lt [BitConverter]::ToUInt16($icon, 4); $i++) {
  $entry = 6 + 16 * $i
  $size = if ($icon[$entry]) { $icon[$entry] } else { 256 }
  $picture = [byte[]]::new([BitConverter]::ToInt32($icon, $entry + 8))
  [Array]::Copy($icon, [BitConverter]::ToInt32($icon, $entry + 12), $picture, 0, $picture.Length)
  foreach ($form in '', '_altform-unplated', '_altform-lightunplated') {
    [IO.File]::WriteAllBytes("$layout/Assets/Square44x44Logo.targetsize-$size$form.png", $picture)
  }
}

$manifest = [xml]::new()
$manifest.PreserveWhitespace = $true
$manifest.Load((Get-Place 'packaging/store/AppxManifest.xml'))
$manifest.Package.Identity.Name = $Name
$manifest.Package.Identity.Publisher = $Publisher
$manifest.Package.Identity.Version = $storeVersion
$manifest.Package.Properties.PublisherDisplayName = $PublisherName
$manifestFile = Get-Place 'dist/store/AppxManifest.xml'
$manifest.Save($manifestFile)

# The index of the pictures has to be made before the game is there, otherwise every file of the game ends up in it.
Invoke-Tool makepri.exe new /pr $layout /cf (Get-Place 'packaging/store/priconfig.xml') /mn $manifestFile /of (Get-Place 'dist/store/resources.pri') /o
Copy-Item "$game/*" $layout -Recurse

$package = Get-Place "dist/MotoChase-$(if ($test) { 'test' } else { $storeVersion }).msix"
Invoke-Tool makeappx.exe pack /d $layout /p $package /o
Write-Output "Done: $package"
if ($test) {
  Write-Output "$(if ($env:GITHUB_ACTIONS) { '::notice::' })This package has a test identity. The Store only accepts it with the values from Partner Center."
}
