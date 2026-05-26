using System;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;

            rbOrders.IsChecked = true;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (LoginWindow.CurrentUser != null)
            {
                string roleName = LoginWindow.CurrentUser.RoleId == 1 ? "Администратор" : "Менеджер";
                txtUserName.Text = LoginWindow.CurrentUser.FullName;
                txtUserRole.Text = roleName;

                if (LoginWindow.CurrentUser.RoleId == 1)
                {
                    rbAdmin.Visibility = Visibility.Visible;
                }
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }



        private void RbOrders_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new OrdersPage());
        }

        private void RbClients_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ClientsPage());
        }

        private void RbServices_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ServicesPage());
        }

        private void RbCleaners_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new CleanersPage());
        }

        private void RbReports_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new ReportsPage());
        }

        

        private void RbAdmin_Checked(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new AdminPage());
        }
        
    }
}