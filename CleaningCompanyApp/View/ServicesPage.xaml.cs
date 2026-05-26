using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CleaningCompanyApp
{
    public partial class ServicesPage : Page
    {
        private List<DIP_Services> _allServices = new List<DIP_Services>();
        private List<DIP_Services> _filteredServices = new List<DIP_Services>();
        private int _currentPage = 1;
        private int _itemsPerPage = 5;
        private bool _isAdmin;

        public ServicesPage()
        {
            InitializeComponent();
            _isAdmin = LoginWindow.CurrentUser?.RoleId == 1;

            if (!_isAdmin)
            {
                btnAddBorder.Visibility = Visibility.Collapsed;
            }

            LoadServices();
        }

        private void LoadServices()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    _allServices = context.DIP_Services
                        .Where(s => s.IsActive == true)
                        .OrderBy(s => s.Name)
                        .ToList() ?? new List<DIP_Services>();

                    _filteredServices = _allServices.ToList();
                    _currentPage = 1;
                    UpdateDisplay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                _allServices = new List<DIP_Services>();
                _filteredServices = new List<DIP_Services>();
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            if (_filteredServices == null)
            {
                _filteredServices = new List<DIP_Services>();
            }

            if (lvServices == null) return;

            var pagedItems = _filteredServices
                .Skip((_currentPage - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            lvServices.ItemsSource = pagedItems;

            int totalPages = _filteredServices.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredServices.Count / _itemsPerPage);

            if (txtPageInfo != null)
                txtPageInfo.Text = $"{_currentPage} / {totalPages}";

            if (btnPrev != null)
                btnPrev.IsEnabled = _currentPage > 1;

            if (btnNext != null)
                btnNext.IsEnabled = _currentPage < totalPages;

            if (txtEmpty != null)
                txtEmpty.Visibility = _filteredServices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (!_isAdmin)
            {
                HideActionButtons();
            }
        }

        private void HideActionButtons()
        {
            if (lvServices?.ItemsSource == null) return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    for (int i = 0; i < lvServices.Items.Count; i++)
                    {
                        var container = lvServices.ItemContainerGenerator.ContainerFromIndex(i) as ContentPresenter;
                        if (container != null)
                        {
                            var actionPanel = FindVisualChild<StackPanel>(container, "actionButtons");
                            if (actionPanel != null)
                            {
                                actionPanel.Visibility = Visibility.Collapsed;
                            }
                        }
                    }
                }
                catch { }
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private T FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T tChild && tChild.Name == name)
                {
                    return tChild;
                }
                var result = FindVisualChild<T>(child, name);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text;

            if (string.IsNullOrEmpty(searchText))
            {
                _filteredServices = _allServices.ToList();
                _currentPage = 1;
                UpdateDisplay();
                return;
            }

            searchText = searchText.Trim().ToLower();

            _filteredServices = _allServices.Where(s =>
                (s.Name != null && s.Name.ToLower().Contains(searchText)) ||
                (s.Category != null && s.Category.ToLower().Contains(searchText))
            ).ToList();

            _currentPage = 1;
            UpdateDisplay();
        }

        private void CmbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbCategory == null) return;

            string selectedCategory = (cmbCategory.SelectedItem as ComboBoxItem)?.Content.ToString();

            if (string.IsNullOrEmpty(selectedCategory) || selectedCategory == "Все категории")
            {
                _filteredServices = _allServices.ToList();
            }
            else
            {
                _filteredServices = _allServices.Where(s => s.Category == selectedCategory).ToList();
            }

            _currentPage = 1;
            UpdateDisplay();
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
            int totalPages = _filteredServices.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredServices.Count / _itemsPerPage);
            if (_currentPage < totalPages)
            {
                _currentPage++;
                UpdateDisplay();
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var dialog = new ServiceDialog();
            if (dialog.ShowDialog() == true)
            {
                LoadServices();
                if (txtSearch != null) txtSearch.Text = "";
                if (cmbCategory != null) cmbCategory.SelectedIndex = 0;
                _currentPage = 1;
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var button = sender as Button;
            var service = button?.Tag as DIP_Services;

            if (service != null)
            {
                var dialog = new ServiceDialog(service);
                if (dialog.ShowDialog() == true)
                {
                    LoadServices();
                    if (txtSearch != null) txtSearch.Text = "";
                    _currentPage = 1;
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var button = sender as Button;
            var service = button?.Tag as DIP_Services;

            if (service == null) return;

            var result = MessageBox.Show($"Удалить услугу \"{service.Name}\"?",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var serviceToDelete = context.DIP_Services.Find(service.Id);
                        if (serviceToDelete != null)
                        {
                            serviceToDelete.IsActive = false;
                            context.SaveChanges();
                            LoadServices();
                            if (txtSearch != null) txtSearch.Text = "";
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