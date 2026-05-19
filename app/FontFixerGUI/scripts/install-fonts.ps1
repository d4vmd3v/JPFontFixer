$fontDir = Join-Path $PSScriptRoot "..\fonts"
$fontDir = Resolve-Path $fontDir

$windowsFontDir = "$env:WINDIR\Fonts"
$regPath = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts"
$installedFonts = Get-ItemProperty -Path $regPath -ErrorAction SilentlyContinue

function Test-FontInstalled($name) {
    return $installedFonts -and ($installedFonts.PSObject.Properties.Name -contains $name)
}

# REGULAR
if (-not (Test-FontInstalled "Noto Sans JP (TrueType)")) {
    Copy-Item "$fontDir\NotoSansJP-Regular.otf" $windowsFontDir -Force

    New-ItemProperty -Path $regPath `
        -Name "Noto Sans JP (TrueType)" `
        -Value "NotoSansJP-Regular.otf" `
        -PropertyType String -Force
}

# BOLD
if (-not (Test-FontInstalled "Noto Sans JP Bold (TrueType)")) {
    Copy-Item "$fontDir\NotoSansJP-Bold.otf" $windowsFontDir -Force

    New-ItemProperty -Path $regPath `
        -Name "Noto Sans JP Bold (TrueType)" `
        -Value "NotoSansJP-Bold.otf" `
        -PropertyType String -Force
}

Write-Host "Fonts installed."