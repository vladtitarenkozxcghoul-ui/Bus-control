using Microsoft.Data.Sqlite;
using System;
using System.Windows;

namespace Avtobusy.Views
{
    public partial class AddStopWindow : Window
    {
        private readonly int _routeId;
        private readonly int? _editingId;
        private const string cs = "Data Source=Data/autobusy.db";

        public AddStopWindow(int routeId, int? editingId = null)
        {
            InitializeComponent();
            _routeId = routeId;
            _editingId = editingId;
            if (_editingId.HasValue) LoadExisting();
        }

        private void LoadExisting()
        {
            using var conn = new SqliteConnection(cs);
            conn.Open();
            using var cmd = new SqliteCommand("SELECT Name, Ordinal, DistanceFromStartKm FROM RouteStops WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", _editingId.Value);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                NameBox.Text = r.IsDBNull(0) ? "" : r.GetString(0);
                OrdinalBox.Text = r.IsDBNull(1) ? "" : r.GetInt32(1).ToString();
                DistanceBox.Text = r.IsDBNull(2) ? "" : r.GetDouble(2).ToString("G");
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("Введите название остановки.");
                return;
            }

            int ordinal = 0;
            if (!int.TryParse(OrdinalBox.Text, out ordinal) || ordinal <= 0) ordinal = 0;

            double? dist = null;
            if (double.TryParse(DistanceBox.Text, out double d)) dist = d;

            using var conn = new SqliteConnection(cs);
            conn.Open();

            if (_editingId.HasValue)
            {
                using var cmd = new SqliteCommand("UPDATE RouteStops SET Name=@n, Ordinal=@o, DistanceFromStartKm=@d WHERE Id=@id", conn);
                cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
                cmd.Parameters.AddWithValue("@o", ordinal);
                cmd.Parameters.AddWithValue("@d", dist ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@id", _editingId.Value);
                cmd.ExecuteNonQuery();
            }
            else
            {
                // if ordinal == 0 -> append at end
                if (ordinal <= 0)
                {
                    using var cmdMax = new SqliteCommand("SELECT COALESCE(MAX(Ordinal),0)+1 FROM RouteStops WHERE RouteId=@r", conn);
                    cmdMax.Parameters.AddWithValue("@r", _routeId);
                    ordinal = Convert.ToInt32(cmdMax.ExecuteScalar() ?? 1);
                }
                else
                {
                    // increment ordinals >= ordinal to make room
                    using var upd = new SqliteCommand("UPDATE RouteStops SET Ordinal = Ordinal + 1 WHERE RouteId=@r AND Ordinal >= @o", conn);
                    upd.Parameters.AddWithValue("@r", _routeId);
                    upd.Parameters.AddWithValue("@o", ordinal);
                    upd.ExecuteNonQuery();
                }

                using var cmd = new SqliteCommand("INSERT INTO RouteStops(RouteId, Ordinal, Name, DistanceFromStartKm) VALUES(@r,@o,@n,@d)", conn);
                cmd.Parameters.AddWithValue("@r", _routeId);
                cmd.Parameters.AddWithValue("@o", ordinal);
                cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
                cmd.Parameters.AddWithValue("@d", dist ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
