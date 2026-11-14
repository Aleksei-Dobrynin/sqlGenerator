using System.IO;
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

public class TemplateRefResolverTests
{
    internal static string InitGeneratorRepo()
    {
        var repo = Path.Combine(Path.GetTempPath(), "gen-repo-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(repo);
        GitRunner.Run(repo, "init");
        GitRunner.Run(repo, "config", "user.email", "test@test");
        GitRunner.Run(repo, "config", "user.name", "test");

        var presetDir = Path.Combine(repo, "templates", "default");
        Directory.CreateDirectory(presetDir);
        File.WriteAllText(Path.Combine(presetDir, "preset.json"), @"{ ""name"": ""default"", ""version"": ""1.0"" }");
        File.WriteAllText(Path.Combine(presetDir, "marker.txt"), "v1.0 content");

        GitRunner.Run(repo, "add", ".");
        GitRunner.Run(repo, "commit", "-m", "v1.0");
        GitRunner.Run(repo, "tag", "default-v1.0");
        return repo;
    }

    internal static void SafeDelete(string dir)
    {
        try
        {
            if (!Directory.Exists(dir)) return;
            // объекты git на Windows read-only — без сброса атрибутов Delete падает и репо остаётся в TEMP
            foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(dir, recursive: true);
        }
        catch { /* best-effort temp cleanup */ }
    }

    [Fact]
    public void Materialize_ExtractsPresetTreeAtRef_AndCleansUp()
    {
        var repo = InitGeneratorRepo();
        try
        {
            // изменить пресет после тега — worktree должен отдать СТАРОЕ содержимое
            File.WriteAllText(Path.Combine(repo, "templates", "default", "marker.txt"), "v2 content");

            string worktreePath;
            using (var wt = TemplateRefResolver.Materialize(repo, "default", "default-v1.0"))
            {
                Assert.True(Directory.Exists(wt.TemplatesDir));
                Assert.EndsWith(Path.Combine("templates", "default"), wt.TemplatesDir);
                Assert.Equal("v1.0 content",
                    File.ReadAllText(Path.Combine(wt.TemplatesDir, "marker.txt")));
                worktreePath = Path.GetDirectoryName(Path.GetDirectoryName(wt.TemplatesDir))!;
                Assert.True(Directory.Exists(worktreePath));
            }
            // после Dispose worktree удалён
            Assert.False(Directory.Exists(worktreePath));
        }
        finally
        {
            SafeDelete(repo);
        }
    }

    [Fact]
    public void Materialize_UnknownRef_Throws()
    {
        var repo = InitGeneratorRepo();
        try
        {
            Assert.Throws<InvalidOperationException>(() =>
                TemplateRefResolver.Materialize(repo, "default", "default-v9.9"));
        }
        finally
        {
            SafeDelete(repo);
        }
    }

    [Fact]
    public void FindRepoRoot_ReturnsToplevel()
    {
        var repo = InitGeneratorRepo();
        try
        {
            var sub = Path.Combine(repo, "templates", "default");
            var root = TemplateRefResolver.FindRepoRoot(sub);
            Assert.Equal(
                Path.GetFullPath(repo).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar));
        }
        finally
        {
            SafeDelete(repo);
        }
    }

    [Fact]
    public void Materialize_WorktreeAddTimesOut_CleansUpWorktree()
    {
        var repo = InitGeneratorRepo();
        try
        {
            // post-checkout хук держит `git worktree add` дольше таймаута
            File.WriteAllText(Path.Combine(repo, ".git", "hooks", "post-checkout"), "#!/bin/sh\nsleep 15\n");

            Assert.Throws<TimeoutException>(() =>
                TemplateRefResolver.Materialize(repo, "default", "default-v1.0", TimeSpan.FromSeconds(2)));

            var list = GitRunner.Run(repo, "worktree", "list", "--porcelain").StdOut;
            Assert.Single(list.Split('\n'), l => l.StartsWith("worktree "));
            Assert.DoesNotContain("sqlgen-wt-", list);
        }
        finally
        {
            SafeDelete(repo);
        }
    }
}

/// <summary>Перехватывает Console.Error — поэтому в непараллельной коллекции.</summary>
[Collection(ProcessStateCollection.Name)]
public class TemplateWorktreeDisposeTests
{
    [Fact]
    public void Dispose_GitFails_WarnsToStderrInsteadOfThrowing()
    {
        var missing = Path.Combine(Path.GetTempPath(), "no-such-repo-" + System.Guid.NewGuid().ToString("N"));
        var wt = new TemplateWorktree(missing, Path.Combine(missing, "wt"), Path.Combine(missing, "wt", "templates"));

        var savedErr = Console.Error;
        var err = new StringWriter();
        Console.SetError(err);
        try
        {
            Assert.Null(Record.Exception(() => wt.Dispose())); // git не стартует: каталога нет
        }
        finally
        {
            Console.SetError(savedErr);
        }
        Assert.Contains("Warning: git worktree remove failed", err.ToString());
    }
}
