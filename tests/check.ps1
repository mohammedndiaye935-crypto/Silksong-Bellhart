param(
    [Parameter(Mandatory)] [string]$Log,
    [int[]]$Duels = (0..53),
    [int]$Repeat = 1,
    [switch]$Combat,
    [switch]$AllLocks
)
$ErrorActionPreference = 'Stop'
$lines = Get-Content -LiteralPath "$Log.checks" -Encoding UTF8
$issues = [System.Collections.Generic.List[string]]::new()
if ($lines[-1] -ne 'DONE') { $issues.Add('测试进程没有运行完毕') }
if (-not ($lines -match '^home .*prompt=True bench=False .*interact=True')) { $issues.Add('入口不可用') }
$lines -match '^(missing |menu .*failed|entry failed|rating failed|Save guard callback failed|trial #)' |
    ForEach-Object { $issues.Add($_) }
# 回镇后恢复控制再等 0.4 秒，CrossSceneWalker 会自然更新这三项。恢复当帧必须逐字段完全一致。
$lines -match '^diff #' | Where-Object { $_ -notmatch '^diff #\d+ scene=True (?:FisherWalker(?:Timer|Direction|IdleTimeLeft)(?:,|$))*$' } |
    ForEach-Object { $issues.Add($_) }
foreach ($id in $Duels) {
    $row = @($lines -match "^return #$id ")
    if ($row.Count -ne $Repeat -or ($row -notmatch 'input=True restored=True .*prompt=True bench=False interact=True')) {
        $issues.Add("第 $id 场返回检查失败 $row")
    }
    if (@($lines -match "^diff #$id ").Count -ne $Repeat) { $issues.Add("第 $id 场缺少数据对比") }
    if (@($lines -match "^snapshot #$id player=True scene=True$").Count -ne $Repeat) { $issues.Add("第 $id 场未完整恢复快照") }
    if ($lines -match '^effects #' -and (!($lines -match "^void #$id active=True$") -or !($lines -match "^clean #$id blue=0 life=False maggot=False quick=False nail=None$") -or
        !($lines -match "^effects #$id blue=9 life=True maggot=True quick=True nail=Fire$"))) {
        $issues.Add("第 $id 场角色临时效果未正确隔离或恢复")
    }
    if ($Combat -and ($row -notmatch 'Victoire')) { $issues.Add("第 $id 场未判定胜利") }
    # 炽焰之父用火盆和核心的受伤事件推进。其余场次都应实际命中场上的敌人。
    if ($Combat -and $id -ne 27 -and @($lines -match "^combat #$id count=[1-9]\d* result=Victoire$").Count -ne $Repeat) {
        $issues.Add("第 $id 场缺少有效攻击与胜利事件")
    }
    $resources = if ($AllLocks) { 'hp=5 silk=9' } else { 'hp=9 silk=18' }
    if (@($lines -match "^arrival #$id .*$resources ").Count -ne $Repeat) { $issues.Add("第 $id 场入场生命或丝数错误") }
    if (!$Combat -and $id -ne 3 -and $row[0] -notmatch 'Interrompu') { $issues.Add("第 $id 场应正常中止") }
}
if (!$Combat -and $Duels -contains 0) {
    $maxHP = if ($AllLocks) { 5 } else { 9 }
    foreach ($check in @("^normal $maxHP->$($maxHP-1)$", "^blue health=$($maxHP-2) blue=0 hits=2$")) {
        if (-not ($lines -match $check)) { $issues.Add("难度检查未通过 $check") }
    }
}
if (!$Combat -and $Duels -contains 3 -and (!($lines -match '^knockout hp=1 result=Défaite$') -or !($lines -match '^return #3 .*Défaite'))) {
    $issues.Add('普通致命伤未被拦截')
}
if ($Combat) {
    if ($lines -match '^outro #') {
        # 记录到退场状态以后才允许开始回程，黑幕须完全覆盖画面。
        $endings = @{
            0 = 'track=Mossbone Mother Corpse\(Clone\)/Blow'
            1 = 'track=Bone Beast Corpse\(Clone\)/(?:End Pause|End)'
            2 = 'track=Corpse Lace1\(Clone\)/Jump Away'
            19 = 'finale=End '
            31 = 'Death Land Hornet'
        }
        foreach ($id in $Duels) {
            $ends = @($lines -match "^outro-fade #$id .*veil=1 ")
            if ($ends.Count -ne $Repeat) { $issues.Add("第 $id 场回程前黑幕未完成") }
            if ($endings.ContainsKey($id) -and !($lines -match "^outro #$id .*$($endings[$id])")) {
                $issues.Add("第 $id 场未观察到退场动作 $($endings[$id])")
            }
        }
    }
    # 空场时没有胜利文件，仍要报告上面的入场错误。
    $progress = @{}
    if (Test-Path -LiteralPath "$Log.progress.json") {
        $progress = Get-Content -LiteralPath "$Log.progress.json" -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    }
    $page = $progress['5/Hunter']
    $mask = if ($AllLocks) { 32768 } else { 1 }
    if ($progress.Count -ne 1 -or $page.Count -ne $Duels.Count -or @($page.Values | Where-Object { $_ -ne $mask }).Count) {
        $issues.Add("磁盘上应有 $($Duels.Count) 条独立通关记录，组合掩码均为 $mask")
    }
    $waves = @{
        18 = '2','Roachkeeper Chef (1)'
        24 = '4','Slab Fly Broodmother'
        26 = '6 - Boss','Swamp Shaman'
        33 = '6','Crawfather'
        47 = '4','Bay Pirate Boss'
        48 = 'Final','Bay Pirate Hulk Kelp Variant'
        53 = '3','Bay Pirate Hulk'
    }
    foreach ($id in $waves.Keys) {
        if ($Duels -notcontains $id) { continue }
        $wave, $name = $waves[$id]
        $boss = [regex]::Escape($name)
        if (-not ($lines -match "^waves #$id .*ordered=Wave $wave$") -or -not ($lines -match "^strike #$id $boss \(")) {
            $issues.Add("第 $id 场没有直接进入 $name 所在的 Wave $wave")
        }
    }
    if ($Duels -contains 23 -and !($lines -match '^strike #23 Conductor Boss .*boss=Boss Phase 1$')) {
        $issues.Add('失缚怨魂首个目标应为首领本体')
    }
    if ($Duels -contains 19 -and (@($lines -match '^dancer #19 .*shared=Dancer Death phase=3$').Count -lt $Repeat -or
        @($lines -match '^dancer #19 .*shared=Dancer Death phase=4$').Count -lt $Repeat)) {
        $issues.Add('机枢舞者应完成两名舞者各自的死亡阶段')
    }
    if ($Duels -contains 42 -and (@($lines -match '^dancer #42 .*dead=False .*shared=Dancers Stunned phase=1$').Count -lt $Repeat -or
        @($lines -match '^dancer #42 .*dead=True .*shared=Dancer Death phase=2$').Count -lt $Repeat)) {
        $issues.Add('三叶草舞者应在眩晕后进入第二阶段并触发真实死亡')
    }
    if ($Duels -contains 42 -and $Repeat -ge 2 -and
        (!($lines -match '^dancer #42 Dancer A dead=True') -or !($lines -match '^dancer #42 Dancer B dead=True'))) {
        $issues.Add('交替复测未覆盖两种舞者结算顺序')
    }
    if ($Duels -contains 43 -and !($lines -match '^queen waves=0$')) {
        $issues.Add('卡梅莉塔首次受到攻击时不应有前置波次敌人')
    }
    if ($Duels -contains 44 -and !($lines -match '^arrival #44 \([\d.]+, 55\d\.')) {
        $issues.Add('壳王卡汗的起点不在塔顶平台')
    }
} elseif (Test-Path -LiteralPath "$Log.progress.json") {
    $issues.Add('中止或失败不应产生进度文件')
}
$errorsInGame = Select-String -LiteralPath $Log -Pattern 'Exception:|Could not find ground|Attempt to get BellheartProbe|Count did not match.*MapperLeavePreviousLocations|Unable to load font face|No Font Asset has been assigned' | Select-Object -First 12
foreach ($line in $errorsInGame) { $issues.Add($line.Line) }
if ($issues.Count) { throw ($issues -join [Environment]::NewLine) }
Write-Output "通过 $($Duels.Count * $Repeat) 场入口、回镇及状态恢复检查。模拟胜利 $(@($lines -match '^return .*Victoire').Count) 场。"
