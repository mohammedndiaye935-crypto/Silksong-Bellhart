# 离线生成插件自绘纹饰。只依赖 Windows 自带的 .NET Framework 与构建项目使用的 SDK。
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'test-bin'
$art = Join-Path $root 'assets'
New-Item -ItemType Directory -Force -Path $out, $art | Out-Null
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw '需要 .NET SDK' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
dotnet $csc /nologo /nostdlib /optimize+ /target:exe "/out:$out\Ornaments.exe" "/r:$fx\mscorlib.dll" "/r:$fx\System.dll" "/r:$fx\System.Core.dll" "/r:$fx\System.Drawing.dll" "$PSScriptRoot\Ornaments.cs"
if ($LASTEXITCODE) { throw '纹饰绘制程序编译失败' }
& "$out\Ornaments.exe" $art
if ($LASTEXITCODE) { throw '纹饰生成失败' }
