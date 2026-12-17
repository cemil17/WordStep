using WordStep.Domain.Enums;

namespace WordStep.Mobile.ViewModels;

/// <summary>
/// Presentation item for a CEFR proficiency track card on the Dashboard.
/// </summary>
public sealed record CefrLevelCardItem(
    CefrLevel Level,
    string Code,
    string Subtitle,
    int WordCount,
    int ProgressPercent,
    double ProgressRatio,
    bool IsCompleted);
