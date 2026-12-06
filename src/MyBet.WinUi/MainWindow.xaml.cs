using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using MyBet.WinUi.Services;
using System.IO;

namespace MyBet.WinUi;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;

        App.Host.Services.GetRequiredService<FolderPickerService>().Attach(AppWindow.Id);
        App.Host.Services.GetRequiredService<ImagePickerService>().Attach(AppWindow.Id);
        App.Host.Services.GetRequiredService<DialogService>().Attach(this);
    }
}