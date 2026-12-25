# 本包规则体检：语法 / 转义 / 重复 / 冲突 / 死规则 / 文件格式
[CmdletBinding()]
param(
  [string]$RulesDir = 'C:\Users\18900\Doubao\chats\2026-12-25\new-chat\CommonMods_CN\BepInEx\patchers\CommonMods_CN\rules',
  [string]$OtherDir = 'D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx\config\V81TestChn\custom-localization',
  [string]$Csv = 'D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx\plugins\Aueser-LC_Chinese_Project\V81TestChn\logs\untranslated-texts.csv'
)

function Split-Rule([string]$line){
  # 第一个未被 \ 转义的 '='
  for($i=0;$i -lt $line.Length;$i++){
    if($line[$i] -eq '='){
      $bs=0; $j=$i-1
      while($j -ge 0 -and $line[$j] -eq '\'){ $bs++; $j-- }
      if($bs % 2 -eq 0){ return @($line.Substring(0,$i), $line.Substring($i+1)) }
    }
  }
  return $null
}

function Unescape-Value([string]$s){
  return $s.Replace('\n',"`n").Replace('\r',"`r").Replace('\t',"`t")
}
function Unescape-RegexKey([string]$s){
  # \= -> = ; \\ -> \ ; \| -> | ; 其余保留
  $sb=New-Object System.Text.StringBuilder
  for($i=0;$i -lt $s.Length;$i++){
    if($s[$i] -eq '\' -and $i+1 -lt $s.Length){
      $n=$s[$i+1]
      if($n -eq '=' -or $n -eq '|'){ [void]$sb.Append($n); $i++; continue }
      if($n -eq '\'){ [void]$sb.Append('\'); $i++; continue }
      [void]$sb.Append('\'); continue
    }
    [void]$sb.Append($s[$i])
  }
  return $sb.ToString()
}

function Parse-Cfg([string]$path){
  $out=@()
  $ln=0
  foreach($raw in [System.IO.File]::ReadAllLines($path)){
    $ln++
    $t=$raw.Trim()
    if($t.Length -eq 0 -or $t[0] -eq '#'){ continue }
    $pair=Split-Rule $t
    if(-not $pair){ $out += [pscustomobject]@{File=(Split-Path $path -Leaf);Line=$ln;Kind='BAD';Key=$t;Value='';Raw=$t}; continue }
    $k=$pair[0]; $v=$pair[1]; $kind='exact'
    if($k -match '^(?i)ignorecase:'){ $kind='ignorecase'; $k=$k.Substring(11) }
    elseif($k -match '^(?i)i:'){ $kind='ignorecase'; $k=$k.Substring(2) }
    elseif($k -match '^(?i)regex:'){ $kind='regex'; $k=$k.Substring(6) }
    elseif($k -match '^(?i)r:'){ $kind='regex'; $k=$k.Substring(2) }
    elseif($k -match '^(?i)style:'){ $kind='style'; $k=$k.Substring(6) }

    if($kind -eq 'regex'){ $keyNorm = Unescape-RegexKey $k } else { $keyNorm = Unescape-Value $k }
    $valNorm = Unescape-Value $v
    $out += [pscustomobject]@{File=(Split-Path $path -Leaf);Line=$ln;Kind=$kind;Key=$keyNorm;Value=$valNorm;Raw=$t;RawKey=$k;RawValue=$v}
  }
  return $out
}

$issues = New-Object System.Collections.ArrayList
function Add-Issue($level,$file,$line,$msg){ [void]$issues.Add([pscustomobject]@{Level=$level;File=$file;Line=$line;Msg=$msg}) }

$rules=@()
foreach($f in Get-ChildItem $RulesDir -Recurse -Filter *.cfg){
  $parsed = Parse-Cfg $f.FullName
  $rules += $parsed
  # 文件格式
  $bytes=[System.IO.File]::ReadAllBytes($f.FullName)
  if($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF){
    $txt=[System.Text.Encoding]::UTF8.GetString($bytes)
    if($txt.Substring(1).Contains([char]0xFEFF)){ Add-Issue 'ERROR' $f.Name 0 '文件中间出现 BOM（会导致首条键带不可见字符）' }
  }
  if($bytes.Length -gt 0 -and $bytes[$bytes.Length-1] -ne 10){ Add-Issue 'INFO' $f.Name 0 '文件末尾没有换行（不影响加载）' }
}

# 1. 语法/转义
foreach($r in $rules){
  if($r.Kind -eq 'BAD'){ Add-Issue 'ERROR' $r.File $r.Line '没有分隔符 = ' }
  if($r.Kind -in @('exact','ignorecase') -and $r.RawKey.Contains('\=')){
    Add-Issue 'ERROR' $r.File $r.Line ("精确/忽略大小写键里写了 \= ，不会还原成 =，规则永远匹配不到：" + $r.RawKey)
  }
  if($r.Kind -eq 'regex'){
    $lt = ([regex]::Matches($r.RawKey,'<color')).Count
    $bad = ([regex]::Matches($r.RawKey,'<color(?!\\=)')).Count
    if($bad -gt 0){ Add-Issue 'ERROR' $r.File $r.Line ("正则键里 <color 未被 \= 转义，会被当作分隔符截断：" + $r.RawKey) }
    try { [void][regex]::new($r.Key, [System.Text.RegularExpressions.RegexOptions]520) }
    catch { Add-Issue 'ERROR' $r.File $r.Line ("正则编译失败：" + $_.Exception.Message + "  ← " + $r.RawKey) }
  }
  if($r.Kind -ne 'BAD'){
    if($r.Value.Length -eq 0){ Add-Issue 'WARN' $r.File $r.Line '值为空（会替换成空字符串）' }
    # 替换串里的 $ 合规性：只允许 ${n} 与 $$（成对出现）
    $i=0
    while($i -lt $r.RawValue.Length){
      if($r.RawValue[$i] -ne '$'){ $i++; continue }
      $next = if($i+1 -lt $r.RawValue.Length){ $r.RawValue[$i+1] } else { ' ' }
      if($next -eq '$'){ $i+=2; continue }
      if($next -eq '{'){ $close=$r.RawValue.IndexOf('}',$i); if($close -gt 0){ $i=$close+1; continue } }
      $snippet=$r.RawValue.Substring([Math]::Max(0,$i-12),[Math]::Min(26,$r.RawValue.Length-[Math]::Max(0,$i-12)))
      Add-Issue 'ERROR' $r.File $r.Line ("替换串里出现未转义的 `$（会吞掉后面的内容）：…" + $snippet + "…")
      $i++
    }
  }
  if($r.Kind -eq 'regex' -and $r.Key.Length -gt 300){ Add-Issue 'WARN' $r.File $r.Line '正则键过长（>300 字符）' }
}

# 2. 重复键
$dup = $rules | Where-Object { $_.Kind -ne 'BAD' } | Group-Object {"$($_.Kind)|$($_.Key)"} | Where-Object Count -gt 1
foreach($g in $dup){
  $first=$g.Group[0]
  $files = ($g.Group.File | Select-Object -Unique) -join ','
  $extra = ''
  if($g.Group.File -ne $first.File){ $extra = '（跨文件：' + $files + '）' }
  Add-Issue 'WARN' $first.File $first.Line ("重复规则 ×" + $g.Count + "：" + $first.Key.Substring(0,[Math]::Min(60,$first.Key.Length)) + $extra)
}

# 3. 与其他模组规则的键冲突
$otherKeys=@{}
if(Test-Path $OtherDir){
  foreach($f in Get-ChildItem $OtherDir -Recurse -Filter *.cfg){
    foreach($r in Parse-Cfg $f.FullName){
      if($r.Kind -eq 'BAD'){ continue }
      $otherKeys["$($r.Kind)|$($r.Key)"] = $f.Name
    }
  }
}
$collisions = @()
foreach($r in $rules){
  if($r.Kind -eq 'BAD'){ continue }
  $k="$($r.Kind)|$($r.Key)"
  if($otherKeys.ContainsKey($k)){ $collisions += [pscustomobject]@{File=$r.File;Line=$r.Line;Key=$r.Key;Other=$otherKeys[$k]} }
}
foreach($c in $collisions){
  Add-Issue 'WARN' $c.File $c.Line ("与现有生效规则同键，本包这条是重复劳动（" + $c.Other + "）：" + $c.Key.Substring(0,[Math]::Min(50,$c.Key.Length)))
}

# 4. 覆盖率：规则是否真的能命中日志文本
$texts = @()
if(Test-Path $Csv){
  $rows = Import-Csv $Csv
  $texts = $rows | ForEach-Object { $_.text.Replace('\n',"`n") } | Select-Object -Unique
}
$hit = @{}
if($texts.Count -gt 0){
  $exactSet=@{}; $icSet=@{}; $rxList=@()
  foreach($r in $rules){
    switch($r.Kind){
      'exact' { $exactSet[$r.Key]=$r }
      'ignorecase' { $icSet[$r.Key.ToLowerInvariant()]=$r }
      'regex' { $rxList += ,@($r,([regex]::new($r.Key,[System.Text.RegularExpressions.RegexOptions]520))) }
    }
  }
  foreach($t in $texts){
    if($exactSet.ContainsKey($t)){ $hit["$($exactSet[$t].File)#$($exactSet[$t].Line)"]=1; continue }
    if($icSet.ContainsKey($t.ToLowerInvariant())){ $hit["$($icSet[$t.ToLowerInvariant()].File)#$($icSet[$t.ToLowerInvariant()].Line)"]=1; continue }
    foreach($p in $rxList){
      if($p[1].IsMatch($t)){ $hit["$($p[0].File)#$($p[0].Line)"]=1 }
    }
  }
}
$dead = @()
foreach($r in $rules){
  if($r.Kind -eq 'BAD' -or $r.Kind -eq 'style'){ continue }
  if(-not $hit.ContainsKey("$($r.File)#$($r.Line)")){ $dead += $r }
}

# ---- 输出 ----
"规则来源目录：$RulesDir"
"解析规则总数：$($rules.Count)  （精确 $(($rules|Where-Object Kind -eq 'exact').Count) / 忽略大小写 $(($rules|Where-Object Kind -eq 'ignorecase').Count) / 正则 $(($rules|Where-Object Kind -eq 'regex').Count)）"
"对比目录：$OtherDir （另一个汉化的键 $(($otherKeys.Keys).Count) 个）"
"日志文本样本：$($texts.Count) 种"
""
"==== 问题清单 ===="
if($issues.Count -eq 0){ "未发现异常" }
else{
  $issues | Group-Object Level | ForEach-Object {
    "--- $($_.Name) ($($_.Count)) ---"
    $_.Group | Select-Object -First 40 | ForEach-Object { "  [$($_.Level)] $($_.File):$($_.Line)  $($_.Msg)" }
    if($_.Count -gt 40){ "  …… 另外还有 $($_.Count - 40) 条" }
  }
}
""
"==== 日志里从未命中的规则（疑似死规则）===="
"数量：$($dead.Count) / $($rules.Count)"
$dead | Group-Object File | ForEach-Object { "  $($_.Name)：$($_.Count) 条" }
$dead | Select-Object -First 30 | ForEach-Object { "    $($_.File):$($_.Line)  $($_.Raw.Substring(0,[Math]::Min(70,$_.Raw.Length)))" }
