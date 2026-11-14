namespace SQLFileGenerator;

/// <summary>
/// Материализованное дерево шаблонов пресета на конкретном git-ref (через git worktree).
/// Dispose удаляет worktree.
/// </summary>
public sealed class TemplateWorktree : IDisposable
{
    private readonly string _repoDir;
    private readonly string _worktreePath;
    private bool _disposed;

    /// <summary>Путь к templates/&lt;preset&gt; внутри материализованного дерева.</summary>
    public string TemplatesDir { get; }

    internal TemplateWorktree(string repoDir, string worktreePath, string templatesDir)
    {
        _repoDir = repoDir;
        _worktreePath = worktreePath;
        TemplatesDir = templatesDir;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        // Dispose не бросает: сбой уборки не должен превращать успешную генерацию в ошибку
        string? failure;
        try
        {
            var result = GitRunner.Run(_repoDir, "worktree", "remove", "--force", _worktreePath);
            failure = result.ExitCode != 0 ? result.StdErr.Trim() : null;
        }
        catch (Exception ex) { failure = ex.Message; }
        if (failure != null)
            Console.Error.WriteLine(
                $"[sqlgen] Warning: git worktree remove failed for '{_worktreePath}': {failure}");
    }
}

/// <summary>
/// Извлекает шаблоны пресета на нужном git-ref в отдельный worktree.
/// </summary>
public static class TemplateRefResolver
{
    /// <summary>Файл в корне репо генератора — признак, что найден именно он, а не чужой репо.</summary>
    private const string GeneratorMarker = "SQLFileGenerator.csproj";

    /// <summary>
    /// Корень клона (или worktree) генератора — от расположения сборки, а не от cwd: MCP-клиенты
    /// запускают сервер с cwd = каталог проекта-потребителя.
    /// </summary>
    public static string FindGeneratorRepoRoot() => FindGeneratorRepoRoot(AppContext.BaseDirectory);

    /// <summary>Подъём от startDir до ближайшего каталога с .git (папка или файл worktree).</summary>
    internal static string FindGeneratorRepoRoot(string startDir)
    {
        for (var dir = new DirectoryInfo(Path.GetFullPath(startDir)); dir != null; dir = dir.Parent)
        {
            var git = Path.Combine(dir.FullName, ".git");
            if (!Directory.Exists(git) && !File.Exists(git)) continue;
            if (File.Exists(Path.Combine(dir.FullName, GeneratorMarker)))
                return dir.FullName;
            break; // ближайший git-репо — не генератор
        }

        throw new InvalidOperationException(
            $"sqlGenerator repository not found above '{startDir}': versioned templates " +
            "(templatesRef / fromProject / --templates-ref / --from-project) need the generator to run " +
            "from a clone of its git repository. Run it from a clone, or pass an explicit templatesDir instead.");
    }

    /// <summary>
    /// Базовая директория шаблонов. Относительный путь сначала ищется от cwd (обратная
    /// совместимость), а если там его нет — от корня репо генератора.
    /// </summary>
    public static string ResolveTemplatesBaseDir(string templatesDir) =>
        ResolveTemplatesBaseDir(templatesDir, AppContext.BaseDirectory);

    internal static string ResolveTemplatesBaseDir(string templatesDir, string generatorStartDir)
    {
        var fromCwd = Path.GetFullPath(templatesDir);
        if (Path.IsPathRooted(templatesDir) || Directory.Exists(fromCwd))
            return fromCwd;

        try
        {
            var fromRepo = Path.GetFullPath(Path.Combine(FindGeneratorRepoRoot(generatorStartDir), templatesDir));
            if (Directory.Exists(fromRepo))
                return fromRepo;
        }
        catch (InvalidOperationException) { /* сборка вне клона генератора — остаёмся на cwd */ }

        return fromCwd;
    }

    /// <summary>Корень git-репо (toplevel) от стартовой директории.</summary>
    public static string FindRepoRoot(string startDir)
    {
        var r = GitRunner.Run(startDir, "rev-parse", "--show-toplevel");
        if (r.ExitCode != 0)
            throw new InvalidOperationException(
                $"Not inside a git repository: {startDir}. {r.StdErr.Trim()}");
        return r.StdOut.Trim();
    }

    /// <summary>
    /// Создаёт detached worktree на ref и возвращает обёртку с путём к templates/&lt;preset&gt;.
    /// Кидает, если ref неизвестен или подпапка пресета отсутствует в дереве ref.
    /// </summary>
    public static TemplateWorktree Materialize(string repoDir, string preset, string @ref) =>
        Materialize(repoDir, preset, @ref, GitRunner.DefaultTimeout);

    internal static TemplateWorktree Materialize(string repoDir, string preset, string @ref, TimeSpan addTimeout)
    {
        var worktreePath = Path.Combine(
            Path.GetTempPath(),
            $"sqlgen-wt-{preset}-{Guid.NewGuid():N}");

        GitRunner.GitResult add;
        try
        {
            add = GitRunner.Run(repoDir, addTimeout, "worktree", "add", "--detach", worktreePath, @ref);
        }
        catch (Exception)
        {
            // таймаут/сбой посреди add — не оставлять полусозданный worktree
            TryRemoveWorktree(repoDir, worktreePath);
            throw;
        }
        if (add.ExitCode != 0)
            throw new InvalidOperationException(
                $"git worktree add failed for ref '{@ref}': {add.StdErr.Trim()}");

        var templatesDir = Path.Combine(worktreePath, "templates", preset);
        if (!Directory.Exists(templatesDir))
        {
            TryRemoveWorktree(repoDir, worktreePath);
            throw new InvalidOperationException(
                $"Preset '{preset}' not found at ref '{@ref}' (expected templates/{preset}).");
        }

        return new TemplateWorktree(repoDir, worktreePath, templatesDir);
    }

    /// <summary>Best-effort: снять worktree (в т.ч. залоченный при прерванном add) и прибрать метаданные.</summary>
    private static void TryRemoveWorktree(string repoDir, string worktreePath)
    {
        try { GitRunner.Run(repoDir, "worktree", "remove", "--force", "--force", worktreePath); }
        catch (Exception) { /* best-effort */ }
        try { GitRunner.Run(repoDir, "worktree", "prune"); }
        catch (Exception) { /* best-effort */ }
    }
}
