using Scriban;
using Scriban.Runtime;
using Scriban.Syntax;
using SQLFileGenerator;
using Xunit;
using Xunit.Abstractions;

namespace SqlGenerator.Tests;

/// <summary>
/// Q-22b: лимиты Scriban 7.x оставлены по умолчанию, но превышение — явная ошибка рендера,
/// а не тихая обрезка с "...". Большая схема — LargeSchemaTests.
/// </summary>
public class ScribanLimitsTests
{
    private const int DefaultLimit = 1_048_576;
    private readonly ITestOutputHelper _output;

    public ScribanLimitsTests(ITestOutputHelper output) => _output = output;

    private static string Render(TemplateContext context, string templateText, params (string Name, object Value)[] globals)
    {
        var so = new ScriptObject();
        foreach (var (name, value) in globals) so[name] = value;
        context.PushGlobal(so);
        return Template.Parse(templateText).Render(context);
    }

    [Fact]
    public void EngineContext_KeepsScriban7NumericLimits_AndThrowsOnLimits()
    {
        var context = FileGenerator.CreateTemplateContext();
        Assert.Equal(DefaultLimit, context.LimitToString);
        Assert.Null(context.OutputLimit);
        Assert.Equal(20, context.ObjectRecursionLimit);
        Assert.Equal(1_000_000, context.LoopLimit); // Q-41: поднят с дефолтных 1000, остаётся конечным
        Assert.Equal(ScriptLimitBehavior.Throw, context.OnOutputLimit);
        Assert.Equal(ScriptLimitBehavior.Throw, context.OnStringLimit);
    }

    [Fact]
    public void Scriban7DefaultContext_SilentlyTruncates_ControlCase()
    {
        // Контроль: подтверждает, от чего защищает Q-22b (дефолтный TemplateContext 7.x режет вывод молча).
        var half = new string('x', 600_000);
        var result = Render(new TemplateContext(), "{{ big }}{{ big }}", ("big", half));
        Assert.True(result.Length < 2 * half.Length);
        Assert.EndsWith("...", result);
    }

    [Fact]
    public void EngineContext_OutputOverLimit_Throws()
    {
        // Каждая строка < LimitToString, но суммарный вывод 1.2 МБ > OutputLimit (= LimitToString).
        var half = new string('x', 600_000);
        Assert.Throws<ScriptRuntimeException>(() =>
            Render(FileGenerator.CreateTemplateContext(), "{{ big }}{{ big }}", ("big", half)));
    }

    [Fact]
    public void EngineContext_StringConversionOverLimit_Throws()
    {
        var huge = new string('x', DefaultLimit + 10);
        Assert.Throws<ScriptRuntimeException>(() =>
            Render(FileGenerator.CreateTemplateContext(), "{{ huge }}", ("huge", huge)));
    }

    [Fact]
    public void ProcessTemplatesDirectory_OutputOverLimit_ReportsErrorAndWritesNoTruncatedFile()
    {
        // Тот же путь, что у движка: шаблон с выводом 1.25 МБ (500 итераций × 2500 символов;
        // LoopLimit 1000 считает итерации суммарно, поэтому один цикл < 1000).
        var root = Path.Combine(Path.GetTempPath(), "sqlgen-limits-" + Guid.NewGuid().ToString("N"));
        var templatesDir = Path.Combine(root, "templates");
        var resultDir = Path.Combine(root, "result");
        Directory.CreateDirectory(templatesDir);
        File.WriteAllText(Path.Combine(templatesDir, "$table$.txt.sbn"),
            "{{ for i in 1..500 }}" + new string('y', 2500) + "{{ end }}");
        var table = new TableSchema
        {
            TableName = "big_out",
            EntityName = "BigOut",
            Columns = { new ColumnSchema { Name = "id", CSharpType = "int", IsPrimaryKey = true } }
        };

        try
        {
            var console = ConsoleCapture.Run(() =>
                FileGenerator.ProcessTemplatesDirectory(templatesDir, resultDir, table, new List<TableSchema> { table }));
            _output.WriteLine(console);

            // Маркер движка (Generator.cs), не текст Scriban.
            Assert.Contains("Error rendering template", console);
            Assert.False(File.Exists(Path.Combine(resultDir, "BigOut.txt")),
                "Превышение лимита не должно оставлять (обрезанный) файл");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void EngineContext_LoopLimit_AllowsCumulativeArrayAddOverWideTable()
    {
        // Q-41: дефолтный LoopLimit 7.x (1000) суммирует итерации рендера, включая внутренние
        // (array.add копирует список): 60 добавлений = 60 + 0..59 = 1830 > 1000.
        var result = Render(FileGenerator.CreateTemplateContext(),
            "{{ x = []; for i in 1..60; x = x | array.add i; end; x.size }}");
        Assert.Equal("60", result);
    }

    [Fact]
    public void EngineContext_LoopLimit_StillStopsRunawayLoop()
    {
        // Q-41: лимит конечный — очень длинный цикл по-прежнему прерывается исключением.
        Assert.Throws<ScriptRuntimeException>(() =>
            Render(FileGenerator.CreateTemplateContext(), "{{ for i in 1..2000000 }}{{ end }}"));
    }

    [Fact]
    public void CleanArch_Table60Columns_RendersWithoutLoopLimitError()
    {
        var templatesDir = Path.Combine(FindRepoRoot(), "templates", "clean-arch");
        var resultDir = Path.Combine(Path.GetTempPath(), "sqlgen-wide-" + Guid.NewGuid().ToString("N"));
        var types = new[] { "string", "int", "long", "decimal", "bool", "DateTime", "Guid" };
        var table = new TableSchema { TableName = "demo.wide_table", EntityName = "WideTable" };
        table.Columns.Add(new ColumnSchema { Name = "id", CSharpType = "int", IsPrimaryKey = true });
        table.Columns.Add(new ColumnSchema { Name = "tenant_id", CSharpType = "int" });
        for (var c = table.Columns.Count; c < 60; c++)
            table.Columns.Add(new ColumnSchema { Name = $"col_{c:D2}", CSharpType = types[c % types.Length], IsNullable = c % 3 == 0 });

        try
        {
            var console = ConsoleCapture.Run(() => FileGenerator.GenerateOtherFiles(new List<TableSchema> { table }, templatesDir, resultDir));
            Assert.DoesNotContain("Error rendering template", console);
            Assert.DoesNotContain("Error in template", console);
        }
        finally
        {
            if (Directory.Exists(resultDir)) Directory.Delete(resultDir, recursive: true);
        }
    }

    [Fact]
    public void DeleteStaleTempDirs_RemovesOnlyOldDirsWithPrefix()
    {
        var root = Path.Combine(Path.GetTempPath(), "sqlgen-stale-" + Guid.NewGuid().ToString("N"));
        var stale = Directory.CreateDirectory(Path.Combine(root, "sqlgen-large-x-old")).FullName;
        File.WriteAllText(Path.Combine(stale, "f.txt"), "x");
        Directory.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-2));
        var fresh = Directory.CreateDirectory(Path.Combine(root, "sqlgen-large-x-new")).FullName;
        var otherPrefix = Directory.CreateDirectory(Path.Combine(root, "sqlgen-wide-old")).FullName;
        Directory.SetLastWriteTimeUtc(otherPrefix, DateTime.UtcNow.AddHours(-2));

        try
        {
            DeleteStaleTempDirs(root, "sqlgen-large-x-", TimeSpan.FromHours(1));

            Assert.False(Directory.Exists(stale), "остаток прерванного прогона должен удаляться");
            Assert.True(Directory.Exists(fresh), "свежий каталог может принадлежать параллельному прогону");
            Assert.True(Directory.Exists(otherPrefix), "каталоги с другим префиксом не трогаются");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// finally не выполняется, если прогон прерван вместе с testhost (тайм-аут, Ctrl+C, остановка из IDE), и каталог
    /// вывода остаётся в %TEMP%. Тест перед своим прогоном удаляет такие остатки по префиксу; каталоги моложе
    /// <paramref name="maxAge"/> не трогает — это может быть идущий параллельный прогон другого процесса.
    /// </summary>
    internal static void DeleteStaleTempDirs(string root, string prefix, TimeSpan maxAge)
    {
        var cutoff = DateTime.UtcNow - maxAge;
        foreach (var dir in Directory.EnumerateDirectories(root, prefix + "*"))
        {
            if (Directory.GetLastWriteTimeUtc(dir) >= cutoff) continue;
            try { Directory.Delete(dir, recursive: true); }
            catch (IOException) { }                  // занят другим процессом — уберёт следующий прогон
            catch (UnauthorizedAccessException) { }  // чужие права — не повод ронять тест
        }
    }

    internal static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "templates", "clean-arch")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("templates/ not found above test bin");
    }
}
