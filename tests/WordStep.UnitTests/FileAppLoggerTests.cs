using WordStep.Domain.Enums;
using WordStep.Infrastructure.Services;
using Xunit;

namespace WordStep.UnitTests;

public sealed class FileAppLoggerTests
{
    [Fact]
    public async Task RingBuffer_CapsAt500Lines_WhenOverflowed()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"ws_log_ring_{Guid.NewGuid():N}");
        try
        {
            using FileAppLogger logger = new(tempDir);
            for (int i = 0; i < 620; i++)
            {
                logger.Log(AppLogLevel.Info, "Test", $"line-{i}");
            }

            IReadOnlyList<string> recent = logger.GetRecentLines(600);
            Assert.Equal(FileAppLogger.RingBufferCapacity, recent.Count);
            Assert.Contains("line-120", recent[0], StringComparison.Ordinal);
            Assert.Contains("line-619", recent[^1], StringComparison.Ordinal);
            await Task.Delay(250);
        }
        finally
        {
            DeleteDirectorySafe(tempDir);
        }
    }

    [Fact]
    public async Task WriteLine_RotatesToBakLog_WhenExceedingMaxSize()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"ws_log_rot_{Guid.NewGuid():N}");
        try
        {
            using FileAppLogger logger = new(tempDir, maxFileSizeBytes: 256);
            for (int i = 0; i < 15; i++)
            {
                logger.Log(AppLogLevel.Warn, "ClueResolver", new string('A', 40));
            }

            await Task.Delay(300);
            string? exported = await logger.ExportLogFileAsync();
            Assert.NotNull(exported);
            string bakPath = Path.ChangeExtension(exported!, ".bak.log");
            Assert.True(File.Exists(bakPath));
        }
        finally
        {
            DeleteDirectorySafe(tempDir);
        }
    }

    [Fact]
    public void ClueResolverAndPuzzleGenerator_WarnLogs_AppearInRecentLines()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"ws_log_warn_{Guid.NewGuid():N}");
        try
        {
            using FileAppLogger logger = new(tempDir);
            logger.Log(AppLogLevel.Warn, "PuzzleGenerator", "lang=en level=A1 slot=1 Across entryId=42 reason=EmptyWordOrGridText");
            logger.Log(AppLogLevel.Warn, "ClueResolver", "lang=en level=A1 mode=Target slot=1 Across word=BOOK field=Fallback len=4");

            IReadOnlyList<string> recent = logger.GetRecentLines(100);
            Assert.Equal(2, recent.Count);
            Assert.Contains("[Warn] [PuzzleGenerator]", recent[0], StringComparison.Ordinal);
            Assert.Contains("[Warn] [ClueResolver]", recent[1], StringComparison.Ordinal);
        }
        finally
        {
            DeleteDirectorySafe(tempDir);
        }
    }

    private static void DeleteDirectorySafe(string path)
    {
        if (!Directory.Exists(path))
            return;

        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                Directory.Delete(path, recursive: true);
                return;
            }
            catch (IOException) when (attempt < 5)
            {
                Thread.Sleep(150);
            }
            catch (UnauthorizedAccessException) when (attempt < 5)
            {
                Thread.Sleep(150);
            }
        }
    }
}