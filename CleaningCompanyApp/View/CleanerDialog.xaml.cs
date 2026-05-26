using System;
using System.Windows;
using System.Windows.Controls;

namespace CleaningCompanyApp
{
    public partial class CleanerDialog : Window
    {
        private DIP_Cleaners _cleaner;
        private bool _isEdit;

        public CleanerDialog(DIP_Cleaners cleaner = null)
        {
            InitializeComponent();

            if (cleaner != null)
            {
                _isEdit = true;
                _cleaner = cleaner;
                lblTitle.Text = "Редактирование клинера";
                LoadCleanerData();
            }
            else
            {
                _isEdit = false;
                _cleaner = new DIP_Cleaners();
            }
        }

        private void LoadCleanerData()
        {
            txtFullName.Text = _cleaner.FullName;
            txtPhone.Text = _cleaner.Phone;

            foreach (ComboBoxItem item in cmbRateType.Items)
            {
                if (item.Content.ToString() == _cleaner.RateType)
                {
                    cmbRateType.SelectedItem = item;
                    break;
                }
            }

            txtRateValue.Text = _cleaner.RateValue.ToString();
            txtNotes.Text = _cleaner.Notes;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО клинера!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string rateType = (cmbRateType.SelectedItem as ComboBoxItem)?.Content.ToString();

            if (!decimal.TryParse(txtRateValue.Text, out decimal rateValue) || rateValue < 0)
            {
                MessageBox.Show("Введите корректную ставку!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    if (_isEdit)
                    {
                        var itemToUpdate = context.DIP_Cleaners.Find(_cleaner.Id);
                        if (itemToUpdate != null)
                        {
                            itemToUpdate.FullName = txtFullName.Text.Trim();
                            itemToUpdate.Phone = txtPhone.Text.Trim();
                            itemToUpdate.RateType = rateType;
                            itemToUpdate.RateValue = rateValue;
                            itemToUpdate.Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim();
                        }
                    }
                    else
                    {
                        var newItem = new DIP_Cleaners
                        {
                            FullName = txtFullName.Text.Trim(),
                            Phone = txtPhone.Text.Trim(),
                            RateType = rateType,
                            RateValue = rateValue,
                            Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim(),
                            IsActive = true
                        };
                        context.DIP_Cleaners.Add(newItem);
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