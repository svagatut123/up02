using System;
using System.Windows;
using System.Windows.Threading;

namespace BikeDrive
{
    public partial class App : Application
    {
        // Любая непойманная ошибка (например, нет связи с БД) - понятное сообщение вместо аварийного завершения.
        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Exception ex = e.Exception.InnerException ?? e.Exception;
            Core.Error("Произошла непредвиденная ошибка:\n" + ex.Message +
                       "\n\nПроверьте подключение к базе данных и повторите действие.");
            e.Handled = true;
        }
    }
}
