using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class PresetInfoTests
{
    private static string WritePreset(string json)
    {
        var dir = Path.Combine(Path.GetTempPath(), "sqlgen-presetinfo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, PresetInfo.FileName), json);
        return dir;
    }

    [Fact]
    public void LocaleSkeleton_DefaultsToTrue()
    {
        var dir = WritePreset(@"{ ""name"": ""default"", ""version"": ""3.0"" }");
        Assert.True(PresetInfo.TryRead(dir, out var info));
        Assert.True(info!.LocaleSkeleton);
    }

    [Fact]
    public void LocaleSkeleton_ReadsFalse()
    {
        var dir = WritePreset(@"{ ""name"": ""clean-arch"", ""version"": ""2.0"", ""localeSkeleton"": false }");
        Assert.True(PresetInfo.TryRead(dir, out var info));
        Assert.False(info!.LocaleSkeleton);
    }
}
