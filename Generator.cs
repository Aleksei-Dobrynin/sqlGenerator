using Scriban.Runtime;
using Scriban;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SQLFileGenerator
{
    // Создаем отдельный статический класс для методов расширения
    public static class StringExtensions
    {
        /// <summary>
        /// Преобразует строку в PascalCase.
        /// Например: "user profile data" -> "UserProfileData"
        /// </summary>
        public static string ToPascalCase(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // Разбиваем строку по пробелам, дефисам и подчёркиваниям
            var words = input.Split(new char[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder();

            foreach (var word in words)
            {
                if (word.Length > 0)
                {
                    // Первую букву делаем заглавной. Хвост — в нижний регистр только у слов
                    // целиком в верхнем регистре (USER -> User); mixed-case (DocTemplate) сохраняем (Q-3)
                    sb.Append(char.ToUpper(word[0]));
                    if (word.Length > 1)
                    {
                        var tail = word.Substring(1);
                        sb.Append(word.Any(char.IsLower) ? tail : tail.ToLower());
                    }
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Преобразует строку в camelCase.
        /// Например: "user profile data" -> "userProfileData"
        /// </summary>
        public static string ToCamelCase(this string input)
        {
            // Сначала получаем строку в PascalCase
            var pascal = input.ToPascalCase();
            if (string.IsNullOrEmpty(pascal))
                return pascal;

            // Q-34: нижний регистр ведущей буквы/аббревиатуры — ровно как System.Text.Json
            // (JsonNamingPolicy.CamelCase, FixCasing): HTTPServer -> httpServer, UserID -> userID.
            // Так JSON-ключ C#-свойства совпадает с TS-полем фронта.
            return System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(pascal);
        }

        /// <summary>
        /// Преобразует строку в snake_case.
        /// Например: "User Profile Data" -> "user_profile_data"
        /// </summary>
        public static string ToSnakeCase(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // Разбиваем строку по пробелам, дефисам и подчёркиваниям, приводим каждое слово к нижнему регистру
            var words = input.Split(new char[] { ' ', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries)
                             .Select(w => w.ToLower());
            return string.Join("_", words);
        }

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

        /// <summary>
        /// Удаляет суффикс "_id" из строки
        /// Например: "user_id" -> "user", "type_id" -> "type"
        /// </summary>
        public static string RemoveIdSuffix(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            if (input.EndsWith("_id", StringComparison.OrdinalIgnoreCase))
            {
                return input.Substring(0, input.Length - 3);
            }

            return input;
        }

        /// <summary>
        /// Квотирует SQL-идентификатор PostgreSQL для безопасной вставки в C# verbatim-строку (@"...").
        /// Оборачивает имя в двойные кавычки и удваивает их, т.к. внутри verbatim-литерала каждый `"`
        /// обязан быть записан как `""`. Пример: "user" -> ""user"" (в выводе), что в рантайме даёт "user".
        /// Уже стрипнутые имена не содержат кавычек; внутренние `"` (на всякий случай) экранируются.
        /// </summary>
        public static string QuoteIdent(this string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            // Внутренний `"` -> `""` (SQL-экранирование), затем ещё удвоение под verbatim-литерал.
            var sqlEscaped = input.Replace("\"", "\"\"");
            return "\"\"" + sqlEscaped + "\"\"";
        }
    }

    /// <summary>
    /// Класс для генерации файлов на основе шаблонов Scriban.
    /// Позволяет создавать множество файлов для каждой таблицы из базы данных,
    /// заменяя плейсхолдеры в шаблонах значениями из объектов TableSchema.
    /// </summary>
    public class FileGenerator
    {
        /// <summary>
        /// Генерирует файлы для каждой таблицы базы данных на основе шаблонов.
        /// </summary>
        /// <param name="tables">Список таблиц, для которых будут сгенерированы файлы</param>
        /// <param name="templatesDir">Путь к директории с шаблонами</param>
        /// <param name="resultDir">Путь к директории для сохранения результатов</param>
        public static void GenerateOtherFiles(List<TableSchema> tables, string templatesDir, string resultDir, bool includeVirtualFks = true)
        {
            // Данные всех таблиц одинаковы для каждой таблицы прогона: строим их один раз, а не заново на таблицу
            var (allTablesData, virtualAllTablesData) = CreateAllTablesData(tables, includeVirtualFks);
            foreach (var table in tables)
            {
                ProcessTemplatesDirectory(templatesDir, resultDir, table, allTablesData, virtualAllTablesData, includeVirtualFks);
            }

            // D-21/F-3: каркас словарей i18next (label/message/common) из схемы. Идемпотентно —
            // существующие переводы не затираются. Язык по умолчанию "en".
            // Q-13: пресет может отключить каркас ("localeSkeleton": false в preset.json) —
            // тогда фрагменты локалей генерирует сам пресет шаблонами.
            var localeSkeleton = !PresetInfo.TryRead(templatesDir, out var presetInfo) || presetInfo!.LocaleSkeleton;
            if (localeSkeleton)
                LocaleGenerator.GenerateLocales(tables, resultDir);
        }

        /// <summary>
        /// Создаёт контекст рендера Scriban, общий для всех шаблонов движка.
        /// Решение Q-22b: числовые лимиты Scriban 7.x (LimitToString = 1 048 576, OutputLimit = null →
        /// LimitToString, ObjectRecursionLimit = 20) оставлены по умолчанию, но их превышение должно быть
        /// ЯВНОЙ ошибкой рендера (ScriptRuntimeException), а не тихой обрезкой с "..." (дефолт 7.x —
        /// ScriptLimitBehavior.Truncate): обрезанный сгенерированный код недопустим.
        /// </summary>
        public static TemplateContext CreateTemplateContext()
        {
            return new TemplateContext
            {
                OnOutputLimit = ScriptLimitBehavior.Throw,
                OnStringLimit = ScriptLimitBehavior.Throw,
                // Q-41: шаблоны обходят all_tables и колонки; дефолтные 1000 итераций на рендер (вкл. внутренние array.add/contains) валят ~45 колонок и сотни таблиц; конечный лимит — защита от бесконечного цикла (превышение всегда бросает ScriptRuntimeException).
                LoopLimit = 1_000_000
            };
        }

        /// <summary>
        /// Преобразует тип SQL в соответствующий тип C#.
        /// </summary>
        /// <param name="sqlType">Тип данных SQL</param>
        /// <returns>Строка, представляющая соответствующий тип C#</returns>
        public static string MapType(string sqlType)
        {
            return sqlType switch
            {
                "int" => "int",
                "varchar" => "string",
                "date" => "DateTime",
                _ => "object" // По умолчанию
            };
        }

        /// <summary>
        /// Создает словарь данных для колонки с поддержкой обоих стилей именования
        /// </summary>
        private static Dictionary<string, object> CreateColumnData(ColumnSchema column, bool isSystemColumn = false)
        {
            return new Dictionary<string, object>
            {
                // PascalCase версии для обратной совместимости с существующими шаблонами
                ["Name"] = column.Name,
                ["CSharpType"] = column.CSharpType,
                ["SqlType"] = column.SqlType ?? "",
                ["IsPrimaryKey"] = column.IsPrimaryKey,
                ["IsForeignKey"] = column.IsForeignKey,
                ["IsNullable"] = column.IsNullable,
                ["IsSystem"] = isSystemColumn,

                // snake_case версии для новых шаблонов
                ["name"] = column.Name,
                ["csharp_type"] = column.CSharpType,
                ["sql_type"] = column.SqlType ?? "",
                ["is_primary_key"] = column.IsPrimaryKey,
                ["is_foreign_key"] = column.IsForeignKey,
                ["is_nullable"] = column.IsNullable,
                ["is_system"] = isSystemColumn
            };
        }

        /// <summary>
        /// Создает словарь данных для внешнего ключа с поддержкой обоих стилей именования
        /// </summary>
        private static Dictionary<string, object> CreateForeignKeyData(ForeignKeyInfo fk)
        {
            return new Dictionary<string, object>
            {
                // snake_case версии
                ["column_name"] = fk.ColumnName,
                ["csharp_type"] = fk.CSharpType,
                ["references_table"] = fk.ReferencesTable,
                ["references_column"] = fk.ReferencesColumn,
                ["constraint_name"] = fk.ConstraintName
            };
        }

        /// <summary>
        /// Системные колонки: is_system = true, исключаются из editable_columns.
        /// Один расчёт для columns текущей таблицы и для columns элементов all_tables/virtual_all_tables.
        /// </summary>
        private static readonly HashSet<string> SystemColumns = new() { "id", "created_at", "updated_at", "created_by", "updated_by" };

        private static bool IsSystemColumn(ColumnSchema column) => SystemColumns.Contains(column.Name.ToLower());

        /// <summary>
        /// Создает представление таблицы для all_tables: имена, реальные FK и колонки
        /// (те же данные колонок, что и columns текущей таблицы, включая is_system и sql_type).
        /// </summary>
        private static Dictionary<string, object> CreateTableData(TableSchema table)
        {
            return new Dictionary<string, object>
            {
                ["entity_name"] = table.EntityName,
                ["table_name"] = table.TableName,
                ["foreign_keys"] = table.ForeignKeys.Select(fk => CreateForeignKeyData(fk)).ToArray(),
                ["columns"] = table.Columns.Select(c => CreateColumnData(c, IsSystemColumn(c))).ToArray()
            };
        }

        /// <summary>
        /// Создает представление таблицы для virtual_all_tables с объединёнными real + virtual FK
        /// </summary>
        private static Dictionary<string, object> CreateVirtualTableData(TableSchema table)
        {
            var combinedFks = table.ForeignKeys
                .Concat(table.VirtualForeignKeys)
                .Select(fk => CreateForeignKeyData(fk))
                .ToArray();

            return new Dictionary<string, object>
            {
                ["entity_name"] = table.EntityName,
                ["table_name"] = table.TableName,
                ["foreign_keys"] = combinedFks,
                ["columns"] = table.Columns.Select(c => CreateColumnData(c, IsSystemColumn(c))).ToArray()
            };
        }

        /// <summary>
        /// Строит данные для all_tables и virtual_all_tables (второй массив пуст, если виртуальные FK отключены).
        /// Словари ОБЩИЕ для всех шаблонов и таблиц, которым их передали, — шаблоны не должны их мутировать.
        /// </summary>
        private static (Dictionary<string, object>[] AllTables, Dictionary<string, object>[] VirtualAllTables) CreateAllTablesData(
            List<TableSchema> tables, bool includeVirtualFks)
        {
            return (
                tables.Select(t => CreateTableData(t)).ToArray(),
                includeVirtualFks
                    ? tables.Select(t => CreateVirtualTableData(t)).ToArray()
                    : Array.Empty<Dictionary<string, object>>());
        }

        /// <summary>
        /// Обрабатывает директорию с шаблонами для конкретной таблицы.
        /// Сканирует все файлы в директории, применяет к ним шаблонизацию
        /// и сохраняет результаты в указанную директорию.
        /// Поддерживает плейсхолдер $table$ как в именах файлов, так и в именах директорий.
        /// all_tables/virtual_all_tables строит заново на каждый вызов; для всей схемы — GenerateOtherFiles, он строит их один раз.
        /// </summary>
        /// <param name="templatesDir">Путь к директории с шаблонами</param>
        /// <param name="resultDir">Путь к директории для сохранения результатов</param>
        /// <param name="table">Информация о таблице для шаблонизации</param>
        /// <param name="allTables">Все таблицы схемы для поддержки master-detail шаблонов</param>
        public static void ProcessTemplatesDirectory(string templatesDir, string resultDir, TableSchema table, List<TableSchema> allTables, bool includeVirtualFks = true)
        {
            var (allTablesData, virtualAllTablesData) = CreateAllTablesData(allTables, includeVirtualFks);
            ProcessTemplatesDirectory(templatesDir, resultDir, table, allTablesData, virtualAllTablesData, includeVirtualFks);
        }

        private static void ProcessTemplatesDirectory(string templatesDir, string resultDir, TableSchema table,
            Dictionary<string, object>[] allTablesData, Dictionary<string, object>[] virtualAllTablesData, bool includeVirtualFks)
        {
            // Получаем все файлы (независимо от расширения)
            var templateFiles = Directory.GetFiles(templatesDir, "*", SearchOption.AllDirectories);

            foreach (var templateFile in templateFiles)
            {
                // Относительный путь к файлу (чтобы сохранить структуру директорий)
                var relativePath = templateFile.Substring(templatesDir.Length + 1);

                // Маркер версии пресета (preset.json) — метаданные пресета, не шаблон: в вывод не переносим
                if (Path.GetFileName(relativePath).Equals(PresetInfo.FileName, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Получаем директорию шаблона
                var directory = Path.GetDirectoryName(relativePath);

                // Заменяем плейсхолдер $table$ в пути директории на имя сущности
                if (!string.IsNullOrEmpty(directory))
                {
                    directory = directory.Replace("$table$", table.EntityName);
                }

                // Формируем имя выходного файла
                string fileName = Path.GetFileName(relativePath);

                // Проверяем, является ли файл шаблоном Scriban
                bool isTemplate = fileName.EndsWith(".sbn");

                if (isTemplate)
                {
                    // Удаляем расширение .sbn
                    fileName = fileName.Substring(0, fileName.Length - 4);
                }

                // Заменяем плейсхолдер $table$ на имя сущности в имени файла
                fileName = fileName.Replace("$table$", table.EntityName);

                // Составляем полный путь к результату
                string resultPath = !string.IsNullOrEmpty(directory)
                    ? Path.Combine(resultDir, directory, fileName)
                    : Path.Combine(resultDir, fileName);

                // Создание папки, если ее нет
                var resultDirectory = Path.GetDirectoryName(resultPath);
                if (!string.IsNullOrEmpty(resultDirectory))
                {
                    Directory.CreateDirectory(resultDirectory);
                }

                // Если это не шаблон .sbn, просто копируем файл
                if (!isTemplate)
                {
                    File.Copy(templateFile, resultPath, overwrite: true);
                    Console.WriteLine($"Copied {resultPath}");
                    continue;
                }

                // Читаем содержимое шаблона
                var templateContent = File.ReadAllText(templateFile);
                var template = Template.Parse(templateContent);

                if (template.HasErrors)
                {
                    Console.WriteLine($"Error in template: {templateFile}");
                    Console.WriteLine("Template Errors:");
                    foreach (var message in template.Messages)
                    {
                        Console.WriteLine($"  - {message}");
                    }
                    continue;
                }

                // Формируем данные для шаблона
                var scriptObject = new ScriptObject();
                scriptObject["entity_name"] = table.EntityName;
                scriptObject["table_name"] = table.TableName;

                // Все колонки с поддержкой ОБОИХ стилей именования (is_system — по SystemColumns)
                scriptObject["columns"] = table.Columns.Select(c =>
                    CreateColumnData(c, IsSystemColumn(c))
                ).ToArray();

                // Добавляем отфильтрованные колонки для удобства использования в шаблонах
                scriptObject["editable_columns"] = table.Columns
                    .Where(c => !IsSystemColumn(c))
                    .Select(c => CreateColumnData(c, false))
                    .ToArray();

                // Отладочный вывод
                Console.WriteLine($"Processing: Table {table.EntityName} with {table.Columns.Count} columns");

                // Foreign keys с поддержкой snake_case
                scriptObject["foreign_keys"] = table.ForeignKeys.Select(fk =>
                    CreateForeignKeyData(fk)
                ).ToArray();

                // Primary key с поддержкой ОБОИХ стилей именования
                var primaryKeyColumn = table.Columns.FirstOrDefault(c => c.IsPrimaryKey);
                if (primaryKeyColumn != null)
                {
                    scriptObject["primary_key"] = new Dictionary<string, object>
                    {
                        // PascalCase версии
                        ["Name"] = primaryKeyColumn.Name,
                        ["CSharpType"] = primaryKeyColumn.CSharpType,

                        // snake_case версии
                        ["name"] = primaryKeyColumn.Name,
                        ["csharp_type"] = primaryKeyColumn.CSharpType
                    };
                }
                else
                {
                    scriptObject["primary_key"] = null;
                }

                // *** Добавляем все таблицы для поддержки master-detail паттерна ***
                scriptObject["all_tables"] = allTablesData;

                // Virtual FK переменные — всегда присутствуют (пустые если отключено), чтобы шаблоны не падали
                scriptObject["virtual_foreign_keys"] = includeVirtualFks
                    ? table.VirtualForeignKeys.Select(fk => CreateForeignKeyData(fk)).ToArray()
                    : Array.Empty<Dictionary<string, object>>();

                scriptObject["virtual_all_tables"] = virtualAllTablesData;

                // Импортируем вспомогательные функции
                scriptObject.Import("map_type", new Func<string, string>(MapType));
                scriptObject.Import("to_pascal_case", new Func<string, string>(StringExtensions.ToPascalCase));
                scriptObject.Import("to_camel_case", new Func<string, string>(StringExtensions.ToCamelCase));
                scriptObject.Import("to_snake_case", new Func<string, string>(StringExtensions.ToSnakeCase));
                scriptObject.Import("remove_id_suffix", new Func<string, string>(StringExtensions.RemoveIdSuffix));
                scriptObject.Import("quote_ident", new Func<string, string>(StringExtensions.QuoteIdent));
                scriptObject.Import("to_kebab_case", new Func<string, string>(StringExtensions.ToKebabCase));
                scriptObject.Import("pluralize", new Func<string, string>(StringExtensions.Pluralize));

                var context = CreateTemplateContext();
                context.PushGlobal(scriptObject);

                try
                {
                    // Генерируем код
                    var renderedTemplate = template.Render(context);
                    File.WriteAllText(resultPath, renderedTemplate);
                    Console.WriteLine($"Generated: {resultPath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error rendering template {templateFile}: {ex.Message}");
                }
            }
        }
    }
}