using System.Windows;

namespace Avtobusy.Views
{
    public partial class RolePermissionsHelpWindow : Window
    {
        public RolePermissionsHelpWindow()
        {
            InitializeComponent();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}