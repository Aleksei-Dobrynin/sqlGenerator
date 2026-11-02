using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// Q-33: EntityName парсера строится той же реализацией, что и фильтр to_pascal_case
/// (StringExtensions.ToPascalCase от имени без схемы). Иначе `CREATE TABLE "DocTemplate"` давал
/// EntityName `Doctemplate`, а `references_table | to_pascal_case` — `DocTemplate` (импорты в несуществующие папки).
/// </summary>
public class ParserEntityNameTests
{
    [Theory]
    [InlineData("\"DocTemplate\"", "DocTemplate", "DocTemplate")]
    [InlineData("doc_template", "doc_template", "DocTemplate")]
    [InlineData("fin.ref_currency", "ref_currency", "RefCurrency")]
    [InlineData("USER_PROFILE", "USER_PROFILE", "UserProfile")]
    public void EntityName_EqualsStringExtensionsToPascalCase(string sqlName, string nameWithoutSchema, string expected)
    {
        var tables = SqlParser.ParsePostgresCreateTableScript($"CREATE TABLE {sqlName} (\n    id SERIAL PRIMARY KEY\n);");
        var entityName = tables.Single().EntityName;
        Assert.Equal(expected, entityName);
        Assert.Equal(nameWithoutSchema.ToPascalCase(), entityName);
    }
}
