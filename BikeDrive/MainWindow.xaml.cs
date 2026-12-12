using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using BikeDrive.Pages;

namespace BikeDrive
{
    public partial class MainWindow : Window
    {
        // страница, которая была открыта до текущей
        private Page _lastPage;

        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new AuthPage());
        }

        // Не даём вернуться на окно входа кнопками "Назад" мыши или клавиатуры: выход только через "Выйти".
        private void MainFrame_Navigating(object sender, NavigatingCancelEventArgs e)
        {
            if (e.NavigationMode == NavigationMode.Back && e.Content is AuthPage)
            {
                e.Cancel = true;
            }
        }

        // После каждого перехода обновляем заголовок окна, ФИО и кнопки верхней панели.
        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            Page page = e.Content as Page;
            if (page == null)
            {
                return;
            }

            PageTitle.Text = page.Title;
            Title = "ВелосипедДрайв - " + page.Title;
            bool isAuthPage = page is AuthPage;

            if (isAuthPage || _lastPage is AuthPage)
            {
                // история очищается при входе и выходе: "Назад" не ведёт в окно входа или прошлую учётную запись
                while (MainFrame.CanGoBack)
                {
                    MainFrame.RemoveBackEntry();
                }
            }

            _lastPage = page;
            UserNameText.Text = isAuthPage ? "" : Core.CurrentUserName;
            LogoutButton.Visibility = isAuthPage ? Visibility.Collapsed : Visibility.Visible;
            BackButton.Visibility = MainFrame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        // Выход на главный экран - окно входа.
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            MainFrame.Navigate(new AuthPage());
        }
    }
}
