using System;
using System.Windows;

namespace CleaningCompanyApp
{
    public partial class ClientDialog : Window
    {
        private DIP_Clients _client;
        private bool _isEdit;

        public ClientDialog(DIP_Clients client = null)
        {
            InitializeComponent();

            if (client != null)
            {
                _isEdit = true;
                _client = client;
                lblTitle.Text = "Редактирование клиента";
                LoadClientData();
            }
            else
            {
                _isEdit = false;
                _client = new DIP_Clients();
            }
        }

        private void LoadClientData()
        {
            txtFullName.Text = _client.FullName;
            txtPhone.Text = _client.Phone;
            txtEmail.Text = _client.Email;
            txtAddress.Text = _client.Address;
            txtNotes.Text = _client.Notes;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО клиента!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new user132_dbEntities())
                {
                    if (_isEdit)
                    {
                        var clientToUpdate = context.DIP_Clients.Find(_client.Id);
                        if (clientToUpdate != null)
                        {
                            clientToUpdate.FullName = txtFullName.Text.Trim();
                            clientToUpdate.Phone = txtPhone.Text.Trim();
                            clientToUpdate.Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();
                            clientToUpdate.Address = string.IsNullOrWhiteSpace(txtAddress.Text) ? null : txtAddress.Text.Trim();
                            clientToUpdate.Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim();
                        }
                    }
                    else
                    {
                        var newClient = new DIP_Clients
                        {
                            FullName = txtFullName.Text.Trim(),
                            Phone = txtPhone.Text.Trim(),
                            Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim(),
                            Address = string.IsNullOrWhiteSpace(txtAddress.Text) ? null : txtAddress.Text.Trim(),
                            Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim(),
                            CreatedAt = DateTime.Now
                        };
                        context.DIP_Clients.Add(newClient);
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