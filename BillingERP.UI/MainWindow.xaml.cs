using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WpfApplication = System.Windows.Application;

namespace BillingERP.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var serviceProvider = (IServiceProvider)WpfApplication.Current.Resources["services"];
        blazorWebView.Services = serviceProvider;
        blazorWebView.RootComponents[0].ComponentType = typeof(Components.MainLayout);
    }
}