# Clean-arch verification harness: generate -> SQL check -> dotnet build -> tsc -> route/permission consistency
# -> vitest (generated store tests) -> eslint (reference config, warnings fail).
# Exit code: 0 = all green, 1..N = number of failed stages, 100 = infrastructure failure
# (generator crashed / incomplete output / bad paths).
# NOTE: parallel runs need unique -Gen (separate git worktree: dotnet run builds into its bin/obj)
# and unique -Work (temp dir; its subfolders out, backend, frontend, frontend-run are removed on every run).
# -Work must be missing, empty or a dir created by this harness (marker file .sqlgen-verify-work), otherwise INFRA.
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

# Safety: the subfolders out, backend, frontend, frontend-run of $Work are removed on every run (other content of
# $Work is kept); never let $Work point into the reference or generator repo
foreach ($protected in @($Ref, $Gen)) {
    $p = $protected.TrimEnd('\') + '\'
    if (($Work.TrimEnd('\') + '\').StartsWith($p, [System.StringComparison]::OrdinalIgnoreCase)) {
        Stop-Infra "Work dir '$Work' is inside '$protected'"
    }
}
# Safety: never a drive root or the user's home dir as $Work (even with a marker file)
$workNorm = $Work.TrimEnd('\')
foreach ($forbidden in @([System.IO.Path]::GetPathRoot($Work), $HOME, $env:USERPROFILE)) {
    if ($forbidden -and $workNorm -ieq $forbidden.TrimEnd('\')) { Stop-Infra "Work dir '$Work' is a drive root or the home dir; pass a dedicated -Work" }
}
# Safety (M-3): an existing non-empty $Work is used only if it carries the marker file written by this harness,
# so a mistyped -Work (a project or home folder) is never touched. Old work dirs from before the marker give INFRA.
$workMarker = Join-Path $Work '.sqlgen-verify-work'
if (Test-Path -LiteralPath $Work) {
    if (-not (Test-Path -LiteralPath $Work -PathType Container)) { Stop-Infra "Work path '$Work' is a file, not a directory" }
    $workHasItems = @(Get-ChildItem -LiteralPath $Work -Force | Select-Object -First 1).Count -gt 0
    if ($workHasItems -and -not (Test-Path -LiteralPath $workMarker -PathType Leaf)) {
        Stop-Infra "Work dir '$Work' is not empty and has no marker file '.sqlgen-verify-work' (not created by this harness): if this is an old harness work dir, delete it; otherwise pass a new -Work."
    }
}
# New-Item has no -LiteralPath in PS 5.1; its -Path is taken literally ('[1]' in a name works, checked)
New-Item -ItemType Directory -Force -Path $Work | Out-Null
Set-Content -LiteralPath $workMarker -Encoding ASCII -Value 'Work dir of tools/verify-clean-arch/verify.ps1: out, backend, frontend, frontend-run are removed on every run.'
if (-not (Test-Path $Sql)) { Stop-Infra "SQL file not found: $Sql" }
if (-not (Test-Path (Join-Path $Ref 'new_frontend_boilerplate\node_modules\typescript\bin\tsc'))) { Stop-Infra "tsc not found in reference: $Ref" }
if (-not (Test-Path (Join-Path $Ref 'new_backend_boilerplate'))) { Stop-Infra "Reference not found: $Ref" }
if (-not (Test-Path (Join-Path $Ref 'new_frontend_boilerplate\node_modules\vitest\vitest.mjs'))) { Stop-Infra "vitest not found in reference: $Ref" }
if (-not (Test-Path (Join-Path $Ref 'new_frontend_boilerplate\node_modules\eslint\bin\eslint.js'))) { Stop-Infra "eslint not found in reference: $Ref" }
# Node >= 20.11: the vitest config copy uses import.meta.dirname (stage 6)
$nodeVer = "$(& node --version)".Trim()
if ($nodeVer -notmatch '^v(\d+)\.(\d+)\.') { Stop-Infra "cannot read node version: '$nodeVer'" }
if ([int]$Matches[1] -lt 20 -or ([int]$Matches[1] -eq 20 -and [int]$Matches[2] -lt 11)) { Stop-Infra "node >= 20.11 required, found $nodeVer" }

$out   = Join-Path $Work 'out'
$be    = Join-Path $Work 'backend'
$fe    = Join-Path $Work 'frontend'
$refFe = Join-Path $Ref 'new_frontend_boilerplate'
$feRun = Join-Path $Work 'frontend-run'
$fail  = 0

# frontend-run\node_modules is a junction to the reference node_modules: remove the link FIRST (rmdir without /s
# deletes only the link). Remove-Item -Recurse in PS 5.1 may walk into a junction and wipe the reference.
# Called here (leftover of an older run) and in the finally of stages 6-7 (no junction is left in $Work after a run).
function Remove-FeRunJunction {
    $nm = Join-Path $feRun 'node_modules'
    if (Test-Path -LiteralPath $nm) {
        cmd /c rmdir "$nm"
        if (Test-Path -LiteralPath $nm) { Stop-Infra "cannot remove junction $nm" }
    }
}
if (Test-Path -LiteralPath $feRun) {
    Remove-FeRunJunction
    Remove-Item -LiteralPath $feRun -Recurse -Force
}
foreach ($d in @($out, $be, $fe)) { if (Test-Path -LiteralPath $d) { Remove-Item -LiteralPath $d -Recurse -Force } }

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
      "chai": ["$refU/node_modules/@types/chai"],
      "*": ["$refU/node_modules/@types/*", "$refU/node_modules/*"]
    }
  },
  "include": ["src"]
}
"@
Set-Content -Path (Join-Path $fe 'tsconfig.json') -Value $tsconfig -Encoding UTF8
node (Join-Path $refFe 'node_modules\typescript\bin\tsc') -p (Join-Path $fe 'tsconfig.json') --pretty false
if ($LASTEXITCODE -ne 0) { Write-Host 'FRONTEND FAIL'; $fail++ } else { Write-Host 'FRONTEND OK' }

# --- 5. CONSISTENCY (Q-38): one route X per entity across all generated files; the whole stage counts as ONE failure ---
# String literals are not checked by the compiler: a drifted copy of the route expression shows up only at runtime (403/404).
# X = [Route("api/X")] of the controller. Rules per entity:
#   Frontend/**/*.ts(x) (the folder is required): every literal '/api...' is '/api/X' or '/api/X/...'; every '/user/...'
#     is '/user/X' or '/user/X/...'; at least one literal of each kind exists (no vacuous pass).
#     No parent/child exception: cross-entity calls go through imported hooks (@api/<Other>/...), whose literals
#     are checked in the other entity's own folder. A cross-entity path literal is reported on purpose.
#   Backend/**/*.cs: every RequirePermission("Y.<action>") has Y = X (at least one must exist).
#   Integration/*_migration.sql: every seed row has code 'X.<action>' and resource 'X'; it seeds every controller code.
#   Integration/*_frontend.tsx.txt: relative route paths are 'X' or 'X/...' ('X', 'X/create', 'X/:id/edit' present);
#     '/user/...' literals as in Frontend ('/user' itself is the breadcrumb root); '/user/X' present.
# Template guard (templates/clean-arch): canonical route_name lines == files with 'route_name ='; every line with
#   'pluralize' is the canonical expression; the controller template has 'perm_name = route_name' verbatim.
# Limitations (by design or not covered):
#   - a route literal inside a comment is checked like code: a stale route in a comment is a FAIL on purpose;
#   - not checked: absolute URLs ('http://host/api/...': the literal must start right after the quote),
#     action-level routes ([HttpGet("lookup")] etc.), RequirePermission with a constant/expression argument
#     (only string literals are read; none at all -> 'no RequirePermission' is reported);
#   - the only fixture entity where entity_name and table_name give different routes is demo.address_line_1
#     (address-line-1s vs address-line1s): without it an entity_name-based drift passes the per-entity checks
#     and is caught only by the template guard.
$conBad = New-Object 'System.Collections.Generic.List[string]'
function Add-ConBad([string]$msg) { $script:conBad.Add($msg) }
function Test-UnderRoute([string]$lit, [string]$base) { return ($lit -ceq $base -or $lit.StartsWith("$base/", [System.StringComparison]::Ordinal)) }
# Literal = text right after a quote (' " `) up to the next quote; template literals with ${...} have no quotes inside
$apiLitRe  = '(?<=[''"`])/api(?=[/''"`])[^''"`]*'
$userLitRe = '(?<=[''"`])/user(?=[/''"`])[^''"`]*'
foreach ($e in $entities) {
    $n = $e.Name
    $ctl = @(Get-ChildItem (Join-Path $e.FullName 'Backend\Controllers') -Filter '*Controller.cs' -ErrorAction SilentlyContinue)
    if ($ctl.Count -ne 1) { Add-ConBad "${n}: expected 1 controller, found $($ctl.Count)"; continue }
    $routes = [regex]::Matches((Get-Content -Raw -Encoding UTF8 $ctl[0].FullName), '\[Route\("api/([^"]+)"\)\]')
    if ($routes.Count -ne 1) { Add-ConBad "${n}: expected 1 [Route(""api/..."")] in $($ctl[0].Name), found $($routes.Count)"; continue }
    $x = $routes[0].Groups[1].Value

    $feDir = Join-Path $e.FullName 'Frontend'
    if (-not (Test-Path $feDir)) { Add-ConBad "${n}: Frontend folder is missing" }
    else {
        $apiOk = 0; $userOk = 0
        Get-ChildItem $feDir -Recurse -File -Include '*.ts', '*.tsx' | ForEach-Object {
            $text = Get-Content -Raw -Encoding UTF8 $_.FullName
            foreach ($m in [regex]::Matches($text, $apiLitRe)) {
                if (Test-UnderRoute $m.Value "/api/$x") { $apiOk++ } else { Add-ConBad "${n}: $($_.Name): '$($m.Value)' is not under /api/$x" }
            }
            foreach ($m in [regex]::Matches($text, $userLitRe)) {
                if (Test-UnderRoute $m.Value "/user/$x") { $userOk++ } else { Add-ConBad "${n}: $($_.Name): '$($m.Value)' is not under /user/$x" }
            }
        }
        if ($apiOk -eq 0)  { Add-ConBad "${n}: Frontend has no '/api/$x' literal" }
        if ($userOk -eq 0) { Add-ConBad "${n}: Frontend has no '/user/$x' literal" }
    }

    $ctlCodes = New-Object 'System.Collections.Generic.List[string]'
    Get-ChildItem (Join-Path $e.FullName 'Backend') -Recurse -File -Filter '*.cs' | ForEach-Object {
        foreach ($m in [regex]::Matches((Get-Content -Raw -Encoding UTF8 $_.FullName), 'RequirePermission\("([^"]*)"\)')) {
            $code = $m.Groups[1].Value
            $ctlCodes.Add($code)
            $dot = $code.LastIndexOf('.')
            if ($dot -lt 1 -or $code.Substring(0, $dot) -cne $x) { Add-ConBad "${n}: $($_.Name): RequirePermission(""$code"") is not $x.<action>" }
        }
    }
    if ($ctlCodes.Count -eq 0) { Add-ConBad "${n}: no RequirePermission(...) in Backend" }

    $mig = @(Get-ChildItem (Join-Path $e.FullName 'Integration') -Filter '*_migration.sql' -ErrorAction SilentlyContinue)
    if ($mig.Count -ne 1) { Add-ConBad "${n}: expected 1 Integration\*_migration.sql, found $($mig.Count)" }
    else {
        # Seed row: ('name', 'code', 'resource', 'action', ...)
        $rows = [regex]::Matches((Get-Content -Raw -Encoding UTF8 $mig[0].FullName), "\(\s*'[^']*'\s*,\s*'([^']*)'\s*,\s*'([^']*)'\s*,\s*'([^']*)'")
        if ($rows.Count -eq 0) { Add-ConBad "${n}: $($mig[0].Name): no permission seed rows" }
        $seeded = @($rows | ForEach-Object { $_.Groups[1].Value })
        foreach ($r in $rows) {
            $code = $r.Groups[1].Value; $res = $r.Groups[2].Value; $act = $r.Groups[3].Value
            if ($code -cne "$x.$act") { Add-ConBad "${n}: $($mig[0].Name): code '$code' is not '$x.$act'" }
            if ($res -cne $x)         { Add-ConBad "${n}: $($mig[0].Name): resource '$res' is not '$x'" }
        }
        foreach ($c in ($ctlCodes | Sort-Object -Unique)) {
            if ($seeded -cnotcontains $c) { Add-ConBad "${n}: $($mig[0].Name): controller code '$c' is not seeded" }
        }
    }

    $fet = @(Get-ChildItem (Join-Path $e.FullName 'Integration') -Filter '*_frontend.tsx.txt' -ErrorAction SilentlyContinue)
    if ($fet.Count -ne 1) { Add-ConBad "${n}: expected 1 Integration\*_frontend.tsx.txt, found $($fet.Count)" }
    else {
        $text = Get-Content -Raw -Encoding UTF8 $fet[0].FullName
        $relPaths = @([regex]::Matches($text, "path:\s*'([^'/][^']*)'") | ForEach-Object { $_.Groups[1].Value })
        foreach ($p in $relPaths) {
            if (-not (Test-UnderRoute $p $x)) { Add-ConBad "${n}: $($fet[0].Name): path '$p' is not under '$x'" }
        }
        foreach ($req in @($x, "$x/create", "$x/:id/edit")) {
            if ($relPaths -cnotcontains $req) { Add-ConBad "${n}: $($fet[0].Name): path '$req' is missing" }
        }
        $userLits = @([regex]::Matches($text, $userLitRe) | ForEach-Object { $_.Value })
        foreach ($u in $userLits) {
            if ($u -cne '/user' -and -not (Test-UnderRoute $u "/user/$x")) { Add-ConBad "${n}: $($fet[0].Name): '$u' is not under /user/$x" }
        }
        if ($userLits -cnotcontains "/user/$x") { Add-ConBad "${n}: $($fet[0].Name): '/user/$x' is missing" }
    }
}

# Template guard: lines with the canonical expression == files with 'route_name ='; any other 'route_name =' or
# 'pluralize' line is a drift; the controller derives permission codes from the route ('perm_name = route_name').
# With -TemplatesRef the generator used the templates at that git ref, so the guard reads them from the ref too.
$routeExprRe = '^\s*route_name = table_name \| string\.split "\." \| array\.last \| to_kebab_case \| pluralize\s*(#.*)?$'
$routeAnyRe  = '\broute_name\s*=(?!=)'
$permAnyRe   = '\bperm_name\s*=(?!=)'
$permLine    = 'perm_name = route_name'
$tplKeyRe    = 'route_name|pluralize|perm_name'   # pre-filter: only these lines are kept
$tplLines = New-Object 'System.Collections.Generic.List[object]'   # objects: File ('/'-separated, from templates/), Line
if ($TemplatesRef) {
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $grepOut = @(& git -C $Gen grep -n -E $tplKeyRe $TemplatesRef -- 'templates/clean-arch' | ForEach-Object { "$_" }); $grepExit = $LASTEXITCODE }
    finally { $ErrorActionPreference = $prevEap }
    if ($grepExit -ge 2) { Stop-Infra "git grep failed on templates ref '$TemplatesRef' (exit=$grepExit)" }
    foreach ($g in $grepOut) {
        $rest = $g.Substring($TemplatesRef.Length + 1)   # strip '<ref>:'
        if ($rest -match '^(?<f>[^:]+):\d+:(?<t>.*)$') { $tplLines.Add([pscustomobject]@{ File = $Matches['f']; Line = $Matches['t'] }) }
    }
} else {
    $tplDir = Join-Path $Gen 'templates\clean-arch'
    if (-not (Test-Path $tplDir)) { Stop-Infra "templates not found: $tplDir" }
    Get-ChildItem $tplDir -Recurse -File | ForEach-Object {
        $f = $_.FullName.Substring($Gen.TrimEnd('\').Length + 1).Replace('\', '/')
        foreach ($l in (Get-Content -LiteralPath $_.FullName -Encoding UTF8)) {
            if ($l -cmatch $tplKeyRe) { $tplLines.Add([pscustomobject]@{ File = $f; Line = $l }) }
        }
    }
}
$assign   = @($tplLines | Where-Object { $_.Line -cmatch $routeAnyRe })
$exact    = @($assign | Where-Object { $_.Line -cmatch $routeExprRe })
$tplFiles = @($assign | ForEach-Object { $_.File } | Sort-Object -Unique)
if ($tplFiles.Count -eq 0) { Add-ConBad "templates: no 'route_name =' in templates/clean-arch" }
if ($exact.Count -ne $tplFiles.Count) {
    Add-ConBad "templates: $($exact.Count) canonical route_name line(s) vs $($tplFiles.Count) file(s) with 'route_name ='"
}
foreach ($a in $tplLines) {   # every route_name assignment and every pluralize line is the canonical expression
    if (($a.Line -cmatch $routeAnyRe -or $a.Line -cmatch 'pluralize') -and $a.Line -cnotmatch $routeExprRe) {
        Add-ConBad "templates: $($a.File): non-canonical '$($a.Line.Trim())'"
    }
}
foreach ($f in $tplFiles) {   # a file without a canonical line is already reported above as non-canonical
    $k = @($exact | Where-Object { $_.File -ceq $f }).Count
    if ($k -gt 1) { Add-ConBad "templates: $($f): $k canonical route_name lines, expected 1" }
}
$ctlTpl = 'templates/clean-arch/$table$/Backend/Controllers/$table$Controller.cs.sbn'
if (@($tplLines | Where-Object { $_.File -ceq $ctlTpl -and $_.Line.Trim() -ceq $permLine }).Count -eq 0) {
    Add-ConBad "templates: $($ctlTpl): '$permLine' is missing"
}
foreach ($a in @($tplLines | Where-Object { $_.Line -cmatch $permAnyRe -and $_.Line.Trim() -cne $permLine })) {
    Add-ConBad "templates: $($a.File): non-verbatim '$($a.Line.Trim())', expected '$permLine'"
}

if ($conBad.Count -gt 0) {
    $conBad | ForEach-Object { Write-Host "CONSISTENCY FAIL: $_" }
    $fail++
} else { Write-Host "CONSISTENCY OK ($($entities.Count) entities, $($tplFiles.Count) template files)" }

# --- 6. Frontend tests (Q-20a): copy of the reference frontend (node_modules = junction) + generated code + vitest ---
# Only the generated feature folders are run: the filter 'src/features/<Entity>/' (trailing '/') does not pick up
# WidgetNote for Widget; the reference's own tests are not run.
# Nothing may be written into the reference node_modules (reachable through the junction): --no-cache (results
# cache) and --configLoader runner (the default 'bundle' loader writes node_modules/.vite-temp). The runner loader
# has no __dirname, so the COPY of vitest.config.ts uses import.meta.dirname instead.
# Stages 6-7 run inside try/finally: the junction is removed in any case (stage failure, Stop-Infra/exit 100,
# trapped terminating error), so no junction to the reference is left in $Work after the run.
try {
    robocopy $refFe $feRun /E /XD node_modules dist coverage .git /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Stop-Infra 'robocopy frontend failed' }
    New-Item -ItemType Junction -Path (Join-Path $feRun 'node_modules') -Target (Join-Path $refFe 'node_modules') | Out-Null
    $vitestCfg = Join-Path $feRun 'vitest.config.ts'
    if (-not (Test-Path $vitestCfg)) { Stop-Infra "vitest.config.ts not found in $refFe" }
    [System.IO.File]::WriteAllText($vitestCfg, ((Get-Content -Raw $vitestCfg) -replace '\b__dirname\b', 'import.meta.dirname'), (New-Object System.Text.UTF8Encoding($false)))
    # Isolation: in the COPY, the target folders of every generated entity are removed before the generated code is
    # copied in, so a reference file with the same entity name never gets into eslint or the vitest filter.
    # Guard: only a strict subfolder of frontend-run\src is ever removed (never frontend-run itself or node_modules).
    $feRunSrc = [System.IO.Path]::GetFullPath((Join-Path $feRun 'src')).TrimEnd('\') + '\'
    function Remove-FeRunDir([string]$rel) {
        $p = [System.IO.Path]::GetFullPath((Join-Path $feRun $rel)).TrimEnd('\')
        if (-not ($p + '\').StartsWith($feRunSrc, [System.StringComparison]::OrdinalIgnoreCase) -or ($p + '\').Length -le $feRunSrc.Length) {
            Stop-Infra "refusing to remove '$p': not inside '$feRunSrc'"
        }
        if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Recurse -Force }
    }
    foreach ($e in $entities) {
        $n = $e.Name
        foreach ($rel in @("src\features\$n", "src\api\$n", "src\constants\DataModels\$n")) { Remove-FeRunDir $rel }
    }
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
                $dst = Join-Path $feRun $p[1]
                New-Item -ItemType Directory -Force $dst | Out-Null
                Copy-Item (Join-Path $src '*') $dst -Recurse -Force
            }
        }
    }
    $testFiles = @(Get-ChildItem (Join-Path $feRun 'src\features') -Recurse -File -Filter '*.test.ts' |
        Where-Object { $entities.Name -contains $_.Directory.Parent.Parent.Name })
    $expectedTests = 2 * $entities.Count
    if ($testFiles.Count -ne $expectedTests) {
        Write-Host "FRONTEND TESTS FAIL: expected $expectedTests generated store tests, found $($testFiles.Count)"
        $fail++
    } else {
        $filters = @($entities | ForEach-Object { "src/features/$($_.Name)/" })
        # TZ pinned to a non-zero offset (Q-48): date/wall/timestamptz expectations must not pass only on a UTC machine
        $prevTz = $env:TZ
        $env:TZ = 'Asia/Bishkek'
        Push-Location $feRun
        try { node (Join-Path $feRun 'node_modules\vitest\vitest.mjs') run --no-cache --configLoader runner @filters; $testExit = $LASTEXITCODE }
        finally { Pop-Location; $env:TZ = $prevTz }
        if ($testExit -ne 0) { Write-Host 'FRONTEND TESTS FAIL'; $fail++ } else { Write-Host "FRONTEND TESTS OK ($($testFiles.Count) files, TZ=Asia/Bishkek)" }
    }

    # --- 7. eslint with the reference config (new_frontend_boilerplate/eslint.config.js) over the generated code ---
    # Warnings fail the stage (--max-warnings 0). The reference rules are not relaxed here.
    $lintTargets = @()
    foreach ($e in $entities) {
        $n = $e.Name
        foreach ($rel in @("src\features\$n", "src\api\$n", "src\constants\DataModels\$n")) {
            if (Test-Path (Join-Path $feRun $rel)) { $lintTargets += $rel }
        }
    }
    if ($lintTargets.Count -eq 0) { Stop-Infra 'no generated frontend folders to lint' }
    # eslint runs without --cache and without typed linting: it writes nothing into node_modules (the reference, through
    # the junction). Do not add --cache. Exit codes: 0 = clean, 1 = lint problems (stage failure),
    # >= 2 = eslint itself failed (config/plugin error, 'Oops', no files matched) -> INFRA.
    Push-Location $feRun
    try { node (Join-Path $feRun 'node_modules\eslint\bin\eslint.js') --max-warnings 0 @lintTargets; $lintExit = $LASTEXITCODE }
    finally { Pop-Location }
    if ($lintExit -ge 2) { Stop-Infra "eslint failed to run (exit=$lintExit)" }
    if ($lintExit -ne 0) { Write-Host 'FRONTEND LINT FAIL'; $fail++ } else { Write-Host "FRONTEND LINT OK ($($lintTargets.Count) folders)" }
} finally {
    Remove-FeRunJunction
}

Write-Host "TOTAL FAILURES: $fail"
exit $fail
