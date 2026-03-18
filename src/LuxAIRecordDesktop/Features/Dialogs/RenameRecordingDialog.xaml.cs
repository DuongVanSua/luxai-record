using System.Windows;

namespace LuxAI.Record.Desktop.Features.Dialogs;

public partial class RenameRecordingDialog : Window
{
    public string NewName => txtName.Text.Trim();

    public RenameRecordingDialog(string currentName)
    {
        InitializeComponent();
        txtName.Text = currentName;
        txtName.SelectAll();
        txtName.Focus();
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            AppMessageDialog.Show(this, "LuxAI Record", "Tên không được để trống.", AppMessageDialogType.Warning);
            return;
        }

        DialogResult = true;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
