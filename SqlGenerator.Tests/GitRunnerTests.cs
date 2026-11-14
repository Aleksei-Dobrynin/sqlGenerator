using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using SQLFileGenerator;
using Xunit;

namespace SqlGenerator.Tests;

/// <summary>Подменяет stdin процесса — поэтому в непараллельной коллекции.</summary>
[Collection(ProcessStateCollection.Name)]
public class GitRunnerTests
{
    private const int StdInputHandle = -10;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetStdHandle(int nStdHandle, IntPtr handle);

    /// <summary>
    /// Условие MCP-сервера: stdin процесса — открытый pipe, на котором хост держит синхронное
    /// чтение (ждёт следующую JSON-RPC строку). Унаследовав такой stdin, git for Windows висел
    /// на старте до прихода следующей строки. Здесь — тот же pipe и тот же ожидающий читатель.
    /// </summary>
    private static T WithHostStdinAsPendingPipe<T>(Func<T> action)
    {
        using var writer = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable);
        using var reader = new AnonymousPipeClientStream(PipeDirection.In, writer.GetClientHandleAsString());
        var readerThread = new Thread(() =>
        {
            try { reader.ReadByte(); } catch (IOException) { /* writer закрыт */ }
        }) { IsBackground = true };

        var saved = GetStdHandle(StdInputHandle);
        Assert.True(SetStdHandle(StdInputHandle, reader.SafePipeHandle.DangerousGetHandle()));
        try
        {
            readerThread.Start();
            // best-effort: даём читателю встать в ReadFile. На очень медленной машине условие может
            // не воспроизвестись (тест пройдёт и без фикса), но ложно он не упадёт.
            Thread.Sleep(200);
            return action();
        }
        finally
        {
            SetStdHandle(StdInputHandle, saved);
            writer.WriteByte(0); // отпустить читателя
            readerThread.Join(TimeSpan.FromSeconds(5));
        }
    }

    [Fact]
    public void Run_HostStdinIsPipeWithPendingRead_GitDoesNotBlock()
    {
        if (!OperatingSystem.IsWindows()) return;

        var sw = Stopwatch.StartNew();
        var r = WithHostStdinAsPendingPipe(() =>
            GitRunner.Run(Path.GetTempPath(), TimeSpan.FromSeconds(20), "hash-object", "--stdin"));

        Assert.Equal(0, r.ExitCode);
        Assert.Equal("e69de29bb2d1d6434b8b29ae775ad8c2e48c5391", r.StdOut.Trim()); // хеш пустого blob: stdin = EOF
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void Run_ProcessExceedingTimeout_IsKilledWithTimeoutException()
    {
        var sw = Stopwatch.StartNew();
        var ex = Assert.Throws<TimeoutException>(() =>
            GitRunner.Run(Path.GetTempPath(), TimeSpan.FromSeconds(1), "-c", "alias.wait=!sleep 30", "wait"));

        Assert.Contains("did not finish within 1 s", ex.Message);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(15), $"timeout took {sw.Elapsed}");
    }

    /// <summary>
    /// Таймаут — общий дедлайн: git выходит через ~2 с, но фоновый внук держит stdout.
    /// Раздельные ожидания дали бы ~2 + 3 = 5 с, общий дедлайн — ~3 с.
    /// </summary>
    [Fact]
    public void Run_GrandchildHoldsStdout_SingleDeadlineForExitAndStreams()
    {
        var sw = Stopwatch.StartNew();
        Assert.Throws<TimeoutException>(() =>
            GitRunner.Run(Path.GetTempPath(), TimeSpan.FromSeconds(3), "-c", "alias.bg=!sleep 8 & sleep 2", "bg"));

        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(4.5), $"deadline took {sw.Elapsed}");
    }
}
