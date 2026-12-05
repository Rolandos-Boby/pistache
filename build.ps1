# Builds dist\Pistache.exe (single file, sprites embedded) with the C# compiler shipped with Windows.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$assets = Join-Path $root 'assets'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

# 1. regenerate sprites (needs Node.js)
node (Join-Path $root 'art\gen3.js') $assets
if ($LASTEXITCODE -ne 0) { throw 'sprite generation failed' }

# 2. compile
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
  "/out:$dist\Pistache.exe" `
  "/win32icon:$assets\pistache.ico" "/win32manifest:$assets\app.manifest" `
  "/resource:$assets\sheet0.png,sheet0.png" "/resource:$assets\sheet1.png,sheet1.png" "/resource:$assets\sheet2.png,sheet2.png" "/resource:$assets\sheet3.png,sheet3.png" "/resource:$assets\sheet4.png,sheet4.png" `
  "/resource:$assets\stage0.png,stage0.png" "/resource:$assets\stage1.png,stage1.png" "/resource:$assets\stage2.png,stage2.png" "/resource:$assets\stage3.png,stage3.png" "/resource:$assets\stage5.png,stage5.png" "/resource:$assets\stage6.png,stage6.png" "/resource:$assets\stage7.png,stage7.png" "/resource:$assets\stage8.png,stage8.png" `
  "/resource:$assets\overlays.png,overlays.png" "/resource:$assets\hats.png,hats.png" "/resource:$assets\comp0.png,comp0.png" "/resource:$assets\comp1.png,comp1.png" "/resource:$assets\comp2.png,comp2.png" "/resource:$assets\comp3.png,comp3.png" `
  "/resource:$assets\manifest.json,manifest.json" `
  "/reference:$fw\System.Web.Extensions.dll" `
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  (Join-Path $root 'src\*.cs')
if ($LASTEXITCODE -ne 0) { throw 'compilation failed' }
Get-Item "$dist\Pistache.exe" | Select-Object Name, Length

# 3. graphical installer with Pistache.exe embedded
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
  "/out:$dist\PistacheSetup.exe" `
  "/win32icon:$assets\pistache.ico" "/win32manifest:$assets\app.manifest" `
  "/resource:$dist\Pistache.exe,Pistache.exe" `
  "/resource:$assets\frog_portrait.png,frog.png" `
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  (Join-Path $root 'setup\Setup.cs')
if ($LASTEXITCODE -ne 0) { throw 'setup compilation failed' }
Get-Item "$dist\PistacheSetup.exe" | Select-Object Name, Length