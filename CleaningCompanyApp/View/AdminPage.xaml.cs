using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Data;

namespace CleaningCompanyApp
{
    public partial class AdminPage : Page
    {
        private List<UserViewModel> _allUsers = new List<UserViewModel>();
        private List<UserViewModel> _filteredUsers = new List<UserViewModel>();

        public AdminPage()
        {
            InitializeComponent();
            LoadUsers();
            LoadLogs();
        }

        private void LoadUsers()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    var users = context.DIP_Users.ToList();
                    var roles = context.DIP_Roles.ToList();

                    _allUsers = users.Select(u => new UserViewModel
                    {
                        Id = u.Id,
                        FullName = u.FullName,
                        Login = u.Login,
                        RoleId = u.RoleId,
                        Role = roles.FirstOrDefault(r => r.Id == u.RoleId)?.RoleName ?? "",
                        IsActive = u.IsActive,
                        Password = u.Password
                    }).ToList();

                    _filteredUsers = _allUsers.ToList();
                    UpdateUsersDisplay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateUsersDisplay()
        {
            if (lvUsers == null) return;

            string searchText = txtSearch?.Text?.Trim().ToLower() ?? "";
            var filtered = _allUsers;

            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(u => u.FullName.ToLower().Contains(searchText) ||
                                               u.Login.ToLower().Contains(searchText)).ToList();
            }

            foreach (var user in filtered)
            {
                user.StatusText = user.IsActive ? "Активен" : "Заблокирован";
                user.StatusColor = user.IsActive ? new SolidColorBrush(Color.FromRgb(60, 160, 110)) : new SolidColorBrush(Color.FromRgb(217, 138, 122));
                user.StatusButtonText = user.IsActive ? "Заблокировать" : "Разблокировать";
                user.StatusButtonColor = user.IsActive ? new SolidColorBrush(Color.FromRgb(217, 138, 122)) : new SolidColorBrush(Color.FromRgb(60, 160, 110));
            }

            lvUsers.ItemsSource = filtered;
            txtEmptyUsers.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadLogs(string filter = "")
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    var logs = context.DIP_UserLoginLogs
                        .OrderByDescending(l => l.LoginTime)
                        .ToList();

                    var table = new DataTable();
                    table.Columns.Add("UserName", typeof(string));
                    table.Columns.Add("LoginTime", typeof(string));
                    table.Columns.Add("IPAddress", typeof(string));

                    foreach (var log in logs)
                    {
                        var user = context.DIP_Users.FirstOrDefault(u => u.Id == log.UserId);
                        string userName = user?.FullName ?? "";

                        if (!string.IsNullOrEmpty(filter) && !userName.ToLower().Contains(filter.ToLower()))
                            continue;

                        table.Rows.Add(userName, log.LoginTime?.ToString("dd.MM.yyyy HH:mm:ss") ?? "", log.IPAddress ?? "");
                    }

                    dgLogs.ItemsSource = table.DefaultView;
                    txtEmptyLogs.Visibility = table.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки логов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateUsersDisplay();
        }

        private void TxtLogFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadLogs(txtLogFilter.Text);
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserDialog();
            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private void BtnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var user = button?.Tag as UserViewModel;
            if (user == null) return;

            var result = MessageBox.Show($"Сбросить пароль пользователя \"{user.FullName}\" на \"123\"?",
                                         "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var dbUser = context.DIP_Users.Find(user.Id);
                        if (dbUser != null)
                        {
                            dbUser.Password = "123";
                            context.SaveChanges();
                            MessageBox.Show($"Пароль пользователя \"{user.FullName}\" сброшен на \"123\"",
                                           "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadUsers();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnToggleBlock_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var user = button?.Tag as UserViewModel;
            if (user == null) return;

            string action = user.IsActive ? "заблокировать" : "разблокировать";
            var result = MessageBox.Show($"Вы уверены, что хотите {action} пользователя \"{user.FullName}\"?",
                                         "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var dbUser = context.DIP_Users.Find(user.Id);
                        if (dbUser != null)
                        {
                            dbUser.IsActive = !user.IsActive;
                            context.SaveChanges();
                            LoadUsers();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var user = button?.Tag as UserViewModel;
            if (user == null) return;

            var result = MessageBox.Show($"Удалить пользователя \"{user.FullName}\"?",
                                         "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var dbUser = context.DIP_Users.Find(user.Id);
                        if (dbUser != null)
                        {
                            context.DIP_Users.Remove(dbUser);
                            context.SaveChanges();
                            LoadUsers();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    public class UserViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public int RoleId { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
        public string Password { get; set; }
        public string StatusText { get; set; }
        public Brush StatusColor { get; set; }
        public string StatusButtonText { get; set; }
        public Brush StatusButtonColor { get; set; }
    }
}