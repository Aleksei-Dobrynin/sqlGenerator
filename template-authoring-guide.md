# Template Authoring Guide

Инструкция для AI-агента по созданию новых шаблонов (presets) для SQL-to-Entity генератора.

## 1. Архитектура системы шаблонов

### Что такое preset

Preset -- это набор шаблонов в подпапке `templates/<preset-name>/`. Каждый preset генерирует полный набор файлов для одной сущности: entity, DTO, repository, controller, UI-компоненты и т.д.

### Структура каталогов

```
templates/
└── <preset-name>/
    └── $table$/
        ├── <layer1>/
        │   └── $table$<Suffix>.<ext>.sbn
        ├── <layer2>/
        │   └── <Prefix>$table$<Suffix>.<ext>.sbn
        └── $table$<ViewName>/
            ├── index.tsx.sbn
            └── store.tsx.sbn
```

### Правила именования

| Элемент | Правило | Пример |
|---------|---------|--------|
| Директория preset-а | любое имя | `templates/clean-arch/` |
| `$table$` в пути | Заменяется на `EntityName` (PascalCase) | `$table$/` → `UserProfile/` |
| `$table$` в имени файла | Заменяется на `EntityName` | `$table$Controller.cs.sbn` → `UserProfileController.cs` |
| Расширение `.sbn` | Scriban-шаблон; расширение удаляется на выходе | `store.tsx.sbn` → `store.tsx` |
| Файлы без `.sbn` | Копируются as-is, без обработки | `config.json` → `config.json` |

**Важно:** `$table$` можно использовать несколько раз в одном пути: `$table$/$table$ListView/` → `UserProfile/UserProfileListView/`.

### Маркер пресета `preset.json`

В корне пресета лежит `templates/<preset-name>/preset.json` (`TemplateVersioning/PresetInfo.cs`). Это метаданные, а не шаблон: в вывод он не копируется (`Generator.cs`, `ProcessTemplatesDirectory`).

```json
{ "name": "clean-arch", "version": "3.1", "localeSkeleton": false }
```

| Поле | По умолчанию | Назначение |
|---|---|---|
| `name` | `""` | имя пресета |
| `version` | `""` | версия пресета, зеркалит git-тег `<preset>-vX.Y` (ADR-0004) |
| `localeSkeleton` | `true` | генерировать ли общий каркас словарей i18next (`LocaleGenerator`). `false` — пресет сам выдаёт фрагменты локалей своими шаблонами (так делает `clean-arch`: `Integration/$table$_locales.json.sbn`, решение Q-13) |

Если `preset.json` есть, но это невалидный JSON, движок печатает `WARNING: <путь>: не удалось прочитать preset.json (...); используются значения по умолчанию.` и продолжает с дефолтами. Тогда `localeSkeleton` молча становится `true`. Если файла нет, тоже берутся дефолты, но без предупреждения.

---

## 2. Доступные переменные

### Основные переменные

| Переменная | Тип | Описание |
|---|---|---|
| `entity_name` | `string` | PascalCase имя сущности (`UserProfile`) |
| `table_name` | `string` | Оригинальное имя таблицы из SQL (`user_profiles`) |
| `columns` | `array` | Все колонки таблицы, включая системные |
| `editable_columns` | `array` | Колонки без системных полей |
| `foreign_keys` | `array` | Внешние ключи таблицы |
| `primary_key` | `object` или `null` | Первичный ключ (null если не найден) |
| `all_tables` | `array` | Все таблицы схемы (для cross-table логики) |
| `virtual_foreign_keys` | `array` | Виртуальные FK, выведенные из именования колонок (включены по умолчанию, отключение: `--no-virtual-fks`) |
| `virtual_all_tables` | `array` | Все таблицы с объединёнными real + virtual FK (пустой массив при `--no-virtual-fks`) |

**`all_tables` и `virtual_all_tables` нельзя мутировать.** Движок строит их один раз на всю генерацию (`GenerateOtherFiles`). Эти словари общие для всех шаблонов и всех таблиц (решение Q-30, с 2026-12-24 — на весь прогон, а не на таблицу). Если шаблон присвоит что-то элементу (`t.foo = ...`), изменение увидят следующие шаблоны этой и всех следующих таблиц. Нужны производные данные — собирай их в свои локальные переменные.

### Системные колонки (исключены из `editable_columns`)

```
id, created_at, updated_at, created_by, updated_by
```

### Структура объекта Column

Каждый объект в `columns` и `editable_columns` имеет два набора ключей (оба доступны):

```
PascalCase          snake_case
─────────────       ──────────────
Name                name              # имя колонки (PascalCase)
CSharpType          csharp_type       # C# тип: string, int, long, bool, DateTime, decimal, ...
SqlType             sql_type          # исходный тип PostgreSQL: нижний регистр, без параметров
IsPrimaryKey        is_primary_key    # true/false
IsForeignKey        is_foreign_key    # true/false
IsNullable          is_nullable       # true/false
IsSystem            is_system         # true/false (системная колонка)
```

**`sql_type`** (решение Q-7) — базовый тип PG без длины и точности: `varchar(100)` → `varchar`, `numeric(10,2)` → `numeric`, `timestamp with time zone` → `timestamp with time zone`, `date` → `date`. Нужен, когда одного `csharp_type` мало. Пример: `clean-arch` отображает `date` в `DateOnly`, хотя `csharp_type` у неё `DateTime`:

```scriban
{{~
  # как в templates/clean-arch/$table$/Backend/Domain/$table$.cs.sbn
  cs_types = {}
  for col in columns
    if col.sql_type == "date"
      cs_types[col.name] = "DateOnly"
    else
      cs_types[col.name] = col.csharp_type
    end
  end
~}}
{{~ for col in columns ~}}
    public {{ cs_types[col.name] }} {{ col.name | to_pascal_case }} { get; private set; }
{{~ end ~}}
```

Оговорки:
- `sql_type` пустой (`""`), если схема пришла без исходного типа (LLM/агентский разбор, MCP `GenerateFiles` со своей схемой). Шаблон должен откатываться на `csharp_type`.
- Многословный тип со скобками парсер склеивает до снятия скобок: `character varying(100)` → `character`, а `timestamp(3) with time zone` даёт `csharp_type` `DateTime`, не `DateTimeOffset`. Это существовало до Q-7 и записано в «Известных ограничениях» плана `docs/superpowers/plans/2026-11-02-clean-arch-compile-fixes.md`.

В `editable_columns` `is_system` всегда `false`: системные колонки туда не попадают.

### Структура объекта ForeignKey

```
column_name         # имя FK-колонки в текущей таблице (organization_id)
csharp_type         # C# тип FK (обычно int)
references_table    # имя целевой таблицы (organizations)
references_column   # имя целевой колонки (id)
constraint_name     # имя constraint из БД
```

### Структура объекта PrimaryKey

```
Name / name             # имя PK-колонки
CSharpType / csharp_type # тип PK
```

### Структура объекта в `all_tables`

```
entity_name     # PascalCase имя сущности
table_name      # оригинальное имя таблицы
foreign_keys    # массив FK этой таблицы (в virtual_all_tables — real + virtual)
columns         # колонки этой таблицы, те же ключи, что у Column выше (вкл. sql_type и is_system)
```

`columns` у элементов `all_tables` и `virtual_all_tables` добавлены по решению Q-8. С ними можно смотреть колонки целевой таблицы FK. Например, `clean-arch` так выбирает display-имя для JOIN и Lookup: `name` → `title` → ФИО → первая NOT NULL строка. `is_system` считается по тому же правилу, что у текущей таблицы. Благодаря этому системный `created_by varchar NOT NULL` не станет display-колонкой.

```scriban
{{~
  target = null
  for t in all_tables
    if t.table_name == fk.references_table
      target = t
      break
    end
  end
~}}
{{~ if target ~}}
{{~ for tc in target.columns ~}}
{{~ if !tc.is_system && tc.csharp_type == "string" && !tc.is_nullable ~}}
  // кандидат на display-колонку: {{ tc.name }}
{{~ end ~}}
{{~ end ~}}
{{~ end ~}}
```

Словари элементов общие для шаблонов вызова. Их нельзя мутировать (см. выше).

---

## 3. Функции-фильтры

### Пользовательские (определены в генераторе)

| Фильтр | Вход | Выход | Использование |
|--------|------|-------|---------------|
| `to_pascal_case` | `user_profile` | `UserProfile` | `{{ name \| to_pascal_case }}` |
| `to_camel_case` | `user_profile` | `userProfile` | `{{ name \| to_camel_case }}` |
| `to_snake_case` | `User Profile` | `user_profile` | `{{ name \| to_snake_case }}` |
| `to_kebab_case` | `BankAccount`, `doc_template` | `bank-account`, `doc-template` | `{{ name \| to_kebab_case }}` |
| `pluralize` | `bank-account`, `company` | `bank-accounts`, `companies` | `{{ name \| pluralize }}` |
| `remove_id_suffix` | `organization_id` | `organization` | `{{ fk.column_name \| remove_id_suffix }}` |
| `quote_ident` | `user` | `""user""` | `FROM {{ table_name \| quote_ident }}` внутри C# `@"..."` |
| `map_type` | `int` / `varchar` / `date` | `int` / `string` / `DateTime`, иначе `object` | устаревший; используй `csharp_type` колонки |

**Точная семантика (`Generator.cs`, класс `StringExtensions`):**

- **`to_pascal_case`** делит строку по пробелу, `-`, `_` и `.`, затем делает первую букву каждого слова заглавной. Хвост слова переводится в нижний регистр, только если в слове нет строчных букв. Слова в mixed-case сохраняются (решения Q-3 и Q-33). Примеры: `user_profile` → `UserProfile`, `USER_PROFILE` → `UserProfile`, `DocTemplate` → `DocTemplate` (до Q-3 было `Doctemplate`), `org.bank_account` → `OrgBankAccount`. Парсер считает `EntityName` той же функцией, но сначала отрезает схему (`Parser.ToPascalCase`): `org.bank_account` → `BankAccount`. Поэтому `fk.references_table | to_pascal_case` без отрезания схемы не совпадёт с `entity_name` цели. Сначала отрежь схему: `string.split "." | array.last`.
- **`to_camel_case`** = `to_pascal_case`, затем `JsonNamingPolicy.CamelCase` из System.Text.Json (решение Q-34). Ключ JSON у C#-свойства совпадает с полем TS. Ведущая аббревиатура переводится в нижний регистр целиком, кроме последней заглавной перед строчной: `HTTPServer` → `httpServer`, `UserID` → `userID`, `ID` → `id`, `DocTemplateType` → `docTemplateType`.
- **`to_snake_case`** делит строку только по пробелу, `-`, `_` и `.` и переводит её в нижний регистр. Границу PascalCase он **не** находит: `UserProfile` → `userprofile`. Для разбиения PascalCase используй `to_kebab_case`.
- **`to_kebab_case`** вставляет `-` на разделителях (пробел, `_`, `.`, `-`) и на границах слов: `aB`, `1B`, а также на конце аббревиатуры (`HTTPServer` → `http-server`). Цифра после буквы границей не считается: `address_line_1` → `address-line-1`, а `AddressLine1` → `address-line1`.
- **`pluralize`** склоняет последнее слово по английским правилам: согласная + `y` → `ies`; окончания `s`/`x`/`z`/`ch`/`sh` → `+es`; иначе `+s`. Словаря исключений нет. Уже множественное имя получит лишний суффикс (`settings` → `settingses`), поэтому имена таблиц должны быть в единственном числе.
- **`quote_ident`** оборачивает имя в двойные кавычки и удваивает их под C# verbatim-строку: в выводе `""user""`, в рантайме `"user"`. Внутренние `"` экранируются.

### Маршрут ресурса (решение Q-38)

Маршрут API, путь фронта и коды прав в `clean-arch` строятся **одним выражением**. Это выражение повторяется во всех шаблонах, включая `Integration/`:

```scriban
{{~ route_name = table_name | string.split "." | array.last | to_kebab_case | pluralize ~}}
[Route("api/{{ route_name }}")]           // org.bank_account → api/bank-accounts
```

Маршрут строится от `table_name`, а не от `entity_name`. Схема отбрасывается (`string.split "." | array.last`). Причина в цифрах: `address_line_1` → `address-line-1s`, а `AddressLine1` дал бы `address-line1s`. Строковые литералы компилятор не проверяет, и расхождение копий даёт 403/404 в рантайме. Поэтому стадия CONSISTENCY харнесса `tools/verify-clean-arch/verify.ps1` сверяет маршрут контроллера, фронтовые `/api/` и `/user/`, коды прав и сид прав.

### Пространства имён ядра `Core.*` (`clean-arch` 3.1)

С версии 3.1 backend `clean-arch` выпускается в пространствах имён ядра `Core.*` (было `Template_v1.*`). Это breaking change для потребителя: вывод компилируется только против core и форков, чей код уже назван `Core.*` (форки код ядра не переименовывают, имя продукта — настройка `Product:*`; решение Р-1/Р-6 журнала core `docs/specs/2026-12-14-core-rename-migration-squash-decisions.md`). Потребители на `Template_v1.*` остаются на `clean-arch-v3.0`.

### Семантические UI-id (`clean-arch` 3.0)

С версии 3.0 фронт `clean-arch` размечает элементы семантическими id по нормам репозитория core (`core_clean_arch_template`: `Specs/frontend/patterns/UI_IDS.md` и `UI_IDS_COMPONENTS.md`); `data-cy`/`dataCy` в выводе нет. Это breaking change для потребителя: e2e-селекторы меняются на `cy.ui(...)`, а `mtmTabs.tsx` импортирует `@/guidance`, то есть нужен core с ui-guidance.

Id строится как `db.<схема>_<таблица>.<назначение>[.<элемент>][.<действие>]`, сегменты `[a-z0-9_]`. Сегмент сущности `ui_entity` считает сниппет `ui_entity` (функции `ui_schema_of`/`ui_entity_of`). Таблица — последняя часть имени, схема — предпоследняя (`demo.widget` → `demo_widget`, `cat.demo.gadget` → `demo_gadget`). Если в имени нет схемы, берётся переменная `schema_name` (в модели движка её пока нет), иначе подставляется маркер `schema_name_missing`. Колонка в id — `to_snake_case` от имени колонки.

Сегмент дочерней сущности во вкладке и в `useUiReveal` строится так же, как в шаблонах самого ребёнка: `ui_entity_of(child.table_name, child.schema_name)`. Схема родителя не наследуется (решение I1, вариант A). Поэтому ребёнок без схемы у родителя со схемой даёт вкладку `db.demo_widget.tabs.schema_name_missing_widget_note` и reveal `db.schema_name_missing_widget_note` — ровно тот сегмент, что стоит в `uiId` его ListView и формы.

| Где | Id |
|---|---|
| `ListPageHeader`, `SearchBar`, `DataTable` (строки, `edit`/`delete`, сортировка, пагинация достраивает ui-kit) | `uiId="db.<e>.list"` |
| Фильтр списка по FK/VFK | `uiId="db.<e>.filter.<колонка>"` |
| Поле формы в `base.tsx` (общий для страницы и popup) | `uiId="db.<e>.form.<колонка>"`, `is_active` → `db.<e>.form.is_active`. Пара `DateField`/`TimeField` одной колонки — тот же id плюс `uiKey="date"` / `uiKey="time"` (ключ экземпляра, прецедент core P14). Одиночные поля — без ключа |
| Popup (`FormDialog`) | `uiId="db.<e>.dialog"` |
| Кнопки page-формы | `data-ui="db.<e>.form.cancel"` / `"db.<e>.form.save"` |
| Вкладки (`TabSection`; `tabs` — массив `<Tab key=…/>`, не Fragment) | `uiId="db.<e>.tabs"`, вкладка `data-ui="db.<e>.tabs.<сегмент ребёнка>"` + `useUiReveal('db.<сегмент ребёнка>', …)` с индексом вкладки |
| Chip `is_active` в ячейке списка | без id: неинтерактивная метка |

Фрагменты `Integration/` тоже несут id. В `productRouteMap` у каждой записи есть `routeId`: `<ui_entity>_list`, `<ui_entity>_form_create`, `<ui_entity>_form_edit` (UI_IDS §2.6). В `_locales.json` есть namespace `guide` с меткой `"entity.<ui_entity>"`, которую требует линтер core `tools/check-ui-ids.mjs`. Копии сниппетов `# BEGIN snippet <name>` / `# END snippet <name>` (в том числе `ui_entity`) должны быть идентичны; это проверяет `SqlGenerator.Tests/CleanArchFrontendRegressionTests.cs`. Все id вывода на фикстурах харнесса проверяет C#-порт грамматики core в `SqlGenerator.Tests/CleanArchUiIdGrammarTests.cs`. Словари теста — копия core `vocabulary.json` в `SqlGenerator.Tests/Fixtures/ui-ids-vocabulary.json`; при правке словаря в core копию нужно обновить.

**Чего генератор не валидирует** (движок не меняется, id проверяют тест на фикстурах и линтер core у потребителя):

- `to_snake_case` только делит по пробелу, `-`, `_` и `.` и переводит в нижний регистр. Регистр он не разбивает (`"WidgetLog"` → `widgetlog`, а не `widget_log`), повторные `_` схлопывает (`a__b` → `a_b`), не-ASCII пропускает как есть (такой сегмент не пройдёт грамматику `[a-z0-9_]`).
- Колонка с именем из словаря действий (`sort`, `view`, `select`, `delete`…) даёт неоднозначный id: `db.<e>.form.select` разбирается как действие, а не как поле.
- Длина id не ограничивается: при длинных именах схемы, таблицы и колонки id может превысить лимит грамматики в 128 символов.

### Встроенные Scriban (часто используемые)

| Фильтр | Описание | Пример |
|--------|----------|--------|
| `string.replace` | Замена подстроки | `{{ name \| string.replace "_id" "" }}` |
| `string.downcase` | В нижний регистр | `{{ name \| string.downcase }}` |
| `string.upcase` | В верхний регистр | `{{ name \| string.upcase }}` |
| `array.add` | Вернуть **новый** массив с элементом (исходный не меняется) | `items = items \| array.add item` |
| `array.contains` | Есть ли элемент в массиве (линейный поиск) | `if system_cols \| array.contains col.name` |
| `string.split` + `array.last` | Последний сегмент строки | `{{ table_name \| string.split "." \| array.last }}` |
| `array.size` | Размер массива | `{{ items \| array.size }}` |

### Цепочки фильтров

Фильтры можно комбинировать:

```scriban
{{ fk.column_name | string.replace "_id" "" | to_snake_case }}
{{ fk.references_table | to_pascal_case }}
{{ fk.column_name | to_pascal_case | string.replace "_id" "" }}
```

---

## 4. Синтаксис Scriban

### Интерполяция

```scriban
{{ entity_name }}
{{ entity_name | to_camel_case }}
```

### Условия

```scriban
{{~ if column.is_foreign_key ~}}
  ...FK logic...
{{~ else if column.csharp_type == "bool" ~}}
  ...bool logic...
{{~ else if column.csharp_type == "DateTime" ~}}
  ...date logic...
{{~ else ~}}
  ...default...
{{~ end ~}}
```

### Циклы

```scriban
{{~ for column in editable_columns ~}}
  {{ column.name }}: {{ column.csharp_type }}
{{~ end ~}}
```

### Последний элемент в цикле (для разделителей)

```scriban
{{~ for column in columns ~}}
  {{ column.Name }}{{~ if !for.last ~}}, {{~ end ~}}
{{~ end ~}}
```

### Присвоение переменных

```scriban
{{~ my_list = [] ~}}
{{~ has_feature = false ~}}
{{~ for item in source ~}}
  {{~ if condition ~}}
    {{~ has_feature = true ~}}
    {{~ my_list = my_list | array.add item ~}}
  {{~ end ~}}
{{~ end ~}}
```

### Whitespace control

`~` у скобок удаляет пробелы/переносы строк с соответствующей стороны:

```scriban
{{~ expression ~}}    # убрать пробелы с обеих сторон
{{ expression ~}}     # убрать только справа
{{~ expression }}     # убрать только слева
{{ expression }}      # сохранить пробелы
```

**Правило:** используй `~` почти всегда в управляющих конструкциях (`if`, `for`, `end`), чтобы избежать лишних пустых строк в выходном файле.

### Оговорки Scriban 7 (движок — Scriban 7.5.3, решение Q-22)

Проверено на 7.5.3.

**Авто-отступ многострочного вывода.** Если выражение `{{ ... }}` выводит несколько строк, каждая следующая строка получает отступ строки, на которой стоит `{{`. Добавлять пробелы в разделитель не нужно, иначе отступ удвоится.

**`array.join ",\n"` даёт голый LF.** `\n` в строковом литерале — это LF. Если шаблон в CRLF, получится файл со смешанными окончаниями: `a,<LF>    b<CR><LF>`. Многострочные списки (SQL `SELECT`/`SET`/`INSERT`, JSON-фрагменты) рендери **циклом**, по элементу на строку. Тогда окончание строки берётся из самого шаблона (решения Q-27 и Q-31):

```scriban
{{~ for item in select_list ~}}
                {{ item }}{{ if !for.last }},{{ end }}
{{~ end ~}}
```

У `if`/`end` внутри строки нет `~`: `{{~ end ~}}` съел бы перенос строки шаблона, и элементы склеились бы в одну строку (так было в B-24 и Q-27). Пример из шаблонов `clean-arch`: `$table$Repository.cs.sbn`, `SortFields`. Похожие примеры с `{{~ if !for.last ~}}` в §4 и §5.7 подходят для однострочных списков.

**`LoopLimit` = 1 000 000 итераций на рендер** (`FileGenerator.CreateTemplateContext()`, решение Q-41). Счётчик общий для всего рендера одного шаблона. В него идут и внутренние итерации встроенных функций: `array.add` копирует массив, `array.contains` перебирает его. Поэтому `x = x | array.add i` в цикле на N элементов стоит порядка N²/2 итераций. Дефолтные 1000 у Scriban 7 ломались уже на таблице в ~45 колонок. Лимит конечный: бесконечный цикл всё равно бросает `ScriptRuntimeException`.

**Для множеств используй словари, а не `array.add`/`array.contains`.** Запись и проверка ключа выполняются за O(1) и в счётчик почти не идут:

```scriban
{{~
  dto_col_set = {}
  for col in dto_columns
    dto_col_set[col.name] = true
  end
  for vfk in virtual_foreign_keys
    if dto_col_set[vfk.column_name]
      # ...
    end
  end
~}}
```

`array.contains` оставляй для коротких константных списков вроде `["tenant_id", "created_by", "updated_by", "deleted_by"]`.

**Лимиты вывода → ошибка, не обрезка** (решение Q-22b). `LimitToString` (1 048 576), лимит вывода и `ObjectRecursionLimit` (20) оставлены по умолчанию Scriban 7. Их превышение бросает исключение, и движок пишет `Error rendering template ...`, не создавая обрезанный файл. Дефолт Scriban 7 — тихая обрезка с `...`.

---

## 5. Паттерны шаблонов

### 5.1. Type-aware rendering (маппинг по типу)

Выбор компонента, валидации или инициализации на основе `csharp_type`:

```scriban
{{~ if column.csharp_type == "string" ~}}
  ...строковая логика...
{{~ else if column.csharp_type == "int" || column.csharp_type == "long" ~}}
  ...числовая логика...
{{~ else if column.csharp_type == "bool" ~}}
  ...булевая логика...
{{~ else if column.csharp_type == "DateTime" ~}}
  ...дата...
{{~ else if column.csharp_type == "decimal" ~}}
  ...десятичные...
{{~ else ~}}
  ...fallback...
{{~ end ~}}
```

**Типичный маппинг:**

| csharp_type | UI компонент | Валидация (Yup) | Инициализация |
|-------------|-------------|-----------------|---------------|
| `string` | TextField | `yup.string()` | `""` |
| `int`, `long` | TextField (number) | `yup.number()` | `0` |
| `bool` | Checkbox | `yup.boolean()` | `false` |
| `DateTime` | DateField | `yup.date()` | `null` |
| `decimal` | TextField (number) | `yup.number()` | `0` |

### 5.2. FK-aware rendering

Поля с `is_foreign_key == true` обрабатываются особо:

```scriban
{{~ if column.is_foreign_key ~}}
  {/* Lookup / Select для FK */}
  <LookUp
    value={store.{{ column.name }}}
    data={store.{{ column.name | string.replace "_id" "" | to_snake_case }}_list}
    ...
  />
{{~ end ~}}
```

**Паттерн именования FK-ресурсов:**

| Исходное | Преобразование | Результат |
|----------|---------------|-----------|
| `organization_id` | `string.replace "_id" ""` | `organization` |
| список для LookUp | `+ "_list"` | `organization_list` |
| метод загрузки | `load + to_pascal_case` | `loadOrganizationList()` |
| API-вызов | `get + to_snake_case + "s"` | `get_organizations()` |

### 5.3. Master-detail (parent-child)

Поиск дочерних таблиц через `all_tables`:

```scriban
{{~
  child_tables = []
  for other_table in all_tables
    for fk in other_table.foreign_keys
      if fk.references_table == table_name
        child_tables = child_tables | array.add other_table
      end
    end
  end
~}}
{{~ if child_tables.size > 0 ~}}
  // У этой таблицы есть дочерние записи
  {{~ for child in child_tables ~}}
    // Дочерняя таблица: {{ child.entity_name }}
  {{~ end ~}}
{{~ end ~}}
```

### 5.4. Detect audit fields

Проверка наличия audit-полей для условного наследования:

```scriban
{{~
  has_audit_fields = false
  for column in columns
    if column.Name == "created_at" || column.Name == "updated_at" || column.Name == "created_by" || column.Name == "updated_by"
      has_audit_fields = true
      break
    end
  end
~}}
{{~ if has_audit_fields ~}}
  public class {{ entity_name }} : BaseLogDomain
{{~ else ~}}
  public class {{ entity_name }}
{{~ end ~}}
```

### 5.5. Фильтрация системных колонок вручную

Если нужен контроль тоньше, чем `editable_columns`:

```scriban
{{~ for column in columns ~}}
{{~ if column.name != "id" && column.name != "created_at" && column.name != "updated_at" && column.name != "created_by" && column.name != "updated_by" ~}}
  ...
{{~ end ~}}
{{~ end ~}}
```

### 5.6. Nullable types

```scriban
{{~ if column.IsNullable && !column.IsPrimaryKey && column.CSharpType != "string" ~}}
  public {{ column.CSharpType }}? {{ column.Name }} { get; set; }
{{~ else ~}}
  public {{ column.CSharpType }} {{ column.Name }} { get; set; }
{{~ end ~}}
```

### 5.7. Генерация SQL в шаблонах

INSERT с перечислением колонок через `for.last`:

```scriban
INSERT INTO {{ table_name }}(
  {{~ for column in columns ~}}
  {{~ if column.Name != "id" ~}}
    {{ column.Name }}{{~ if !for.last ~}}, {{~ end ~}}
  {{~ end ~}}
  {{~ end ~}}
)
VALUES (
  {{~ for column in columns ~}}
  {{~ if column.Name != "id" ~}}
    @{{ column.Name }}{{~ if !for.last ~}}, {{~ end ~}}
  {{~ end ~}}
  {{~ end ~}}
)
```

### 5.8. Генерация методов для каждого FK

```scriban
{{~ for fk in foreign_keys ~}}
  public async Task<List<{{ entity_name }}>> GetBy{{ fk.column_name | to_pascal_case | string.replace "_id" "" }}({{ fk.csharp_type }} {{ fk.column_name }})
  {
    var sql = "SELECT * FROM {{ table_name }} WHERE {{ fk.column_name }} = @{{ fk.column_name }}";
    ...
  }
{{~ end ~}}
```

### 5.9. Virtual FK usage

Виртуальные FK включены по умолчанию (отключение: `--no-virtual-fks`). Структура идентична `foreign_keys`:

```scriban
{{~ for vfk in virtual_foreign_keys ~}}
  // Виртуальная связь: {{ vfk.column_name }} → {{ vfk.references_table }}.{{ vfk.references_column }}
{{~ end ~}}
```

Для обратного поиска (virtual master-detail) через `virtual_all_tables`:

```scriban
{{~
  virtual_child_tables = []
  for t in virtual_all_tables
    if t.table_name != table_name
      for fk in t.foreign_keys
        if fk.references_table == table_name
          virtual_child_tables = virtual_child_tables | array.add t
          break
        end
      end
    end
  end
~}}
```

### 5.10. Self-referencing FK detection

Определение, является ли FK ссылкой на parent-форму (для вложенных CRUD):

```scriban
{{~ for fk in foreign_keys ~}}
{{~ if fk.column_name == (table_name | to_snake_case) + "_id" ~}}
  // Это self-reference или parent FK
{{~ else ~}}
  // Это FK-справочник, нужен LookUp
{{~ end ~}}
{{~ end ~}}
```

---

## 6. Алгоритм создания нового preset-а

### Шаг 1. Анализ проекта-образца

Изучи архитектуру проекта, для которого создаются шаблоны:

1. Определи слои/layers (entity, repository, service/usecase, controller, DTO, UI views)
2. Найди файлы, которые повторяются для каждой сущности
3. Выяви паттерны именования (PascalCase, camelCase, snake_case)
4. Определи используемые фреймворки и библиотеки

### Шаг 2. Выбор образцовых файлов

Для каждого типа повторяющегося файла выбери один конкретный пример. Бери сущность средней сложности -- с FK, nullable полями, но без уникальных особенностей.

### Шаг 3. Проектирование структуры каталогов

Создай дерево каталогов с `$table$` плейсхолдерами. Структура должна отражать целевую архитектуру проекта:

```
templates/<preset-name>/
└── $table$/
    ├── <layer1>/<files>.sbn
    ├── <layer2>/<files>.sbn
    └── ...
```

### Шаг 4. Преобразование кода в шаблоны

Для каждого файла-образца:

1. **Заменить имя сущности** на `{{ entity_name }}` (PascalCase) или `{{ entity_name | to_camel_case }}` (camelCase)
2. **Заменить имя таблицы** на `{{ table_name }}`
3. **Заменить перечисление полей** на цикл:
   - Все поля → `{{~ for col in columns ~}}`
   - Только редактируемые → `{{~ for col in editable_columns ~}}`
4. **Добавить type-mapping** для типо-зависимой логики (UI компоненты, валидация, инициализация)
5. **Обработать FK** — условная логика для `is_foreign_key`
6. **Обработать nullable** — условная логика для `is_nullable`
7. **Обработать PK** — исключить из INSERT, использовать в WHERE
8. **Добавить master-detail** если нужно (через `all_tables`)

### Шаг 5. Проверка

Мысленно прогони шаблон на 3 разных таблицах:
- Простая таблица (3-4 поля, без FK)
- Таблица с FK (2-3 внешних ключа)
- Таблица с nullable полями и разными типами

Убедись, что:
- Нет хардкода имён сущностей или таблиц
- Разделители (запятые) корректны с `for.last`
- Whitespace control (`~`) не ломает форматирование
- Системные колонки корректно фильтруются
- Nullable типы обрабатываются

---

## 7. Правила качества

### Обязательно

- Использовать `editable_columns` для форм ввода и валидации
- Использовать `columns` для entity-классов, SQL-запросов, полного маппинга
- Проверять `is_nullable` при генерации типов (`Type?`) и валидации
- Проверять `is_foreign_key` для LookUp/Select компонентов
- Использовать `for.last` для разделителей между элементами
- Применять `~` в управляющих конструкциях для чистого вывода
- Всё через переменные: никакого хардкода имён таблиц/сущностей

### Запрещено

- Хардкодить имена таблиц или сущностей в шаблонах
- Предполагать наличие FK или конкретных колонок -- всегда проверять через циклы/условия
- Использовать `columns` вместо `editable_columns` для пользовательских форм
- Забывать обработку `null` для `primary_key` (может быть `null`)
- Игнорировать `is_nullable` при генерации типов

---

## 8. Пример: минимальный preset

```
templates/minimal/
└── $table$/
    ├── $table$.cs.sbn              # Entity class
    ├── I$table$Repository.cs.sbn   # Repository interface
    └── $table$Repository.cs.sbn    # Repository implementation
```

**`$table$.cs.sbn`:**

```scriban
namespace Domain.Entities
{
    public class {{ entity_name }}
    {
{{~ for column in columns ~}}
        {{~ if column.IsNullable && !column.IsPrimaryKey && column.CSharpType != "string" ~}}
        public {{ column.CSharpType }}? {{ column.Name }} { get; set; }
        {{~ else ~}}
        public {{ column.CSharpType }} {{ column.Name }} { get; set; }
        {{~ end ~}}
{{~ end ~}}
    }
}
```

**`I$table$Repository.cs.sbn`:**

```scriban
using Domain.Entities;

namespace Application.Repositories
{
    public interface I{{ entity_name }}Repository
    {
        Task<List<{{ entity_name }}>> GetAll();
        Task<{{ entity_name }}> GetOneByID(int id);
        Task<int> Add({{ entity_name }} entity);
        Task Update({{ entity_name }} entity);
        Task Delete(int id);
{{~ for fk in foreign_keys ~}}
        Task<List<{{ entity_name }}>> GetBy{{ fk.column_name | to_pascal_case | string.replace "_id" "" }}({{ fk.csharp_type }} {{ fk.column_name }});
{{~ end ~}}
    }
}
```
