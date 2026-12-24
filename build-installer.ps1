$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "Gnab\Gnab.csproj"
$stage = Join-Path $root "Gnab\bin\InstallerStage"
$iss = Join-Path $root "installer\Gnab.iss"

# App version comes from the csproj so there is one source of truth.
$version = (Select-Xml -Path $proj -XPath '//Version').Node.InnerText
if (-not $version) { throw "Could not read <Version> from $proj" }

# Locate the Inno Setup command-line compiler.
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "ISCC.exe (Inno Setup 6) not found. Install it with: winget install -e --id JRSoftware.InnoSetup" }

# Folder-based self-contained publish (not single-file) — the installer lays these files into the
# program folder, so there is no runtime self-extraction and startup is quicker.
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $stage
# PowerShell does not stop on a failing exe by itself; without this a broken build could still be packaged.
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
Remove-Item (Join-Path $stage "Gnab.pdb") -ErrorAction SilentlyContinue

& $iscc "/DAppVersion=$version" $iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compile failed with exit code $LASTEXITCODE" }

# Checksum to publish next to the installer, in the usual "<hash>  <file>" format.
$setup = Join-Path $root "installer\Output\GNAB-Setup.exe"
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -Path "$setup.sha256" -Value "$hash  GNAB-Setup.exe" -Encoding ascii

Write-Host ""
Write-Host "Installer built: $setup  (v$version)" -ForegroundColor Green
Write-Host "SHA-256: $hash"
