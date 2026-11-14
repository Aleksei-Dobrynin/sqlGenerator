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
public partial class CleanArchFrontendRegressionTests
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
    [InlineData("ui_entity", new[] {
        "Frontend/$table$AddEditView/base.tsx.sbn",
        "Frontend/$table$AddEditView/index.tsx.sbn",
        "Frontend/$table$AddEditView/mtmTabs.tsx.sbn",
        "Frontend/$table$AddEditView/popupForm.tsx.sbn",
        "Frontend/$table$ListView/index.tsx.sbn",
        "Integration/$table$_frontend.tsx.txt.sbn",
        "Integration/$table$_locales.json.sbn" })]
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

        // fk_target / ui_entity используются только там, где есть сниппет
        var callMarker = name switch { "fk_target" => "fk_target(", "ui_entity" => "ui_entity", _ => null };
        if (callMarker != null)
        {
            var callers = Directory.GetFiles(tableDir, "*.sbn", SearchOption.AllDirectories)
                .Where(f => File.ReadAllText(f).Contains(callMarker))
                .Select(f => Path.GetRelativePath(tableDir, f).Replace('\\', '/'));
            Assert.All(callers, c => Assert.Contains(c, expectedFiles));
        }
    }

    // UI-id пресета (clean-arch 3.0): семантические data-ui / uiId по нормам core
    // (Specs/frontend/patterns/UI_IDS.md, UI_IDS_COMPONENTS.md); data-cy / dataCy в выводе нет.
    private const string UiIdsSql = @"
CREATE TABLE demo.widget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL,
    starts_at TIMESTAMPTZ,
    is_active BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE TABLE demo.widget_note (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    widget_id INT  NOT NULL REFERENCES demo.widget(id),
    note      TEXT
);
CREATE TABLE demo.widget_memo (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    widget_id INT  NOT NULL,
    memo      TEXT
);";

    [Fact]
    public void UiIds_NoLegacyDataCy_InAnyGeneratedFile()
    {
        WithGeneratedDir(UiIdsSql, resolveVirtualFks: true, assert: dir =>
        {
            var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                Assert.False(text.Contains("data-cy") || text.Contains("dataCy"), $"legacy data-cy in {Path.GetRelativePath(dir, file)}");
            }
        });
    }

    [Fact]
    public void UiIds_SemanticIdsInListFormDialogAndPage()
    {
        WithGenerated(UiIdsSql, read =>
        {
            var list = read("Widget/Frontend/WidgetListView/index.tsx");
            // ListPageHeader, SearchBar, DataTable — один базовый id, производные ставит ui-kit
            Assert.Equal(3, Regex.Matches(list, Regex.Escape("uiId=\"db.demo_widget.list\"")).Count);
            Assert.Contains("<Chip", list); // неинтерактивная метка в ячейке — без id (core P13)
            Assert.DoesNotContain("data-ui", list);
            Assert.Contains("uiId=\"db.demo_widget_note.filter.widget_id\"", read("WidgetNote/Frontend/WidgetNoteListView/index.tsx"));

            var form = read("Widget/Frontend/WidgetAddEditView/base.tsx");
            Assert.Contains("uiId=\"db.demo_widget.form.name\"", form);
            Assert.Contains("uiId=\"db.demo_widget.form.is_active\"", form);
            // DateField и TimeField одной колонки — один id поля без суффиксов -date/-time, различает ключ
            // экземпляра (core P14: password_hash + uiKey current/new/confirm); одиночные поля — без ключа
            Assert.Equal(2, Regex.Matches(form, Regex.Escape("uiId=\"db.demo_widget.form.starts_at\"")).Count);
            Assert.Matches(new Regex(@"<DateField\b(?:(?!/>)[\s\S])*uiId=""db\.demo_widget\.form\.starts_at""\s+uiKey=""date""\s*/>"), form);
            Assert.Matches(new Regex(@"<TimeField\b(?:(?!/>)[\s\S])*uiId=""db\.demo_widget\.form\.starts_at""\s+uiKey=""time""\s*/>"), form);
            Assert.Equal(2, Regex.Matches(form, "uiKey=").Count);
            Assert.Contains("uiId=\"db.demo_widget_note.form.widget_id\"", read("WidgetNote/Frontend/WidgetNoteAddEditView/base.tsx"));

            Assert.Contains("uiId=\"db.demo_widget.dialog\"", read("Widget/Frontend/WidgetAddEditView/popupForm.tsx"));
            var page = read("Widget/Frontend/WidgetAddEditView/index.tsx");
            Assert.Contains("data-ui=\"db.demo_widget.form.cancel\"", page);
            Assert.Contains("data-ui=\"db.demo_widget.form.save\"", page);
        });
    }

    [Fact]
    public void UiIds_TabsAsArray_RevealIndexesMatchTabOrder()
    {
        WithGenerated(UiIdsSql, read =>
        {
            var tabs = read("Widget/Frontend/WidgetAddEditView/mtmTabs.tsx");
            Assert.Contains("import { isTabContentTarget, useUiReveal } from '@/guidance';", tabs);
            Assert.Contains("uiId=\"db.demo_widget.tabs\"", tabs);
            // MUI Tabs не принимает Fragment — вкладки массивом
            Assert.Contains("tabs={[", tabs);
            Assert.DoesNotContain("<>", tabs);

            // child_tables (FK widget_note), затем virtual_child_tables (VFK widget_memo): индекс вкладки,
            // reveal и children совпадают
            var note = tabs.IndexOf("data-ui=\"db.demo_widget.tabs.demo_widget_note\"", StringComparison.Ordinal);
            var memo = tabs.IndexOf("data-ui=\"db.demo_widget.tabs.demo_widget_memo\"", StringComparison.Ordinal);
            Assert.True(note >= 0 && memo > note, tabs);
            Assert.Matches(new Regex(@"useUiReveal\('db\.demo_widget_note', \(target\) => \{\s*if \(!isTabContentTarget\(target\)\) return false;\s*setTab\(0\);"), tabs);
            Assert.Matches(new Regex(@"useUiReveal\('db\.demo_widget_memo', \(target\) => \{\s*if \(!isTabContentTarget\(target\)\) return false;\s*setTab\(1\);"), tabs);
            Assert.Contains("{tab === 0 && <WidgetNoteListView", tabs);
            Assert.Contains("{tab === 1 && <WidgetMemoListView", tabs);
            // хуки — до return (Rules of Hooks)
            Assert.True(tabs.LastIndexOf("useUiReveal(", StringComparison.Ordinal) < tabs.IndexOf("return (", StringComparison.Ordinal));
        }, resolveVirtualFks: true);
    }

    [Fact]
    public void UiIds_IntegrationFragments_RouteIdAndGuideLabel()
    {
        WithGenerated(UiIdsSql, read =>
        {
            var fe = read("Widget/Integration/Widget_frontend.tsx.txt");
            Assert.Contains("'/user/widgets':          { routeId: 'demo_widget_list',", fe);
            Assert.Contains("'/user/widgets/create':   { routeId: 'demo_widget_form_create',", fe);
            Assert.Contains("'/user/widgets/:id/edit': { routeId: 'demo_widget_form_edit',", fe);

            using var json = System.Text.Json.JsonDocument.Parse(read("Widget/Integration/Widget_locales.json"));
            Assert.Equal("Widget", json.RootElement.GetProperty("guide").GetProperty("entity.demo_widget").GetString());
        });
    }

    [Fact]
    public void UiIds_UnqualifiedDdl_SchemaNameMissingMarker()
    {
        // в модели движка нет schema_name: таблица без схемы → маркер, видимый в ревью (id валиден по грамматике)
        const string sql = @"
CREATE TABLE widget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);
CREATE TABLE widget_note (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    widget_id INT  NOT NULL REFERENCES widget(id),
    note      TEXT
);";
        WithGenerated(sql, read =>
        {
            Assert.Contains("uiId=\"db.schema_name_missing_widget.list\"", read("Widget/Frontend/WidgetListView/index.tsx"));
            Assert.Contains("uiId=\"db.schema_name_missing_widget.form.name\"", read("Widget/Frontend/WidgetAddEditView/base.tsx"));
            var tabs = read("Widget/Frontend/WidgetAddEditView/mtmTabs.tsx");
            Assert.Contains("data-ui=\"db.schema_name_missing_widget.tabs.schema_name_missing_widget_note\"", tabs);
            Assert.Contains("useUiReveal('db.schema_name_missing_widget_note'", tabs);
            Assert.Contains("routeId: 'schema_name_missing_widget_list'", read("Widget/Integration/Widget_frontend.tsx.txt"));
            Assert.Contains("\"entity.schema_name_missing_widget\"", read("Widget/Integration/Widget_locales.json"));
        });
    }

    // resolveVirtualFks: как CLI (Program.cs) — VFK по именам колонок до генерации
    [Fact]
    public void UiIds_ChildWithoutSchema_TabAndRevealMatchChildOwnIds()
    {
        // I1 (вариант A): сегмент ребёнка во вкладке и reveal — как в шаблонах самого ребёнка, схема родителя
        // не наследуется; иначе reveal-префикс не совпал бы с id ListView ребёнка
        const string sql = @"
CREATE TABLE demo.widget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);
CREATE TABLE widget_note (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    widget_id INT  NOT NULL REFERENCES demo.widget(id),
    note      TEXT
);";
        WithGenerated(sql, read =>
        {
            var tabs = read("Widget/Frontend/WidgetAddEditView/mtmTabs.tsx");
            Assert.Contains("data-ui=\"db.demo_widget.tabs.schema_name_missing_widget_note\"", tabs);
            Assert.Contains("useUiReveal('db.schema_name_missing_widget_note'", tabs);
            Assert.DoesNotContain("demo_widget_note", tabs);
            Assert.Contains("uiId=\"db.schema_name_missing_widget_note.list\"", read("WidgetNote/Frontend/WidgetNoteListView/index.tsx"));
            Assert.Contains("uiId=\"db.schema_name_missing_widget_note.form.note\"", read("WidgetNote/Frontend/WidgetNoteAddEditView/base.tsx"));
        });
    }

    [Fact]
    public void UiIds_ThreePartName_SchemaIsPenultimatePart()
    {
        // M1: «каталог.схема.таблица» → схема = предпоследняя часть, таблица = последняя
        const string sql = @"
CREATE TABLE cat.demo.gadget (
    id        SERIAL PRIMARY KEY,
    tenant_id INT  NOT NULL REFERENCES sys.tenant(id),
    name      TEXT NOT NULL
);";
        WithGeneratedDir(sql, dir =>
        {
            string Read(string pattern) => File.ReadAllText(Assert.Single(Directory.GetFiles(dir, pattern, SearchOption.AllDirectories)));
            var list = Directory.GetFiles(dir, "index.tsx", SearchOption.AllDirectories).Single(f => f.Contains("ListView"));
            Assert.Contains("uiId=\"db.demo_gadget.list\"", File.ReadAllText(list));
            Assert.Contains("uiId=\"db.demo_gadget.form.name\"", Read("base.tsx"));
            Assert.Contains("routeId: 'demo_gadget_list'", Read("*_frontend.tsx.txt"));
            Assert.Contains("\"entity.demo_gadget\"", Read("*_locales.json"));
        });
    }

    private static void WithGenerated(string sql, Action<Func<string, string>> assert, bool resolveVirtualFks = false) =>
        WithGeneratedDir(sql, dir => assert(rel => File.ReadAllText(Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar)))), resolveVirtualFks);

    private static void WithGeneratedDir(string sql, Action<string> assert, bool resolveVirtualFks = false)
    {
        var templatesDir = Path.Combine(FindRepoRoot(), "templates", "clean-arch");
        var resultDir = Path.Combine(Path.GetTempPath(), "sqlgen-q54-" + Guid.NewGuid().ToString("N"));
        var tables = SqlParser.ParsePostgresCreateTableScript(sql);
        if (resolveVirtualFks) VirtualForeignKeyResolver.ResolveVirtualForeignKeys(tables);
        try
        {
            var console = CaptureConsole(() => FileGenerator.GenerateOtherFiles(tables, templatesDir, resultDir));
            Assert.False(console.Contains("Error rendering template") || console.Contains("Error in template"), console);
            assert(resultDir);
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
