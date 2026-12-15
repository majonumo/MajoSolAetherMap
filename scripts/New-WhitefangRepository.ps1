[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$ManifestPath,

    [Parameter(Mandatory)]
    [string]$PackageUrl,

    [Parameter(Mandatory)]
    [long]$LastUpdateEpoch,

    [Parameter(Mandatory)]
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$manifest = Get-Content -LiteralPath $ManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.InternalName -ne 'MajoSolAetherMapWhitefang') {
    throw "Unexpected experimental InternalName: $($manifest.InternalName)"
}

if ([int]$manifest.DalamudApiLevel -ne 15) {
    throw "Expected Dalamud API 15, found $($manifest.DalamudApiLevel)."
}

if (-not $PackageUrl.StartsWith('https://raw.githubusercontent.com/majonumo/MajoSolAetherMap/refs/heads/feature/whitefang-eorzea-gps/', [System.StringComparison]::Ordinal)) {
    throw 'The experimental package URL must remain on the isolated Whitefang branch.'
}

$entry = [ordered]@{
    Author                 = $manifest.Author
    Name                   = $manifest.Name
    InternalName           = $manifest.InternalName
    AssemblyVersion        = [string]$manifest.AssemblyVersion
    Description            = $manifest.Description
    ApplicableVersion      = $manifest.ApplicableVersion
    RepoUrl                = $manifest.RepoUrl
    Tags                   = @($manifest.Tags)
    CategoryTags           = @($manifest.CategoryTags)
    DalamudApiLevel        = [int]$manifest.DalamudApiLevel
    LoadRequiredState      = [int]$manifest.LoadRequiredState
    LoadSync               = [bool]$manifest.LoadSync
    CanUnloadAsync         = [bool]$manifest.CanUnloadAsync
    LoadPriority           = [int]$manifest.LoadPriority
    Punchline              = $manifest.Punchline
    AcceptsFeedback        = [bool]$manifest.AcceptsFeedback
    FeedbackMessage        = $manifest.FeedbackMessage
    IsHide                 = $false
    IsTestingExclusive     = $false
    DownloadCount          = 0
    LastUpdate             = $LastUpdateEpoch
    DownloadLinkInstall    = $PackageUrl
    DownloadLinkUpdate     = $PackageUrl
    DownloadLinkTesting    = $PackageUrl
}

$outputDirectory = Split-Path -Parent $OutputPath
if ($outputDirectory -and -not (Test-Path -LiteralPath $outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory | Out-Null
}

ConvertTo-Json -InputObject @([pscustomobject]$entry) -Depth 10 |
    Set-Content -LiteralPath $OutputPath -Encoding UTF8
