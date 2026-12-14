using System.Windows;
using System.Windows.Input;

namespace SubscriptionTracker;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow(string title, string message, string okText, bool showCancel)
    {
        InitializeComponent();
        TitleText.Text = title;
        MessageText.Text = message;
        OkButton.Content = okText;
        CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;
    }

    // Удобный вызов: true, если пользователь нажал главную кнопку
    public static bool Show(Window owner, string title, string message,
                            string okText = "да", bool showCancel = true)
    {
        var window = new ConfirmWindow(title, message, okText, showCancel) { Owner = owner };
        return window.ShowDialog() == true;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }
}
