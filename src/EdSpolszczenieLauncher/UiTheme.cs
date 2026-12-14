using System.Drawing.Drawing2D;

namespace EdSpolszczenie;

internal static class UiTheme
{
    public static readonly Color Background = Color.FromArgb(4, 6, 9);
    public static readonly Color Surface = Color.FromArgb(9, 13, 18);
    public static readonly Color SurfaceRaised = Color.FromArgb(16, 22, 29);
    public static readonly Color Border = Color.FromArgb(40, 49, 59);
    public static readonly Color Text = Color.FromArgb(241, 243, 246);
    public static readonly Color Muted = Color.FromArgb(142, 153, 164);
    public static readonly Color Accent = Color.FromArgb(202, 174, 121);
    public static readonly Color AccentHover = Color.FromArgb(226, 199, 148);
    public static readonly Color AccentDark = Color.FromArgb(34, 30, 22);
    public static readonly Color Blue = Color.FromArgb(59, 158, 232);
    public static readonly Color Success = Color.FromArgb(102, 211, 158);
    public static readonly Color Danger = Color.FromArgb(255, 107, 107);

    public static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style, GraphicsUnit.Point);

    public static Font Display(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Light", size, style, GraphicsUnit.Point);

    public static Font Mono(float size) => new("Cascadia Mono", size, FontStyle.Regular, GraphicsUnit.Point);
}

internal sealed class StarFieldPanel : Panel
{
    public StarFieldPanel()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.Background;
        ResizeRedraw = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var bounds = ClientRectangle;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        using (var gradient = new LinearGradientBrush(bounds,
                   Color.FromArgb(6, 9, 14),
                   Color.FromArgb(9, 18, 28),
                   LinearGradientMode.Vertical))
        {
            e.Graphics.FillRectangle(gradient, bounds);
        }

        var random = new Random(4172);
        for (var i = 0; i < 190; i++)
        {
            var x = random.Next(bounds.Width);
            var y = random.Next(bounds.Height);
            var size = random.Next(1, 3);
            var alpha = random.Next(35, 165);
            using var star = new SolidBrush(Color.FromArgb(alpha, 216, 225, 238));
            e.Graphics.FillEllipse(star, x, y, size, size);
        }

        using var nebula = new SolidBrush(Color.FromArgb(12, 58, 104, 137));
        e.Graphics.FillEllipse(nebula, bounds.Width / 2, -bounds.Height / 3,
            bounds.Width, bounds.Height);
    }
}

internal sealed class EliteLogoPanel : Control
{
    public EliteLogoPanel()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.Background;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        var cx = Width / 2f;
        var top = 12f;

        using (var white = new SolidBrush(UiTheme.Text))
        {
            var leftWing = new[]
            {
                new PointF(cx - 8, top + 20),
                new PointF(cx - 86, top + 32),
                new PointF(cx - 58, top + 62),
                new PointF(cx - 20, top + 52)
            };
            var rightWing = new[]
            {
                new PointF(cx + 8, top + 20),
                new PointF(cx + 86, top + 32),
                new PointF(cx + 58, top + 62),
                new PointF(cx + 20, top + 52)
            };
            var body = new[]
            {
                new PointF(cx, top + 10),
                new PointF(cx + 15, top + 38),
                new PointF(cx, top + 72),
                new PointF(cx - 15, top + 38)
            };
            e.Graphics.FillPolygon(white, leftWing);
            e.Graphics.FillPolygon(white, rightWing);
            e.Graphics.FillPolygon(white, body);
        }

        using (var accent = new Pen(UiTheme.Accent, 1f))
        {
            e.Graphics.DrawLine(accent, cx - 84, top + 76, cx + 84, top + 76);
        }

        using var display = UiTheme.Display(33f);
        using var small = UiTheme.Font(13f, FontStyle.Regular);
        using var label = UiTheme.Font(8.5f, FontStyle.Bold);
        using var textBrush = new SolidBrush(UiTheme.Text);
        using var mutedBrush = new SolidBrush(UiTheme.Accent);

        DrawSpaced(e.Graphics, "ELITE", display, textBrush, cx, top + 88, 3f);
        DrawSpaced(e.Graphics, "DANGEROUS", small, mutedBrush, cx, top + 137, 5.5f);

        var title = "SPOLSZCZENIE";
        var titleSize = e.Graphics.MeasureString(title, label);
        e.Graphics.DrawString(title, label, mutedBrush,
            cx - titleSize.Width / 2, top + 170);
    }

    private static void DrawSpaced(Graphics graphics, string text, Font font, Brush brush,
        float centerX, float y, float spacing)
    {
        var widths = text.Select(character => graphics.MeasureString(character.ToString(), font).Width + spacing).ToArray();
        var total = widths.Sum() - spacing;
        var x = centerX - total / 2;

        for (var i = 0; i < text.Length; i++)
        {
            graphics.DrawString(text[i].ToString(), font, brush, x, y);
            x += widths[i];
        }
    }
}

internal sealed class HeroBannerPanel : Control
{
    public HeroBannerPanel()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.Surface;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var background = new LinearGradientBrush(ClientRectangle,
                   Color.FromArgb(11, 19, 27), Color.FromArgb(7, 10, 15),
                   LinearGradientMode.Horizontal))
        {
            e.Graphics.FillRectangle(background, ClientRectangle);
        }

        var random = new Random(905);
        using (var star = new SolidBrush(Color.FromArgb(110, 203, 218, 235)))
        {
            for (var i = 0; i < 90; i++)
            {
                var x = random.Next(Math.Max(1, Width));
                var y = random.Next(Math.Max(1, Height));
                e.Graphics.FillEllipse(star, x, y, 1, 1);
            }
        }

        var planet = new Rectangle(Width - 235, 22, 190, 190);
        using (var glow = new SolidBrush(Color.FromArgb(22, 74, 156, 204)))
        {
            e.Graphics.FillEllipse(glow, planet.X - 16, planet.Y - 16, planet.Width + 32, planet.Height + 32);
        }

        using (var planetBrush = new LinearGradientBrush(planet,
                   Color.FromArgb(52, 126, 160), Color.FromArgb(8, 22, 38),
                   LinearGradientMode.ForwardDiagonal))
        {
            e.Graphics.FillEllipse(planetBrush, planet);
        }

        using (var ring = new Pen(Color.FromArgb(94, 154, 185), 1.4f))
        {
            e.Graphics.DrawArc(ring, planet.X - 38, planet.Y + 52, planet.Width + 76, 56, 200, 140);
        }

        using (var border = new Pen(UiTheme.Border))
        {
            e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }

        using var title = UiTheme.Font(14f, FontStyle.Bold);
        using var subtitle = UiTheme.Font(8.5f);
        using var badge = UiTheme.Font(7f, FontStyle.Bold);
        using var white = new SolidBrush(UiTheme.Text);
        using var muted = new SolidBrush(UiTheme.Muted);
        using var accent = new SolidBrush(UiTheme.Accent);

        e.Graphics.DrawString("POLSKI INTERFEJS W GRZE", title, white, 22, 24);
        e.Graphics.DrawString("Menu, opcje i wspólne przyciski. Pełna czcionka gry, bez zamiany fontów.", subtitle, muted, 22, 53);
        e.Graphics.DrawString("225 TEKSTÓW   ·   5 PLIKÓW   ·   KOPIA ZAPASOWA", badge, accent, 22, 78);
    }
}

internal sealed class CardPanel : Panel
{
    public CardPanel()
    {
        BackColor = UiTheme.Surface;
        Padding = new Padding(18);
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(UiTheme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

internal sealed class EliteButton : Button
{
    public EliteButton(string text, bool primary = true)
    {
        Primary = primary;
        Text = text.ToUpperInvariant();
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = primary ? 0 : 1;
        FlatAppearance.BorderColor = UiTheme.Accent;
        UseVisualStyleBackColor = false;
        Height = 48;
        Cursor = Cursors.Hand;
        Font = UiTheme.Font(primary ? 10f : 9f, primary ? FontStyle.Bold : FontStyle.Regular);
        BackColor = primary ? UiTheme.Accent : UiTheme.Surface;
        ForeColor = primary ? Color.FromArgb(22, 20, 15) : UiTheme.Text;
        Padding = new Padding(10, 0, 10, 0);
    }

    public bool Primary { get; }

    protected override void OnMouseEnter(EventArgs e)
    {
        BackColor = Primary ? UiTheme.AccentHover : UiTheme.SurfaceRaised;
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        BackColor = Primary ? UiTheme.Accent : UiTheme.Surface;
        base.OnMouseLeave(e);
    }
}

internal sealed class GhostButton : Button
{
    public GhostButton(string text)
    {
        Text = text;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderColor = UiTheme.Border;
        FlatAppearance.BorderSize = 1;
        UseVisualStyleBackColor = false;
        BackColor = UiTheme.Surface;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9f);
        Height = 32;
        Padding = new Padding(10, 0, 10, 0);
        Cursor = Cursors.Hand;
        MouseEnter += (_, _) => BackColor = UiTheme.SurfaceRaised;
        MouseLeave += (_, _) => BackColor = UiTheme.Surface;
    }
}
