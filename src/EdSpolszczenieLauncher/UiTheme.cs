using System.Drawing.Drawing2D;

namespace EdSpolszczenie;

internal static class UiTheme
{
    public static readonly Color Background = Color.FromArgb(13, 15, 19);
    public static readonly Color Surface = Color.FromArgb(22, 25, 31);
    public static readonly Color SurfaceRaised = Color.FromArgb(29, 33, 40);
    public static readonly Color Border = Color.FromArgb(47, 52, 62);
    public static readonly Color Text = Color.FromArgb(239, 241, 245);
    public static readonly Color Muted = Color.FromArgb(151, 158, 170);
    public static readonly Color Accent = Color.FromArgb(255, 122, 0);
    public static readonly Color AccentHover = Color.FromArgb(255, 145, 43);
    public static readonly Color AccentDark = Color.FromArgb(45, 31, 17);
    public static readonly Color Success = Color.FromArgb(89, 214, 141);
    public static readonly Color Danger = Color.FromArgb(255, 107, 107);

    public static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style, GraphicsUnit.Point);

    public static Font Mono(float size) => new("Cascadia Mono", size, FontStyle.Regular, GraphicsUnit.Point);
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
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(UiTheme.Border);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedRect(rect, 12);
        e.Graphics.DrawPath(pen, path);
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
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
        BackColor = UiTheme.Surface;
        ForeColor = UiTheme.Text;
        Font = UiTheme.Font(9f);
        Height = 32;
        Padding = new Padding(10, 0, 10, 0);
        Cursor = Cursors.Hand;
    }
}
