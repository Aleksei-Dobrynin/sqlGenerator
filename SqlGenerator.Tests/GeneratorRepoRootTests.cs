using System.IO;
using SQLFileGenerator;
using SqlGenerator.Mcp.Tools;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>Тесты меняют состояние процесса (cwd, std-хендлы) — гоняются вне параллели с остальными.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class ProcessStateCollection
{
    public const string Name = "ProcessState";
}

/// <summary>
/// Корень репо генератора и относительный templatesDir не должны зависеть от cwd:
/// MCP-клиенты запускают сервер из каталога проекта-потребителя.
/// </summary>
[Collection(ProcessStateCollection.Name)]
public class GeneratorRepoRootTests
{
    private static string NewTempDir(string prefix)
    {
        var dir = Path.Combine(Path.GetTempPath(), prefix + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>Временный «генератор»: git-репо с маркером и каталогом сборки внутри.</summary>
    private static (string Repo, string BinDir) InitFakeGenerator()
    {
        var repo = TemplateRefResolverTests.InitGeneratorRepo();
        File.WriteAllText(Path.Combine(repo, "SQLFileGenerator.csproj"), "<Project />");
        var bin = Path.Combine(repo, "SqlGenerator.Mcp", "bin", "Release", "net9.0");
        Directory.CreateDirectory(bin);
        return (repo, bin);
    }

    /// <summary>Чужой git-репо (потребитель), опционально с .sqlgen.json.</summary>
    private static string InitConsumerRepo(string? sqlgenJson = null)
    {
        var dir = NewTempDir("consumer-repo-");
        GitRunner.Run(dir, "init");
        if (sqlgenJson != null)
            File.WriteAllText(Path.Combine(dir, SqlGenConfigLoader.FileName), sqlgenJson);
        return dir;
    }

    private static string Norm(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static int WorktreeCount(string repo) =>
        GitRunner.Run(repo, "worktree", "list", "--porcelain").StdOut
            .Split('\n').Count(l => l.StartsWith("worktree "));

    [Fact]
    public void FindGeneratorRepoRoot_FromAssemblyLocation_IgnoresCwdInOtherRepo()
    {
        var consumer = InitConsumerRepo();
        var savedCwd = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(consumer);

            var root = TemplateRefResolver.FindGeneratorRepoRoot();

            Assert.True(File.Exists(Path.Combine(root, "SQLFileGenerator.csproj")));
            Assert.StartsWith(Norm(root), Norm(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase);
            Assert.NotEqual(Norm(consumer), Norm(root), StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.SetCurrentDirectory(savedCwd);
            TemplateRefResolverTests.SafeDelete(consumer);
        }
    }

    [Fact]
    public void FindGeneratorRepoRoot_WalksUpFromBinToGeneratorRepo()
    {
        var (repo, bin) = InitFakeGenerator();
        try
        {
            Assert.Equal(Norm(repo), Norm(TemplateRefResolver.FindGeneratorRepoRoot(bin)),
                StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            TemplateRefResolverTests.SafeDelete(repo);
        }
    }

    [Fact]
    public void FindGeneratorRepoRoot_NearestRepoIsNotGenerator_ThrowsClearError()
    {
        var consumer = InitConsumerRepo();
        try
        {
            var bin = Path.Combine(consumer, "tools", "sqlgen");
            Directory.CreateDirectory(bin);

            var ex = Assert.Throws<InvalidOperationException>(() => TemplateRefResolver.FindGeneratorRepoRoot(bin));
            Assert.Contains("sqlGenerator repository not found", ex.Message);
            Assert.Contains("templatesDir", ex.Message);
        }
        finally
        {
            TemplateRefResolverTests.SafeDelete(consumer);
        }
    }

    [Fact]
    public void ResolveTemplatesBaseDir_RelativeMissingInCwd_FallsBackToGeneratorRoot()
    {
        var (repo, bin) = InitFakeGenerator();
        var cwd = NewTempDir("cwd-");
        var savedCwd = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(cwd);

            Assert.Equal(Norm(Path.Combine(repo, "templates")),
                Norm(TemplateRefResolver.ResolveTemplatesBaseDir("templates", bin)),
                StringComparer.OrdinalIgnoreCase);

            // есть в cwd — берётся из cwd (обратная совместимость)
            Directory.CreateDirectory(Path.Combine(cwd, "templates"));
            Assert.Equal(Norm(Path.Combine(cwd, "templates")),
                Norm(TemplateRefResolver.ResolveTemplatesBaseDir("templates", bin)),
                StringComparer.OrdinalIgnoreCase);

            // нет нигде — путь от cwd, чтобы ошибка «not found» показывала ожидаемое место
            Assert.Equal(Norm(Path.Combine(cwd, "no-such-dir")),
                Norm(TemplateRefResolver.ResolveTemplatesBaseDir("no-such-dir", bin)),
                StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.SetCurrentDirectory(savedCwd);
            TemplateRefResolverTests.SafeDelete(cwd);
            TemplateRefResolverTests.SafeDelete(repo);
        }
    }

    [Fact]
    public void McpResolve_FromProject_WithCwdInConsumerRepo_MaterializesInGeneratorRepo()
    {
        var (repo, bin) = InitFakeGenerator();
        // после тега пресет изменён — worktree обязан отдать содержимое тега
        File.WriteAllText(Path.Combine(repo, "templates", "default", "marker.txt"), "v2 content");
        var consumer = InitConsumerRepo(@"{ ""preset"": ""default"", ""generatorRef"": ""default-v1.0"" }");
        var savedCwd = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(consumer);

            var templatesPath = SqlGeneratorTools.ResolveTemplatesPathVersioned(
                "templates", "", "", consumer, out var worktree, out var error, generatorStartDir: bin);
            using (worktree)
            {
                Assert.Null(error);
                Assert.NotNull(worktree);
                Assert.Equal(worktree!.TemplatesDir, templatesPath);
                Assert.Equal("v1.0 content", File.ReadAllText(Path.Combine(templatesPath, "marker.txt")));
                Assert.Equal(2, WorktreeCount(repo));     // worktree — в репо генератора
                Assert.Equal(1, WorktreeCount(consumer)); // репо потребителя не тронут
            }
            Assert.Equal(1, WorktreeCount(repo)); // Dispose убрал worktree
        }
        finally
        {
            Directory.SetCurrentDirectory(savedCwd);
            TemplateRefResolverTests.SafeDelete(consumer);
            TemplateRefResolverTests.SafeDelete(repo);
        }
    }
}
