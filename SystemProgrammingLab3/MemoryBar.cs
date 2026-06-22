using System.Drawing.Drawing2D;

namespace SystemProgrammingLab3;

// Диаграмму памяти я рисую самостоятельно, чтобы не подключать внешние библиотеки.
// Длина заполненной части равна отношению занятой памяти к общему объёму.
internal sealed class MemoryBar : Control
{
    private double usedFraction;
    private string caption = "";
    private string details = "";

    internal void SetValue(string title, ulong used, ulong total)
    {
        usedFraction = total == 0 ? 0 : Math.Clamp((double)used / total, 0, 1);
        caption = title;
        details = $"Использовано {FormatBytes(used)} из {FormatBytes(total)} ({usedFraction:P1})";
        Invalidate();
    }

    public MemoryBar()
    {
        DoubleBuffered = true;
        MinimumSize = new Size(360, 92);
        Height = 92;
        Margin = new Padding(0, 0, 0, 14);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var titleFont = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        using var detailsFont = new Font(Font.FontFamily, 9F);
        e.Graphics.DrawString(caption, titleFont, Brushes.Black, 0, 0);
        e.Graphics.DrawString(details, detailsFont, Brushes.DimGray, 0, 24);
        var bar = new Rectangle(0, 52, Math.Max(Width - 2, 1), 24);
        using var background = new SolidBrush(Color.FromArgb(226, 232, 240));
        using var used = new SolidBrush(Color.FromArgb(31, 111, 139));
        e.Graphics.FillRectangle(background, bar);
        e.Graphics.FillRectangle(used, new Rectangle(bar.X, bar.Y, (int)(bar.Width * usedFraction), bar.Height));
        e.Graphics.DrawRectangle(Pens.Gray, bar);
    }

    internal static string FormatBytes(ulong bytes)
    {
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:N2} {units[unit]}";
    }
}
