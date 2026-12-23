using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>
/// PresetInfo.TryRead (Q-13, Q-35). Битый preset.json пишет предупреждение в Console —
/// тесты перехватывают его через ConsoleCapture.
/// </summary>
public class PresetInfoTests
{
    private static string NewDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sqlgen-presetinfo-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string WritePreset(string json)
    {
        var dir = NewDir();
        File.WriteAllText(Path.Combine(dir, PresetInfo.FileName), json);
        return dir;
    }

    private static void SafeDelete(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); }
        catch (IOException) { /* временный каталог — не критично */ }
    }

    private static (bool Result, PresetInfo? Info, string Output) TryReadCapturingConsole(string dir)
    {
        var result = false;
        PresetInfo? info = null;
        var output = ConsoleCapture.Run(() => result = PresetInfo.TryRead(dir, out info));
        return (result, info, output);
    }

    [Fact]
    public void LocaleSkeleton_DefaultsToTrue()
    {
        var dir = WritePreset(@"{ ""name"": ""default"", ""version"": ""3.0"" }");
        try
        {
            Assert.True(PresetInfo.TryRead(dir, out var info));
            Assert.True(info!.LocaleSkeleton);
        }
        finally { SafeDelete(dir); }
    }

    [Fact]
    public void LocaleSkeleton_ReadsFalse()
    {
        var dir = WritePreset(@"{ ""name"": ""clean-arch"", ""version"": ""2.0"", ""localeSkeleton"": false }");
        try
        {
            Assert.True(PresetInfo.TryRead(dir, out var info));
            Assert.False(info!.LocaleSkeleton);
        }
        finally { SafeDelete(dir); }
    }

    [Fact]
    public void MissingFile_ReturnsFalse_WithoutWarning_AndDefaultIsLocaleSkeleton()
    {
        var dir = NewDir();
        try
        {
            var (result, info, output) = TryReadCapturingConsole(dir);
            Assert.False(result);
            Assert.Null(info);
            Assert.DoesNotContain("WARNING", output);
            // Вызывающий код (Generator) при false берёт дефолт: каркас локалей включён.
            Assert.True(new PresetInfo().LocaleSkeleton);
        }
        finally { SafeDelete(dir); }
    }

    [Fact]
    public void BrokenJson_ReturnsFalse_AndWarns()
    {
        var dir = WritePreset(@"{ ""name"": ""clean-arch"", ""version"": ");
        try
        {
            var (result, _, output) = TryReadCapturingConsole(dir);
            Assert.False(result);
            Assert.Contains("WARNING", output);
            Assert.Contains(PresetInfo.FileName, output);
        }
        finally { SafeDelete(dir); }
    }

    [Fact]
    public void WrongFieldType_ReturnsFalse_AndWarns()
    {
        var dir = WritePreset(@"{ ""name"": ""clean-arch"", ""version"": ""2.0"", ""localeSkeleton"": ""no"" }");
        try
        {
            var (result, _, output) = TryReadCapturingConsole(dir);
            Assert.False(result);
            Assert.Contains("WARNING", output);
        }
        finally { SafeDelete(dir); }
    }
}
