using System.Windows;

namespace XoneUncrownedKings;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            Logger.Error("Unexpected error: " + e.Exception.Message);
            e.Handled = true;
        };
    }
}
