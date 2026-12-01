<#
.SYNOPSIS
    Bumps PaperClip's version, verifies a clean Release build, commits changes to main,
    creates a vX.Y.Z release tag, and pushes to GitHub so GitHub Actions builds and publishes
    a brand-new PaperClipSetup.exe automatically.

.PARAMETER Message
    Optional short summary of what's new in this release (included in the commit & tag message).

.PARAMETER Version
    Optional explicit 3-part version (e.g. "1.1.0"). If omitted, auto-increments the patch number
    currently stored in PaperClip\PaperClip.csproj.

.EXAMPLE
    .\Publish-Release.ps1
.EXAMPLE
    .\Publish-Release.ps1 -Message "Added Flamethrower Screen Melt and Grand Finale chaos"
.EXAMPLE
    .\Publish-Release.ps1 -Version "1.1.0" -Message "First major public release"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$Message = "",

    [Parameter(Mandatory = $false)]
    [string]$Version = ""
)

$ErrorActionPreference = 'Stop'
$solutionRoot = $PSScriptRoot
$appCsproj = Join-Path $solutionRoot 'PaperClip\PaperClip.csproj'

Push-Location $solutionRoot
try {
    if (-not (Test-Path $appCsproj)) {
        throw "Could not find application project at: $appCsproj"
    }

    # 1. Confirm we are on main
    $branch = ((& git rev-parse --abbrev-ref HEAD) -join '').Trim()
    if ($LASTEXITCODE -ne 0 -or $branch -ne 'main') {
        throw "Expected to be on branch 'main', but currently on '$branch'. Switch to main first."
    }

    # 2. Verify clean Release compile before bumping version or touching Git
    Write-Host "==> Verifying Release build of PaperClip..." -ForegroundColor Cyan
    & dotnet build $appCsproj -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Release build failed! Fix build errors before publishing a release."
    }

    # 3. Read & compute next version in PaperClip\PaperClip.csproj (preserving UTF-8 BOM)
    $csprojText = [System.IO.File]::ReadAllText($appCsproj, [System.Text.Encoding]::UTF8)
    $verMatch = [regex]::Match($csprojText, '<Version>(\d+)\.(\d+)\.(\d+)</Version>')
    if (-not $verMatch.Success) {
        throw "Could not locate <Version>Major.Minor.Patch</Version> in $appCsproj"
    }

    $oldThreePart = $verMatch.Groups[0].Value -replace '</?Version>', ''
    if ([string]::IsNullOrWhiteSpace($Version)) {
        $major = [int]$verMatch.Groups[1].Value
        $minor = [int]$verMatch.Groups[2].Value
        $patch = [int]$verMatch.Groups[3].Value + 1
        $newThreePart = "$major.$minor.$patch"
    }
    else {
        if ($Version -notmatch '^\d+\.\d+\.\d+$') {
            throw "Explicit -Version must be in Major.Minor.Patch format (e.g. 1.1.0). Got: '$Version'"
        }
        $newThreePart = $Version
    }

    $tagName = "v$newThreePart"
    $existingTag = ((& git tag -l $tagName) -join '').Trim()
    if (-not [string]::IsNullOrWhiteSpace($existingTag)) {
        throw "Git tag '$tagName' already exists! Pass a higher -Version (e.g. -Version 1.0.40)."
    }

    $oldFourPart = "$oldThreePart.0"
    $newFourPart = "$newThreePart.0"

    Write-Host "==> Bumping version: $oldThreePart -> $newThreePart ($tagName)" -ForegroundColor Cyan
    $updatedCsproj = $csprojText.
        Replace("<Version>$oldThreePart</Version>", "<Version>$newThreePart</Version>").
        Replace("<AssemblyVersion>$oldFourPart</AssemblyVersion>", "<AssemblyVersion>$newFourPart</AssemblyVersion>").
        Replace("<FileVersion>$oldFourPart</FileVersion>", "<FileVersion>$newFourPart</FileVersion>")

    $utf8WithBom = New-Object System.Text.UTF8Encoding($true)
    [System.IO.File]::WriteAllText($appCsproj, $updatedCsproj, $utf8WithBom)

    # 4. Stage all changes, commit, tag, and push to origin (FawltyTwr/Clippy)
    $commitMsg = if ([string]::IsNullOrWhiteSpace($Message)) {
        "Release $tagName"
    } else {
        "Release ${tagName}: $Message"
    }

    Write-Host "==> Staging & committing changes ($commitMsg)..." -ForegroundColor Cyan
    & git add -A
    if ($LASTEXITCODE -ne 0) { throw "git add failed." }

    & git commit -m $commitMsg
    if ($LASTEXITCODE -ne 0) { throw "git commit failed." }

    Write-Host "==> Creating release tag $tagName..." -ForegroundColor Cyan
    & git tag -a $tagName -m $commitMsg
    if ($LASTEXITCODE -ne 0) { throw "git tag failed." }

    Write-Host "==> Pushing main and $tagName to GitHub..." -ForegroundColor Cyan
    & git push origin main
    if ($LASTEXITCODE -ne 0) { throw "git push origin main failed." }

    & git push origin $tagName
    if ($LASTEXITCODE -ne 0) { throw "git push origin $tagName failed." }

    Write-Host ""
    Write-Host "============================================================" -ForegroundColor Green
    Write-Host " RELEASE $tagName PUSHED TO GITHUB!" -ForegroundColor Green
    Write-Host " GitHub Actions is now building PaperClipSetup.exe (~2 min)." -ForegroundColor Green
    Write-Host " Actions  : https://github.com/FawltyTwr/Clippy/actions" -ForegroundColor Green
    Write-Host " Releases : https://github.com/FawltyTwr/Clippy/releases/latest" -ForegroundColor Green
    Write-Host "============================================================" -ForegroundColor Green

    if ([Environment]::UserInteractive -and ([Environment]::GetCommandLineArgs() -match '^-([Ff]|[Ff]ile)$')) {
        Write-Host ""
        $null = Read-Host "Press Enter to close"
    }
}
catch {
    Write-Host ""
    Write-Host "============================================================" -ForegroundColor Red
    Write-Host " PUBLISH FAILED: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "============================================================" -ForegroundColor Red
    if ([Environment]::UserInteractive -and -not [Console]::IsInputRedirected) {
        Write-Host ""
        $null = Read-Host "Press Enter to close"
    }
    exit 1
}
finally {
    Pop-Location
}
