using WordStep.Domain.Enums;

namespace WordStep.Domain.Interfaces;

public interface IAppLogger
{
    void Log(AppLogLevel level, string category, string message, Exception? ex = null);
    IReadOnlyList<string> GetRecentLines(int maxLines = 100);
    Task<string?> ExportLogFileAsync(CancellationToken cancellationToken = default);
}
