using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using Megazine.ViewModel;

namespace Megazine
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainWindowViewModel vm = new MainWindowViewModel();
            DataContext = vm;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}