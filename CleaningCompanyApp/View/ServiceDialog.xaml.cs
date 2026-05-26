using System;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class ServiceDialog : Window
    {
        private DIP_Services _service;
        private bool _isEdit;

        public ServiceDialog(DIP_Services service = null)
        {
            InitializeComponent();

            if (service != null)
            {
                _isEdit = true;
                _service = service;
                lblTitle.Text = "Редактирование услуги";
                LoadServiceData();
            }
            else
            {
                _isEdit = false;
                _service = new DIP_Services();
            }
        }

        private void LoadServiceData()
        {
            txtName.Text = _service.Name;

            // Устанавливаем выбранную категорию в ComboBox
            foreach (ComboBoxItem item in cmbCategory.Items)
            {
                if (item.Content.ToString() == _service.Category)
                {
                    cmbCategory.SelectedItem = item;
                    break;
                }
            }

            txtPrice.Text = _service.Price.ToString();
            txtDuration.Text = _service.DurationMinutes.ToString();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название услуги!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbCategory.SelectedItem == null)
            {
                MessageBox.Show("Выберите категорию!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string category = (cmbCategory.SelectedItem as ComboBoxItem)?.Content.ToString();

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную цену!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtDuration.Text, out int duration) || duration <= 0)
            {
                MessageBox.Show("Введите корректную длительность!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    if (_isEdit)
                    {
                        var serviceToUpdate = context.DIP_Services.Find(_service.Id);
                        if (serviceToUpdate != null)
                        {
                            serviceToUpdate.Name = txtName.Text.Trim();
                            serviceToUpdate.Category = category;
                            serviceToUpdate.Price = price;
                            serviceToUpdate.DurationMinutes = duration;
                        }
                    }
                    else
                    {
                        var newService = new DIP_Services
                        {
                            Name = txtName.Text.Trim(),
                            Category = category,
                            Price = price,
                            DurationMinutes = duration,
                            IsActive = true
                        };
                        context.DIP_Services.Add(newService);
                    }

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