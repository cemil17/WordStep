using Microsoft.Maui.Devices;
using WordStep.Domain.Enums;
using WordStep.Domain.Interfaces;

namespace WordStep.Infrastructure.Services;

/// <summary>
/// Wraps <see cref="HapticFeedback"/> for tactile gameplay feedback.
/// </summary>
public sealed class MauiHapticService : IHapticService
{
    public bool IsSupported
    {
        get
        {
            try
            {
                return HapticFeedback.Default.IsSupported;
            }
            catch (NotImplementedException)
            {
                return false;
            }
        }
    }

    public void Trigger(HapticFeedbackKind kind)
    {
        try
        {
            if (!HapticFeedback.Default.IsSupported)
            {
                return;
            }

            HapticFeedbackType type = kind switch
            {
                HapticFeedbackKind.Error => HapticFeedbackType.LongPress,
                _ => HapticFeedbackType.Click
            };

            HapticFeedback.Default.Perform(type);
        }
        catch (NotImplementedException)
        {
            // Reference assembly in headless test hosts does not implement platform haptics.
        }
    }
}
