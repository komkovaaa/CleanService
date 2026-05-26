using System;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class ChangeStatusDialog : Window
    {
        private int _orderId;

        public ChangeStatusDialog(int orderId, string currentStatus)
        {
            InitializeComponent();
            _orderId = orderId;

            foreach (ComboBoxItem item in cmbStatus.Items)
            {
                if (item.Content.ToString() == currentStatus)
                {
                    cmbStatus.SelectedItem = item;
                    break;
                }
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string newStatus = (cmbStatus.SelectedItem as ComboBoxItem)?.Content.ToString();
            if (string.IsNullOrEmpty(newStatus)) return;

            try
            {
                using (var context = new user132_dbEntities())
                {
                    var order = context.DIP_Orders.Find(_orderId);
                    if (order != null)
                    {
                        order.Status = newStatus;
                        context.SaveChanges();
                    }
                }
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}