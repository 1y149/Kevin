param([string]$SdkArchive)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$cache = Join-Path $repo '.cache'
New-Item -ItemType Directory -Path $cache -Force | Out-Null
$archive = Join-Path $cache 'Microsoft.Web.WebView2.1.0.2903.40.zip'
$expected = 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
if ($SdkArchive) {
    if ((Get-FileHash -LiteralPath $SdkArchive -Algorithm SHA256).Hash -ne $expected) { throw 'WebView2 SDK SHA256 校验失败。' }
    if ([IO.Path]::GetFullPath($SdkArchive) -ne [IO.Path]::GetFullPath($archive)) { Copy-Item -LiteralPath $SdkArchive -Destination $archive -Force }
} elseif (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected) { throw 'WebView2 SDK SHA256 校验失败。' }
$sdk = Join-Path $cache 'webview2-1.0.2903.40'
Expand-Archive -LiteralPath $archive -DestinationPath $sdk -Force
$outputDir = Join-Path $repo 'build\ChatGPT序章'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repo 'app') | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $outputDir -Recurse -Force }
foreach ($file in @('LICENSE','THIRD_PARTY_NOTICES.md','README.md')) { Copy-Item -LiteralPath (Join-Path $repo $file) -Destination $outputDir -Force }
foreach ($dll in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll')) { Copy-Item -LiteralPath (Join-Path $sdk "lib\net462\$dll") -Destination $outputDir -Force }
Copy-Item -LiteralPath (Join-Path $sdk 'runtimes\win-x64\native\WebView2Loader.dll') -Destination $outputDir -Force
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
$common = @('/nologo','/target:winexe','/platform:x64','/optimize+','/warnaserror','/utf8output',"/win32manifest:$repo\src\应用清单.manifest","/win32icon:$repo\app\资源\序章.ico")
$references = @('System.dll','System.Core.dll','System.Drawing.dll','System.Xaml.dll','System.Runtime.Serialization.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$hostRefs = @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object { '/reference:' + (Join-Path $framework "WPF\$_") }
$hostRefs += @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll') | ForEach-Object { '/reference:' + (Join-Path $outputDir $_) }
& $csc @common @references @hostRefs "/out:$outputDir\ChatGPTPrologue.exe" (Join-Path $repo 'src\启动器.cs') (Join-Path $repo 'src\共享配置.cs')
if ($LASTEXITCODE -ne 0) { throw '启动器编译失败。' }
$setupRefs = @('System.Windows.Forms.dll','Microsoft.CSharp.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
& $csc @common @references @setupRefs "/out:$outputDir\安装启动动画.exe" (Join-Path $repo 'src\安装器.cs') (Join-Path $repo 'src\共享配置.cs')
if ($LASTEXITCODE -ne 0) { throw '安装器编译失败。' }
Copy-Item -LiteralPath (Join-Path $outputDir '安装启动动画.exe') -Destination (Join-Path $outputDir '恢复原入口.exe') -Force
Write-Output "Build succeeded: $outputDir"
