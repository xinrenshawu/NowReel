$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$version = '1.0.2903.40'
$zip = 'build\wv.zip'
New-Item -ItemType Directory -Force build,dist | Out-Null
if (!(Test-Path $zip)) {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $zip
}
if ((Get-FileHash $zip).Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74') {
    throw 'Invalid WebView2 package checksum. Remove build\wv.zip and rebuild.'
}
Expand-Archive -Path $zip -DestinationPath build\wv -Force
$lib = 'build\wv\lib\net462\Microsoft.Web.WebView2'
$loader = 'build\wv\runtimes\win-x64\native\WebView2Loader.dll'
Add-Type -AssemblyName System.Drawing
$bitmap = New-Object System.Drawing.Bitmap 64,64
$g = [Drawing.Graphics]::FromImage($bitmap)
$g.SmoothingMode = 'AntiAlias'
$g.FillEllipse([Drawing.Brushes]::MediumSpringGreen,1,1,62,62)
$ink = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(18,27,29))
$g.FillPolygon($ink,[Drawing.Point[]]@([Drawing.Point]::new(24,16),[Drawing.Point]::new(24,48),[Drawing.Point]::new(48,32)))
$icon = [Drawing.Icon]::FromHandle($bitmap.GetHicon())
$file = [IO.File]::Create((Join-Path $PSScriptRoot 'build\app.ico'))
$icon.Save($file)
$file.Dispose()
$icon.Dispose()
$g.Dispose()
$bitmap.Dispose()
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:dist\NowReel.exe /win32icon:build\app.ico /win32manifest:src\app.manifest /r:System.Web.Extensions.dll "/r:$lib.Core.dll" "/r:$lib.WinForms.dll" "/res:$lib.Core.dll,Core" "/res:$lib.WinForms.dll,WinForms" "/res:$loader,Loader" /res:build\wv\LICENSE.txt,License /res:build\wv\NOTICE.txt,Notice /res:src\index.html,Index /res:src\extract.js,Extract /res:src\app.js,App src\*.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Get-FileHash dist\NowReel.exe
