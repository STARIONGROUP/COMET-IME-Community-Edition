<#
.SYNOPSIS
    Creates the CycloneDX Software Bill of Materials (SBOM) of COMET-IME Community Edition.

.DESCRIPTION
    Runs the CycloneDX .NET tool pinned in dotnet-tools.json on CDP4-CE.sln and writes
    CDP4-COMET-CE-<Version>.cdx.json to the output folder.

    The solution must be restored first (dotnet restore CDP4-CE.sln, or an msbuild -restore build),
    because the BOM is read from the obj\project.assets.json files and the DevExpress packages
    come from an authenticated feed.

    Test projects are left out. Microsoft.NETFramework.ReferenceAssemblies is left out because it
    is only used at build time and is not shipped.

    The CycloneDX spec version is fixed, so that updating the tool does not change the output format.

.EXAMPLE
    .\CreateSbom.ps1 -Version 11.1.1 -OutputFolder .\Release\11.1.1
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $Version,

    [Parameter(Mandatory = $true)]
    [string] $OutputFolder
)

$ErrorActionPreference = 'Stop'

Push-Location $PSScriptRoot

try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw "dotnet tool restore failed with exit code $LASTEXITCODE" }

    $fileName = "CDP4-COMET-CE-$Version.cdx.json"

    dotnet dotnet-CycloneDX CDP4-CE.sln `
        --exclude-test-projects `
        --disable-package-restore `
        --exclude-filter Microsoft.NETFramework.ReferenceAssemblies `
        --set-name CDP4-COMET-CE `
        --set-version $Version `
        --set-type Application `
        --spec-version 1.6 `
        --output-format Json `
        --output $OutputFolder `
        --filename $fileName
    if ($LASTEXITCODE -ne 0) { throw "CycloneDX failed with exit code $LASTEXITCODE" }

    Write-Host "SBOM written to $(Join-Path $OutputFolder $fileName)"
}
finally {
    Pop-Location
}
