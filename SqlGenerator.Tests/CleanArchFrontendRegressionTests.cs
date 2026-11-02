using System.Text.RegularExpressions;
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// Q-54: регрессии рендера пресета clean-arch для Q-51 (фронтовый резолвер цели FK = резолвер Repository, Q-40)
/// и Q-53 (вкладка только для ребёнка с поддерживаемой сущностью), плюс идентичность копий сниппетов
/// (границы — комментарии «# BEGIN snippet name» / «# END snippet name» в шаблонах).
/// Рендер — через публичный путь движка (GenerateOtherFiles), движок пишет в Console → та же коллекция.
/// </summary>
[Collection(nameof(ConsoleCaptureCollection))]
public class CleanArchFrontendRegressionTests
{
    [Fact]
    public void FkWithoutSchema_ResolvesLocalLookup_InFormAndListStores()
    {
        // Q-51: REFERENCES ref_kind(id) / DEMO.REF_KIND(id) при demo.ref_kind — цель в генерации
        const string sql = @"
CREATE TABLE demo.ref_kind (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);
CREATE TABLE demo.gadget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL,
    kind_id   INT  NOT NULL REFERENCES ref_kind(id),
    kind2_id  INT  NOT NULL REFERENCES DEMO.REF_KIND(id)
);
CREATE TABLE demo.gadget_part (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    gadget_id INT  NOT NULL REFERENCES gadget(id),
    label     TEXT NOT NULL
);";
        WithGenerated(sql, read =>
        {
            foreach (var store in new[] { "Gadget/Frontend/GadgetAddEditView/store.ts", "Gadget/Frontend/GadgetListView/store.ts" })
            {
                var text = read(store);
                Assert.Contains("import { getRefKindLookup } from '@api/RefKind/useGetRefKindLookup';", text);
                Assert.Contains("getRefKindLookup(),", text);
                Assert.DoesNotContain("TODO: lookup RefKind", text);
            }
            foreach (var test in new[] { "Gadget/Frontend/GadgetAddEditView/__tests__/store.test.ts", "Gadget/Frontend/GadgetListView/__tests__/store.test.ts" })
                Assert.Contains("vi.mock('@api/RefKind/useGetRefKindLookup'", read(test));

            // ребёнок с FK без схемы — вкладка у не-ref родителя; у ref_-родителя вкладок нет
            Assert.Contains("GadgetPartListView", read("Gadget/Frontend/GadgetAddEditView/mtmTabs.tsx"));
            Assert.DoesNotContain("GadgetListView", read("RefKind/Frontend/RefKindAddEditView/mtmTabs.tsx"));
        });
    }

    [Fact]
    public void Tabs_OnlyForChildrenWithSupportedEntity()
    {
        // Q-53: junction с составным PK — не вкладка; обычный ребёнок — вкладка
        const string sql = @"
CREATE TABLE demo.ref_widget_kind (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);
CREATE TABLE demo.widget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);
CREATE TABLE demo.widget_note (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    widget_id INT  NOT NULL REFERENCES demo.widget(id),
    note      TEXT
);
CREATE TABLE demo.widget_kind_link (
    tenant_id INT NOT NULL REFERENCES sys.tenant(id),
    widget_id INT REFERENCES demo.widget(id),
    kind_id   INT REFERENCES demo.ref_widget_kind(id),
    PRIMARY KEY (widget_id, kind_id)
);
CREATE TABLE demo.widget_untenanted (
    id        SERIAL PRIMARY KEY,
    widget_id INT  NOT NULL REFERENCES demo.widget(id),
    note      TEXT
);";
        WithGenerated(sql, read =>
        {
            var tabs = read("Widget/Frontend/WidgetAddEditView/mtmTabs.tsx");
            Assert.Contains("WidgetNoteListView", tabs);
            Assert.DoesNotContain("WidgetKindLinkListView", tabs);
            // Q-55: ребёнок без tenant_id (#error Q-18b) — не вкладка
            Assert.DoesNotContain("WidgetUntenantedListView", tabs);
        });
    }

    [Theory]
    [InlineData("fk_target", new[] {
        "Frontend/$table$AddEditView/store.ts.sbn",
        "Frontend/$table$ListView/store.ts.sbn",
        "Frontend/$table$AddEditView/__tests__/store.test.ts.sbn",
        "Frontend/$table$ListView/__tests__/store.test.ts.sbn",
        "Frontend/$table$AddEditView/mtmTabs.tsx.sbn",
        "Frontend/$table$AddEditView/popupForm.tsx.sbn" })]
    [InlineData("label_key", new[] {
        "Integration/$table$_locales.json.sbn",
        "Frontend/$table$ListView/index.tsx.sbn",
        "Frontend/$table$AddEditView/base.tsx.sbn" })]
    [InlineData("ts_kind", new[] {
        "Frontend/Types/$table$Types.ts.sbn",
        "Frontend/$table$AddEditView/base.tsx.sbn",
        "Frontend/$table$AddEditView/store.ts.sbn",
        "Frontend/$table$AddEditView/valid.ts.sbn",
        "Frontend/$table$AddEditView/__tests__/store.test.ts.sbn" })]
    [InlineData("child_supported", new[] {
        "Frontend/$table$AddEditView/mtmTabs.tsx.sbn",
        "Frontend/$table$AddEditView/popupForm.tsx.sbn" })]
    public void SnippetCopies_AreIdentical(string name, string[] expectedFiles)
    {
        var tableDir = Path.Combine(FindRepoRoot(), "templates", "clean-arch", "$table$");
        var begin = $"# BEGIN snippet {name}";
        var end = $"# END snippet {name}";
        var block = new Regex(Regex.Escape(begin) + @"\n(.*?)[ \t]*" + Regex.Escape(end), RegexOptions.Singleline);

        // список копий полный: маркер есть ровно в ожидаемых шаблонах
        var withMarker = Directory.GetFiles(tableDir, "*.sbn", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains(begin))
            .Select(f => Path.GetRelativePath(tableDir, f).Replace('\\', '/'))
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Equal(expectedFiles.OrderBy(f => f, StringComparer.Ordinal).ToArray(), withMarker);

        var copies = new Dictionary<string, string>();
        foreach (var rel in expectedFiles)
        {
            var text = File.ReadAllText(Path.Combine(tableDir, rel)).Replace("\r\n", "\n");
            var matches = block.Matches(text);
            Assert.True(matches.Count == 1, $"{rel}: expected one '{begin}' … '{end}' block, found {matches.Count}");
            copies[rel] = matches[0].Groups[1].Value;
        }
        var first = expectedFiles[0];
        foreach (var rel in expectedFiles.Skip(1))
            Assert.True(copies[rel] == copies[first], $"snippet '{name}': {rel} differs from {first}");

        // fk_target вызывается только там, где есть сниппет
        if (name == "fk_target")
        {
            var callers = Directory.GetFiles(tableDir, "*.sbn", SearchOption.AllDirectories)
                .Where(f => File.ReadAllText(f).Contains("fk_target("))
                .Select(f => Path.GetRelativePath(tableDir, f).Replace('\\', '/'));
            Assert.All(callers, c => Assert.Contains(c, expectedFiles));
        }
    }

    private static void WithGenerated(string sql, Action<Func<string, string>> assert)
    {
        var templatesDir = Path.Combine(FindRepoRoot(), "templates", "clean-arch");
        var resultDir = Path.Combine(Path.GetTempPath(), "sqlgen-q54-" + Guid.NewGuid().ToString("N"));
        var tables = SqlParser.ParsePostgresCreateTableScript(sql);
        try
        {
            var console = CaptureConsole(() => FileGenerator.GenerateOtherFiles(tables, templatesDir, resultDir));
            Assert.False(console.Contains("Error rendering template") || console.Contains("Error in template"), console);
            assert(rel => File.ReadAllText(Path.Combine(resultDir, rel.Replace('/', Path.DirectorySeparatorChar))));
        }
        finally
        {
            if (Directory.Exists(resultDir)) Directory.Delete(resultDir, recursive: true);
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "templates", "clean-arch")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("templates/ not found above test bin");
    }

    private static string CaptureConsole(Action action)
    {
        var original = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);
        try { action(); }
        finally { Console.SetOut(original); }
        return writer.ToString();
    }
}
