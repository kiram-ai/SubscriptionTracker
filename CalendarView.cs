using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SubscriptionTracker;

// Собственный календарь в стиле приложения
public class CalendarView : UserControl
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly string[] Weekdays = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

    private DateTime _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _selected = DateTime.Today;
    private readonly TextBlock _title = new TextBlock();
    private readonly UniformGrid _days = new UniformGrid { Columns = 7 };

    public event EventHandler? SelectedDateChanged;

    public DateTime SelectedDate
    {
        get => _selected;
        set
        {
            _selected = value.Date;
            _month = new DateTime(value.Year, value.Month, 1);
            Render();
        }
    }

    private static Brush B(string key) => (Brush)Application.Current.FindResource(key);

    public CalendarView()
    {
        var root = new StackPanel();

        var header = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconStyle = (Style)Application.Current.FindResource("IconButton");
        var prev = new Button { Content = "\uE76B", Style = iconStyle };
        prev.Click += (s, e) => { _month = _month.AddMonths(-1); Render(); };
        var next = new Button { Content = "\uE76C", Style = iconStyle };
        next.Click += (s, e) => { _month = _month.AddMonths(1); Render(); };
        Grid.SetColumn(next, 2);

        _title.FontSize = 16;
        _title.FontWeight = FontWeights.Bold;
        _title.Foreground = B("TextMainBrush");
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        _title.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_title, 1);

        header.Children.Add(prev);
        header.Children.Add(_title);
        header.Children.Add(next);

        var week = new UniformGrid { Columns = 7 };
        foreach (string d in Weekdays)
        {
            week.Children.Add(new TextBlock
            {
                Text = d,
                FontSize = 12,
                Foreground = B("TextMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            });
        }

        root.Children.Add(header);
        root.Children.Add(week);
        root.Children.Add(_days);
        Content = root;
        Render();
    }

    private void Render()
    {
        string title = _month.ToString("MMMM yyyy", Ru);
        _title.Text = char.ToUpper(title[0]) + title.Substring(1);

        _days.Children.Clear();
        int offset = ((int)_month.DayOfWeek + 6) % 7; // неделя начинается с понедельника
        for (int i = 0; i < offset; i++)
            _days.Children.Add(new Border { Height = 38 });

        int count = DateTime.DaysInMonth(_month.Year, _month.Month);
        for (int day = 1; day <= count; day++)
        {
            DateTime date = new DateTime(_month.Year, _month.Month, day);
            bool selected = date == _selected;
            bool today = date == DateTime.Today;

            var text = new TextBlock
            {
                Text = day.ToString(),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = selected ? FontWeights.Bold : FontWeights.Normal,
                Foreground = selected ? Brushes.White : B("TextMainBrush")
            };

            var cell = new Border
            {
                Width = 36,
                Height = 36,
                Margin = new Thickness(1),
                CornerRadius = new CornerRadius(18),
                BorderThickness = new Thickness(1.5),
                BorderBrush = (today && !selected) ? B("AccentBrush") : Brushes.Transparent,
                Background = selected ? B("AccentBrush") : Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = text
            };

            if (!selected)
            {
                cell.MouseEnter += (s, e) => cell.Background = B("AccentSoftBrush");
                cell.MouseLeave += (s, e) => cell.Background = Brushes.Transparent;
            }

            cell.MouseLeftButtonUp += (s, e) =>
            {
                _selected = date;
                Render();
                SelectedDateChanged?.Invoke(this, EventArgs.Empty);
            };

            _days.Children.Add(cell);
        }
    }
}