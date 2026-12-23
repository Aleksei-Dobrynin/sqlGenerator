using System.Diagnostics;
using SQLFileGenerator;
using Xunit;
using Xunit.Abstractions;

namespace SqlGenerator.Tests;

/// <summary>
/// Схема 300 таблиц × 30 колонок рендерится без ошибок и обрезки (Q-22b, Q-41). Самые долгие тесты набора: по классу на
/// пресет — xunit ведёт классы параллельно, а тесты одного класса по очереди.
/// </summary>
public abstract class LargeSchemaTests(ITestOutputHelper output)
{
    protected void AssertGeneratesWithoutRenderErrorsOrTruncation(
        string preset, Action<List<TableSchema>, string, string> generate)
    {
        var templatesDir = Path.Combine(ScribanLimitsTests.FindRepoRoot(), "templates", preset);
        var prefix = $"sqlgen-large-{preset}-";
        ScribanLimitsTests.DeleteStaleTempDirs(Path.GetTempPath(), prefix, StaleTempDirAge);
        var resultDir = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
        var tables = BuildLargeSchema(tableCount: 300, columnCount: 30);

        try
        {
            var sw = Stopwatch.StartNew();
            var console = ConsoleCapture.Run(() => generate(tables, templatesDir, resultDir));
            sw.Stop();

            var files = Directory.GetFiles(resultDir, "*", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            output.WriteLine($"{preset}: {files.Length} files, {sw.Elapsed.TotalSeconds:F1}s, max {files.Max(f => new FileInfo(f).Length)} bytes");

            Assert.DoesNotContain("Error rendering template", console);
            Assert.DoesNotContain("Error in template", console);
            // Проверки выше верны и для пустого перехвата: каждый шаблон каждой таблицы обязан сообщить о записанном файле.
            var templates = Directory.GetFiles(templatesDir, "*.sbn", SearchOption.AllDirectories).Length;
            Assert.Equal(tables.Count * templates, console.Split('\n').Count(line => line.StartsWith("Generated: ")));
            var truncated = files.Where(f => File.ReadAllText(f).TrimEnd().EndsWith("...")).ToList();
            Assert.True(truncated.Count == 0, "Обрезанные файлы: " + string.Join(", ", truncated.Take(5)));
        }
        finally
        {
            if (Directory.Exists(resultDir)) Directory.Delete(resultDir, recursive: true);
        }
    }

    // Прогон LargeSchema_300x30 идёт секунды–минуты; каталог старше часа — остаток прерванного прогона.
    private static readonly TimeSpan StaleTempDirAge = TimeSpan.FromHours(1);

    private static List<TableSchema> BuildLargeSchema(int tableCount, int columnCount)
    {
        var types = new[] { "string", "int", "long", "decimal", "bool", "DateTime", "Guid" };
        var tables = new List<TableSchema>();
        for (var t = 0; t < tableCount; t++)
        {
            var table = new TableSchema { TableName = $"table_{t:D3}", EntityName = $"Table{t:D3}" };
            table.Columns.Add(new ColumnSchema { Name = "id", CSharpType = "int", IsPrimaryKey = true });
            if (t > 0)
            {
                table.Columns.Add(new ColumnSchema { Name = $"table_{t - 1:D3}_id", CSharpType = "int", IsForeignKey = true });
                table.ForeignKeys.Add(new ForeignKeyInfo
                {
                    ColumnName = $"table_{t - 1:D3}_id",
                    CSharpType = "int",
                    ReferencesTable = $"table_{t - 1:D3}",
                    ReferencesColumn = "id"
                });
            }
            for (var c = table.Columns.Count; c < columnCount; c++)
            {
                table.Columns.Add(new ColumnSchema
                {
                    Name = $"col_{c:D2}",
                    CSharpType = types[c % types.Length],
                    IsNullable = c % 3 == 0
                });
            }
            tables.Add(table);
        }
        return tables;
    }
}

public class LargeSchemaDefaultPresetTests(ITestOutputHelper output) : LargeSchemaTests(output)
{
    [Fact]
    public void LargeSchema_300x30_GeneratesWithoutRenderErrorsOrTruncation() =>
        AssertGeneratesWithoutRenderErrorsOrTruncation("default",
            (tables, templatesDir, resultDir) => FileGenerator.GenerateOtherFiles(tables, templatesDir, resultDir));
}

public class LargeSchemaCleanArchPresetTests(ITestOutputHelper output) : LargeSchemaTests(output)
{
    /// <summary>
    /// Таблицы рендерятся параллельно тем же ProcessTemplatesDirectory со всеми 300 таблицами в контексте, что вызывает
    /// GenerateOtherFiles в цикле: каждая пишет только в свой каталог, каркас локалей у clean-arch выключен (preset.json).
    /// Сам GenerateOtherFiles на этой схеме проверяет LargeSchemaDefaultPresetTests.
    /// </summary>
    [Fact]
    public void LargeSchema_300x30_GeneratesWithoutRenderErrorsOrTruncation() =>
        AssertGeneratesWithoutRenderErrorsOrTruncation("clean-arch",
            (tables, templatesDir, resultDir) => Parallel.ForEach(tables,
                new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) },
                table => FileGenerator.ProcessTemplatesDirectory(templatesDir, resultDir, table, tables)));
}
