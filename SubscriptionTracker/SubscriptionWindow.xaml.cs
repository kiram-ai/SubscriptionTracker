using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SubscriptionTracker.Data;
using SubscriptionTracker.Models;

namespace SubscriptionTracker;

public partial class SubscriptionWindow : Window
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private readonly int _id;
    private readonly bool _loading = true;

    // subscription == null или Id == 0 – новая подписка (можно передать заготовку с названием и категорией)
    public SubscriptionWindow(Subscription? subscription)
    {
        InitializeComponent();

        List<Category> categories;
        using (var db = new AppDbContext())
        {
            categories = db.Categories.ToList();
        }

        // Категории – кнопки-«таблетки», по умолчанию ничего не выбрано
        foreach (var c in categories)
        {
            CategoryPanel.Children.Add(new RadioButton
            {
                Content = c.Name,
                Tag = c.Id,
                GroupName = "category",
                Style = (Style)FindResource("TabChip")
            });
        }

        ChipsList.ItemsSource = KnownServices.All;
        DateCalendar.SelectedDateChanged += (s, e) =>
        {
            UpdateDateButton();
            DatePopup.IsOpen = false;
        };

        bool isNew = subscription == null || subscription.Id == 0;
        HeaderText.Text = isNew ? "новая подписка" : "изменение подписки";
        FileText.Text = isNew ? "новая-подписка.exe" : "изменение-подписки.exe";
        Title = HeaderText.Text;
        _id = isNew ? 0 : subscription!.Id;

        DateTime date = DateTime.Today;
        if (subscription != null)
        {
            NameBox.Text = subscription.Name;
            SelectCategory(subscription.CategoryId);
            if (!isNew)
            {
                PriceBox.Text = subscription.Price.ToString("0.##", Ru);
                if (subscription.Period == BillingPeriod.Yearly) YearlyRadio.IsChecked = true;
                else MonthlyRadio.IsChecked = true;
                date = subscription.NextPaymentDate;
            }
        }

        DateCalendar.SelectedDate = date;
        UpdateDateButton();
        _loading = false;
    }

    private void SelectCategory(int id)
    {
        foreach (var rb in CategoryPanel.Children.OfType<RadioButton>())
        {
            if ((int)rb.Tag == id) rb.IsChecked = true;
        }
    }

    private void UpdateDateButton()
    {
        DateButton.Content = DateCalendar.SelectedDate.ToString("d MMMM yyyy", Ru);
    }

    private void DateButton_Click(object sender, RoutedEventArgs e)
    {
        DatePopup.IsOpen = true;
    }

    // Подсказки фильтруются по тексту; если название совпало с каталогом – категория выбирается сама
    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (ChipsList == null) return;
        string query = NameBox.Text.Trim();

        ChipsList.ItemsSource = KnownServices.All
            .Where(k => query.Length == 0 ||
                        k.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (_loading) return;
        var exact = KnownServices.All.FirstOrDefault(k =>
            string.Equals(k.Name, query, StringComparison.CurrentCultureIgnoreCase));
        if (exact != null) SelectCategory(exact.CategoryId);
    }

    private void Chip_Click(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is KnownService service)
        {
            NameBox.Text = service.Name;
            NameBox.CaretIndex = NameBox.Text.Length;
            SelectCategory(service.CategoryId);
        }
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void Warn(string message)
    {
        ConfirmWindow.Show(this, "проверьте данные", message, "понятно", false);
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        string name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            Warn("Введите название сервиса.");
            return;
        }

        var category = CategoryPanel.Children.OfType<RadioButton>().FirstOrDefault(r => r.IsChecked == true);
        if (category == null)
        {
            Warn("Выберите категорию подписки.");
            return;
        }

        string priceText = PriceBox.Text.Trim().Replace('.', ',');
        if (!decimal.TryParse(priceText, NumberStyles.Number, Ru, out decimal price) || price <= 0)
        {
            Warn("Введите стоимость числом больше нуля.");
            return;
        }

        using var db = new AppDbContext();
        Subscription item;
        if (_id == 0)
        {
            item = new Subscription();
            db.Subscriptions.Add(item);
        }
        else
        {
            item = db.Subscriptions.Find(_id)!;
        }

        item.Name = name;
        item.Price = price;
        item.CategoryId = (int)category.Tag;
        item.Period = YearlyRadio.IsChecked == true ? BillingPeriod.Yearly : BillingPeriod.Monthly;
        item.NextPaymentDate = DateCalendar.SelectedDate;

        db.SaveChanges();
        DialogResult = true;
    }
}
