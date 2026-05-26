using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class ClientsPage : Page
    {
        private List<DIP_Clients> _allClients;
        private List<DIP_Clients> _filteredClients;
        private int _currentPage = 1;
        private int _itemsPerPage = 5;

        public ClientsPage()
        {
            InitializeComponent();
            LoadClients();
        }

        private void LoadClients()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    _allClients = context.DIP_Clients
                        .OrderBy(c => c.FullName)
                        .ToList();

                    _filteredClients = _allClients;
                    UpdateDisplay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateDisplay()
        {
            var pagedItems = _filteredClients
                .Skip((_currentPage - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            lvClients.ItemsSource = pagedItems;

            int totalPages = (int)Math.Ceiling((double)_filteredClients.Count / _itemsPerPage);
            txtPageInfo.Text = $"{_currentPage} / {(totalPages == 0 ? 1 : totalPages)}";

            btnPrev.IsEnabled = _currentPage > 1;
            btnNext.IsEnabled = _currentPage < totalPages;

            txtEmpty.Visibility = _filteredClients.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                _filteredClients = _allClients;
                _currentPage = 1;
                UpdateDisplay();
                return;
            }

            searchText = searchText.Trim().ToLower();
            string searchDigits = RemoveNonDigits(searchText);

            _filteredClients = _allClients.Where(c =>
            {
                bool matchName = c.FullName != null && c.FullName.ToLower().Contains(searchText);
                bool matchEmail = c.Email != null && c.Email.ToLower().Contains(searchText);

                bool matchPhone = false;
                if (!string.IsNullOrEmpty(searchDigits))
                {
                    matchPhone = c.Phone != null && RemoveNonDigits(c.Phone).Contains(searchDigits);
                }

                return matchName || matchEmail || matchPhone;
            }).ToList();

            _currentPage = 1;
            UpdateDisplay();
        }

        private string RemoveNonDigits(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return new string(input.Where(c => char.IsDigit(c)).ToArray());
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                UpdateDisplay();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            int totalPages = (int)Math.Ceiling((double)_filteredClients.Count / _itemsPerPage);
            if (_currentPage < totalPages)
            {
                _currentPage++;
                UpdateDisplay();
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ClientDialog();
            if (dialog.ShowDialog() == true)
            {
                LoadClients();
                txtSearch.Text = "";
                _currentPage = 1;
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var client = button?.Tag as DIP_Clients;

            if (client != null)
            {
                var dialog = new ClientDialog(client);
                if (dialog.ShowDialog() == true)
                {
                    LoadClients();
                    txtSearch.Text = "";
                    _currentPage = 1;
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var client = button?.Tag as DIP_Clients;

            if (client == null) return;

            var result = MessageBox.Show($"Удалить клиента \"{client.FullName}\"?",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var clientToDelete = context.DIP_Clients.Find(client.Id);
                        if (clientToDelete != null)
                        {
                            context.DIP_Clients.Remove(clientToDelete);
                            context.SaveChanges();
                            LoadClients();
                            txtSearch.Text = "";
                            _currentPage = 1;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}