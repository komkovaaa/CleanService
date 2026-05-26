using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;
using Microsoft.Win32;

namespace CleaningCompanyApp
{
    public partial class CleanersPage : Page
    {
        private List<DIP_Cleaners> _allCleaners = new List<DIP_Cleaners>();
        private List<DIP_Cleaners> _filteredCleaners = new List<DIP_Cleaners>();
        private int _currentPage = 1;
        private int _itemsPerPage = 5;
        private bool _isAdmin;

        // Для календаря
        private DateTime _currentWeekStart = DateTime.Today;
        private List<DateTime> _weekDays = new List<DateTime>();

        public CleanersPage()
        {
            InitializeComponent();
            _isAdmin = LoginWindow.CurrentUser?.RoleId == 1;

            if (!_isAdmin)
            {
                btnAddBorder.Visibility = Visibility.Collapsed;
            }

            LoadCleaners();
            BuildCalendar();
        }

        // ========== Список клинеров ==========

        private void LoadCleaners()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    _allCleaners = context.DIP_Cleaners
                        .Where(c => c.IsActive == true)
                        .OrderBy(c => c.FullName)
                        .ToList() ?? new List<DIP_Cleaners>();

                    _filteredCleaners = _allCleaners.ToList();
                    _currentPage = 1;
                    UpdateDisplay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                _allCleaners = new List<DIP_Cleaners>();
                _filteredCleaners = new List<DIP_Cleaners>();
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            if (_filteredCleaners == null)
            {
                _filteredCleaners = new List<DIP_Cleaners>();
            }

            if (lvCleaners == null) return;

            var pagedItems = _filteredCleaners
                .Skip((_currentPage - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            lvCleaners.ItemsSource = pagedItems;

            int totalPages = _filteredCleaners.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredCleaners.Count / _itemsPerPage);

            txtPageInfo.Text = $"{_currentPage} / {totalPages}";
            btnPrev.IsEnabled = _currentPage > 1;
            btnNext.IsEnabled = _currentPage < totalPages;
            txtEmpty.Visibility = _filteredCleaners.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (!_isAdmin)
            {
                HideActionButtonsForManager();
            }
        }

        private void HideActionButtonsForManager()
        {
            if (lvCleaners?.ItemsSource == null) return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    for (int i = 0; i < lvCleaners.Items.Count; i++)
                    {
                        var container = lvCleaners.ItemContainerGenerator.ContainerFromIndex(i) as ContentPresenter;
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
                _filteredCleaners = _allCleaners.ToList();
                _currentPage = 1;
                UpdateDisplay();
                return;
            }

            searchText = searchText.Trim().ToLower();

            _filteredCleaners = _allCleaners.Where(c =>
                (c.FullName != null && c.FullName.ToLower().Contains(searchText)) ||
                (c.Phone != null && c.Phone.Contains(searchText))
            ).ToList();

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
            int totalPages = _filteredCleaners.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredCleaners.Count / _itemsPerPage);
            if (_currentPage < totalPages)
            {
                _currentPage++;
                UpdateDisplay();
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var dialog = new CleanerDialog();
            if (dialog.ShowDialog() == true)
            {
                LoadCleaners();
                BuildCalendar();
                txtSearch.Text = "";
                _currentPage = 1;
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var button = sender as Button;
            var cleaner = button?.Tag as DIP_Cleaners;

            if (cleaner != null)
            {
                var dialog = new CleanerDialog(cleaner);
                if (dialog.ShowDialog() == true)
                {
                    LoadCleaners();
                    BuildCalendar();
                    txtSearch.Text = "";
                    _currentPage = 1;
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;

            var button = sender as Button;
            var cleaner = button?.Tag as DIP_Cleaners;

            if (cleaner == null) return;

            var result = MessageBox.Show($"Удалить клинера \"{cleaner.FullName}\"?",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var cleanerToDelete = context.DIP_Cleaners.Find(cleaner.Id);
                        if (cleanerToDelete != null)
                        {
                            cleanerToDelete.IsActive = false;
                            context.SaveChanges();
                            LoadCleaners();
                            BuildCalendar();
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

        // ========== Календарь занятости ==========

        private void BuildCalendar()
        {
            if (gridSchedule == null) return;

            gridSchedule.Children.Clear();
            gridSchedule.RowDefinitions.Clear();
            gridSchedule.ColumnDefinitions.Clear();

            // Определяем дни недели: с понедельника по воскресенье
            _weekDays.Clear();
            int diff = (7 + (_currentWeekStart.DayOfWeek - DayOfWeek.Monday)) % 7;
            DateTime startOfWeek = _currentWeekStart.AddDays(-diff);

            for (int i = 0; i < 7; i++)
            {
                _weekDays.Add(startOfWeek.AddDays(i));
            }

            // Загружаем заказы на эти дни
            List<OrderScheduleItem> ordersWithDetails = new List<OrderScheduleItem>();
            using (var context = new user132_dbEntities())
            {
                DateTime startDate = _weekDays.First();
                DateTime endDate = startDate.AddDays(7);

                var orders = context.DIP_Orders
                    .Where(o => o.OrderDate >= startDate && o.OrderDate < endDate)
                    .Where(o => o.Status != "Отменен" && o.Status != "Закрыт")
                    .ToList();

                foreach (var order in orders)
                {
                    string clientName = "";
                    if (order.ClientId != 0)
                    {
                        var client = context.DIP_Clients.FirstOrDefault(c => c.Id == order.ClientId);
                        clientName = client?.FullName ?? "";
                    }

                    string orderTime = order.OrderTime?.ToString(@"hh\:mm") ?? "—";

                    ordersWithDetails.Add(new OrderScheduleItem
                    {
                        CleanerId = order.CleanerId ?? 0,
                        OrderDate = order.OrderDate,
                        Address = order.Address,
                        ClientName = clientName,
                        OrderTime = orderTime,
                        OrderId = order.Id
                    });
                }
            }

            // Заголовок недели
            txtWeekRange.Text = $"{_weekDays.First().ToString("dd.MM")} - {_weekDays.Last().ToString("dd.MM.yyyy")}";

            // Колонки
            gridSchedule.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            for (int i = 0; i < 7; i++)
            {
                gridSchedule.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }

            // Строка с заголовками дней
            gridSchedule.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var emptyHeader = new TextBlock { Text = "Клинер / День", FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 107, 138)), Padding = new Thickness(10, 8, 10, 8) };
            Grid.SetRow(emptyHeader, 0);
            Grid.SetColumn(emptyHeader, 0);
            gridSchedule.Children.Add(emptyHeader);

            for (int i = 0; i < 7; i++)
            {
                var dayBlock = new Border { Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 247, 252)), Padding = new Thickness(5, 8, 5, 8) };
                var dayText = new TextBlock
                {
                    Text = $"{_weekDays[i].ToString("ddd")}\n{_weekDays[i].ToString("dd.MM")}",
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 107, 138)),
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                dayBlock.Child = dayText;
                Grid.SetRow(dayBlock, 0);
                Grid.SetColumn(dayBlock, i + 1);
                gridSchedule.Children.Add(dayBlock);
            }

            // Получаем активных клинеров
            List<DIP_Cleaners> cleaners;
            using (var context = new user132_dbEntities())
            {
                cleaners = context.DIP_Cleaners.Where(c => c.IsActive == true).OrderBy(c => c.FullName).ToList();
            }

            // Заполняем строки клинеров
            for (int row = 0; row < cleaners.Count; row++)
            {
                gridSchedule.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                // Имя клинера
                var nameBlock = new Border { Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 253, 255)), BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 240, 248)), BorderThickness = new Thickness(0, 0, 1, 1), Padding = new Thickness(10, 12, 10, 12) };
                var nameText = new TextBlock { Text = cleaners[row].FullName, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 107, 138)) };
                nameBlock.Child = nameText;
                Grid.SetRow(nameBlock, row + 1);
                Grid.SetColumn(nameBlock, 0);
                gridSchedule.Children.Add(nameBlock);

                // Колонки для каждого дня
                for (int col = 0; col < 7; col++)
                {
                    var cell = new Border { BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 240, 248)), BorderThickness = new Thickness(0, 0, 1, 1), Background = Brushes.White };

                    var ordersOnDay = ordersWithDetails
                        .Where(o => o.CleanerId == cleaners[row].Id && o.OrderDate == _weekDays[col])
                        .ToList();

                    var stackPanel = new StackPanel { Margin = new Thickness(8, 6, 8, 6) };

                    // Сохраняем значения до создания кнопки
                    int cleanerId = cleaners[row].Id;
                    string cleanerName = cleaners[row].FullName;
                    DateTime targetDate = _weekDays[col];

                    // Кнопка печати для этого дня и этого клинера
                    var printButton = new Button
                    {
                        Content = "📄 Маршрутный лист",
                        Background = Brushes.Transparent,
                        BorderThickness = new Thickness(0),
                        Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 143, 191)),
                        Cursor = Cursors.Hand,
                        FontSize = 11,
                        Margin = new Thickness(0, 0, 0, 5),
                        Padding = new Thickness(5, 3, 5, 3),
                        HorizontalAlignment = HorizontalAlignment.Left
                    };
                    printButton.Click += (s, e) => PrintDailyRouteSheet(cleanerId, cleanerName, targetDate);

                    stackPanel.Children.Add(printButton);

                    if (ordersOnDay.Any())
                    {
                        cell.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 245, 235));

                        foreach (var order in ordersOnDay)
                        {
                            var orderText = new TextBlock
                            {
                                Text = $"{order.OrderTime} | {order.ClientName}\n{order.Address}",
                                FontSize = 11,
                                Foreground = Brushes.White,
                                TextWrapping = TextWrapping.Wrap,
                                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 143, 191)),
                                Padding = new Thickness(6, 3, 6, 3),
                                Margin = new Thickness(0, 0, 0, 4)
                            };
                            stackPanel.Children.Add(orderText);
                        }
                    }
                    else
                    {
                        cell.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 253, 255));
                        var emptyText = new TextBlock
                        {
                            Text = "Нет заказов",
                            FontSize = 10,
                            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 180, 200)),
                            Margin = new Thickness(0, 5, 0, 0)
                        };
                        stackPanel.Children.Add(emptyText);
                    }

                    cell.Child = stackPanel;
                    cell.ToolTip = ordersOnDay.Any() ? string.Join("\n", ordersOnDay.Select(o => $"{o.OrderTime} - {o.ClientName}: {o.Address}")) : "Нет заказов";

                    Grid.SetRow(cell, row + 1);
                    Grid.SetColumn(cell, col + 1);
                    gridSchedule.Children.Add(cell);
                }
            }

            txtEmptySchedule.Visibility = cleaners.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PrintDailyRouteSheet(int cleanerId, string cleanerName, DateTime targetDate)
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    var orders = context.DIP_Orders
                        .Where(o => o.CleanerId == cleanerId && o.OrderDate == targetDate)
                        .Where(o => o.Status != "Отменен" && o.Status != "Закрыт")
                        .OrderBy(o => o.OrderTime)
                        .ToList();

                    if (!orders.Any())
                    {
                        MessageBox.Show($"У клинера {cleanerName} нет заказов на {targetDate:dd.MM.yyyy}",
                                        "Нет заказов", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    using (MemoryStream ms = new MemoryStream())
                    {
                        Document doc = new Document(PageSize.A4.Rotate(), 36, 36, 54, 54);
                        PdfWriter.GetInstance(doc, ms);
                        doc.Open();

                        string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                        if (!File.Exists(fontPath))
                        {
                            fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "Arial.ttf");
                        }
                        BaseFont baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                        iTextSharp.text.Font titleFont = new iTextSharp.text.Font(baseFont, 16, iTextSharp.text.Font.BOLD);
                        iTextSharp.text.Font headingFont = new iTextSharp.text.Font(baseFont, 12, iTextSharp.text.Font.BOLD);
                        iTextSharp.text.Font normalFont = new iTextSharp.text.Font(baseFont, 10, iTextSharp.text.Font.NORMAL);
                        iTextSharp.text.Font smallFont = new iTextSharp.text.Font(baseFont, 8, iTextSharp.text.Font.NORMAL);

                        Paragraph title = new Paragraph("МАРШРУТНЫЙ ЛИСТ КЛИНЕРА", titleFont);
                        title.Alignment = Element.ALIGN_CENTER;
                        title.SpacingAfter = 10f;
                        doc.Add(title);

                        doc.Add(new Paragraph($"Клинер: {cleanerName}", headingFont));
                        doc.Add(new Paragraph($"Дата: {targetDate:dd.MM.yyyy}", normalFont));
                        doc.Add(new Paragraph($"Сформирован: {DateTime.Now:dd.MM.yyyy HH:mm}", smallFont));
                        doc.Add(new Paragraph(" "));

                        PdfPTable table = new PdfPTable(6);
                        table.WidthPercentage = 100;
                        float[] columnWidths = { 8f, 15f, 15f, 25f, 20f, 12f };
                        table.SetWidths(columnWidths);

                        string[] headers = { "Время", "Клиент", "Телефон", "Адрес", "Услуги", "Подпись клиента" };
                        foreach (string header in headers)
                        {
                            PdfPCell cell = new PdfPCell(new Phrase(header, headingFont));
                            cell.BackgroundColor = new BaseColor(230, 242, 248);
                            cell.HorizontalAlignment = Element.ALIGN_CENTER;
                            cell.Padding = 6;
                            table.AddCell(cell);
                        }

                        foreach (var order in orders)
                        {
                            var client = context.DIP_Clients.FirstOrDefault(c => c.Id == order.ClientId);
                            var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();

                            string services = string.Join(", ", orderServices.Select(os =>
                            {
                                var s = context.DIP_Services.FirstOrDefault(sv => sv.Id == os.ServiceId);
                                return $"{s?.Name} x{os.Quantity}";
                            }));

                            table.AddCell(new PdfPCell(new Phrase(order.OrderTime?.ToString(@"hh\:mm") ?? "—", normalFont)) { Padding = 5 });
                            table.AddCell(new PdfPCell(new Phrase(client?.FullName ?? "", normalFont)) { Padding = 5 });
                            table.AddCell(new PdfPCell(new Phrase(client?.Phone ?? "", normalFont)) { Padding = 5 });
                            table.AddCell(new PdfPCell(new Phrase(order.Address, normalFont)) { Padding = 5 });
                            table.AddCell(new PdfPCell(new Phrase(services, smallFont)) { Padding = 5 });
                            table.AddCell(new PdfPCell(new Phrase("_________________", normalFont)) { Padding = 5 });
                        }

                        doc.Add(table);
                        doc.Close();

                        SaveFileDialog saveDialog = new SaveFileDialog();
                        saveDialog.Filter = "PDF файл (*.pdf)|*.pdf";
                        saveDialog.FileName = $"Маршрутный_лист_{cleanerName}_{targetDate:yyyyMMdd}.pdf";

                        if (saveDialog.ShowDialog() == true)
                        {
                            File.WriteAllBytes(saveDialog.FileName, ms.ToArray());
                            MessageBox.Show($"Маршрутный лист сохранён:\n{saveDialog.FileName}", "Успех",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания маршрутного листа: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPrevWeek_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = _currentWeekStart.AddDays(-7);
            BuildCalendar();
        }

        private void BtnNextWeek_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = _currentWeekStart.AddDays(7);
            BuildCalendar();
        }

        private void BtnToday_Click(object sender, RoutedEventArgs e)
        {
            _currentWeekStart = DateTime.Today;
            BuildCalendar();
        }
    }

    public class OrderScheduleItem
    {
        public int CleanerId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Address { get; set; }
        public string ClientName { get; set; }
        public string OrderTime { get; set; }
        public int OrderId { get; set; }
    }
}