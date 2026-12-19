# AGENTS.md

Primary instruction file for **all** agents (Claude Code, opencode, etc.) working in this repository.
Keep it up to date; `CLAUDE.md` is a thin pointer to this file.

## General rules

- **Поиск/навигация по коду — через MCP `serena`** (`find_symbol`, `search_for_pattern`,
  `get_symbols_overview`, `find_referencing_symbols`). Fallback на grep/чтение файла целиком — только
  если serena недоступна или не покрывает файл (напр. LSP не резолвит).
- **Архитектурные / design / планировочные решения — только с явным одобрением оператора.** Предлагать
  опции с trade-offs, ждать явного «ок, фиксируй» перед записью в проектную документацию. Молчание ≠
  согласие. (см. `mem:global/anti-vibe-working-methodology`)
- **При отладке/тестировании — пошагово, с подтверждением оператора** перед следующим шагом.
- **Не менять генератор из-за дефектов шаблонов** — дефекты шаблонов только документировать (см.
  `SQL_GENERATOR_TEMPLATE_DEFECTS.md` + `docs/defects/`), сам движок не трогать без явного запроса.

## Память (унифицированная, Serena MCP)

Единый реестр памяти для всех агентов — **Serena MCP** (не `~/.claude/`). Оба агента (Claude Code, opencode) подключены к одному MCP-серверу и видят одни и те же memories.

- **Project-память** — `.serena/memories/` (машинно-локальна; `.serena/` в `.gitignore`, в репозиторий не попадает). Entry point — `mem:core`.
- **Global-память** — `~/.serena/memories/global/` (кросс-проектная, общая для всех проектов на машине).

**Старт сессии:** вызвать `serena_list_memories` + `read_memory("core")`. Не дублировать эти знания в `~/.claude/`.

**Где что хранить:** проектные факты/команды → project memories; кросс-проектные правила → `global/...`; дизайны/ADR/планы → `docs/` или вики (memory = тонкий указатель `mem:NAME`, не копия); секреты/machine-specific → локально, не в Serena.
**Принципы:** не дублировать знание в двух местах; длинные тексты — в docs, memory — dense-выжимка.

## LLMWiki — shared knowledge vault

Personal Obsidian-based knowledge vault at **`$OBSIDIAN_VAULT`** (= `D:\Practice\LLMWiki`). Holds architectural context for this and sibling projects.

### When to read (before non-trivial work)

- `$OBSIDIAN_VAULT/projects/sql-generator/index.md` — MOC: stack, parser variants (regex/LLM), template system overview
- `$OBSIDIAN_VAULT/projects/sql-generator/architecture.md` — компоненты, потоки, template helpers
- `$OBSIDIAN_VAULT/projects/sql-generator/decisions/` — ADR'ы (ADR-0001 dual-parsing strategy, ADR-0002 virtual FK inference, ADR-0003 MCP token economy, ADR-0004 template versioning)
- `$OBSIDIAN_VAULT/projects/sql-generator/runbooks/` — quick-start

### Related projects in the vault

Сейчас sql-generator изолированный — кросс-проектных связей нет. Если появится потребитель (например, saas-boilerplate начнёт генерить entities через MCP), отметить здесь и в `projects/sql-generator/index.md`.

### When to write (back to the vault) — follow the agent playbooks

The vault has explicit, step-by-step procedures. **Read the relevant playbook before writing — don't improvise.**

- `$OBSIDIAN_VAULT/Specs/playbooks/TRIGGERS.md` — **start here.** Flat map: "this happened in code → do that in the wiki (or nothing)". Explicit DO and DO NOT tables. If a trigger isn't on the map, default to NOT writing.
- `$OBSIDIAN_VAULT/Specs/playbooks/ADD_ADR.md` — full procedure for an Architectural Decision (per-project numbering, supersede flow, four-section structure, link-back into project MOC).
- `$OBSIDIAN_VAULT/Specs/playbooks/ADD_KNOWLEDGE.md` — full procedure for a reusable knowledge note (`status: draft` always on first write, `confidence` scale, cross-project vs project-specific test — most learnings belong in `projects/sql-generator/notes/`, not in shared `knowledge/`).
- `$OBSIDIAN_VAULT/AGENTS.md` — canonical rules: append-only files, supersede-not-delete, protected `<!-- STABLE -->` / `<!-- HUMAN -->` blocks, no cosmetic edits, log every operation to `$OBSIDIAN_VAULT/Specs/_meta/log.md`.
- `$OBSIDIAN_VAULT/Specs/schema/CONVENTIONS.md` + `Specs/schema/TAXONOMY.md` — formatting rules and permitted tags (never invent tags).

**Two universal protections** (apply on every write):

1. If your edit would touch a `<!-- STABLE -->` or `<!-- HUMAN -->` block — **stop**, add a `## Pending review` section to that file with a one-liner, hand off to human.
2. Every content-changing wiki write ends with one line in `$OBSIDIAN_VAULT/Specs/_meta/log.md`. No exceptions.

Default to **no wiki write** when ambiguous — the daily-summary worker captures session activity passively. A missed note is recoverable; a noisy wiki is not.

### Auto-logging (no action required)

Claude Code хуки и OpenCode plugin в этом репо (`.claude/settings.local.json`, `.opencode/plugins/obsidian-logger.js` — оба gitignored) сами пишут sessions/daily-logs в вальт. Делать ничего не нужно.

## Build and Run

```bash
# Build the project
dotnet build

# Run with regex parser (default)
dotnet run
dotnet run -- <output_directory>

# Run with LLM parser
dotnet run -- --use-llm
dotnet run -- --use-llm --output ./generated

# Full options
dotnet run -- --use-llm --config appsettings.json --sql sql/script.sql --output result

# Non-interactive (без --preset виснет на пустом stdin)
dotnet run -- --sql <file> --output <dir> --preset default

# Virtual foreign keys are enabled by default. To disable:
dotnet run -- --no-virtual-fks
dotnet run -- --no-virtual-fks --output ./generated

# Template versioning (git-native, см. mem:templates/versioning)
dotnet run -- --from-project <projDir>        # берёт preset+ref из .sqlgen.json проекта
dotnet run -- --templates-ref <preset>-vX.Y   # явная версия пресета (git-тег)

# Tests
dotnet test                                    # тест-проект: TemplateVersioning (~13 тестов)
```

**Харнесс пресета `clean-arch`** (`tools/verify-clean-arch/`, решение Q-15). Генерирует код по DDL-фикстуре, подкладывает его в копию эталона `D:\Practice\core_clean_arch_template` во `%TEMP%` и собирает:

```powershell
powershell -ExecutionPolicy Bypass -File tools\verify-clean-arch\verify.ps1 [-Sql <ddl>] [-Work <dir>]
# по умолчанию -Sql tools\verify-clean-arch\fixture.sql, -Work %TEMP%\sqlgen-clean-arch-verify
# ещё: -Ref <эталон>, -Gen <checkout генератора>, -TemplatesRef <preset>-vX.Y
```

- 7 стадий: генерация → `SQL` (висячие запятые) → `BACKEND` (`dotnet build`) → `FRONTEND` (`tsc --noEmit`) → `CONSISTENCY` (маршруты и коды прав согласованы во всех файлах, Q-38) → `FRONTEND TESTS` (vitest по сген-тестам store) → `FRONTEND LINT` (eslint эталона, warnings = провал).
- Exit code: `0` — всё зелёное; `1..N` — число упавших стадий; **`100` — инфраструктура**: генератор упал или вывод неполный, нет эталона, `tsc`/`vitest`/`eslint`, нужен Node ≥ 20.11, eslint завершился с exit ≥ 2.
- Фикстуры: `fixture.sql` — синтетическая, с краевыми случаями; `fixture_real.sql` — реальный DDL эталона, переименованный в `regr.*` (Q-26). Второй прогон: `-Sql tools\verify-clean-arch\fixture_real.sql`.
- Параллельные прогоны требуют уникальных `-Gen` (отдельный worktree) и `-Work`.
- `-Work` защищён маркером `.sqlgen-verify-work`: непустой каталог без маркера, корень диска, `$HOME`/`USERPROFILE` → `100`. Чистятся только подпапки `out`, `backend`, `frontend`, `frontend-run`; junction `frontend-run\node_modules` → `node_modules` эталона снимается в `finally`.
- Регрессии шаблонов, невидимые компилятору (резолвер цели FK, вкладки, идентичность копий сниппетов `# BEGIN/END snippet <name>`), ловит xUnit `SqlGenerator.Tests/CleanArchFrontendRegressionTests.cs` (Q-54).

## Project Overview

SQL-to-Entity Generator is a .NET 9.0 CLI tool that parses PostgreSQL `CREATE TABLE` scripts and generates code files using Scriban templates. It's designed for scaffolding backend (C# entities, repositories, controllers) and frontend (React/MUI components) code from database schemas.

## Architecture

### Core Components

- **Program.cs** - Entry point. Reads SQL from `sql/script.sql`, invokes parser, then generator.
- **Parser.cs** (`SqlParser`) - Parses PostgreSQL DDL using regex. Extracts tables, columns, primary/foreign keys from `CREATE TABLE` and `ALTER TABLE` statements. Maps PostgreSQL types to C# types.
- **Generator.cs** (`FileGenerator`) - Processes Scriban templates. Walks `templates/` directory, replaces `$table$` placeholder in paths/filenames with entity name, renders `.sbn` templates with table schema context.
- **Structures.cs** - Data models: `TableSchema`, `ColumnSchema`, `ForeignKeyInfo`
- **VirtualForeignKeyResolver.cs** - Post-processor that infers virtual FK relationships from column naming conventions (`*_id`, `id_*`, `id*` patterns). Matches candidates against parsed table names with pluralization support.
- **TemplateVersioning/** - git-native версионирование пресетов (SqlGenConfig/.sqlgen.json, PresetTag, GitRunner, TemplateRefResolver через `git worktree`). См. `mem:templates/versioning`.

### LLM Parser (`LlmParser/`)

Alternative parser using LLM (OpenAI-compatible API) for complex SQL schemas:

- **LlmParserService.cs** - Main service orchestrating chunked parsing, validation, and retry logic
- **OpenAiCompatibleClient.cs** - HTTP client for OpenAI/Ollama/etc APIs with retry and exponential backoff
- **SqlChunker.cs** - Splits large SQL into chunks by `MaxTablesPerChunk` for context management
- **LlmResponseValidator.cs** - Validates JSON responses, checks types, FK references
- **SystemPrompts.cs** - System prompts for SQL parsing instructions
- **LlmConfiguration.cs** - Config model loaded from `appsettings.json`

Configuration in `appsettings.json`:
```json
{
  "LlmParser": {
    "ApiUrl": "http://localhost:11434/v1",
    "ModelName": "llama3.2",
    "MaxTablesPerChunk": 5
  }
}
```

### Template System

Templates live in `templates/` with structure preserved in output:
- `$table$` in directory/file names is replaced with PascalCase entity name
- `.sbn` extension indicates Scriban template (removed in output)
- Non-`.sbn` files are copied as-is

Presets (`templates/`):
- **`default`** — layered CRUD + mtm (целевой для потребителя bga-cabinet). См. `mem:templates/default_rework`.
- **`clean-arch`** — clean architecture (1-й потребитель `boilerplate_v1`).
- Версии пресетов = git-теги `<preset>-vX.Y` (`default-v1.0`, `clean-arch-v1.0`, …). См. `mem:templates/versioning`.
- Текущие версии в `preset.json`: **`default` 4.0** (Q-25, breaking: camelCase многословных сущностей после фикса `to_pascal_case`/`to_camel_case`) и **`clean-arch` 2.0** (Q-1, breaking: маршруты, коды прав, состав DTO, `DateOnly`, механизм удаления, i18n-ключи). `clean-arch` 2.0 выставляет Task 13 ветки `fix/clean-arch-compile`. Теги `default-v4.0` и `clean-arch-v2.0` ставятся после merge в `master`, только по команде оператора. План — `docs/superpowers/plans/2026-11-02-clean-arch-compile-fixes.md`.
- `clean-arch` ставит `"localeSkeleton": false` в `preset.json`. Глобальный каркас `LocaleGenerator` не эмитится, пресет сам выдаёт `Integration/<Entity>_locales.json` (Q-13).

Available template variables:
- `entity_name` - PascalCase entity name
- `table_name` - Original table name
- `columns` - List of column objects (supports both `Name`/PascalCase and `name`/snake_case access)
- `editable_columns` - Columns excluding system fields (id, created_at, updated_at, created_by, updated_by)
- `foreign_keys` - Foreign key relationships
- `primary_key` - Primary key column info
- `all_tables` - All parsed tables (for cross-table relationships)
- `virtual_foreign_keys` - Virtual FK relationships inferred from naming conventions (enabled by default, disable with `--no-virtual-fks`)
- `virtual_all_tables` - All tables with combined real + virtual FKs (for cross-table relationships including inferred ones)

Helper functions: `map_type`, `to_pascal_case`, `to_camel_case`, `to_snake_case`, `remove_id_suffix`, `quote_ident`, `to_kebab_case`, `pluralize`

Добавлено в ветке `fix/clean-arch-compile`: фильтры `to_kebab_case`/`pluralize` (Q-2); `sql_type` у колонки (Q-7); `columns` у элементов `all_tables`/`virtual_all_tables` (Q-8). `all_tables`/`virtual_all_tables` общие для шаблонов вызова, мутировать их нельзя (Q-30). `LoopLimit` = 1 000 000 (Q-41). Точная семантика фильтров и оговорки Scriban 7 — в `template-authoring-guide.md`.

`quote_ident` (`StringExtensions.QuoteIdent`, Generator.cs) — квотирует SQL-идентификатор PostgreSQL для
безопасной вставки в C# **verbatim**-строку (`@"..."`): оборачивает в `"` и удваивает кавычки под verbatim
(`user` → `""user""`, в рантайме `"user"`). Schema-префикс (`public.`) НЕ навязывается — квотируется только имя.

**Scriban gotcha:** бэкслеш НЕ экранирует скобки (`\{` остаётся в выводе). Для JSX `{{ }}` использовать
разрыв пробелом: `{ {` и `} }`.

**i18n-словари (введено в пресете `default` v2.0):** после генерации движок эмитит каркас
`<output>/public/locales/en/{label,message,common}.json` (`LocaleGenerator.GenerateLocales`, вызывается из
`FileGenerator.GenerateOtherFiles`) — закрывает дефект D-21/F-3. Ключи `label` строятся из схемы
(`<Entity>AddEditView`/`<Entity>ListView` × поля + `entityTitle`), значения — humanized-заглушки.
**Идемпотентно**: существующие переводы не затираются. Язык по умолчанию `en`.

### File Layout

```
sql/script.sql     # Input: PostgreSQL CREATE TABLE statements
templates/         # Scriban templates with $table$ placeholders
result/            # Default output directory
appsettings.json   # LLM parser configuration
LlmParser/         # LLM parser module
TemplateVersioning/ # git-native preset version pinning
```

## Key Implementation Details

- Type mapping defined in `SqlParser.MapPostgresToCSharpType()` (Parser.cs). Supports `timestamp with time zone → DateTimeOffset`, `time → TimeSpan`, `uuid → Guid`, `bytea → byte[]`, `json/jsonb → string`, `money → decimal`, `smallint/int2 → short`. Multi-word types склеиваются в `ParseSingleColumn` перед маппингом.
- SQL line/block-комментарии (`-- ...`, `/* ... */`) удаляются `ParsePostgresCreateTableScript` перед регексом — комментарии внутри `CREATE TABLE` не ломают парсинг колонок.
- `VirtualForeignKeyResolver` идемпотентен: если входная схема уже содержит `VirtualForeignKeys` (заполненные LLM/agent), резолвер только дополняет недостающие записи, дубликаты не создаёт.
- MCP `SaveSchema` запускает `LlmResponseValidator` на JSON; критические ошибки → `success: false`, warnings → поле `warnings[]` в результате.
- String case conversions in `StringExtensions` class (Generator.cs:13-87)
- System columns (excluded from `editable_columns`): id, created_at, updated_at, created_by, updated_by (Generator.cs:266)
- FK parsing handles both inline `REFERENCES` in columns and separate `ALTER TABLE ADD CONSTRAINT` statements
  - **Парсер ALTER-FK (Q-43, Q-45, Q-46, Q-49; `Parser.cs`: `AlterStatementStartRegex`, `AlterTableStatementRegex`, `ProcessAlterTableForeignKeys`):**
    - Один `ALTER TABLE` может содержать несколько клауз `ADD [CONSTRAINT …] FOREIGN KEY … REFERENCES` через запятую. Тело делится по запятым верхнего уровня, каждая FK-клауза даёт свой FK; `UNIQUE`/`CHECK` пропускаются.
    - Поддерживаются `ALTER TABLE [IF EXISTS] [ONLY] <таблица>`, хвосты `ON DELETE`/`ON UPDATE`, безымянный `ADD FOREIGN KEY`. Последний ALTER без `;` в конце файла тоже разбирается.
    - Оператор начинается только после `;` или в начале строки, а не внутри строкового литерала вроде `EXECUTE 'ALTER TABLE …'`. Старты собираются одним проходом, тело ALTER ограничено следующим стартом. Время линейное: ALTER-регэкспы на `RegexOptions.NonBacktracking`. ALTER с незакрытой кавычкой отбраковывается целиком, соседние FK не теряются.
    - Оговорки Q-49: `ALTER TABLE` в начале строки внутри `DO $$ … $$` распознаётся как оператор. FK-клаузы ALTER, в котором есть `'--'` (или `E'…\'…'`, `$$…'…$$`), теряются: `--`-комментарии вырезаются без учёта кавычек. Это открытая тема **OT-2** (нужен мини-лексер). Тот же корень у `DEFAULT '--'` в `CREATE TABLE`.
  - **Таймаут `CREATE TABLE` (Q-46):** регэксп `CREATE TABLE` работает на backtracking-движке с `matchTimeout` 5 с. При превышении (обычно это `CREATE TABLE` без закрывающей `);`) бросается `InvalidOperationException` с понятным текстом. CLI и MCP сообщают её как ошибку разбора.
- PK parsing handles inline (`id int PRIMARY KEY`), table-level (`PRIMARY KEY (a, b)`, compound) и `ALTER TABLE ... ADD ... PRIMARY KEY (cols)`. Table-level constraint lines (`PRIMARY KEY`/`UNIQUE`/`FOREIGN KEY`/`CHECK`/`EXCLUDE`/`CONSTRAINT`) распознаются в `ParseColumns` и не превращаются в колонки.
- Quoted-идентификаторы и schema-qualified имена (`"User"`, `public."User"`) парсятся и нормализуются (`StripQuotes`) для таблиц, REFERENCES и ALTER-конструкций.
- Parser возвращает overload `ParsePostgresCreateTableScript(sql, out warnings)`: warning, если распарсено меньше таблиц, чем операторов `CREATE TABLE` (тихая потеря — D-5). Прокидывается в MCP `parse_sql` → `warnings[]`.

### Пресет `default` — поведение шаблонов (последний тег `default-v3.0`)

Поведение кумулятивно: база v2.0 (defect remediation, тег `default-v2.0`) + слой observability v3.0
(DI `ILogger`, тег `default-v3.0`, **breaking** — меняются сигнатуры конструкторов).

**База v2.0 (`default-v2.0`):**
- **entity** НЕ наследует `BaseLogDomain`; snake-поля колонок как есть. nullable-колонки (вкл. string) → `T?`; не добавляет `?`, если `CSharpType` уже оканчивается на `?`.
- **dto** уважает `IsNullable` симметрично entity (NOT NULL → `T`, nullable → `T?`) → контроллерный маппинг `entity = dto` компилируется.
- **repo/usecase/dto/controller/irepo** берут имя и тип PK из схемы (`primary_key.name`/`.csharp_type`), а не хардкод `id`/`int` (fallback на `id`/`int`). Весь SQL в repo — verbatim с `quote_ident` на таблицах/колонках. `FillLogDataHelper` зовётся только при наличии audit-колонок.
- **frontend**: Grid MUI v7 `size={ { } }`; audit-поля в `constants/*` опциональны; `api/*` кладёт `orderBy`/`orderType` в URL; числовые не-FK коэрсятся `Number()`; два FK на одну таблицу разводятся по колонке (без коллизий лоадеров).

**Слой observability v3.0 (`default-v3.0`, breaking — группа D-24/D-26/D-27):**
- **repo** — ctor `+ ILogger<<Entity>Repository>`; в каждом `catch` `_logger.LogError(ex, "{Operation} {Entity} failed", …)` перед `throw` (D-24). `IUserRepository` в ctor **сохранён** (его снятие — D-04/D-05/OT-1, вне группы).
- **usecase** — ctor `+ ILogger<<Entity>UseCases>`; `unitOfWork.Commit()` в Create/Update/Delete обёрнут в `try/catch` с `LogError` + rethrow (D-26).
- **controller** — ctor `+ ILogger<<Entity>Controller>`; `LogInformation` в начало каждого экшена (тексты 1:1 из проектного `BaseController`) (D-27).
- **integration-сниппет** — проводка `new …Repository(…, loggerFactory.CreateLogger<…>())` + ремарка: `UnitOfWork` ctor принимает `ILoggerFactory`, логировать в `Commit()/Rollback()` (D-25 — ручная зона проекта, т.к. `UnitOfWork.cs` не генерируется).
- **⚠️ Контракт-breaking:** изменены сигнатуры конструкторов repo/usecase/controller → DI-проводка и рукописный `UnitOfWork` обязаны измениться при апгрейде потребителя на `default-v3.0`.
- **OT-1 (открыто):** контракт «ambient infra» (`Infrastructure.Data.Models`, `UserSessionHelper`, `IUserRepository`/DI-цикл D-04/D-05) не решён в шаблоне — repo ctor всё ещё несёт `IUserRepository`.
- Полная карта дефектов и статусов: `SQL_GENERATOR_TEMPLATE_DEFECTS.md` + `docs/defects/`.

## MCP Server (`SqlGenerator.Mcp/`)

MCP (Model Context Protocol) сервер для интеграции с AI-агентами (Claude Desktop, etc.).

### Build and Run MCP Server

```bash
# Build
cd SqlGenerator.Mcp
dotnet build

# Run with MCP Inspector
npx @anthropic/mcp-inspector dotnet run --project SqlGenerator.Mcp
```

### Token Economy Principle

MCP tools accept ONLY file paths, never file content. The MCP server reads/writes files directly on disk. Agents pass only paths. This minimizes context window usage and prevents quality degradation on large schemas. (см. `mem:global/mcp-token-economy`)

See [`agent-spec.md`](agent-spec.md) for full agent integration specification.

### MCP Tools

| Tool | Params | Description |
|------|--------|-------------|
| `parse_sql` | `sqlFilePath`, `outputPath?`, `includeVirtualFks?` | Parse SQL file with regex. Returns schema file path |
| `save_schema` | `schemaFilePath`, `outputPath?` | Validate agent-parsed schema from JSON file |
| `generate_files` | `schemaFile`, `outputDir`, `templatesDir?`, `presetName?`, `includeVirtualFks?` | Generate code from schema.json file |
| `quick_generate` | `sqlFilePath`, `outputDir`, `templatesDir?`, `presetName?`, `includeVirtualFks?` | Parse SQL file + generate in one call (regex only) |
| `list_presets` | `templatesDir?` | List available template presets |

### MCP Prompts

| Prompt | Description |
|--------|-------------|
| `sql_parsing_instructions` | Instructions for agent to parse complex SQL into JSON format |

### Usage Scenarios

**Simple SQL (regex):**
```
Agent → quick_generate(sqlFilePath, outputDir, templatesDir)
```

**Complex SQL (agent parses):**
```
Agent:
  1. Get prompt: sql_parsing_instructions(sql)
  2. Parse SQL following instructions
  3. Write JSON result to file
  4. → save_schema(schemaFilePath, "schema.json")
  5. → generate_files("schema.json", outputDir, templatesDir)
```

**Full-module scaffolding into a project — batch-transplant (preferred):** generate a whole batch via
MCP, then transplant into the project using the compiler/toolchain as an error oracle (5 phases:
generate → bulk transplant → diagnostics → batch-fix → verify). The agent drives the utility as an MCP
server and parses the schema itself (not the built-in parsers). Source of truth:
[`runbooks/batch-transplant-workflow.md`](runbooks/batch-transplant-workflow.md); phase 3–5 details in
[`docs/batch/`](docs/batch/).

### Schema JSON Format

```json
[
  {
    "TableName": "users",
    "EntityName": "Users",
    "Columns": [
      {"Name": "id", "CSharpType": "int", "IsPrimaryKey": true, "IsForeignKey": false, "IsNullable": false}
    ],
    "ForeignKeys": [
      {"ColumnName": "role_id", "CSharpType": "int", "ReferencesTable": "roles", "ReferencesColumn": "id"}
    ],
    "VirtualForeignKeys": [
      {"ColumnName": "dept_id", "CSharpType": "int", "ReferencesTable": "departments", "ReferencesColumn": "id"}
    ]
  }
]
```

`VirtualForeignKeys` - inferred from naming conventions (`*_id`, `id_*`, `id*`), populated by default (disable with `--no-virtual-fks`).

### Claude Desktop Configuration

Add to `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "sql-generator": {
      "command": "dotnet",
      "args": ["run", "--project", "D:\\Practice\\sqlGenerator\\SqlGenerator.Mcp"]
    }
  }
}
```
