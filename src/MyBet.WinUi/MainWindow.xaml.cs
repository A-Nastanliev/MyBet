using Microsoft.UI.Xaml;
using System.IO;

namespace MyBet.WinUi;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        var db = Path.Combine(App.DataDirectory, "mybet.db");
        DataDirText.Text = $"Data folder: {App.DataDirectory}";
        DbText.Text = File.Exists(db)
            ? $"mybet.db found, {new FileInfo(db).Length:N0} bytes"
            : "mybet.db NOT found";
    }
}