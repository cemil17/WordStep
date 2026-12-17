using WordStep.Domain.Enums;

namespace WordStep.Domain.Interfaces;

/// <summary>
/// Abstracts tactile haptic feedback for gameplay events.
/// </summary>
public interface IHapticService
{
    bool IsSupported { get; }

    void Trigger(HapticFeedbackKind kind);
}
