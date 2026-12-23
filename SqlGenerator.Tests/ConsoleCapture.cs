using System.Text;

namespace SqlGenerator.Tests;

/// <summary>
/// Перехват Console.Out на время одного действия. Подмена Console.Out ставится один раз на процесс и раздаёт вывод по
/// потоку выполнения (AsyncLocal), поэтому тесты с перехватом идут параллельно и не видят вывода друг друга; вывод
/// потоков, запущенных внутри действия (Parallel, Task), попадает туда же.
/// </summary>
internal static class ConsoleCapture
{
    private static readonly AsyncLocal<TextWriter?> Current = new();

    static ConsoleCapture() => Console.SetOut(new Router(Console.Out));

    public static string Run(Action action)
    {
        var writer = new StringWriter();
        var previous = Current.Value;
        Current.Value = TextWriter.Synchronized(writer);
        try { action(); }
        finally { Current.Value = previous; }
        return writer.ToString();
    }

    private sealed class Router(TextWriter fallback) : TextWriter
    {
        private TextWriter Target => Current.Value ?? fallback;

        public override Encoding Encoding => fallback.Encoding;
        public override void Write(char value) => Target.Write(value);
        public override void Write(char[] buffer, int index, int count) => Target.Write(buffer, index, count);
        public override void Write(string? value) => Target.Write(value);
        public override void Flush() => Target.Flush();
    }
}
