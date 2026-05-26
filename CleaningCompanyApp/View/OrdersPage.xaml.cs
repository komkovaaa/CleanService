using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Microsoft.Win32;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;
using System.Diagnostics;

namespace CleaningCompanyApp
{
    public partial class OrdersPage : Page
    {
        private List<OrderViewModel> _allOrders = new List<OrderViewModel>();
        private List<OrderViewModel> _filteredOrders = new List<OrderViewModel>();
        private int _currentPage = 1;
        private int _itemsPerPage = 5;

        public OrdersPage()
        {
            InitializeComponent();
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    // Загружаем ВСЕ заказы, включая отмененные (для фильтра)
                    var orders = context.DIP_Orders
                        .OrderByDescending(o => o.OrderDate)
                        .ToList();

                    _allOrders = new List<OrderViewModel>();
                    foreach (var order in orders)
                    {
                        var client = context.DIP_Clients.FirstOrDefault(c => c.Id == order.ClientId);
                        var cleaner = context.DIP_Cleaners.FirstOrDefault(c => c.Id == order.CleanerId);
                        var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();

                        var servicesList = new List<string>();
                        decimal totalSum = 0;
                        foreach (var os in orderServices)
                        {
                            var service = context.DIP_Services.FirstOrDefault(s => s.Id == os.ServiceId);
                            if (service != null)
                            {
                                servicesList.Add($"{service.Name} x{os.Quantity}");
                                totalSum += os.PriceAtMoment * os.Quantity;
                            }
                        }

                        _allOrders.Add(new OrderViewModel
                        {
                            Id = order.Id,
                            ClientName = client?.FullName ?? "",
                            OrderDate = order.OrderDate,
                            Address = order.Address,
                            Status = order.Status,
                            CleanerName = cleaner?.FullName ?? "Не назначен",
                            ServicesSummary = string.Join(", ", servicesList),
                            TotalSum = totalSum,
                            StatusBrush = GetStatusBrush(order.Status),
                            StatusColorDark = GetStatusDarkBrush(order.Status)
                        });
                    }

                    // При старте показываем все заказы КРОМЕ отмененных
                    _filteredOrders = _allOrders.Where(o => o.Status != "Отменен").ToList();
                    ApplyFilters();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                _allOrders = new List<OrderViewModel>();
                _filteredOrders = new List<OrderViewModel>();
                UpdateDisplay();
            }
        }

        private SolidColorBrush GetStatusBrush(string status)
        {
            switch (status)
            {
                case "Новый": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 250, 235));  // Мягкий кремовый
                case "В работе": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(230, 244, 255)); // Светло-голубой
                case "Выполнен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(230, 255, 235)); // Мятный
                case "Оплачен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(235, 255, 225)); // Светло-зеленый
                case "Закрыт": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(240, 240, 245)); // Светло-серый
                case "Отменен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(250, 240, 240)); // Бледно-розовый
                default: return new SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 248, 240));
            }
        }

        private SolidColorBrush GetStatusDarkBrush(string status)
        {
            switch (status)
            {
                case "Новый": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 180, 80));    // Мягкая горчица
                case "В работе": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 130, 200)); // Приятный голубой
                case "Выполнен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 160, 110)); // Спокойный зеленый
                case "Оплачен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(50, 170, 70));   // Яркий зеленый
                case "Закрыт": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(110, 110, 130));  // Серый
                case "Отменен": return new SolidColorBrush(System.Windows.Media.Color.FromRgb(180, 100, 100)); // Приглушенный красный
                default: return new SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 150, 100));
            }
        }

        private void StatusBorder_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Проверяем, что это двойной щелчок
            if (e.ClickCount == 2)
            {
                var border = sender as Border;
                var order = border?.DataContext as OrderViewModel;
                if (order != null)
                {
                    var dialog = new ChangeStatusDialog(order.Id, order.Status);
                    if (dialog.ShowDialog() == true)
                    {
                        LoadOrders();
                    }
                }
            }
        }

        private void ApplyFilters()
        {
            var query = _allOrders.AsEnumerable();

            // Поиск
            string search = txtSearch.Text?.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(o => o.ClientName.ToLower().Contains(search) ||
                                         o.Address.ToLower().Contains(search));
            }

            // Фильтр по статусу
            if (cmbStatusFilter?.SelectedItem != null)
            {
                string status = (cmbStatusFilter.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (status != null && status != "Все статусы")
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            // Фильтр по дате
            if (dpDateFilter != null && dpDateFilter.SelectedDate.HasValue)
            {
                DateTime date = dpDateFilter.SelectedDate.Value.Date;
                query = query.Where(o => o.OrderDate.Date == date);
            }

            _filteredOrders = query.ToList();
            _currentPage = 1;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (_filteredOrders == null) _filteredOrders = new List<OrderViewModel>();
            if (lvOrders == null) return;

            var pagedItems = _filteredOrders
                .Skip((_currentPage - 1) * _itemsPerPage)
                .Take(_itemsPerPage)
                .ToList();

            lvOrders.ItemsSource = pagedItems;

            int totalPages = _filteredOrders.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredOrders.Count / _itemsPerPage);
            txtPageInfo.Text = $"{_currentPage} / {totalPages}";
            btnPrev.IsEnabled = _currentPage > 1;
            btnNext.IsEnabled = _currentPage < totalPages;
            txtEmpty.Visibility = _filteredOrders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void CmbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void DpDateFilter_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void BtnClearDate_Click(object sender, RoutedEventArgs e)
        {
            dpDateFilter.SelectedDate = null;
            ApplyFilters();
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
            int totalPages = _filteredOrders.Count == 0 ? 1 : (int)Math.Ceiling((double)_filteredOrders.Count / _itemsPerPage);
            if (_currentPage < totalPages)
            {
                _currentPage++;
                UpdateDisplay();
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            int managerId = GetCurrentManagerId();
            var dialog = new OrderDialog(null, managerId);
            if (dialog.ShowDialog() == true)
            {
                LoadOrders();
                ClearFilters();
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.Tag as OrderViewModel;
            if (order != null)
            {
                int managerId = GetCurrentManagerId();
                var dialog = new OrderDialog(order.Id, managerId);
                if (dialog.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.Tag as OrderViewModel;
            if (order == null) return;

            var result = MessageBox.Show($"Отменить заказ #{order.Id} для {order.ClientName}?",
                                         "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (var context = new user132_dbEntities())
                    {
                        var orderToDelete = context.DIP_Orders.Find(order.Id);
                        if (orderToDelete != null)
                        {
                            orderToDelete.Status = "Отменен";
                            context.SaveChanges();
                            LoadOrders();
                            ClearFilters();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void BtnChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.Tag as OrderViewModel;
            if (order == null) return;

            var dialog = new ChangeStatusDialog(order.Id, order.Status);
            if (dialog.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void SaveContractToPdf(OrderViewModel order)
        {
            try
            {
                using (var context = new user132_dbEntities())
                {
                    var dbOrder = context.DIP_Orders.FirstOrDefault(o => o.Id == order.Id);
                    if (dbOrder == null) return;

                    var client = context.DIP_Clients.FirstOrDefault(c => c.Id == dbOrder.ClientId);
                    var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == dbOrder.Id).ToList();

                    if (client == null)
                    {
                        MessageBox.Show("Не удалось найти данные клиента для формирования договора.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    decimal totalSum = 0;
                    var servicesList = new List<string>();
                    foreach (var os in orderServices)
                    {
                        var service = context.DIP_Services.FirstOrDefault(s => s.Id == os.ServiceId);
                        if (service != null)
                        {
                            decimal serviceSum = service.Price * os.Quantity;
                            totalSum += serviceSum;
                            servicesList.Add($"- {service.Name}: {serviceSum:N0} руб. (x{os.Quantity})");
                        }
                    }

                    if (servicesList.Count == 0)
                    {
                        MessageBox.Show("Не удалось найти услуги для формирования договора.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    using (MemoryStream ms = new MemoryStream())
                    {
                        Document doc = new Document(PageSize.A4, 36, 36, 54, 54);
                        PdfWriter.GetInstance(doc, ms);
                        doc.Open();

                        // Шрифт с поддержкой кириллицы
                        string fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                        if (!File.Exists(fontPath))
                        {
                            fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "Arial.ttf");
                        }
                        BaseFont baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.NOT_EMBEDDED);
                        iTextSharp.text.Font titleFont = new iTextSharp.text.Font(baseFont, 18, iTextSharp.text.Font.BOLD);
                        iTextSharp.text.Font headingFont = new iTextSharp.text.Font(baseFont, 12, iTextSharp.text.Font.BOLD);
                        iTextSharp.text.Font normalFont = new iTextSharp.text.Font(baseFont, 10, iTextSharp.text.Font.NORMAL);
                        iTextSharp.text.Font boldFont = new iTextSharp.text.Font(baseFont, 10, iTextSharp.text.Font.BOLD);

                        // 1. Заголовок
                        Paragraph title = new Paragraph("ДОГОВОР ВОЗМЕЗДНОГО ОКАЗАНИЯ УСЛУГ № " + dbOrder.Id, titleFont);
                        title.Alignment = Element.ALIGN_CENTER;
                        title.SpacingAfter = 20f;
                        doc.Add(title);

                        // 2. Место и дата
                        doc.Add(new Paragraph($"г. Ярославль                                  {DateTime.Now:dd.MM.yyyy}", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 3. Преамбула
                        doc.Add(new Paragraph($"ИНДИВИДУАЛЬНЫЙ ПРЕДПРИНИМАТЕЛЬ Комкова Анастасия Андреевна, действующий на основании Свидетельства о государственной регистрации, именуемый в дальнейшем «Исполнитель», с одной стороны, и {client.FullName}, зарегистрированный(ая) по адресу: {client.Address ?? "___________________"}, именуемый в дальнейшем «Заказчик», с другой стороны, заключили настоящий Договор о нижеследующем:", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 4. Предмет договора
                        doc.Add(new Paragraph("1. ПРЕДМЕТ ДОГОВОРА", headingFont));
                        doc.Add(new Paragraph("1.1. Исполнитель обязуется оказать услуги по уборке (далее – Услуги) в соответствии с Заказом, а Заказчик обязуется принять и оплатить эти Услуги.", normalFont));
                        doc.Add(new Paragraph($"1.2. Описание Услуг: Уборка объекта по адресу: {dbOrder.Address}, в состав которой входят следующие работы:", normalFont));
                        foreach (var serviceLine in servicesList)
                        {
                            doc.Add(new Paragraph(serviceLine, normalFont));
                        }
                        doc.Add(new Paragraph("1.3. Услуги считаются оказанными надлежащим образом после подписания Сторонами Акта сдачи-приёмки оказанных услуг.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 5. Сроки
                        doc.Add(new Paragraph("2. СРОКИ ОКАЗАНИЯ УСЛУГ", headingFont));
                        string timeStr = dbOrder.OrderTime?.ToString(@"hh\:mm") ?? "09:00";
                        doc.Add(new Paragraph($"2.1. Услуги оказываются {dbOrder.OrderDate:dd.MM.yyyy} г. в {timeStr} по адресу: {dbOrder.Address}.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 6. Цена и порядок оплаты
                        doc.Add(new Paragraph("3. ЦЕНА И ПОРЯДОК РАСЧЁТОВ", headingFont));
                        doc.Add(new Paragraph($"3.1. Общая стоимость Услуг по настоящему Договору составляет {totalSum:N0} ({NumberToWords(totalSum)}) руб.", normalFont));
                        doc.Add(new Paragraph("3.2. Оплата производится Заказчиком в течение 3 (трех) рабочих дней после подписания Сторонами Акта сдачи-приёмки оказанных услуг.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 7. Обязанности сторон
                        doc.Add(new Paragraph("4. ОБЯЗАННОСТИ СТОРОН", headingFont));
                        doc.Add(new Paragraph("4.1. Заказчик обязуется:", boldFont));
                        doc.Add(new Paragraph("- предоставить Исполнителю доступ к объекту для оказания Услуг в согласованное время;", normalFont));
                        doc.Add(new Paragraph("- обеспечить безопасные условия для работы персонала Исполнителя;", normalFont));
                        doc.Add(new Paragraph("- принять оказанные Услуги и подписать Акт сдачи-приёмки в течение 3 (трёх) рабочих дней с момента его получения.", normalFont));
                        doc.Add(new Paragraph("4.2. Исполнитель обязуется:", boldFont));
                        doc.Add(new Paragraph("- оказать Услуги качественно, в соответствии с Заказом;", normalFont));
                        doc.Add(new Paragraph("- использовать сертифицированные чистящие средства, безопасные для людей и животных.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 8. Порядок сдачи и приёмки
                        doc.Add(new Paragraph("5. ПОРЯДОК СДАЧИ И ПРИЁМКИ УСЛУГ", headingFont));
                        doc.Add(new Paragraph("5.1. По окончании оказания Услуг Исполнитель представляет Заказчику на подпись Акт сдачи-приёмки оказанных услуг.", normalFont));
                        doc.Add(new Paragraph("5.2. Заказчик обязан в течение 3 (трёх) рабочих дней с момента получения Акта подписать его и направить один экземпляр Исполнителю, либо представить мотивированный письменный отказ.", normalFont));
                        doc.Add(new Paragraph("5.3. В случае неполучения от Заказчика подписанного Акта или мотивированного отказа в указанный срок, Услуги считаются принятыми Заказчиком без замечаний и подлежат оплате в полном объёме.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 9. Ответственность сторон
                        doc.Add(new Paragraph("6. ОТВЕТСТВЕННОСТЬ СТОРОН", headingFont));
                        doc.Add(new Paragraph("6.1. За нарушение сроков оплаты Заказчик уплачивает пеню в размере 0,1% от неуплаченной суммы за каждый день просрочки.", normalFont));
                        doc.Add(new Paragraph("6.2. В случае обнаружения недостатков Заказчик обязан заявить о них при подписании Акта. Исполнитель обязуется устранить недостатки в разумный срок.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 10. Форс-мажор
                        doc.Add(new Paragraph("7. ФОРС-МАЖОР", headingFont));
                        doc.Add(new Paragraph("7.1. Стороны освобождаются от ответственности при наступлении чрезвычайных обстоятельств (пожар, стихийное бедствие, военные действия и пр.), если они сделали невозможным исполнение Договора.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 11. Заключительные положения
                        doc.Add(new Paragraph("8. ЗАКЛЮЧИТЕЛЬНЫЕ ПОЛОЖЕНИЯ", headingFont));
                        doc.Add(new Paragraph("8.1. Настоящий Договор вступает в силу с момента его подписания и действует до полного исполнения обязательств.", normalFont));
                        doc.Add(new Paragraph("8.2. Споры решаются путём переговоров, а при недостижении согласия – в судебном порядке.", normalFont));
                        doc.Add(new Paragraph(" "));

                        // 12. Реквизиты и подписи
                        doc.Add(new Paragraph("9. РЕКВИЗИТЫ И ПОДПИСИ СТОРОН", headingFont));
                        doc.Add(new Paragraph(" "));
                        doc.Add(new Paragraph("ИСПОЛНИТЕЛЬ:", boldFont));
                        doc.Add(new Paragraph($"ИП Комкова Анастасия Андреевна\nИНН: ___________________\nТелефон: +7 (999) 123-45-67\nАдрес: г. Ярославль, ул. Примерная, д. 1\n_______________ /_______________/", normalFont));
                        doc.Add(new Paragraph(" "));
                        doc.Add(new Paragraph("ЗАКАЗЧИК:", boldFont));
                        doc.Add(new Paragraph($"{client.FullName}\nАдрес: {client.Address ?? "___________________"}\nТелефон: {client.Phone}\n_______________ /_______________/", normalFont));
                        doc.Add(new Paragraph(" "));
                        doc.Add(new Paragraph($"Акт сдачи-приёмки оказанных услуг №{dbOrder.Id} от {DateTime.Now:dd.MM.yyyy} является неотъемлемой частью настоящего Договора.", normalFont));

                        doc.Close();

                        SaveFileDialog saveDialog = new SaveFileDialog();
                        saveDialog.Filter = "PDF файл (*.pdf)|*.pdf";
                        saveDialog.FileName = $"Договор_{order.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

                        if (saveDialog.ShowDialog() == true)
                        {
                            File.WriteAllBytes(saveDialog.FileName, ms.ToArray());
                            MessageBox.Show($"Договор сохранён:\n{saveDialog.FileName}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания договора: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private string NumberToWords(decimal number)
        {
            long rubles = (long)number;
            int kopecks = (int)((number - rubles) * 100);

            string rublesStr = NumberToWordsInternal(rubles);
            string rublesWord = GetRublesWord(rubles);
            string kopecksStr = kopecks.ToString("00");

            return $"{rublesStr} {rublesWord} {kopecksStr} коп.";
        }

        private string NumberToWordsInternal(long number)
        {
            if (number == 0) return "ноль";

            string[] unitsMap = { "", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };
            string[] teensMap = { "десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать", "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать" };
            string[] tensMap = { "", "десять", "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто" };
            string[] hundredsMap = { "", "сто", "двести", "триста", "четыреста", "пятьсот", "шестьсот", "семьсот", "восемьсот", "девятьсот" };

            string result = "";

            if (number >= 1000)
            {
                long thousands = number / 1000;
                result += NumberToWordsInternal(thousands) + " " + GetThousandsWord(thousands) + " ";
                number %= 1000;
            }

            if (number >= 100)
            {
                long hundreds = number / 100;
                result += hundredsMap[hundreds] + " ";
                number %= 100;
            }

            if (number >= 20)
            {
                long tens = number / 10;
                result += tensMap[tens] + " ";
                number %= 10;
            }

            if (number >= 10 && number <= 19)
            {
                result += teensMap[number - 10] + " ";
                number = 0;
            }

            if (number > 0)
            {
                result += unitsMap[number] + " ";
            }

            return result.Trim();
        }

        private string GetRublesWord(long number)
        {
            long lastDigit = number % 10;
            long lastTwoDigits = number % 100;

            if (lastTwoDigits >= 11 && lastTwoDigits <= 19) return "рублей";
            if (lastDigit == 1) return "рубль";
            if (lastDigit >= 2 && lastDigit <= 4) return "рубля";
            return "рублей";
        }

        private string GetThousandsWord(long number)
        {
            long lastDigit = number % 10;
            long lastTwoDigits = number % 100;

            if (lastTwoDigits >= 11 && lastTwoDigits <= 19) return "тысяч";
            if (lastDigit == 1) return "тысяча";
            if (lastDigit >= 2 && lastDigit <= 4) return "тысячи";
            return "тысяч";
        }

        private void BtnContract_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var order = button?.Tag as OrderViewModel;
            if (order != null)
            {
                SaveContractToPdf(order);
            }
        }

        private int GetCurrentManagerId()
        {
            using (var context = new user132_dbEntities())
            {
                var manager = context.DIP_Users.FirstOrDefault(u => u.IsActive == true);
                return manager?.Id ?? 1;
            }
        }

        private void ClearFilters()
        {
            txtSearch.Text = "";
            cmbStatusFilter.SelectedIndex = 0;
            dpDateFilter.SelectedDate = null;
        }
    }

    public class OrderViewModel
    {
        public int Id { get; set; }
        public string ClientName { get; set; }
        public DateTime OrderDate { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public string CleanerName { get; set; }
        public string ServicesSummary { get; set; }
        public decimal TotalSum { get; set; }
        public SolidColorBrush StatusBrush { get; set; }
        public SolidColorBrush StatusColorDark { get; set; }
    }
}