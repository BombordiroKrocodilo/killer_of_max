using Microsoft.Maui.Controls;

namespace Killer_Of_MAX
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            MainPage = new AppShell();
        }
    }
}