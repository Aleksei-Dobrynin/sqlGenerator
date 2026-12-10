---
title: "Specs — sqlGenerator: вход в спеки проекта"
level: L0
type: index
stack: dotnet
related: [./PROCESS.md]
sources:
  - Program.cs
  - Parser.cs
  - Generator.cs
  - SQLFileGenerator.csproj
  - SqlGenerator.Mcp/SqlGenerator.Mcp.csproj
  - AGENTS.md  # общие правила и описание проекта (файл не в git на 2026-12-10)
  - mem:project_overview
status: draft
updated: 2026-12-10
last-reviewed: 2026-12-10
---

# Specs — читай это первым

> **Когда читать:** в начале любой работы в этом репозитории, до чтения кода. Родитель: нет (L0) · стек: dotnet.
> Минимальный набор спек (KS-20): вход и один процессный документ — команды и факты, сверенные с кодом.

## Что это за проект

**sqlGenerator** (решение `SQLFileGenerator`) — консольная утилита на .NET 9: разбирает PostgreSQL `CREATE TABLE` (regex-парсер
`Parser.cs:14` или LLM-парсер `LlmParser/LlmParserService.cs:8`) и по Scriban-шаблонам пресета (`templates/<пресет>/`) выдаёт
код: C#-бэкенд и React/MUI-фронтенд. LLM-парсер ходит в OpenAI-совместимый API (`LlmParser/OpenAiCompatibleClient.cs:11`). Тот же генератор доступен агентам как MCP-сервер `SqlGenerator.Mcp`. Целевой .NET —
`net9.0` (`SQLFileGenerator.csproj:5`).

Правило о вызове кодогенератора агентами — `mem:global/sql-generator-via-mcp`; инструменты MCP-сервера и параметры —
[`PROCESS.md`](PROCESS.md), раздел «MCP-сервер».

## Карта кода

| Что | Где | Назначение |
|---|---|---|
| Точка входа CLI | `Program.cs:31` | разбор аргументов, выбор пресета, парсинг, генерация |
| Regex-парсер | `Parser.cs:14` (`SqlParser`) | `CREATE TABLE` / `ALTER TABLE` → `TableSchema`; маппинг типов `Parser.cs:485` |
| Модели | `Structures.cs:14` (`TableSchema`), `:47` (`ColumnSchema`), `:85` (`ForeignKeyInfo`) | схема таблицы |
| Виртуальные FK | `VirtualForeignKeyResolver.cs:12` | вывод связей по именам колонок (`*_id`, `id_*`, `id*`) |
| Генератор | `Generator.cs:163` (`FileGenerator`), `Generator.cs:12` (`StringExtensions`) | обход `templates/`, подстановка `$table$`, рендер `.sbn` |
| Локали | `LocaleGenerator.cs:21` | каркас i18n-словарей после генерации |
| LLM-парсер | `LlmParser/` | чанкинг, клиент OpenAI-совместимого API, валидация ответа |
| Версионирование пресетов | `TemplateVersioning/` | git-теги `<пресет>-vX.Y`, `.sqlgen.json`, материализация через `git worktree` |
| MCP-сервер | `SqlGenerator.Mcp/` | инструменты и prompt для агентов |
| Тесты | `SqlGenerator.Tests/` | xUnit |
| Пресеты | `templates/default/`, `templates/clean-arch/` | Scriban-шаблоны; версия — `preset.json` |
| Харнесс clean-arch | `tools/verify-clean-arch/` | сквозная проверка сгенерированного кода |

## Как пользоваться спеками

1. Этот файл — карта и список документов.
2. [`PROCESS.md`](PROCESS.md) (L1) — сборка, тесты, CLI, MCP-сервер, пресеты и версии шаблонов, харнесс, нормы работы.

Спеки по архитектуре, шаблонам и MCP-контракту в этот набор не входят (см. Open Questions): пока они остаются в документах
репозитория, перечисленных ниже.

## Где что лежит вне Specs

| Что | Где |
|---|---|
| Инструкции агентам (основной файл) | `AGENTS.md` (на 2026-12-10 не отслеживается git); `CLAUDE.md` — указатель на него |
| Пользовательское описание | `Readme.md`, `ReadmeEN.md` |
| Контракт MCP для агентов | `agent-spec.md`, `agent-spec-ru.md` |
| Авторинг шаблонов, схема переменных | `template-authoring-guide.md`, `template_schema_doc.md` |
| Версионирование пресетов — отчёт | `template-versioning-report.md` |
| Дефекты шаблонов (живой реестр) | `SQL_GENERATOR_TEMPLATE_DEFECTS.md`, `docs/defects/` |
| Batch-transplant (генерация партии + встраивание) | `runbooks/batch-transplant-workflow.md`, `docs/batch/` |
| Дизайн, планы, история | `docs/specs/`, `docs/superpowers/plans/`, `docs/history/` |
| Память проекта | `.serena/memories/` (вход — `mem:core`) |
| Вики | `projects/sql-generator/` в LLMWiki (index, architecture, decisions/ADR-0001…0006, runbooks) |

## Open Questions

- ❓ Какие нормативные документы корня (`agent-spec.md`, `template-authoring-guide.md`, `runbooks/batch-transplant-workflow.md`,
  разделы архитектуры из `AGENTS.md`) становятся спеками L1/L2 и когда — решает оператор; в минимальный набор они не вошли.
- ❓ Распространяется ли правило «генератор — только через MCP» на разработку самого генератора (харнесс `verify.ps1` запускает CLI,
  см. PROCESS) — в источниках правила не сказано.

## Навигация

> ⬇ Дети: [`PROCESS.md`](PROCESS.md)
> 📎 Pointers: `mem:core`, `mem:project_overview`, `mem:global/sql-generator-via-mcp`, `AGENTS.md`
