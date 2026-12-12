using System.Windows;
using System.Windows.Controls;

namespace ToyWorld.Pages
{
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (login.Length == 0 || password.Length == 0)
            {
                Core.Warning("Введите логин и пароль.");
                return;
            }

            Users user;
            try
            {
                user = Core.Login(login, password);
            }
            catch (System.Exception ex)
            {
                Core.DatabaseError(ex);
                return;
            }

            if (user == null)
            {
                Core.Error("Неверный логин или пароль.\nПроверьте введённые данные и повторите попытку.");
                PasswordBox.Clear();
                return;
            }

            Core.CurrentUser = user;
            NavigationService.Navigate(new ProductsPage());
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
