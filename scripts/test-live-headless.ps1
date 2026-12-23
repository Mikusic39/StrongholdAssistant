$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\StrongholdAssistant.LiveHeadless\StrongholdAssistant.LiveHeadless.csproj'
$proc = Start-Process dotnet -ArgumentList "run --no-build --project `"$project`"" -WorkingDirectory $root -PassThru -RedirectStandardOutput (Join-Path $env:TEMP 'sa-headless.out') -RedirectStandardError (Join-Path $env:TEMP 'sa-headless.err')
try {
  $ready = $false
  for ($i = 0; $i -lt 40; $i++) {
    try { $h = Invoke-RestMethod 'http://127.0.0.1:8765/health'; $ready = $true; break } catch { Start-Sleep -Milliseconds 250 }
  }
  if (!$ready) { throw "headless service did not start`n$(Get-Content (Join-Path $env:TEMP 'sa-headless.err') -Raw)" }
  if ($h.status -ne 'ok') { throw 'health failed' }

  # 与 AL fork src/guidance/canonical.ts 输出同形的 CanonicalLiveState + 可选 context 扩展
  $state = @{
    schemaVersion = '1'
    meta = @{
      gameVersion='V3_1_1'; modeId='mode_single_20'; mapId='act3autochess_m01'; round=1
      hp=25; initialHp=25; deployCap=8; gold=20; level=1; price=4
      strategyId='band_amiya'; bossId='enemy_9013_acstmk'
    }
    units = @{
      board = @(@{ uid=101; charId='char_4207_branch'; name='branch'; x=2; y=4; dir=1; elite=$false; items=@(); itemElites=@() })
      bench = @()
    }
    summons = @()
    bonds = @(@{ id='yanShip'; count=0; tier=0; layers=0; active=$false }, @{ id='preciShip'; count=0; tier=0; layers=0; active=$false })
    shop = @()
    history = @()
    context = @{
      targets = @{ mainCovenant='yan'; secondCovenant='preci' }
      shopSlots = @(
        @{ slot=0; kind='equipment'; cardId='chess_item_1_01_e_a'; tier=1; price=1; bought=$false },
        @{ slot=1; kind='operator'; cardId='char_4207_branch'; tier=1; price=1; bought=$false },
        @{ slot=2; kind='operator'; cardId='char_127_estell'; tier=1; price=1; bought=$false },
        @{ slot=3; kind='operator'; cardId='char_143_ghost'; tier=1; price=1; bought=$false },
        @{ slot=4; kind='operator'; cardId='char_185_frncat'; tier=1; price=1; bought=$false },
        @{ slot=5; kind='operator'; cardId='char_194_leto'; tier=1; price=1; bought=$false }
      )
      actions=0; buys=0; refreshes=0; roundActionsComplete=$true; refreshCost=1; frozen=$false
      enemies=@('enemy_1000_gopro_2','enemy_1007_slime')
      losses=@(); leaks=@()
    }
  } | ConvertTo-Json -Depth 12

  $s = Invoke-RestMethod 'http://127.0.0.1:8765/state' -Method Post -ContentType 'application/json' -Body $state
  $a = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body $state
  if ($a.status -ne 'ready') { throw "expected ready, got $($a.status): $($a.missingInputs -join ',')" }
  if ($a.missingInputs -contains 'secondaryCovenant' -or $a.missingInputs -contains 'deployCap' -or $a.missingInputs -contains 'boss') { throw 'canonical mapping regression' }
  $disabled = $state | ConvertFrom-Json
  $disabled.bonds[1] | Add-Member -NotePropertyName incomplete -NotePropertyValue $true
  $off = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($disabled | ConvertTo-Json -Depth 12)
  if ($off.missingInputs -notcontains 'secondaryCovenant') { throw 'explicit incomplete was ignored' }

  $bad = $state | ConvertFrom-Json
  $bad.meta.modeId = 'mode_multi_normal'
  $b = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($bad | ConvertTo-Json -Depth 12)
  if ($b.status -ne 'unavailable' -or $b.missingInputs -notcontains 'unsupportedMode') { throw 'unsupported mode was not rejected' }

  $badVersion = $state | ConvertFrom-Json
  $badVersion.meta.gameVersion = 'V2_0'
  $c = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($badVersion | ConvertTo-Json -Depth 12)
  if ($c.status -ne 'unavailable' -or $c.missingInputs -notcontains 'unsupportedVersion') { throw 'unsupported version was not rejected' }

  $missing = $state | ConvertFrom-Json
  $missing.context.targets.mainCovenant = $null
  $missing.context.shopSlots = @()
  $missing.context.refreshCost = $null
  $d = Invoke-RestMethod 'http://127.0.0.1:8765/shop-advice' -Method Post -ContentType 'application/json' -Body ($missing | ConvertTo-Json -Depth 12)
  if ($d.status -ne 'unavailable' -or $d.missingInputs -notcontains 'targetCovenant' -or $d.missingInputs -notcontains 'shopLayout') { throw 'missing input gate was not explicit' }

  Write-Output "PASS AL-shaped canonical state -> shop-advice ($($a.status)); mode/version/missing gates OK"
} finally { Stop-Process $proc.Id -Force -ErrorAction SilentlyContinue }
