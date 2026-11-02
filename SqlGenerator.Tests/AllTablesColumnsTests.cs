using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// Q-8 (Task 23 Step 1): элементы all_tables / virtual_all_tables несут columns (данные колонок
/// в том же формате, что и columns текущей таблицы). Проверка через публичный путь движка
/// (ProcessTemplatesDirectory) — CreateTableData/CreateVirtualTableData приватные.
/// Движок пишет в Console → та же непараллельная коллекция, что у тестов с перехватом Console.
/// </summary>
[Collection(nameof(ConsoleCaptureCollection))]
public class AllTablesColumnsTests
{
    [Fact]
    public void AllTablesAndVirtualAllTables_ExposeColumns()
    {
        var root = Path.Combine(Path.GetTempPath(), "sqlgen-alltables-" + Guid.NewGuid().ToString("N"));
        var templatesDir = Path.Combine(root, "templates");
        var resultDir = Path.Combine(root, "result");
        Directory.CreateDirectory(templatesDir);
        const string loop = "{{ for t in TABLES }}{{ t.table_name }}:{{ for c in t.columns }}{{ c.name }}/{{ c.csharp_type }}/{{ c.sql_type }}/{{ c.is_primary_key }}/{{ c.is_system }},{{ end }};{{ end }}";
        File.WriteAllText(Path.Combine(templatesDir, "$table$_all.txt.sbn"), loop.Replace("TABLES", "all_tables"));
        File.WriteAllText(Path.Combine(templatesDir, "$table$_virtual.txt.sbn"), loop.Replace("TABLES", "virtual_all_tables"));

        var tables = SqlParser.ParsePostgresCreateTableScript(@"
CREATE TABLE demo.ref_color (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    created_by VARCHAR(100) NOT NULL
);
CREATE TABLE demo.widget (
    id       SERIAL PRIMARY KEY,
    color_id INT REFERENCES demo.ref_color(id),
    valid_from DATE
);");
        var widget = tables.Single(t => t.TableName.EndsWith("widget"));

        try
        {
            FileGenerator.ProcessTemplatesDirectory(templatesDir, resultDir, widget, tables);

            // is_system — тот же расчёт, что у columns текущей таблицы (T23 review): системная created_by
            // (varchar NOT NULL) должна отфильтровываться правилом display-колонки.
            var expected = "demo.ref_color:id/int/serial/true/true,name/string/varchar/false/false,created_by/string/varchar/false/true,;"
                         + "demo.widget:id/int/serial/true/true,color_id/int/int/false/false,valid_from/DateTime/date/false/false,;";
            var all = File.ReadAllText(Path.Combine(resultDir, $"{widget.EntityName}_all.txt"));
            var virt = File.ReadAllText(Path.Combine(resultDir, $"{widget.EntityName}_virtual.txt"));
            Assert.Equal(expected, all);
            Assert.Equal(expected, virt);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
