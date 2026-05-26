using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using Microsoft.Win32;
using OfficeOpenXml;
using System.IO;

namespace CleaningCompanyApp
{
    public partial class ReportsPage : Page
    {
        private DataTable _currentReportData = new DataTable();

        public ReportsPage()
        {
            InitializeComponent();
            dpStart.SelectedDate = DateTime.Today.AddDays(-30);
            dpEnd.SelectedDate = DateTime.Today;
            LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                if (dpStart == null || dpEnd == null || cmbReportType == null) return;

                DateTime startDate = dpStart.SelectedDate ?? DateTime.Today.AddDays(-30);
                DateTime endDate = dpEnd.SelectedDate ?? DateTime.Today;
                endDate = endDate.Date.AddDays(1).AddSeconds(-1);

                string reportType = (cmbReportType.SelectedItem as ComboBoxItem)?.Content?.ToString();

                using (var context = new user132_dbEntities())
                {
                    switch (reportType)
                    {
                        case "Отчёт по заказам":
                            LoadOrdersReport(context, startDate, endDate);
                            break;
                        case "Отчёт по клинерам":
                            LoadCleanersReport(context, startDate, endDate);
                            break;
                        case "Отчёт по выручке":
                            LoadRevenueReport(context, startDate, endDate);
                            break;
                    }
                }

                txtEmpty.Visibility = _currentReportData.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                dgResults.Visibility = _currentReportData.Rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadOrdersReport(user132_dbEntities context, DateTime startDate, DateTime endDate)
        {
            var orders = context.DIP_Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .Where(o => o.Status != "Отменен")
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            var table = new DataTable();
            table.Columns.Add("ID", typeof(int));
            table.Columns.Add("Дата", typeof(string));
            table.Columns.Add("Клиент", typeof(string));
            table.Columns.Add("Адрес", typeof(string));
            table.Columns.Add("Сумма", typeof(decimal));
            table.Columns.Add("Статус", typeof(string));
            table.Columns.Add("Клинер", typeof(string));

            decimal totalSum = 0;

            foreach (var order in orders)
            {
                var client = context.DIP_Clients.FirstOrDefault(c => c.Id == order.ClientId);
                var cleaner = context.DIP_Cleaners.FirstOrDefault(c => c.Id == order.CleanerId);
                var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();
                decimal orderSum = orderServices.Sum(os => os.PriceAtMoment * os.Quantity);
                totalSum += orderSum;

                table.Rows.Add(
                    order.Id,
                    order.OrderDate.ToString("dd.MM.yyyy"),
                    client?.FullName ?? "",
                    order.Address,
                    orderSum,
                    order.Status,
                    cleaner?.FullName ?? "Не назначен"
                );
            }

            _currentReportData = table;
            dgResults.ItemsSource = _currentReportData.DefaultView;
            txtTotal.Text = $"Всего заказов: {orders.Count} | Общая сумма: {totalSum:N0} руб.";
        }

        private void LoadCleanersReport(user132_dbEntities context, DateTime startDate, DateTime endDate)
        {
            var cleaners = context.DIP_Cleaners.Where(c => c.IsActive == true).ToList();

            var table = new DataTable();
            table.Columns.Add("Клинер", typeof(string));
            table.Columns.Add("Кол-во заказов", typeof(int));
            table.Columns.Add("Выручка", typeof(decimal));
            table.Columns.Add("Выплата", typeof(decimal));
            table.Columns.Add("Чистая прибыль", typeof(decimal));

            decimal totalRevenue = 0;

            foreach (var cleaner in cleaners)
            {
                var orders = context.DIP_Orders
                    .Where(o => o.CleanerId == cleaner.Id && o.OrderDate >= startDate && o.OrderDate <= endDate)
                    .Where(o => o.Status != "Отменен")
                    .ToList();

                int count = orders.Count;
                decimal revenue = 0;

                foreach (var order in orders)
                {
                    var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();
                    revenue += orderServices.Sum(os => os.PriceAtMoment * os.Quantity);
                }

                totalRevenue += revenue;

                decimal payment = 0;
                if (count > 0)
                {
                    if (cleaner.RateType == "Процент")
                    {
                        payment = revenue * (cleaner.RateValue / 100);
                    }
                    else
                    {
                        int workDays = orders.Select(o => o.OrderDate.Date).Distinct().Count();
                        payment = workDays * cleaner.RateValue;
                    }
                }

                decimal profit = revenue - payment;
                table.Rows.Add(cleaner.FullName, count, revenue, payment, profit);
            }

            _currentReportData = table;
            dgResults.ItemsSource = _currentReportData.DefaultView;
            txtTotal.Text = $"Отчёт по клинерам | Общая выручка: {totalRevenue:N0} руб.";
        }

        private void LoadRevenueReport(user132_dbEntities context, DateTime startDate, DateTime endDate)
        {
            var orders = context.DIP_Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate)
                .Where(o => o.Status == "Оплачен")
                .ToList();

            var table = new DataTable();
            table.Columns.Add("Дата", typeof(string));
            table.Columns.Add("Кол-во заказов", typeof(int));
            table.Columns.Add("Выручка", typeof(decimal));

            var grouped = orders.GroupBy(o => o.OrderDate).OrderBy(g => g.Key);
            decimal totalRevenue = 0;

            foreach (var group in grouped)
            {
                decimal dayRevenue = 0;
                foreach (var order in group)
                {
                    var orderServices = context.DIP_OrderServices.Where(os => os.OrderId == order.Id).ToList();
                    dayRevenue += orderServices.Sum(os => os.PriceAtMoment * os.Quantity);
                }
                totalRevenue += dayRevenue;
                table.Rows.Add(group.Key.ToString("dd.MM.yyyy"), group.Count(), dayRevenue);
            }

            _currentReportData = table;
            dgResults.ItemsSource = _currentReportData.DefaultView;
            txtTotal.Text = $"Общая выручка за период: {totalRevenue:N0} руб.";
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (_currentReportData == null || _currentReportData.Rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "Excel файл (*.xlsx)|*.xlsx";
            saveDialog.FileName = $"Отчет_{DateTime.Now:yyyyMMdd_HHmmss}";

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    ExportToExcel(_currentReportData, saveDialog.FileName);
                    MessageBox.Show($"Отчёт сохранён:\n{saveDialog.FileName}", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportToExcel(DataTable data, string filePath)
        {
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Отчёт");

                for (int i = 0; i < data.Columns.Count; i++)
                {
                    worksheet.Cells[1, i + 1].Value = data.Columns[i].ColumnName;
                    worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[1, i + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    worksheet.Cells[1, i + 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }

                for (int row = 0; row < data.Rows.Count; row++)
                {
                    for (int col = 0; col < data.Columns.Count; col++)
                    {
                        worksheet.Cells[row + 2, col + 1].Value = data.Rows[row][col]?.ToString();
                    }
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                string reportType = (cmbReportType.SelectedItem as ComboBoxItem)?.Content?.ToString();
                worksheet.Cells[data.Rows.Count + 3, 1].Value = $"Тип отчёта: {reportType}";
                worksheet.Cells[data.Rows.Count + 4, 1].Value = $"Период: {dpStart.SelectedDate:dd.MM.yyyy} - {dpEnd.SelectedDate:dd.MM.yyyy}";
                worksheet.Cells[data.Rows.Count + 5, 1].Value = $"Сформирован: {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
                worksheet.Cells[data.Rows.Count + 6, 1].Value = txtTotal.Text;

                package.SaveAs(new FileInfo(filePath));
            }
        }

        private void Date_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadReport();
        }

        private void CmbReportType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadReport();
        }
    }
}