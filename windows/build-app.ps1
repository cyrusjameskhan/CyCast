param(
    [switch]$SkipUxPlayBuild,
    [switch]$DesktopShortcut
)

$ErrorActionPreference = "Stop"

$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$UxPlayBuildDir = Join-Path $RepoRoot "build"
$UxPlayExe = Join-Path $UxPlayBuildDir "uxplay.exe"
$TrayProject = Join-Path $PSScriptRoot "UxPlayTray\UxPlayTray.csproj"
$DistDir = Join-Path $RepoRoot "dist\CyCast"
$BonjourSdk = Join-Path $RepoRoot ".deps\mdns"
$IconScript = Join-Path $PSScriptRoot "UxPlayTray\Assets\generate-icon.ps1"

function Ensure-Icon {
    Write-Host "Generating CyCast icon..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File $IconScript
    if ($LASTEXITCODE -ne 0) {
        throw "Icon generation failed."
    }
}

function Ensure-UxPlayBuilt {
    if ($SkipUxPlayBuild -and (Test-Path $UxPlayExe)) {
        return
    }

    Write-Host "Building uxplay-server backend with MSYS2 UCRT64 (no console window)..."
    $bash = "C:\msys64\usr\bin\bash.exe"
    if (-not (Test-Path $bash)) {
        throw "MSYS2 not found at C:\msys64. Install MSYS2 first."
    }

    $drive = $RepoRoot.Path.Substring(0, 1).ToLower()
    $msysRepo = "/" + $drive + ($RepoRoot.Path.Substring(2) -replace '\\', '/')
    $msysBonjour = "/" + $drive + ($BonjourSdk.Substring(2) -replace '\\', '/')

    $buildCmd = @"
export BONJOUR_SDK_HOME='$msysBonjour'
cd '$msysRepo'
mkdir -p build
cd build
cmake .. -G Ninja -DWIN32_NO_CONSOLE=ON
ninja
"@

    & C:\msys64\usr\bin\env.exe MSYSTEM=UCRT64 C:\msys64\usr\bin\bash.exe -lc $buildCmd
    if ($LASTEXITCODE -ne 0) {
        throw "uxplay build failed."
    }

    if (-not (Test-Path $UxPlayExe)) {
        throw "Expected build output not found: $UxPlayExe"
    }
}

function Publish-TrayApp {
    Write-Host "Publishing CyCast app..."
    dotnet publish $TrayProject `
        -c Release `
        -r win-x64 `
        --self-contained false `
        -o $DistDir
    if ($LASTEXITCODE -ne 0) {
        throw "CyCast publish failed."
    }
}

function Stage-Files {
    $serverExe = Join-Path $DistDir "uxplay-server.exe"
    Write-Host "Staging uxplay-server.exe into $DistDir"
    Copy-Item $UxPlayExe $serverExe -Force
}

function New-DesktopShortcut {
    $desktop = [Environment]::GetFolderPath("Desktop")
    $shortcutPath = Join-Path $desktop "CyCast.lnk"
    $legacyShortcut = Join-Path $desktop "UxPlay.lnk"
    if (Test-Path $legacyShortcut) {
        Remove-Item $legacyShortcut -Force
    }

    $target = Join-Path $DistDir "CyCast.exe"
    $icon = Join-Path $DistDir "cycast.ico"
    $wsh = New-Object -ComObject WScript.Shell
    $shortcut = $wsh.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $target
    $shortcut.WorkingDirectory = $DistDir
    $shortcut.Description = "CyCast AirPlay receiver"
    if (Test-Path $icon) {
        $shortcut.IconLocation = "$icon,0"
    }
    $shortcut.Save()
    Write-Host "Desktop shortcut: $shortcutPath"
}

Ensure-Icon
Ensure-UxPlayBuilt
if (-not (Test-Path $BonjourSdk)) {
    Write-Warning "Bonjour SDK stub not found at $BonjourSdk. Set BONJOUR_SDK_HOME when rebuilding uxplay."
}

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null
Publish-TrayApp
Stage-Files

if ($DesktopShortcut) {
    New-DesktopShortcut
}

Write-Host ""
Write-Host "Done. Launch: $DistDir\CyCast.exe"
Write-Host "Requires MSYS2 UCRT64 runtime at C:\msys64\ucrt64\bin for GStreamer DLLs."
