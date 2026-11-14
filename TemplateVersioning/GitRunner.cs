using System.Diagnostics;

namespace SQLFileGenerator;

/// <summary>
/// Тонкая обёртка над git CLI. Аргументы передаются через ArgumentList (без ручного экранирования).
/// </summary>
public static class GitRunner
{
    public record GitResult(int ExitCode, string StdOut, string StdErr);

    /// <summary>Сколько ждать git, прежде чем убить дерево процесса и упасть с TimeoutException.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    public static GitResult Run(string workingDir, params string[] args) =>
        Run(workingDir, DefaultTimeout, args);

    /// <summary>
    /// stdin у git всегда свой и сразу закрыт. Унаследованный stdin MCP-сервера (JSON-RPC pipe, на
    /// котором хост держит синхронное чтение) блокировал git for Windows на старте до прихода
    /// следующей строки от клиента, а клиент ждал ответа инструмента — взаимоблокировка.
    /// Таймаут — страховка от прочих зависаний (prompt, lock, внук держит stdout): дерево убивается.
    /// </summary>
    internal static GitResult Run(string workingDir, TimeSpan timeout, params string[] args)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDir,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start git process");
        p.StandardInput.Close();

        var elapsed = Stopwatch.StartNew();
        var stdoutTask = p.StandardOutput.ReadToEndAsync();
        var stderrTask = p.StandardError.ReadToEndAsync();

        // один общий дедлайн на процесс и чтение потоков (внук может держать stdout после выхода git)
        var finished = p.WaitForExit(timeout);
        if (finished)
        {
            var left = timeout - elapsed.Elapsed;
            try { finished = Task.WaitAll(new Task[] { stdoutTask, stderrTask }, left > TimeSpan.Zero ? left : TimeSpan.Zero); }
            catch (AggregateException ex)
            {
                var inner = ex.InnerException ?? ex;
                throw new InvalidOperationException(
                    $"Failed to read output of git {string.Join(' ', args)} (working dir '{workingDir}'): {inner.Message}", inner);
            }
        }

        if (!finished)
        {
            try { p.Kill(entireProcessTree: true); }
            catch (Exception) { /* уже завершился / нет доступа — ошибку всё равно бросаем ниже */ }
            throw new TimeoutException(
                $"git {string.Join(' ', args)} did not finish within {timeout.TotalSeconds:0.###} s " +
                $"(working dir '{workingDir}'); the process tree was killed.");
        }

        return new GitResult(p.ExitCode, stdoutTask.Result, stderrTask.Result);
    }
}
