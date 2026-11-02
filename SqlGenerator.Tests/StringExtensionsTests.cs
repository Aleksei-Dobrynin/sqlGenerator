using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class StringExtensionsTests
{
    [Theory]
    [InlineData("BankAccount", "bank-account")]
    [InlineData("DocTemplateType", "doc-template-type")]
    [InlineData("Company", "company")]
    [InlineData("doc_template", "doc-template")]
    [InlineData("HTTPServer", "http-server")]
    [InlineData("FinRefCurrency", "fin-ref-currency")]
    public void ToKebabCase_SplitsWords(string input, string expected)
        => Assert.Equal(expected, input.ToKebabCase());

    [Theory]
    [InlineData("bank-account", "bank-accounts")]
    [InlineData("company", "companies")]
    [InlineData("key", "keys")]
    [InlineData("status", "statuses")]
    [InlineData("box", "boxes")]
    [InlineData("branch", "branches")]
    public void Pluralize_EnglishRules(string input, string expected)
        => Assert.Equal(expected, input.Pluralize());
}
