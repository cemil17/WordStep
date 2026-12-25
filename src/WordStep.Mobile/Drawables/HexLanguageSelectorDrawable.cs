using Microsoft.Maui.Graphics;

namespace WordStep.Mobile.Drawables;

public sealed record HexLanguageItem(
    string Code,
    string Label,
    string NativeName,
    string FlagSource);

public sealed class HexLanguageSelectorDrawable : IDrawable
{
    public static readonly IReadOnlyList<HexLanguageItem> DefaultLanguages = (HexLanguageItem[])
    [
        new("en", "EN", "English", "flag_gb.svg"),
        new("es", "ES", "Español", "flag_es.svg"),
        new("de", "DE", "Deutsch", "flag_de.svg"),
        new("it", "IT", "Italiano", "flag_it.svg"),
        new("fr", "FR", "Français", "flag_fr.svg"),
        new("pt", "PT", "Português", "flag_pt.svg"),
        new("tr", "TR", "Türkçe", "flag_tr.svg"),
    ];

    private readonly List<(string Code, PointF Center, float Radius)> _hitTargets = [];

    public string SelectedCode { get; set; } = "en";

    public event Action<string>? LanguageSelected;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        _hitTargets.Clear();

        float centerX = dirtyRect.Center.X;
        float centerY = dirtyRect.Center.Y;
        float minDim = Math.Min(dirtyRect.Width, dirtyRect.Height);

        float hexRadius = Math.Clamp(minDim * 0.145f, 36f, 58f);
        float ringDistance = hexRadius * 1.96f;

        HexLanguageItem selected = DefaultLanguages.FirstOrDefault(x =>
            string.Equals(x.Code, SelectedCode, StringComparison.OrdinalIgnoreCase))
            ?? DefaultLanguages[0];

        PointF centerPoint = new(centerX, centerY);
        DrawHex(canvas, centerPoint, hexRadius, selected, isSelected: true);
        _hitTargets.Add((selected.Code, centerPoint, hexRadius));

        List<HexLanguageItem> ringLanguages = DefaultLanguages
            .Where(x => !string.Equals(x.Code, selected.Code, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Start at -90° (top) so the 6 surrounding hexes form a balanced honeycomb ring.
        for (int i = 0; i < ringLanguages.Count; i++)
        {
            double angleRad = (Math.PI / 180.0) * (-90.0 + (i * 60.0));
            float x = centerX + (float)(Math.Cos(angleRad) * ringDistance);
            float y = centerY + (float)(Math.Sin(angleRad) * ringDistance);
            PointF pt = new(x, y);

            float ringRadius = hexRadius * 0.92f;
            DrawHex(canvas, pt, ringRadius, ringLanguages[i], isSelected: false);
            _hitTargets.Add((ringLanguages[i].Code, pt, ringRadius));
        }
    }

    public string? HitTest(PointF point)
    {
        foreach ((string code, PointF center, float radius) in _hitTargets)
        {
            float dx = point.X - center.X;
            float dy = point.Y - center.Y;
            if ((dx * dx) + (dy * dy) <= radius * radius * 1.08f)
            {
                return code;
            }
        }

        return null;
    }

    public bool TrySelect(PointF point)
    {
        string? code = HitTest(point);
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        SelectedCode = code.ToLowerInvariant();
        LanguageSelected?.Invoke(SelectedCode);
        return true;
    }

    private static void DrawHex(
        ICanvas canvas,
        PointF center,
        float radius,
        HexLanguageItem item,
        bool isSelected)
    {
        PathF path = CreateHexPath(center, radius);

        canvas.SaveState();

        // Subtle shadow for depth on light surface.
        canvas.SetShadow(new SizeF(0, isSelected ? 4 : 2), isSelected ? 10 : 6, Color.FromRgba(24, 39, 75, isSelected ? 42 : 18));
        canvas.FillColor = isSelected ? Color.FromArgb("#3F51B5") : Colors.White;
        canvas.FillPath(path);

        canvas.SetShadow(SizeF.Zero, 0, Colors.Transparent);
        canvas.StrokeColor = isSelected ? Color.FromArgb("#283593") : Color.FromArgb("#E2E8F0");
        canvas.StrokeSize = isSelected ? 2.5f : 1.5f;
        canvas.DrawPath(path);

        // Compact flag accent bar inside the upper hex area.
        float pillWidth = radius * 0.56f;
        float pillHeight = 7f;
        RectF flagRect = new(center.X - (pillWidth / 2f), center.Y - (radius * 0.52f), pillWidth, pillHeight);
        canvas.FillColor = ResolveFlagAccentColor(item.Code);
        canvas.FillRoundedRectangle(flagRect, 3.5f);

        canvas.FontColor = isSelected ? Colors.White : Color.FromArgb("#1E293B");
        canvas.FontSize = isSelected ? 19f : 16f;
        canvas.DrawString(
            item.Code,
            center.X - radius,
            center.Y - 14f,
            radius * 2f,
            24f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);

        canvas.FontColor = isSelected ? Color.FromArgb("#E0E7FF") : Color.FromArgb("#64748B");
        canvas.FontSize = 11f;
        canvas.DrawString(
            item.NativeName,
            center.X - radius,
            center.Y + 8f,
            radius * 2f,
            18f,
            HorizontalAlignment.Center,
            VerticalAlignment.Center);

        canvas.RestoreState();
    }

    private static PathF CreateHexPath(PointF center, float radius)
    {
        PathF path = new();
        for (int i = 0; i < 6; i++)
        {
            double angle = (Math.PI / 180.0) * ((60.0 * i) - 30.0);
            float x = center.X + (float)(Math.Cos(angle) * radius);
            float y = center.Y + (float)(Math.Sin(angle) * radius);
            if (i == 0)
            {
                path.MoveTo(x, y);
            }
            else
            {
                path.LineTo(x, y);
            }
        }

        path.Close();
        return path;
    }

    private static Color ResolveFlagAccentColor(string code) => code.ToLowerInvariant() switch
    {
        "en" => Color.FromArgb("#1D4ED8"),
        "es" => Color.FromArgb("#DC2626"),
        "de" => Color.FromArgb("#111827"),
        "it" => Color.FromArgb("#16A34A"),
        "fr" => Color.FromArgb("#2563EB"),
        "pt" => Color.FromArgb("#15803D"),
        "tr" => Color.FromArgb("#E11D48"),
        _ => Color.FromArgb("#3F51B5")
    };
}
