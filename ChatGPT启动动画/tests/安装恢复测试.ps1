$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$payload = Join-Path $repo 'build\ChatGPT序章'
$setup = Join-Path $payload '安装启动动画.exe'
[Reflection.Assembly]::LoadFrom($setup) | Out-Null
$fixture = Join-Path $repo ('.cache\测试-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture -Force | Out-Null
$originalDir = Join-Path $fixture 'original app'
New-Item -ItemType Directory -Path $originalDir -Force | Out-Null
$originalExe = Join-Path $originalDir 'original.exe'
Set-Content -LiteralPath $originalExe -Value 'fixture, never executed'
$linkPath = Join-Path $fixture 'ChatGPT.lnk'
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($linkPath)
$link.TargetPath = $originalExe
$link.Arguments = '--fixture "two words"'
$link.WorkingDirectory = $originalDir
$link.IconLocation = $originalExe + ',0'
$link.Description = 'original shortcut fixture'
$link.Save()
$originalHash = (Get-FileHash -LiteralPath $linkPath -Algorithm SHA256).Hash
$installDir = Join-Path $fixture 'installed'
[ChatGPTPrologue.Installer]::Install($payload,$installDir,[string[]]@($linkPath),$null)
if ($shell.CreateShortcut($linkPath).TargetPath -ne (Join-Path $installDir 'ChatGPTPrologue.exe')) { throw '入口未接入' }
$target = Get-Content -LiteralPath (Join-Path $installDir '启动目标.json') -Raw -Encoding utf8 | ConvertFrom-Json
if ($target.FileName -ne $originalExe -or $target.Arguments -ne '--fixture "two words"' -or $target.WorkingDirectory -ne $originalDir) { throw '启动目标或参数丢失' }
if ((Get-FileHash -LiteralPath (Join-Path $installDir '入口备份\0.lnk') -Algorithm SHA256).Hash -ne $originalHash) { throw '原入口备份改变' }
[ChatGPTPrologue.Installer]::Install($payload,$installDir,[string[]]@($linkPath),$null)
if ((Get-FileHash -LiteralPath (Join-Path $installDir '入口备份\0.lnk') -Algorithm SHA256).Hash -ne $originalHash) { throw '重复安装覆盖了原始备份' }
if ([ChatGPTPrologue.Installer]::Restore($installDir) -ne 1) { throw '恢复数量错误' }
if ((Get-FileHash -LiteralPath $linkPath -Algorithm SHA256).Hash -ne $originalHash) { throw '未按原始字节恢复快捷方式' }
if ([ChatGPTPrologue.Installer]::Restore($installDir) -ne 0) { throw '重复恢复错误' }
$createdLink = Join-Path $fixture 'new link\ChatGPT.lnk'
$newInstall = Join-Path $fixture 'new installed'
$fallback = New-Object ChatGPTPrologue.LaunchTarget
$fallback.FileName = $originalExe
$fallback.Arguments = ''
$fallback.WorkingDirectory = $originalDir
[ChatGPTPrologue.Installer]::Install($payload,$newInstall,[string[]]@($createdLink),$fallback)
if (-not (Test-Path -LiteralPath $createdLink)) { throw '未创建缺失的应用入口' }
[ChatGPTPrologue.Installer]::Restore($newInstall) | Out-Null
if (Test-Path -LiteralPath $createdLink) { throw '未撤销安装器创建的入口' }
[ChatGPTPrologue.Installer]::Install($payload,$installDir,[string[]]@($linkPath),$null)
$edited = $shell.CreateShortcut($linkPath)
$edited.TargetPath = Join-Path $originalDir 'changed.exe'
$edited.Save()
$changedHash = (Get-FileHash -LiteralPath $linkPath -Algorithm SHA256).Hash
$rejected = $false
try { [ChatGPTPrologue.Installer]::Restore($installDir) | Out-Null } catch { $rejected = $true }
if (-not $rejected -or (Get-FileHash -LiteralPath $linkPath -Algorithm SHA256).Hash -ne $changedHash) { throw '覆盖了用户后来修改的入口' }
Write-Output 'PASS: install, launch arguments, original backup, update, byte-for-byte restore, repeated restore, created shortcut, changed-shortcut protection.'
