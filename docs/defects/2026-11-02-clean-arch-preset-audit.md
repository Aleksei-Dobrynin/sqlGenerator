# Аудит пресета `clean-arch` против эталона `core_clean_arch_template` (2026-11-02)

> **Контекст.** Сверка шаблонов `templates/clean-arch/**` (тег `clean-arch-v1.0`, рабочее дерево = тег)
> с живым кодом эталона `D:\Practice\core_clean_arch_template` (`new_backend_boilerplate`,
> `new_frontend_boilerplate`, `Specs/`). Копия шаблонов в `core_clean_arch_template/templates/` —
> устаревший снимок 2026-04-14, эталоном **не** считалась.
>
> **Как проверено.** Генерация CLI по синтетической DDL и реальным таблицам эталона (`task.task`,
> `org.bank_account`, `org.ref_kind`); backend — `dotnet build` scratch-копии эталона с подложенным
> сген-кодом (`TreatWarningsAsErrors=true`); frontend — `tsc --noEmit` с флагами `tsconfig.app.json`
> эталона (сам эталон в харнессе — 0 ошибок). Эталон не модифицировался.
>
> **План исправления:** `docs/superpowers/plans/2026-11-02-clean-arch-compile-fixes.md` (решения
> оператора Q-0…Q-22 и делегированные 🤖 Q-25…Q-50 — в его реестре). Целевая версия — `clean-arch-v2.0`.

## Легенда

Серьёзность (шкала аудита): 🔴 ломает сборку/рантайм · 🟠 расходится с конвенцией/спекой эталона (ручная
правка при transplant) · 🟡 косметика/стиль.
Статус: ⬜ в плане, не исправлено · ✅ исправлено (SHA коммитов ветки `fix/clean-arch-compile`) · ➖ оставлено как есть по решению оператора · ❌ не дефект · 📋 отложено.

---

## Backend

| ID | Сер. | Суть | Доказательство | Решение / задача | Статус |
|---|---|---|---|---|---|
| CA-B-1 | 🔴 | `Reconstitute(int? id)` для `SERIAL PRIMARY KEY` → CS0266 | `Domain/$table$.cs.sbn:132` (нет `!col.is_primary_key`, у свойства есть — стр. 71); эталон `Company.cs:75` `int id` | Task 3 | ✅ `c4a9742` |
| CA-B-2 | 🔴 | `GetByTenant(int tenantId, int tenantId)` → CS0100 (цикл по всем FK, вкл. `tenant_id`) | `I$table$Repository.cs.sbn:21-23`, `$table$Repository.cs.sbn:265-287` | Task 4; расширено Q-23 → Task 33 (все системные FK) | ✅ `bebe2ba`, `fb7d451`, `756c437` |
| CA-B-3 | 🔴 | `.Must("NOT t.is_deleted")` с 1 аргументом → CS7036 | `$table$Repository.cs.sbn:202,204,335,337`; эталон `WhereBuilder.cs:12` — только 3-арг. `Must` | Task 5 | ✅ `4b12ccd` |
| CA-B-4 | 🔴 | `deleted_at`/`deleted_by` в `dto_columns` → дубли в UPDATE (CS0833 + двойной SET) | фильтр `dto_columns` в 12 шаблонах; `Generator.cs:308` (системные — только id/created_*/updated_*) | Task 2 | ✅ `06c01d3` |
| CA-B-5 | 🔴 рантайм | display-имя FK всегда `fk_x.name` — у `org.employee` (ФИО), `task.meeting` (`title`) колонки нет | `$table$Repository.cs.sbn:170,176,233,239`; эталон `CompanyRepository.cs:174` `{Field("lf")}` | Q-8 → Task 23; единое правило display/Lookup — Q-40 | ✅ движок `0eee522`, `6779c27`, `58ce8e5`; шаблоны `c66e7dc`, `88e51da`, `3395fc6`, `14a4a9f` |
| CA-B-6 | 🔴 рантайм | висячие запятые в SQL (`, WHERE` / `, FROM`) без audit/`is_active` | `$table$Repository.cs.sbn:119-133,167-184,271-303` | Task 6 | ✅ `91ec75e`, `5a96e84` |
| CA-B-7 | 🟠 | маршрут `api/bankaccounts`, наивный плюрал `companys` | `Controllers/…sbn:2,11`; `ToSnakeCase` не режет PascalCase (`Generator.cs:61-70`); эталон `api/doc-template-types`, `api/companies` | Q-2 → Task 15; источник маршрута — Q-38 | ✅ движок `b282d29`; шаблоны `9cae65b`; харнесс CONSISTENCY `0bc20c6`, `5bef9ac`, `2d65bb3` |
| CA-B-8 | 🟠 | коды прав `bankaccount.read` (singular, без разбивки); сида нет → 403 не-ADMIN | `Controllers/…sbn:23-54`; эталон `Db_phase_00_seed_01.sql:20-26` (`employees.*`, `tasks.*`) | Q-4 → Task 16 | ✅ `874e230` |
| CA-B-9 | 🟠 | `[RequireModule("TODO_module_code")]` → 403 `MODULE_NOT_LICENSED` | `Controllers/…sbn:12`; `RequireModuleAttribute.cs:23-34` | Q-4b → Task 16 (уточнён TODO, fail-closed) | ✅ `874e230`, `eb41a17` (заглушка остаётся по Q-4b, TODO перечисляет коды `sys.module`) |
| CA-B-10 | 🟠 | namespace/папки плоско; эталон — по модулю (`Domain.Entities.Organization`, `Validators.Organization`) | все backend-шаблоны; `AGENTS.md` эталона :441-452 | Q-5 — оставить плоско | ➖ |
| CA-B-11 | 🟠 | принудительный `is_active = true` в списке; фильтр `IsActive` работает только при обеих колонках | `$table$Repository.cs.sbn:200-209,334-338`; эталон `CompanyRepository.cs:214-218` | Q-6b → Task 19 | ✅ `c44d2b2`, `fb7be58`, `27c97e6` |
| CA-B-12 | 🟠 | при обеих колонках — soft-delete (эталон: `Deactivate()`); без флагов Delete — no-op + 204 | `Services/…sbn:127-131`; эталон `CompanyService.cs:239`, `BankAccountService.cs:142`, `SpecializationService.cs:126` | Q-6a → Task 18 | ✅ `512b65c` (при `is_active` + `is_deleted` удаление = `Deactivate()` — «Известные ограничения» плана) |
| CA-B-13 | 🟠 | `DeletedAt/DeletedBy` в Create/Update DTO — клиент может менять пометку удаления | следствие CA-B-4; эталон `CreateCompanyDto.cs` без служебных полей | Task 2 | ✅ `06c01d3` |
| CA-B-14 | 🟠 | `date` → `DateTime`; эталон — `DateOnly` | `Parser.cs:410`; эталон `TaskDtos.cs:12`, `Employee.cs:38`, `DateOnlyTypeHandler.cs`; спека `BACKEND_DAPPER_PATTERN.md:213-216` | Q-7 → Task 21 | ✅ движок `9a8d84a`; шаблоны `df94a0f` |
| CA-B-15 | 🟠 | нет DI-регистрации repo/service (рантайм-ошибка резолва), сида прав, аудит-триггера | эталон `ProductModules.cs:14-18`, `Template_v1_indexes_and_audit.sql:89-91` | Q-11 → Task 26 (`Integration/`) | ✅ `696c02c`, `483f17e` (фрагменты; вставка в проект — вручную) |
| CA-B-16 | 🟠 | `TenantId`/`t.tenant_id` безусловно → CS0117 для таблицы без `tenant_id` | `Domain…sbn:107`, `Repositories…sbn:82,134` | Q-18b → Task 31 (`#error`) | ✅ `3a63d5f` |
| CA-B-17 | 🟠 | поиск жёстко `t.name ILIKE` → ошибка SQL без колонки `name` | `$table$Repository.cs.sbn:206` | Task 11c; выражение поиска — общий построитель Q-40 | ✅ `7629b8e`, `88e51da` |
| CA-B-18 | 🟠 | три разных детектора аудита; частичный аудит/`timestamp` без tz → ошибки компиляции | `Domain…sbn:2-9`, `DTOs…sbn:13`, `Repositories…sbn:20-22`; эталон `IAuditableEntity.cs:6-12` | Task 11a | ✅ `df9baaa`, `c6837ec`, `3ad6b82`, `2d7d930` |
| CA-B-19 | 🟡 | LEFT JOIN по всем FK (`sys.tenant`, `created_by`…) | `$table$Repository.cs.sbn:186-191,247-252` | Task 11d | ✅ `59c3bc3` |
| CA-B-20 | 🟡 | `using static SqlI18n` подключён, `Field()` не используется | `$table$Repository.cs.sbn:57` | Q-8 → Task 23 (используется для i18n-целей) | ✅ `c66e7dc` (`{Field()}` при `name_kg` И `name_en` — Q-37) |
| CA-B-21 | 🟡 | TODO ссылается на несуществующий `IDateTimeProvider` | `Domain…sbn:118,165,176,190,199` | Task 11b | ✅ `58d22dc` |
| CA-B-22 | 🟡 | `EntityNotFoundException("<EntityName>", id)` — смешение языков | `Services/…sbn:58,99,125`; эталон `CompanyService.cs:201` ("Компания") | Q-16 → Task 29 (TODO) | ✅ `8aad5a8` |
| CA-B-23 | 🟡 | `MaximumLength(255)` жёстко, в т.ч. для `text` | `Validators/…sbn:23-28,59-64`; эталон `TaskValidators.cs:9` (500) | Q-17 → Task 28 (убрать) | ✅ `141312e` |
| CA-B-24 | 🟡 | `SortFields` склеен в одну строку; нет `id/isactive/createdat`; дубль `t.id AS Id` в List | `$table$Repository.cs.sbn:63-68,241-245`; эталон `EmployeeRepository.cs:13-21` | Task 11e, Task 6 | ✅ `d60ee20`, `91ec75e` |
| CA-B-25 | 🟡 | Lookup берёт первую NOT NULL строку (напр. `code`, не `name`) | `$table$Repository.cs.sbn:318-324` | Task 11c; Q-40 | ✅ `7629b8e`, `fca4bf9`, `88e51da` |
| CA-B-26 | 🟡 | `created_by` = `UserId`, а DDL эталона — FK на `org.employee` | `Services/…sbn:78`; `Core.sql:579-583`; эталон непоследователен (`BankAccountService.cs:48` vs `TasksController.cs:16-17`) | Q-14 — оставить `UserId` (известный риск FK) | ➖ |
| CA-B-27 | 🟡→🔴 | `class Task` конфликтует с namespace `Template_v1.Domain.Entities.Task` и `System.Threading.Tasks.Task` | эталон `Entities/Task/TaskEntity.cs:3` | Q-18a → Task 30 (`TaskEntity`) | ✅ `a9baf52`, `44268db` (файл называется `Task.cs`; генерация сущности, уже существующей в проекте, не поддерживается — Q-26, «Известные ограничения») |

## Frontend

| ID | Сер. | Суть | Доказательство | Решение / задача | Статус |
|---|---|---|---|---|---|
| CA-F-1 | 🔴 | импорт несуществующего `@constants/types` (TS2307) | `AddEditView/store.ts.sbn:36`, `ListView/store.ts.sbn:38`; эталон — `constants/DataModels/Organization/CompanyTypes.ts:34-37` | Task 8 | ✅ `3fa3cd2` |
| CA-F-2 | 🔴 | lookup-импорт из имени колонки (`currency_id` → `@api/Currency/…`), не целевой таблицы; VFK со схемой → `DemoWidget` | `store.ts.sbn:40,44,109,113` (оба store) | Task 8; цели вне генерации — Q-24 → Task 35 | ✅ `3fa3cd2`, `e92f839` |
| CA-F-3 | 🔴 | `short/float/double/Guid/TimeSpan/byte[]/DateTimeOffset` выпадают из TS-DTO/store (TS2339) | `Types/$table$Types.ts.sbn:20-72`, `store.ts.sbn:55-69`; маппинг `Parser.cs:401-416`; спека `template-authoring-guide.md` §5.1 (fallback) | Task 9 | ✅ `5fb1cc8`, `9292df9` |
| CA-F-4 | 🔴 | NOT NULL FK: `number \| null` → `number` в `buildDto` (TS2322) | `Types…sbn:65-66`, `store.ts.sbn:168`; эталон `EmployeeAddEditView/store.ts:120` (`?? 0`) | Task 9 | ✅ `5fb1cc8` |
| CA-F-5 | 🔴 | `idMain` не используется (TS6133); дочерний список не фильтруется по родителю | `ListView/index.tsx.sbn:51`; эталон `BankAccountListView/index.tsx:23-31` | Task 10 (сборка) + Q-9a → Task 24 (фильтр) | ✅ `dd991bd` (T10); `0d8f0a0`, `1beb629` (T24) |
| CA-F-6 | 🔴 | `deleteItem(row.id, row.<nullable>)` (TS2345) | `ListView/index.tsx.sbn:28-33,140-141` | Task 10 | ✅ `dd991bd` |
| CA-F-7 | 🔴 | без обязательных полей: `import {  }`, неиспользуемые `i18n/store/isAll` (TS6133) | `AddEditView/valid.ts.sbn:32-38` | Task 11 | ✅ `2d40673`, `9c20331` |
| CA-F-8 | 🟠 | маршруты `/api/doctemplates`, `/user/doctemplates` | все `Api/*.sbn:2`; эталон `App.tsx:103-105` | Q-2 → Task 15; Q-38 | ✅ движок `b282d29`; шаблоны `9cae65b`; харнесс CONSISTENCY `0bc20c6`, `2d65bb3` |
| CA-F-9 | 🟠 | `ToPascalCase` понижает хвост → `doctemplate` (i18n-ключи, пропы, data-cy) | `Generator.cs:31-36`; эталон `label:docTemplateType.*` (`ru-RU/label.json:201-212`) | Q-3 → Task 17 (затрагивает `default`) | ✅ `eb9f4f2`, `725788a` (Q-33), `6e40d95` (Q-34); `default` → 4.0 `15bff80` (Q-25) |
| CA-F-10 | 🟠 | `DataModels/<Entity>/` вместо папки модуля | все импорты Types; эталон `DataModels/Documents/…` | Q-5 — оставить плоско | ➖ |
| CA-F-11 | 🟠 | ручные `Tabs`+`Box` вместо `TabSection` | `mtmTabs.tsx.sbn:44,67-136`; `FRONTEND_FORM_PATTERN.md:66`; эталон `Employee/…/mtmTabs.tsx:19-33` | Task 11f | ✅ `e3c3949` |
| CA-F-12 | 🟠 | ручной split, `maxWidth="xl"` всегда; правая панель без детей | `popupForm.tsx.sbn:49-61`; эталон `Employee/…/popupForm.tsx:49-52`, `DocTemplateType/…/popupForm.tsx:45` | Task 11f | ✅ `e3c3949` |
| CA-F-13 | 🟠 | вкладкой становится любая таблица с FK на текущую (справочник валют, audit-FK) | `mtmTabs.tsx.sbn:4-14` | Q-9b → Task 25 | ✅ `dc16ea6`, `ea29cdb` |
| CA-F-14 | 🟠 | Cancel → `navigate(-1)` | `AddEditView/index.tsx.sbn:35`; `FRONTEND_FORM_PATTERN.md:392` | Task 11g | ✅ `c825fac` |
| CA-F-15 | 🟠 | не генерируются регистрации routes/routeMap/nav | эталон `productRoutes.tsx`, `productRouteMap.ts`, `productNav.tsx`, `productPulseNav.tsx` | Q-11 → Task 26 | ✅ `696c02c` (фрагмент `Integration/<Entity>_frontend.tsx.txt`; вставка — вручную) |
| CA-F-16 | 🟠 | `isActive` нет в Update DTO/форме/списке — реактивация невозможна | `Types…sbn:4`; эталон `DocTemplateTypeTypes.ts:35`, `BankAccountAddEditView/base.tsx:74-84`, `DocTemplateTypeListView/index.tsx:41-52` | Q-6c → Task 20 | ✅ `724023c`, `72d43ab` |
| CA-F-17 | 🟠 | `LocaleGenerator` пишет ключи формата `default` (`<Entity>AddEditView.<snake>`, `en`) — для clean-arch бесполезны | `LocaleGenerator.cs:28-58`; эталон локали `ru-RU`/`en-US` | Q-13 → Task 27; коллизии ключей — Q-35 (Task 27b) | ✅ `66c35df`, `06b598a`, `53d4d62`, `93735d9`, `3335fbd` |
| CA-F-18 | 🟡 | `t('common:all')` — ключа нет в эталоне | `ListView/index.tsx.sbn:122` | Q-13 → Task 27 (фрагмент `common.all`) | ✅ `66c35df` |
| CA-F-19 | 🟡 | `timestamp/timestamptz` → `format('YYYY-MM-DD')`: время теряется при сохранении | `AddEditView/store.ts.sbn:166` | Q-7b → Task 22 (DateField+TimeField); устойчивость — Q-42 | ✅ `5fe24d7`, `019cf26` |
| CA-F-20 | 🟡 | `SearchBar` всегда в обёртке `Box` | `ListView/index.tsx.sbn:101`; эталон `DocTemplateTypeListView/index.tsx:63` | Task 11g | ✅ `c825fac` |
| CA-F-21 | 🟡 | `IPagedResult` из `Organization/CompanyTypes` | так же в эталоне (`api/DocTemplateType/useGetDocTemplateTypes.ts:2`) | без изменений | ❌ |
| CA-F-22 | 🟠 | нет тестов FormStore/ListStore (спека требует 90/80%; в эталоне фичевых тестов тоже нет) | `Specs/frontend/patterns/TESTING.md:69-78,108` | Q-20a → Task 32; сила тестов — Q-48 | ✅ `1d1dbcb`, `d4efa46`; этапы харнесса vitest/eslint `1d1dbcb`, `dfde0aa`, `1c57549` |

## Прочее (движок, документация, зависимости)

| ID | Сер. | Суть | Доказательство | Решение / задача | Статус |
|---|---|---|---|---|---|
| CA-X-1 | 🟡 | гайд эталона `Specs/template-authoring-guide.md` не описывает `quote_ident`, `map_type`, `virtual_foreign_keys`, `virtual_all_tables` | `Generator.cs:353-367` | Q-21 → Task 14 (оба гайда синхронно) | ✅ гайд sqlGenerator дописан — `cc26c2e` (Task 14); Q-50 закрыт 2026-11-09: `CODEGEN_TEMPLATES.md` эталона — указатель на `template-authoring-guide.md` sqlGenerator (эталон `6cd8991`) |
| CA-X-2 | — | «`UNIQUE (...)` парсится как колонка `unique`» (вывод `verify_regex/*Repository.cs:15`) | probe 2026-11-02 на текущем движке: `UNIQUE`, `CONSTRAINT … UNIQUE`, `CHECK` пропускаются корректно; `verify_regex/` — устаревший вывод | Q-19 | ❌ |
| CA-X-3 | 🔴 безоп. | `Scriban 6.0.0` с известными уязвимостями (NU1904 critical GHSA-5wr9-m6jw-xx44 и др.); `6.6.0` тоже уязвима, `7.5.3` — без известных | `dotnet list package --vulnerable` 2026-11-02; `SQLFileGenerator.csproj:49` | Q-22 → Task 1b; лимиты — Q-22b | ✅ `cf8743e`, `942684f`, `66c5951` |
| CA-X-4 | 🔴 | `copy` шаблонов в `core_clean_arch_template/templates/clean-arch/` — устаревший снимок 2026-04-14 (раздельные Create/Update/List DTO, без `RequireModule`) | `git log -- templates` эталона: `ad85a0c 2026-04-14` | не эталон; 2026-11-09 копия удалена, `.sqlgen.json` эталона → `clean-arch-v2.0` | ✅ эталон `6cd8991` |

Связанные дефекты реестра: **D-28** (захардкоженный корневой namespace `Template_v1` — затрагивает и `clean-arch`; в план не включён, остаётся ⬜ в `SQL_GENERATOR_TEMPLATE_DEFECTS.md`).

## Итог исполнения (2026-11-03)

Ветка `fix/clean-arch-compile` (план `docs/superpowers/plans/2026-11-02-clean-arch-compile-fixes.md`, Task 0–38, 43, E0). Статусы сверены с `git log master..HEAD` и шаблонами.

| Статус | Кол-во | Находки |
|---|---|---|
| ✅ исправлено | 48 | CA-B-1…9, CA-B-11…25, CA-B-27; CA-F-1…9, CA-F-11…20, CA-F-22; CA-X-1, CA-X-3, CA-X-4 |
| ➖ оставлено по решению | 3 | CA-B-10, CA-F-10 (Q-5, плоская раскладка); CA-B-26 (Q-14, `UserId`) |
| ❌ не дефект | 2 | CA-F-21 (как в эталоне), CA-X-2 (Q-19, не воспроизводится) |

Каждую правку проверяли харнессом `tools/verify-clean-arch/verify.ps1` (`fixture.sql`, `fixture_real.sql`) и `dotnet test`. Финальный прогон на итоговом состоянии ветки (2026-11-03): 7 стадий OK на обеих фикстурах, `dotnet test` 97/97; версия пресета `clean-arch` 2.0 (`57dc89b`). 2026-11-09: ветка слита в `master` (fast-forward), тег `clean-arch-v2.0` на `c2fdbad`; эталон привязан к нему (`6cd8991`).

Ограничения, которые остаются после исправлений, перечислены в «Известных ограничениях» плана (§ «Скоуп»). Среди них: `is_active` + `is_deleted` → `Deactivate()`; физический `DELETE` при ссылках → 500; `Task.cs`/`TaskEntity`; коллизии с уже существующими модулями (Q-26); таблицы без `tenant_id` и без PK `id` → `#error` (Q-18b, Q-39); `pluralize` для имён во множественном числе. Две открытые темы вынесены отдельно:
- **OT-1** — движок пишет предупреждения в stdout, а MCP-сервер работает через stdio JSON-RPC. Предупреждение во время `GenerateFiles`/`QuickGenerate` может попасть в поток протокола.
- **OT-2** — `--`-комментарии вырезаются без учёта строковых литералов (`'--'`, `E'…'`, `$$…$$`). Нужен мини-лексер (Q-49 C).
