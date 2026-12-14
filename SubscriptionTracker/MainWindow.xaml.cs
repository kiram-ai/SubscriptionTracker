using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.EntityFrameworkCore;
using SubscriptionTracker.Data;
using SubscriptionTracker.Models;

namespace SubscriptionTracker;

public partial class MainWindow : Window
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly string[] MonthNames =
        { "янв", "фев", "мар", "апр", "май", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };
    private static readonly double[] Tilts = { -1.6, 1.2, -0.8, 1.8, -1.1, 0.9 };

    private readonly bool _ready;
    private List<Subscription> _items = new();
    private List<Category> _categories = new();

    public MainWindow()
    {
        InitializeComponent();
        using (var db = new AppDbContext())
        {
            _categories = db.Categories.ToList();
        }
        _ready = true;
        ShowTitles("мои", "подписки", "сколько уходит в месяц и что спишется на неделе");
        RenderCatalog();
        LoadData();
    }

    // ---------- Вспомогательные методы ----------

    private static string Money(decimal value) => value.ToString("N2", Ru) + " ₽";

    private static decimal MonthlyCost(Subscription s) =>
        s.Period == BillingPeriod.Monthly ? s.Price : s.Price / 12;

    // Даты списаний подписки в промежутке [from, to].
    // Дата из базы считается «якорем»: месячная подписка списывается каждый месяц
    // в тот же день, годовая – раз в год в тот же месяц и день.
    private static IEnumerable<DateTime> Occurrences(Subscription s, DateTime from, DateTime to)
    {
        DateTime month = new DateTime(from.Year, from.Month, 1);
        while (month <= to)
        {
            bool fits = s.Period == BillingPeriod.Monthly || month.Month == s.NextPaymentDate.Month;
            if (fits)
            {
                int day = Math.Min(s.NextPaymentDate.Day, DateTime.DaysInMonth(month.Year, month.Month));
                DateTime date = new DateTime(month.Year, month.Month, day);
                if (date >= from && date <= to) yield return date;
            }
            month = month.AddMonths(1);
        }
    }

    private static DateTime NextDate(Subscription s)
    {
        DateTime today = DateTime.Today;
        return Occurrences(s, today, today.AddYears(1).AddDays(1)).FirstOrDefault();
    }

    private static string DaysLeft(DateTime date)
    {
        int days = (date.Date - DateTime.Today).Days;
        if (days == 0) return "сегодня";
        if (days == 1) return "завтра";
        return "через " + days + " дн.";
    }

    private void ShowTitles(string top, string accent, string sub)
    {
        TitleTop.Text = top;
        TitleAccent.Text = accent;
        TitleSub.Text = sub;
    }

    // ---------- Загрузка и отрисовка ----------

    private void LoadData()
    {
        using (var db = new AppDbContext())
        {
            _items = db.Subscriptions.Include(s => s.Category).ToList();
        }
        RenderSubscriptions();
        RenderAnalytics();
    }

    private void RenderSubscriptions()
    {
        DateTime today = DateTime.Today;

        var rows = _items
            .Select(s => new { Sub = s, Next = NextDate(s) })
            .OrderBy(x => x.Next)
            .ToList();

        SubscriptionsList.ItemsSource = rows.Select((x, i) => new SubscriptionCard
        {
            Id = x.Sub.Id,
            Name = x.Sub.Name,
            IconBrush = Palette.Get(x.Sub.Name),
            CategoryName = x.Sub.Category?.Name ?? "Без категории",
            DateText = x.Next.ToString("dd.MM.yyyy"),
            PriceText = Money(x.Sub.Price) + " " + x.Sub.PeriodText,
            DaysLeftText = DaysLeft(x.Next),
            Tilt = Tilts[i % Tilts.Length]
        }).ToList();
        EmptyText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        decimal monthTotal = _items.Sum(MonthlyCost);
        MonthTotalText.Text = Money(monthTotal);
        YearTotalText.Text = "в год: " + Money(monthTotal * 12);
        CountText.Text = "подписок: " + _items.Count;

        var upcoming = _items
            .SelectMany(s => Occurrences(s, today, today.AddDays(7))
                .Select(d => new { Date = d, s.Name, s.Price }))
            .OrderBy(x => x.Date)
            .Select(x => x.Date.ToString("dd.MM") + " – " + x.Name + " · " + Money(x.Price))
            .ToList();
        if (upcoming.Count == 0) upcoming.Add("на ближайшей неделе списаний нет");
        UpcomingList.ItemsSource = upcoming;
    }

    private (DateTime Start, DateTime End) CurrentRange()
    {
        DateTime t = DateTime.Today;
        DateTime month = new DateTime(t.Year, t.Month, 1);
        if (PeriodNextMonth.IsChecked == true)
        {
            DateTime next = month.AddMonths(1);
            return (next, next.AddMonths(1).AddDays(-1));
        }
        if (PeriodThisYear.IsChecked == true)
            return (new DateTime(t.Year, 1, 1), new DateTime(t.Year, 12, 31));
        if (PeriodNextYear.IsChecked == true)
            return (new DateTime(t.Year + 1, 1, 1), new DateTime(t.Year + 1, 12, 31));
        return (month, month.AddMonths(1).AddDays(-1));
    }

    private void RenderAnalytics()
    {
        var range = CurrentRange();
        var perCategory = new Dictionary<string, decimal>();
        decimal total = 0;
        int payments = 0;

        foreach (var s in _items)
        {
            int n = Occurrences(s, range.Start, range.End).Count();
            if (n == 0) continue;
            decimal sum = n * s.Price;
            string cat = s.Category?.Name ?? "Без категории";
            perCategory[cat] = (perCategory.ContainsKey(cat) ? perCategory[cat] : 0) + sum;
            total += sum;
            payments += n;
        }

        PeriodTotalText.Text = Money(total);
        PeriodCountText.Text = "платежей за период: " + payments;

        var stats = perCategory
            .OrderByDescending(p => p.Value)
            .Select(p => new CategoryStat
            {
                Name = p.Key,
                Sum = p.Value,
                SumText = Money(p.Value),
                PercentText = (p.Value / total * 100).ToString("0", Ru) + "%",
                Brush = Palette.Get(p.Key)
            }).ToList();

        LegendList.ItemsSource = stats;
        NoDataText.Visibility = stats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        DonutTotalText.Text = total.ToString("N0", Ru) + " ₽";
        DrawDonut(stats, total);

        RenderBars();
    }

    // Кольцевая диаграмма: каждая категория – дуга своего цвета
    private void DrawDonut(List<CategoryStat> stats, decimal total)
    {
        DonutCanvas.Children.Clear();
        const double cx = 85, cy = 85, r = 66, thickness = 24;

        if (total <= 0 || stats.Count == 0)
        {
            var empty = new Ellipse
            {
                Width = r * 2, Height = r * 2,
                Stroke = Palette.FromHex("#E3E8F0"), StrokeThickness = thickness
            };
            Canvas.SetLeft(empty, cx - r);
            Canvas.SetTop(empty, cy - r);
            DonutCanvas.Children.Add(empty);
            return;
        }

        double angle = -90;
        foreach (var s in stats)
        {
            double sweep = (double)(s.Sum / total) * 360;

            if (sweep >= 359.9)
            {
                var ring = new Ellipse
                {
                    Width = r * 2, Height = r * 2,
                    Stroke = s.Brush, StrokeThickness = thickness
                };
                Canvas.SetLeft(ring, cx - r);
                Canvas.SetTop(ring, cy - r);
                DonutCanvas.Children.Add(ring);
                break;
            }

            double gap = (stats.Count > 1 && sweep > 4) ? 1.5 : 0;
            double a1 = (angle + gap) * Math.PI / 180;
            double a2 = (angle + sweep - gap) * Math.PI / 180;

            var figure = new PathFigure
            {
                StartPoint = new Point(cx + r * Math.Cos(a1), cy + r * Math.Sin(a1))
            };
            figure.Segments.Add(new ArcSegment(
                new Point(cx + r * Math.Cos(a2), cy + r * Math.Sin(a2)),
                new Size(r, r), 0, sweep - 2 * gap > 180, SweepDirection.Clockwise, true));
            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            DonutCanvas.Children.Add(new System.Windows.Shapes.Path
            {
                Data = geometry,
                Stroke = s.Brush,
                StrokeThickness = thickness
            });

            angle += sweep;
        }
    }

    // Столбчатая диаграмма: прогноз на 12 месяцев
    private void RenderBars()
    {
        DateTime today = DateTime.Today;
        var months = new List<(DateTime Month, decimal Sum, bool HasYearly)>();

        for (int i = 0; i < 12; i++)
        {
            DateTime start = new DateTime(today.Year, today.Month, 1).AddMonths(i);
            DateTime end = start.AddMonths(1).AddDays(-1);
            decimal sum = 0;
            bool hasYearly = false;
            foreach (var s in _items)
            {
                int n = Occurrences(s, start, end).Count();
                sum += n * s.Price;
                if (n > 0 && s.Period == BillingPeriod.Yearly) hasYearly = true;
            }
            months.Add((start, sum, hasYearly));
        }

        decimal max = months.Max(m => m.Sum);
        ChartBars.ItemsSource = months.Select(m =>
        {
            double height = max == 0 ? 0 : (double)(m.Sum / max) * 130;
            if (m.Sum > 0 && height < 4) height = 4;
            return new BarItem
            {
                Label = MonthNames[m.Month.Month - 1],
                BarHeight = height,
                Brush = Palette.FromHex(m.HasYearly ? "#FF4D6D" : "#9CC3F0"),
                Tooltip = MonthNames[m.Month.Month - 1] + " " + m.Month.Year + ": " + Money(m.Sum)
            };
        }).ToList();

        ChartTotalText.Text = "всего за 12 месяцев: " + Money(months.Sum(m => m.Sum));
    }

    private void RenderCatalog()
    {
        string query = SearchBox.Text.Trim();
        CatalogList.ItemsSource = KnownServices.All
            .Where(k => query.Length == 0 ||
                        k.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Select(k => new CatalogItem
            {
                Name = k.Name,
                IconBrush = Palette.Get(k.Name),
                CategoryName = _categories.FirstOrDefault(c => c.Id == k.CategoryId)?.Name ?? ""
            }).ToList();
    }

    // ---------- Обработчики ----------

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        PageSubscriptions.Visibility = sender == NavSubs ? Visibility.Visible : Visibility.Collapsed;
        PageAnalytics.Visibility = sender == NavAnalytics ? Visibility.Visible : Visibility.Collapsed;
        PageCatalog.Visibility = sender == NavCatalog ? Visibility.Visible : Visibility.Collapsed;
        AddTopButton.Visibility = sender == NavAnalytics ? Visibility.Collapsed : Visibility.Visible;

        if (sender == NavSubs)
            ShowTitles("мои", "подписки", "сколько уходит в месяц и что спишется на неделе");
        else if (sender == NavAnalytics)
            ShowTitles("куда уходят", "деньги", "расходы по категориям и прогноз на год");
        else
            ShowTitles("популярные", "сервисы", "выберите сервис, остальное заполнится само");
    }

    private void Period_Checked(object sender, RoutedEventArgs e)
    {
        if (_ready) RenderAnalytics();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready) RenderCatalog();
    }

    private void OpenEditor(Subscription? subscription)
    {
        var window = new SubscriptionWindow(subscription) { Owner = this };
        if (window.ShowDialog() == true) LoadData();
    }

    private void AddButton_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

    private void CatalogAdd_Click(object sender, RoutedEventArgs e)
    {
        string name = (string)((Button)sender).Tag;
        var service = KnownServices.All.First(k => k.Name == name);
        // Заготовка (Id = 0): в окне подставятся название и категория
        OpenEditor(new Subscription { Name = service.Name, CategoryId = service.CategoryId });
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        int id = (int)((Button)sender).Tag;
        Subscription? subscription;
        using (var db = new AppDbContext())
        {
            subscription = db.Subscriptions.Find(id);
        }
        if (subscription != null) OpenEditor(subscription);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        int id = (int)((Button)sender).Tag;
        using var db = new AppDbContext();
        var item = db.Subscriptions.Find(id);
        if (item == null) return;

        bool confirmed = ConfirmWindow.Show(this, "удалить подписку?",
            "Подписка «" + item.Name + "» будет удалена из списка.", "удалить");
        if (!confirmed) return;

        db.Subscriptions.Remove(item);
        db.SaveChanges();
        LoadData();
    }
}
