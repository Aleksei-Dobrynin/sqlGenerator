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

    [Theory]
    [InlineData("doc_template", "DocTemplate")]
    [InlineData("DocTemplate", "DocTemplate")]
    [InlineData("USER_PROFILE", "UserProfile")]
    [InlineData("user profile data", "UserProfileData")]
    [InlineData("fin.ref_currency", "FinRefCurrency")]
    public void ToPascalCase_PreservesMixedCase(string input, string expected)
        => Assert.Equal(expected, input.ToPascalCase());

    [Theory]
    [InlineData("DocTemplateType", "docTemplateType")]
    [InlineData("bank_account_id", "bankAccountId")]
    [InlineData("Company", "company")]
    public void ToCamelCase_PreservesMixedCase(string input, string expected)
        => Assert.Equal(expected, input.ToCamelCase());
}
