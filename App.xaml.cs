using System;
using System.Windows;

namespace DeleteCache1c
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Обработка необработанных исключений
            DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show($"Произошла ошибка: {args.Exception.Message}", 
                              "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };
            
            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                var ex = (Exception)args.ExceptionObject;
                MessageBox.Show($"Критическая ошибка: {ex.Message}", 
                              "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            };
        }
    }
}