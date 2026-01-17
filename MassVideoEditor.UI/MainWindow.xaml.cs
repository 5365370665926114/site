using System.Windows;

using MassVideoEditor.UI.ViewModels;

namespace MassVideoEditor.UI;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
