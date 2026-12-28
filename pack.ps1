#Requires -Version 7.0

<#
.SYNOPSIS
Writes the source archive, the binary archive and the .NET tool package of AxView to the artifacts folder.

.DESCRIPTION
The actions are:
- src: writes AxView_<yyyyMMdd>_<HHmmss>_src.zip from git HEAD. A dirty work tree stops the script, unless you give -Force.
- bin: publishes the launcher and the host, and writes AxView_<version>_<yyyyMMdd>_<HHmmss>_bin.zip.
- tool: writes the .NET tool package axview.<version>.nupkg. It does not publish the package.
- all: does src, bin, then tool.
Each action deletes the old files of its kind first.
The script uses only git, dotnet, and PowerShell 7. It runs on Windows, Linux, and macOS.

.PARAMETER Action
The action to do: src, bin, tool, or all.

.PARAMETER Force
Writes the source archive also when the work tree has changes. The archive contains HEAD, not the changes.

.EXAMPLE
./pack.ps1 all
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)]
    [ValidateSet('src', 'bin', 'tool', 'all')]
    [string] $Action,

    [switch] $Force
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$artifacts = Join-Path $PSScriptRoot 'artifacts'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'

function Invoke-Native {
    param([string] $FilePath, [string[]] $Arguments)

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "'$FilePath $($Arguments -join ' ')' failed with exit code $LASTEXITCODE."
    }
}

function Remove-OldArchive {
    param([string] $Kind)

    Get-ChildItem -Path $artifacts -Filter "AxView_*_$Kind.zip" -File | Remove-Item -Force
}

function New-SourceArchive {
    $changes = git -C $PSScriptRoot status --porcelain
    if ($changes -and -not $Force) {
        throw 'The work tree has changes. Commit them, or give -Force to archive HEAD without them.'
    }

    if ($changes) {
        Write-Warning 'The work tree has changes. The source archive contains HEAD without them.'
    }

    Remove-OldArchive 'src'
    $archive = Join-Path $artifacts "AxView_${stamp}_src.zip"
    Invoke-Native git @('-C', $PSScriptRoot, 'archive', '--format=zip', "--output=$archive", 'HEAD')
    Write-Host "[src] $archive"
}

function New-BinaryArchive {
    $publish = Join-Path $artifacts 'publish'
    if (Test-Path $publish) {
        Remove-Item $publish -Recurse -Force
    }

    # The launcher project copies each host build into its host folder of the output.
    # The apphost runs only on the OS of the build, so the archive has a launch script for each OS instead.
    Invoke-Native dotnet @('publish', (Join-Path $PSScriptRoot 'src' 'AxView'), '-c', 'Release', '-o', $publish, '-p:UseAppHost=false')
    Copy-Item (Join-Path $PSScriptRoot 'packaging' '*') $publish

    # AboutInfo shows the informational version without the source revision.
    $version = (Get-Item (Join-Path $publish 'axview.dll')).VersionInfo.ProductVersion.Split('+')[0]

    Remove-OldArchive 'bin'
    $archive = Join-Path $artifacts "AxView_${version}_${stamp}_bin.zip"
    # Compress-Archive drops the execute permission of the launch script. This method keeps it on Linux and macOS.
    [System.IO.Compression.ZipFile]::CreateFromDirectory($publish, $archive)
    Write-Host "[bin] $archive"
}

function New-ToolPackage {
    Get-ChildItem -Path $artifacts -Filter 'axview.*.nupkg' -File | Remove-Item -Force
    Invoke-Native dotnet @('pack', (Join-Path $PSScriptRoot 'src' 'AxView'), '-c', 'Release', '-o', $artifacts)
    Get-ChildItem -Path $artifacts -Filter 'axview.*.nupkg' -File | ForEach-Object { Write-Host "[tool] $($_.FullName)" }
}

New-Item -ItemType Directory -Force $artifacts | Out-Null
switch ($Action) {
    'src' { New-SourceArchive }
    'bin' { New-BinaryArchive }
    'tool' { New-ToolPackage }
    'all' {
        New-SourceArchive
        New-BinaryArchive
        New-ToolPackage
    }
}
