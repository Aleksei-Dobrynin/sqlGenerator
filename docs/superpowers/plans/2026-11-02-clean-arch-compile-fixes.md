# clean-arch v2.0: соответствие эталону `core_clean_arch_template` — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use subagent-driven-development (recommended) or executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Порядок задач — § «Порядок выполнения» (не по номерам).

**Goal:** Код, сгенерированный пресетом `clean-arch`, компилируется и проходит сген-тесты в эталонном проекте `D:\Practice\core_clean_arch_template` (`dotnet build` backend, `tsc` + `vitest` frontend), не содержит битого SQL и следует конвенциям эталона по решениям Q-0…Q-22 (сессия 2026-11-02); итог — `clean-arch-v2.0`.

**Architecture:** Основная работа — Scriban-шаблоны `templates/clean-arch/**`. Движок меняется **точечно и только по принятым решениям** (Q-0 ✅: ломающие правки разрешены при diff-аудите вывода всех пресетов — Task E0): Scriban 7.5.3, фильтры `to_kebab_case`/`pluralize`, фикс `ToPascalCase`, `sql_type`, `columns` в `all_tables`, флаг `localeSkeleton`. Проверка — харнесс `tools/verify-clean-arch/` (Q-15): генерация по DDL-фикстуре → подкладка в копию эталона во `%TEMP%` → `dotnet build` / `tsc --noEmit` / `vitest`. Эталон не модифицируется (кроме синхронной правки гайда в Task 14 — по согласованию).

**Tech Stack:** Scriban 6.0 → 7.5.3 (`SQLFileGenerator.csproj:49`, Task 1b), .NET 9, xUnit, Dapper, FluentValidation; React 19 + TypeScript + MobX + vitest 4 (эталон `new_frontend_boilerplate`).

**Источник:** аудит 2026-11-02 (сессия, отчёты backend B-1…B-27 и frontend F-1…F-21). ID находок ниже — из этого аудита.

---

## Статус исполнения (2026-11-03)

Ветка `fix/clean-arch-compile`. SHA — первый … последний коммит задачи в `git log master..HEAD`. Коммиты `docs(plan)` не учитываются. Чекбоксы шагов выполненных задач отмечены `[x]`. Открытыми остались шаги Task 12 (кроме Step 2), 13, 14 и процедуры E0. Статусы находок CA-* — в `docs/defects/2026-11-02-clean-arch-preset-audit.md` (§ «Итог исполнения»).

| Task | Суть | Статус | Коммиты |
|---|---|---|---|
| 0 | ветка | ✅ | без коммита |
| 1 | харнесс `tools/verify-clean-arch/` | ✅ | `dec270c` … `b97d542` |
| 1b | Scriban 7.5.3; лимиты → Throw (Q-22, Q-22b) | ✅ | `cf8743e` … `66c5951` |
| 2 | `deleted_*` вне `dto_columns` (B-4, B-13) | ✅ | `06c01d3` |
| 3 | PK не nullable в `Reconstitute` (B-1) | ✅ | `c4a9742` |
| 4 | без `GetByTenant` (B-2) | ✅ | `bebe2ba` … `fb7d451` |
| 5 | 3-арг. `WhereBuilder.Must` (B-3) | ✅ | `4b12ccd` |
| 6 | SQL-списки без висячих запятых (B-6) | ✅ | `91ec75e` … `5a96e84` |
| 7 | контрольная точка backend | ✅ | без коммита |
| 8 | импорты `IRefOption`/lookup (F-1, F-2) | ✅ | `3fa3cd2` |
| 9 | покрытие типов, NOT NULL FK (F-3, F-4) | ✅ | `5fb1cc8` … `9292df9` |
| 10 | ListView `idMain`, имя при удалении (F-5, F-6) | ✅ | `dd991bd` |
| 11 | `valid.ts` (F-7) | ✅ | `2d40673` … `9c20331` |
| 11a | единый детектор аудита (B-18) | ✅ | `df9baaa` … `2d7d930` |
| 11b | без `IDateTimeProvider` (B-21) | ✅ | `58d22dc` |
| 11c | колонка отображения/поиска (B-17, B-25) | ✅ | `7629b8e` … `fca4bf9` |
| 11d | JOIN только для FK с display (B-19) | ✅ | `59c3bc3` |
| 11e | `SortFields` (B-24) | ✅ | `d60ee20` |
| 11f | `TabSection`, `FormSplitLayout` (F-11, F-12) | ✅ | `e3c3949` |
| 11g | Cancel, обёртка SearchBar (F-14, F-20) | ✅ | `c825fac` |
| 12 | полная проверка (GREEN) | ✅ 2026-11-03: `verify.ps1` — 7 стадий OK на `fixture.sql` (16 сущностей) и `fixture_real.sql` (6); `dotnet test` 97/97; итоговый E0 против `master` — только ожидаемые отличия (`default`: camelCase Q-3/Q-25 и новые FK Q-43; `clean-arch`: −3 `public/locales/**`, +`Integration/`, +`__tests__/`) | `8c6e2aa`, `68220b7` |
| 13 | версия `clean-arch-v2.0` | ✅ `preset.json` 2.0; merge в `master` и тег `clean-arch-v2.0` (`c2fdbad`) — 2026-11-09 | `57dc89b` |
| 14 | документация | ✅ гайд sqlGenerator, статусы аудита, статус плана; `AGENTS.md`/`SQL_GENERATOR_TEMPLATE_DEFECTS.md` — правки в рабочей копии без коммита (там чужие незакоммиченные правки); гайд эталона 📋 (Q-50) | `cc26c2e` … `8023657` |
| 15 | маршруты kebab-plural (Q-2) | ✅ | `b282d29` … `9cae65b` |
| 16 | коды прав = маршрут (Q-4, Q-4b) | ✅ | `874e230` … `eb41a17` |
| 17 | `ToPascalCase` mixed-case (Q-3, Q-33, Q-34); `default` 4.0 (Q-25) | ✅ | `eb9f4f2` … `6e40d95` |
| 18 | механизм удаления (Q-6a) | ✅ | `512b65c` |
| 19 | видимость записей (Q-6b) | ✅ | `c44d2b2` … `27c97e6` |
| 20 | `isActive` (Q-6c) | ✅ | `724023c` … `72d43ab` |
| 21 | `sql_type`, `DateOnly` (Q-7) | ✅ | `9a8d84a` … `df94a0f` |
| 22 | дата+время (Q-7b, Q-42) | ✅ | `5fe24d7` … `019cf26` |
| 23 | display-имя FK по колонкам цели (Q-8, Q-30, Q-37, Q-40) | ✅ | `0eee522` … `14a4a9f` |
| 24 | фильтр дочернего списка (Q-9a) | ✅ | `0d8f0a0` … `1beb629` |
| 25 | вкладки только для композиций (Q-9b, Q-36) | ✅ | `dc16ea6` … `ea29cdb` |
| 26 | фрагменты `Integration/` (Q-11) | ✅ | `696c02c` … `483f17e` |
| 27 | фрагмент локалей, `localeSkeleton` (Q-13, Q-31) | ✅ | `66c35df` … `06b598a` |
| 27b | коллизии ключей локалей, предупреждение о битом `preset.json` (Q-35) | ✅ | `53d4d62` … `3335fbd` |
| 28 | без `MaximumLength(255)` (Q-17) | ✅ | `141312e` |
| 29 | TODO на человекочитаемые имена (Q-16) | ✅ | `8aad5a8` |
| 30 | `<Entity>Entity` (Q-18a) | ✅ | `a9baf52` … `44268db` |
| 31 | `#error` без `tenant_id` (Q-18b) | ✅ | `3a63d5f` |
| 32 | тесты FormStore/ListStore, этап vitest (Q-20a, Q-48) | ✅ | `1d1dbcb` … `1c57549` |
| 33 | пропуск системных FK (Q-23) | ✅ | `756c437` |
| 34 | этап eslint (Q-28, Q-47) | ✅ | `dfde0aa` … `e43e7fa` |
| 35 | lookup вне генерации — заглушка (Q-24) | ✅ | `e92f839` |
| 36 | entity-операции по строке (Q-27) | ✅ | `6eb5abf` |
| 37 | `#error` без PK `id` (Q-39) | ✅ | `85ac097` |
| 38 | стадия CONSISTENCY харнесса, краевые имена фикстуры (Q-38) | ✅ | `0bc20c6` … `2d65bb3` |
| 43 | парсер ALTER-FK: несколько клауз, старт оператора, таймаут (Q-43, Q-45, Q-46, Q-49) | ✅ | `cccb964` … `5f3f98a` |
| E0 | diff-аудит пресетов при движковых правках | процедура: выполнялась внутри движковых задач, своих коммитов нет; итоговый E0 — Task 12 Step 3 | — |
| — | Q-41 LoopLimit (регрессия ветки) | ✅ | `282c2f4` |
| — | финальное ревью ветки: единый резолвер цели FK на фронте (Q-51), `SqlType` в подсказках MCP/LLM (Q-52), вкладки только у поддерживаемых детей (Q-53, Q-55), рендер-регрессии и идентичность копий сниппетов (Q-54), защита `-Work` | ✅ | `1e9bbc7` … `68220b7` |

Открытые темы вне скоупа — OT-1 и OT-2 (§ «Скоуп», «Известные ограничения»). Синхронизация гайда эталона (Q-50) — закрыта 2026-11-09 (эталон `6cd8991`).

---

## Скоуп

**В плане (🔴, исправление однозначно — цель «компилируется/не падает»):**

| ID | Суть | Task |
|---|---|---|
| B-4, B-13 | `deleted_at`/`deleted_by` попадают в `dto_columns` → дубли в UPDATE (CS0833 + двойной SET в SQL), утечка в Create/Update DTO | 2 |
| B-1 | `Reconstitute(int? id)` для `SERIAL PRIMARY KEY` (CS0266) | 3 |
| B-2 | `GetByTenant(int tenantId, int tenantId)` (CS0100) | 4 |
| B-3 | `WhereBuilder.Must` с 1 аргументом (CS7036) | 5 |
| B-6 | висячие запятые в SQL (`, WHERE` / `, FROM`) | 6 |
| F-1 | импорт несуществующего `@constants/types` | 8 |
| F-2 | lookup-импорт строится из имени колонки, а не целевой таблицы (+ schema-qualified VFK) | 8 |
| F-3 | типы `short/float/double/Guid/TimeSpan/byte[]/DateTimeOffset` выпадают из TS-DTO/store | 9 |
| F-4 | NOT NULL FK: `number \| null` → `number` в `buildDto` (TS2322) | 9 |
| F-5 | неиспользуемый `idMain` (TS6133) — только сборка, не фильтрация (см. Q-9) | 10 |
| F-6 | `deleteItem(row.id, row.<nullable>)` (TS2345) | 10 |
| F-7 | пустой `import {}` и неиспользуемые `i18n/store/isAll` в `valid.ts` (TS6133) | 11 |

**В плане (🟠/🟡, технические — следуют коду/спеке эталона; добавлены 2026-11-02 по запросу «дополни план», оспоримы):**

| ID | Суть | Эталон / правило | Task |
|---|---|---|---|
| B-18 | три разных детектора аудита → единый: полный набор `IAuditableEntity` + `timestamptz` | `IAuditableEntity.cs:6-12` | 11a |
| B-21 | TODO ссылается на несуществующий `IDateTimeProvider` → убрать | Domain эталона: `DateTimeOffset.UtcNow` (`Company.cs:65`) | 11b |
| B-17, B-25 | поиск жёстко `t.name`, lookup берёт `code` вместо `name` → единая колонка отображения `name → title → первая NOT NULL строка` | `template-authoring-guide.md:445` | 11c |
| B-19 | LEFT JOIN по всем FK (`sys.tenant`, `created_by`…) → только FK с display-именем | `CompanyRepository.cs:178` | 11d |
| B-24 | `SortFields` склеен в строку, нет `id/isactive/createdat/updatedat` | `EmployeeRepository.cs:13-21` | 11e |
| F-11 | ручные `Tabs`+`Box` → `TabSection` | `FRONTEND_FORM_PATTERN.md:66`, `Employee/…/mtmTabs.tsx:19-33` | 11f |
| F-12 | ручной split, `maxWidth="xl"` всегда → `FormSplitLayout`; без детей — `sm` и без правой панели | `Employee/…/popupForm.tsx:49-52`, `DocTemplateType/…/popupForm.tsx:45` | 11f |
| F-14 | Cancel → `navigate(-1)` → явный путь списка | `FRONTEND_FORM_PATTERN.md:392` | 11g |
| F-20 | `SearchBar` всегда в обёртке `Box` → обёртка только при FK-фильтрах | `DocTemplateTypeListView/index.tsx:63` | 11g |
| F-21 | `IPagedResult` из `CompanyTypes` | так же в эталоне — **без изменений** (✅ no-op) | — |

**Технические выборы внутри скоупа (не архитектура, фиксирую явно — можно оспорить):**
- F-1: `IRefOption` импортируется из `@constants/DataModels/Organization/CompanyTypes` — ровно так делает сам эталон (8 мест, напр. `features/BankAccount/BankAccountAddEditView/store.ts:14`).
- F-3: в Task 9 `DateTimeOffset` (timestamptz) временно трактуется как дата (`Dayjs`/`DateField`, `YYYY-MM-DD`) — **перекрыто решением Q-7b → Task 22** (дата+время). `Guid/TimeSpan/byte[]/object` → TS `string`.
- F-4: `x: this.x ?? 0` — паттерн эталона (`features/Employee/EmployeeAddEditView/store.ts:120`); `validate('_all')` гарантирует, что 0 не уйдёт.
- B-2: `tenant_id` исключается также из FK-фильтров `ListFilter`/`GetList` (тот же корень; фильтр по tenant поверх обязательного `Must` бессмыслен).

**По решениям владельца (разобраны 2026-11-02 по одному, все ✅/❌ — см. § «Открытые решения»):** B-5, B-7…B-12, B-14…B-16, B-20, B-22, B-23, B-26, B-27, F-8…F-10, F-13, F-15…F-20, версия (Q-1), Scriban (Q-22) → Task 1b, 13, 15–32. Без изменений по решению: Q-5 (плоская раскладка), Q-14 (`UserId`), Q-19 (не воспроизводится), Q-20b (ref-таблицы как есть).

**Известные ограничения после плана (не регрессия, фиксируются):** у таблиц с `is_active` И `is_deleted` удаление = `Deactivate()`, `is_deleted` не выставляется (прямое следствие Q-6a, как эталон `CompanyService`); физический `DELETE` при ссылающихся записях → PostgreSQL 23503 → 500 (маппинга в 409 нет); Domain-файл конфликтного имени называется `Task.cs`, класс внутри — `TaskEntity` (Q-18a); генерация сущности, уже существующей в целевом проекте (напр. `Task`, `BankAccount` в эталоне), даёт коллизии имён — не поддерживается (Q-26); вкладка родителя фильтрует по ПЕРВОМУ подходящему FK ребёнка (несколько FK на одного родителя, напр. `from_account_id`/`to_account_id`, — только первый; ревью T24); создание из вкладки в режиме `editMode='page'` не переносит контекст родителя (сейчас недостижимо — вкладки рендерятся в popup); гонка `loadEntity` в popupForm (поздний ответ после закрытия/открытия) — существовала до плана; T24 выпускается только вместе с T25 (выбор ключа без системных FK); `created_by/updated_by/deleted_by` заполняются `UserId` (решение Q-14 B) — на DDL эталона с FK на `org.employee` возможно FK-нарушение; таблицы без `tenant_id` не поддерживаются — `#error` (Q-18b); длина строк не валидируется, её ограничивает БД (Q-17 B); раскладка по модулям — ручная (Q-5 C); таблица без единой не-системной колонки даст `SET` без полей (B-6 edge); таблица с `deleted_at` без `is_deleted` (B-18-класс); LLM-путь с `csharp_type` вида `int?` (D-22); парсер склеивает многословные типы до снятия скобок — `timestamp(3) with time zone` → `DateTime` (а не `DateTimeOffset`), `character varying(100)` → `sql_type=character` (существовало до плана; правка меняет `CSharpType` и вывод `default` — вне скоупа, ревью T21); схемы из LLM/агентского разбора без `SqlType` → `sql_type=""` → `date` остаётся `DateTime` (T21), а на фронте `timestamp` редактируется как дата — время теряется (подсказки MCP `SqlParsingPrompts` и `LlmParser/SystemPrompts` требуют `SqlType`, Q-52; схема без него по-прежнему принимается); пресет `default`: `fk.references_table | to_pascal_case` без отрезания схемы (`store.tsx.sbn:35,40`) — `fin.ref_currency` → `FinRefCurrency` при EntityName `RefCurrency` (существовало до плана, ревью T17); парсер не ставит `is_nullable=false` колонкам table-level PK (Q-36); имена таблиц — в единственном числе: `pluralize` к уже plural-имени даёт `settingses`, `newses` (ревью T15); одноимённые таблицы в разных схемах (`org.bank_account` + `fin.bank_account`) не поддерживаются — одна сущность/папка/маршрут; для i18n-цели FK (`name_kg`+`name_en`) список показывает локализованное имя, Lookup — базовое `name` (Q-40); **OT-1 (вне скоупа, существовало до плана, ревью T27b):** движок пишет предупреждения через `Console.WriteLine` в stdout (`Parser.cs:95`, `Generator.cs`, `PresetInfo.cs`), а MCP-сервер использует stdio-транспорт JSON-RPC — предупреждение во время `GenerateFiles`/`QuickGenerate` может попасть в поток протокола; поток для предупреждений движка не унифицирован (`TemplateRefResolver` — stderr). Отдельная задача. **OT-2 (вне скоупа, существовало до плана):** парсер вырезает `--`-комментарии без учёта строковых литералов (`'--'`, `E'…'`, `$$…$$`) — портит CREATE/ALTER с такими литералами; нужен мини-лексер (Q-49 C). Имена файлов хуков `useGet$table$s.ts` получают наивный суффикс `s` (`useGetOrderStatuss.ts`, `useGetRefCurrencys.ts`) — маршруты верные, косметика имён (ревью T38). Поля даты/времени (Q-42): при частичной правке сохранённого значения (стёрта секция) уходит прежнее валидное значение; nullable date/datetime при неполном вводе уходят как `null`; «время на стене» для `timestamp` отбрасывает доли секунды; таблицы без одиночного целочисленного PK `id` не поддерживаются — `#error` (Q-39); junction-таблицы (составной PK) и таблицы без `tenant_id` не дают вкладку у родителя (Q-53, Q-55; следствие Q-39 и Q-18b); FK и колонка с одинаковым ключом локали (FK `kind_id` и колонка `kind` → `kind`) — фрагмент `_locales.json` выдаёт ключ один раз (первое вхождение), обе колонки показываются под одной подписью (Q-35).

## Порядок выполнения

Задачи нумеровались по мере появления решений; **исполнять в таком порядке** (зависимости — в шапке каждой задачи):

1. **Подготовка:** Task 0 → Task 1 (харнесс, RED) → Task 1b (Scriban 7.5.3).
2. **🔴 сборка/рантайм:** Task 2 → 3 → 4 → 5 → 6 → **7 (контрольная точка)** → 8 → 9 → 10 → 11.
3. **Технические (🟠/🟡):** Task 11a → 11b → 11c → 11d → 11e → 11f → 11g.
4. **По принятым решениям:** Task 15 → 16 → 17 (🛑 версия `default`) → 18 → 19 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 27 → 28 → 29 → 30 → 31 → 32.
5. **Завершение:** Task 12 (GREEN + итоговый E0) → Task 14 (🛑 документация) → Task 13 (версия `clean-arch-v2.0`, последней).

Task E0 — процедура, вызываемая из задач с правками движка (1b, 15, 17, 21, 23, 27) и из Task 12.

## Файлы

Ниже — файлы задач 2–11 (🔴). Задачи 11a–32 перечисляют свои файлы в шапке; сводно они дополнительно затрагивают:
- **шаблоны** `templates/clean-arch/$table$/**` (все), новые: `Integration/*` (Task 26, 27), `**/__tests__/store.test.ts.sbn` (Task 32), `templates/clean-arch/preset.json` (Task 27, 13);
- **движок** (по решениям Q-0/Q-2/Q-3/Q-7/Q-8/Q-13/Q-22): `SQLFileGenerator.csproj`, `Generator.cs`, `Parser.cs`, `Structures.cs`, `TemplateVersioning/PresetInfo.cs`;
- **тесты**: `SqlGenerator.Tests/StringExtensionsTests.cs`, `ParserSqlTypeTests.cs`, `PresetInfoTests.cs`;
- **харнесс**: `tools/verify-clean-arch/{verify.ps1,fixture.sql,fixture_real.sql}`;
- `templates/default/preset.json` — только по STOP-гейту Task 17.

Задачи 2–11 (все — `templates/clean-arch/$table$/`):
- `Backend/Domain/$table$.cs.sbn` — Task 2, 3
- `Backend/DTOs/$table$Dto.cs.sbn` — Task 2, 4
- `Backend/Interfaces/I$table$Repository.cs.sbn` — Task 4
- `Backend/Repositories/$table$Repository.cs.sbn` — Task 2, 4, 5, 6
- `Backend/Services/$table$Service.cs.sbn`, `Backend/Validators/$table$Validators.cs.sbn` — Task 2
- `Frontend/$table$AddEditView/store.ts.sbn` — Task 2, 8, 9
- `Frontend/$table$AddEditView/base.tsx.sbn` — Task 2, 9
- `Frontend/$table$AddEditView/valid.ts.sbn` — Task 11 (полная замена, включает Task 2)
- `Frontend/$table$ListView/store.ts.sbn` — Task 2, 8
- `Frontend/$table$ListView/index.tsx.sbn` — Task 2, 10
- `Frontend/Api/useGet$table$s.ts.sbn` — Task 2
- `Frontend/Types/$table$Types.ts.sbn` — Task 9 (полная замена, включает Task 2)

Создаются в репо (харнесс, решение Q-15 ✅ A): `tools/verify-clean-arch/fixture.sql`, `tools/verify-clean-arch/verify.ps1`. Выходные файлы прогона — во `%TEMP%\sqlgen-clean-arch-verify\` (вне репо).

Не трогать: шаблоны `templates/default/$table$/**` (их вывод меняется только через движок — Task 17, контролируется E0), движок вне перечисленных решений, эталон `D:\Practice\core_clean_arch_template` (кроме гайда в Task 14 по согласованию). В рабочем дереве уже есть чужие незакоммиченные правки (`CLAUDE.md`, `AGENTS.md`, `SQL_GENERATOR_TEMPLATE_DEFECTS.md`) — **не включать их в коммиты** (только явные `git add <path>`).

---

### Task 0: Ветка

- [x] **Step 1:** Создать ветку от `master`

```bash
cd /d/Practice/sqlGenerator
git checkout -b fix/clean-arch-compile
```

Expected: `Switched to a new branch 'fix/clean-arch-compile'` (незакоммиченные чужие файлы переезжают в рабочее дерево ветки — это нормально, не коммитить их).

---

### Task 1: Харнесс проверки (RED-baseline)

**Files:**
- Create: `tools/verify-clean-arch/fixture.sql`
- Create: `tools/verify-clean-arch/verify.ps1`

- [x] **Step 1: DDL-фикстура.** Покрывает: schema-qualified имена, `tenant_id` FK (B-2), SERIAL PK (B-1), `is_active`+`is_deleted`+`deleted_*` (B-3/B-4), таблицу без аудита и `is_active` (B-6), FK с именем колонки ≠ целевой сущности `kind_id → RefWidgetKind` (F-2), NOT NULL FK (F-4), `smallint/uuid/double/date` (F-3), nullable первую строку (F-6), таблицу без обязательных полей + VFK `widget_id` (F-7, F-2 VFK), дочернюю таблицу (F-5). Имён `Widget*` в эталоне нет (проверено grep по `src`).

Записать в `tools/verify-clean-arch/fixture.sql`:

```sql
CREATE TABLE demo.ref_widget_kind (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    code        VARCHAR(50)  NOT NULL,
    name        VARCHAR(200) NOT NULL
);

CREATE TABLE demo.widget (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(200) NOT NULL,
    note        TEXT,
    kind_id     INT          NOT NULL REFERENCES demo.ref_widget_kind(id),
    priority    SMALLINT     NOT NULL,
    ext_uid     UUID,
    ratio       DOUBLE PRECISION,
    valid_from  DATE,
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,
    is_deleted  BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at  TIMESTAMPTZ,
    deleted_by  INT          REFERENCES org.employee(id),
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    created_by  INT          REFERENCES org.employee(id),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_by  INT          REFERENCES org.employee(id)
);

CREATE TABLE demo.widget_note (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    widget_id   INT          NOT NULL REFERENCES demo.widget(id),
    note        TEXT,
    flag        BOOLEAN      NOT NULL DEFAULT FALSE
);

CREATE TABLE demo.widget_opt (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    widget_id   INT,
    label       TEXT,
    enabled     BOOLEAN      NOT NULL DEFAULT FALSE
);
```

- [x] **Step 2: Скрипт.** Записать в `tools/verify-clean-arch/verify.ps1` (Windows PowerShell 5.1):

```powershell
param(
    [string]$Gen          = 'D:\Practice\sqlGenerator',
    [string]$Ref          = 'D:\Practice\core_clean_arch_template',
    [string]$Sql          = (Join-Path $PSScriptRoot 'fixture.sql'),
    [string]$Work         = (Join-Path $env:TEMP 'sqlgen-clean-arch-verify'),
    [string]$TemplatesRef = ''
)
$ErrorActionPreference = 'Stop'
$out   = Join-Path $Work 'out'
$be    = Join-Path $Work 'backend'
$fe    = Join-Path $Work 'frontend'
$refFe = Join-Path $Ref 'new_frontend_boilerplate'
$fail  = 0

foreach ($d in @($out, $be, $fe)) { if (Test-Path $d) { Remove-Item -Recurse -Force $d } }

# --- 1. Генерация (cwd = репо генератора: каталог templates резолвится от cwd, Program.cs) ---
$genArgs = @('run', '--project', (Join-Path $Gen 'SQLFileGenerator.csproj'), '--',
             '--sql', $sql, '--output', $out, '--preset', 'clean-arch')
if ($TemplatesRef) { $genArgs += @('--templates-ref', $TemplatesRef) }
Push-Location $Gen
try { & dotnet @genArgs | Out-Null } finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw 'Generator failed' }
$entities = @(Get-ChildItem $out -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Backend') })
Write-Host ('Entities: ' + (($entities | ForEach-Object { $_.Name }) -join ', '))

# --- 2. SQL: висячие запятые (B-6) ---
Get-ChildItem $out -Recurse -Filter '*Repository.cs' | ForEach-Object {
    $text = Get-Content -Raw $_.FullName
    if ($text -match ',\s*\r?\n\s*(WHERE|FROM)\b') {
        Write-Host "SQL FAIL: dangling comma in $($_.Name)"
        $fail++
    }
}

# --- 3. Backend: копия эталона + сген-код + dotnet build ---
robocopy (Join-Path $Ref 'new_backend_boilerplate') $be /E /XD bin obj tests .git /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'robocopy failed' }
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
            Copy-Item (Join-Path $src '*') $dst -Force
        }
    }
}
dotnet build (Join-Path $be 'src\Template_v1.API\Template_v1.API.csproj') -nologo '-clp:ErrorsOnly'
if ($LASTEXITCODE -ne 0) { Write-Host 'BACKEND FAIL'; $fail++ } else { Write-Host 'BACKEND OK' }

# --- 4. Frontend: раскладка + tsc по tsconfig эталона ---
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
            Copy-Item (Join-Path $src '*') $dst -Force
        }
    }
}
$feU  = $fe -replace '\\', '/'
$refU = $refFe -replace '\\', '/'
$tsconfig = @"
{
  "compilerOptions": {
    "target": "ES2022", "useDefineForClassFields": true, "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext", "skipLibCheck": true,
    "types": ["$refU/node_modules/vite/client"], "typeRoots": ["$refU/node_modules/@types"],
    "moduleResolution": "bundler", "allowImportingTsExtensions": true, "verbatimModuleSyntax": true,
    "moduleDetection": "force", "noEmit": true, "jsx": "react-jsx",
    "strict": true, "noUnusedLocals": true, "noUnusedParameters": true, "erasableSyntaxOnly": true,
    "noFallthroughCasesInSwitch": true,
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
```

> Флаги `compilerOptions` скопированы из `new_frontend_boilerplate/tsconfig.app.json` эталона (в т.ч. `noUnusedLocals`/`noUnusedParameters` — сборка эталона `tsc -b && vite build` падает на любой ошибке). Если в эталоне `tsconfig.app.json` изменится — синхронизировать.

- [x] **Step 3: Прогнать на текущем состоянии (RED)**

```powershell
powershell -ExecutionPolicy Bypass -File "D:\Practice\sqlGenerator\tools\verify-clean-arch\verify.ps1"
```

Expected (baseline, до исправлений): `SQL FAIL` минимум для `RefWidgetKindRepository.cs`; `BACKEND FAIL` с ошибками CS0266 (Reconstitute), CS0100 (`GetByTenant`), CS7036 (`Must`), CS0833 (дубль `DeletedAt`/`DeletedBy`); `FRONTEND FAIL` с TS2307 (`@constants/types`, `@api/Kind/…`, `@api/DemoWidget/…`), TS2339 (`priority`, `extUid`), TS2322 (`kindId`), TS6133 (`idMain`, `i18n`/`store`/`isAll` в `WidgetOpt…/valid.ts`), TS2345 (`row.note`). Сохранить вывод — это контрольная точка.

- [x] **Step 4: Коммит харнесса** (решение Q-15 ✅ A — харнесс живёт в репо; путь к эталону — параметр `-Ref`):
```bash
cd /d/Practice/sqlGenerator
git add tools/verify-clean-arch/verify.ps1 tools/verify-clean-arch/fixture.sql
git commit -m "test(tools): clean-arch verification harness (generate → dotnet build / tsc against reference)

Co-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```
Последующие задачи, дописывающие таблицы в `fixture.sql` (Task 18, 22, 23), коммитят его вместе со своими правками.

> Если сам эталон без сген-кода не собирается (проверка: временно закомментировать раскладку в скрипте) — остановиться и сообщить оператору; план предполагает зелёный эталон (на 2026-11-02 — зелёный, проверено аудитом).

---

### Task 1b: Обновить Scriban 6.0.0 → 7.5.3 (решение Q-22) — первая движковая задача

**Решение Q-22 (✅ 2026-11-02, вариант A):** до правок шаблонов, отдельным коммитом. Факт (2026-11-02): `Scriban 6.0.0` — NU1904 critical GHSA-5wr9-m6jw-xx44 + ряд high/moderate (`dotnet list package --vulnerable`); последняя 6.x (`6.6.0`) тоже уязвима; `7.5.3` — «no vulnerable packages» (проверено временным проектом в scratchpad). Scriban подключён только в `SQLFileGenerator.csproj:49`.

**Files:** Modify `SQLFileGenerator.csproj:49`

- [x] **Step 1:** `<PackageReference Include="Scriban" Version="6.0.0" />` → `<PackageReference Include="Scriban" Version="7.5.3" />`.
- [x] **Step 2:** `dotnet build SQLFileGenerator.sln --nologo` → без ошибок и без NU190x по Scriban. Если API изменился (ошибки в `Generator.cs` вокруг `ScriptObject.Import`/`TemplateContext`/`Template.Parse`) — свериться с документацией Scriban 7 через context7 (`resolve-library-id scriban`) и исправить минимально; изменения API показать оператору.
- [x] **Step 3:** `dotnet test SqlGenerator.Tests/SqlGenerator.Tests.csproj --nologo` → PASS; `dotnet list SQLFileGenerator.csproj package --vulnerable` → Scriban отсутствует в списке.
- [x] **Step 4: Аудит влияния (Task E0)** — ожидание: `rc=0` для **обоих** пресетов (вывод не изменился). Любое отличие — классифицировать и показать оператору до продолжения (изменение поведения рендера между major-версиями).
- [x] **Step 5:** `verify.ps1` → те же ошибки, что в RED-baseline Task 1 Step 3 (обновление не должно ни чинить, ни ломать сген-код).
- [x] **Step 6: Коммит** — `SQLFileGenerator.csproj` (+ `Generator.cs`, если правился); `build(deps): Scriban 6.0.0 → 7.5.3, closes GHSA-5wr9-m6jw-xx44 et al. (Q-22)` + `Co-Authored-By`.

- [x] **Step 7 (решение Q-22b ✅ B):** в `Generator.cs` (`new TemplateContext()`) превышение лимитов вывода/строк → исключение (`OnOutputLimit`/`OnStringLimit` = Throw; числовые лимиты 7.x не менять); тест в `SqlGenerator.Tests`: вывод > 1 МБ даёт ошибку, а не обрезку + генерация большой схемы без ошибок/обрезки; E0 повторно rc=0; отдельный коммит `fix(engine): Scriban 7 limits throw instead of silent truncation (Q-22b)`.

> Конструкции Scriban, на которых держится план (словарь `{}` с индексной записью, `array.join ",\n"` с auto-indent, `string.split | array.last`, `continue`, иммутабельный `array.add`, объект-литерал), проверены probe'ом на 6.0.0; на 7.5.3 их подтверждают прогоны харнесса в последующих задачах. При расхождении — остановиться и показать оператору.

---

### Task 2: Исключить `deleted_at`/`deleted_by` из `dto_columns` (B-4, B-13)

**Files:** все 12 шаблонов с фильтром `dto_columns` (см. § «Файлы»: Domain, DTOs, Repositories, Services, Validators, base, AddEdit store, valid, ListView index, ListView store, useGet$table$s, Types).

Колонки soft-delete — служебные (как `is_deleted`): в Domain они уже рендерятся отдельно (`Domain/$table$.cs.sbn:67-87`), в UPDATE пишутся отдельным блоком (`Repositories/…:125-129`). Попадание в `dto_columns` даёт дубли и позволяет клиенту выставлять пометку удаления. Эталон их в DTO не держит (`CreateCompanyDto.cs`).

- [x] **Step 1: Заменить условие фильтра во всех 12 файлах**

```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$"
grep -rl 'col.name != "is_deleted"$' . | while read -r f; do
  perl -i -pe 's/col\.name != "is_deleted"$/col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"/' "$f"
done
grep -rc 'col.name != "deleted_by"' . | grep -v ':0'
```

Expected: 12 строк вида `./…sbn:1`.

- [x] **Step 2: Коммит**

```bash
cd /d/Practice/sqlGenerator
git add templates/clean-arch
git commit -m "fix(clean-arch): exclude deleted_at/deleted_by from dto_columns (B-4, B-13)

Soft-delete columns leaked into Create/Update DTOs and were written twice in UPDATE
(CS0833 duplicate anonymous member + duplicate SET in SQL).

Co-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>"
```

---

### Task 3: PK не nullable в `Reconstitute` (B-1)

**Files:** Modify `templates/clean-arch/$table$/Backend/Domain/$table$.cs.sbn:132`

Свойство уже защищено `!col.is_primary_key` (стр. 71), параметр — нет; парсер для `SERIAL PRIMARY KEY` отдаёт `is_nullable = true`.

- [x] **Step 1: Правка**

old:
```
{{~   else if col.is_nullable && col.csharp_type != "string" ~}}
        {{ col.csharp_type }}? {{ col.name | to_camel_case }}{{ if !for.last }},{{ end }}
```
new:
```
{{~   else if col.is_nullable && !col.is_primary_key && col.csharp_type != "string" ~}}
        {{ col.csharp_type }}? {{ col.name | to_camel_case }}{{ if !for.last }},{{ end }}
```

- [x] **Step 2: Коммит** — `git add "templates/clean-arch/\$table\$/Backend/Domain/\$table\$.cs.sbn"`, сообщение `fix(clean-arch): non-nullable PK parameter in Reconstitute (B-1)` + строка `Co-Authored-By` как в Task 2.

---

### Task 4: Не генерировать `GetByTenant` и FK-фильтр по `tenant_id` (B-2)

**Files:**
- Modify: `Backend/Interfaces/I$table$Repository.cs.sbn:21`
- Modify: `Backend/Repositories/$table$Repository.cs.sbn:210, 265`
- Modify: `Backend/DTOs/$table$Dto.cs.sbn:96`

- [x] **Step 1: Интерфейс репозитория** — old:
```
{{~ for fk in foreign_keys ~}}
    Task<List<{{ entity_name }}ListDto>> GetBy
```
new:
```
{{~ for fk in foreign_keys ~}}
{{~   if fk.column_name == "tenant_id"; continue; end ~}}
    Task<List<{{ entity_name }}ListDto>> GetBy
```

- [x] **Step 2: Репозиторий, метод `GetBy*`** — old:
```
{{~ for fk in foreign_keys ~}}
    public async Task<List<{{ entity_name }}ListDto>> GetBy
```
new:
```
{{~ for fk in foreign_keys ~}}
{{~   if fk.column_name == "tenant_id"; continue; end ~}}
    public async Task<List<{{ entity_name }}ListDto>> GetBy
```

- [x] **Step 3: Репозиторий, фильтры `GetList`** — old:
```
{{~ for fk in foreign_keys ~}}
            .When(filter.
```
new:
```
{{~ for fk in foreign_keys ~}}
{{~   if fk.column_name == "tenant_id"; continue; end ~}}
            .When(filter.
```

- [x] **Step 4: `ListFilter` в DTO** — прочитать `Backend/DTOs/$table$Dto.cs.sbn:94-101`, сразу после строки `{{~ for fk in foreign_keys ~}}` (стр. 96) вставить строку:
```
{{~   if fk.column_name == "tenant_id"; continue; end ~}}
```

> `continue` внутри `{{~ … ~}}` в цикле уже используется в пресете (`Domain/$table$.cs.sbn:67-70`) и проверен на Scriban 6.0 (probe 2026-11-02).

- [x] **Step 5: Коммит** — 3 файла, `fix(clean-arch): skip tenant_id in GetBy*/FK filters (B-2)` + `Co-Authored-By`.

---

### Task 5: `WhereBuilder.Must` — 3-аргументная форма (B-3)

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn:202,204,335,337`

API эталона: только `Must(string condition, string paramName, object value)` (`Template_v1.Infrastructure/Persistence/Helpers/WhereBuilder.cs:12`); константы передаются параметром (`DepartmentRepository.cs:135`). Семантика (какие записи скрывать) не меняется — это вопрос Q-6.

- [x] **Step 1: Заменить все 4 вхождения**

```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$/Backend/Repositories"
perl -i -pe 's/\.Must\("NOT t\.is_deleted"\)/.Must("t.is_deleted = \@IsDeletedFilter", "IsDeletedFilter", false)/; s/\.Must\("t\.is_active = true"\)/.Must("t.is_active = \@IsActiveFilter", "IsActiveFilter", true)/' "\$table\$Repository.cs.sbn"
grep -n '\.Must(' "\$table\$Repository.cs.sbn"
```

Expected: 6 строк, у всех три аргумента (2× `TenantId`, 2× `IsDeletedFilter`, 2× `IsActiveFilter`).

- [x] **Step 2: Коммит** — `fix(clean-arch): use 3-arg WhereBuilder.Must (B-3)` + `Co-Authored-By`.

---

### Task 6: SQL-списки без висячих запятых (B-6)

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn` (header, UPDATE, GetById, GetList, GetBy×2)

Подход: списки SET/SELECT собираются массивами в header и рендерятся `array.join ",\n"`. Проверено probe'ом на Scriban 6.0: многострочный вывод выражения автоматически получает отступ строки, на которой стоит `{{`, поэтому разделитель — `",\n"` без пробелов; `array.add` не мутирует исходный массив. Заодно уходит дубль `t.id AS Id` в List (B-24, частично).

- [x] **Step 1: Header** — вставить перед закрывающим `~}}` header'а (после блока `soft_delete_condition`, стр. 49 `end`):

```
  # SQL-списки собираются массивами и склеиваются array.join (B-6: без висячих запятых)
  update_set = []
  for col in update_columns
    update_set = update_set | array.add ((col.name | to_snake_case) + " = @" + (col.name | to_pascal_case))
  end
  if has_is_active
    update_set = update_set | array.add "is_active = @IsActive"
  end
  if has_is_deleted
    update_set = update_set | array.add "is_deleted = @IsDeleted"
    update_set = update_set | array.add "deleted_at = @DeletedAt"
    update_set = update_set | array.add "deleted_by = @DeletedBy"
  end
  if has_audit
    update_set = update_set | array.add "updated_at = @UpdatedAt"
    update_set = update_set | array.add "updated_by = @UpdatedBy"
  end

  # SELECT для Detail/List: собственные колонки + display-имена FK/VFK + is_active
  dto_select = ["t.id AS Id"]
  for col in dto_columns
    dto_select = dto_select | array.add ("t." + (col.name | to_snake_case) + " AS " + (col.name | to_pascal_case))
    if col.is_foreign_key
      dto_select = dto_select | array.add ("fk_" + (col.name | to_snake_case) + ".name AS " + (col.name | remove_id_suffix | to_pascal_case) + "DisplayName")
    end
  end
  for vfk in virtual_foreign_keys
    dto_select = dto_select | array.add ("vfk_" + (vfk.column_name | to_snake_case) + ".name AS " + (vfk.column_name | remove_id_suffix | to_pascal_case) + "DisplayName")
  end
  if has_is_active
    dto_select = dto_select | array.add "t.is_active AS IsActive"
  end

  # SELECT для GetBy*: без JOIN
  plain_select = ["t.id AS Id"]
  for col in dto_columns
    plain_select = plain_select | array.add ("t." + (col.name | to_snake_case) + " AS " + (col.name | to_pascal_case))
  end
  if has_is_active
    plain_select = plain_select | array.add "t.is_active AS IsActive"
  end
```

> Display-имя FK по-прежнему `fk_x.name` — это B-5, решение Q-8; здесь только синтаксис.

- [x] **Step 2: UPDATE** — old (стр. 118-133):
```
              SET
{{~ for col in update_columns ~}}
                  {{ col.name | to_snake_case }} = @{{ col.name | to_pascal_case }},
{{~ end ~}}
{{~ if has_is_active ~}}
                  is_active = @IsActive,
{{~ end ~}}
{{~ if has_is_deleted ~}}
                  is_deleted = @IsDeleted,
                  deleted_at = @DeletedAt,
                  deleted_by = @DeletedBy,
{{~ end ~}}
{{~ if has_audit ~}}
                  updated_at = @UpdatedAt,
                  updated_by = @UpdatedBy
{{~ end ~}}
              WHERE id = @Id AND tenant_id = @TenantId",
```
new:
```
              SET
                  {{ update_set | array.join ",\n" }}
              WHERE id = @Id AND tenant_id = @TenantId",
```
(Анонимный объект параметров ниже не трогать: висячая запятая в C#-инициализаторе допустима.)

- [x] **Step 3: GetById** — old (стр. 165-185, от `$@"SELECT` до `FROM`):
```
            $@"SELECT
                t.id AS Id,
{{~ for col in dto_columns ~}}
```
…по…
```
{{~ if has_audit ~}}
                t.created_at AS CreatedAt,
                t.updated_at AS UpdatedAt
{{~ end ~}}
              FROM {{ table_name }} t
```
new (весь этот диапазон):
```
            $@"SELECT
                {{ dto_select | array.join ",\n" }}{{ if has_audit }},
                t.created_at AS CreatedAt,
                t.updated_at AS UpdatedAt{{ end }}
              FROM {{ table_name }} t
```

- [x] **Step 4: GetList, SELECT** — диапазон стр. 228-246 (от `$@"SELECT` в `QueryAsync<…ListDto>` до `FROM {{ table_name }} t`, включая ветку `{{~ else ~}} t.id AS Id`) заменить на:
```
            $@"SELECT
                {{ dto_select | array.join ",\n" }}
              FROM {{ table_name }} t
```

- [x] **Step 5: GetBy* (FK и VFK)** — в обоих методах (стр. 269-277 и 296-304) диапазон:
```
            @"SELECT
                t.id AS Id,
{{~ for col in dto_columns ~}}
                t.{{ col.name | to_snake_case }} AS {{ col.name | to_pascal_case }},
{{~ end ~}}
{{~ if has_is_active ~}}
                t.is_active AS IsActive
{{~ end ~}}
              FROM {{ table_name }} t
```
заменить на:
```
            @"SELECT
                {{ plain_select | array.join ",\n" }}
              FROM {{ table_name }} t
```

- [x] **Step 6: Прогон харнесса (backend-часть)**

```powershell
powershell -ExecutionPolicy Bypass -File "D:\Practice\sqlGenerator\tools\verify-clean-arch\verify.ps1"
```

Expected: строк `SQL FAIL` нет; `BACKEND OK`. (Frontend ещё FAIL — ожидаемо.) Визуально проверить `%TEMP%\sqlgen-clean-arch-verify\out\RefWidgetKind\Backend\Repositories\RefWidgetKindRepository.cs`: UPDATE `SET code = @Code,\n name = @Name\n WHERE …`, отступы ровные.

Если `BACKEND FAIL` — читать ошибки, сверить с Task 2-6; новых классов ошибок быть не должно. Если появились — остановиться и показать оператору.

- [x] **Step 7: Коммит** — `fix(clean-arch): build SQL lists via array.join, no dangling commas (B-6)` + `Co-Authored-By`.

---

### Task 7: Контрольная точка backend

- [x] **Step 1:** Показать оператору вывод Task 6 Step 6 и `git log --oneline master..` — подтвердить переход к frontend.

---

### Task 8: Импорты `IRefOption` и lookup-хуков (F-1, F-2)

**Files:**
- Modify: `Frontend/$table$AddEditView/store.ts.sbn` (header, стр. 35-45, 107-114)
- Modify: `Frontend/$table$ListView/store.ts.sbn` (header, стр. 37-47, блок `Promise.all` в `loadRefs`)

Имя lookup-хука = `EntityName` целевой таблицы: парсер строит его как `ToPascalCase` от имени без схемы (`Parser.cs:428-440`), шаблонный `to_pascal_case` режет по `.` и `_` одинаково, поэтому `references_table | string.split "." | array.last | to_pascal_case` даёт ровно `EntityName` (`demo.ref_widget_kind` → `RefWidgetKind`; probe 2026-11-02). Импорты дедуплицируются (две FK на одну таблицу).

- [x] **Step 1: Header обоих store** — вставить перед закрывающим `~}}`:

```
  # Сущность-цель lookup по FK/VFK (F-2): EntityName целевой таблицы, а не имя колонки
  lookup_entity = {}
  for fk in foreign_keys
    lookup_entity[fk.column_name] = fk.references_table | string.split "." | array.last | to_pascal_case
  end
  for vfk in virtual_foreign_keys
    lookup_entity[vfk.column_name] = vfk.references_table | string.split "." | array.last | to_pascal_case
  end
  lookup_imports = []
  for col in dto_columns
    if col.is_foreign_key && !(lookup_imports | array.contains lookup_entity[col.name])
      lookup_imports = lookup_imports | array.add lookup_entity[col.name]
    end
  end
  for vfk in virtual_foreign_keys
    if !(lookup_imports | array.contains lookup_entity[vfk.column_name])
      lookup_imports = lookup_imports | array.add lookup_entity[vfk.column_name]
    end
  end
```

- [x] **Step 2: Импорты обоих store** — old:
```
{{~ if has_fk || has_vfk ~}}
import type { IRefOption } from '@constants/types';
{{~ end ~}}
{{~ for col in dto_columns ~}}
{{~   if col.is_foreign_key ~}}
import { get{{ col.name | remove_id_suffix | to_pascal_case }}Lookup } from '@api/{{ col.name | remove_id_suffix | to_pascal_case }}/useGet{{ col.name | remove_id_suffix | to_pascal_case }}Lookup';
{{~   end ~}}
{{~ end ~}}
{{~ for vfk in virtual_foreign_keys ~}}
import { get{{ vfk.references_table | to_pascal_case }}Lookup } from '@api/{{ vfk.references_table | to_pascal_case }}/useGet{{ vfk.references_table | to_pascal_case }}Lookup';
{{~ end ~}}
```
new:
```
{{~ if has_fk || has_vfk ~}}
import type { IRefOption } from '@constants/DataModels/Organization/CompanyTypes';
{{~ end ~}}
{{~ for target in lookup_imports ~}}
import { get{{ target }}Lookup } from '@api/{{ target }}/useGet{{ target }}Lookup';
{{~ end ~}}
```

- [x] **Step 3: Вызовы в `Promise.all` обоих store** — заменить:
```
        get{{ col.name | remove_id_suffix | to_pascal_case }}Lookup(),
```
на
```
        get{{ lookup_entity[col.name] }}Lookup(),
```
и
```
        get{{ vfk.references_table | to_pascal_case }}Lookup(),
```
на
```
        get{{ lookup_entity[vfk.column_name] }}Lookup(),
```
Проверка: `grep -n "Lookup()" "…/store.ts.sbn"` — в обоих файлах нет `remove_id_suffix` и `references_table` в строках вызова.

> Имена полей `xxxRefs` и деструктуризация `xxxResult` остаются от имени колонки — они локальны и уникальны.

- [x] **Step 4: Коммит** — `fix(clean-arch): resolve lookup imports by target entity, IRefOption path (F-1, F-2)` + `Co-Authored-By`.

---

### Task 9: Полное покрытие типов колонок + NOT NULL FK (F-3, F-4)

**Files:**
- Replace: `Frontend/Types/$table$Types.ts.sbn`
- Modify: `Frontend/$table$AddEditView/store.ts.sbn`
- Modify: `Frontend/$table$AddEditView/base.tsx.sbn`

Вводится `ts_kind[col.name] ∈ {number, bool, date, string}` — единый маппинг C#→TS с fallback `string` (требование `Specs/template-authoring-guide.md` §5.1 эталона: ветка `else`).

Сниппет **K** (вставляется в header каждого из трёх файлов сразу после построения `dto_columns`):

```
  # TS-вид колонки (F-3): number | bool | date | string (fallback)
  ts_kind = {}
  for col in dto_columns
    cs_type = col.csharp_type
    if cs_type == "int" || cs_type == "long" || cs_type == "short" || cs_type == "decimal" || cs_type == "float" || cs_type == "double"
      ts_kind[col.name] = "number"
    else if cs_type == "bool"
      ts_kind[col.name] = "bool"
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      ts_kind[col.name] = "date"
    else
      ts_kind[col.name] = "string"
    end
  end
```

- [x] **Step 1: `Types/$table$Types.ts.sbn` — полная замена**

```
{{~
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end

  # TS-вид колонки (F-3): number | bool | date | string (fallback)
  ts_kind = {}
  for col in dto_columns
    cs_type = col.csharp_type
    if cs_type == "int" || cs_type == "long" || cs_type == "short" || cs_type == "decimal" || cs_type == "float" || cs_type == "double"
      ts_kind[col.name] = "number"
    else if cs_type == "bool"
      ts_kind[col.name] = "bool"
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      ts_kind[col.name] = "date"
    else
      ts_kind[col.name] = "string"
    end
  end

  has_is_active = false
  has_audit = false
  for col in columns
    if col.name == "is_active"; has_is_active = true; end
    if col.name == "created_at"; has_audit = true; end
  end
~}}
export interface I{{ entity_name }}ListDto {
  id: number;
{{~ for col in dto_columns ~}}
{{~   kind = ts_kind[col.name] ~}}
{{~   if col.is_foreign_key ~}}
  {{ col.name | to_camel_case }}: number{{ if col.is_nullable }} | null{{ end }};
  {{ col.name | remove_id_suffix | to_camel_case }}DisplayName: string | null;
{{~   else if kind == "bool" ~}}
  {{ col.name | to_camel_case }}: boolean;
{{~   else if kind == "number" ~}}
  {{ col.name | to_camel_case }}: number{{ if col.is_nullable }} | null{{ end }};
{{~   else ~}}
  {{ col.name | to_camel_case }}: string{{ if col.is_nullable }} | null{{ end }};
{{~   end ~}}
{{~ end ~}}
{{~ for vfk in virtual_foreign_keys ~}}
  {{ vfk.column_name | remove_id_suffix | to_camel_case }}DisplayName: string | null;
{{~ end ~}}
{{~ if has_is_active ~}}
  isActive: boolean;
{{~ end ~}}
}

export interface I{{ entity_name }}DetailDto {
  id: number;
{{~ for col in dto_columns ~}}
{{~   kind = ts_kind[col.name] ~}}
{{~   if kind == "bool" ~}}
  {{ col.name | to_camel_case }}: boolean;
{{~   else if kind == "number" ~}}
  {{ col.name | to_camel_case }}: number{{ if col.is_nullable }} | null{{ end }};
{{~   else ~}}
  {{ col.name | to_camel_case }}: string{{ if col.is_nullable }} | null{{ end }};
{{~   end ~}}
{{~ end ~}}
{{~ if has_audit ~}}
  createdAt: string;
  updatedAt: string;
{{~ end ~}}
}

export interface I{{ entity_name }}SaveDto {
{{~ for col in dto_columns ~}}
{{~   kind = ts_kind[col.name] ~}}
{{~   if kind == "bool" ~}}
  {{ col.name | to_camel_case }}: boolean;
{{~   else if kind == "number" ~}}
  {{ col.name | to_camel_case }}: number{{ if col.is_nullable }} | null{{ end }};
{{~   else if kind == "date" ~}}
  {{ col.name | to_camel_case }}: string | null;
{{~   else ~}}
  {{ col.name | to_camel_case }}: string{{ if col.is_nullable }} | null{{ end }};
{{~   end ~}}
{{~ end ~}}
}

export interface I{{ entity_name }}LookupDto {
  id: number;
  displayName: string;
}
```

(Неиспользуемая переменная `entity_camel` из старого header удалена — в теле не применялась.)

- [x] **Step 2: AddEdit `store.ts.sbn` — header.** Вставить сниппет **K** после блока `dto_columns`; затем заменить
```
    if col.csharp_type == "DateTime"; has_datetime = true; end
```
на
```
    if ts_kind[col.name] == "date"; has_datetime = true; end
```

- [x] **Step 3: AddEdit `store.ts.sbn` — объявления полей** (стр. 50-70). Заменить диапазон от `{{~ for col in dto_columns ~}}` после `id: number | null = null;` до соответствующего `{{~ end ~}}` на:
```
{{~ for col in dto_columns ~}}
{{~   is_fk_col = col.is_foreign_key
      if !is_fk_col
        is_fk_col = vfk_col_names | array.contains col.name
      end
      kind = ts_kind[col.name] ~}}
{{~   if kind == "number" && (is_fk_col || col.is_nullable) ~}}
  {{ col.name | to_camel_case }}: number | null = null;
{{~   else if kind == "number" ~}}
  {{ col.name | to_camel_case }} = 0;
{{~   else if kind == "bool" ~}}
  {{ col.name | to_camel_case }} = false;
{{~   else if kind == "date" ~}}
  {{ col.name | to_camel_case }}: Dayjs | null = null;
{{~   else if col.is_nullable ~}}
  {{ col.name | to_camel_case }}: string | null = null;
{{~   else ~}}
  {{ col.name | to_camel_case }} = '';
{{~   end ~}}
{{~ end ~}}
```

- [x] **Step 4: AddEdit `store.ts.sbn` — `loadEntity`** (стр. 139): `{{~   if col.csharp_type == "DateTime" ~}}` → `{{~   if ts_kind[col.name] == "date" ~}}`.

- [x] **Step 5: AddEdit `store.ts.sbn` — `buildDto`** (стр. 164-170) заменить на:
```
{{~ for col in dto_columns ~}}
{{~   is_fk_col = col.is_foreign_key
      if !is_fk_col
        is_fk_col = vfk_col_names | array.contains col.name
      end
      kind = ts_kind[col.name] ~}}
{{~   if kind == "date" ~}}
      {{ col.name | to_camel_case }}: this.{{ col.name | to_camel_case }}?.format('YYYY-MM-DD') ?? null,
{{~   else if kind == "number" && is_fk_col && !col.is_nullable ~}}
      {{ col.name | to_camel_case }}: this.{{ col.name | to_camel_case }} ?? 0,
{{~   else ~}}
      {{ col.name | to_camel_case }}: this.{{ col.name | to_camel_case }},
{{~   end ~}}
{{~ end ~}}
```

- [x] **Step 6: AddEdit `store.ts.sbn` — `clearStore`** (стр. 203-223) заменить цикл на:
```
{{~ for col in dto_columns ~}}
{{~   is_fk_col = col.is_foreign_key
      if !is_fk_col
        is_fk_col = vfk_col_names | array.contains col.name
      end
      kind = ts_kind[col.name] ~}}
{{~   if kind == "number" && (is_fk_col || col.is_nullable) ~}}
    this.{{ col.name | to_camel_case }} = null;
{{~   else if kind == "number" ~}}
    this.{{ col.name | to_camel_case }} = 0;
{{~   else if kind == "bool" ~}}
    this.{{ col.name | to_camel_case }} = false;
{{~   else if kind == "date" || col.is_nullable ~}}
    this.{{ col.name | to_camel_case }} = null;
{{~   else ~}}
    this.{{ col.name | to_camel_case }} = '';
{{~   end ~}}
{{~ end ~}}
```

- [x] **Step 7: `base.tsx.sbn`.** Вставить сниппет **K** после `dto_columns`; в header заменить
```
    if col.csharp_type == "DateTime"; has_datetime = true; end
    if col.is_foreign_key; has_fk = true; end
    if col.csharp_type == "bool"; has_bool = true; end
```
на
```
    if ts_kind[col.name] == "date"; has_datetime = true; end
    if col.is_foreign_key; has_fk = true; end
    if ts_kind[col.name] == "bool"; has_bool = true; end
```
В теле: после блока `is_fk_col = …` (стр. 41-44) дописать в тот же `{{~ … ~}}` строку `kind = ts_kind[col.name]` (перед `~}}`), и заменить условия веток:

> В ячейках таблицы `\|\|` — экранирование markdown; в шаблоне это обычный `||`.

| было | стало |
|---|---|
| `{{~   else if col.csharp_type == "bool" ~}}` | `{{~   else if kind == "bool" ~}}` |
| `{{~   else if col.csharp_type == "DateTime" ~}}` | `{{~   else if kind == "date" ~}}` |
| `{{~   else if col.csharp_type == "string" && !col.is_nullable ~}}` | `{{~   else if kind == "string" && !col.is_nullable ~}}` |
| `{{~   else if col.csharp_type == "string" && col.is_nullable ~}}` | `{{~   else if kind == "string" && col.is_nullable ~}}` |
| `{{~   else if (col.csharp_type == "int" \|\| col.csharp_type == "long" \|\| col.csharp_type == "decimal") && !col.is_nullable ~}}` | `{{~   else if kind == "number" && !col.is_nullable ~}}` |
| `{{~   else if (col.csharp_type == "int" \|\| col.csharp_type == "long" \|\| col.csharp_type == "decimal") && col.is_nullable ~}}` | `{{~   else if kind == "number" && col.is_nullable ~}}` |

Проверка: `grep -n 'csharp_type ==' base.tsx.sbn store.ts.sbn` (в `$table$AddEditView`) — совпадения только внутри сниппета **K**.

- [x] **Step 8: Коммит** — `fix(clean-arch): full C#→TS type coverage, NOT NULL FK in buildDto (F-3, F-4)` + `Co-Authored-By`.

---

### Task 10: ListView — `idMain` и имя при удалении (F-5, F-6)

**Files:** Modify `Frontend/$table$ListView/index.tsx.sbn:51, 140-144`

- [x] **Step 1: F-5** — old:
```
const {{ entity_name }}ListView = observer(function {{ entity_name }}ListView({ editMode = 'popup', idMain }: Props) {
```
new:
```
// idMain передаётся из mtmTabs родителя; фильтрация списка по родителю не реализована — открытый вопрос Q-9.
const {{ entity_name }}ListView = observer(function {{ entity_name }}ListView({ editMode = 'popup' }: Props) {
```
(`idMain?: number` в `interface Props` оставить — его передаёт `mtmTabs.tsx.sbn:92,97,126,131`.)

- [x] **Step 2: F-6** — old:
```
{{~ if first_display_col ~}}
        onDelete={(row) => store.deleteItem(row.id, row.{{ first_display_col.name | to_camel_case }})}
```
new:
```
{{~ if first_display_col && first_display_col.is_nullable ~}}
        onDelete={(row) => store.deleteItem(row.id, row.{{ first_display_col.name | to_camel_case }} ?? String(row.id))}
{{~ else if first_display_col ~}}
        onDelete={(row) => store.deleteItem(row.id, row.{{ first_display_col.name | to_camel_case }})}
```

- [x] **Step 3: Коммит** — `fix(clean-arch): ListView unused idMain, nullable delete label (F-5, F-6)` + `Co-Authored-By`.

---

### Task 11: `valid.ts` — согласованные импорты и пустой случай (F-7)

**Files:** Replace `Frontend/$table$AddEditView/valid.ts.sbn`

Флаги импортов вычисляются по тем же условиям, что и рендер блоков; без проверок — валидатор-заглушка (параметры с `_` не нарушают `noUnusedParameters`).

- [x] **Step 1: Полная замена файла**

```
{{~
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end

  vfk_col_names = []
  for vfk in virtual_foreign_keys
    vfk_col_names = vfk_col_names | array.add vfk.column_name
  end

  # TS-вид колонки (F-3): number | bool | date | string (fallback)
  ts_kind = {}
  for col in dto_columns
    cs_type = col.csharp_type
    if cs_type == "int" || cs_type == "long" || cs_type == "short" || cs_type == "decimal" || cs_type == "float" || cs_type == "double"
      ts_kind[col.name] = "number"
    else if cs_type == "bool"
      ts_kind[col.name] = "bool"
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      ts_kind[col.name] = "date"
    else
      ts_kind[col.name] = "string"
    end
  end

  needs_check_required = false
  needs_check_id = false
  for col in dto_columns
    is_fk = col.is_foreign_key
    if !is_fk
      is_fk = vfk_col_names | array.contains col.name
    end
    if !col.is_nullable && ts_kind[col.name] != "bool" && !is_fk
      needs_check_required = true
    end
    if is_fk && !col.is_nullable
      needs_check_id = true
    end
  end
  has_checks = needs_check_required || needs_check_id
~}}
{{~ if has_checks ~}}
import { {{ if needs_check_required }}checkRequired{{ if needs_check_id }}, {{ end }}{{ end }}{{ if needs_check_id }}checkId{{ end }} } from '@/helpers/ValidationHelper';
import i18n from 'i18next';
{{~ end ~}}
import type {{ entity_name }}FormStore from './store';

{{~ if !has_checks ~}}
// Обязательных полей нет — валидация всегда успешна.
export const validate = (_fieldName: string, _store: {{ entity_name }}FormStore): boolean => true;
{{~ else ~}}
export const validate = (fieldName: string, store: {{ entity_name }}FormStore): boolean => {
  const isAll = fieldName === '_all';
  let isValid = true;
{{~ for col in dto_columns ~}}
{{~   is_fk_col = col.is_foreign_key
      if !is_fk_col
        is_fk_col = vfk_col_names | array.contains col.name
      end
      kind = ts_kind[col.name] ~}}
{{~   if kind == "bool" || col.is_nullable ~}}
{{~   else if is_fk_col ~}}

  if (isAll || fieldName === '{{ col.name | to_camel_case }}') {
    if (!checkId(store.{{ col.name | to_camel_case }})) {
      store.errors['{{ col.name | to_camel_case }}'] = i18n.t('message:error.chooseValue');
      isValid = false;
    } else {
      delete store.errors['{{ col.name | to_camel_case }}'];
    }
  }
{{~   else if kind == "date" ~}}

  if (isAll || fieldName === '{{ col.name | to_camel_case }}') {
    if (!checkRequired(store.{{ col.name | to_camel_case }}?.format('YYYY-MM-DD'))) {
      store.errors['{{ col.name | to_camel_case }}'] = i18n.t('message:error.fieldRequired');
      isValid = false;
    } else {
      delete store.errors['{{ col.name | to_camel_case }}'];
    }
  }
{{~   else ~}}

  if (isAll || fieldName === '{{ col.name | to_camel_case }}') {
    if (!checkRequired(store.{{ col.name | to_camel_case }})) {
      store.errors['{{ col.name | to_camel_case }}'] = i18n.t('message:error.fieldRequired');
      isValid = false;
    } else {
      delete store.errors['{{ col.name | to_camel_case }}'];
    }
  }
{{~   end ~}}
{{~ end ~}}

  return isValid;
};
{{~ end ~}}
```

Соответствие флагам: блок рендерится только для `!nullable && kind != bool`; FK → `checkId` (`needs_check_id`), остальные → `checkRequired` (`needs_check_required`) — условия совпадают с header.

- [x] **Step 2: Коммит** — `fix(clean-arch): valid.ts imports consistent with emitted checks (F-7)` + `Co-Authored-By`.

---

### Task 11a: Единый детектор аудита (B-18)

**Files:** Modify `Backend/Domain/$table$.cs.sbn:2-9`, `Backend/DTOs/$table$Dto.cs.sbn:10-14`, `Backend/Repositories/$table$Repository.cs.sbn:11-26`, `Frontend/Types/$table$Types.ts.sbn` (header)

Сейчас Domain считает аудит при любой из 4 колонок, DTO/Repo/Types — при наличии `created_at`. `IAuditableEntity` требует все 4 (`DateTimeOffset CreatedAt/UpdatedAt`, `int? CreatedBy/UpdatedBy`), а `Create()` пишет `DateTimeOffset.UtcNow` → для `timestamp` без tz (`DateTime`) — ошибка компиляции.

Сниппет **A**:
```
  # Аудит (B-18): только полный набор IAuditableEntity и timestamptz
  audit_count = 0
  audit_tz_ok = true
  for col in columns
    if col.name == "created_at" || col.name == "updated_at" || col.name == "created_by" || col.name == "updated_by"
      audit_count = audit_count + 1
      if (col.name == "created_at" || col.name == "updated_at") && col.csharp_type != "DateTimeOffset"
        audit_tz_ok = false
      end
    end
  end
  has_audit = audit_count == 4 && audit_tz_ok
```

- [x] **Step 1: Domain** — блок стр. 2-9 (`# Detect audit fields` … `end` цикла) заменить сниппетом **A**.
- [x] **Step 2: DTO, Repository, Types** — удалить строку `has_audit = false` и проверку `created_at` (`if col.name == "created_at"; has_audit = true; end` в DTO/Types; трёхстрочный `if col.name == "created_at" … has_audit = true … end` в Repository); сразу после соответствующего цикла `for col in columns … end` вставить сниппет **A**.
- [x] **Step 3:** `grep -rn 'has_audit = true' "templates/clean-arch"` → пусто; `grep -rln 'audit_count == 4' "templates/clean-arch"` → 4 файла.
- [x] **Step 4: Коммит** — `fix(clean-arch): single audit detector matching IAuditableEntity (B-18)` + `Co-Authored-By`.

> Ограничение: таблица с частичным аудитом (напр. только `created_at`) теперь идёт как «без аудита» — колонка останется обычным свойством/колонкой INSERT. Это осознанно: эталон частичного аудита не имеет.

---

### Task 11b: Убрать ссылку на несуществующий `IDateTimeProvider` (B-21)

**Files:** Modify `Backend/Domain/$table$.cs.sbn:118,165,176,190,199`

- [x] **Step 1:**
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$/Backend/Domain"
perl -i -pe 's| // TODO: Заменить на IDateTimeProvider\.UtcNow||' "\$table\$.cs.sbn"
grep -c 'IDateTimeProvider' "\$table\$.cs.sbn"
```
Expected: `0`.
- [x] **Step 2: Коммит** — `fix(clean-arch): drop TODO referencing nonexistent IDateTimeProvider (B-21)` + `Co-Authored-By`.

---

### Task 11c: Колонка отображения/поиска (B-17, B-25)

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn` (header; `GetList` стр. 206; блок `lookup_display_col` стр. 317-325; `Lookup` стр. 339-354)

- [x] **Step 1: Header** — в конец header'а вставить:
```
  # Колонка отображения/поиска (B-17, B-25): name → title → первая NOT NULL строка не-FK
  display_col = null
  for col in dto_columns
    if col.name == "name" && col.csharp_type == "string"; display_col = col; end
  end
  if display_col == null
    for col in dto_columns
      if col.name == "title" && col.csharp_type == "string"; display_col = col; end
    end
  end
  if display_col == null
    for col in dto_columns
      if display_col == null && col.csharp_type == "string" && !col.is_foreign_key && !col.is_nullable
        display_col = col
      end
    end
  end
```
- [x] **Step 2: Поиск в `GetList`** — old:
```
            .When(filter.Search, "(t.name ILIKE '%' || @Search || '%')", "Search") // TODO: Настройте поля для поиска
```
new:
```
{{~ if display_col ~}}
            .When(filter.Search, "t.{{ display_col.name | to_snake_case }} ILIKE '%' || @Search || '%'", "Search")
{{~ end ~}}
```
- [x] **Step 3: Lookup** — удалить блок
```
{{~
  # Lookup: find best display name column
  lookup_display_col = null
  for col in dto_columns
    if col.csharp_type == "string" && !col.is_foreign_key && !col.is_nullable && lookup_display_col == null
      lookup_display_col = col
    end
  end
~}}
```
и в методе `Lookup` заменить все `lookup_display_col` на `display_col`:
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$/Backend/Repositories"
perl -i -pe 's/\blookup_display_col\b/display_col/g' "\$table\$Repository.cs.sbn"
grep -n 'lookup_display_col\|display_col' "\$table\$Repository.cs.sbn"
```
Expected: `lookup_display_col` не встречается; `display_col` — в header и в `GetList`/`Lookup`.
- [x] **Step 4: Коммит** — `fix(clean-arch): shared display/search column name→title→first required string (B-17, B-25)` + `Co-Authored-By`.

---

### Task 11d: JOIN только для FK с display-именем (B-19)

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn` (header; JOIN-циклы в `GetById` и `GetList`)

`dto_select` (Task 6) берёт `fk_x.name` только для FK из `dto_columns`; JOIN на `sys.tenant`, `created_by`, `updated_by` не используется. Условие `AND fk.tenant_id = t.tenant_id` (как `CompanyRepository.cs:178`) **не добавляется**: колонки целевой таблицы шаблону неизвестны (см. Q-8).

- [x] **Step 1: Header** — в конец header'а:
```
  display_fk_names = []
  for col in dto_columns
    if col.is_foreign_key
      display_fk_names = display_fk_names | array.add col.name
    end
  end
```
- [x] **Step 2:** в обоих местах (`GetById`, `GetList`) old:
```
{{~ for fk in foreign_keys ~}}
              LEFT JOIN
```
new:
```
{{~ for fk in foreign_keys ~}}
{{~   if !(display_fk_names | array.contains fk.column_name); continue; end ~}}
              LEFT JOIN
```
- [x] **Step 3: Коммит** — `fix(clean-arch): join only FKs that provide display names (B-19)` + `Co-Authored-By`.

---

### Task 11e: `SortFields` — по строке на поле, полный набор (B-24)

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn` (header; стр. 63-68)

Ключи — lowercase без разделителей (`SortBuilder.cs:14` делает `ToLowerInvariant`), как `EmployeeRepository.cs:13-21`.

- [x] **Step 1: Header** — в самый конец header'а (после сниппета **A** из Task 11a — нужен `has_audit`):
```
  # SortFields (B-24)
  sort_fields = ['["id"] = "t.id"']
  for col in dto_columns
    sort_fields = sort_fields | array.add ('["' + (col.name | to_camel_case | string.downcase) + '"] = "t.' + (col.name | to_snake_case) + '"')
  end
  if has_is_active
    sort_fields = sort_fields | array.add '["isactive"] = "t.is_active"'
  end
  if has_audit
    sort_fields = sort_fields | array.add '["createdat"] = "t.created_at"'
    sort_fields = sort_fields | array.add '["updatedat"] = "t.updated_at"'
  end
```
- [x] **Step 2:** old:
```
    private static readonly Dictionary<string, string> SortFields = new()
    {
{{~ for col in dto_columns ~}}
        ["{{ col.name | to_camel_case | string.downcase }}"] = "t.{{ col.name | to_snake_case }}"{{~ if !for.last ~}},{{~ end ~}}
{{~ end ~}}
    };
```
new:
```
    private static readonly Dictionary<string, string> SortFields = new()
    {
        {{ sort_fields | array.join ",\n" }}
    };
```
- [x] **Step 3: Коммит** — `fix(clean-arch): SortFields one per line incl. id/isactive/audit (B-24)` + `Co-Authored-By`.

---

### Task 11f: UI-kit `TabSection` и `FormSplitLayout` (F-11, F-12)

**Files:** Modify `Frontend/$table$AddEditView/mtmTabs.tsx.sbn:42-138`; Replace `Frontend/$table$AddEditView/popupForm.tsx.sbn`

API эталона: `TabSectionProps { value; onChange; tabs: ReactNode; children; orientation?; dataCy? }`, `FormSplitLayoutProps { left; right?; dataCy? }` (`ui-kit/types.ts:348-361`), оба экспортируются из `@ui-kit` (`ui-kit/index.ts:83-84`).

- [x] **Step 1: `mtmTabs.tsx.sbn`** — ветку `{{~ if has_children || has_virtual_children ~}}` … до `{{~ else ~}}` (стр. 42-139) заменить на:
```
{{~ if has_children || has_virtual_children ~}}
import { useState } from 'react';
import { Tab, TabSection } from '@ui-kit';
import { useTranslation } from 'react-i18next';
{{~ for child in child_tables ~}}
import {{ child.entity_name }}ListView from '@features/{{ child.entity_name }}/{{ child.entity_name }}ListView';
{{~ end ~}}
{{~ for child in virtual_child_tables ~}}
import {{ child.entity_name }}ListView from '@features/{{ child.entity_name }}/{{ child.entity_name }}ListView';
{{~ end ~}}
import type { ListEditMode, TabOrientation } from '@constants/listView';

interface Props {
  {{ entity_camel }}Id: number;
  editMode?: ListEditMode;
  orientation?: TabOrientation;
}

const {{ entity_name }}MtmTabs = ({ {{ entity_camel }}Id, editMode = 'popup', orientation = 'horizontal' }: Props) => {
  const { t } = useTranslation();
  const [tab, setTab] = useState(0);

  return (
    <TabSection
      value={tab}
      onChange={(_e, v) => setTab(v)}
      orientation={orientation}
      tabs={
        <>
{{~ for child in child_tables ~}}
          <Tab label={t('label:{{ child.entity_name | to_camel_case }}.title')} data-cy="{{ entity_camel }}-mtm-tab-{{ child.entity_name | to_camel_case }}" />
{{~ end ~}}
{{~ for child in virtual_child_tables ~}}
          <Tab label={t('label:{{ child.entity_name | to_camel_case }}.title')} data-cy="{{ entity_camel }}-mtm-tab-{{ child.entity_name | to_camel_case }}" />
{{~ end ~}}
        </>
      }
      dataCy="{{ entity_camel }}-mtm-tabs"
    >
{{~ for child in child_tables ~}}
      {tab === {{ for.index }} && <{{ child.entity_name }}ListView idMain={ {{ entity_camel }}Id} editMode={editMode} />}
{{~ end ~}}
{{~ for child in virtual_child_tables ~}}
      {tab === {{ for.index + (child_tables | array.size) }} && <{{ child.entity_name }}ListView idMain={ {{ entity_camel }}Id} editMode={editMode} />}
{{~ end ~}}
    </TabSection>
  );
};

export default {{ entity_name }}MtmTabs;
{{~ else ~}}
```
(Header стр. 1-41 и ветка `else` — без изменений.)

- [x] **Step 2: `popupForm.tsx.sbn` — полная замена**
```
{{~
  entity_camel = entity_name | to_camel_case

  # Есть ли дочерние таблицы — та же логика, что в mtmTabs.tsx.sbn
  has_children = false
  for tbl in all_tables
    if tbl.table_name != table_name
      for fk in tbl.foreign_keys
        if fk.references_table == table_name; has_children = true; end
      end
    end
  end
  for tbl in virtual_all_tables
    if tbl.table_name != table_name
      for fk in tbl.foreign_keys
        if fk.references_table == table_name; has_children = true; end
      end
    end
  end
~}}
import { useEffect, useState } from 'react';
import { observer } from 'mobx-react';
import { FormDialog{{ if has_children }}, FormSplitLayout{{ end }} } from '@ui-kit';
import { useTranslation } from 'react-i18next';
import { create{{ entity_name }}FormStore } from './store';
import {{ entity_name }}AddEditBase from './base';
{{~ if has_children ~}}
import {{ entity_name }}MtmTabs from './mtmTabs';
{{~ end ~}}

interface Props {
  openPanel: boolean;
  id: number | null;
  onBtnCancelClick: () => void;
  onSaveClick: () => void;
}

const {{ entity_name }}PopupForm = observer(function {{ entity_name }}PopupForm({
  openPanel,
  id,
  onBtnCancelClick,
  onSaveClick,
}: Props) {
  const { t } = useTranslation();
  const [store] = useState(create{{ entity_name }}FormStore);

  useEffect(() => {
    if (openPanel) {
      store.clearStore();
      store.doLoad(id);
    }
  }, [openPanel, id, store]);

  const handleCancel = () => {
    store.clearStore();
    onBtnCancelClick();
  };

  return (
    <FormDialog
      open={openPanel}
      onClose={handleCancel}
      title={id ? t('label:{{ entity_camel }}.edit{{ entity_name }}') : t('label:{{ entity_camel }}.new{{ entity_name }}')}
      onSave={() => store.onSaveClick(() => onSaveClick())}
      isSaving={store.isSaving}
      saveLabel={t('common:save')}
      cancelLabel={t('common:cancel')}
      maxWidth="{{ if has_children }}xl{{ else }}sm{{ end }}"
      dataCy="{{ entity_camel }}-popup"
    >
{{~ if has_children ~}}
      <FormSplitLayout
        left={<{{ entity_name }}AddEditBase store={store} />}
        right={store.id ? <{{ entity_name }}MtmTabs {{ entity_camel }}Id={store.id} editMode="popup" orientation="horizontal" /> : undefined}
      />
{{~ else ~}}
      <{{ entity_name }}AddEditBase store={store} />
{{~ end ~}}
    </FormDialog>
  );
});

export default {{ entity_name }}PopupForm;
```
- [x] **Step 3: Коммит** — `fix(clean-arch): use ui-kit TabSection/FormSplitLayout (F-11, F-12)` + `Co-Authored-By`.

---

### Task 11g: Cancel на явный путь, обёртка SearchBar (F-14, F-20)

**Files:** Modify `Frontend/$table$AddEditView/index.tsx.sbn:35`, `Frontend/$table$ListView/index.tsx.sbn:101-127`

- [x] **Step 1: F-14** — old:
```
        <MuiButton onClick={() => navigate(-1)} data-cy="{{ entity_camel }}-page-cancel-btn">
```
new:
```
        <MuiButton onClick={() => navigate('/user/{{ route_name }}s')} data-cy="{{ entity_camel }}-page-cancel-btn">
```
(Формат пути — как у Save в том же файле; сменится вместе с Q-2.)

- [x] **Step 2: F-20** — old:
```
      <Box sx={{ '{{' }} mb: 2, display: 'flex', gap: 1, alignItems: 'center' {{ '}}' }}>
        <SearchBar
```
new:
```
{{~ if has_fk || has_vfk ~}}
      <Box sx={{ '{{' }} mb: 2, display: 'flex', gap: 1, alignItems: 'center' {{ '}}' }}>
{{~ end ~}}
        <SearchBar
```
и old (закрытие обёртки после цикла `SelectField`):
```
{{~ end ~}}
      </Box>

      <DataTable<
```
new:
```
{{~ end ~}}
{{~ if has_fk || has_vfk ~}}
      </Box>
{{~ end ~}}

      <DataTable<
```
- [x] **Step 3: Коммит** — `fix(clean-arch): explicit cancel path, SearchBar wrapper only with filters (F-14, F-20)` + `Co-Authored-By`.

---

### Task 12: Полная проверка (GREEN)

- [ ] **Step 1: Харнесс**

```powershell
powershell -ExecutionPolicy Bypass -File "D:\Practice\sqlGenerator\tools\verify-clean-arch\verify.ps1"
```

Expected: `BACKEND OK`, `FRONTEND OK`, `TOTAL FAILURES: 0`, exit code 0.

- [x] **Step 2: Регрессия на реальных таблицах эталона.** Скопировать DDL `org.bank_account` и `task.task` из `D:\Practice\core_clean_arch_template\DB_Migration\Template_v1_migration_Core.sql` в `tools/verify-clean-arch/fixture_real.sql` (в репо — вторая регрессионная фикстура) и прогнать:

```powershell
powershell -ExecutionPolicy Bypass -File "D:\Practice\sqlGenerator\tools\verify-clean-arch\verify.ps1" -Sql "D:\Practice\sqlGenerator\tools\verify-clean-arch\fixture_real.sql"
```

Expected: `BACKEND OK`. Frontend на этих таблицах может упасть на TS2307 для lookup'ов таблиц, которых нет в выборке (`task.meeting`, `task.ref_task_status`, `org.employee` — сген-API для них не создаётся, а в эталоне имена хуков другие). Это **не регрессия плана** — зафиксировать вывод и показать оператору (относится к Q-8/Q-11). Имя сущности `Task` (B-27) может дать конфликт с `System.Threading.Tasks.Task` — тоже зафиксировать, не чинить.

- [ ] **Step 3: Шаблоны `default` не тронуты; тесты; итоговый E0**

```bash
cd /d/Practice/sqlGenerator
git diff --stat master -- 'templates/default/$table$' 'templates/default/api' 'templates/default/constants'
dotnet test SqlGenerator.Tests/SqlGenerator.Tests.csproj --nologo
```

Expected: пустой diff по шаблонам `default` (меняться может только `templates/default/preset.json` — по STOP-гейту Task 17); `Passed!` без падений. Затем — итоговый Task E0 (baseline = `master`): в `diff-default.txt` допустимы **только** отличия camelCase из Task 17 (Q-3); всё прочее — регрессия. Правки `*.cs` движка ожидаемы (Task 1b, 15, 17, 21, 23, 27).

- [ ] **Step 4: Показать оператору** итог Steps 1-3 и `git log --oneline master..`.

---

### Task 13: Версия пресета `clean-arch-v2.0` (решение Q-1) — выполнять **последней**, после Task 15–27

**Решение Q-1 (✅ 2026-11-02):** `clean-arch-v2.0` (breaking по ADR-0004: меняются маршруты, коды прав, состав DTO, `DateOnly`, механизм удаления, i18n-ключи). Проекты на `clean-arch-v1.0` защищены пиннингом `.sqlgen.json`.

- [ ] **Step 1:** `templates/clean-arch/preset.json` → `{ "name": "clean-arch", "version": "2.0", "localeSkeleton": false }` (поле `localeSkeleton` — из Task 27).
- [ ] **Step 2:** финальный прогон Task 12 (Steps 1-3) на итоговом состоянии ветки.
- [ ] **Step 3: Коммит** — `chore(clean-arch): preset version 2.0` + `Co-Authored-By`.
- [x] **Step 4:** после merge в `master` — `git tag clean-arch-v2.0` на merge-коммите. Merge и пуш тега — только по явной команде оператора.

---

### Task 14: Документация — 🛑 STOP-гейт

Под правилом «проектная документация — только с одобрением». Предложения (каждое — отдельный вопрос оператору):
- [x] `SQL_GENERATOR_TEMPLATE_DEFECTS.md` + `docs/defects/2026-11-02-clean-arch-preset-audit.md` — реестр находок аудита записан 2026-11-02 (одобрено оператором, до реализации). **В Task 14 — только перевести статусы CA-* ⬜ → ✅ по факту выполненных задач** и обновить сводку в `SQL_GENERATOR_TEMPLATE_DEFECTS.md`.
- [ ] `AGENTS.md` — упоминание текущей версии `clean-arch` (если есть секция пресетов) — по факту Task 13; команда харнесса `tools/verify-clean-arch/verify.ps1` (Q-15) — текст строки показать оператору до записи.
- [ ] **Гайды авторинга шаблонов — оба синхронно (решение Q-21 ✅ B):** `D:\Practice\sqlGenerator\template-authoring-guide.md` и `D:\Practice\core_clean_arch_template\Specs\template-authoring-guide.md` — дописать переменные/фильтры, которых нет: `quote_ident`, `map_type`, `virtual_foreign_keys`, `virtual_all_tables` (уже в движке, `Generator.cs:353-367`) и новые из плана: `to_kebab_case`, `pluralize` (Task 15), `sql_type` (Task 21), `columns` в `all_tables` (Task 23), `preset.json` `localeSkeleton` (Task 27); исправленная семантика `to_pascal_case` (Task 17). Тексты правок — на согласование до записи; правка в `core_clean_arch_template` — отдельный коммит в его репо.
- [ ] Wiki LLMWiki — по playbook'у (`Specs/playbooks/TRIGGERS.md`), не этим планом.

---

## Задачи по принятым решениям

### Task 15: Маршруты kebab-case + plural (решение Q-2, B-7, F-8)

**Решение Q-2 (✅ 2026-11-02, вариант A):** два новых фильтра движка `to_kebab_case` и `pluralize`; маршруты API и фронта — `entity_name | to_kebab_case | pluralize` (`BankAccount` → `bank-accounts`, `Company` → `companies`), как в эталоне (`DocTemplateTypesController.cs:10`, `App.tsx:103-105`). Существующие хелперы не меняются.

**Files:**
- Modify: `Generator.cs` (`StringExtensions`; регистрация фильтров рядом со стр. 362-367)
- Create: `SqlGenerator.Tests/StringExtensionsTests.cs`
- Modify: 10 шаблонов `templates/clean-arch/**` с `route_name` (Controller, AddEdit index/store, ListView index/store, 5× Api)

- [x] **Step 1: Падающий тест** — `SqlGenerator.Tests/StringExtensionsTests.cs`:
```csharp
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class StringExtensionsTests
{
    [Theory]
    [InlineData("BankAccount", "bank-account")]
    [InlineData("DocTemplateType", "doc-template-type")]
    [InlineData("Company", "company")]
    [InlineData("doc_template", "doc-template")]
    [InlineData("HTTPServer", "http-server")]
    [InlineData("FinRefCurrency", "fin-ref-currency")]
    public void ToKebabCase_SplitsWords(string input, string expected)
        => Assert.Equal(expected, input.ToKebabCase());

    [Theory]
    [InlineData("bank-account", "bank-accounts")]
    [InlineData("company", "companies")]
    [InlineData("key", "keys")]
    [InlineData("status", "statuses")]
    [InlineData("box", "boxes")]
    [InlineData("branch", "branches")]
    public void Pluralize_EnglishRules(string input, string expected)
        => Assert.Equal(expected, input.Pluralize());
}
```
- [x] **Step 2:** `dotnet test SqlGenerator.Tests/SqlGenerator.Tests.csproj --nologo` → FAIL (CS1061: нет `ToKebabCase`/`Pluralize`).
- [x] **Step 3: Реализация** — в `StringExtensions` (`Generator.cs`) после `ToSnakeCase`:
```csharp
        /// <summary>
        /// Преобразует строку в kebab-case с разбиением PascalCase/camelCase.
        /// Например: "BankAccount" -> "bank-account", "doc_template" -> "doc-template"
        /// </summary>
        public static string ToKebabCase(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            var sb = new StringBuilder();
            for (int i = 0; i < input.Length; i++)
            {
                var c = input[i];
                if (c == ' ' || c == '_' || c == '.' || c == '-')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '-')
                        sb.Append('-');
                    continue;
                }

                // Граница слова: aB, 1B, или конец аббревиатуры ABc (HTTPServer -> http-server)
                if (char.IsUpper(c) && sb.Length > 0 && sb[sb.Length - 1] != '-'
                    && (char.IsLower(input[i - 1]) || char.IsDigit(input[i - 1])
                        || (char.IsUpper(input[i - 1]) && i + 1 < input.Length && char.IsLower(input[i + 1]))))
                {
                    sb.Append('-');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString().Trim('-');
        }

        /// <summary>
        /// Множественное число (английские правила для последнего слова): y→ies, s/x/z/ch/sh→es, иначе +s.
        /// Например: "bank-account" -> "bank-accounts", "company" -> "companies"
        /// </summary>
        public static string Pluralize(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            if (input.Length > 1 && input.EndsWith("y") && !"aeiou".Contains(input[input.Length - 2]))
                return input.Substring(0, input.Length - 1) + "ies";
            if (input.EndsWith("s") || input.EndsWith("x") || input.EndsWith("z") || input.EndsWith("ch") || input.EndsWith("sh"))
                return input + "es";
            return input + "s";
        }
```
Регистрация — после `scriptObject.Import("quote_ident", …)`:
```csharp
                scriptObject.Import("to_kebab_case", new Func<string, string>(StringExtensions.ToKebabCase));
                scriptObject.Import("pluralize", new Func<string, string>(StringExtensions.Pluralize));
```
- [x] **Step 4:** `dotnet test …` → PASS (все, включая существующие).
- [x] **Step 5: Права отвязать от маршрута (до решения Q-4 формат прав не меняется)** — в `Backend/Controllers/$table$Controller.cs.sbn` header добавить строку `perm_name = entity_name | to_snake_case` и заменить `RequirePermission("{{ route_name }}.` → `RequirePermission("{{ perm_name }}.` (6 мест):
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$"
perl -i -pe 's/^(  route_name = entity_name \| to_snake_case)$/$1\n  perm_name = entity_name | to_snake_case/; s/RequirePermission\("\{\{ route_name \}\}\./RequirePermission("{{ perm_name }}./' "Backend/Controllers/\$table\$Controller.cs.sbn"
grep -c 'perm_name' "Backend/Controllers/\$table\$Controller.cs.sbn"
```
Expected: `7`.
- [x] **Step 6: Маршруты** — во всех шаблонах пресета:
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$"
grep -rl 'route_name' . | while read -r f; do
  perl -i -pe 's/route_name = entity_name \| to_snake_case/route_name = table_name | string.split "." | array.last | to_kebab_case | pluralize/; s/\{\{ route_name \}\}s/{{ route_name }}/g' "$f"
done
grep -rn '{{ route_name }}s' . ; grep -rc 'to_kebab_case | pluralize' . | grep -v ':0' | wc -l
```
Expected: первый grep пуст; второй — `10`.
- [x] **Step 7: Проверка** — харнесс Task 1 (`verify.ps1`) → `TOTAL FAILURES: 0`; в `out\Widget\Backend\Controllers\WidgetController.cs` — `[Route("api/widgets")]`, у `RefWidgetKind` — `api/ref-widget-kinds`; во фронте `'/api/ref-widget-kinds/lookup'`.
- [x] **Step 8: Аудит влияния** — Task E0 (ожидание: `default` `rc=0`, фильтры только добавлены).
- [x] **Step 9: Коммит** — `Generator.cs`, `SqlGenerator.Tests/StringExtensionsTests.cs`, `templates/clean-arch`; `feat(engine,clean-arch): to_kebab_case/pluralize filters, kebab-plural routes (Q-2)` + `Co-Authored-By`.

---

### Task 16: Коды прав = маршрут (решение Q-4, B-8)

**Решение Q-4 (✅ 2026-11-02, вариант A):** `RequirePermission("{kebab-plural}.{action}")`, ресурс совпадает с `route_name` из Task 15 (`bank-accounts.read`); большинство кодов эталона — ресурс во множественном числе (`Db_phase_00_seed_01.sql`: `employees.*`, `departments.*`, `tasks.*`). Зависит от Task 15.

**Files:** Modify `Backend/Controllers/$table$Controller.cs.sbn` (header)

- [x] **Step 1:** old:
```
  perm_name = entity_name | to_snake_case
```
new:
```
  perm_name = route_name
```
- [x] **Step 1b: Заглушка `RequireModule` (решение Q-4b, ✅ 2026-11-02, вариант A — fail-closed, только текст TODO)** — old:
```
[RequireModule("TODO_module_code")] // TODO: Укажите код модуля
```
new:
```
[RequireModule("TODO_module_code")] // TODO: код модуля из sys.module (в эталоне: organization, documents, audit, admin); без замены — 403 MODULE_NOT_LICENSED для всех, кроме ADMIN
```
- [x] **Step 2: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`; в `out\RefWidgetKind\Backend\Controllers\RefWidgetKindController.cs` — `RequirePermission("ref-widget-kinds.read")` и т.д. (6 мест).
- [x] **Step 3: Коммит** — `feat(clean-arch): permission codes follow kebab-plural route (Q-4)` + `Co-Authored-By`.

> Сид `auth.permission` для новых кодов генератор не создаёт — вопрос Q-11; до его решения права добавляются вручную при transplant.

---

### Task 17: `ToPascalCase` сохраняет mixed-case (решение Q-3, F-9)

**Решение Q-3 (✅ 2026-11-02, вариант A):** чинится движковый `StringExtensions.ToPascalCase` (`Generator.cs:18-40`): хвост слова приводится к нижнему регистру только у слов целиком в верхнем регистре (`USER_PROFILE` → `UserProfile`, как раньше); mixed-case слово сохраняется (`DocTemplate` → `DocTemplate`, было `Doctemplate`). `ToCamelCase` строится на нём (`Generator.cs:49`) и исправляется автоматически. **Ломающее для `default`** (17× `entity_name | to_camel_case`) → E0 + bump версии `default`. `Parser.ToPascalCase` (приватный, `Parser.cs:428-440`, строит `EntityName`) не трогается.

**Files:**
- Modify: `Generator.cs:31-36`
- Modify: `SqlGenerator.Tests/StringExtensionsTests.cs` (создан в Task 15; если Task 15 ещё не выполнен — создать файл с шапкой из Task 15 Step 1)

- [x] **Step 1: Падающие тесты** — добавить в класс `StringExtensionsTests`:
```csharp
    [Theory]
    [InlineData("doc_template", "DocTemplate")]
    [InlineData("DocTemplate", "DocTemplate")]
    [InlineData("USER_PROFILE", "UserProfile")]
    [InlineData("user profile data", "UserProfileData")]
    [InlineData("fin.ref_currency", "FinRefCurrency")]
    public void ToPascalCase_PreservesMixedCase(string input, string expected)
        => Assert.Equal(expected, input.ToPascalCase());

    [Theory]
    [InlineData("DocTemplateType", "docTemplateType")]
    [InlineData("bank_account_id", "bankAccountId")]
    [InlineData("Company", "company")]
    public void ToCamelCase_PreservesMixedCase(string input, string expected)
        => Assert.Equal(expected, input.ToCamelCase());
```
- [x] **Step 2:** `dotnet test SqlGenerator.Tests/SqlGenerator.Tests.csproj --nologo` → FAIL на `DocTemplate`/`DocTemplateType` (сейчас `Doctemplate`/`doctemplatetype`).
- [x] **Step 3: Реализация** — в `ToPascalCase` old:
```csharp
                    // Первую букву делаем заглавной, остальное – в нижнем регистре
                    sb.Append(char.ToUpper(word[0]));
                    if (word.Length > 1)
                    {
                        sb.Append(word.Substring(1).ToLower());
                    }
```
new:
```csharp
                    // Первую букву делаем заглавной. Хвост — в нижний регистр только у слов
                    // целиком в верхнем регистре (USER -> User); mixed-case (DocTemplate) сохраняем (Q-3)
                    sb.Append(char.ToUpper(word[0]));
                    if (word.Length > 1)
                    {
                        var tail = word.Substring(1);
                        sb.Append(word.Any(char.IsLower) ? tail : tail.ToLower());
                    }
```
(`System.Linq` уже подключён, `Generator.cs:6`.)
- [x] **Step 4:** `dotnet test …` → PASS.
- [x] **Step 5: Проверка clean-arch** — `verify.ps1` → `TOTAL FAILURES: 0`; в `out\RefWidgetKind\Frontend\RefWidgetKindListView\index.tsx` — `label:refWidgetKind.title`, `dataCy="refWidgetKind-list"`.
- [x] **Step 6: Аудит влияния (Task E0)** — ожидаемо `default rc≠0`: отличия только в местах `entity_name | to_camel_case` для многословных сущностей фикстуры (`RefWidgetKind`, `WidgetNote`, `WidgetOpt`): `refwidgetkind` → `refWidgetKind`. Любое иное отличие — регрессия → остановиться.
- [x] **Step 7: 🛑 STOP — версия `default`.** Спросить оператора: «Вывод `default` изменился (camelCase многословных сущностей). Зафиксировать как `default-v4.0` (breaking, рекомендую — меняются i18n-ключи/пропы) или `default-v3.1`?». После ответа — `templates/default/preset.json` + отдельный коммит; тег — после merge, пуш — по явной команде.
- [x] **Step 8: Коммит** — `Generator.cs`, `SqlGenerator.Tests/StringExtensionsTests.cs`; `fix(engine)!: ToPascalCase preserves mixed-case words (Q-3, F-9)` + `Co-Authored-By`.

---

### Task 18: Механизм удаления по колонкам, приоритет `is_active` (решение Q-6a, B-12)

**Решение Q-6a (✅ 2026-11-02, вариант A):** обе колонки → `Deactivate()`; только `is_deleted` → soft-delete (`entity.Delete`); только `is_active` → `Deactivate()`; ни одной → физический `DELETE`. Повторяет эталон: `CompanyService.cs:239`/`BankAccountService.cs:142` (обе колонки → `Deactivate`), `TaskService.cs:164` (только `is_deleted` → `SoftDelete`), `SpecializationService.cs:126` (без флагов → `Delete`). Видимость записей в списках — отдельный вопрос Q-6b.

**Files:**
- Modify: `Backend/Services/$table$Service.cs.sbn` (метод `Delete`, стр. 118-139)
- Modify: `Backend/Interfaces/I$table$Repository.cs.sbn` (header + сигнатура)
- Modify: `Backend/Repositories/$table$Repository.cs.sbn` (метод после `Update`)
- Modify: `tools/verify-clean-arch/fixture.sql` (таблица только с `is_deleted`)

- [x] **Step 1: Фикстура** — дописать в `fixture.sql`:
```sql
CREATE TABLE demo.widget_log (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    message     TEXT         NOT NULL,
    is_deleted  BOOLEAN      NOT NULL DEFAULT FALSE,
    deleted_at  TIMESTAMPTZ,
    deleted_by  INT          REFERENCES org.employee(id)
);
```
- [x] **Step 2: Сервис** — в `Delete` old:
```
            var entity = await _repo.GetEntityById(id, tenantId, _uow)
                ?? throw new EntityNotFoundException("{{ entity_name }}", id);

{{~ if has_is_deleted ~}}
            entity.Delete(currentUserId);
{{~ else if has_is_active ~}}
            entity.Deactivate(currentUserId);
{{~ end ~}}
            await _repo.Update(entity, _uow);
```
new:
```
{{~ if has_is_active || has_is_deleted ~}}
            var entity = await _repo.GetEntityById(id, tenantId, _uow)
                ?? throw new EntityNotFoundException("{{ entity_name }}", id);

{{~   if has_is_active ~}}
            entity.Deactivate(currentUserId);
{{~   else ~}}
            entity.Delete(currentUserId);
{{~   end ~}}
            await _repo.Update(entity, _uow);
{{~ else ~}}
            _ = await _repo.GetEntityById(id, tenantId, _uow)
                ?? throw new EntityNotFoundException("{{ entity_name }}", id);
            await _repo.Delete(id, tenantId, _uow);
{{~ end ~}}
```
- [x] **Step 3: Интерфейс репозитория** — в начало файла вставить header:
```
{{~
  has_is_active = false
  has_is_deleted = false
  for col in columns
    if col.name == "is_active"; has_is_active = true; end
    if col.name == "is_deleted"; has_is_deleted = true; end
  end
~}}
```
и после строки `    Task Update({{ entity_name }} entity, IUnitOfWork uow);`:
```
{{~ if !has_is_active && !has_is_deleted ~}}
    Task Delete(int id, int tenantId, IUnitOfWork uow);
{{~ end ~}}
```
- [x] **Step 4: Репозиторий** — после закрывающей `}` метода `Update` (перед блоком `// DTO query operations`):
```
{{~ if !has_is_active && !has_is_deleted ~}}

    public async Task Delete(int id, int tenantId, IUnitOfWork uow)
    {
        await uow.Connection.ExecuteAsync(
            @"DELETE FROM {{ table_name }} WHERE id = @Id AND tenant_id = @TenantId",
            new { Id = id, TenantId = tenantId },
            uow.Transaction);
    }
{{~ end ~}}
```
- [x] **Step 5: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`. В `out`: `WidgetService.Delete` → `entity.Deactivate(currentUserId)`; `WidgetLogService.Delete` → `entity.Delete(currentUserId)`; `RefWidgetKindService.Delete` → `_repo.Delete(id, tenantId, _uow)` + `DELETE FROM demo.ref_widget_kind` в репозитории.
- [x] **Step 6: Коммит** — `fix(clean-arch): delete mechanism by columns, is_active first, hard delete fallback (Q-6a, B-12)` + `Co-Authored-By`.

---

### Task 19: Видимость записей как в эталоне (решение Q-6b, B-11)

**Решение Q-6b (✅ 2026-11-02, вариант A):** `is_deleted` скрывается везде (список, `GetBy*`, Lookup); `is_active`: список и `GetBy*` показывают всех, в списке — фильтр `IsActive` при наличии колонки; Lookup — только активные. Эталон: `CompanyRepository.cs:214-218`, `EmployeeRepository.cs:190,285`. `ListFilter.IsActive` в DTO уже генерируется при `has_is_active` (`Backend/DTOs/$table$Dto.cs.sbn:93-95`) — DTO не меняется. Зависит от Task 5 (форма `Must`).

**Files:** Modify `Backend/Repositories/$table$Repository.cs.sbn` (header `soft_delete_condition`; `GetList`; `Lookup`)

- [x] **Step 1: Header** — old:
```
  if has_is_deleted
    soft_delete_condition = "NOT t.is_deleted"
  else if has_is_active
    soft_delete_condition = "t.is_active = true"
  else
    soft_delete_condition = null
  end
```
new:
```
  # Видимость (Q-6b): is_deleted скрывается всегда; is_active в GetBy* не фильтруется
  if has_is_deleted
    soft_delete_condition = "NOT t.is_deleted"
  else
    soft_delete_condition = null
  end
```
- [x] **Step 2: `GetList`** — old:
```
{{~ if has_is_deleted ~}}
            .Must("t.is_deleted = @IsDeletedFilter", "IsDeletedFilter", false)
{{~ else if has_is_active ~}}
            .Must("t.is_active = @IsActiveFilter", "IsActiveFilter", true)
{{~ end ~}}
```
(первое вхождение — в `GetList`) new:
```
{{~ if has_is_deleted ~}}
            .Must("t.is_deleted = @IsDeletedFilter", "IsDeletedFilter", false)
{{~ end ~}}
```
и old:
```
{{~ if has_is_active && has_is_deleted ~}}
            .When(filter.IsActive, "t.is_active = @FilterIsActive", "FilterIsActive")
{{~ end ~}}
```
new:
```
{{~ if has_is_active ~}}
            .When(filter.IsActive, "t.is_active = @FilterIsActive", "FilterIsActive")
{{~ end ~}}
```
- [x] **Step 3: `Lookup`** — оставшееся (второе) вхождение блока `{{~ if has_is_deleted ~}} … {{~ else if has_is_active ~}} … {{~ end ~}}` заменить на:
```
{{~ if has_is_deleted ~}}
            .Must("t.is_deleted = @IsDeletedFilter", "IsDeletedFilter", false)
{{~ end ~}}
{{~ if has_is_active ~}}
            .Must("t.is_active = @IsActiveFilter", "IsActiveFilter", true)
{{~ end ~}}
```
- [x] **Step 4: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`. В `out\Widget\…\WidgetRepository.cs`: `GetList` — `IsDeletedFilter` + `When(filter.IsActive…)`, без `IsActiveFilter`; `Lookup` — оба `Must`; `GetBy*` — `AND NOT t.is_deleted`.
- [x] **Step 5: Коммит** — `fix(clean-arch): list shows inactive with IsActive filter, lookup active only (Q-6b, B-11)` + `Co-Authored-By`.

---

### Task 20: `isActive` — Update DTO, форма (только edit), чип в списке (решение Q-6c, F-16)

**Решение Q-6c (✅ 2026-11-02, вариант A):** как эталон — `IsActive` в Update DTO (`UpdateDocTemplateTypeDto`), переключатель в форме только при редактировании (`BankAccountAddEditView/base.tsx:74-84`), колонка-чип в списке (`DocTemplateTypeListView/index.tsx:41-52`). Domain не меняется: `Activate/Deactivate(int? updatedBy)` уже генерируются при `has_is_active` (`Backend/Domain/$table$.cs.sbn:185-203`). Всё — только при наличии колонки `is_active`.

**Files:** Modify `Backend/DTOs/$table$Dto.cs.sbn`, `Backend/Services/$table$Service.cs.sbn`, `Frontend/Types/$table$Types.ts.sbn`, `Frontend/$table$AddEditView/{store.ts,base.tsx}.sbn`, `Frontend/$table$ListView/index.tsx.sbn`

- [x] **Step 1: Update DTO** — в `public class Update{{ entity_name }}Dto` после цикла `{{~ end ~}}` (перед `}`):
```
{{~ if has_is_active ~}}
    public bool IsActive { get; set; } = true;
{{~ end ~}}
```
- [x] **Step 2: Сервис `Update`** — после вызова `entity.Update(... updatedBy: currentUserId);`:
```
{{~ if has_is_active ~}}
            if (dto.IsActive) entity.Activate(currentUserId); else entity.Deactivate(currentUserId);
{{~ end ~}}
```
- [x] **Step 3: TS-типы** — в `I{{ entity_name }}DetailDto` и `I{{ entity_name }}SaveDto` перед закрывающей `}` каждого:
```
{{~ if has_is_active ~}}
  isActive: boolean;
{{~ end ~}}
```
- [x] **Step 4: AddEdit store** — в header после блока `dto_columns`:
```
  has_is_active = false
  for col in columns
    if col.name == "is_active"; has_is_active = true; end
  end
```
В класс: после `id: number | null = null;` —
```
{{~ if has_is_active ~}}
  isActive = true;
{{~ end ~}}
```
в `loadEntity` после `this.id = data.id;` —
```
{{~ if has_is_active ~}}
        this.isActive = data.isActive;
{{~ end ~}}
```
в `buildDto` перед закрывающим `};` объекта —
```
{{~ if has_is_active ~}}
      isActive: this.isActive,
{{~ end ~}}
```
в `clearStore` после `this.id = null;` —
```
{{~ if has_is_active ~}}
    this.isActive = true;
{{~ end ~}}
```
- [x] **Step 5: `base.tsx`** — в header сразу после цикла, вычисляющего `has_datetime/has_fk/has_bool` (его закрывающий `end`), вставить:
```
  has_is_active = false
  for col in columns
    if col.name == "is_active"; has_is_active = true; end
  end
  if has_is_active; has_bool = true; end
```
(`has_bool` управляет импортом `SwitchField`.) Перед закрывающим `    </Grid>` разметки:
```
{{~ if has_is_active ~}}
      {store.id && (
        <Grid size={{ '{{' }} xs: 12, sm: 6 {{ '}}' }}>
          <SwitchField
            name="isActive"
            label={t('label:{{ entity_camel }}.isActive')}
            checked={store.isActive}
            onChange={store.handleChange}
            dataCy="{{ entity_camel }}-form-isActive"
          />
        </Grid>
      )}
{{~ end ~}}
```
- [x] **Step 6: ListView `index.tsx`** — импорт old:
```
import { Box, DataTable{{~ if has_fk || has_vfk ~}}, SelectField{{~ end ~}}, ListPageHeader, SearchBar } from '@ui-kit';
```
new:
```
import { Box{{~ if has_is_active ~}}, Chip{{~ end ~}}, DataTable{{~ if has_fk || has_vfk ~}}, SelectField{{~ end ~}}, ListPageHeader, SearchBar } from '@ui-kit';
```
в массив `columns` после цикла по `dto_columns` (перед `  ];`):
```
{{~ if has_is_active ~}}
    {
      key: 'isActive',
      label: t('label:{{ entity_camel }}.isActive'),
      render: (row) => (
        <Chip
          label={row.isActive ? t('common:yes') : t('common:no')}
          color={row.isActive ? 'success' : 'default'}
          size="small"
          data-cy={`{{ entity_camel }}-list-active-${row.id}`}
        />
      ),
    },
{{~ end ~}}
```
(`Chip` экспортируется из `@ui-kit`, `ui-kit/index.ts:102`.)
- [x] **Step 7: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`; у `Widget` (есть `is_active`) — `IsActive` в `UpdateWidgetDto`, `entity.Activate/Deactivate` в `Update`, `isActive` в TS Detail/Save DTO, `SwitchField name="isActive"` под `store.id &&`, колонка `Chip`; у `RefWidgetKind` (нет `is_active`) — ничего из этого.
- [x] **Step 8: Коммит** — `feat(clean-arch): editable isActive (edit-only switch), list chip (Q-6c, F-16)` + `Co-Authored-By`.

---

### Task 21: `sql_type` в данных колонки + `date` → `DateOnly` в clean-arch (решение Q-7, B-14)

**Решение Q-7 (✅ 2026-11-02, вариант B):** движок аддитивно отдаёт в шаблон исходный PG-тип колонки (`sql_type`, base-тип в нижнем регистре без параметров: `varchar(255)` → `varchar`); `CSharpType` и маппинг парсера **не меняются** → `default` не затронут. `clean-arch` backend переводит `date` → `DateOnly` через словарь `cs_types` (как эталон: `Employee.cs:38`, `TaskDtos.cs:12`, `DateOnlyTypeHandler.cs`; спека `BACKEND_DAPPER_PATTERN.md:213-216`). Frontend не меняется: `csharp_type` остаётся `DateTime` → `ts_kind = date`; JSON `DateOnly` (`"2026-01-01"`) и отправка `YYYY-MM-DD` совместимы.

**Files:**
- Modify: `Structures.cs` (`ColumnSchema`), `Parser.cs:294-300`, `Generator.cs` (`CreateColumnData`, стр. 150-170)
- Create: `SqlGenerator.Tests/ParserSqlTypeTests.cs`
- Modify: `templates/clean-arch/$table$/Backend/Domain/$table$.cs.sbn`, `Backend/DTOs/$table$Dto.cs.sbn`, `Backend/Repositories/$table$Repository.cs.sbn`

- [x] **Step 1: Падающий тест** — `SqlGenerator.Tests/ParserSqlTypeTests.cs`:
```csharp
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class ParserSqlTypeTests
{
    [Fact]
    public void Parse_FillsNormalizedSqlType()
    {
        var tables = SqlParser.ParsePostgresCreateTableScript(@"
CREATE TABLE demo.t (
    id SERIAL PRIMARY KEY,
    d DATE NOT NULL,
    v VARCHAR(255),
    ts TIMESTAMPTZ NOT NULL,
    n NUMERIC(10,2)
);");
        var cols = tables.Single().Columns.ToDictionary(c => c.Name, c => c.SqlType);
        Assert.Equal("serial", cols["id"]);
        Assert.Equal("date", cols["d"]);
        Assert.Equal("varchar", cols["v"]);
        Assert.Equal("timestamptz", cols["ts"]);
        Assert.Equal("numeric", cols["n"]);
    }
}
```
- [x] **Step 2:** `dotnet test SqlGenerator.Tests/SqlGenerator.Tests.csproj --nologo` → FAIL (CS1061: нет `SqlType`).
- [x] **Step 3: Модель** — в `ColumnSchema` (`Structures.cs`) после `CSharpType`:
```csharp
        /// <summary>
        /// Исходный тип PostgreSQL (base-тип в нижнем регистре, без параметров: varchar(255) → varchar).
        /// Может быть null для схем, пришедших не из regex-парсера (LLM/MCP).
        /// </summary>
        public string? SqlType { get; set; }
```
- [x] **Step 4: Парсер** — в `Parser.cs` перед `var column = new ColumnSchema` (стр. ~296):
```csharp
            var sqlType = (dataType.Contains('(') ? dataType[..dataType.IndexOf('(')] : dataType).Trim().ToLowerInvariant();
```
и в инициализатор `ColumnSchema` добавить `SqlType = sqlType,`.
- [x] **Step 5: Данные шаблона** — в `CreateColumnData` (`Generator.cs`) добавить в оба набора ключей:
```csharp
                ["SqlType"] = column.SqlType ?? "",
```
(в PascalCase-блок) и
```csharp
                ["sql_type"] = column.SqlType ?? "",
```
(в snake_case-блок, рядом с `["csharp_type"]`).
- [x] **Step 6:** `dotnet test …` → PASS.
- [x] **Step 7: Шаблоны — словарь `cs_types`.** В header `Domain/$table$.cs.sbn`, `DTOs/$table$Dto.cs.sbn`, `Repositories/$table$Repository.cs.sbn` вставить:
```
  # C#-тип с учётом sql_type (Q-7): date → DateOnly
  cs_types = {}
  for col in columns
    if col.sql_type == "date"
      cs_types[col.name] = "DateOnly"
    else
      cs_types[col.name] = col.csharp_type
    end
  end
```
Затем в Domain и DTO заменить вывод типа колонки:
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$/Backend"
perl -i -pe 's/\{\{ col\.csharp_type \}\}/{{ cs_types[col.name] }}/g' "Domain/\$table\$.cs.sbn" "DTOs/\$table\$Dto.cs.sbn"
grep -n '{{ col.csharp_type }}' "Domain/\$table\$.cs.sbn" "DTOs/\$table\$Dto.cs.sbn"
```
Expected: пусто (условия вида `col.csharp_type != "string"` в `{{~ if … ~}}` не трогаются — они про строки).
- [x] **Step 8: Репозиторий — `Reconstitute` из `dynamic`.** Dapper в `dynamic`-строке может вернуть `date` как `DateTime` (зависит от Npgsql; эталон на Npgsql 10.0.2 передаёт `row.HireDate` напрямую — `EmployeeRepository.cs:76`, **в рантайме не проверено**). Конверсия, корректная в обоих случаях: в `GetEntityById` old:
```
{{~ for col in columns ~}}
            {{ col.name | to_camel_case }}: row.{{ col.name | to_pascal_case }}{{~ if !for.last ~}},{{~ end ~}}
{{~ end ~}});
```
new:
```
{{~ for col in columns ~}}
{{~   if cs_types[col.name] == "DateOnly" && col.is_nullable ~}}
            {{ col.name | to_camel_case }}: row.{{ col.name | to_pascal_case }} == null ? (DateOnly?)null : row.{{ col.name | to_pascal_case }} is DateOnly ? (DateOnly)row.{{ col.name | to_pascal_case }} : DateOnly.FromDateTime((DateTime)row.{{ col.name | to_pascal_case }}){{~ if !for.last ~}},{{~ end ~}}
{{~   else if cs_types[col.name] == "DateOnly" ~}}
            {{ col.name | to_camel_case }}: row.{{ col.name | to_pascal_case }} is DateOnly ? (DateOnly)row.{{ col.name | to_pascal_case }} : DateOnly.FromDateTime((DateTime)row.{{ col.name | to_pascal_case }}){{~ if !for.last ~}},{{~ end ~}}
{{~   else ~}}
            {{ col.name | to_camel_case }}: row.{{ col.name | to_pascal_case }}{{~ if !for.last ~}},{{~ end ~}}
{{~   end ~}}
{{~ end ~}});
```
(Typed-запросы `QueryAsync<…Dto>` и параметры INSERT/UPDATE обслуживает глобальный `DateOnlyTypeHandler` эталона.)
- [x] **Step 9: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`; в `out\Widget\Backend\Domain\Widget.cs` — `public DateOnly? ValidFrom`, в `WidgetDto.cs` — `DateOnly? ValidFrom` во всех DTO; в репозитории — конверсия в `Reconstitute`.
- [x] **Step 10: Аудит влияния (Task E0)** — ожидание: `default rc=0` (добавлен только ключ данных).
- [x] **Step 11: Коммит** — `Structures.cs`, `Parser.cs`, `Generator.cs`, `SqlGenerator.Tests/ParserSqlTypeTests.cs`, `templates/clean-arch`; `feat(engine,clean-arch): expose sql_type; date→DateOnly in clean-arch (Q-7, B-14)` + `Co-Authored-By`.

> Ограничение: схемы из LLM/MCP-пути без `SqlType` → `sql_type = ""` → остаётся `DateTime` (как сейчас).

---

### Task 22: `timestamp`/`timestamptz` — `DateField` + `TimeField` (решение Q-7b, F-19)

**Решение Q-7b (✅ 2026-11-02, вариант B):** не-аудитные колонки `timestamp`/`timestamptz` редактируются парой `DateField` + `TimeField` над одним значением `Dayjs`; `buildDto` отправляет `toISOString()`. Нет тихой потери времени (иначе — `YYYY-MM-DD` → 00:00 при каждом сохранении). Различение `date`/`datetime` — по `sql_type` из Task 21; fallback при пустом `sql_type`: `DateTime` → date, `DateTimeOffset` → datetime. Компоненты: `UiDateFieldProps`/`UiTimeFieldProps` (`ui-kit/types.ts:78-104`), `FieldChangeHandler = (name, value) => void` (`ui-kit/components/types.ts:2`). Зависит от Task 9, 21.

**Files:** Modify `Frontend/Types/$table$Types.ts.sbn`, `Frontend/$table$AddEditView/{store.ts,base.tsx,valid.ts}.sbn`; `tools/verify-clean-arch/fixture.sql`

- [x] **Step 1: Фикстура** — дописать:
```sql
CREATE TABLE demo.widget_event (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    title       TEXT         NOT NULL,
    starts_at   TIMESTAMPTZ  NOT NULL,
    ends_at     TIMESTAMP
);
```
- [x] **Step 2: Сниппет K (4 файла: Types, AddEdit store, base, valid)** — ветку
```
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      ts_kind[col.name] = "date"
```
заменить на
```
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      if col.sql_type == "date" || (col.sql_type == "" && cs_type == "DateTime")
        ts_kind[col.name] = "date"
      else
        ts_kind[col.name] = "datetime"
      end
```
и обновить комментарий сниппета: `# TS-вид колонки (F-3, Q-7b): number | bool | date | datetime | string (fallback)`.
- [x] **Step 3: Types** — в `I…SaveDto` ветку `{{~   else if kind == "date" ~}}` заменить на `{{~   else if kind == "date" || kind == "datetime" ~}}` (тип `string | null`). List/Detail — без изменений (`datetime` попадает в `string`-ветку).
- [x] **Step 4: AddEdit store** — в header после вычисления `has_datetime` добавить:
```
  has_ts = false
  for col in dto_columns
    if ts_kind[col.name] == "datetime"; has_ts = true; end
  end
  if has_ts; has_datetime = true; end
```
В объявлениях полей и `clearStore` ветки `kind == "date"` заменить на `kind == "date" || kind == "datetime"`; в `loadEntity` условие `ts_kind[col.name] == "date"` → `ts_kind[col.name] == "date" || ts_kind[col.name] == "datetime"`. В `buildDto` перед веткой `kind == "date"` вставить:
```
{{~   if kind == "datetime" ~}}
      {{ col.name | to_camel_case }}: this.{{ col.name | to_camel_case }}?.toISOString() ?? null,
{{~   else if kind == "date" ~}}
```
(и убрать прежнее `{{~   if kind == "date" ~}}`, чтобы цепочка `if / else if` осталась одной). После `handleChange` добавить метод:
```
{{~ if has_ts ~}}

  handleDateTimeChange = (name: string, part: 'date' | 'time', value: unknown) => {
    const picked = value as Dayjs | null;
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const current = (this as any)[name] as Dayjs | null;
    let next: Dayjs | null;
    if (!picked) {
      next = part === 'date' ? null : (current?.startOf('day') ?? null);
    } else if (part === 'date') {
      const base = current ?? picked.startOf('day');
      next = base.year(picked.year()).month(picked.month()).date(picked.date());
    } else {
      const base = current ?? dayjs().startOf('day');
      next = base.hour(picked.hour()).minute(picked.minute()).second(0).millisecond(0);
    }
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    (this as any)[name] = next;
    validate(name, this);
  };
{{~ end ~}}
```
- [x] **Step 5: `base.tsx`** — в header после `has_datetime`:
```
  has_ts = false
  for col in dto_columns
    if ts_kind[col.name] == "datetime"; has_ts = true; end
  end
  if has_ts; has_datetime = true; end
```
импорт: `{{~ if has_datetime ~}}, DateField{{~ end ~}}` → `{{~ if has_datetime ~}}, DateField{{~ end ~}}{{~ if has_ts ~}}, TimeField{{~ end ~}}`. В теле перед веткой `{{~   else if kind == "date" ~}}` вставить:
```
{{~   else if kind == "datetime" ~}}
      <Grid size={{ '{{' }} xs: 12, sm: 3 {{ '}}' }}>
        <DateField
          id="{{ col.name | to_camel_case }}Date"
          name="{{ col.name | to_camel_case }}"
          label={t('label:{{ entity_camel }}.{{ col.name | to_camel_case }}')}
          value={store.{{ col.name | to_camel_case }}}
          onChange={(name, value) => store.handleDateTimeChange(name, 'date', value)}
{{~     if !col.is_nullable ~}}
          error={!!store.errors.{{ col.name | to_camel_case }}}
          helperText={store.errors.{{ col.name | to_camel_case }} ?? ''}
{{~     else ~}}
          error={false}
          helperText=""
{{~     end ~}}
          dataCy="{{ entity_camel }}-form-{{ col.name | to_camel_case }}-date"
        />
      </Grid>
      <Grid size={{ '{{' }} xs: 12, sm: 3 {{ '}}' }}>
        <TimeField
          id="{{ col.name | to_camel_case }}Time"
          name="{{ col.name | to_camel_case }}"
          label={t('label:{{ entity_camel }}.{{ col.name | to_camel_case }}')}
          value={store.{{ col.name | to_camel_case }}}
          onChange={(name, value) => store.handleDateTimeChange(name, 'time', value)}
          error={false}
          helperText=""
          dataCy="{{ entity_camel }}-form-{{ col.name | to_camel_case }}-time"
        />
      </Grid>
```
- [x] **Step 6: `valid.ts`** — перед веткой `{{~   else if kind == "date" ~}}` вставить:
```
{{~   else if kind == "datetime" ~}}

  if (isAll || fieldName === '{{ col.name | to_camel_case }}') {
    if (!checkRequired(store.{{ col.name | to_camel_case }}?.toISOString())) {
      store.errors['{{ col.name | to_camel_case }}'] = i18n.t('message:error.fieldRequired');
      isValid = false;
    } else {
      delete store.errors['{{ col.name | to_camel_case }}'];
    }
  }
```
(`needs_check_required` уже учитывает `datetime`: условие header — `!nullable && kind != bool && !fk`.)
- [x] **Step 7: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`; в `out\WidgetEvent\Frontend\WidgetEventAddEditView\`: `base.tsx` — пары `DateField`/`TimeField` для `startsAt`, `endsAt`; `store.ts` — `handleDateTimeChange`, `startsAt: this.startsAt?.toISOString() ?? null`; `valid.ts` — проверка `startsAt` (NOT NULL), без проверки `endsAt`. У `Widget.validFrom` (`date`) — по-прежнему `DateField` + `format('YYYY-MM-DD')`.
- [x] **Step 8: Коммит** — `feat(clean-arch): date+time editing for timestamp columns (Q-7b, F-19)` + `Co-Authored-By`.

---

### Task 23: Display-имя FK по колонкам целевой таблицы (решение Q-8, B-5, B-20)

**Решение Q-8 (✅ 2026-11-02, вариант A):** движок аддитивно добавляет `columns` в элементы `all_tables`/`virtual_all_tables`; репозиторий выбирает выражение display-имени по колонкам цели:
1. `name` + (`name_kg` или `name_en`) → `{Field("<alias>")}` (i18n по `@Lang`, как эталон `CompanyRepository.cs:174`, `SqlI18n.cs`);
2. `name` → `<alias>.name`;
3. `title` → `<alias>.title`;
4. `last_name` + `first_name` (+ `middle_name`) → `concat_ws(' ', …)`;
5. первая NOT NULL строковая не-FK колонка цели;
6. цель не в генерации / ничего не подошло → `NULL::text /* TODO: display-имя */` и **без JOIN**.

Заменяет `display_fk_names` из Task 11d (теперь — только FK/VFK с реальным выражением). Зависит от Task 6, 11d.

**Files:**
- Modify: `Generator.cs` (`CreateTableData`, `CreateVirtualTableData`, стр. 191-216)
- Modify: `Backend/Repositories/$table$Repository.cs.sbn` (header; `dto_select`; JOIN-циклы FK и VFK)
- Modify: `tools/verify-clean-arch/fixture.sql`

- [x] **Step 1: Движок** — в `CreateTableData` и `CreateVirtualTableData` добавить в словарь:
```csharp
                ["columns"] = table.Columns.Select(c => CreateColumnData(c)).ToArray(),
```
- [x] **Step 2: Фикстура** — дописать **перед** `CREATE TABLE demo.widget` (FK ссылаются вперёд — парсеру порядок не важен, но так читабельнее):
```sql
CREATE TABLE demo.ref_widget_color (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    name        VARCHAR(100) NOT NULL,
    name_kg     VARCHAR(100),
    name_en     VARCHAR(100)
);

CREATE TABLE demo.widget_owner (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    last_name   VARCHAR(100) NOT NULL,
    first_name  VARCHAR(100) NOT NULL,
    middle_name VARCHAR(100)
);
```
в `demo.widget` добавить колонку `color_id INT REFERENCES demo.ref_widget_color(id),`; в `demo.widget_event` — `owner_id INT REFERENCES demo.widget_owner(id),`.
- [x] **Step 3: Header репозитория** — удалить блок `display_fk_names` из Task 11d и вставить (до сниппета `dto_select` из Task 6):
```
  # Display-имя FK/VFK (Q-8): по колонкам целевой таблицы
  display_targets = []
  for col in dto_columns
    if col.is_foreign_key
      for fk in foreign_keys
        if fk.column_name == col.name
          display_targets = display_targets | array.add { col_name: col.name, alias: "fk_" + (col.name | to_snake_case), target_table: fk.references_table }
        end
      end
    end
  end
  for vfk in virtual_foreign_keys
    display_targets = display_targets | array.add { col_name: vfk.column_name, alias: "vfk_" + (vfk.column_name | to_snake_case), target_table: vfk.references_table }
  end

  fk_display = {}
  display_fk_names = []
  for dt in display_targets
    expr = "NULL::text /* TODO: display-имя */"
    for tbl in all_tables
      if tbl.table_name == dt.target_table
        tnames = []
        for tc in tbl.columns
          tnames = tnames | array.add tc.name
        end
        if tnames | array.contains "name"
          if (tnames | array.contains "name_kg") || (tnames | array.contains "name_en")
            expr = "{Field(\"" + dt.alias + "\")}"
          else
            expr = dt.alias + ".name"
          end
        else if tnames | array.contains "title"
          expr = dt.alias + ".title"
        else if (tnames | array.contains "last_name") && (tnames | array.contains "first_name")
          expr = "concat_ws(' ', " + dt.alias + ".last_name, " + dt.alias + ".first_name"
          if tnames | array.contains "middle_name"
            expr = expr + ", " + dt.alias + ".middle_name"
          end
          expr = expr + ")"
        else
          found = false
          for tc in tbl.columns
            if !found && tc.csharp_type == "string" && !tc.is_nullable && !tc.is_foreign_key
              expr = dt.alias + "." + tc.name
              found = true
            end
          end
        end
      end
    end
    fk_display[dt.col_name] = expr
    if !(expr | string.starts_with "NULL::text")
      display_fk_names = display_fk_names | array.add dt.col_name
    end
  end
```
- [x] **Step 4: `dto_select`** (сниппет Task 6) — заменить две строки построения display:
```
      dto_select = dto_select | array.add ("fk_" + (col.name | to_snake_case) + ".name AS " + (col.name | remove_id_suffix | to_pascal_case) + "DisplayName")
```
→
```
      dto_select = dto_select | array.add (fk_display[col.name] + " AS " + (col.name | remove_id_suffix | to_pascal_case) + "DisplayName")
```
и
```
    dto_select = dto_select | array.add ("vfk_" + (vfk.column_name | to_snake_case) + ".name AS " + (vfk.column_name | remove_id_suffix | to_pascal_case) + "DisplayName")
```
→
```
    dto_select = dto_select | array.add (fk_display[vfk.column_name] + " AS " + (vfk.column_name | remove_id_suffix | to_pascal_case) + "DisplayName")
```
- [x] **Step 5: JOIN VFK** — в обоих местах (`GetById`, `GetList`) old:
```
{{~ for vfk in virtual_foreign_keys ~}}
              LEFT JOIN
```
new:
```
{{~ for vfk in virtual_foreign_keys ~}}
{{~   if !(display_fk_names | array.contains vfk.column_name); continue; end ~}}
              LEFT JOIN
```
(FK-циклы уже фильтруются по `display_fk_names` с Task 11d.) `using static …SqlI18n` (B-20) теперь используется при i18n-целях; при их отсутствии `using static` остаётся неиспользуемым — это не ошибка компиляции (проверено аудитом: `TreatWarningsAsErrors` не ругается на unused using).
- [x] **Step 6: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`. В `WidgetRepository.cs`: `{Field("fk_color_id")} AS ColorDisplayName`, `fk_kind_id.name AS KindDisplayName`; в `WidgetEventRepository.cs`: `concat_ws(' ', fk_owner_id.last_name, fk_owner_id.first_name, fk_owner_id.middle_name) AS OwnerDisplayName`; в `WidgetOptRepository.cs` (VFK `widget_id` → `demo.widget`): `vfk_widget_id.name AS WidgetDisplayName`. Путь `NULL::text` (цель вне генерации) проверяется в Task 12 Step 2 на `task.task` (`meeting_id` → `task.meeting` вне выборки): backend собирается, JOIN на `task.meeting` отсутствует.
- [x] **Step 7: Аудит влияния (Task E0)** — ожидание `default rc=0` (добавлен ключ данных).
- [x] **Step 8: Коммит** — `Generator.cs`, `templates/clean-arch`; `feat(engine,clean-arch): all_tables columns; FK display name by target columns (Q-8, B-5)` + `Co-Authored-By`.

---

### Task 24: Фильтр дочернего списка по родителю через FK-query (решение Q-9a, F-5)

**Решение Q-9a (✅ 2026-11-02, вариант A):** `mtmTabs` передаёт ребёнку `parentFilter = { key: '<fkCamel>', value: <parentId> }` (ключ — FK-колонка ребёнка, ссылающаяся на родителя); ListView ставит соответствующий `<key>Filter` в store (backend `ListFilter` уже принимает FK-фильтры, `Backend/DTOs/$table$Dto.cs.sbn:96-101`), скрывает одноимённый `SelectField`-фильтр; popupForm при создании предзаполняет FK значением родителя и скрывает поле в форме. Эталонный аналог — `BankAccountListView/index.tsx:23-31,111-116` (там nested-route; здесь — query). Заменяет `idMain` (Task 10). Зависит от Task 10, 11f.

Флаги `has_fk`/`has_vfk` во всех затронутых файлах вычисляются **одинаково** — по `dto_columns` (как в store), чтобы методы/пропсы существовали ровно там, где используются (иначе TS6133/TS2339).

**Files:** Modify `Frontend/$table$AddEditView/{mtmTabs,popupForm,base}.tsx.sbn`, `Frontend/$table$ListView/{index.tsx,store.ts}.sbn`

- [x] **Step 1: `mtmTabs.tsx.sbn`** — в обоих циклах панелей (`child_tables`, `virtual_child_tables`) old:
```
{{~ for child in child_tables ~}}
      {tab === {{ for.index }} && <{{ child.entity_name }}ListView idMain={ {{ entity_camel }}Id} editMode={editMode} />}
{{~ end ~}}
```
new:
```
{{~ for child in child_tables ~}}
{{~   parent_key = ""
      for fk in child.foreign_keys
        if parent_key == "" && fk.references_table == table_name; parent_key = fk.column_name | to_camel_case; end
      end ~}}
      {tab === {{ for.index }} && <{{ child.entity_name }}ListView parentFilter={{ '{{' }} key: '{{ parent_key }}', value: {{ entity_camel }}Id {{ '}}' }} editMode={editMode} />}
{{~ end ~}}
```
и аналогично для `virtual_child_tables` (индекс `{{ for.index + (child_tables | array.size) }}`; `child.foreign_keys` у `virtual_all_tables` уже содержит real+virtual FK — `Generator.cs:204-208`).
- [x] **Step 2: ListView `store.ts.sbn`** — после `clearSearch` (внутри `{{~ if has_fk || has_vfk ~}}` … `{{~ end ~}}`; если такого блока на этом месте нет — обернуть):
```
{{~ if has_fk || has_vfk ~}}

  setParentFilter = (key: string, value: number) => {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    (this as any)[`${key}Filter`] = value;
  };
{{~ end ~}}
```
- [x] **Step 3: ListView `index.tsx.sbn`** — Props (заменяет `idMain` из Task 10, комментарий про Q-9 удалить):
```
interface Props {
  editMode?: ListEditMode;
{{~ if has_fk || has_vfk ~}}
  parentFilter?: { key: string; value: number };
{{~ end ~}}
}

const {{ entity_name }}ListView = observer(function {{ entity_name }}ListView({ editMode = 'popup'{{ if has_fk || has_vfk }}, parentFilter{{ end }} }: Props) {
```
`useEffect`:
```
  useEffect(() => {
{{~ if has_fk || has_vfk ~}}
    if (parentFilter) store.setParentFilter(parentFilter.key, parentFilter.value);
    store.loadRefs();
{{~ end ~}}
    store.loadData();
    return () => store.clearStore();
  }, [store{{ if has_fk || has_vfk }}, parentFilter?.key, parentFilter?.value{{ end }}]);
```
FK-фильтр в тулбаре — обернуть каждый `<SelectField … />` цикла фильтров:
```
        {parentFilter?.key !== '{{ col.name | to_camel_case }}' && (
        <SelectField
          …без изменений…
        />
        )}
```
popupForm — передать фильтр:
```
        <{{ entity_name }}PopupForm
          openPanel={store.openPanel}
          id={store.currentId}
          onBtnCancelClick={store.closePanel}
          onSaveClick={store.onPanelSaved}
{{~ if has_fk || has_vfk ~}}
          parentFilter={parentFilter}
{{~ end ~}}
        />
```
> `mtmTabs` передаёт `parentFilter` только детям, у которых есть FK на родителя → у них `has_fk || has_vfk` истинно; тип пропа совпадает.
- [x] **Step 4: `popupForm.tsx.sbn`** (версия Task 11f) — в header добавить расчёт как в store:
```
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end
  has_fk = false
  for col in dto_columns
    if col.is_foreign_key; has_fk = true; end
  end
  has_vfk = virtual_foreign_keys | array.size > 0
  has_refs = has_fk || has_vfk
```
Props: после `onSaveClick: () => void;` —
```
{{~ if has_refs ~}}
  parentFilter?: { key: string; value: number };
{{~ end ~}}
```
деструктуризация: после `onSaveClick,` — `{{~ if has_refs ~}}  parentFilter,{{~ end ~}}` (отдельной строкой `  parentFilter,` внутри условия). `useEffect`:
```
  useEffect(() => {
    if (openPanel) {
      store.clearStore();
{{~ if has_refs ~}}
      if (!id && parentFilter) store.handleSelectChange(parentFilter.key, parentFilter.value);
{{~ end ~}}
      store.doLoad(id);
    }
  }, [openPanel, id, store{{ if has_refs }}, parentFilter?.key, parentFilter?.value{{ end }}]);
```
Base — в обоих местах рендера (`left=` и ветка без детей):
```
<{{ entity_name }}AddEditBase store={store}{{ if has_refs }} hiddenFields={parentFilter ? [parentFilter.key] : undefined}{{ end }} />
```
- [x] **Step 5: `base.tsx.sbn`** — Props/деструктуризация:
```
interface Props {
  store: {{ entity_name }}FormStore;
{{~ if has_fk || has_vfk ~}}
  hiddenFields?: string[];
{{~ end ~}}
}

const {{ entity_name }}AddEditBase = observer(function {{ entity_name }}AddEditBase({ store{{ if has_fk || has_vfk }}, hiddenFields{{ end }} }: Props) {
```
ветку FK (`{{~   if is_fk_col ~}}`) обернуть:
```
{{~   if is_fk_col ~}}
      {!hiddenFields?.includes('{{ col.name | to_camel_case }}') && (
      <Grid size={{ '{{' }} xs: 12, sm: 6 {{ '}}' }}>
        …SelectField без изменений…
      </Grid>
      )}
```
- [x] **Step 6: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`. В `out\Widget\Frontend\WidgetAddEditView\mtmTabs.tsx` — `<WidgetNoteListView parentFilter={{ key: 'widgetId', value: widgetId }} …/>` и то же для `WidgetOpt` (VFK); в `WidgetNoteListView\index.tsx` — `store.setParentFilter(...)`, обёртка фильтра `widgetId`, `parentFilter={parentFilter}` в popupForm; в `WidgetNoteAddEditView\popupForm.tsx` — предзаполнение и `hiddenFields`. Поиск `idMain` по `out` — пусто.
- [x] **Step 7: Коммит** — `feat(clean-arch): filter child lists by parent via FK query, prefill+hide FK (Q-9a, F-5)` + `Co-Authored-By`.

---

### Task 25: Вкладки только для композиций (решение Q-9b, F-13)

**Решение Q-9b (✅ 2026-11-02, вариант A):** таблица — вкладка родителя, если у неё есть **NOT NULL** FK (real или virtual) на родителя, не являющийся системной колонкой (`tenant_id`, `created_by`, `updated_by`, `deleted_by`); у родителей-справочников (имя без схемы начинается с `ref_`) вкладок нет. Эталон: вкладки только у композиций (Company → BankAccount, Employee → Specialization/CompanyAssignment). Nullable-колонку берём из `columns` элемента `all_tables`/`virtual_all_tables` — **зависит от Task 23 Step 1**. Также зависит от Task 11f, 24.

Сниппет **C** (одинаковый в `mtmTabs.tsx.sbn` и `popupForm.tsx.sbn`):
```
  # Дочерние таблицы (Q-9b): NOT NULL не-системный FK на текущую; у ref_*-родителей вкладок нет
  system_fk_cols = ["tenant_id", "created_by", "updated_by", "deleted_by"]
  is_ref_parent = table_name | string.split "." | array.last | string.starts_with "ref_"
  child_tables = []
  virtual_child_tables = []
  if !is_ref_parent
    for tbl in all_tables
      if tbl.table_name != table_name
        is_child = false
        for fk in tbl.foreign_keys
          if fk.references_table == table_name && !(system_fk_cols | array.contains fk.column_name)
            for tc in tbl.columns
              if tc.name == fk.column_name && !tc.is_nullable; is_child = true; end
            end
          end
        end
        if is_child; child_tables = child_tables | array.add tbl; end
      end
    end
    for tbl in virtual_all_tables
      if tbl.table_name != table_name
        already_added = false
        for ct in child_tables
          if ct.table_name == tbl.table_name; already_added = true; end
        end
        is_child = false
        for fk in tbl.foreign_keys
          if !already_added && fk.references_table == table_name && !(system_fk_cols | array.contains fk.column_name)
            for tc in tbl.columns
              if tc.name == fk.column_name && !tc.is_nullable; is_child = true; end
            end
          end
        end
        if is_child; virtual_child_tables = virtual_child_tables | array.add tbl; end
      end
    end
  end
  has_children = child_tables | array.size > 0
  has_virtual_children = virtual_child_tables | array.size > 0
```

- [x] **Step 1: `mtmTabs.tsx.sbn`** — в header блок от `child_tables = []` до `has_virtual_children = …` (стр. 4-40) заменить сниппетом **C** (`entity_camel = …` оставить).
- [x] **Step 2: `mtmTabs.tsx.sbn` — `parent_key` (Task 24 Step 1)** — ключ выбирается **тем же условием, что и вкладка** (не-системный И NOT NULL; уточнено по ревью T24 2026-11-02 — иначе вкладка по одному FK, а фильтр по другому). В обоих циклах:
```
        if parent_key == "" && fk.references_table == table_name && !(system_fk_cols | array.contains fk.column_name)
          for tc in child.columns
            if tc.name == fk.column_name && !tc.is_nullable; parent_key = fk.column_name | to_camel_case; end
          end
        end
```
(многострочный блок внутри `{{~ … ~}}`).
- [x] **Step 2b: Фикстура (по ревью T24)** — дописать в `tools/verify-clean-arch/fixture.sql` ребёнка, ссылающегося на родителя ТОЛЬКО audit-FK и обычным NOT NULL FK, где audit-FK объявлен первым:
```sql
CREATE TABLE demo.widget_audit_child (
    id          SERIAL PRIMARY KEY,
    tenant_id   INT          NOT NULL REFERENCES sys.tenant(id),
    created_by  INT          REFERENCES demo.widget_owner(id),
    owner_id    INT          NOT NULL REFERENCES demo.widget_owner(id),
    note        TEXT
);
```
Ожидание: у `WidgetOwner` вкладка `WidgetAuditChild` с `parentFilter={ key: 'ownerId', … }` (не `createdBy`); `WidgetOwner` из Task 23 уже в фикстуре.
- [x] **Step 3: `popupForm.tsx.sbn`** — блок `has_children` из Task 11f (два цикла по `all_tables`/`virtual_all_tables`) заменить сниппетом **C** и строкой `has_children = has_children || has_virtual_children`.
- [x] **Step 4: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`. `Widget` — вкладки `WidgetNote` и `WidgetTag` (обе `widget_id NOT NULL`; `widget_tag` добавлена Task 18 — уточнено при исполнении); `WidgetOpt` (nullable VFK) — **не** вкладка (меняет ожидание Task 24 Step 6); `RefWidgetKind`, `RefWidgetColor` — `mtmTabs` в ветке «нет дочерних», `popupForm` с `maxWidth="sm"` без `FormSplitLayout`; `WidgetOwner` — вкладка `WidgetAuditChild` с ключом `ownerId` (не `createdBy`), `WidgetEvent` — не вкладка (`widget_event.owner_id` nullable); проверяется после слияния с фикстурой Task 23.
- [x] **Step 5: Коммит** — `fix(clean-arch): mtm tabs only for NOT NULL non-system FKs, none for ref_* parents (Q-9b, F-13)` + `Co-Authored-By`.

---

### Task 26: Интеграционные фрагменты `Integration/` (решение Q-11, B-15, F-15)

**Решение Q-11 (✅ 2026-11-02, все три):** пресет генерирует в `<Entity>/Integration/` фрагменты для ручного переноса — генератор **не** правит файлы проекта (прецедент — `templates/default/$table$/integration/$table$_integration.cs.sbn`). Расширения `.txt` у не-SQL фрагментов — чтобы случайное копирование папки не ломало сборку. Адресаты в эталоне: DI-seam `Template_v1.Infrastructure/ProductModules.cs:14-18`; сид прав — формат `Db_phase_00_seed_01.sql:18-26`; аудит — `Template_v1_indexes_and_audit.sql:89-91`; фронт-seam'ы `src/productRoutes.tsx`, `src/productRouteMap.ts`, `src/productNav.tsx`, `src/productPulseNav.tsx` (форматы — `App.tsx:95-105`, `navigation/routeMap.ts:84-86`, `MainLayout/index.tsx:89`, `PulseLayout/navConfig.ts:65`). Зависит от Task 15 (`to_kebab_case | pluralize`), 16 (коды прав).

**Files (Create):** `templates/clean-arch/$table$/Integration/$table$_DI.cs.txt.sbn`, `…/$table$_migration.sql.sbn`, `…/$table$_frontend.tsx.txt.sbn`

- [x] **Step 1: `$table$_DI.cs.txt.sbn`**
```
// ═══════════════════════════════════════════════════════════════════════════
// {{ entity_name }}: DI-регистрация (фрагмент для ручного переноса, не компилируется отдельно)
// Адресат: Template_v1.Infrastructure/ProductModules.cs → AddProductModules(...)
// Нужные using: Template_v1.Application.Interfaces; Template_v1.Application.Services;
//               Template_v1.Infrastructure.Persistence.Repositories;
// Валидаторы регистрируются автоматически (Program.cs: AddValidatorsFromAssemblyContaining).
// ═══════════════════════════════════════════════════════════════════════════

services.AddScoped<I{{ entity_name }}Repository, {{ entity_name }}Repository>();
services.AddScoped<I{{ entity_name }}Service, {{ entity_name }}Service>();
```
- [x] **Step 2: `$table$_migration.sql.sbn`**
```
{{~
  route_name = table_name | string.split "." | array.last | to_kebab_case | pluralize  # Q-38: как в Task 15
~}}
-- ═══════════════════════════════════════════════════════════════════════════
-- {{ entity_name }}: права (коды = маршрут, Q-4) и аудит-триггер.
-- Применять как миграцию проекта (DB_Migration). Назначение прав ролям — вручную
-- (ADMIN проходит проверки без явных прав).
-- ═══════════════════════════════════════════════════════════════════════════

INSERT INTO auth.permission (name, code, resource, action, description, created_at, updated_at) VALUES
('{{ entity_name }}: просмотр',       '{{ route_name }}.read',   '{{ route_name }}', 'read',   NULL, NOW(), NOW()),
('{{ entity_name }}: создание',       '{{ route_name }}.create', '{{ route_name }}', 'create', NULL, NOW(), NOW()),
('{{ entity_name }}: редактирование', '{{ route_name }}.update', '{{ route_name }}', 'update', NULL, NOW(), NOW()),
('{{ entity_name }}: удаление',       '{{ route_name }}.delete', '{{ route_name }}', 'delete', NULL, NOW(), NOW());

CREATE TRIGGER trg_audit_{{ table_name | string.replace "." "_" }}
    AFTER INSERT OR UPDATE OR DELETE ON {{ table_name }}
    FOR EACH ROW EXECUTE FUNCTION sys.fn_audit_trigger();
```
- [x] **Step 3: `$table$_frontend.tsx.txt.sbn`**
```
{{~
  route_name = table_name | string.split "." | array.last | to_kebab_case | pluralize  # Q-38: как в Task 15
  entity_camel = entity_name | to_camel_case
~}}
// ═══════════════════════════════════════════════════════════════════════════
// {{ entity_name }}: регистрация во фронте (фрагменты для ручного переноса в seam-файлы)
// TODO_module_code — код модуля (тот же, что в [RequireModule] контроллера).
// ═══════════════════════════════════════════════════════════════════════════

// ─── src/productRoutes.tsx → productRoutes ───
// import {{ entity_name }}ListView from '@features/{{ entity_name }}/{{ entity_name }}ListView';
// import {{ entity_name }}AddEditView from '@features/{{ entity_name }}/{{ entity_name }}AddEditView';
// import ModuleRoute from './ModuleRoute';
{
  element: <ModuleRoute module="TODO_module_code" />,
  children: [
    { path: '{{ route_name }}', element: <{{ entity_name }}ListView /> },
    { path: '{{ route_name }}/create', element: <{{ entity_name }}AddEditView /> },
    { path: '{{ route_name }}/:id/edit', element: <{{ entity_name }}AddEditView /> },
  ],
},

// ─── src/productRouteMap.ts → productRouteMap ───
'/user/{{ route_name }}':          { labelKey: 'label:{{ entity_camel }}.title', parents: ['/user'] },
'/user/{{ route_name }}/create':   { labelKey: 'label:{{ entity_camel }}.new{{ entity_name }}', parents: ['/user', '/user/{{ route_name }}'] },
'/user/{{ route_name }}/:id/edit': { labelKey: 'label:{{ entity_camel }}.edit{{ entity_name }}', parents: ['/user', '/user/{{ route_name }}'] },

// ─── src/productNav.tsx → getProductNav(t)  (параметр seam'а `_t` переименовать в `t`) ───
{ label: t('label:{{ entity_camel }}.title'), path: '/user/{{ route_name }}', icon: <TODO_Icon />, module: 'TODO_module_code' },

// ─── src/productPulseNav.tsx → getProductPulseNav() ───
{ id: '{{ route_name }}', to: '/user/{{ route_name }}', labelKey: 'label:{{ entity_camel }}.title', icon: TODO_Icon, group: 'TODO_group', module: 'TODO_module_code' },
```
- [x] **Step 4: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0` (харнесс копирует только `Backend/`/`Frontend/`, `Integration/` не влияет). Вручную: `out\Widget\Integration\Widget_migration.sql` — коды `widgets.read…delete`, `trg_audit_demo_widget … ON demo.widget`; `Widget_frontend.tsx.txt` — пути `widgets`, `label:widget.title`; `RefWidgetKind_*` — `ref-widget-kinds`, `label:refWidgetKind.*`. SQL-синтаксис — глазами; при наличии локального PostgreSQL — `psql -v ON_ERROR_STOP=1 --single-transaction` на тестовой БД эталона (не обязательно).
- [x] **Step 5: Коммит** — `feat(clean-arch): Integration/ snippets — DI, permissions+audit migration, frontend seams (Q-11)` + `Co-Authored-By`.

---

### Task 27: Фрагмент локалей шаблоном; `localeSkeleton` в `preset.json` (решение Q-13, F-17, F-18)

**Решение Q-13 (✅ 2026-11-02, вариант B):** пресет `clean-arch` сам генерирует `Integration/$table$_locales.json` — label-ключи сущности ровно в том формате, который используют его шаблоны (`label:<entityCamel>.*`), плюс недостающий в эталоне `common.all` (F-18). Движок: новое поле `preset.json` `"localeSkeleton"` (по умолчанию `true`); при `false` глобальный `LocaleGenerator` (`Generator.cs:128`) не вызывается. `default` без поля → поведение прежнее. Значения — заглушки (имя колонки/сущности), перевод в `ru-RU`/`en-US` проекта — вручную при слиянии.

**Files:**
- Modify: `TemplateVersioning/PresetInfo.cs`, `Generator.cs:119-129`
- Create: `SqlGenerator.Tests/PresetInfoTests.cs`
- Modify: `templates/clean-arch/preset.json`
- Create: `templates/clean-arch/$table$/Integration/$table$_locales.json.sbn`

- [x] **Step 1: Падающий тест** — `SqlGenerator.Tests/PresetInfoTests.cs`:
```csharp
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class PresetInfoTests
{
    private static string WritePreset(string json)
    {
        var dir = Path.Combine(Path.GetTempPath(), "sqlgen-presetinfo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, PresetInfo.FileName), json);
        return dir;
    }

    [Fact]
    public void LocaleSkeleton_DefaultsToTrue()
    {
        var dir = WritePreset(@"{ ""name"": ""default"", ""version"": ""3.0"" }");
        Assert.True(PresetInfo.TryRead(dir, out var info));
        Assert.True(info!.LocaleSkeleton);
    }

    [Fact]
    public void LocaleSkeleton_ReadsFalse()
    {
        var dir = WritePreset(@"{ ""name"": ""clean-arch"", ""version"": ""2.0"", ""localeSkeleton"": false }");
        Assert.True(PresetInfo.TryRead(dir, out var info));
        Assert.False(info!.LocaleSkeleton);
    }
}
```
- [x] **Step 2:** `dotnet test …` → FAIL (нет `LocaleSkeleton`).
- [x] **Step 3: `PresetInfo`** — после `Version`:
```csharp
    /// <summary>
    /// Генерировать ли глобальный каркас локалей (LocaleGenerator). false — пресет эмитит
    /// фрагменты локалей своими шаблонами (Q-13). По умолчанию true (обратная совместимость).
    /// </summary>
    [JsonPropertyName("localeSkeleton")]
    public bool LocaleSkeleton { get; set; } = true;
```
- [x] **Step 4: `Generator.cs`** — old:
```csharp
            // D-21/F-3: каркас словарей i18next (label/message/common) из схемы. Идемпотентно —
            // существующие переводы не затираются. Язык по умолчанию "en".
            LocaleGenerator.GenerateLocales(tables, resultDir);
```
new:
```csharp
            // D-21/F-3: каркас словарей i18next (label/message/common) из схемы. Идемпотентно —
            // существующие переводы не затираются. Язык по умолчанию "en".
            // Q-13: пресет может отключить каркас ("localeSkeleton": false в preset.json) —
            // тогда фрагменты локалей генерирует сам пресет шаблонами.
            var localeSkeleton = !PresetInfo.TryRead(templatesDir, out var presetInfo) || presetInfo!.LocaleSkeleton;
            if (localeSkeleton)
                LocaleGenerator.GenerateLocales(tables, resultDir);
```
(`templatesDir` здесь — каталог пресета: `preset.json` лежит в нём, см. `Generator.cs:239`.)
- [x] **Step 5:** `dotnet test …` → PASS.
- [x] **Step 6: `templates/clean-arch/preset.json`** → `{ "name": "clean-arch", "version": "1.0", "localeSkeleton": false }` (поле сохранить при bump версии в Task 13).
- [x] **Step 7: `Integration/$table$_locales.json.sbn`**
```
{{~
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end
  vfk_col_names = []
  for vfk in virtual_foreign_keys
    vfk_col_names = vfk_col_names | array.add vfk.column_name
  end
  has_is_active = false
  for col in columns
    if col.name == "is_active"; has_is_active = true; end
  end
  entity_camel = entity_name | to_camel_case

  # Ключи label:<entityCamel>.* — те же, что используют шаблоны ListView/AddEditView (Q-13)
  entries = []
  entries = entries | array.add ('"title": "' + entity_name + '"')
  entries = entries | array.add ('"new' + entity_name + '": "New ' + entity_name + '"')
  entries = entries | array.add ('"edit' + entity_name + '": "Edit ' + entity_name + '"')
  entries = entries | array.add ('"deleteConfirm": "Delete ' + '{' + '{name}' + '}' + '?"')
  for col in dto_columns
    if col.is_foreign_key || (vfk_col_names | array.contains col.name)
      key = col.name | remove_id_suffix | to_camel_case
    else
      key = col.name | to_camel_case
    end
    entries = entries | array.add ('"' + key + '": "' + col.name + '"')
  end
  if has_is_active
    entries = entries | array.add '"isActive": "Active"'
  end
~}}
{
  "label": {
    "{{ entity_camel }}": {
      {{ entries | array.join ",\n" }}
    }
  },
  "common": {
    "all": "All"
  }
}
```
(i18next-интерполяция `{{name}}` для `deleteConfirm` собирается конкатенацией, чтобы в исходнике Scriban-блока не было `}}`, закрывающего блок.)
- [x] **Step 8: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`; в `out` нет `public\locales\` (каркас отключён); `out\Widget\Integration\Widget_locales.json` — валидный JSON (`Get-Content … | ConvertFrom-Json` без ошибки), ключи `title`, `newWidget`, `editWidget`, `deleteConfirm`, `name`, `note`, `kind`, `color`, `priority`, `extUid`, `ratio`, `validFrom`, `isActive`.
- [x] **Step 9: Аудит влияния (Task E0)** — ожидание `default rc=0` (в `default/preset.json` поля нет → каркас генерируется как раньше).
- [x] **Step 10: Коммит** — `TemplateVersioning/PresetInfo.cs`, `Generator.cs`, `SqlGenerator.Tests/PresetInfoTests.cs`, `templates/clean-arch`; `feat(engine,clean-arch): preset localeSkeleton flag; clean-arch locale fragments (Q-13, F-17, F-18)` + `Co-Authored-By`.

---

### Task 28: Убрать `MaximumLength(255)` из валидаторов (решение Q-17, B-23)

**Решение Q-17 (✅ 2026-11-02, вариант B):** `MaximumLength` не генерируется — длину ограничивает БД (`VARCHAR(n)`); варианты A (`max_length` из DDL) и C (оставить 255) отклонены. Следствие: превышение длины даёт ошибку БД, а не 422 валидации. Обязательность (`NotEmpty`) и FK-правила (`GreaterThan(0)`) остаются.

**Files:** Modify `Backend/Validators/$table$Validators.cs.sbn` (оба класса `Create…Validator`, `Update…Validator`)

- [x] **Step 1:** в обоих классах old:
```
{{~   if col.csharp_type == "string" && !col.is_nullable ~}}
        RuleFor(x => x.{{ col.name | to_pascal_case }})
            .NotEmpty().WithMessage("Поле {{ col.name | to_pascal_case }} обязательно")
            .MaximumLength(255).WithMessage("{{ col.name | to_pascal_case }} не должно превышать 255 символов");

{{~   else if col.csharp_type == "string" && col.is_nullable ~}}
        RuleFor(x => x.{{ col.name | to_pascal_case }})
            .MaximumLength(255).WithMessage("{{ col.name | to_pascal_case }} не должно превышать 255 символов")
            .When(x => !string.IsNullOrWhiteSpace(x.{{ col.name | to_pascal_case }}));

{{~   else if col.is_foreign_key && !col.is_nullable ~}}
```
new:
```
{{~   if col.csharp_type == "string" && !col.is_nullable ~}}
        RuleFor(x => x.{{ col.name | to_pascal_case }})
            .NotEmpty().WithMessage("Поле {{ col.name | to_pascal_case }} обязательно");

{{~   else if col.is_foreign_key && !col.is_nullable ~}}
```
Проверка: `grep -c 'MaximumLength' "templates/clean-arch/\$table\$/Backend/Validators/\$table\$Validators.cs.sbn"` → `0`.
- [x] **Step 2: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0` (класс-валидатор без правил для таблицы из одних nullable-строк — валиден: пустой конструктор).
- [x] **Step 3: Коммит** — `fix(clean-arch): drop hardcoded MaximumLength(255), DB enforces length (Q-17, B-23)` + `Co-Authored-By`.

---

### Task 29: TODO на человекочитаемые имена в сообщениях (решение Q-16, B-22)

**Решение Q-16 (✅ 2026-11-02, вариант B):** тексты остаются с идентификаторами (`EntityNotFoundException("{{ entity_name }}", id)`, `"Поле {{ col.name | to_pascal_case }} обязательно"`), над ними генерируется TODO. Источника имён в схеме нет (`COMMENT ON` парсер не читает; в эталоне это описания, не имена) — вариант A отклонён.

**Files:** Modify `Backend/Services/$table$Service.cs.sbn` (перед `public class`), `Backend/Validators/$table$Validators.cs.sbn` (после TODO про VO)

- [x] **Step 1: Сервис** — old:
```
namespace Template_v1.Application.Services;

public class {{ entity_name }}Service : I{{ entity_name }}Service
```
new:
```
namespace Template_v1.Application.Services;

// TODO: человекочитаемое имя сущности в EntityNotFoundException (сейчас "{{ entity_name }}"; в эталоне — напр. "Компания")
public class {{ entity_name }}Service : I{{ entity_name }}Service
```
- [x] **Step 2: Валидаторы** — old:
```
// TODO: Добавить Must(ValueObject.IsValid) если поле вынесено в VO (Email, PhoneNumber, Inn и т.д.)
```
new:
```
// TODO: Добавить Must(ValueObject.IsValid) если поле вынесено в VO (Email, PhoneNumber, Inn и т.д.)
// TODO: человекочитаемые имена полей в WithMessage (сейчас — идентификаторы; в эталоне — напр. "Название пресета обязательно")
```
- [x] **Step 3: Проверка** — `verify.ps1` → `TOTAL FAILURES: 0`.
- [x] **Step 4: Коммит** — `chore(clean-arch): TODO markers for human-readable names in messages (Q-16, B-22)` + `Co-Authored-By`.

---

### Task 30: Domain-класс `<Entity>Entity` для конфликтующих имён (решение Q-18a, B-27)

**Решение Q-18a (✅ 2026-11-02, вариант A):** только Domain-класс получает суффикс `Entity`, если имя сущности в списке-исключении (типы BCL из implicit usings + namespace'ы эталона `Template_v1.Domain.Entities.{Task,System,…}`); сервис/репозиторий/DTO/контроллер/маршруты остаются `<Entity>*`. Эталон: `Entities/Task/TaskEntity.cs:3` + `TaskService`/`ITaskRepository`. Только шаблоны.

Сниппет **D** (header Domain, I-Repository, Repository, Service):
```
  # Имя Domain-класса (Q-18a): суффикс Entity для имён, конфликтующих с типами .NET / namespace эталона
  reserved_names = ["Task", "File", "Thread", "Action", "Type", "Object", "String", "Exception", "Attribute", "Delegate", "Enum", "Environment", "Path", "Directory", "Stream", "Timer", "Monitor", "Random", "Buffer", "Convert", "Math", "Tuple", "Index", "Range", "Version", "Guid", "Uri", "System"]
  domain_name = entity_name
  if reserved_names | array.contains entity_name
    domain_name = entity_name + "Entity"
  end
```

**Files:** Modify `Backend/Domain/$table$.cs.sbn`, `Backend/Interfaces/I$table$Repository.cs.sbn`, `Backend/Repositories/$table$Repository.cs.sbn`, `Backend/Services/$table$Service.cs.sbn`

- [x] **Step 1:** вставить сниппет **D** в header каждого из 4 файлов (у `I$table$Repository.cs.sbn` header есть с Task 18).
- [x] **Step 2: Замены** (только позиции Domain-типа; DTO/Repository/Service-имена не трогаются):
```bash
cd "/d/Practice/sqlGenerator/templates/clean-arch/\$table\$/Backend"
# Domain-файл ссылается только на свой класс — заменить все вхождения вне header-сниппета
perl -i -pe 'next if /domain_name = entity_name/; s/\{\{ entity_name \}\}/{{ domain_name }}/g' "Domain/\$table\$.cs.sbn"
perl -i -pe 's/\{\{ entity_name \}\}(\?>| entity,)/{{ domain_name }}$1/g' "Interfaces/I\$table\$Repository.cs.sbn"
perl -i -pe 's/\{\{ entity_name \}\}(\?>| entity,|\.Reconstitute\()/{{ domain_name }}$1/g' "Repositories/\$table\$Repository.cs.sbn"
perl -i -pe 's/\{\{ entity_name \}\}\.Create\(/{{ domain_name }}.Create(/g' "Services/\$table\$Service.cs.sbn"
grep -n 'domain_name' Domain/*.sbn Interfaces/I\$table\$Repository.cs.sbn Repositories/*.sbn Services/*.sbn | wc -l
```
Expected: в Domain — все `{{ entity_name }}` заменены, кроме строк сниппета **D** (`domain_name = entity_name`, `entity_name + "Entity"`, `array.contains entity_name`) — проверить `grep -n '{{ entity_name }}' "Domain/\$table\$.cs.sbn"` → пусто; в I-Repository — 3 места, в Repository — 4, в Service — 1.

> Строки сниппета не содержат `{{ … }}`-обёртки (они внутри header-блока), поэтому первый `perl` их не затрагивает; `next if` — страховка.
- [x] **Step 3: Проверка** — добавить в `tools/verify-clean-arch/fixture_real.sql` таблицу `task.task` (если ещё нет — Task 12 Step 2) и прогнать `verify.ps1 -Sql …\fixture_real.sql` → `BACKEND OK` (класс `TaskEntity`, `Task<TaskEntity?> GetEntityById`, `TaskEntity.Create(`); на основной фикстуре — `TOTAL FAILURES: 0` (имена `Widget*` не в списке — без изменений).
- [x] **Step 4: Коммит** — `fix(clean-arch): Entity suffix for domain classes clashing with .NET types (Q-18a, B-27)` + `Co-Authored-By`.

---

### Task 31: `#error` для таблиц без `tenant_id` (решение Q-18b, B-16)

**Решение Q-18b (✅ 2026-11-02, вариант B):** таблицы без `tenant_id` пресетом не поддерживаются (multi-tenant core); вместо загадочной CS0117 — явный `#error` в Domain-файле. Поддержка (вариант A) отклонена.

**Files:** Modify `Backend/Domain/$table$.cs.sbn` (сразу после header, перед `using`)

- [x] **Step 1:** old:
```
~}}
using Template_v1.Domain.Exceptions;
```
new:
```
~}}
{{~ if !has_tenant ~}}
#error clean-arch: таблица {{ table_name }} без tenant_id не поддерживается (multi-tenant core, решение Q-18b) — реализуйте сущность вручную
{{~ end ~}}
using Template_v1.Domain.Exceptions;
```
- [x] **Step 2: Проверка** — на основной фикстуре `verify.ps1` → `TOTAL FAILURES: 0` (все таблицы с `tenant_id`). Негативная проверка вручную: сгенерировать во временную папку DDL `CREATE TABLE demo.no_tenant (id SERIAL PRIMARY KEY, name TEXT NOT NULL);` → в `NoTenant.cs` первая строка `#error clean-arch: таблица demo.no_tenant …`.
- [x] **Step 3: Коммит** — `fix(clean-arch): explicit #error for tables without tenant_id (Q-18b, B-16)` + `Co-Authored-By`.

---

### Task 32: Тесты FormStore/ListStore + этап vitest в харнессе (решение Q-20a)

**Решение Q-20a (✅ 2026-11-02, вариант A):** пресет генерирует `__tests__/store.test.ts` для FormStore и ListStore по спеке эталона `Specs/frontend/patterns/TESTING.md:69-78` (FormStore: `handleChange`+validate, `clearStore`, `onSaveClick` create/update; ListStore: `loadData` с параметрами, `deleteItem`, поиск/пагинация; стор — через фабрику `createXxxStore()`). Стиль — `src/stores/__tests__/MainStore.test.ts`; vitest 4 + jsdom, `globals`, `setupFiles: ./src/test/setup.ts` (`vitest.config.ts`). `checkRequired(0) === true` (`helpers/ValidationHelper.ts:7-12`) → тест «пустая форма → ошибка» строится только на обязательных string/date/FK. Зависит от Task 8, 9, 22, 24.

**Files:**
- Create: `templates/clean-arch/$table$/Frontend/$table$AddEditView/__tests__/store.test.ts.sbn`
- Create: `templates/clean-arch/$table$/Frontend/$table$ListView/__tests__/store.test.ts.sbn`
- Modify: `tools/verify-clean-arch/verify.ps1` (рекурсивное копирование фронта; этап vitest)

- [x] **Step 1: FormStore-тест** — `$table$AddEditView/__tests__/store.test.ts.sbn`:
```
{{~
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end
  vfk_col_names = []
  for vfk in virtual_foreign_keys
    vfk_col_names = vfk_col_names | array.add vfk.column_name
  end

  # TS-вид колонки — как сниппет K (Task 9 + Task 22)
  ts_kind = {}
  for col in dto_columns
    cs_type = col.csharp_type
    if cs_type == "int" || cs_type == "long" || cs_type == "short" || cs_type == "decimal" || cs_type == "float" || cs_type == "double"
      ts_kind[col.name] = "number"
    else if cs_type == "bool"
      ts_kind[col.name] = "bool"
    else if cs_type == "DateTime" || cs_type == "DateTimeOffset"
      if col.sql_type == "date" || (col.sql_type == "" && cs_type == "DateTime")
        ts_kind[col.name] = "date"
      else
        ts_kind[col.name] = "datetime"
      end
    else
      ts_kind[col.name] = "string"
    end
  end

  # Lookup-модули — как в store (Task 8)
  lookup_entity = {}
  for fk in foreign_keys
    lookup_entity[fk.column_name] = fk.references_table | string.split "." | array.last | to_pascal_case
  end
  for vfk in virtual_foreign_keys
    lookup_entity[vfk.column_name] = vfk.references_table | string.split "." | array.last | to_pascal_case
  end
  lookup_imports = []
  for col in dto_columns
    if col.is_foreign_key && !(lookup_imports | array.contains lookup_entity[col.name])
      lookup_imports = lookup_imports | array.add lookup_entity[col.name]
    end
  end
  for vfk in virtual_foreign_keys
    if !(lookup_imports | array.contains lookup_entity[vfk.column_name])
      lookup_imports = lookup_imports | array.add lookup_entity[vfk.column_name]
    end
  end

  # Обязательные поля и валидные значения для onSaveClick
  required = []
  has_failing_default = false
  for col in dto_columns
    is_fk_col = col.is_foreign_key || (vfk_col_names | array.contains col.name)
    kind = ts_kind[col.name]
    if !col.is_nullable && kind != "bool"
      if is_fk_col || kind == "number"
        val = "1"
      else if kind == "date" || kind == "datetime"
        val = "dayjs('2026-01-01T10:00:00Z')"
      else
        val = "'x'"
      end
      if is_fk_col || kind != "number"
        has_failing_default = true
      end
      required = required | array.add { name: (col.name | to_camel_case), value: val, is_fk: is_fk_col, kind: kind }
    end
  end
  needs_dayjs = false
  first_string = null
  for r in required
    if r.kind == "date" || r.kind == "datetime"; needs_dayjs = true; end
    if first_string == null && !r.is_fk && r.kind == "string"; first_string = r; end
  end
  has_required = required | array.size > 0
~}}
import { describe, it, expect, vi, beforeEach } from 'vitest';
{{~ if needs_dayjs ~}}
import dayjs from 'dayjs';
{{~ end ~}}
import MainStore from '@/MainStore';
import { create{{ entity_name }}FormStore } from '../store';
import { create{{ entity_name }}, update{{ entity_name }} } from '@api/{{ entity_name }}/useSave{{ entity_name }}';

vi.mock('@api/{{ entity_name }}/useSave{{ entity_name }}', () => ({ create{{ entity_name }}: vi.fn(), update{{ entity_name }}: vi.fn() }));
vi.mock('@api/{{ entity_name }}/useGet{{ entity_name }}', () => ({ get{{ entity_name }}: vi.fn() }));
{{~ for target in lookup_imports ~}}
vi.mock('@api/{{ target }}/useGet{{ target }}Lookup', () => ({ get{{ target }}Lookup: vi.fn().mockResolvedValue([]) }));
{{~ end ~}}

const fillRequired = ({{ if has_required }}store{{ else }}_store{{ end }}: ReturnType<typeof create{{ entity_name }}FormStore>) => {
{{~ for r in required ~}}
  store.{{ r.name }} = {{ r.value }};
{{~ end ~}}
};

describe('{{ entity_name }}FormStore', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('clearStore resets id, errors and flags', () => {
    const store = create{{ entity_name }}FormStore();
    store.id = 5;
    store.errors = { any: 'error' };
    store.isSaving = true;
    store.clearStore();
    expect(store.id).toBeNull();
    expect(store.errors).toEqual({});
    expect(store.isSaving).toBe(false);
  });
{{~ if has_failing_default ~}}

  it('onSaveClick with empty required fields shows an error and does not call the api', async () => {
    const store = create{{ entity_name }}FormStore();
    const errorSpy = vi.spyOn(MainStore, 'openErrorDialog');
    await store.onSaveClick();
    expect(errorSpy).toHaveBeenCalled();
    expect(create{{ entity_name }}).not.toHaveBeenCalled();
  });
{{~ end ~}}

  it('onSaveClick creates a new entity when id is null', async () => {
    const store = create{{ entity_name }}FormStore();
    fillRequired(store);
    vi.mocked(create{{ entity_name }}).mockResolvedValue({ id: 42 } as never);
    const onSuccess = vi.fn();
    await store.onSaveClick(onSuccess);
    expect(create{{ entity_name }}).toHaveBeenCalledTimes(1);
    expect(update{{ entity_name }}).not.toHaveBeenCalled();
    expect(onSuccess).toHaveBeenCalledWith(42);
  });

  it('onSaveClick updates an existing entity when id is set', async () => {
    const store = create{{ entity_name }}FormStore();
    fillRequired(store);
    store.id = 7;
    vi.mocked(update{{ entity_name }}).mockResolvedValue(undefined as never);
    const onSuccess = vi.fn();
    await store.onSaveClick(onSuccess);
    expect(update{{ entity_name }}).toHaveBeenCalledWith(7, expect.any(Object));
    expect(onSuccess).toHaveBeenCalledWith(7);
  });
{{~ if first_string ~}}

  it('handleChange validates the field', () => {
    const store = create{{ entity_name }}FormStore();
    store.handleChange('{{ first_string.name }}', '');
    expect(store.errors.{{ first_string.name }}).toBeTruthy();
    store.handleChange('{{ first_string.name }}', 'x');
    expect(store.errors.{{ first_string.name }}).toBeUndefined();
  });
{{~ end ~}}
});
```
- [x] **Step 2: ListStore-тест** — `$table$ListView/__tests__/store.test.ts.sbn`:
```
{{~
  dto_columns = []
  for col in editable_columns
    if col.name != "tenant_id" && col.name != "is_active" && col.name != "is_deleted" && col.name != "deleted_at" && col.name != "deleted_by"
      dto_columns = dto_columns | array.add col
    end
  end
  has_fk = false
  first_fk = null
  for col in dto_columns
    if col.is_foreign_key
      has_fk = true
      if first_fk == null; first_fk = col.name | to_camel_case; end
    end
  end
  has_vfk = virtual_foreign_keys | array.size > 0
  if first_fk == null && has_vfk
    first_fk = virtual_foreign_keys[0].column_name | to_camel_case
  end

  lookup_entity = {}
  for fk in foreign_keys
    lookup_entity[fk.column_name] = fk.references_table | string.split "." | array.last | to_pascal_case
  end
  for vfk in virtual_foreign_keys
    lookup_entity[vfk.column_name] = vfk.references_table | string.split "." | array.last | to_pascal_case
  end
  lookup_imports = []
  for col in dto_columns
    if col.is_foreign_key && !(lookup_imports | array.contains lookup_entity[col.name])
      lookup_imports = lookup_imports | array.add lookup_entity[col.name]
    end
  end
  for vfk in virtual_foreign_keys
    if !(lookup_imports | array.contains lookup_entity[vfk.column_name])
      lookup_imports = lookup_imports | array.add lookup_entity[vfk.column_name]
    end
  end
~}}
import { describe, it, expect, vi, beforeEach } from 'vitest';
import MainStore from '@/MainStore';
import { create{{ entity_name }}ListStore } from '../store';
import { get{{ entity_name }}s } from '@api/{{ entity_name }}/useGet{{ entity_name }}s';
import { delete{{ entity_name }} } from '@api/{{ entity_name }}/useDelete{{ entity_name }}';

vi.mock('@api/{{ entity_name }}/useGet{{ entity_name }}s', () => ({ get{{ entity_name }}s: vi.fn() }));
vi.mock('@api/{{ entity_name }}/useDelete{{ entity_name }}', () => ({ delete{{ entity_name }}: vi.fn() }));
{{~ for target in lookup_imports ~}}
vi.mock('@api/{{ target }}/useGet{{ target }}Lookup', () => ({ get{{ target }}Lookup: vi.fn().mockResolvedValue([]) }));
{{~ end ~}}

describe('{{ entity_name }}ListStore', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(get{{ entity_name }}s).mockResolvedValue({ items: [], total: 0 });
  });

  it('loadData requests a 1-based page and stores the result', async () => {
    vi.mocked(get{{ entity_name }}s).mockResolvedValue({ items: [], total: 5 });
    const store = create{{ entity_name }}ListStore();
    await store.loadData();
    expect(get{{ entity_name }}s).toHaveBeenCalledWith(expect.objectContaining({ page: 1, pageSize: 25 }));
    expect(store.total).toBe(5);
  });

  it('onSearchClicked resets the page and passes the search text', async () => {
    const store = create{{ entity_name }}ListStore();
    store.page = 3;
    store.changeSearch('abc');
    store.onSearchClicked();
    await vi.waitFor(() => expect(get{{ entity_name }}s).toHaveBeenCalledWith(expect.objectContaining({ page: 1, search: 'abc' })));
  });

  it('setPage loads the requested page', async () => {
    const store = create{{ entity_name }}ListStore();
    store.setPage(2);
    await vi.waitFor(() => expect(get{{ entity_name }}s).toHaveBeenCalledWith(expect.objectContaining({ page: 3 })));
  });

  it('deleteItem confirms, deletes and reloads', async () => {
    vi.mocked(delete{{ entity_name }}).mockResolvedValue(undefined as never);
    vi.spyOn(MainStore, 'openConfirmDialog').mockImplementation((_title, onConfirm) => {
      onConfirm();
    });
    const store = create{{ entity_name }}ListStore();
    store.deleteItem(10, 'Item');
    await vi.waitFor(() => expect(delete{{ entity_name }}).toHaveBeenCalledWith(10));
    await vi.waitFor(() => expect(get{{ entity_name }}s).toHaveBeenCalled());
  });
{{~ if first_fk ~}}

  it('setParentFilter passes the parent key to loadData', async () => {
    const store = create{{ entity_name }}ListStore();
    store.setParentFilter('{{ first_fk }}', 9);
    await store.loadData();
    expect(get{{ entity_name }}s).toHaveBeenCalledWith(expect.objectContaining({ {{ first_fk }}: 9 }));
  });
{{~ end ~}}
});
```
- [x] **Step 3: Харнесс — рекурсивное копирование фронта** (тесты лежат в `__tests__/`): в блоке раскладки фронта (`# --- 4. Frontend …`) заменить
```powershell
            Copy-Item (Join-Path $src '*') $dst -Force
```
(второе вхождение, внутри цикла `$pairs`) на
```powershell
            Copy-Item (Join-Path $src '*') $dst -Recurse -Force
```
- [x] **Step 4: Харнесс — этап vitest.** В начало скрипта к очистке добавить (⚠️ junction удаляется **первым** через `cmd /c rmdir` без `/s` — иначе `Remove-Item -Recurse` в PowerShell 5.1 может пройти внутрь junction и удалить `node_modules` эталона):
```powershell
$feRun = Join-Path $Work 'frontend-run'
if (Test-Path $feRun) {
    $nm = Join-Path $feRun 'node_modules'
    if (Test-Path $nm) { cmd /c rmdir "$nm" }   # удаляет только ссылку-junction, не содержимое эталона
    Remove-Item -Recurse -Force $feRun
}
```
перед строкой `Write-Host "TOTAL FAILURES: $fail"` вставить:
```powershell
# --- 5. Frontend-тесты: копия фронта эталона (node_modules — junction) + сген-код + vitest ---
robocopy $refFe $feRun /E /XD node_modules dist coverage .git /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'robocopy frontend failed' }
New-Item -ItemType Junction -Path (Join-Path $feRun 'node_modules') -Target (Join-Path $refFe 'node_modules') | Out-Null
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
$filters = @($entities | ForEach-Object { "src/features/$($_.Name)/" })
Push-Location $feRun
try { node (Join-Path $feRun 'node_modules\vitest\vitest.mjs') run @filters } finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { Write-Host 'FRONTEND TESTS FAIL'; $fail++ } else { Write-Host 'FRONTEND TESTS OK' }
```
(Фильтр `src/features/<Entity>/` с завершающим `/` не цепляет `WidgetNote` при фильтре `Widget`; собственные тесты эталона не запускаются.)
- [x] **Step 5: Проверка** — `verify.ps1` → `BACKEND OK`, `FRONTEND OK`, `FRONTEND TESTS OK`, `TOTAL FAILURES: 0`. `tsc` (этап 4) также типизирует сген-тесты. Убедиться, что после прогона `D:\Practice\core_clean_arch_template\new_frontend_boilerplate\node_modules` на месте (повторный прогон очищает `frontend-run` безопасно).
- [x] **Step 6: Коммит** — `templates/clean-arch`, `tools/verify-clean-arch/verify.ps1`; `feat(clean-arch): generated FormStore/ListStore tests; vitest stage in harness (Q-20a)` + `Co-Authored-By`.

---

### Task 33: Пропуск системных FK в `GetBy*` и FK/VFK-фильтрах (решение Q-23)

**Решение Q-23 (✅ 2026-11-02, вариант A):** в тех же местах, что Task 4 (+ его VFK-фикс по ревью), вместо проверки только `tenant_id` пропускать список системных колонок `["tenant_id", "created_by", "updated_by", "deleted_by"]` (тот же список, что в Q-9b/Task 25): интерфейс репо `GetBy*` (FK и VFK), репозиторий `GetBy*` (FK и VFK) и `.When(filter.<FK/VFK>…)` в `GetList`, DTO `ListFilter` (FK и VFK). Эталон таких методов/фильтров не имеет.

**Files:** `Backend/Interfaces/I$table$Repository.cs.sbn`, `Backend/Repositories/$table$Repository.cs.sbn`, `Backend/DTOs/$table$Dto.cs.sbn`

- [x] **Step 1:** в header каждого из 3 файлов: `system_fk_cols = ["tenant_id", "created_by", "updated_by", "deleted_by"]`; во всех 8 guard-строках `if fk.column_name == "tenant_id"; continue; end` / `if vfk.column_name == "tenant_id"; continue; end` → `if system_fk_cols | array.contains fk.column_name; continue; end` (и `vfk.column_name`).
- [x] **Step 2: Проверка** — харнесс → BACKEND OK; в `out\Widget\Backend\**` нет `GetByCreatedBy/UpdatedBy/DeletedBy/Tenant` и фильтров `CreatedBy/UpdatedBy/DeletedBy/TenantId`; `GetByKind` остался.
- [x] **Step 3: Коммит** — `fix(clean-arch): skip system FKs (tenant/audit) in GetBy*/filters (Q-23)` + `Co-Authored-By`.

---

### Task 34: Этап eslint в харнессе (решение оператора 2026-11-02, по ревью T24)

**Решение (✅ 2026-11-02):** харнесс прогоняет eslint эталона (`new_frontend_boilerplate/eslint.config.js`: react-hooks recommended и др.) по сген-фронту; **warnings = провал** (`--max-warnings 0`). Зависит от Task 32 (копия фронта эталона с junction `node_modules` — `frontend-run`).

- [x] **Step 1: Baseline (без правок шаблонов)** — в `tools/verify-clean-arch/verify.ps1` после этапа vitest добавить этап:
```powershell
# --- 6. eslint (config of the reference), warnings fail ---
$lintTargets = @()
foreach ($e in $entities) {
    $n = $e.Name
    foreach ($rel in @("src\features\$n", "src\api\$n", "src\constants\DataModels\$n")) {
        if (Test-Path (Join-Path $feRun $rel)) { $lintTargets += $rel }
    }
}
Push-Location $feRun
try { node (Join-Path $feRun 'node_modules\eslint\bin\eslint.js') --max-warnings 0 @lintTargets } finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { Write-Host 'FRONTEND LINT FAIL'; $fail++ } else { Write-Host 'FRONTEND LINT OK' }
```
Прогнать и **остановиться**: показать оператору список правил/количеств eslint по сген-коду ДО правок шаблонов.
- [x] **Step 2 (после согласования списка оператором):** исправить шаблоны до `FRONTEND LINT OK`; правила eslint эталона не отключать.
- [x] **Step 3: Коммит(ы)** — `test(tools): eslint stage in harness (warnings fail)` + фиксы шаблонов отдельными коммитами, каждый с `Co-Authored-By`.

---

### Task 35: Lookup на FK-цели вне генерации — заглушка (решение Q-24)

**Решение Q-24 (✅ 2026-11-02, вариант A):** в store-шаблонах (`Frontend/$table$AddEditView/store.ts.sbn`, `Frontend/$table$ListView/store.ts.sbn`) и в тестах store (Task 32) lookup импортируется и вызывается ТОЛЬКО для целей, чья таблица есть в `all_tables` (по `table_name == references_table`); для остальных — без импорта, в `loadRefs` вместо вызова — `Promise.resolve([] as IRefOption[])` (сохраняет позиционную деструктуризацию) + комментарий `// TODO: lookup <Target> — таблица вне генерации, подключите хук проекта`. Поля `xxxRefs` остаются (`[]`).

- [x] **Step 1:** в header обоих store: `generated_tables = []` (имена `all_tables[].table_name`); `lookup_imports` наполнять только целями из `generated_tables`; ввести `lookup_local[col]` = true/false.
- [x] **Step 2:** в `Promise.all`: для `lookup_local` → `get<Target>Lookup()`, иначе `Promise.resolve([] as IRefOption[]) /* TODO: lookup <Target> … */`.
- [x] **Step 3: Проверка** — фикстура: добавить в `demo.widget` колонку `icon_id INT REFERENCES sys.custom_icon(id)` (таблицы `sys.custom_icon` в фикстуре нет) → харнесс TOTAL 0; в сген store `Widget` нет импорта `CustomIcon`, есть TODO и `Promise.resolve([] …)`. Backend при этом: `NULL::text /* TODO */ AS IconDisplayName` без JOIN (Task 23).
- [x] **Step 4: Коммит** — `fix(clean-arch): no lookup import for FK targets outside generation (Q-24)` + `Co-Authored-By`.

---

### Task 36: Entity-операции репозитория — по строке на элемент (решение 🤖 Q-27)

**Files:** `Backend/Repositories/$table$Repository.cs.sbn` (GetEntityById SELECT, `Reconstitute(...)` аргументы, `Create` INSERT колонки/VALUES и анонимный объект параметров).

- [x] **Step 1:** заменить `{{~ if !for.last ~}},{{~ end ~}}` / `, {{~ end ~}}`-склейки на рендер по строке (`{{ x }}{{ if !for.last }},{{ end }}` без `~` у `if`), как в Task 6 fix; INSERT `(cols)`/`VALUES (...)` — по строке на колонку с ровным отступом. Сохранить CRLF, без голых LF.
- [x] **Step 2: Проверка** — харнесс TOTAL 0; в `out\Widget\Backend\Repositories\WidgetRepository.cs` GetEntityById/Reconstitute/Create — по строке на колонку; нет смешения окончаний.
- [x] **Step 3: Коммит** — `style(clean-arch): one line per column in entity operations (Q-27)` + `Co-Authored-By`.

---

### Task E0: Аудит влияния движковых правок на все пресеты (условие Q-0)

Выполняется **в каждой** задаче, меняющей `*.cs` движка (`Generator.cs`, `Parser.cs`, `LocaleGenerator.cs`, `StringExtensions`). Решение Q-0 (✅ 2026-11-02): ломающие правки движка разрешены при условии diff-аудита вывода всех пресетов.

- [ ] **Step 1: Baseline-вывод старым движком** (worktree на `master` до правки):
```powershell
# $repo — корень проверяемого checkout/worktree (НЕ engine-base: на master нет tools/); $w — уникальная папка прогона
$repo = 'D:\Practice\sqlGenerator'
$w = Join-Path $env:TEMP 'sqlgen-e0'
$fx = Join-Path $repo 'tools\verify-clean-arch\fixture.sql'
git -C $repo worktree add (Join-Path $w 'engine-base') master
foreach ($p in @('clean-arch', 'default')) {
    Push-Location (Join-Path $w 'engine-base')
    dotnet run --project SQLFileGenerator.csproj -- --sql $fx --output (Join-Path $w "diff-base\$p") --preset $p | Out-Null
    Pop-Location
}
```
- [ ] **Step 2: Вывод новым движком** (рабочее дерево ветки; шаблоны `default` не трогаются):
```powershell
foreach ($p in @('clean-arch', 'default')) {
    Push-Location $repo
    dotnet run --project SQLFileGenerator.csproj -- --sql $fx --output (Join-Path $w "diff-new\$p") --preset $p | Out-Null
    Pop-Location
}
```
- [ ] **Step 3: Diff**
```bash
W="$(cygpath "$TEMP")/sqlgen-e0"   # та же папка, что $w в Step 1
diff -r "$W/diff-base/default" "$W/diff-new/default" > "$W/diff-default.txt"; echo "default rc=$?"
diff -r "$W/diff-base/clean-arch" "$W/diff-new/clean-arch" > "$W/diff-clean-arch.txt"; echo "clean-arch rc=$?"
```
Expected: для `default` — `rc=0` (вывод не изменился) **или** каждое отличие из `diff-default.txt` классифицировано в отчёте оператору: «намеренно» / «регрессия». Регрессия → доработать правку движка. Намеренное изменение вывода `default` → bump версии `default` (тег `default-vX.Y` по ADR-0004, отдельный STOP-гейт по образцу Task 13).
- [ ] **Step 4:** `git -C $repo worktree remove (Join-Path $w 'engine-base') --force`; показать оператору оба diff-файла и классификацию.

---

## Открытые решения — реестр (все разобраны 2026-11-02)

Статусы: ⬜ pending / ✅ accepted / ❌ rejected / 🔄 needs-discussion / 📋 defer. Решение по каждому — отдельной строкой сюда + задачей в план, только после явного «ок» оператора.

> **Делегирование (2026-11-02):** оператор: «Разрешай все вопросы сам как считаешь правильным». Последующие решения помечены **🤖 (агент, по делегированию)** с обоснованием. Исключения, оставленные оператору: merge в `master`, git-теги, любые `push`.

| Q | Тема | Решение 🤖 | Обоснование |
|---|---|---|---|
| Q-25 | Версия `default` после Task 17 (`ToPascalCase`) | `default-v4.0` | Меняются i18n-ключи/пропы многословных сущностей → breaking по ADR-0004 (major); в ту же 4.0 входят Q-33/Q-34 (`a_b` → `ab`, ведущие аббревиатуры `HTTPServer` → `httpServer`) |
| Q-26 | Регрессия Task 12 Step 2 на реальных таблицах эталона: `task.task`/`org.bank_account` конфликтуют с существующими модулями эталона (CS0104/CS0101) | `fixture_real.sql` = реальный DDL эталона с переименованием схемы/таблиц (`regr.*`); конфликт имени с готовым модулем проекта — документируемое ограничение (генерировать сущность, уже существующую в проекте, не поддерживается) | Цель регрессии — структуры колонок/типов реальных таблиц, а не коллизия имён; коллизия — свойство целевого проекта, не шаблона |
| Q-27 | Склейка строк (`{{~ if !for.last ~}}`) в `GetEntityById` SELECT, аргументах `Reconstitute`, параметрах `Create`/INSERT (Minor из BE2, B-24-класс) | Исправить циклами по строкам, как Task 6 fix → Task 36 | Читаемость сген-кода, единообразие с остальными SQL-списками |
| Q-28 | Task 34 Step 1 — показ списка eslint оператору до правок | Не ждать: исправлять до `FRONTEND LINT OK`, список — в отчёте | Делегирование |
| Q-29 | Task 14 — тексты правок документации на согласование | Писать без ожидания, отчёт в конце | Делегирование |
| Q-30 | 🤖 Task 23: `all_tables[].columns` строились на каждый рендер шаблона → O(шаблоны×таблицы²×колонки); LargeSchema ~75 с → ~600–800 с, CLI 100×30 clean-arch 14 с → 81 с | (a) строить `all_tables`/`virtual_all_tables` один раз на вызов `ProcessTemplatesDirectory`; словари общие для шаблонов вызова — шаблоны не мутируют их | Без смены публичных сигнатур; прототип 19,3 с, вывод идентичен. (b) кэш на весь прогон требует смены сигнатуры |
| Q-31 | 🤖 Task 27: `_locales.json` рендерит `array.join ",
"` → голые LF в CRLF-файле | Рендер циклом построчно, как в Task 6 | Единообразие окончаний строк сген-вывода |
| Q-32 | 🤖 Task E0: база сравнения для `clean-arch` при движковых правках | Вершина `fix/clean-arch-compile` до слияния движковой дорожки (не `master`): `master` не содержит шаблонных правок ветки, diff зашумлён. Для `default` — `master` | Изолирует эффект движка от шаблонных правок |
| Q-33 | 🤖 Ревью T17: `Parser.ToPascalCase` (EntityName) и `StringExtensions.ToPascalCase` (`to_pascal_case`) разошлись на mixed-case: `CREATE TABLE "DocTemplate"` → папка `Doctemplate`, импорт lookup → `DocTemplate` | Parser делегирует в `StringExtensions.ToPascalCase` (одна реализация) | Убирает класс дефектов; на snake_case-именах вывод не меняется |
| Q-34 | 🤖 Ревью T17: `ToCamelCase("HTTPServer")` → `hTTPServer`, а System.Text.Json даёт `httpServer` — JSON-контракт C#↔TS расходится | ToCamelCase по алгоритму STJ `FixCasing` (ведущая серия заглавных в нижний регистр, кроме последней перед строчной) | Совпадение ключей сериализации с TS-полями |
| Q-35 | 🤖 Ревью T27: ключи колонок делят namespace `label:<entity>.*` со служебными (`title`, `new<E>`, `edit<E>`, `deleteConfirm`) — колонка `title` перетирает заголовок списка; дубли FK `kind_id`→`kind` с колонкой `kind` | Плоский контракт эталона сохраняется (в эталоне `label.json` тот же namespace: `docTemplate.title` + колонки); ключ колонки, совпавший со служебным, получает суффикс `Field` (`titleField`) — единым сниппетом во фрагменте, ListView и AddEdit; фрагмент дедуплицирует оставшиеся совпадения (первый выигрывает) + JSON-экранирование значений; битый `preset.json` → предупреждение в консоль (Task 27b) | Эталон разруливает коллизии вручную; генератор должен давать валидный JSON и верный заголовок без ручной правки |
| Q-36 | 🤖 Ревью T25: junction-таблица с составным PK (`PRIMARY KEY (a_id, b_id)` на уровне таблицы) не даёт вкладку — парсер не выставляет `is_nullable=false` колонкам table-level PK | (a) в шаблоне: `(!tc.is_nullable \|\| tc.is_primary_key)`; движок не меняется | (b) правка парсера меняет вывод `default` (E0) — вне скоупа; известное ограничение парсера |
| Q-37 | 🤖 Ревью T23: правило 1 — `Field()` при `name_kg` ИЛИ `name_en` (план) | Только при наличии ОБЕИХ (`&&`) | Эталонный `SqlI18n.Field` читает `{column}_kg` и `{column}_en` — при одной колонке SQL упадёт |
| Q-38 | 🤖 Ревью T15/T16: источник маршрута; рассинхрон копий выражения в 10+ шаблонах не ловится сборкой | Маршрут = `table_name \| string.split "." \| array.last \| to_kebab_case \| pluralize` (не `entity_name`: `address_line_1` → `address-line-1s`, а `AddressLine1` → `address-line1s`) — во всех шаблонах, включая `Integration/` (Task 26); харнесс проверяет согласованность маршрута контроллера, фронтовых `/api/`, `/user/`, кодов прав и сида прав; фикстура — краевые имена (`address_line_1`, `order_status`, вторая схема) | Строковые литералы не проверяются компилятором; расхождение = 403/404 в рантайме |
| Q-39 | 🤖 Ревью T25: таблица без PK `id` (junction с составным PK) — сген-бэкенд не компилируется (Domain: CS0266/CS8629 `int?`→`int`, CS1912 дубль инициализации FK-члена), фронт — TS6133 | Как Q-18b: в шаблонах Domain/Repository `#error` с понятным текстом «таблицы без PK id не поддерживаются» вместо каскада ошибок (Task 37); вкладка junction у родителя при этом остаётся (Q-36) | Явная ошибка вместо битого кода; поддержка составных PK — отдельная фича вне скоупа |
| Q-40 | 🤖 Ревью T23: display FK в списке ≠ Lookup цели (ФИО/i18n/нет колонки); цель ищется по точной строке (`doc` ≠ `demo.doc`); `.id` захардкожен | Единый построитель выражения (Lookup `t` и FK/VFK-алиасы): `name → title → ФИО (NULLIF concat_ws) → первая NOT NULL строка → <ref_col>::text`; Lookup ищет по тому же выражению (ФИО — как эталонный `EmployeeRepository.Lookup`); поиск цели без учёта регистра + по имени без схемы при единственном совпадении; колонка ссылки — `references_column`. Lookup остаётся без `lang` | Пользователь видит в списке тот же текст, что выбрал в селекте; контракт Lookup не меняется. Ограничение: для i18n-цели список локализован (`Field`), Lookup — базовая колонка |
| Q-41 | 🤖 Регрессия ветки (найдена FE3): `LargeSchema_300x30(clean-arch)` падает «Exceeding number of iteration limit 1000» — цикл `generated_tables` по `all_tables` (Q-24) и `x = x \| array.add` (~45 колонок) упираются в дефолтный `LoopLimit` Scriban 7 | Движок: `CreateTemplateContext()` задаёт большой конечный `LoopLimit` (+ Throw); тест на 60 колонок и на «бесконечный» цикл; E0 rc=0 | Шаблоны законно обходят всю схему; конечный лимит остаётся защитой. Урок: после каждого слияния гонять и `dotnet test`, не только `verify.ps1` |
| Q-42 | 🤖 Ревью T22: Invalid Dayjs при частичном вводе → `RangeError` и «залипание»; `timestamp without time zone` + `toISOString()` → сдвиг на offset браузера при каждом сохранении (Npgsql 10 выводит timestamptz для Kind=Utc, PG приводит по TimeZone сессии); время до даты подставляет «сегодня» | Guard `isValid()` в обработчике/валидации/`buildDto`; `timestamp` = «время на стене» → `format('YYYY-MM-DDTHH:mm:ss')`, `timestamptz` = момент → `toISOString()`; `TimeField` disabled до выбора даты | Точный round-trip значений; без молчаливой порчи данных. Не делаем: подпись TimeField = подписи DateField, очистка времени → 00:00, ListView показывает сырую ISO-строку datetime-колонок |
| Q-43 | 🤖 Регрессия Task 12 Step 2 (реальный DDL эталона, `regr.*`): парсер молча теряет FK, если один `ALTER TABLE` содержит несколько `ADD CONSTRAINT … REFERENCES` через запятую (`task.meeting`, `sys.custom_svg_icon` в эталоне) | Правка парсера (Task 43): N клауз → N FK; E0 на фикстуре rc=0 | Реальный DDL эталона использует конструкцию; потеря FK деградирует вывод обоих пресетов |
| Q-44 | 🤖 Регрессия Task 12 Step 2: `TextField` в AddEdit `base.tsx` импортируется безусловно → TS6133 у сущности без текстовых/числовых полей (`work_item_assignee`: FK + bool + timestamptz) | Условный импорт по флагу `has_text`, как у остальных полей (после слияния HARN/eslint) | Класс «безусловный импорт при условном использовании» |
| Q-45 | 🤖 Ревью T43: оператор ALTER мог матчиться внутри строкового литерала (`EXECUTE 'ALTER TABLE …'`) и глотать следующий FK-ALTER; O(N·L) время без таймаута (5000 ALTER без `;` — 67 с; парсер открыт через MCP `ParseSql`) | Матч только в начале оператора (`\A` или после `;`), без поглощения завершающей `;`; `RegexOptions.NonBacktracking`/`matchTimeout`; `IF EXISTS`; последний ALTER без `;` | Корректность на миграциях с `DO $$`/`EXECUTE`; защита от DoS. Ограничение: `; ALTER TABLE … REFERENCES` внутри тела `$$`-функции всё ещё распознаётся |
| Q-46 | 🤖 Повторное ревью T43: (1) ALTER с несбалансированной кавычкой (`E'don't'`, `'--'` после strip, `$$it's$$`) поглощал следующий FK-ALTER; (2) NonBacktracking на CREATE-регэкспе замедлил обычный путь в 10–15× (550 КБ дамп: 68 мс → 1064 мс, холодный DFA на локальном экземпляре) | (1) цикл `Match(text, startat)`: неудачный матч продолжает с `Index + 1`; (2) CREATE — backtracking + `matchTimeout` (защита от DoS), ALTER/PK — NonBacktracking; все три `static readonly` | Корректность соседних операторов; скорость обычного пути CLI; DoS-защита сохраняется |
| Q-47 | 🤖 Ревью T34: `has_vfk` считается по всем VFK, а рендер — по `dto_columns` (без `tenant_id` и др.); `tenant_id` без REFERENCES + таблица `tenants` → VFK → неиспользуемые `SelectField`/`hiddenFields` (TS6133/eslint). Также: сбой eslint (exit ≥ 2) засчитывался как провал стадии, а не infra | `has_vfk` и зависимое — только по VFK-колонкам из `dto_columns`; eslint exit ≥ 2 → `Stop-Infra` (exit 100); preflight `eslint.js`; изоляция целевых папок в копии фронта | Класс Q-44 (безусловный импорт при условном использовании); контракт харнесса `exit 100` = инфраструктура |
| Q-48 | 🤖 Ревью T32 (мутационный прогон): тесты store не ловят регрессии Q-42 на nullable date/wall (обязательные поля — только NOT NULL), не покрывают `isValid()`/`handleDateTimeChange`; ожидание timestamptz повторяет выражение store; ListView проверяет только первый FK-фильтр; junction `frontend-run
ode_modules` → эталон остаётся после прогона (ручная очистка `$Work` в PS 5.1 сотрёт `node_modules` эталона) | Тесты DTO для всех date/datetime (вкл. nullable) с литеральными ожиданиями около полуночи, Invalid Date, round-trip `loadEntity`→`buildDto`, все FK-фильтры; харнесс: junction снимается в `finally`, `TZ` фиксирован с ненулевым смещением, проверка Node ≥ 20.11 | Тесты как оракул регрессий шаблонов; безопасность эталона. Ограничение: тесты повторяют классификацию колонок шаблона (ошибка классификации в обоих местах не ловится) |
| Q-49 | 🤖 Исполнение Q-46: глобальный strip `--[^
]*` съедает `');` в `'--');` → перед следующим FK-ALTER нет `;`, рестарт с `Index+1` его не находит | (B) начало оператора — после `;` **или в начале строки**; старты собираются одним проходом, тело ALTER ограничено следующим стартом. (C) strip комментариев с учётом кавычек — **OT-2**, отдельно | Линейность по построению, все 4 сценария ревью. Ограничения: ALTER в начале строки внутри `DO $$…$$` снова распознаётся; FK-клаузы самого ALTER с `'--'` теряются; `DEFAULT '--'` в CREATE TABLE — тот же корень (OT-2) |
| Q-50 | 🤖 Синхронизация гайда эталона (Q-21 B): гайд эталона перенесён в `Specs/tooling/CODEGEN_TEMPLATES.md` незакоммиченной реструктуризацией спек эталона | Правка эталона откладывается. Followup: дописать новые фильтры/данные и поднять `generatorRef` в `.sqlgen.json` эталона до `clean-arch-v2.0` после тега | Не вмешиваться в чужую незакоммиченную реструктуризацию спек эталона; гайд sqlGenerator дописан в Task 14 |
| Q-51 | 🤖 Финальное ревью: фронтовый `lookup_local` (store, тесты) и поиск детей во вкладках сравнивают `references_table` буквально, а бэк (Q-40) — без учёта регистра и по имени без схемы → `REFERENCES ref_kind(id)` при `demo.ref_kind`: бэк JOIN-ит, фронт ставит заглушку `[]`, обязательный FK не сохранить | Один резолвер цели (Q-40) во всех фронтовых шаблонах: AddEdit/ListView store, тесты store, `mtmTabs`, `popupForm` | Правила Q-24 и Q-40 не должны расходиться; снимает ограничение «FK без схемы не даёт вкладку» (ревью T25) |
| Q-52 | 🤖 Финальное ревью: агентский путь (MCP `save_schema`, batch-transplant) не передаёт `SqlType` → `timestamp` редактируется как дата, время теряется | (a) `SqlType` в схеме и примерах `SqlParsingPrompts` (MCP) и `LlmParser/SystemPrompts`; (c) ограничение для схем без `SqlType` записать | Дата+время v2.0 работает и на агентском пути |
| Q-53 | 🤖 Финальное ревью: Q-36 (вкладка junction) × Q-39 (`#error` без PK `id`) — вкладка ведёт на фронт, которому нужен `id` (edit/delete → `/undefined`) | Вкладка только для детей с поддерживаемым PK (одиночный целочисленный `id`), как в Q-39; Q-36 сужается | Согласованность: неподдерживаемая сущность не встраивается в родителя |
| Q-54 | 🤖 Ревью FINAL: Q-51/Q-53 без регрессионного теста — откат резолвера даёт заглушку lookup, которая компилируется и проходит vitest/eslint; идентичность копий сниппетов держится только комментарием | xUnit-рендер-тесты (lookup без схемы, junction без вкладки) + тест идентичности копий сниппетов (`fk_target` ×6, `label_key` ×3, `ts_kind`/`ts_wall` ×5); FK без схемы в `fixture.sql` | Регрессии, невидимые компилятору, ловятся тестом |
| Q-55 | 🤖 Ревью FINAL: ребёнок без `tenant_id` (Q-18b → `#error`) всё ещё даёт вкладку | Вкладка только у поддерживаемого ребёнка: PK `id` (Q-39) **и** `tenant_id` (Q-18b) | Довод Q-53: неподдерживаемая сущность не встраивается в родителя |

| Q | Находки | Вопрос | Движок? | Статус |
|---|---|---|---|---|
| Q-0 | — | **Мета:** разрешено ли в рамках этой работы менять движок генератора (`Generator.cs`/`Parser.cs`/`LocaleGenerator.cs`)? `AGENTS.md`: «не менять генератор из-за дефектов шаблонов без явного запроса». От ответа зависят Q-2, Q-3, Q-5, Q-7, Q-8, Q-13, Q-17 | — | ✅ 2026-11-02: **разрешены и ломающие правки движка**, условие оператора — «тогда нужен аудит всех наборов шаблонов» → каждое движковое изменение сопровождается аудитом влияния на все пресеты (`clean-arch`, `default`; Task E0). Уточнение (✅ 2026-11-02): аудит = **diff вывода** каждого пресета до/после правки движка; отличия в `default` классифицируются (намеренно/регрессия); изменение вывода `default` → bump его версии |
| Q-1 | — | версия: `clean-arch-v2.0` vs `v1.1` (Task 13) | нет | ✅ 2026-11-02: `clean-arch-v2.0` (breaking) → Task 13 (последней) |
| Q-2 | B-7, F-8 | маршруты: kebab-case + корректный плюрал (`api/bank-accounts`, `companies`) vs как есть | да (хелпер) | ✅ 2026-11-02: вариант A — новые фильтры `to_kebab_case` + `pluralize` → Task 15 |
| Q-3 | F-9 | `to_pascal_case`/`to_camel_case` ломают уже-PascalCase (`DocTemplate`→`doctemplate`): чинить хелпер (затронет `default`) vs новый хелпер | да | ✅ 2026-11-02: вариант A — чинится `ToPascalCase` в движке (оба пресета) + E0 + bump `default` → Task 17 |
| Q-4 | B-8, B-9 | коды прав (`{resource-plural}.{action}` по сидам vs singular), `RequireModule` (заглушка `TODO_module_code` → 403) | возможно | ✅ 2026-11-02 (коды прав): вариант A — `{kebab-plural}.{action}` = `route_name` (`bank-accounts.read`) → Task 16. `RequireModule`-заглушка — отдельный вопрос Q-4b |
| Q-4b | B-9 | что генерировать вместо `[RequireModule("TODO_module_code")]` при плоской раскладке (Q-5 ❌) | нет | ✅ 2026-11-02: вариант A — оставить fail-closed заглушку, уточнить текст TODO → Task 16 Step 1b |
| Q-5 | B-10, F-10 | namespace/папки по модулю (`Entities.Organization`, `DataModels/Documents`) vs плоско; нужна переменная модуля | да | ❌ 2026-11-02: вариант C — **оставить плоско**; раскладка по модулям — ручная при transplant (варианты A `--module` / B schema→module отклонены) |
| Q-6 | B-11, B-12, F-16 | удаление/видимость: `Deactivate()` vs soft-delete для `org.*`; принудительный `is_active` в списке; `isActive` в Update DTO и форме | нет | ✅ 2026-11-02 (Q-6a, механизм удаления): вариант A — приоритет `is_active`; только `is_deleted` → soft-delete; без флагов → физический `DELETE` → Task 18. ✅ 2026-11-02 (Q-6b, видимость): вариант A — как эталон → Task 19. ✅ 2026-11-02 (Q-6c): вариант A — `IsActive` в Update DTO, switch только при edit, чип в списке → Task 20 |
| Q-7 | B-14, F-19 | `date` → `DateOnly` (спека эталона) vs `DateTime`; `timestamptz` во фронте — дата (как в плане, Task 9) vs дата+время | да (парсер) | ✅ 2026-11-02 (`date`): вариант B — движок отдаёт `sql_type`, `clean-arch` маппит `date → DateOnly`, `default` не меняется → Task 21. ✅ 2026-11-02 (Q-7b): вариант B — `DateField` + `TimeField`, `toISOString()` → Task 22 |
| Q-8 | B-5, B-20 | display-имя FK: `name` / `Field()` i18n (`SqlI18n`, сейчас подключён и не используется) / ФИО / TODO; нужны ли колонки целевых таблиц в `all_tables` | возможно | ✅ 2026-11-02: вариант A — движок отдаёт `columns` в `all_tables`; выбор `Field()`/`name`/`title`/ФИО/первая строка; вне генерации → `NULL::text` без JOIN → Task 23 |
| Q-9 | F-5, F-13 | фильтрация дочернего списка по родителю: nested-route (`/companies/{id}/bank-accounts`) vs FK-query; что считать композицией (вкладки у справочников) | нет/возможно | ✅ 2026-11-02 (Q-9a, фильтр): вариант A — FK-query `parentFilter`, предзаполнение+скрытие FK → Task 24. ✅ 2026-11-02 (Q-9b): вариант A — NOT NULL не-системный FK, без вкладок у `ref_*` → Task 25 |
| Q-10 | — | (объединён с Q-6) | — | — |
| Q-11 | B-15, F-15 | генерировать ли интеграционные артефакты: DI-сниппет (`ProductModules` seam), routes/nav/routeMap, сиды `auth.permission`/`sys.module`, аудит-триггер `trg_audit_<schema>_<table>` | возможно | ✅ 2026-11-02: все три — DI-сниппет, SQL (права + аудит-триггер), фронт routes/nav — фрагментами в `Integration/` → Task 26 |
| Q-12 | F-11, F-12 | (решено как техническое → Task 11f) | — | — |
| Q-13 | F-17, F-18 | i18n-каркас `LocaleGenerator` для `clean-arch` (ключи `label:<entityCamel>.<camelCol>`, локали `ru-RU`/`en-US`); отсутствующий ключ `common:all` | да | ✅ 2026-11-02: вариант B — фрагмент `Integration/$table$_locales.json` шаблоном + флаг `localeSkeleton` в `preset.json` → Task 27 |
| Q-14 | B-26 | `created_by`: user id vs employee id (DDL — FK на `org.employee`; эталон непоследователен) | нет | ✅ 2026-11-02: вариант B — **всегда `UserId`** (как сейчас, как `BankAccountService`); варианты A (`EmployeeId`) и C (по цели FK) отклонены. Известный риск: на DDL эталона (`created_by REFERENCES org.employee`) при несовпадении id user/employee — FK-нарушение; правится вручную при transplant |
| Q-15 | — | закрепить харнесс Task 1 в репо как регрессионный тест (`tools/`/`SqlGenerator.Tests`) vs оставить внешним | нет | ✅ 2026-11-02: вариант A — `tools/verify-clean-arch/` (`verify.ps1`, `fixture.sql`, `fixture_real.sql`), путь к эталону параметром → Task 1; строка в `AGENTS.md` — текстом на согласование в Task 14 |
| Q-16 | B-22 | `EntityNotFoundException("<EntityName>", id)` → смешение языков («Contract с ID 5 не найден»); источника человекочитаемого имени нет | возможно | ✅ 2026-11-02: вариант B — идентификаторы + TODO-маркеры (сервис, валидаторы) → Task 29 |
| Q-17 | B-23 | `MaximumLength(255)` жёстко (в т.ч. для `text`); длина `VARCHAR(n)` в шаблон не передаётся; сообщения валидаторов с PascalCase-идентификаторами | да | ✅ 2026-11-02 (длина): вариант B — **убрать `MaximumLength`**, длину ограничивает БД → Task 28. Тексты сообщений — в Q-16 |
| Q-18 | B-16, B-27 | таблицы без `tenant_id` (шаблон безусловно пишет `TenantId`); имя сущности `Task` конфликтует с `System.Threading.Tasks.Task` | возможно | ✅ 2026-11-02 (Q-18a, имена): вариант A — Domain-класс `<Entity>Entity` по списку-исключению → Task 30. ✅ 2026-11-02 (Q-18b): вариант B — не поддерживаются, явный `#error` в Domain → Task 31 |
| Q-19 | — | дефект парсера (вне шаблонов): `UNIQUE (...)` распознаётся как колонка `unique` (см. `verify_regex/*Repository.cs:15`) — документировать в реестре / чинить | да | ❌ 2026-11-02: **не воспроизводится** — probe на текущем движке: `UNIQUE (tenant_id, code)`, `CONSTRAINT … UNIQUE`, `CHECK` пропускаются корректно (колонки `id, tenant_id, code, name`); `verify_regex/` — устаревший вывод старого парсера |
| Q-22 | — | **(новое, вне аудита)** `Scriban 6.0.0` с известными уязвимостями: NU1904 critical GHSA-5wr9-m6jw-xx44, NU1903 high GHSA-24c8-4792-22hx / GHSA-7jvp-hj45-2f2m / GHSA-c875-h985-hvrc, NU1902 moderate GHSA-5rpf-x9jg-8j5p (вывод `dotnet run` 2026-11-02). Обновлять ли пакет (затронет рендер всех пресетов → E0) | да | ✅ 2026-11-02: вариант A — `7.5.3` (проверено: без известных уязвимостей; `6.6.0` всё ещё уязвима) **первой движковой задачей** → Task 1b |
| Q-23 | B-2 (расшир.) | **(из исполнения T4)** `GetBy*` и FK-фильтры `ListFilter`/`GetList` для audit-FK `created_by`/`updated_by`/`deleted_by` | нет | ✅ 2026-11-02: вариант A — пропускать все системные FK (`tenant_id`, `created_by`, `updated_by`, `deleted_by`) в `GetBy*` и FK/VFK-фильтрах (тот же список, что Q-9b) → Task 33 |
| Q-24 | F-2 (расшир.) | **(из исполнения BE2)** фронт: FK/VFK на таблицу, НЕ входящую в текущую генерацию (напр. `sys.custom_svg_icon`, `org.employee`) — импорт `@api/<Target>/useGet<Target>Lookup` несуществующего модуля → TS2307 | нет | ✅ 2026-11-02: вариант A — как Q-8 на бэке: без импорта, `xxxRefs = []` + `// TODO: lookup <Target>` → Task 35 |
| Q-22b | — | **(из ревью Task 1b)** Scriban 7.5.3 сменил дефолты `TemplateContext`: `LimitToString` 0 → 1 МБ, `ObjectRecursionLimit` 0 → 20, `OnOutputLimit/OnStringLimit = Truncate` — вывод > 1 МБ **молча обрезается** (`TemplateContext.cs:804-822` исходников 7.5.3) | да | ✅ 2026-11-02: вариант B — **лимиты 7.x оставить, превышение → Throw** (явная ошибка рендера) + тест на большую схему → Task 1b (доп. коммит). Отклонены: A (вернуть 6.0: без лимитов), C (тихая обрезка) |
| Q-20 | — | фронт: генерировать ли тесты store (`FRONTEND_TESTING.md` 90/80%; в эталоне фичевых тестов нет); ref-таблицы — полный CRUD vs `/api/refs/{table}` (`FRONTEND_API_PATTERN.md:24-25`) | нет | ✅ 2026-11-02 (Q-20a, тесты): вариант A — генерировать `__tests__/store.test.ts` для FormStore/ListStore + этап vitest в харнессе → Task 32. ✅ 2026-11-02 (Q-20b): вариант A — **как сейчас**: полный CRUD + собственный `/lookup` для `ref_*`; общий `/api/refs` эталона (белые списки `RefService.cs:11-16`, `RefRepository.cs:13-32`) не используется — изменений нет |
| Q-21 | — | `Specs/template-authoring-guide.md` эталона не описывает `quote_ident`, `map_type`, `virtual_foreign_keys`, `virtual_all_tables` (`Generator.cs:353-367`) — обновлять ли (другой репо) | нет | ✅ 2026-11-02: вариант B — **оба гайда синхронно** (sqlGenerator + эталон) → Task 14 (тексты на согласование) |
