# l10n-check.ps1 —— 离线校验 CommonMods_CN 规则：模拟 LC_Chinese_Project 的解析与替换，不改动游戏
param(
  [string]$CfgDir = 'C:\Users\18900\Doubao\chats\2026-12-25\new-chat\CommonMods_CN\BepInEx\config\V81TestChn\custom-translations',
  [string]$Csv    = 'D:\Mods\R2\LethalCompany\profiles\V81_Yz_Wesleys_Moons\BepInEx\plugins\Aueser-LC_Chinese_Project\V81TestChn\logs\untranslated-texts.csv',
  [switch]$ShowAll
)
$ErrorActionPreference = 'Stop'

function Unescape-Value([string]$s) {
  if ($s.IndexOf('\') -lt 0) { return $s }
  $sb = New-Object System.Text.StringBuilder
  $pend = $false
  foreach ($c in $s.ToCharArray()) {
    if (-not $pend) {
      if ($c -eq '\') { $pend = $true } else { [void]$sb.Append($c) }
      continue
    }
    switch ($c) {
      'n' { [void]$sb.Append([char]10) }
      'r' { [void]$sb.Append([char]13) }
      't' { [void]$sb.Append([char]9) }
      default { [void]$sb.Append('\'); [void]$sb.Append($c) }
    }
    $pend = $false
  }
  if ($pend) { [void]$sb.Append('\') }
  return $sb.ToString()
}
function Unescape-Pattern([string]$s) {
  if ($s.IndexOf('\') -lt 0) { return $s }
  $sb = New-Object System.Text.StringBuilder
  $pend = $false
  foreach ($c in $s.ToCharArray()) {
    if (-not $pend) {
      if ($c -eq '\') { $pend = $true } else { [void]$sb.Append($c) }
      continue
    }
    if ($c -eq '=' -or $c -eq '\' -or $c -eq '|') { [void]$sb.Append($c) }
    else { [void]$sb.Append('\'); [void]$sb.Append($c) }
    $pend = $false
  }
  if ($pend) { [void]$sb.Append('\') }
  return $sb.ToString()
}
function Find-Sep([string]$s, [char]$sep) {
  $i = 0
  while ($i -lt $s.Length) {
    if ($s[$i] -eq '\') { $i += 2; continue }
    if ($s[$i] -eq $sep) { return $i }
    $i++
  }
  return -1
}

$opts = [System.Text.RegularExpressions.RegexOptions]::CultureInvariant -bor [System.Text.RegularExpressions.RegexOptions]::Compiled
$exact = @{}; $regexRules = New-Object System.Collections.Generic.List[object]; $styleCount = 0; $bad = @()
foreach ($f in (Get-ChildItem $CfgDir -Filter *.cfg | Sort-Object Name)) {
  foreach ($raw in [System.IO.File]::ReadAllLines($f.FullName)) {
    $line = $raw
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $t = $line.Trim()
    if ($t.StartsWith('#')) { continue }
    $sep = Find-Sep $line ([char]'=')
    if ($sep -le 0) { continue }
    $k = $line.Substring(0, $sep).Trim()
    $v = Unescape-Value ($line.Substring($sep + 1))
    if ($k.StartsWith('style:')) { $styleCount++; continue }
    if ($k.StartsWith('regex:') -or $k.StartsWith('r:')) {
      $pat = Unescape-Pattern ($(if ($k.StartsWith('regex:')) { $k.Substring(6) } else { $k.Substring(2) }).Trim())
      try {
        $re = New-Object System.Text.RegularExpressions.Regex $pat, $opts, ([TimeSpan]::FromMilliseconds(520))
        $regexRules.Add([pscustomobject]@{ File = $f.Name; Pattern = $pat; Replacement = $v; Regex = $re })
      } catch { $bad += "$($f.Name) 正则无效: $pat  -> $($_.Exception.Message)" }
      continue
    }
    if ($k.StartsWith('ignorecase:') -or $k.StartsWith('i:')) {
      $kk = if ($k.StartsWith('ignorecase:')) { $k.Substring(11) } else { $k.Substring(2) }
      $exact[(Unescape-Pattern $kk.Trim()).ToLowerInvariant()] = $v
      continue
    }
    $exact[(Unescape-Pattern $k).ToLowerInvariant()] = $v
  }
}

function Translate([string]$text) {
  $hit = $false; $out = $text
  $key = $out.Trim().ToLowerInvariant()
  if ($exact.ContainsKey($key)) { $out = $exact[$key]; $hit = $true }
  foreach ($r in $regexRules) {
    if ($r.Regex.IsMatch($out)) { $out = $r.Regex.Replace($out, $r.Replacement); $hit = $true }
  }
  [pscustomobject]@{ Hit = $hit; Text = $out }
}

"规则统计: 精确/忽略大小写 $($exact.Count) 条, 正则 $($regexRules.Count) 条, 样式 $styleCount 条"
if ($bad.Count) { "无效正则:"; $bad | ForEach-Object { "  $_" } }

$rows = Import-Csv $Csv
# 导出 CSV 时把真实换行写成了字面 \n，这里还原成游戏内真实文本
$targets = $rows | Where-Object { $_.text -match '[A-Za-z]' } | ForEach-Object {
  [pscustomobject]@{ text = (Unescape-Value $_.text) }
} | Group-Object text
$changed = 0; $samples = New-Object System.Collections.Generic.List[string]
foreach ($g in $targets) {
  $r = Translate $g.Name
  if ($r.Hit) {
    $changed++
    if ($samples.Count -lt 12 -or $ShowAll) { $samples.Add(($g.Name -replace "`r?`n", '\n') + "`n     => " + ($r.Text -replace "`r?`n", '\n')) }
  }
}
"日志中可被本包改写的不同文本: $changed / $($targets.Count)"
""
"按规则命中数（正则）:"
foreach ($r in $regexRules) {
  $n = 0
  foreach ($g in $targets) { if ($r.Regex.IsMatch($g.Name)) { $n++ } }
  '{0,5} | {1,-32} | {2}' -f $n, $r.File.Replace('CommonMods_CN-',''), ($r.Pattern.Substring(0, [Math]::Min(60, $r.Pattern.Length)))
}
""
"样例:"
$samples | ForEach-Object { $_ }
