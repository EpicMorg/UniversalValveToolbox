<#
.SYNOPSIS
  Builds the release zips for x64 and x86:
    UniversalValveToolbox-<version>-<platform>.zip  - the bundle: launcher + tools\<Name>\
    <Tool>-<version>-<platform>.zip                  - every bundled tool on its own (e.g. for its Chocolatey package)
  Every app is published as NativeAOT (-p:PublishAot=true): a native exe plus the few native libraries Avalonia needs
  (SkiaSharp, HarfBuzzSharp, ANGLE), no .NET runtime to install. NativeAOT needs a 64-bit .NET SDK and the
  Visual Studio C++ build tools (the GitHub windows runners have both).
  The tool list comes from the <BundledTool> items of UniversalValveToolbox.csproj (one place for build, bundle and zips).
  With -FetchExternal the latest releases of the tools in build\external-tools.json (other repos, e.g. Hammer-MCP)
  are downloaded with gh and put into the bundle as tools\<Name>\ (only for platforms that have an asset).

.EXAMPLE
  pwsh build/package.ps1                  # Release, x64 + x86, into dist\
  pwsh build/package.ps1 -Platforms x64 -NoBuild   # reuse dist\publish from a previous run
  pwsh build/package.ps1 -FetchExternal   # + latest Hammer-MCP etc. (needs gh, GH_TOKEN on CI)
#>
param(
    [string[]]$Platforms = @('x64', 'x86'),
    [string]$Configuration = 'Release',
    [string]$OutDir = (Join-Path $PSScriptRoot '..\dist'),
    [switch]$NoBuild,
    [switch]$FetchExternal
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$src = Join-Path $root 'src'
$launcherProject = Join-Path $src 'UniversalValveToolbox\UniversalValveToolbox.csproj'

function Get-Version($project) {
    $xml = [xml](Get-Content $project -Raw)
    $v = ($xml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)
    if (-not $v) { throw "No <Version> in $project" }
    return $v
}

# <BundledTool Include="Name" ProjectPath="..\Tools\...\x.csproj" /> in the launcher project
$tools = ([xml](Get-Content $launcherProject -Raw)).Project.ItemGroup.BundledTool | Where-Object { $_ } | ForEach-Object {
    $project = [IO.Path]::GetFullPath((Join-Path (Split-Path $launcherProject) $_.ProjectPath))
    @{ Name = $_.Include; Project = $project; Version = (Get-Version $project) }
}
if (-not $tools) { throw "No <BundledTool> items in $launcherProject" }

# NativeAOT publish of one app into dist\publish\<AssemblyName>-<platform>; returns that folder.
function Publish-App($project, $platform) {
    $dir = Join-Path $publishRoot "$([IO.Path]::GetFileNameWithoutExtension($project))-$platform"
    if ($NoBuild -and (Test-Path $dir)) { return $dir }
    Write-Host "Publishing $([IO.Path]::GetFileName($project)) $Configuration $platform (NativeAOT)"
    & dotnet publish $project -c $Configuration -r "win-$platform" -p:Platform=$platform -p:PublishAot=true `
        --self-contained -o $dir -v:minimal -nologo | Out-Host # not into the function's return value
    if ($LASTEXITCODE -ne 0) { throw "publish failed: $project ($platform)" }
    return $dir
}

# Copies a build output without debug files and without user data created by test runs.
function Copy-Output($from, $to) {
    New-Item -ItemType Directory -Force $to | Out-Null
    Copy-Item (Join-Path $from '*') $to -Recurse -Force
    Get-ChildItem $to -Recurse -Include '*.pdb', '*.runtimeconfig.dev.json' -File | Remove-Item -Force
    foreach ($userData in 'json\settings.json', 'json\projects') {
        $p = Join-Path $to $userData
        if (Test-Path $p) { Remove-Item $p -Recurse -Force }
    }
}

function Add-Docs($to) {
    foreach ($doc in 'LICENSE.md', 'THIRD-PARTY-NOTICES.md') {
        $p = Join-Path $root $doc
        if (Test-Path $p) { Copy-Item $p $to -Force }
    }
}

function New-Zip($folder, $zip) {
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $folder '*') -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "  $([IO.Path]::GetFileName($zip))  $([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB"
}

# Latest release asset of an external tool for one platform -> tools\<Name>\ of the bundle, minus Exclude.
function Add-ExternalTool($tool, $platform, $bundle) {
    $pattern = $tool.Asset.Replace('{platform}', $platform)
    $download = Join-Path $stage "external-$($tool.Name)-$platform"
    New-Item -ItemType Directory -Force $download | Out-Null
    & gh release download --repo $tool.Repo --pattern $pattern --dir $download --clobber 2>&1 | Write-Host
    $zip = Get-ChildItem $download -Filter *.zip | Select-Object -First 1
    if ($LASTEXITCODE -ne 0 -or -not $zip) {
        Write-Warning "$($tool.Name): no '$pattern' in the latest release of $($tool.Repo), not bundled for $platform"
        $global:LASTEXITCODE = 0 # a missing asset is not a failure of the package step
        return
    }
    $to = Join-Path $bundle "tools\$($tool.Name)"
    Expand-Archive $zip.FullName $to -Force
    foreach ($exclude in @($tool.Exclude)) {
        if ($exclude) { Get-ChildItem $to -Recurse -Filter $exclude | Remove-Item -Recurse -Force }
    }
    Write-Host "  + $($tool.Name) from $($zip.Name)"
}

$externalTools = if ($FetchExternal) { Get-Content (Join-Path $PSScriptRoot 'external-tools.json') -Raw | ConvertFrom-Json } else { @() }

New-Item -ItemType Directory -Force $OutDir | Out-Null
$OutDir = Resolve-Path $OutDir
$stage = Join-Path $OutDir 'stage'
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$publishRoot = Join-Path $OutDir 'publish'
if (-not $NoBuild -and (Test-Path $publishRoot)) { Remove-Item $publishRoot -Recurse -Force }

$uvtVersion = Get-Version $launcherProject
Write-Host "UVT $uvtVersion; bundled: $(($tools | ForEach-Object { "$($_.Name) $($_.Version)" }) -join ', ')"
foreach ($platform in $Platforms) {
    $launcherOut = Publish-App $launcherProject $platform
    $toolOut = @{}
    foreach ($tool in $tools) { $toolOut[$tool.Name] = Publish-App $tool.Project $platform }
    Write-Host "Packaging $platform"

    # bundle = launcher in the root, every bundled tool in tools\<Name>\ (where its addon entry points)
    $bundle = Join-Path $stage "UniversalValveToolbox-$uvtVersion-$platform"
    Copy-Output $launcherOut $bundle
    foreach ($tool in $tools) { Copy-Output $toolOut[$tool.Name] (Join-Path $bundle "tools\$($tool.Name)") }
    foreach ($tool in $externalTools) { Add-ExternalTool $tool $platform $bundle }
    Add-Docs $bundle
    New-Zip $bundle (Join-Path $OutDir "UniversalValveToolbox-$uvtVersion-$platform.zip")

    # standalone zip per tool
    foreach ($tool in $tools) {
        $dir = Join-Path $stage "$($tool.Name)-$($tool.Version)-$platform"
        Copy-Output $toolOut[$tool.Name] $dir
        Add-Docs $dir
        New-Zip $dir (Join-Path $OutDir "$($tool.Name)-$($tool.Version)-$platform.zip")
    }
}
Remove-Item $stage -Recurse -Force
