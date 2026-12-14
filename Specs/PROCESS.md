---
title: "PROCESS — sqlGenerator: сборка, тесты, CLI, MCP, пресеты, нормы работы"
level: L1
type: process
stack: dotnet
parent: ./README.md
related: [./README.md]
sources:
  - SQLFileGenerator.csproj
  - SQLFileGenerator.sln
  - SqlGenerator.Mcp/SqlGenerator.Mcp.csproj
  - SqlGenerator.Tests/SqlGenerator.Tests.csproj
  - Program.cs
  - SqlGenerator.Mcp/Program.cs
  - SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs
  - TemplateVersioning/TemplateRefResolver.cs
  - TemplateVersioning/GitRunner.cs
  - tools/verify-clean-arch/verify.ps1
  - AGENTS.md  # Build and Run, MCP, нормы (файл не в git на 2026-12-10); расхождения с кодом исправлены по коду
  - mem:suggested_commands
  - mem:task_completion
  - mem:style_conventions
  - mem:project_overview
status: draft
updated: 2026-12-10
last-reviewed: 2026-12-10
---

# PROCESS — как собирать, проверять и запускать sqlGenerator

> **Когда читать:** перед сборкой, тестами, запуском CLI или MCP-сервера, правкой пресетов и шаблонов, перед «готово».
> Родитель: [README.md](README.md) · стек: dotnet. Все факты сверены с кодом на 2026-12-10 (master, `1d3c18c`); что не
> проверено — помечено.

## Среда и состав решения

- Целевой .NET — `net9.0` во всех трёх проектах: `SQLFileGenerator.csproj:5`, `SqlGenerator.Mcp/SqlGenerator.Mcp.csproj:4`,
  `SqlGenerator.Tests/SqlGenerator.Tests.csproj:4`. На машине установлены SDK 10.0.402 и runtime `Microsoft.NETCore.App 9.0.21`.
- Пакеты: Scriban 7.5.3 (`SQLFileGenerator.csproj:54`), ModelContextProtocol 0.1.0-preview.11
  (`SqlGenerator.Mcp/SqlGenerator.Mcp.csproj:12`), xUnit 2.9.2 (`SqlGenerator.Tests/SqlGenerator.Tests.csproj:13`).
- `SQLFileGenerator.sln` содержит два проекта: `SQLFileGenerator` и `SqlGenerator.Tests` (`SQLFileGenerator.sln:6`, `:8`).
  MCP-проект в `.sln` не записан: в сборку он входит как `ProjectReference` теста
  (`SqlGenerator.Tests/SqlGenerator.Tests.csproj:23`) и собирается отдельно командой ниже.
- Корневой `SQLFileGenerator.csproj` исключает из своей компиляции папки `SqlGenerator.Mcp` и `SqlGenerator.Tests`
  (`SQLFileGenerator.csproj:17`, `:21`) и открывает им internals (`SQLFileGenerator.csproj:43-44`).
- Конфиг LLM-парсера — `appsettings.json` (раздел `LlmParser`; `ApiKey` в репозитории пустой, `appsettings.json:4`).

## Сборка

| Что | Команда (из корня репозитория) | Факт |
|---|---|---|
| Всё решение | `dotnet build` | в корне лежат `SQLFileGenerator.sln` и `SQLFileGenerator.csproj`; команда берёт `.sln` и собирает генератор, тесты и (через ссылку теста) MCP-проект — проверено сборкой копии: 0 ошибок, 11 предупреждений nullable |
| Только MCP-сервер | `dotnet build SqlGenerator.Mcp` | собирает `SqlGenerator.Mcp` и ссылку на генератор (`SqlGenerator.Mcp/SqlGenerator.Mcp.csproj:18`) |

## Тесты

- Команда: `dotnet test` из корня; тест-проект — `SqlGenerator.Tests` (xUnit). Состав: версионирование пресетов (`PresetTag`,
  `PresetInfo`, `TemplateRefResolver`, `GitRunner`, корень репо генератора), парсер (ALTER-FK, типы, имена сущностей),
  `StringExtensions`, лимиты Scriban, регрессии и грамматика UI-id пресета `clean-arch`.
- Число тестов: `dotnet test --list-tests` обнаруживает 135 тестовых случаев (2026-12-10; совпадает с записью «135 на 2026-11-14» в `mem:templates/versioning`). Полный прогон в этом проходе не завершён (в копии рабочего дерева не закончился за ~15 минут) — статус «зелёный» не подтверждён.

## CLI (запуск из исходников)

`dotnet run -- <аргументы>` из корня (флаги — `Program.cs:35-38`, `:44`, `:232-233`). Правило об использовании генератора агентами — в разделе «MCP-сервер»;
применимость этого правила к самому CLI и разработке генератора — Open Question ниже.

| Аргумент | Смысл | Значение по умолчанию |
|---|---|---|
| `--use-llm` | LLM-парсер вместо regex (`Program.cs:35`) | regex |
| `--config <путь>` | конфиг LLM-парсера (`Program.cs:37`) | `appsettings.json` |
| `--sql <путь>` | файл с DDL (`Program.cs:38`) | `sql/script.sql` |
| `--output <путь>` | каталог результата (`Program.cs:44`); можно позиционным аргументом (`Program.cs:141`) | без аргумента — интерактивный запрос, по Enter `result` (`Program.cs:174-181`) |
| `--preset <имя>` | пресет из `templates/` (`Program.cs:191`) | см. ниже |
| `--no-virtual-fks` | не выводить виртуальные FK (`Program.cs:36`) | выводятся |
| `--from-project <каталог>` | пресет и версия из `.sqlgen.json` проекта-потребителя (`Program.cs:232`) | — |
| `--templates-ref <пресет>-vX.Y` | шаблоны пресета на git-теге; требует `--preset` или `--from-project` (`Program.cs:233`, `:249-251`) | — |

- Выбор пресета без `--templates-ref`/`--from-project` (`Program.cs:186-220`): `--preset` задан — каталог обязан существовать, иначе
  выход с кодом 1 (`Program.cs:205`); в `templates/` лежит `$table$` — это legacy-формат без пресетов; один пресет — берётся он;
  несколько — интерактивный выбор в цикле (`Program.cs:283-293`). Поэтому **без `--preset` запуск при нескольких пресетах не
  завершится на пустом stdin**; в неинтерактивном запуске всегда задавать `--preset`.
- Ошибки разбора и генерации печатаются в консоль, код выхода при этом остаётся 0 (`Program.cs:110-117`); исключение — отсутствующий
  пресет (код 1).

## MCP-сервер

- Проект `SqlGenerator.Mcp`; транспорт — stdio, логи в stderr (`SqlGenerator.Mcp/Program.cs:9-19`). Запуск из исходников:
  `dotnet run --project SqlGenerator.Mcp` (команда — `agent-spec.md:7`). Как сервер подключён на этой машине и как действовать,
  если он не поднялся, — `mem:global/sql-generator-via-mcp`; пересборка при запущенных клиентах (занятые DLL) —
  `mem:templates/versioning` (раздел «Резолв под MCP-клиентами»).
- Правило о вызове кодогенератора агентами — `mem:global/sql-generator-via-mcp`.
- **Принцип token economy:** инструменты принимают и возвращают пути к файлам, не содержимое (`mem:global/mcp-token-economy`).
  Относительные пути разрешаются от cwd процесса сервера (`Path.GetFullPath`, например `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:28`); клиенты
  запускают сервер с cwd проекта-потребителя (`mem:templates/versioning`).

Инструменты (методы `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs`; в Claude Code — `mcp__sql-generator__<Метод>`):

| Инструмент | Параметры (по умолчанию) | Назначение | Код |
|---|---|---|---|
| `ParseSql` | `sqlFilePath`, `outputPath` (`schema.json`), `includeVirtualFks` (true) | regex-разбор DDL → файл схемы JSON | `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:18` |
| `SaveSchema` | `schemaFilePath`, `outputPath` (`schema.json`) | валидация схемы, разобранной агентом | `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:82` |
| `ListPresets` | `templatesDir` (`templates`) | список пресетов | `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:163` |
| `GenerateFiles` | `schemaFile`, `outputDir`, `templatesDir` (`templates`), `presetName` (``), `includeVirtualFks`, `templatesRef` (``), `fromProject` (``) | генерация по файлу схемы | `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:202` |
| `QuickGenerate` | `sqlFilePath`, `outputDir`, остальные как у `GenerateFiles` | разбор regex + генерация одним вызовом | `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:267` |

- Prompt для агентского разбора сложного DDL — метод `SqlParsingInstructions` (`SqlGenerator.Mcp/Prompts/SqlParsingPrompts.cs:9-11`);
  в `agent-spec.md:97` он назван `sql_parsing_instructions` — имя на запущенном сервере не проверено.
- Выбор пресета в MCP (`SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:332-370`): `presetName` задан — каталог обязан существовать; иначе legacy-формат
  (`$table$`) или единственный пресет; при нескольких — ошибка «укажи `presetName`». `templatesDir` относительный: сначала от cwd,
  затем от корня клона генератора (`TemplateVersioning/TemplateRefResolver.cs:77-95`). Проверено вызовом `ListPresets` из каталога
  другого проекта: вернулись пресеты `templates/` этого каталога, а не генератора — если в cwd своя папка `templates/`,
  передавать абсолютный `templatesDir`.
- Сценарии (простой DDL — `QuickGenerate`; сложный — prompt → файл JSON → `SaveSchema` → `GenerateFiles`; партия модулей —
  batch-transplant) описаны в `agent-spec.md` и `runbooks/batch-transplant-workflow.md`; в спеку они пока не вошли.

## Пресеты и версии шаблонов

- Пресеты — папки `templates/<имя>/`; версия — `preset.json`: `default` 4.0 (`templates/default/preset.json:1`), `clean-arch` 3.1
  (`templates/clean-arch/preset.json:1`, там же `localeSkeleton: false`). `clean-arch` с 3.1 выпускает backend в пространствах
  имён ядра `Core.*` (было `Template_v1.*`; решение Р-6 журнала core `docs/specs/2026-12-14-core-rename-migration-squash-decisions.md`),
  харнесс подкладывает код в `src\Core.*` эталона (`tools/verify-clean-arch/verify.ps1:122-141`).
- Назначение (по `AGENTS.md` и `mem:templates/default_rework`, кодом не проверялось): `default` — слоистый CRUD + many-to-many,
  целевой для потребителя bga-cabinet; `clean-arch` — clean architecture, первый потребитель — `boilerplate_v1`.
- Версия пресета = git-тег `<пресет>-vX.Y`; формат проверяет `TemplateVersioning/PresetTag.cs:10-12` (допускает дефисы в имени
  пресета). Теги в клоне на 2026-12-14: `default-v1.0…v3.0`, `clean-arch-v1.0…v3.1`; **тега `default-v4.0` нет**. На `origin` нет
  `clean-arch-v3.0`, `clean-arch-v3.1` и `default-v4.0` (`git ls-remote --tags origin`).
- Теги ставятся после merge в `master`, только по команде оператора (`AGENTS.md`, раздел Template System).
- Привязка проекта-потребителя — `.sqlgen.json` в его корне: поля `preset`, `generatorRef` (обязательны), `generatorRepo`,
  `layerMap` (`TemplateVersioning/SqlGenConfig.cs:11-21`, `:46-49`).
- Материализация: `git worktree add --detach <temp>/sqlgen-wt-<пресет>-<guid> <ref>` (`TemplateVersioning/TemplateRefResolver.cs:116-123`); `Dispose`
  удаляет worktree и не бросает исключений (`TemplateVersioning/TemplateRefResolver.cs:23-38`). Корень клона генератора ищется от расположения
  сборки, не от cwd (`TemplateVersioning/TemplateRefResolver.cs:53-71`): бинарь вне клона — ошибка.
- `GitRunner`: stdin закрыт, `GIT_TERMINAL_PROMPT=0`, общий таймаут 60 с (`TemplateVersioning/GitRunner.cs:13`, `:29`, `:35`, `:40`).
- Тег проверяется до материализации (`Program.cs:255-258`; в MCP — `SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:373-420`, там же «`templatesRef` требует
  `presetName`», `:405`).

## Харнесс пресета clean-arch

`tools/verify-clean-arch/verify.ps1` генерирует код по DDL-фикстуре, подкладывает его в копию эталона и проверяет сборкой.
Сам запускает CLI (`dotnet run`, `tools/verify-clean-arch/verify.ps1:86-92`).

```powershell
powershell -ExecutionPolicy Bypass -File tools\verify-clean-arch\verify.ps1 [-Sql <ddl>] [-Work <каталог>] [-Ref <эталон>] [-Gen <клон генератора>] [-TemplatesRef <пресет>-vX.Y]
```

- Параметры и умолчания: `tools/verify-clean-arch/verify.ps1:8-13` (`-Sql` — `fixture.sql` рядом, `-Work` — `%TEMP%\sqlgen-clean-arch-verify`, `-Ref` —
  `D:\Practice\core_clean_arch_template`). Вторая фикстура — `tools/verify-clean-arch/fixture_real.sql`.
- Стадии: генерация (`:86`), SQL (`:108`), BACKEND (`:119`), FRONTEND (`:144`), CONSISTENCY (`:197`), FRONTEND TESTS (`:354`), FRONTEND LINT.
- Код выхода: `0` — всё зелёное; `1..N` — число упавших стадий; `100` — сбой инфраструктуры (`tools/verify-clean-arch/verify.ps1:3`, `:17`, `:25`, `:443`).
- Нужны Node ≥ 20.11 и `node_modules` эталона (`tools/verify-clean-arch/verify.ps1:54-65`). `-Work` защищён маркером `.sqlgen-verify-work`
  (`tools/verify-clean-arch/verify.ps1:40-47`); параллельным прогонам нужны разные `-Gen` и `-Work` (`tools/verify-clean-arch/verify.ps1:5-6`).
- Регрессии шаблонов, невидимые компилятору, ловит xUnit-тест `SqlGenerator.Tests/CleanArchFrontendRegressionTests.cs`.

## Нормы работы

- Дефекты шаблонов только документируются (`SQL_GENERATOR_TEMPLATE_DEFECTS.md`, `docs/defects/`); движок из-за них не меняют без
  явного запроса оператора (`AGENTS.md`, раздел General rules).
- Завершение задачи: `dotnet build` (0 ошибок) → `dotnet test` → проверить обратную совместимость путей шаблонов и версий
  пресетов (теги `<пресет>-vX.Y`) (`mem:task_completion`).
- Отладка и тестирование — пошагово, с подтверждением оператора (`mem:global/anti-vibe-working-methodology`).
- Стиль кода (`mem:style_conventions`; выборочно сверено с кодом): пространство имён ядра — `SQLFileGenerator`
  (`TemplateVersioning/TemplateRefResolver.cs:1`), MCP — `SqlGenerator.Mcp.*` (`SqlGenerator.Mcp/Tools/SqlGeneratorTools.cs:8`);
  XML-комментарии на русском (`TemplateVersioning/TemplateRefResolver.cs:3-6`); расширения — статический класс
  (`Generator.cs:12`); шаблоны Scriban — `.sbn` (`Generator.cs:351`), плейсхолдер `$table$` в именах путей, переменные шаблонов —
  snake_case. Остальное из записи (PascalCase/camelCase, «без комментариев в сгенерированном коде») — не проверялось.

## Текущее состояние / долг

- ⚠️ `AGENTS.md` не отслеживается git, `CLAUDE.md` и `SQL_GENERATOR_TEMPLATE_DEFECTS.md` изменены в рабочей копии (на 2026-12-10).
- ⚠️ Тег `default-v4.0` не создан при `preset.json` 4.0 — `templates/default/preset.json:1`.
- ⚠️ Теги `clean-arch-v3.0` и `clean-arch-v3.1` есть только локально, на `origin` их нет (`git ls-remote --tags origin`); core привязан к v3.1 (`.sqlgen.json` core).
- 🚧 CLI не сообщает об ошибках кодом выхода — `Program.cs:110-117`.

## Open Questions

- ❓ Применять ли правило «только через MCP» к запускам CLI при разработке самого генератора (`tools/verify-clean-arch/verify.ps1:86-92`, ручные прогоны
  `dotnet run`) — решает оператор; текст правила (`mem:global/sql-generator-via-mcp`) об этом не говорит.

## Навигация

> ⬆ Родитель: [README.md](README.md)
> 📎 Pointers: `AGENTS.md`, `agent-spec.md`, `runbooks/batch-transplant-workflow.md`, `mem:templates/versioning`,
> `mem:global/sql-generator-via-mcp`, `mem:global/mcp-token-economy`
