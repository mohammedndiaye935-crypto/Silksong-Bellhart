param(
    [string]$Game = (Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 1030300' -Name InstallLocation -ErrorAction SilentlyContinue),
    [switch]$Probe,
    [switch]$Install,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
if ($Probe -and $Package) { throw '测试构建不能打包发布' }
if (!$Game) { throw '未找到 Steam 安装位置，请用 -Game 指定游戏根目录。' }
$managed = Join-Path $Game 'Hollow Knight Silksong_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
if (!(Test-Path -LiteralPath "$managed\Assembly-CSharp.dll")) { throw '未找到游戏程序集，请检查 -Game 路径。' }
if (!(Test-Path -LiteralPath "$core\BepInEx.dll")) { throw '请先在游戏目录安装 BepInEx 5 x64。' }
$out = Join-Path $PSScriptRoot 'dist'
if ($Probe) { $out = Join-Path $PSScriptRoot 'test-bin' }
New-Item -ItemType Directory -Force -Path $out | Out-Null
$dll = Join-Path $out 'BellheartArena.dll'
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw '需要 .NET SDK' }
$csc = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$libs = 'mscorlib','netstandard','System','System.Core','Assembly-CSharp','Assembly-CSharp-firstpass','Newtonsoft.Json','UnityEngine','UnityEngine.CoreModule','UnityEngine.Physics2DModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UIModule','UnityEngine.AudioModule','UnityEngine.UI','Unity.Addressables','Unity.ResourceManager','PlayMaker','UnityEngine.ScreenCaptureModule','UnityEngine.ImageConversionModule','TeamCherry.Localization','TeamCherry.SharedUtils'
$libs += 'TeamCherry.TK2D'
$refs = $libs | ForEach-Object { "/r:$managed\$_.dll" }
$files = @((Get-ChildItem "$PSScriptRoot\src\*.cs").FullName)
if ($Probe) { $files += @((Get-ChildItem "$PSScriptRoot\tests\*.cs").FullName); $refs += '/define:ARENA_PROBE' }
$art = @(Get-ChildItem "$PSScriptRoot\assets\*.png" -File | Sort-Object Name | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" })
dotnet $csc /nologo /nostdlib /target:library /optimize+ /deterministic /utf8output /langversion:latest "/out:$dll" "/r:$core\BepInEx.dll" "/r:$core\0Harmony.dll" @refs @art @files
if ($LASTEXITCODE) { throw '编译失败' }
if ($Install) {
    if (Get-Process 'Hollow Knight Silksong' -ErrorAction Ignore) { throw '游戏正在运行，请先退出游戏' }
    $folder = Join-Path $Game 'BepInEx\plugins\BellheartArena'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Copy-Item -LiteralPath $dll -Destination $folder
    if ((Get-FileHash "$folder\BellheartArena.dll").Hash -ne (Get-FileHash $dll).Hash) { throw '安装校验失败' }
}
Get-FileHash $dll
if ($Package) {
    $version = [System.Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
    $path = Join-Path $out "BellheartArena-$version.zip"
    $stream = [System.IO.File]::Create($path)
    try {
        $zip = [System.IO.Compression.ZipArchive]::new($stream, 'Create')
        try {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $dll, 'BepInEx/plugins/BellheartArena/BellheartArena.dll') | Out-Null
            foreach ($doc in 'README.md','README.en.md','VALIDATION.md','LICENSE') {
                [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$PSScriptRoot\$doc", $doc) | Out-Null
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    Get-FileHash $path
}
