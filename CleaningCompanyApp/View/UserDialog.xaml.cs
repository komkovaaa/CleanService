using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class UserDialog : Window
    {
        public UserDialog()
        {
            InitializeComponent();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    // Проверка уникальности логина
                    if (context.DIP_Users.Any(u => u.Login == txtLogin.Text.Trim()))
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует!", "Ошибка",
                                        MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    string roleName = (cmbRole.SelectedItem as ComboBoxItem)?.Content.ToString();
                    int roleId = roleName == "Администратор" ? 1 : 2;

                    var newUser = new DIP_Users
                    {
                        FullName = txtFullName.Text.Trim(),
                        Login = txtLogin.Text.Trim(),
                        Password = "123", // Пароль по умолчанию
                        RoleId = roleId,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };
                    context.DIP_Users.Add(newUser);
                    context.SaveChanges();

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}