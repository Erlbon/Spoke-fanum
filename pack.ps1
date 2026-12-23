# Packages Spoke-Fanum into release\Spoke-Fanum-<version>-win-x64.zip + SHA256SUMS, the files Roda's Spokes page reads.
# -MaxCpu caps the build's threads (0: no cap).
param([int]$MaxCpu = 0)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version
$name = "Spoke-Fanum-$version-win-x64"
if (Test-Path release) { Remove-Item release -Recurse -Force }
$dir = Join-Path $PSScriptRoot "release\$name"

$cap = if ($MaxCpu -gt 0) { @("-m:$MaxCpu", '-nr:false', '-p:UseSharedCompilation=false') } else { @() }
& dotnet publish src\Fanum.Cli\Fanum.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $dir @cap
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }
Get-ChildItem $dir -Filter *.pdb | Remove-Item
Copy-Item LICENSE, THIRD-PARTY-NOTICES.md, README.md, part.json $dir

Compress-Archive -Path "$dir\*" -DestinationPath "release\$name.zip"
Remove-Item $dir -Recurse -Force
Copy-Item part.json release   # Roda reads it from the release before it downloads the zip
$sums = Get-ChildItem release -File | ForEach-Object { "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)`n" }
[IO.File]::WriteAllText("$PSScriptRoot\release\SHA256SUMS", -join $sums)
Get-ChildItem release
