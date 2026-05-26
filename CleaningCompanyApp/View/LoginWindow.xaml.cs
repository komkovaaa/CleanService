using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace CleaningCompanyApp
{
    public partial class LoginWindow : Window
    {
        public static DIP_Users CurrentUser { get; private set; }

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void TxtLogin_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (txtLogin.Text == "Логин")
            {
                txtLogin.Foreground = System.Windows.Media.Brushes.Gray;
            }
            else
            {
                txtLogin.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                txtError.Text = "Введите логин и пароль!";
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    var user = context.DIP_Users
                        .FirstOrDefault(u => u.Login == login && u.Password == password);

                    if (user == null)
                    {
                        txtError.Text = "Неверный логин или пароль!";
                        return;
                    }

                    if (user.IsActive == false)
                    {
                        txtError.Text = "Учётная запись заблокирована!";
                        return;
                    }

                    CurrentUser = user;

                    // Запись лога входа
                    var loginLog = new DIP_UserLoginLogs
                    {
                        UserId = user.Id,
                        LoginTime = DateTime.Now,
                        IPAddress = GetLocalIPAddress()
                    };
                    context.DIP_UserLoginLogs.Add(loginLog);
                    context.SaveChanges();

                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Вспомогательный метод для получения IP адреса (локального)
        private string GetLocalIPAddress()
        {
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch { }
            return "127.0.0.1";
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void txtLogin_TextChanged_1(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }
    }
}