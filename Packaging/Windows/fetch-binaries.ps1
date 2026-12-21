
$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$destination = Join-Path $repoRoot "OnionMedia/OnionMedia/ExternalBinaries/ffmpeg+yt-dlp/binaries"
$tempDirectory = Join-Path $env:TEMP "OnionMedia-Binaries"

# Create directories
New-Item -ItemType Directory -Force -Path $destination | Out-Null
if (Test-Path $tempDirectory) {
    Remove-Item -Recurse -Force $tempDirectory
}
New-Item -ItemType Directory -Force -Path $tempDirectory | Out-Null

function Get-FirstVersionLine {
    param (
        [string]$Executable,
        [string[]]$Arguments
    )

    $output = & $Executable @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to get version from $Executable"
    }

    $firstLine = $output | Select-Object -First 1
    return $firstLine.ToString().Trim()
}

try {
    # ------------------------------------------------------------
    # FFmpeg and FFprobe (BtbN latest build)
    # ------------------------------------------------------------

    Write-Host "Downloading FFmpeg and FFprobe..."

    $ffmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip"
    $ffmpegArchive = Join-Path $tempDirectory "ffmpeg.zip"
    $ffmpegExtract = Join-Path $tempDirectory "ffmpeg"

    Invoke-WebRequest -Uri $ffmpegUrl -OutFile $ffmpegArchive
    Expand-Archive -Path $ffmpegArchive -DestinationPath $ffmpegExtract -Force

    $ffmpegExe = Get-ChildItem -Path $ffmpegExtract -Filter "ffmpeg.exe" -Recurse |
        Select-Object -First 1
    $ffprobeExe = Get-ChildItem -Path $ffmpegExtract -Filter "ffprobe.exe" -Recurse |
        Select-Object -First 1

    if (!$ffmpegExe -or !$ffprobeExe) {
        throw "FFmpeg or FFprobe was not found in the downloaded archive."
    }

    Copy-Item $ffmpegExe.FullName (Join-Path $destination "ffmpeg.exe") -Force
    Copy-Item $ffprobeExe.FullName (Join-Path $destination "ffprobe.exe") -Force

    # ------------------------------------------------------------
    # yt-dlp (latest official release)
    # ------------------------------------------------------------

    Write-Host "Downloading yt-dlp..."

    $ytDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe"
    Invoke-WebRequest -Uri $ytDlpUrl -OutFile (Join-Path $destination "yt-dlp.exe")

    # ------------------------------------------------------------
    # Deno (latest official release)
    # ------------------------------------------------------------

    Write-Host "Downloading Deno..."

    $denoUrl = "https://github.com/denoland/deno/releases/latest/download/deno-x86_64-pc-windows-msvc.zip"
    $denoArchive = Join-Path $tempDirectory "deno.zip"
    $denoExtract = Join-Path $tempDirectory "deno"

    Invoke-WebRequest -Uri $denoUrl -OutFile $denoArchive
    Expand-Archive -Path $denoArchive -DestinationPath $denoExtract -Force

    $denoExe = Get-ChildItem -Path $denoExtract -Filter "deno.exe" -Recurse |
        Select-Object -First 1

    if (!$denoExe) {
        throw "deno.exe was not found in the downloaded archive."
    }

    Copy-Item $denoExe.FullName (Join-Path $destination "deno.exe") -Force

    # ------------------------------------------------------------
    # Validate downloaded binaries
    # ------------------------------------------------------------

    Write-Host "Validating downloaded binaries..."

    foreach ($name in @("ffmpeg.exe", "ffprobe.exe", "yt-dlp.exe", "deno.exe")) {
        $path = Join-Path $destination $name

        if (!(Test-Path $path) -or (Get-Item $path).Length -eq 0) {
            throw "Required binary missing or empty: $path"
        }
    }

    # ------------------------------------------------------------
    # Read dependency versions
    # ------------------------------------------------------------

    Write-Host "Reading dependency versions..."

    $ffmpegVersion = Get-FirstVersionLine `
        -Executable (Join-Path $destination "ffmpeg.exe") `
        -Arguments @("-version")

    $ffprobeVersion = Get-FirstVersionLine `
        -Executable (Join-Path $destination "ffprobe.exe") `
        -Arguments @("-version")

    $ytDlpVersion = Get-FirstVersionLine `
        -Executable (Join-Path $destination "yt-dlp.exe") `
        -Arguments @("--version")

    $denoVersion = Get-FirstVersionLine `
        -Executable (Join-Path $destination "deno.exe") `
        -Arguments @("--version")

    # ------------------------------------------------------------
    # Create dependency version report for GitHub Releases
    # ------------------------------------------------------------

    $report = @"
## Bundled dependencies

| Dependency | Version |
|---|---|
| FFmpeg | ``$ffmpegVersion`` |
| FFprobe | ``$ffprobeVersion`` |
| yt-dlp | ``$ytDlpVersion`` |
| Deno | ``$denoVersion`` |

"@

    $reportPath = Join-Path $repoRoot "dependency-versions.md"

    [System.IO.File]::WriteAllText(
        $reportPath,
        $report,
        [System.Text.UTF8Encoding]::new($false)
    )

    Write-Host "Dependency versions recorded in dependency-versions.md"
    Write-Host "All external binaries downloaded successfully."
}
finally {
    # Remove temporary download files
    if (Test-Path $tempDirectory) {
        Remove-Item -Recurse -Force $tempDirectory
    }
}
