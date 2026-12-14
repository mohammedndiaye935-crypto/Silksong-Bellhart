param(
    [Parameter(Mandatory)] [string]$Log,
    [switch]$Medals,
    [switch]$Crests
)
$ErrorActionPreference = 'Stop'
$lines = Get-Content -LiteralPath "$Log.checks" -Encoding UTF8
$modes = if ($Medals) { 0,2,4,8,1,15 } elseif ($Crests) { 0,1,15,3,4,5,6,7,8,9,10 } else { 0..15 }
if ($lines[-1] -ne 'DONE') { throw '四锁测试未结束' }
if ($lines -match '^(missing |menu .*failed|entry failed|rating failed|Save guard callback failed|trial #)') { throw '进出场或结算失败' }
if (Select-String -LiteralPath $Log 'Exception:|Could not find ground|Unable to load font face|No Font Asset has been assigned' -Quiet) { throw '运行日志中有异常' }
foreach ($pattern in '^snapshot #\d+ player=True scene=True$', '^return .*input=True restored=True .*prompt=True bench=False interact=True$', '^diff #\d+ scene=True (?:FisherWalker(?:Timer|Direction|IdleTimeLeft)(?:,|$))*$') {
    if (@($lines -match $pattern).Count -ne $modes.Count) { throw "恢复检查失败 $pattern" }
}
if ($Crests) {
    $ids = 'Hunter','Reaper','Wanderer','Warrior','Witch','Toolmaster','Spell','Seafarer','Hunter_v2','Hunter_v3','Seafarer_v2'
    $book = Get-Content -LiteralPath "$Log.progress.json" -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable
    $expected = @{}
    for ($i=0; $i -lt $ids.Count; $i++) {
        $id = $ids[$i]
        $key = '5/' + $id.Split('_')[0]
        $expected[$key] = [int]$expected[$key] -bor (1 -shl $modes[$i])
        $normal = $key -eq '5/Hunter'
        $gold = $key -eq '5/Wanderer'
        if ($lines -notcontains "trial-crest $id $($modes[$i])" -or
            $lines -notcontains "crest-win $id $key mask=$($expected[$key]) normal=$normal gold=$gold") {
            throw "纹章 $id 入场身份或通关记录不正确"
        }
    }
    if ($book.Count -ne $expected.Count) { throw '纹章页数错误' }
    foreach ($key in $expected.Keys) {
        if ($book[$key].Count -ne 1 -or $book[$key]['Tut_03/Mossbone Mother'] -ne $expected[$key]) { throw "$key 进度文件不正确" }
    }
    Write-Output "通过 $($ids.Count) 次纹章挑战和 $($book.Count) 页独立记录检查。"
    return
}
foreach ($mode in $modes) {
    $hp = if ($mode -band 2) { 5 } else { 9 }
    $passive = !($mode -band 4)
    $silk = if ($mode -band 8) { 9 } elseif ($passive) { 21 } else { 18 }
    $damage = if ($mode -band 1) { 5 } else { 21 }
    $kit = "trial-kit $mode hp=$hp silk=$silk nail=$damage red=True blue=$passive yellow=$passive skill=True extra=$passive status=$passive"
    if ($lines -notcontains $kit) { throw "试炼装备错误，期望 $kit" }
    if (!$Medals) {
        $scaling = if ($mode -band 1) { '5,5,5,5,5' } else { '5,9,13,17,21' }
        $limits = "limits $mode hp=$hp silk=$silk after9=$($silk-9) bind=True damage=$scaling"
        if ($lines -notcontains $limits) { throw "恢复上限、丝缚或针伤错误，期望 $limits" }
    }
    $homeKit = "home-kit $mode hp=9 silk=21 nail=21 red=True blue=True yellow=True skill=True extra=True status=True"
    if ($lines -notcontains $homeKit) { throw "第 $mode 种组合没有恢复原装备" }
}
if ($Medals) {
    if ($lines -notcontains 'medal histories=65536') { throw '未通过全部 65536 种历史记录的印记计算检查' }
    if (!($lines -match '^crest Seafarer_v2 key=5/Seafarer ') -or !($lines -match '^crest Hunter_v3 key=5/Hunter ')) {
        throw '升级纹章未继承原纹章记录'
    }
    if ($lines -match '^crest .*name=!!') { throw '纹章名缺少本地化' }
    $mask = $earned = 0
    foreach ($mode in $modes) {
        if ($lines -notcontains "records $mode otherCrest=True otherSlot=True upgraded=True otherBoss=True") {
            throw "第 $mode 种组合的存档、纹章或对手记录串用"
        }
        $mask = $mask -bor (1 -shl $mode)
        $earned = $earned -bor $mode
        $gold = $mode -eq 15
        if (!($lines -match "^medal $mode key=5/Hunter .* mask=$mask normal=True earned=$earned gilded=$gold$")) {
            throw "第 $mode 种组合的徽记不正确"
        }
    }
    if (@($lines -match '^return .*Victoire').Count -ne 6) { throw '六次通关没有全部触发胜利' }
} elseif (Test-Path -LiteralPath "$Log.progress.json") {
    throw '中止挑战不应产生进度文件'
}
if ($Medals) {
    Write-Output '通过 6 次实机印记变更、记录重读与 65,536 种通关历史检查。'
} else {
    Write-Output '通过 16 种组合的限制与恢复检查，中止均未记录为胜利。'
}
