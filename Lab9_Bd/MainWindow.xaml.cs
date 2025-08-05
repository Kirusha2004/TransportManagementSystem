using System.Windows;

namespace LabBd_3
{
    public partial class MainWindow : Window
    {
        private TableWindow ownersWindow;
        private TableWindow journalWindow;
        private TableWindow employeesWindow;
        private TableWindow modelsWindow;
        private TableWindow vehiclesWindow;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void OpenOwnersWindow(object sender, RoutedEventArgs e)
        {
            if (ownersWindow == null || !ownersWindow.IsVisible)
            {
                ownersWindow = new TableWindow("Владельцы");
                ownersWindow.Closed += (s, args) => ownersWindow = null;
                ownersWindow.Show();
            }
            else
            {
                ownersWindow.Activate();
            }
        }

        private void OpenEmployeesWindow(object sender, RoutedEventArgs e)
        {
            if (employeesWindow == null || !employeesWindow.IsVisible)
            {
                employeesWindow = new TableWindow("Сотрудники");
                employeesWindow.Closed += (s, args) => employeesWindow = null;
                employeesWindow.Show();
            }
            else
            {
                employeesWindow.Activate();
            }
        }

        private void OpenModelsWindow(object sender, RoutedEventArgs e)
        {
            if (modelsWindow == null || !modelsWindow.IsVisible)
            {
                modelsWindow = new TableWindow("Модели");
                modelsWindow.Closed += (s, args) => modelsWindow = null;
                modelsWindow.Show();
            }
            else
            {
                modelsWindow.Activate();
            }
        }

        private void OpenVehiclesWindow(object sender, RoutedEventArgs e)
        {
            if (vehiclesWindow == null || !vehiclesWindow.IsVisible)
            {
                vehiclesWindow = new TableWindow("Транспортные_средства");
                vehiclesWindow.Closed += (s, args) => vehiclesWindow = null;
                vehiclesWindow.Show();
            }
            else
            {
                vehiclesWindow.Activate();
            }
        }

        private void OpenJournalWindow(object sender, RoutedEventArgs e)
        {
            if (journalWindow == null || !journalWindow.IsVisible)
            {
                journalWindow = new TableWindow("Журнал");
                journalWindow.Closed += (s, args) => journalWindow = null;
                journalWindow.Show();
            }
            else
            {
                journalWindow.Activate();
            }
        }
    }
}