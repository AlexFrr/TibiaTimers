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
  'Holy Missile Rune','Avalanche','Sudden Death','Magic Wall',
  'Stealth Ring','Might Ring','Energy Ring','Time Ring','Life Ring','Ring of Healing','Dwarven Ring','Sword Ring',
  'Club Ring','Axe Ring','Power Ring','Prismatic Ring','Ring of Blue Plasma','Ring of Green Plasma','Ring of Red Plasma',
  'Stone Skin Amulet','Amulet of Loss','Gill Necklace','Prismatic Necklace','Magma Amulet','Lightning Pendant',
  'Glacier Amulet','Terra Amulet','Sacred Tree Amulet','Bonfire Amulet','Leviathan''s Amulet','Shockwave Amulet',
  'Enchanted Theurgic Amulet','Collar of Blue Plasma','Collar of Green Plasma','Collar of Red Plasma',
  'Exercise Sword','Exercise Axe','Exercise Club','Exercise Bow','Exercise Rod','Exercise Wand',
  'Durable Exercise Sword','Lasting Exercise Sword','Dragon Ham','Brown Mushroom','Fire Mushroom','Ham','Meat',
  'Rotworm Stew','Hydra Tongue Salad','Roasted Dragon Wings','Tropical Fried Terrorbird','Banana Chocolate Shake',
  'Veggie Casserole','Filled Jalapeno Peppers','Blessed Steak','Northern Fishburger','Carrot Cake','Demonic Candy Ball',
  'Sweet Mangonaise Elixir','Svargrond Salmon Filet','Delicatessen Salad','Chilli Con Carniphila','Consecrated Beef',
  'Overcooked Noodles','Strawberry Cupcake','Blueberry Cupcake','Lemon Cupcake','Cream Cake','Ice Cream Cone',
  'Blessed Wooden Stake','Obsidian Knife','Rope','Shovel','Pick','Machete','Scythe',
  # default pictures for city / element / boss buttons (Pictures page)
  'Elf','Mummy','Amazon','Bandit','Ancient Scarab','Hero','Dwarf Miner','Faun','Lost Basher','Feral Sphinx','Dwarf Guard','Ogre Brute',
  'Pirate Cutthroat','Naga Warrior','Kongra','Glooth Golem','Guzzlemaw','Barbarian Brutetamer','Minotaur','Swamp Troll','Yalahari (NPC)','Draken Elite',
  'Grand Master Oberon','Timira the Many-Headed','Drume','Lion Commander','The Moonsnow Magnolia','Mitmah Vanguard','King Tibianus','Medusa','Eremo','Hellflayer','Draken Warmaster','Timira',
  'Fire','Ice Explosion Effect','Poison Effect 3','Energy Effect','Holy Effect','Death Effect','Blood Effect','Life Drain Icon','Mana Drain Icon'
)
foreach ($e in $extra) { if (-not $names.Contains($e)) { $names.Add($e) } }

function Safe([string]$s) { (($s.ToCharArray() | ForEach-Object { if ([char]::IsLetterOrDigit($_)) { $_ } else { '_' } }) -join '').ToLowerInvariant() }

$api = 'https://tibia.fandom.com/api.php?format=json&action=query&redirects=1&prop=imageinfo&iiprop=url&titles='
$headers = @{ 'User-Agent' = 'TibiaTimers-build (github.com/AlexFrr/TibiaTimers)'; 'Accept' = 'image/gif,image/png;q=0.9,*/*;q=0.1' }
function Get-Retry([string]$uri, [string]$outFile) {
    # the wiki often answers 503 for a moment - try again a few times
    for ($try = 1; $try -le 6; $try++) {
        try {
            if ($outFile) { Invoke-WebRequest -Uri $uri -Headers $headers -OutFile $outFile -UseBasicParsing; return $true }
            else { return Invoke-RestMethod -Uri $uri -Headers $headers }
        } catch { Start-Sleep -Seconds ([Math]::Min(20, 2 * $try)) }
    }
    if ($outFile) { return $false } else { return $null }
}

function Test-Picture([string]$file) {
    if (-not (Test-Path $file)) { return $false }
    $b = [IO.File]::ReadAllBytes($file)
    if ($b.Length -lt 8) { return $false }
    $gif = [Text.Encoding]::ASCII.GetString($b, 0, 3) -eq 'GIF'
    $png = $b[0] -eq 0x89 -and $b[1] -eq 0x50 -and $b[2] -eq 0x4E -and $b[3] -eq 0x47
    return ($gif -or $png)
}

function Save-Url([string]$u, [string]$file) {
    if ($u -notmatch 'format=original') { $u += $(if ($u.Contains('?')) { '&' } else { '?' }) + 'format=original' }
    if ((Get-Retry $u $file) -and (Test-Picture $file)) { return $true }
    if (Test-Path $file) { Remove-Item $file }
    return $false
}

# direct file url for one title, "" if none
function File-Url([string]$fileTitle) {
    $r = Get-Retry ('https://tibia.fandom.com/api.php?format=json&action=query&redirects=1&prop=imageinfo&iiprop=url&titles=' + [Uri]::EscapeDataString($fileTitle)) $null
    if (-not $r) { return '' }
    foreach ($p in $r.query.pages.PSObject.Properties) { if ($p.Value.imageinfo) { return $p.Value.imageinfo[0].url } }
    return ''
}

# the main picture of a wiki page (for names whose file isn't simply "<Name>.gif")
function Page-Url([string]$page) {
    $r = Get-Retry ('https://tibia.fandom.com/api.php?format=json&action=query&redirects=1&prop=pageimages&piprop=original&titles=' + [Uri]::EscapeDataString($page)) $null
    if (-not $r) { return '' }
    foreach ($p in $r.query.pages.PSObject.Properties) { if ($p.Value.original) { return $p.Value.original.source } }
    return ''
}

$ok = 0; $miss = @(); $script:fetched = $false
foreach ($n in $names) {
    $file = Join-Path $out ((Safe $n) + '.gif')
    if (Test-Picture $file) { $ok++; continue } # already saved in the repo
    $script:fetched = $true
    $done = $false
    foreach ($ft in @("File:$($n -replace ' ', '_').gif", "File:$($n -replace ' ', '_').png", "File:$($n -replace ' ', '_')_Icon.gif")) {
        $u = File-Url $ft
        if ($u -and (Save-Url $u $file)) { $done = $true; break }
    }
    if (-not $done) {
        $u = Page-Url $n
        if ($u -and (Save-Url $u $file)) { $done = $true }
    }
    if (-not $done) {
        # last try: search the wiki's files for the name and take the closest picture
        $r = Get-Retry ('https://tibia.fandom.com/api.php?format=json&action=query&list=search&srnamespace=6&srlimit=10&srsearch=' + [Uri]::EscapeDataString($n)) $null
        $words = ($n.ToLowerInvariant() -split '[^a-z0-9]+') | Where-Object { $_.Length -gt 0 }
        if ($r) {
            foreach ($hit in $r.query.search) {
                $t = $hit.title
                if ($t -notmatch '\.(gif|png)$') { continue }
                # only the same name (maybe with "Icon"/"Spell" added) - never a different thing that shares a word
                $base = ($t -replace '^File:', '' -replace '\.(gif|png)$', '').ToLowerInvariant() -replace '_', ' '
                $base = ($base -replace ' (icon|spell)$', '').Trim()
                if ($base -ne $n.ToLowerInvariant()) { continue }
                $u = File-Url $t
                if ($u -and (Save-Url $u $file)) { $done = $true; Write-Host "  $n -> $t"; break }
            }
            if (-not $done) { Write-Host ("  " + $n + " search hits: " + (($r.query.search | ForEach-Object { $_.title }) -join ' | ')) }
        }
    }
    if ($done) { $ok++ } else { $miss += $n }
}
Write-Host "Pictures: $ok downloaded"
if ($miss.Count) { Write-Host ("Missing: " + ($miss -join ', ')) }

# keep newly downloaded pictures in the repo, so later builds don't depend on TibiaWiki being up
if ($script:fetched -and $env:GITHUB_ACTIONS) {
    git config user.name "github-actions"
    git config user.email "github-actions@users.noreply.github.com"
    git add pics
    git diff --cached --quiet
    if ($LASTEXITCODE -ne 0) { git commit -m "Save TibiaWiki pictures [skip ci]" -q; git push -q; Write-Host "Saved new pictures to the repo" }
}
