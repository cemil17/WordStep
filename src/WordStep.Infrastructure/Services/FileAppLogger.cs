using System.Text;
using Microsoft.Maui.Storage;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.Infrastructure.Services;

public sealed class FileAppLogger : IAppLogger, IDisposable
{
    public const int RingBufferCapacity = 500;
    public const long MaxFileSizeBytes = 2L * 1024 * 1024;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _logDirectory;
    private readonly long _maxFileSizeBytes;
    private readonly Lock _bufferLock = new();
    private readonly Queue<string> _ringBuffer = new(RingBufferCapacity);
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public FileAppLogger(string? logDirectory = null, long maxFileSizeBytes = MaxFileSizeBytes)
    {
        _logDirectory = string.IsNullOrWhiteSpace(logDirectory)
            ? ResolveDefaultDirectory()
            : logDirectory;
        _maxFileSizeBytes = maxFileSizeBytes > 0 ? maxFileSizeBytes : MaxFileSizeBytes;
    }

    public void Log(AppLogLevel level, string category, string message, Exception? ex = null)
    {
        string safeCategory = string.IsNullOrWhiteSpace(category) ? "App" : category.Trim();
        string safeMessage = message ?? string.Empty;
        string entry = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] [{safeCategory}] {safeMessage}";

        if (ex is not null)
        {
            string stackSnippet = FormatShortStackTrace(ex.StackTrace);
            entry += $" | {ex.GetType().Name}: {ex.Message}";
            if (!string.IsNullOrEmpty(stackSnippet))
            {
                entry += $" | {stackSnippet}";
            }
        }

        lock (_bufferLock)
        {
            if (_ringBuffer.Count >= RingBufferCapacity)
            {
                _ringBuffer.Dequeue();
            }
            _ringBuffer.Enqueue(entry);
        }

        _ = WriteLineAsync(entry);
    }

    public IReadOnlyList<string> GetRecentLines(int maxLines = 100)
    {
        if (maxLines <= 0)
        {
            return [];
        }

        lock (_bufferLock)
        {
            return _ringBuffer.TakeLast(maxLines).ToArray();
        }
    }

    public async Task<string?> ExportLogFileAsync(CancellationToken cancellationToken = default)
    {
        string currentFile = GetLogFilePath(DateTime.UtcNow);
        if (File.Exists(currentFile))
        {
            return currentFile;
        }

        IReadOnlyList<string> lines = GetRecentLines(RingBufferCapacity);
        if (lines.Count == 0)
        {
            return null;
        }

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_logDirectory);
            await File.WriteAllLinesAsync(currentFile, lines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            return currentFile;
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task WriteLineAsync(string line)
    {
        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_logDirectory);
            string filePath = GetLogFilePath(DateTime.UtcNow);

            if (File.Exists(filePath) && new FileInfo(filePath).Length >= _maxFileSizeBytes)
            {
                string backupPath = Path.ChangeExtension(filePath, ".bak.log");
                File.Move(filePath, backupPath, overwrite: true);
                CleanupOldLogs();
            }

            await File.AppendAllTextAsync(filePath, line + Environment.NewLine, Utf8NoBom).ConfigureAwait(false);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private string GetLogFilePath(DateTime utcNow) =>
        Path.Combine(_logDirectory, $"wordstep-{utcNow:yyyyMMdd}.log");

    private void CleanupOldLogs()
    {
        DateTime cutoff = DateTime.UtcNow.AddDays(-7);
        foreach (string file in Directory.EnumerateFiles(_logDirectory, "wordstep-*.log"))
        {
            if (File.GetLastWriteTimeUtc(file) < cutoff)
            {
                File.Delete(file);
            }
        }
    }

    private static string FormatShortStackTrace(string? stackTrace)
    {
        if (string.IsNullOrWhiteSpace(stackTrace))
        {
            return string.Empty;
        }

        string[] lines = stackTrace
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(3)
            .ToArray();
        return string.Join(" <- ", lines);
    }

    private static string ResolveDefaultDirectory()
    {
        try
        {
            return Path.Combine(FileSystem.AppDataDirectory, "Logs");
        }
        catch (NotImplementedException)
        {
            return Path.Combine(Path.GetTempPath(), "WordStepLogs");
        }
    }

    public void Dispose() => _writeLock.Dispose();
}
