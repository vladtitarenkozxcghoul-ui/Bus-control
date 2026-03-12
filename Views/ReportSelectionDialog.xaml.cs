using System.Windows;

namespace Avtobusy.Views
{
    public partial class ReportSelectionDialog : Window
    {
        public string SelectedReportType { get; private set; } = "";

        public ReportSelectionDialog()
        {
            InitializeComponent();
        }

        private void BusesReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Buses";
            DialogResult = true;
            Close();
        }

        private void DriversReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Drivers";
            DialogResult = true;
            Close();
        }

        private void TripsReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Trips";
            DialogResult = true;
            Close();
        }

        private void MaintenanceReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Maintenance";
            DialogResult = true;
            Close();
        }

        private void FuelReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Fuel";
            DialogResult = true;
            Close();
        }

        private void WaybillsReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "Waybills";
            DialogResult = true;
            Close();
        }

        private void GeneralReport_Click(object sender, RoutedEventArgs e)
        {
            SelectedReportType = "General";
            DialogResult = true;
            Close();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}