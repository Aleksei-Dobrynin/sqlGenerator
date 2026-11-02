# Clean-arch verification harness: generate -> SQL check -> dotnet build -> tsc.
# Exit code: 0 = all green, 1..N = number of failed stages, 100 = infrastructure failure
# (generator crashed / incomplete output / bad paths).
# NOTE: parallel runs need unique -Gen (separate git worktree: dotnet run builds into its bin/obj)
# and unique -Work (temp dir that is wiped on every run).
param(
    [string]$Gen          = (Split-Path (Split-Path $PSScriptRoot)),
    [string]$Ref          = 'D:\Practice\core_clean_arch_template',
    [string]$Sql          = (Join-Path $PSScriptRoot 'fixture.sql'),
    [string]$Work         = (Join-Path $env:TEMP 'sqlgen-clean-arch-verify'),
    [string]$TemplatesRef = ''
)
$ErrorActionPreference = 'Stop'
# Any uncaught terminating error (missing dotnet/node, New-Item/Copy-Item/Set-Content failures) is INFRA, not a stage failure
trap { Write-Host "INFRA FAIL: $_"; exit 100 }

# Make all paths absolute (relative paths would break after Push-Location)
$Gen  = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Gen)
$Ref  = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Ref)
$Work = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Work)
$Sql  = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Sql)

function Stop-Infra([string]$msg) { Write-Host "INFRA FAIL: $msg"; exit 100 }

# Safety: $Work is wiped on every run, never let it point into the reference or generator repo
foreach ($protected in @($Ref, $Gen)) {
    $p = $protected.TrimEnd('\') + '\'
    if (($Work.TrimEnd('\') + '\').StartsWith($p, [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Infra "Work dir '$Work' is inside '$protected'"
    }
}
if (-not (Test-Path $Sql)) { Stop-Infra "SQL file not found: $Sql" }
if (-not (Test-Path (Join-Path $Ref 'new_frontend_boilerplate\node_modules\typescript\bin\tsc'))) { Stop-Infra "tsc not found in reference: $Ref" }
if (-not (Test-Path (Join-Path $Ref 'new_backend_boilerplate'))) { Stop-Infra "Reference not found: $Ref" }

$out   = Join-Path $Work 'out'
$be    = Join-Path $Work 'backend'
$fe    = Join-Path $Work 'frontend'
$refFe = Join-Path $Ref 'new_frontend_boilerplate'
$fail  = 0

foreach ($d in @($out, $be, $fe)) { if (Test-Path $d) { Remove-Item -Recurse -Force $d } }

# --- 1. Generation (cwd = generator repo: the templates dir is resolved from cwd, Program.cs) ---
$genArgs = @('run', '--no-launch-profile', '--project', (Join-Path $Gen 'SQLFileGenerator.csproj'), '--',
             '--sql', $sql, '--output', $out, '--preset', 'clean-arch')
if ($TemplatesRef) { $genArgs += @('--templates-ref', $TemplatesRef) }
Push-Location $Gen
$prevEap = $ErrorActionPreference
$ErrorActionPreference = 'Continue'   # PS 5.1: stderr of native exe under 2>&1 must not throw
try { $genOut = (& dotnet @genArgs 2>&1 | ForEach-Object { "$_" }) -join "`n"; $genExit = $LASTEXITCODE }
finally { $ErrorActionPreference = $prevEap; Pop-Location }
# Anchored generator diagnostics (Program.cs, Generator.cs:293/381, Parser.cs:95); the engine prints them and continues
$genErrRe = '(?m)^(An error occurred:|Inner exception:|SQL script file not found|Templates directory not found|Preset .* not found|No tables were parsed|Error in template:|Error rendering template|WARNING: )'
$entities = @()
if (Test-Path $out) { $entities = @(Get-ChildItem $out -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Backend') }) }
# Known limitation: block comments and EntityName collisions are not accounted for in this count
$tableCount = ([regex]::Matches((Get-Content -Raw $Sql), '(?im)^\s*CREATE\s+TABLE')).Count
if ($genExit -ne 0 -or ($genOut | Out-String) -cmatch $genErrRe -or $entities.Count -ne $tableCount) {
    Write-Host $genOut
    Stop-Infra "generator failed or incomplete output (exit=$genExit, entities=$($entities.Count), CREATE TABLE=$tableCount)"
}
$genOut -split "`n" | Where-Object { $_ -like 'Templates:*' } | ForEach-Object { Write-Host $_ }
Write-Host ('Entities: ' + (($entities | ForEach-Object { $_.Name }) -join ', '))

# --- 2. SQL: dangling commas (B-6); the whole stage counts as ONE failure ---
$sqlBad = 0
Get-ChildItem $out -Recurse -Filter '*Repository.cs' | ForEach-Object {
    $text = Get-Content -Raw $_.FullName
    if ($text -cmatch ',\s*\r?\n\s*(WHERE|FROM)\b') {
        Write-Host "SQL FAIL: dangling comma in $($_.Name)"
        $sqlBad++
    }
}
if ($sqlBad -gt 0) { $fail++ } else { Write-Host 'SQL OK' }

# --- 3. Backend: copy of the reference + generated code + dotnet build ---
robocopy (Join-Path $Ref 'new_backend_boilerplate') $be /E /XD bin obj tests .git /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Stop-Infra 'robocopy failed' }
$map = [ordered]@{
    'Domain'       = 'src\Template_v1.Domain\Entities\Generated'
    'DTOs'         = 'src\Template_v1.Application\DTOs\Generated'
    'Interfaces'   = 'src\Template_v1.Application\Interfaces\Generated'
    'Services'     = 'src\Template_v1.Application\Services\Generated'
    'Validators'   = 'src\Template_v1.Application\Validators\Generated'
    'Repositories' = 'src\Template_v1.Infrastructure\Persistence\Repositories\Generated'
    'Controllers'  = 'src\Template_v1.API\Controllers\Generated'
}
foreach ($e in $entities) {
    foreach ($k in $map.Keys) {
        $src = Join-Path $e.FullName "Backend\$k"
        if (Test-Path $src) {
            $dst = Join-Path $be $map[$k]
            New-Item -ItemType Directory -Force $dst | Out-Null
            Copy-Item (Join-Path $src '*') $dst -Force -Recurse
        }
    }
}
dotnet build (Join-Path $be 'src\Template_v1.API\Template_v1.API.csproj') -nologo '-clp:ErrorsOnly'
if ($LASTEXITCODE -ne 0) { Write-Host 'BACKEND FAIL'; $fail++ } else { Write-Host 'BACKEND OK' }

# --- 4. Frontend: layout + tsc using the reference tsconfig settings ---
foreach ($e in $entities) {
    $n = $e.Name
    $f = Join-Path $e.FullName 'Frontend'
    if (-not (Test-Path $f)) { continue }
    $pairs = @(
        @('Api',              "src\api\$n"),
        @('Types',            "src\constants\DataModels\$n"),
        @("${n}ListView",     "src\features\$n\${n}ListView"),
        @("${n}AddEditView",  "src\features\$n\${n}AddEditView")
    )
    foreach ($p in $pairs) {
        $src = Join-Path $f $p[0]
        if (Test-Path $src) {
            $dst = Join-Path $fe $p[1]
            New-Item -ItemType Directory -Force $dst | Out-Null
            Copy-Item (Join-Path $src '*') $dst -Force -Recurse
        }
    }
}
$feU  = $fe.Replace('\', '/')
$refU = $refFe.Replace('\', '/')
$tsconfig = @"
{
  "compilerOptions": {
    "target": "ES2022", "useDefineForClassFields": true, "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext", "skipLibCheck": true,
    "types": ["$refU/node_modules/vite/client"], "typeRoots": ["$refU/node_modules/@types"],
    "moduleResolution": "bundler", "allowImportingTsExtensions": true, "verbatimModuleSyntax": true,
    "moduleDetection": "force", "noEmit": true, "jsx": "react-jsx",
    "strict": true, "noUnusedLocals": true, "noUnusedParameters": true, "erasableSyntaxOnly": true,
    "noFallthroughCasesInSwitch": true, "noUncheckedSideEffectImports": true,
    "baseUrl": "$refU/src",
    "paths": {
      "@/*": ["./*"],
      "@features/*": ["$feU/src/features/*", "features/*"],
      "@api/*": ["$feU/src/api/*", "api/*"],
      "@constants/*": ["$feU/src/constants/*", "constants/*"],
      "@stores/*": ["stores/*"], "@themes/*": ["themes/*"], "@layouts/*": ["layouts/*"],
      "@ui-kit": ["ui-kit/index.ts"], "@ui-kit/*": ["ui-kit/*"],
      "react": ["$refU/node_modules/@types/react"], "react/*": ["$refU/node_modules/@types/react/*"],
      "react-dom": ["$refU/node_modules/@types/react-dom"], "react-dom/*": ["$refU/node_modules/@types/react-dom/*"],
      "*": ["$refU/node_modules/*", "$refU/node_modules/@types/*"]
    }
  },
  "include": ["src"]
}
"@
Set-Content -Path (Join-Path $fe 'tsconfig.json') -Value $tsconfig -Encoding UTF8
node (Join-Path $refFe 'node_modules\typescript\bin\tsc') -p (Join-Path $fe 'tsconfig.json') --pretty false
if ($LASTEXITCODE -ne 0) { Write-Host 'FRONTEND FAIL'; $fail++ } else { Write-Host 'FRONTEND OK' }

Write-Host "TOTAL FAILURES: $fail"
exit $fail
