using System.Text.Json;
using System.Text.RegularExpressions;
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// M5: все UI-id вывода clean-arch валидны по грамматике core. <see cref="UiIdGrammar"/> — C#-порт
/// core <c>new_frontend_boilerplate/src/ui-ids/grammar.ts</c> (<c>parseUiId</c>; разбор — Specs/frontend/patterns/UI_IDS.md
/// §2.1, §2.8). Словари — <c>Fixtures/ui-ids-vocabulary.json</c>: байтовая копия core
/// <c>new_frontend_boilerplate/src/ui-ids/vocabulary.json</c> (core-коммит fec65cd); при правке словаря в core — обновить копию.
/// </summary>
public partial class CleanArchFrontendRegressionTests
{
    [Theory]
    [InlineData("db.org_company.list", null)]
    [InlineData("db.org_company.list.row.edit", null)]
    [InlineData("db.org_company.form.legal_form_id", null)]
    [InlineData("db.org_company.form.tags.item", null)]
    [InlineData("page.login.form.email", null)]
    [InlineData("ui.sidebar", null)]
    [InlineData("", "empty")]
    [InlineData("db.Org_company.list", "bad_segment")]
    [InlineData("db.org_company..list", "bad_segment")]
    [InlineData("db.org-company.list", "bad_segment")]
    [InlineData("api.org_company.list", "bad_kind")]
    [InlineData("db.org_company", "bad_segment_count")]
    [InlineData("db.a.list.row.edit.x", "bad_segment_count")]
    [InlineData("db.org_company.grid", "bad_purpose")]
    [InlineData("db.org_company.list.edit.save", "bad_tail")]
    [InlineData("db.org_company.list.row.foo", "bad_tail")]
    public void UiIdGrammarPort_MatchesCoreCases(string id, string? expectedError)
    {
        Assert.Equal(expectedError, UiIdGrammar.Error(id, LoadUiIdVocabulary()));
    }

    [Fact]
    public void UiIdGrammarPort_MaxLength()
    {
        var vocab = LoadUiIdVocabulary();
        var id = "db." + new string('a', vocab.MaxLength - "db..list".Length) + ".list";
        Assert.Equal(vocab.MaxLength, id.Length);
        Assert.Null(UiIdGrammar.Error(id, vocab));
        Assert.Equal("too_long", UiIdGrammar.Error(id.Replace("db.a", "db.aa"), vocab));
    }

    [Theory]
    [InlineData("tools/verify-clean-arch/fixture.sql")]
    [InlineData("tools/verify-clean-arch/fixture_real.sql")]
    [InlineData(null)] // UiIdsSql: виртуальный ребёнок, datetime, is_active
    public void UiIds_AllGeneratedIds_ValidByCoreGrammar(string? fixture)
    {
        var sql = fixture == null ? UiIdsSql : File.ReadAllText(Path.Combine(FindRepoRoot(), fixture));
        var vocab = LoadUiIdVocabulary();
        var idRe = new Regex(@"\b(?:uiId|data-ui)=""([^""]*)""");
        var dynamicRe = new Regex(@"\b(?:uiId|data-ui)=\{");
        var revealRe = new Regex(@"useUiReveal\('([^']*)'");
        var routeIdRe = new Regex(@"routeId: '([^']*)'");

        WithGeneratedDir(sql, resolveVirtualFks: true, assert: dir =>
        {
            var errors = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var reveals = new List<(string File, string Prefix)>();
            var routeIds = 0;
            foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(dir, file).Replace('\\', '/');
                var text = File.ReadAllText(file);
                foreach (Match m in idRe.Matches(text))
                {
                    var id = m.Groups[1].Value;
                    ids.Add(id);
                    var err = UiIdGrammar.Error(id, vocab);
                    if (err != null) errors.Add($"{rel}: {err}: {id}");
                }
                // вне ui-kit значение id — только статический литерал (UI_IDS §2.5 п.2)
                foreach (Match m in dynamicRe.Matches(text)) errors.Add($"{rel}: dynamic id: {m.Value}");
                foreach (Match m in revealRe.Matches(text)) reveals.Add((rel, m.Groups[1].Value));
                foreach (Match m in routeIdRe.Matches(text))
                {
                    routeIds++;
                    if (!Regex.IsMatch(m.Groups[1].Value, @"^[a-z0-9_]+\z")) errors.Add($"{rel}: bad routeId: {m.Groups[1].Value}");
                }
            }
            foreach (var (rel, prefix) in reveals)
            {
                // reveal-префикс — сущность целиком: db.<e> (2 сегмента), и у неё есть свои якоря в выводе (I1)
                var segs = prefix.Split('.');
                if (segs.Length != 2 || segs[0] != "db" || UiIdGrammar.Error(prefix + ".list", vocab) != null)
                    errors.Add($"{rel}: bad reveal prefix: {prefix}");
                else if (!ids.Any(id => id.StartsWith(prefix + ".", StringComparison.Ordinal)))
                    errors.Add($"{rel}: reveal prefix without anchors of the child: {prefix}");
            }
            Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
            Assert.True(ids.Count > 0 && routeIds > 0, $"vacuous: ids={ids.Count}, routeIds={routeIds}");
            if (fixture == null) Assert.NotEmpty(reveals);
        });
    }

    private sealed record UiIdVocabulary(string[] Kinds, string[] DbPurposes, string[] DbActions, string KeyedElement, int MaxLength);

    private static UiIdVocabulary LoadUiIdVocabulary()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(FindRepoRoot(), "SqlGenerator.Tests", "Fixtures", "ui-ids-vocabulary.json")));
        var root = doc.RootElement;
        string[] Arr(JsonElement e) => e.EnumerateArray().Select(x => x.GetString()!).ToArray();
        var db = root.GetProperty("db");
        return new UiIdVocabulary(Arr(root.GetProperty("kinds")), Arr(db.GetProperty("purposes")), Arr(db.GetProperty("actions")),
            root.GetProperty("keyedElement").GetString()!, root.GetProperty("maxLength").GetInt32());
    }

    /// <summary>Порт core <c>parseUiId</c>: код ошибки как в grammar.ts (<c>UiIdErrorCode</c>) или null, если id валиден.</summary>
    private static class UiIdGrammar
    {
        private static readonly Regex Segment = new(@"^[a-z0-9_]+\z");

        public static string? Error(string id, UiIdVocabulary v)
        {
            if (string.IsNullOrEmpty(id)) return "empty";
            if (id.Length > v.MaxLength) return "too_long";
            var segs = id.Split('.');
            if (segs.Any(s => !Segment.IsMatch(s))) return "bad_segment";
            var kind = segs[0];
            if (!v.Kinds.Contains(kind)) return "bad_kind";
            var min = kind == "db" ? 3 : 2;
            if (segs.Length < min || segs.Length > 5) return "bad_segment_count";
            if (kind == "db" && !v.DbPurposes.Contains(segs[2])) return "bad_purpose";
            if (segs.Length == 5)
            {
                // db: 4-й сегмент 5-сегментного id — элемент; 5-й — действие словаря или служебный item
                if (kind == "db" && v.DbActions.Contains(segs[3])) return "bad_tail";
                if (segs[4] != v.KeyedElement && kind == "db" && !v.DbActions.Contains(segs[4])) return "bad_tail";
            }
            return null;
        }
    }
}
