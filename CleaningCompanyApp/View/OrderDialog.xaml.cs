using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class OrderDialog : Window
    {
        private int? _orderId;
        private int _managerId;
        private List<ServiceItem> _services;
        private List<DIP_Clients> _clients;
        private List<DIP_Cleaners> _cleaners;

        public OrderDialog(int? orderId = null, int managerId = 0)
        {
            InitializeComponent();
            _orderId = orderId;
            _managerId = managerId;
            dpOrderDate.SelectedDate = DateTime.Today;
            LoadData();
            if (orderId.HasValue)
            {
                lblTitle.Text = "Редактирование заказа";
                LoadOrderData();
            }
        }

        private void LoadData()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    _clients = context.DIP_Clients.OrderBy(c => c.FullName).ToList();
                    cmbClient.ItemsSource = _clients;

                    var servicesFromDb = context.DIP_Services.Where(s => s.IsActive == true).ToList();
                    _services = servicesFromDb.Select(s => new ServiceItem
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Price = s.Price,
                        IsSelected = false,
                        SelectedQuantity = 1
                    }).ToList();
                    lvServices.ItemsSource = _services;

                    _cleaners = context.DIP_Cleaners.Where(c => c.IsActive == true).ToList();
                    cmbCleaner.ItemsSource = _cleaners;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrderData()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    var order = context.DIP_Orders.Find(_orderId);
                    if (order == null) return;

                    cmbClient.SelectedItem = _clients.FirstOrDefault(c => c.Id == order.ClientId);
                    txtAddress.Text = order.Address;
                    dpOrderDate.SelectedDate = order.OrderDate;

                    if (order.CleanerId.HasValue)
                    {
                        cmbCleaner.SelectedItem = _cleaners.FirstOrDefault(c => c.Id == order.CleanerId);
                    }

                    var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();
                    foreach (var os in orderServices)
                    {
                        var service = _services.FirstOrDefault(s => s.Id == os.ServiceId);
                        if (service != null)
                        {
                            service.IsSelected = true;
                            service.SelectedQuantity = os.Quantity;
                        }
                    }
                    lvServices.Items.Refresh();
                    CalculateTotal();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказа: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculateTotal()
        {
            decimal total = 0;
            foreach (var service in _services.Where(s => s.IsSelected))
            {
                total += service.Price * service.SelectedQuantity;
            }
            txtTotalSum.Text = total.ToString("N0");
        }

        private void CmbClient_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var client = cmbClient.SelectedItem as DIP_Clients;
            if (client != null)
            {
                txtAddress.Text = client.Address;
            }
        }

        private void Service_SelectionChanged(object sender, RoutedEventArgs e)
        {
            CalculateTotal();
        }

        private void DpOrderDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbCleaner.SelectedItem != null && dpOrderDate.SelectedDate.HasValue)
            {
                CheckCleanerBusy();
            }
        }

        private void CmbCleaner_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CheckCleanerBusy();
        }

        private void CheckCleanerBusy()
        {
            if (cmbCleaner.SelectedItem == null || !dpOrderDate.SelectedDate.HasValue)
            {
                txtCleanerBusy.Text = "";
                return;
            }

            var cleaner = cmbCleaner.SelectedItem as DIP_Cleaners;
            DateTime date = dpOrderDate.SelectedDate.Value.Date;

            try
            {
                using (var context = new user132_dbEntities())
                {
                    int existingCount = context.DIP_Orders
                        .Where(o => o.CleanerId == cleaner.Id && o.OrderDate == date)
                        .Where(o => o.Status != "Отменен" && o.Status != "Закрыт")
                        .Count();

                    if (existingCount > 0)
                    {
                        txtCleanerBusy.Text = "Внимание: клинер уже занят на эту дату!";
                        txtCleanerBusy.Foreground = System.Windows.Media.Brushes.Red;
                    }
                    else
                    {
                        txtCleanerBusy.Text = "Клинер свободен";
                        txtCleanerBusy.Foreground = System.Windows.Media.Brushes.Green;
                    }
                }
            }
            catch (Exception ex)
            {
                txtCleanerBusy.Text = "Ошибка проверки занятости";
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private int GetValidManagerId()
        {
            using (var context = new user132_dbEntities())
            {
                if (_managerId > 0 && context.DIP_Users.Any(u => u.Id == _managerId && u.IsActive == true))
                {
                    return _managerId;
                }

                var manager = context.DIP_Users.FirstOrDefault(u => u.IsActive == true);
                if (manager != null)
                {
                    return manager.Id;
                }

                throw new Exception("Не найден активный менеджер в системе");
            }
        }

        private void BtnAddClient_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ClientDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        _clients = context.DIP_Clients.OrderBy(c => c.FullName).ToList();
                        cmbClient.ItemsSource = _clients;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления списка клиентов: {ex.Message}", "Ошибка",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cmbClient.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Введите адрес выполнения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!dpOrderDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату выполнения!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!_services.Any(s => s.IsSelected))
            {
                MessageBox.Show("Выберите хотя бы одну услугу!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    int actualManagerId = GetValidManagerId();

                    DIP_Orders order;
                    if (_orderId.HasValue)
                    {
                        order = context.DIP_Orders.Find(_orderId);
                        if (order == null)
                        {
                            MessageBox.Show("Заказ не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var oldServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();
                        context.DIP_OrderServices.RemoveRange(oldServices);
                    }
                    else
                    {
                        order = new DIP_Orders();
                        order.Status = "Новый";
                        order.CreatedAt = DateTime.Now;
                        context.DIP_Orders.Add(order);
                    }

                    // Получение времени
                    if (TimeSpan.TryParse(txtOrderTime.Text, out TimeSpan orderTime))
                    {
                        order.OrderTime = orderTime;
                    }
                    else
                    {
                        order.OrderTime = TimeSpan.FromHours(9);
                    }

                    order.ClientId = (cmbClient.SelectedItem as DIP_Clients).Id;
                    order.Address = txtAddress.Text.Trim();
                    order.OrderDate = dpOrderDate.SelectedDate.Value.Date;
                   
                    order.ManagerId = actualManagerId;

                    var selectedCleaner = cmbCleaner.SelectedItem as DIP_Cleaners;
                    order.CleanerId = selectedCleaner?.Id;

                    context.SaveChanges();

                    foreach (var service in _services.Where(s => s.IsSelected))
                    {
                        var orderService = new DIP_OrderServices
                        {
                            OrderId = order.Id,
                            ServiceId = service.Id,
                            Quantity = service.SelectedQuantity,
                            PriceAtMoment = service.Price
                        };
                        context.DIP_OrderServices.Add(orderService);
                    }

                    context.SaveChanges();
                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += "\n\nВнутренняя ошибка: " + ex.InnerException.Message;
                    if (ex.InnerException.InnerException != null)
                    {
                        errorMessage += "\n\n" + ex.InnerException.InnerException.Message;
                    }
                }
                MessageBox.Show($"Ошибка сохранения:\n{errorMessage}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class ServiceItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public bool IsSelected { get; set; }
        public int SelectedQuantity { get; set; } = 1;
    }
}