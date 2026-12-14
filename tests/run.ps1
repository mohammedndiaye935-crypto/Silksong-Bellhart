# 在本机 Steam 版上运行真机回归。退出后安装当前源码编译的正式版。
param(
    [string]$Game = (Get-ItemPropertyValue -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 1030300' -Name InstallLocation -ErrorAction SilentlyContinue),
    [ValidateRange(0,53)] [int[]]$Duels = (0..53),
    [ValidateRange(1,10)] [int]$Repeat = 1,
    [switch]$Combat,
    [switch]$AllLocks,
    [switch]$Matrix,
    [switch]$Medals,
    [switch]$Crests,
    [switch]$Controls,
    [switch]$Profiles,
    [switch]$Bench,
    [switch]$Board,
    [switch]$FullBoard,
    [switch]$EmptyBoard,
    [switch]$Early,
    [switch]$Effects,
    [switch]$TraceSilk,
    [switch]$TraceEnding,
    [switch]$Capture
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$gameName = 'Hollow Knight Silksong'
if (Get-Process $gameName -ErrorAction Ignore) { throw '请先关闭游戏' }
$steam = (Get-Process 'steam' -ErrorAction Ignore | Select-Object -First 1).Path
if (!$steam) { throw '需要先启动 Steam' }
if (($Duels | Sort-Object -Unique).Count -ne $Duels.Count) { throw '场次编号不能重复' }
if ($Repeat -gt 1 -and (!$Combat -or $Medals -or $Crests)) { throw 'Repeat 适用于指定场次的 Combat 回归' }
if ($Matrix -and ($Combat -or $Medals -or $AllLocks)) { throw 'Matrix 单独测试 16 种组合的进出场' }
if ($Medals -and $AllLocks) { throw 'Medals 使用固定的六种组合' }
if ($Crests -and ($AllLocks -or $Medals -or $Matrix)) { throw 'Crests 使用固定的跨纹章组合' }
if ($Controls -and ($Combat -or $Matrix -or $AllLocks -or $Medals -or $Crests -or $Effects)) { throw 'Controls 只用于手动操作验证' }
if ($FullBoard -and $EmptyBoard) { throw 'FullBoard 与 EmptyBoard 不能同时选用' }
if ($FullBoard -or $EmptyBoard) { $Board = $true }
if ($Board -and ($Controls -or $Combat -or $Matrix -or $AllLocks -or $Medals -or $Crests -or $Effects)) { throw 'Board 单独测试钟心镇愿望板' }

$log = Join-Path $root "test-bin\unity-$(Get-Date -Format 'yyyyMMdd-HHmmss').log"
# 沿用现有屏幕尺寸，避免 Unity 将测试分辨率记作下次启动的分辨率。
$settings = Get-Item -LiteralPath 'HKCU:\Software\Team Cherry\Hollow Knight Silksong'
$width = $settings.GetValue('Screenmanager Resolution Width_h182942802')
$height = $settings.GetValue('Screenmanager Resolution Height_h2627697771')
$settings.Close()
$options = @('-silent','-applaunch',1030300,'-bellheart-probe',"-duels=$(($Duels * $Repeat) -join ',')",'-logFile',('"{0}"' -f $log))
if ($width -gt 0 -and $height -gt 0) { $options += @('-screen-width',$width,'-screen-height',$height) }
if (!$Early) { $options += '-late' }
if ($Effects) { $options += '-effects' }
if ($TraceSilk) { $options += '-trace-silk' }
if ($TraceEnding) { $options += '-trace-ending' }
if ($Profiles) { $options += '-profiles'; $Capture = $true }
if ($Bench) { $options += '-bench'; $options += '-trace-ending' }
if ($Matrix) { $options += '-matrix' }
if ($Medals) { $options += '-medals'; $Combat = $true }
if ($Crests) { $options += '-crests'; $Combat = $true }
if ($AllLocks) { $options += '-all-locks' }
if ($Board) { $options += '-board'; $Capture = $true }
if ($FullBoard) { $options += '-full-board' }
if ($EmptyBoard) { $options += '-empty-board' }
if ($Controls) {
    $options += '-check-controls'
    $Capture = $true
    Write-Output '在长椅旁用 F8 打开菜单，选择一场挑战，入场后按 F8 返回，再按 Esc 关闭菜单。'
}
if ($Capture) { $options += '-capture' } else { $options += '-batchmode' }
if ($Combat) { $options += @('-combat','-approach','-fast') }

& "$root\build.ps1" -Game $Game -Probe -Install
try {
    Start-Process -FilePath $steam -ArgumentList $options -WindowStyle Hidden
    $limit = (Get-Date).AddSeconds(120)
    do {
        Start-Sleep -Seconds 1
        $process = Get-Process $gameName -ErrorAction Ignore | Select-Object -First 1
    } until ($process -or (Get-Date) -gt $limit)
    if (!$process) { throw 'Steam 没有启动游戏' }
    $process.WaitForExit()
    if ($Profiles) {
        $lines = Get-Content -LiteralPath "$log.checks" -Encoding UTF8
        if ($lines -notcontains 'profiles count=4' -or !(Test-Path -LiteralPath "$log-slots.png")) { throw '未能读取四个选档栏位' }
        $lines -match '^profiles '
    } elseif ($Bench) {
        $lines = Get-Content -LiteralPath "$log.checks" -Encoding UTF8
        foreach ($check in '^seated open=True sitting=True t=0', '^seated cancel=True sitting=True', '^standing atBench=False busy=False input=True nail=21$', '^damage off=5,9,13,17,21 lock=5,5,5,5,5$', '^seated fight level=0 nail=5 hp=5 silk=9 input=True$', '^snapshot #1 player=True scene=True$', '^fallen hero hidden=True', '^seated home result=Défaite menu=True standing=True restored=True visible=True', '^seated done input=True prompt=True$') {
            if (!($lines -match $check)) { throw "长椅或战败验证失败 $check" }
        }
        if ((Test-Path -LiteralPath "$log.progress.json") -or (Select-String -LiteralPath $log 'Exception:' -Quiet)) { throw '战败不应写入成绩或产生异常' }
        Write-Output '通过坐姿打开、取消、开战、针伤和战败回镇验证。'
    } elseif ($Board) {
        $lines = Get-Content -LiteralPath "$log.checks" -Encoding UTF8
        $balance = if ($FullBoard) { 1772 } else { 0 }
        foreach ($pattern in '^locked prompt=False menu=False hint=True$', '^wish count=1 title=余响之约 amount=1', '^selected=True active=True', '^poor enabled=False geo=0 unlocked=False$', '^declined geo=1 unlocked=False$', "^paid geo=$balance unlocked=True visible=False retained=True input=True", "^reloaded unlocked=True empty=False geo=$balance journal=False", "^duplicate geo=$balance cleared=True", '^reopened count=\d+ items=0$', "^opened prompt=True menu=True geo=$balance$") {
            if (!($lines -match $pattern)) { throw "愿望板验证未通过 $pattern" }
        }
        if ($FullBoard -and !($lines -match '^board .+items=7$')) { throw '未能覆盖满愿望板' }
        if ($EmptyBoard -and !($lines -match '^board .+items=1$')) { throw '未能覆盖空愿望板' }
        if ($lines -notcontains "wish restart geo=$balance offered=False prompt=True menu=True page=5/Reaper") { throw '重读测试存档并切换纹章后未能免付费进入' }
        if ($lines -notcontains "wish return geo=$balance unlocked=True menu=True page=5/Reaper original=True" -or $lines -notcontains 'snapshot #0 player=True scene=True') { throw '换纹章挑战后的成绩、解锁或数据恢复异常' }
        if (Select-String -LiteralPath $log -Pattern 'Exception:|Unable to load font face|No Font Asset has been assigned') { throw "愿望板测试中出现异常，请检查 $log" }
        Write-Output '愿望板解锁与余额验证通过。'
    } elseif ($Controls) {
        $lines = Get-Content -LiteralPath "$log.checks" -Encoding UTF8
        foreach ($pattern in '^controls open time=0$', '^controls fight ', '^snapshot #\d+ player=True scene=True$', '^controls return menu=True Interrompu$', '^controls done input=True prompt=True scene=Belltown$') {
            if (!($lines -match $pattern)) { throw "手动进出场未通过 $pattern" }
        }
        Write-Output '手动进出场与回镇检查通过。'
    } elseif ($Matrix -or $Medals -or $Crests) {
        & "$PSScriptRoot\check-locks.ps1" -Log $log -Medals:$Medals -Crests:$Crests
    } else {
        & "$PSScriptRoot\check.ps1" -Log $log -Duels $Duels -Repeat $Repeat -Combat:$Combat -AllLocks:$AllLocks
    }
}
finally {
    & "$root\build.ps1" -Game $Game -Install
    Write-Output "测试记录 $log.checks"
}
