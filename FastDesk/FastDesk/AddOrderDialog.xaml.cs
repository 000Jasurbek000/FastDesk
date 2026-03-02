using System.Windows;

namespace FastDesk
{
    public partial class AddOrderDialog : Window
    {
        public string Phone { get; private set; }
        public string Code { get; private set; }

        // 🔥 Telefon tashqaridan keladi
        public AddOrderDialog(string phone)
        {
            InitializeComponent();

            Phone = (phone ?? "").Trim();
            Code = "";

            PhoneBox.Text = Phone; // avtomatik to'ldiramiz
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            // telefonni qayta o‘qimaymiz, u read-only
            Code = (CodeBox.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(Code))
            {
                MessageBox.Show("Kod majburiy!", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }
    }
}
