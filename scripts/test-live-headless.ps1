$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\StrongholdAssistant.LiveHeadless\StrongholdAssistant.LiveHeadless.csproj'
$proc = Start-Process dotnet -ArgumentList "run --no-build --project `"$project`"" -WorkingDirectory $root -PassThru -RedirectStandardOutput (Join-Path $env:TEMP 'sa-headless.out') -RedirectStandardError (Join-Path $env:TEMP 'sa-headless.err')
try {
  $ready = $false
  1..40 | ForEach-Object {
    try { $h = Invoke-RestMethod 'http://127.0.0.1:8765/health'; $ready = $true; return } catch { Start-Sleep -Milliseconds 250 }
  }
  if (!$ready) { throw "headless service did not start`n$(Get-Content (Join-Path $env:TEMP 'sa-headless.err') -Raw)" }
  if ($h.status -ne 'ok') { throw 'health failed' }
  $state = @{
    meta = @{ gameVersion='V3_1_1'; modeId='mode_single_20'; mapId='m01'; round=1; strategyId='band_amiya'; bossId='boss_1'; enemies=@('enemy_1000_gopro_2','enemy_1007_slime'); hp=25; initialHp=25; money=20; level=1; upgradeCost=4; refreshCost=1; frozen=$false }
    shop = @{ slots=@(
      @{slot=0;kind='equipment';cardId='chess_item_1_01_e_a';tier=1;price=1;bought=$false},
      @{slot=1;kind='operator';cardId='char_4207_branch';tier=1;price=1;bought=$false},
      @{slot=2;kind='operator';cardId='char_127_estell';tier=1;price=1;bought=$false},
      @{slot=3;kind='operator';cardId='char_143_ghost';tier=1;price=1;bought=$false},
      @{slot=4;kind='operator';cardId='char_185_frncat';tier=1;price=1;bought=$false},
      @{slot=5;kind='operator';cardId='char_194_leto';tier=1;price=1;bought=$false}
    ); actions=0; buys=0; refreshes=0; roundActionsComplete=$true }
    units=@(@{zone='board';col=0;row=0;charId='char_4207_branch';tier=1;elite=$false;equipment=@()})
    bonds=@(@{productId='yan';incomplete=$false;level=0;layers=0;count=0})
    targets=@{mainCovenant='yan';secondCovenant='sargon'}
  } | ConvertTo-Json -Depth 10
  $s = Invoke-RestMethod 'http://127.0.0.1:8765/state' -Method Post -ContentType 'application/json' -Body $state
  $a = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body $state
  if ($a.status -notin @('ready','unavailable')) { throw "unexpected shop status $($a.status)" }
  $bad = $state | ConvertFrom-Json
  $bad.meta.modeId = 'mode_multi_normal'
  $b = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($bad | ConvertTo-Json -Depth 10)
  if ($b.status -ne 'unavailable' -or $b.missingInputs -notcontains 'unsupportedMode') { throw 'unsupported mode was not rejected' }
  $badVersion = $state | ConvertFrom-Json
  $badVersion.meta.gameVersion = 'V2_0'
  $c = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($badVersion | ConvertTo-Json -Depth 10)
  if ($c.status -ne 'unavailable' -or $c.missingInputs -notcontains 'unsupportedVersion') { throw 'unsupported version was not rejected' }
  $missing = $state | ConvertFrom-Json
  $missing.targets.mainCovenant = $null
  $missing.shop.slots = @()
  $missing.meta.refreshCost = $null
  $d = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($missing | ConvertTo-Json -Depth 10)
  if ($d.status -ne 'unavailable' -or $d.missingInputs -notcontains 'targetCovenant' -or $d.missingInputs -notcontains 'shopLayout') { throw 'missing input gate was not explicit' }
  Write-Output "PASS health/state/shop-advice and unsupported-mode gate ($($a.status))"
} finally { Stop-Process $proc.Id -Force -ErrorAction SilentlyContinue }
