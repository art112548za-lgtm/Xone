using System.Windows;
using System.Windows.Controls;

namespace XoneUncrownedKings;

public partial class TweakPage : UserControl
{
    public TweakPage() { InitializeComponent(); }

    TweakPageModel? Model => DataContext as TweakPageModel;

    async void Apply_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is TweakModule m) await Engine.ApplyAsync(m);
    }

    async void Revert_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is TweakModule m) await Engine.RevertAsync(m);
    }

    async void ApplySelected_Click(object sender, RoutedEventArgs e)
    {
        if (Model != null) await Model.ApplySelectedAsync();
    }

    void Clear_Click(object sender, RoutedEventArgs e) => Model?.ClearAll();
}
