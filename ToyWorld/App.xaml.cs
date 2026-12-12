using System;
using System.Windows;
using System.Windows.Threading;

namespace ToyWorld
{
    public partial class App : Application
    {
        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Exception ex = e.Exception.InnerException ?? e.Exception;
            Core.Error("Произошла непредвиденная ошибка:\n" + ex.Message +
                       "\n\nПроверьте подключение к базе данных и повторите действие.");
            e.Handled = true;
        }
    }
}
