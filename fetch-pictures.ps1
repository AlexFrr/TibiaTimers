# Downloads the TibiaWiki picture (transparent GIF) for every spell / item TibiaTimers knows,
# so they can be built into TibiaTimers.exe. Run by the release workflow.
$ErrorActionPreference = 'Continue'
$out = Join-Path $PSScriptRoot 'pics'
New-Item -ItemType Directory -Force -Path $out | Out-Null

$names = New-Object System.Collections.Generic.List[string]
foreach ($l in Get-Content (Join-Path $PSScriptRoot 'GameDbData.cs')) {
    if ($l -match '^\s*"([^"|]+)\|') { $names.Add($matches[1].Trim()) }
}
# common things on action bars that aren't timed items
$extra = @(
  'Health Potion','Strong Health Potion','Great Health Potion','Ultimate Health Potion','Supreme Health Potion',
  'Mana Potion','Strong Mana Potion','Great Mana Potion','Ultimate Mana Potion',
  'Great Spirit Potion','Ultimate Spirit Potion','Small Health Potion',
  'Sudden Death Rune','Great Fireball Rune','Avalanche Rune','Thunderstorm Rune','Stone Shower Rune',
  'Ultimate Healing Rune','Intense Healing Rune','Magic Wall Rune','Wild Growth Rune','Paralyse Rune',
  'Energy Bomb Rune','Fire Bomb Rune','Explosion Rune','Heavy Magic Missile Rune','Icicle Rune',
  'Fireball Rune','Stalagmite Rune','Soulfire Rune','Energy Wall Rune','Fire Wall Rune','Poison Wall Rune',
  'Destroy Field Rune','Disintegrate Rune','Convince Creature Rune','Chameleon Rune','Animate Dead Rune',
  'Cure Poison Rune','Light Magic Missile Rune','Poison Bomb Rune','Energy Field Rune','Fire Field Rune',
  'Holy Missile Rune','Avalanche','Sudden Death','Magic Wall','Mana Shield',
  'Stealth Ring','Might Ring','Energy Ring','Time Ring','Life Ring','Ring of Healing','Dwarven Ring','Sword Ring',
  'Club Ring','Axe Ring','Power Ring','Prismatic Ring','Ring of Blue Plasma','Ring of Green Plasma','Ring of Red Plasma',
  'Stone Skin Amulet','Amulet of Loss','Gill Necklace','Prismatic Necklace','Magma Amulet','Lightning Pendant',
  'Glacier Amulet','Terra Amulet','Sacred Tree Amulet','Bonfire Amulet','Leviathan''s Amulet','Shockwave Amulet',
  'Enchanted Theurgic Amulet','Collar of Blue Plasma','Collar of Green Plasma','Collar of Red Plasma',
  'Exercise Sword','Exercise Axe','Exercise Club','Exercise Bow','Exercise Rod','Exercise Wand',
  'Durable Exercise Sword','Lasting Exercise Sword','Dragon Ham','Brown Mushroom','Fire Mushroom','Ham','Meat',
  'Blessed Wooden Stake','Obsidian Knife','Rope','Shovel','Pick','Machete','Scythe'
)
foreach ($e in $extra) { if (-not $names.Contains($e)) { $names.Add($e) } }

function Safe([string]$s) { (($s.ToCharArray() | ForEach-Object { if ([char]::IsLetterOrDigit($_)) { $_ } else { '_' } }) -join '').ToLowerInvariant() }

$api = 'https://tibia.fandom.com/api.php?format=json&action=query&redirects=1&prop=imageinfo&iiprop=url&titles='
$headers = @{ 'User-Agent' = 'TibiaTimers-build (github.com/AlexFrr/TibiaTimers)'; 'Accept' = 'image/gif,image/png;q=0.9,*/*;q=0.1' }
$ok = 0; $miss = @()
for ($i = 0; $i -lt $names.Count; $i += 40) {
    # up to 40 files per API call
    $chunk = $names[$i..([Math]::Min($i + 39, $names.Count - 1))]
    $titles = ($chunk | ForEach-Object { 'File:' + ($_ -replace ' ', '_') + '.gif' }) -join '|'
    try { $r = Invoke-RestMethod -Uri ($api + [Uri]::EscapeDataString($titles)) -Headers $headers }
    catch { Write-Host "API error: $_"; continue }
    $norm = @{}; $redir = @{}; $urls = @{}
    foreach ($x in @($r.query.normalized)) { if ($x) { $norm[$x.from] = $x.to } }
    foreach ($x in @($r.query.redirects)) { if ($x) { $redir[$x.from] = $x.to } }
    foreach ($p in $r.query.pages.PSObject.Properties) {
        $pg = $p.Value
        if ($pg.imageinfo) { $urls[$pg.title] = $pg.imageinfo[0].url }
    }
    foreach ($n in $chunk) {
        $t = 'File:' + ($n -replace ' ', '_') + '.gif'
        if ($norm.ContainsKey($t)) { $t = $norm[$t] }
        if ($redir.ContainsKey($t)) { $t = $redir[$t] }
        $u = $urls[$t]
        if (-not $u) { $miss += $n; continue }
        if ($u -notmatch 'format=original') { $u += $(if ($u.Contains('?')) { '&' } else { '?' }) + 'format=original' }
        $file = Join-Path $out ((Safe $n) + '.gif')
        try {
            Invoke-WebRequest -Uri $u -Headers $headers -OutFile $file
            $b = [IO.File]::ReadAllBytes($file)
            if ($b.Length -lt 6 -or [Text.Encoding]::ASCII.GetString($b, 0, 3) -ne 'GIF') { Remove-Item $file; $miss += "$n (not a GIF)"; continue }
            $ok++
        } catch { $miss += "$n ($_)" }
    }
}
Write-Host "Pictures: $ok downloaded"
if ($miss.Count) { Write-Host ("Missing: " + ($miss -join ', ')) }
