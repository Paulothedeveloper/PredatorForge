using System.Windows;

namespace PredatorForge;

public partial class BrandDialog : Window
{
    public BrandDialog(string title, string message)
    {
        InitializeComponent();
        TitleTxt.Text = title;
        MsgTxt.Text = message;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Branded modal message (replaces the Windows MessageBox).</summary>
    public static void Show(string title, string message)
        => new BrandDialog(title, message).ShowDialog();
}
