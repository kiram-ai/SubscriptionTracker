using System.Windows.Media;

namespace SubscriptionTracker.Models;

public static class Palette
{
    private static readonly string[] Colors =
        { "#FF4D6D", "#4D7CFF", "#2EC4B6", "#FF9F1C", "#8E6CEF", "#17A2B8", "#E5389F", "#5C6BC0" };

    // Один и тот же текст всегда даёт один и тот же цвет
    public static Brush Get(string key)
    {
        int sum = 0;
        foreach (char c in key) sum += c;
        return FromHex(Colors[sum % Colors.Length]);
    }

    public static Brush FromHex(string hex) =>
        (Brush)new BrushConverter().ConvertFromString(hex)!;
}

// Карточка подписки в виде «полароида»
public class SubscriptionCard
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Initial => Name.Length > 0 ? Name.Substring(0, 1).ToUpper() : "?";
    public Brush IconBrush { get; set; } = Brushes.Gray;
    public string CategoryName { get; set; } = "";
    public string DateText { get; set; } = "";
    public string PriceText { get; set; } = "";
    public string DaysLeftText { get; set; } = "";
    public double Tilt { get; set; }
    public string FileName => Name.ToLower().Replace(' ', '-') + ".png";
}

public class CatalogItem
{
    public string Name { get; set; } = "";
    public string Initial => Name.Length > 0 ? Name.Substring(0, 1).ToUpper() : "?";
    public Brush IconBrush { get; set; } = Brushes.Gray;
    public string CategoryName { get; set; } = "";
}

public class BarItem
{
    public string Label { get; set; } = "";
    public double BarHeight { get; set; }
    public Brush Brush { get; set; } = Brushes.Gray;
    public string Tooltip { get; set; } = "";
}

public class CategoryStat
{
    public string Name { get; set; } = "";
    public decimal Sum { get; set; }
    public string SumText { get; set; } = "";
    public string PercentText { get; set; } = "";
    public Brush Brush { get; set; } = Brushes.Gray;
}
