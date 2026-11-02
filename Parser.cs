using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace SQLFileGenerator
{
    /// <summary>
    /// Класс для анализа SQL-скриптов и преобразования их в структуры данных.
    /// Позволяет извлекать информацию о таблицах, столбцах, первичных и внешних ключах.
    /// </summary>
    public class SqlParser
    {
        /// <summary>Лимит времени одного матча <see cref="TableRegex"/> (защита от DoS на патологическом входе).</summary>
        private static readonly TimeSpan CreateTableMatchTimeout = TimeSpan.FromSeconds(5);

        /// <summary>
        /// CREATE TABLE блоки. Имя таблицы допускает quoted-идентификаторы и schema-qualified формы:
        /// `users`, `public.users`, `"User"`, `public."User"`, `"schema"."table"`.
        /// Q-45 review: обычный backtracking-движок (NonBacktracking заметно дороже на реальных схемах),
        /// но с matchTimeout — вход без `);` (ленивое `.+?` до конца текста на каждый CREATE) иначе даёт
        /// квадратичный перебор; таймаут превращается в понятную ошибку разбора.
        /// </summary>
        private static readonly Regex TableRegex = new(@"CREATE\s+TABLE\s+([\w.""]+)\s*\((.+?)\);",
            RegexOptions.IgnoreCase | RegexOptions.Singleline, CreateTableMatchTimeout);

        /// <summary>
        /// Начало оператора ALTER TABLE (Q-45/Q-49): `ALTER TABLE` после `;` или в начале строки.
        /// Позиции стартов собираются одним проходом; тело каждого ALTER ограничено следующим стартом
        /// (см. ProcessAlterTableForeignKeys).
        /// </summary>
        private static readonly Regex AlterStatementStartRegex = new(@"[;\n]\s*ALTER\s+TABLE\s",
            RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);

        /// <summary>
        /// Оператор ALTER TABLE целиком (Q-43/Q-45/Q-49). Применяется к региону [старт, следующий старт).
        /// - Начало оператора — `ALTER TABLE` после `;` или в начале строки (а не где угодно: иначе матч мог
        ///   начаться внутри строкового литерала, напр. `EXECUTE 'ALTER TABLE …'`, и с инвертированной чётностью
        ///   кавычек проглотить следующий FK-ALTER). Начало текста покрывается sentinel-`;`, который
        ///   ProcessAlterTableForeignKeys ставит перед скриптом: вариант с `\A` под NonBacktracking теряет
        ///   захваты, когда матч доходит до конца текста с завершающим переводом строки (проверено на .NET 9/10).
        /// - `ALTER TABLE [IF EXISTS] [ONLY] &lt;таблица&gt;` (имя допускает кавычки и схему).
        /// - Тело — всё до первой `;`, не входящей в строковый литерал '…' (с экранированием '') или в
        ///   quoted-идентификатор "…", но не дальше следующего старта; без `;` перед следующим стартом/концом
        ///   текста оператор считается завершённым там.
        /// - Литералы, которых тело не понимает, сбивают чётность кавычек: E-строки с `\'` (`E'don\'t'`),
        ///   dollar-quoting с апострофом (`$$it's$$`), `'--'` (глобальный strip `--` обрезает его до одиночной `'`
        ///   вместе с остатком строки). Тело тогда обрывается перед незакрытой кавычкой — оператор отбраковывается
        ///   целиком; соседние ALTER не теряются, т.к. регион ограничен следующим стартом.
        /// Принятые ограничения (Q-49):
        /// - ALTER TABLE в начале строки внутри `DO $$ … $$` (или многострочного литерала) распознаётся как
        ///   оператор — как до Q-45 (109bf45);
        /// - FK-клаузы самого ALTER, содержащего `'--'` (или иной непонятый литерал), теряются — strip
        ///   комментариев без учёта кавычек вынесен в OT-2.
        /// FK-клаузы из тела разбирает ProcessAlterTableForeignKeys — их может быть несколько через запятую.
        /// NonBacktracking: линейное время; поэтому без lookaround.
        /// </summary>
        private static readonly Regex AlterTableStatementRegex = new(
            @"[;\n]\s*ALTER\s+TABLE\s+(?:IF\s+EXISTS\s+)?(?:ONLY\s+)?([\w.""]+)\s+((?:'(?:[^']|'')*'|""[^""]*""|[^;'""])*)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking);

        /// <summary>ALTER TABLE ADD [CONSTRAINT ...] PRIMARY KEY (cols).</summary>
        private static readonly Regex AlterTablePkRegex = new(
            @"ALTER\s+TABLE\s+([\w.""]+)\s+ADD\s+(?:CONSTRAINT\s+[\w.""]+\s+)?PRIMARY\s+KEY\s*\(([^)]+)\);",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.NonBacktracking);

        /// <summary>
        /// Анализирует SQL-скрипт создания таблиц PostgreSQL и преобразует его в список объектов TableSchema.
        /// Извлекает имена таблиц, информацию о столбцах, типах данных, первичных и внешних ключах.
        /// </summary>
        /// <param name="sqlScript">SQL-скрипт с командами CREATE TABLE для PostgreSQL</param>
        /// <returns>Список объектов TableSchema, представляющих структуру таблиц базы данных</returns>
        public static List<TableSchema> ParsePostgresCreateTableScript(string sqlScript)
            => ParsePostgresCreateTableScript(sqlScript, out _);

        /// <summary>
        /// Перегрузка с диагностикой: возвращает предупреждения о тихо пропущенных CREATE TABLE
        /// (D-5: regex-парсер мог не распознать таблицу — напр. необычное тело — и потерять её без ошибки).
        /// </summary>
        public static List<TableSchema> ParsePostgresCreateTableScript(string sqlScript, out List<string> warnings)
        {
            warnings = new List<string>();
            var tables = new List<TableSchema>();

            // Strip SQL comments before regex matching:
            // - line comments `-- ...` склеиваются с соседней колонкой при normalizeWhitespace и ломают парсинг
            // - block comments `/* ... */` мешают аналогично; убираем оба варианта
            sqlScript = Regex.Replace(sqlScript, @"/\*.*?\*/", "", RegexOptions.Singleline);
            sqlScript = Regex.Replace(sqlScript, @"--[^\r\n]*", "");

            var tableDict = new Dictionary<string, TableSchema>(StringComparer.OrdinalIgnoreCase);

            try
            {
                ParseCreateTables(sqlScript, tables, tableDict);
            }
            catch (RegexMatchTimeoutException ex)
            {
                throw new InvalidOperationException(
                    $"Разбор CREATE TABLE прерван: превышен лимит времени {CreateTableMatchTimeout.TotalSeconds:F0} с " +
                    "(вероятно, CREATE TABLE без закрывающей `);`). Проверьте синтаксис схемы.", ex);
            }

            // Обрабатываем ALTER TABLE для FK
            ProcessAlterTableForeignKeys(sqlScript, tableDict);

            // Обрабатываем ALTER TABLE для PRIMARY KEY
            ProcessAlterTablePrimaryKeys(sqlScript, tableDict);

            // D-5: сверяем число операторов CREATE TABLE с числом распарсенных таблиц. Если меньше —
            // часть таблиц молча пропущена (вероятно нестандартное тело/синтаксис) → предупреждаем,
            // чтобы success:true не создавал ложного впечатления полного разбора.
            var createTableStatements = Regex.Matches(sqlScript, @"CREATE\s+TABLE", RegexOptions.IgnoreCase).Count;
            if (createTableStatements > tables.Count)
            {
                var warning = $"Распознано {tables.Count} из {createTableStatements} операторов CREATE TABLE; " +
                              $"{createTableStatements - tables.Count} пропущено (возможен неподдерживаемый синтаксис тела таблицы). " +
                              "Проверьте схему — часть таблиц могла быть потеряна.";
                warnings.Add(warning);
                Console.WriteLine($"WARNING: {warning}");
            }

            return tables;
        }

        private static void ParseCreateTables(string sqlScript, List<TableSchema> tables, Dictionary<string, TableSchema> tableDict)
        {
            foreach (Match match in TableRegex.Matches(sqlScript))
            {
                var tableName = StripQuotes(match.Groups[1].Value);
                var columnsDefinition = match.Groups[2].Value;

                Console.WriteLine($"Parsing table: {tableName}"); // Debug

                var tableSchema = new TableSchema
                {
                    TableName = tableName,
                    EntityName = ToPascalCase(tableName)
                };

                // Парсим столбцы более надежным способом
                ParseColumns(columnsDefinition, tableSchema);

                tables.Add(tableSchema);
                tableDict[tableName] = tableSchema;

                Console.WriteLine($"Parsed {tableSchema.Columns.Count} columns for {tableName}"); // Debug
            }
        }

        private static void ParseColumns(string columnsDefinition, TableSchema tableSchema)
        {
            // Нормализуем текст - убираем лишние пробелы и переносы
            var normalizedText = Regex.Replace(columnsDefinition, @"\s+", " ").Trim();

            // Разбиваем по запятым, учитывая скобки
            var columnParts = SplitColumnsDefinition(normalizedText);

            // Имена колонок из table-level `PRIMARY KEY (...)` (в т.ч. `CONSTRAINT <n> PRIMARY KEY (...)`).
            // Проставляются флагом IsPrimaryKey вторым проходом, т.к. PK-строка может идти после колонок.
            var primaryKeyColumns = new List<string>();

            foreach (var columnPart in columnParts)
            {
                var trimmedPart = columnPart.Trim();

                // Пропускаем table-level constraints (PRIMARY KEY / UNIQUE / FOREIGN KEY / CHECK /
                // EXCLUDE / CONSTRAINT) — это не колонки. Иначе `PRIMARY KEY (id)` превращается в
                // фантомную колонку `PRIMARY` типа `KEY`, а сам факт PK теряется.
                if (IsTableLevelConstraint(trimmedPart, out var pkFromConstraint))
                {
                    if (pkFromConstraint != null)
                        primaryKeyColumns.AddRange(pkFromConstraint);
                    continue;
                }

                var (column, foreignKey) = ParseSingleColumn(trimmedPart);
                if (column != null)
                {
                    tableSchema.Columns.Add(column);
                    if (foreignKey != null)
                        tableSchema.ForeignKeys.Add(foreignKey);
                    Console.WriteLine($"  Parsed column: {column.Name} ({column.CSharpType})"); // Debug
                }
            }

            // Второй проход: проставляем PRIMARY KEY по table-level определению (поддержка compound PK)
            ApplyPrimaryKeyColumns(tableSchema, primaryKeyColumns);
        }

        /// <summary>
        /// Определяет, является ли часть определения таблицы table-level constraint
        /// (а не колонкой). Если это PRIMARY KEY-ограничение, возвращает список его колонок.
        /// </summary>
        private static bool IsTableLevelConstraint(string part, out List<string>? primaryKeyColumns)
        {
            primaryKeyColumns = null;
            var upper = part.ToUpperInvariant();

            var isConstraint =
                upper.StartsWith("PRIMARY KEY") ||
                upper.StartsWith("UNIQUE") ||
                upper.StartsWith("FOREIGN KEY") ||
                upper.StartsWith("CHECK") ||
                upper.StartsWith("EXCLUDE") ||
                upper.StartsWith("CONSTRAINT");

            if (!isConstraint)
                return false;

            // Извлекаем колонки PRIMARY KEY (в т.ч. из `CONSTRAINT <name> PRIMARY KEY (...)`)
            var pkMatch = Regex.Match(part, @"PRIMARY\s+KEY\s*\(([^)]+)\)", RegexOptions.IgnoreCase);
            if (pkMatch.Success)
                primaryKeyColumns = ParseColumnNameList(pkMatch.Groups[1].Value);

            return true;
        }

        /// <summary>
        /// Проставляет IsPrimaryKey = true колонкам, перечисленным в table-level PRIMARY KEY.
        /// </summary>
        private static void ApplyPrimaryKeyColumns(TableSchema tableSchema, List<string> primaryKeyColumns)
        {
            if (primaryKeyColumns.Count == 0)
                return;

            foreach (var column in tableSchema.Columns)
            {
                if (primaryKeyColumns.Any(pk => pk.Equals(column.Name, StringComparison.OrdinalIgnoreCase)))
                    column.IsPrimaryKey = true;
            }
        }

        /// <summary>
        /// Разбирает список имён колонок из скобок constraint'а (`col1, "Col2", col3`),
        /// снимая кавычки и пробелы.
        /// </summary>
        private static List<string> ParseColumnNameList(string columnList)
        {
            return columnList
                .Split(',')
                .Select(c => c.Trim().Trim('"').Trim())
                .Where(c => c.Length > 0)
                .ToList();
        }

        private static List<string> SplitColumnsDefinition(string definition)
        {
            var parts = new List<string>();
            var currentPart = new StringBuilder();
            var parenthesesLevel = 0;
            var inQuotes = false;
            var quoteChar = '\0';

            for (int i = 0; i < definition.Length; i++)
            {
                var ch = definition[i];

                if ((ch == '\'' || ch == '"') && !inQuotes)
                {
                    inQuotes = true;
                    quoteChar = ch;
                }
                else if (ch == quoteChar && inQuotes)
                {
                    inQuotes = false;
                    quoteChar = '\0';
                }
                else if (!inQuotes)
                {
                    if (ch == '(') parenthesesLevel++;
                    else if (ch == ')') parenthesesLevel--;
                    else if (ch == ',' && parenthesesLevel == 0)
                    {
                        parts.Add(currentPart.ToString().Trim());
                        currentPart.Clear();
                        continue;
                    }
                }

                currentPart.Append(ch);
            }

            if (currentPart.Length > 0)
            {
                parts.Add(currentPart.ToString().Trim());
            }

            return parts;
        }

        private static (ColumnSchema? Column, ForeignKeyInfo? ForeignKey) ParseSingleColumn(string columnDefinition)
        {
            // Удаляем лишние пробелы
            var parts = Regex.Split(columnDefinition.Trim(), @"\s+");

            if (parts.Length < 2) return (null, null);

            var columnName = parts[0].Trim('"');
            var dataType = parts[1];

            // Склеиваем multi-word типы PostgreSQL: `timestamp with time zone`, `double precision`,
            // `character varying` и т.п. Иначе тип определяется только по первому слову и
            // `timestamp with time zone` ошибочно маппится в `DateTime` вместо `DateTimeOffset`.
            if (parts.Length >= 3)
            {
                var twoWord = (parts[1] + " " + parts[2]).ToLowerInvariant();
                var twoWordKnown = new HashSet<string>
                {
                    "double precision",
                    "character varying",
                    "bit varying",
                    "time without",
                    "time with",
                    "timestamp without",
                    "timestamp with"
                };
                if (twoWordKnown.Contains(twoWord))
                {
                    if (parts.Length >= 5 &&
                        (parts[2].Equals("without", StringComparison.OrdinalIgnoreCase) ||
                         parts[2].Equals("with", StringComparison.OrdinalIgnoreCase)) &&
                        parts[3].Equals("time", StringComparison.OrdinalIgnoreCase) &&
                        parts[4].Equals("zone", StringComparison.OrdinalIgnoreCase))
                    {
                        dataType = parts[1] + " " + parts[2] + " " + parts[3] + " " + parts[4];
                    }
                    else
                    {
                        dataType = parts[1] + " " + parts[2];
                    }
                }
            }

            // Проверяем атрибуты
            var upperDefinition = columnDefinition.ToUpper();
            var isNullable = !upperDefinition.Contains("NOT NULL");
            var isPrimaryKey = upperDefinition.Contains("PRIMARY KEY");

            // Обрабатываем REFERENCES (целевая таблица/колонка допускают кавычки)
            var referencesMatch = Regex.Match(columnDefinition, @"REFERENCES\s+([\w.""]+)(?:\s*\(\s*""?(\w+)""?\s*\))?", RegexOptions.IgnoreCase);
            var isForeignKey = referencesMatch.Success;

            var csharpType = MapPostgresToCSharpType(dataType);

            var sqlType = (dataType.Contains('(') ? dataType[..dataType.IndexOf('(')] : dataType).Trim().ToLowerInvariant();
            var column = new ColumnSchema
            {
                Name = columnName,
                CSharpType = csharpType,
                SqlType = sqlType,
                IsPrimaryKey = isPrimaryKey,
                IsForeignKey = isForeignKey,
                IsNullable = isNullable
            };

            ForeignKeyInfo? foreignKey = null;
            if (isForeignKey)
            {
                var referencedTable = StripQuotes(referencesMatch.Groups[1].Value);
                var referencedColumn = referencesMatch.Groups[2].Success ? referencesMatch.Groups[2].Value : "id";
                foreignKey = new ForeignKeyInfo
                {
                    ColumnName = columnName,
                    CSharpType = csharpType,
                    ReferencesTable = referencedTable,
                    ReferencesColumn = referencedColumn
                };
            }

            return (column, foreignKey);
        }

        /// <summary>
        /// Одна FK-клауза тела ALTER TABLE (после нормализации пробелов):
        /// `ADD [CONSTRAINT name] FOREIGN KEY (col) REFERENCES table[(col)] [ON DELETE …/ON UPDATE …/…]`.
        /// Композитные FK (`(a, b)`) не распознаются — как и раньше.
        /// </summary>
        private static readonly Regex AlterFkClauseRegex = new(
            @"^ADD\s+(?:CONSTRAINT\s+([\w.""]+)\s+)?FOREIGN\s+KEY\s*\(\s*""?(\w+)""?\s*\)\s*REFERENCES\s+([\w.""]+)(?:\s*\(\s*""?(\w+)""?\s*\))?(?:\s.*)?$",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        /// <summary>
        /// Обрабатывает FK из `ALTER TABLE`. Q-43: один оператор может содержать несколько клауз через
        /// запятую (`ADD CONSTRAINT fk_a FOREIGN KEY …, ADD CONSTRAINT fk_b FOREIGN KEY …;`) — тело
        /// делится по запятым верхнего уровня, каждая FK-клауза даёт свой FK; не-FK клаузы
        /// (`UNIQUE`/`CHECK`/…) пропускаются.
        /// </summary>
        private static void ProcessAlterTableForeignKeys(string sqlScript, Dictionary<string, TableSchema> tableDict)
        {
            // Sentinel-`;` — якорь начала оператора для ALTER в самом начале текста (см. AlterTableStatementRegex).
            var text = ";" + sqlScript;
            // Q-49: старты собираются одним проходом; тело каждого ALTER ограничено следующим стартом, поэтому
            // сбитая чётность кавычек не «перешагивает» в соседние операторы, а суммарная работа линейна.
            var starts = AlterStatementStartRegex.Matches(text).Select(m => m.Index).ToList();
            for (var i = 0; i < starts.Count; i++)
            {
                var start = starts[i];
                var limit = i + 1 < starts.Count ? starts[i + 1] : text.Length;
                var alterMatch = AlterTableStatementRegex.Match(text, start, limit - start);
                if (!alterMatch.Success || alterMatch.Index != start)
                    continue;

                // Тело должно закончиться на `;` или на границе региона (следующий старт / конец текста) —
                // эквивалент хвоста `(?:;|\z)` без поглощения `;`. Иначе оно оборвалось перед незакрытой
                // кавычкой (сбитая чётность) — оператор отбраковываем.
                var end = alterMatch.Index + alterMatch.Length;
                if (end < limit && text[end] != ';')
                    continue;

                var tableName = StripQuotes(alterMatch.Groups[1].Value);
                if (!tableDict.TryGetValue(tableName, out var tableSchema))
                    continue;

                var body = Regex.Replace(alterMatch.Groups[2].Value, @"\s+", " ").Trim();
                foreach (var clause in SplitColumnsDefinition(body))
                {
                    var clauseMatch = AlterFkClauseRegex.Match(clause);
                    if (clauseMatch.Success)
                        AddAlterTableForeignKey(tableSchema, clauseMatch);
                }
            }
        }

        private static void AddAlterTableForeignKey(TableSchema tableSchema, Match clauseMatch)
        {
            var constraintName = clauseMatch.Groups[1].Success ? StripQuotes(clauseMatch.Groups[1].Value) : null;
            var columnName = clauseMatch.Groups[2].Value;
            var referencedTable = StripQuotes(clauseMatch.Groups[3].Value);
            var referencedColumn = clauseMatch.Groups[4].Success ? clauseMatch.Groups[4].Value : "id";

            var column = tableSchema.Columns.FirstOrDefault(c =>
                c.Name.Equals(columnName, StringComparison.OrdinalIgnoreCase));
            if (column == null)
                return;

            column.IsForeignKey = true;

            var existingFk = tableSchema.ForeignKeys.FirstOrDefault(fk =>
                fk.ColumnName.Equals(columnName, StringComparison.OrdinalIgnoreCase));
            if (existingFk != null)
                return;

            tableSchema.ForeignKeys.Add(new ForeignKeyInfo
            {
                ColumnName = columnName,
                CSharpType = column.CSharpType,
                ReferencesTable = referencedTable,
                ReferencesColumn = referencedColumn,
                ConstraintName = constraintName
            });
        }

        /// <summary>
        /// Обрабатывает `ALTER TABLE ... ADD [CONSTRAINT ...] PRIMARY KEY (cols)` —
        /// проставляет IsPrimaryKey колонкам целевой таблицы (поддержка compound PK).
        /// </summary>
        private static void ProcessAlterTablePrimaryKeys(string sqlScript, Dictionary<string, TableSchema> tableDict)
        {
            foreach (Match alterMatch in AlterTablePkRegex.Matches(sqlScript))
            {
                var tableName = StripQuotes(alterMatch.Groups[1].Value);
                var pkColumns = ParseColumnNameList(alterMatch.Groups[2].Value);

                if (tableDict.TryGetValue(tableName, out var tableSchema))
                    ApplyPrimaryKeyColumns(tableSchema, pkColumns);
            }
        }

        /// <summary>
        /// Снимает двойные кавычки с идентификатора (`"User"` → `User`, `public."User"` → `public.User`).
        /// </summary>
        private static string StripQuotes(string identifier)
        {
            return string.IsNullOrEmpty(identifier) ? identifier : identifier.Replace("\"", "");
        }

        /// <summary>
        /// Преобразует тип данных PostgreSQL в соответствующий тип C#.
        /// </summary>
        /// <param name="postgresType">Тип данных PostgreSQL (например, integer, text, timestamp)</param>
        /// <returns>Строка, представляющая соответствующий тип C#</returns>
        private static string MapPostgresToCSharpType(string postgresType)
        {
            // Strip size/precision parameters: varchar(255) → varchar, numeric(10,2) → numeric
            var baseType = postgresType.Contains('(')
                ? postgresType[..postgresType.IndexOf('(')].Trim()
                : postgresType;

            return baseType.ToLower() switch
            {
                "integer" or "int" or "int4" => "int",
                "serial" => "int",
                "bigint" or "int8" => "long",
                "bigserial" => "long",
                "smallint" or "int2" => "short",
                "smallserial" => "short",
                "text" => "string",
                "varchar" or "character varying" or "char" or "character" => "string",
                "boolean" or "bool" => "bool",
                "timestamp" or "timestamp without time zone" => "DateTime",
                "timestamp with time zone" or "timestamptz" => "DateTimeOffset",
                "date" => "DateTime",
                "time" or "time without time zone" => "TimeSpan",
                "real" or "float4" => "float",
                "double precision" or "float8" => "double",
                "numeric" or "decimal" or "money" => "decimal",
                "uuid" => "Guid",
                "bytea" => "byte[]",
                "json" or "jsonb" => "string",
                _ => "object" // Default type for unmapped types
            };
        }

        /// <summary>
        /// Имя сущности из имени таблицы: отрезает schema-префикс и делегирует в
        /// StringExtensions.ToPascalCase — та же реализация, что у фильтра to_pascal_case (Q-33).
        /// Например: "user_profile" -> "UserProfile", "org.ref_legal_form" -> "RefLegalForm", "DocTemplate" -> "DocTemplate"
        /// </summary>
        /// <param name="input">Имя таблицы (возможно schema-qualified)</param>
        /// <returns>Строка в формате PascalCase</returns>
        private static string ToPascalCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Strip schema prefix if present (e.g., "org.ref_legal_form" -> "ref_legal_form")
            var dotIndex = input.LastIndexOf('.');
            if (dotIndex >= 0 && dotIndex < input.Length - 1)
                input = input.Substring(dotIndex + 1);

            return StringExtensions.ToPascalCase(input);
        }
    }
}