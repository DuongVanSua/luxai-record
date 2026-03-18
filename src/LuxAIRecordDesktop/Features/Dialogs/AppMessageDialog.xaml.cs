using System.Windows;
using System.Windows.Media;

namespace LuxAI.Record.Desktop.Features.Dialogs;

public enum AppMessageDialogType
{
    Info,
    Warning,
    Error,
    Question,
}

public enum AppMessageDialogButtons
{
    Ok,
    YesNo,
}

public partial class AppMessageDialog : Window
{
    public string Message { get; set; } = "";

    public AppMessageDialogType DialogType { get; set; }

    public AppMessageDialogButtons Buttons { get; set; }

    public AppMessageDialog()
    {
        InitializeComponent();
        DataContext = this;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        txtTitle.Text = Title;
        txtMessage.Text = Message;

        var (icon, backgroundBrush) = DialogType switch
        {
            AppMessageDialogType.Warning => ("!", (global::System.Windows.Media.Brush)FindResource("Orange")),
            AppMessageDialogType.Error => ("x", (global::System.Windows.Media.Brush)FindResource("Red")),
            AppMessageDialogType.Question => ("?", (global::System.Windows.Media.Brush)FindResource("Accent")),
            _ => ("i", (global::System.Windows.Media.Brush)FindResource("Blue")),
        };

        iconText.Text = icon;
        iconBorder.Background = backgroundBrush;

        if (Buttons == AppMessageDialogButtons.YesNo)
        {
            btnOk.Visibility = Visibility.Collapsed;
            btnYes.Visibility = Visibility.Visible;
            btnNo.Visibility = Visibility.Visible;
            btnNo.IsCancel = true;
        }
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void BtnYes_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void BtnNo_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    public static void Show(Window? owner, string title, string message, AppMessageDialogType type = AppMessageDialogType.Info)
    {
        var dialog = new AppMessageDialog
        {
            Owner = owner,
            Title = title,
            Message = message,
            DialogType = type,
            Buttons = AppMessageDialogButtons.Ok,
        };

        dialog.ShowDialog();
    }

    public static bool? ShowConfirm(Window? owner, string title, string message, AppMessageDialogType type = AppMessageDialogType.Question)
    {
        var dialog = new AppMessageDialog
        {
            Owner = owner,
            Title = title,
            Message = message,
            DialogType = type,
            Buttons = AppMessageDialogButtons.YesNo,
        };

        return dialog.ShowDialog();
    }
}


