param(
    [string]$MediaPortalPath = "C:\Program Files\Team MediaPortal\MediaPortal",
    [string]$Output = "dist"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$source = Join-Path $root "Source"
$lib = Join-Path $root "lib"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$core = Join-Path $MediaPortalPath "Core.dll"
$utils = Join-Path $MediaPortalPath "Utils.dll"
$commonUtils = Join-Path $MediaPortalPath "Common.Utils.dll"
$dialogs = Join-Path $MediaPortalPath "plugins\Windows\Dialogs.dll"
foreach ($file in @($core, $utils, $commonUtils, $dialogs)) { if (-not (Test-Path $file)) { throw "Missing $file" } }
if (-not (Test-Path $Output)) { New-Item -ItemType Directory -Path $Output | Out-Null }
$dll = Join-Path $Output "MailTip.dll"
& $csc /nologo /target:library /platform:anycpu /optimize+ /warn:0 "/out:$dll" `
    "/reference:$core" "/reference:$utils" "/reference:$commonUtils" "/reference:$dialogs" `
    "/reference:$lib\MailKit.dll" "/reference:$lib\MimeKit.dll" "/reference:$lib\BouncyCastle.Crypto.dll" `
    "/reference:$lib\System.Memory.dll" "/reference:$lib\System.Buffers.dll" `
    "/reference:$lib\System.Runtime.CompilerServices.Unsafe.dll" "/reference:$lib\System.Threading.Tasks.Extensions.dll" "/reference:$lib\System.Numerics.Vectors.dll" `
    /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Security.dll /reference:System.Web.Extensions.dll `
    (Join-Path $source "MailTipWindow.cs") (Join-Path $source "MailService.cs") (Join-Path $source "MailTipSettings.cs") (Join-Path $source "MailTipSetupForm.cs") (Join-Path $source "Properties\AssemblyInfo.cs")
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
$stage = Join-Path $Output "package"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path (Join-Path $stage "Plugins\Windows") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stage "Skins") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $stage "Source") -Force | Out-Null
Copy-Item $dll (Join-Path $stage "Plugins\Windows\MailTip.dll")
Copy-Item "$lib\*.dll" (Join-Path $stage "Plugins\Windows") -Force
Copy-Item (Join-Path $root "Skins\*") (Join-Path $stage "Skins") -Recurse -Force
Copy-Item (Join-Path $root "README.md") (Join-Path $stage "README.md")
Copy-Item (Join-Path $root "SKINNING.md") (Join-Path $stage "SKINNING.md")
Copy-Item (Join-Path $root "LICENSE") (Join-Path $stage "LICENSE")
Copy-Item (Join-Path $source "*.cs") (Join-Path $stage "Source")
Copy-Item (Join-Path $source "Properties\AssemblyInfo.cs") (Join-Path $stage "Source")
$version = "2.0.0"
$zip = Join-Path $Output "MailTip-$version-AnyCPU.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -CompressionLevel Optimal
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
"$hash  MailTip-$version-AnyCPU.zip" | Set-Content "$zip.sha256" -NoNewline
Write-Host "Built $dll"
Write-Host "Packaged $zip"
Write-Host "SHA256: $hash"

