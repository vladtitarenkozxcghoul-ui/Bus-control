using Microsoft.Data.Sqlite;
using System;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class AddDriverWindow : Window
    {
        private const string connectionString = "Data Source=Data/autobusy.db";
        private Avtobusy.Models.Driver? editingDriver = null;

        public AddDriverWindow(Avtobusy.Models.Driver? driver = null)
        {
            InitializeComponent();
            editingDriver = driver;

            if (driver != null)
            {
                NameBox.Text = driver.Name;
                LicenseBox.Text = driver.LicenseNumber;
                ExperienceBox.Text = driver.Experience.ToString();
                CategoryBox.Text = driver.Category;
                PhoneBox.Text = driver.Phone;

                // »спользуем MedDatePicker Ч им€ вз€то из XAML, защищЄнное чтение
                if (driver.MedicalDate != null && DateTime.TryParse(driver.MedicalDate, out var md))
                    MedDatePicker.SelectedDate = md;
                else
                    MedDatePicker.SelectedDate = null;
            }
        }

        private void Save(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("¬ведите ‘»ќ водител€.", "ќшибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int exp = 0;
            int.TryParse(ExperienceBox.Text, out exp);

            string med = MedDatePicker.SelectedDate.HasValue ? MedDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd") : "";

            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            if (editingDriver == null)
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText =
                    "INSERT INTO Drivers (Name, LicenseNumber, Experience, Category, Phone, MedicalDate) VALUES (@n, @l, @e, @c, @p, @m)";
                cmd.Parameters.AddWithValue("@n", NameBox.Text);
                cmd.Parameters.AddWithValue("@l", LicenseBox.Text);
                cmd.Parameters.AddWithValue("@e", exp);
                cmd.Parameters.AddWithValue("@c", CategoryBox.Text ?? "");
                cmd.Parameters.AddWithValue("@p", PhoneBox.Text ?? "");
                cmd.Parameters.AddWithValue("@m", med);
                cmd.ExecuteNonQuery();
            }
            else
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText =
                    "UPDATE Drivers SET Name=@n, LicenseNumber=@l, Experience=@e, Category=@c, Phone=@p, MedicalDate=@m WHERE Id=@id";
                cmd.Parameters.AddWithValue("@n", NameBox.Text);
                cmd.Parameters.AddWithValue("@l", LicenseBox.Text);
                cmd.Parameters.AddWithValue("@e", exp);
                cmd.Parameters.AddWithValue("@c", CategoryBox.Text ?? "");
                cmd.Parameters.AddWithValue("@p", PhoneBox.Text ?? "");
                cmd.Parameters.AddWithValue("@m", med);
                cmd.Parameters.AddWithValue("@id", editingDriver.Id);

                cmd.ExecuteNonQuery();
            }

            DialogResult = true;
            Close();
        }

        private void Cancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
