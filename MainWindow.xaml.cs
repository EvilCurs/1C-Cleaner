using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DeleteCache1c
{
    public partial class MainWindow : Window
    {
        private int _totalDirectories = 0;
        private int _processedDirectories = 0;
        private long _totalSizeBefore = 0;
        private long _deletedSize = 0;
        private int _deletedCount = 0;
        private readonly object _lockObject = new object();
        
        public MainWindow()
        {
            InitializeComponent();
            this.Loaded += Window_Loaded;
            this.SizeChanged += Window_SizeChanged;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Принудительно обновляем макет окна
            this.UpdateLayout();
            
            // Инициализируем элементы UI
            StatusText.Text = "Готов к работе";
            UpdateProgressBar(0);
            
            // Инициализируем статистику освобожденного места
            FreedSizeText.Text = "0 МБ";
            FreedCountText.Text = "0 папок";
            
            // Очищаем лог и добавляем приветственное сообщение
            LogListBox.Items.Clear();
            AddLogMessage("🔵 Приложение запущено", "Info");
            AddLogMessage("⚙ Готово к очистке кэша 1С", "Info");
            AddLogMessage("💡 Выберите типы кэша для очистки", "Info");
            AddLogMessage("📁 Очистка папок: C:\\Users\\*\\AppData\\{Roaming|Local}\\1C\\1Cv8", "Info");
            
            // Принудительно обновляем размеры лога
            LogListBox.UpdateLayout();
            LogScrollViewer?.UpdateLayout();
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // Обновляем скроллер при изменении размера окна
            LogScrollViewer?.UpdateLayout();
            LogListBox?.UpdateLayout();
        }

        private async void DeleteCacheButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Блокируем кнопку на время выполнения
                DeleteCacheButton.IsEnabled = false;
                DeleteCacheButton.Content = "🧹 Очистка...";
                Mouse.OverrideCursor = Cursors.Wait;
                
                // Очищаем лог и прогресс
                LogListBox.Items.Clear();
                StatusText.Text = "Анализ кэша...";
                UpdateProgressBar(0);
                
                // Сбрасываем счетчики
                _processedDirectories = 0;
                _totalDirectories = 0;
                _totalSizeBefore = 0;
                _deletedSize = 0;
                _deletedCount = 0;
                
                // Сбрасываем UI статистики
                FreedSizeText.Text = "0 МБ";
                FreedCountText.Text = "0 папок";
                
                AddLogMessage("🚀 Начало очистки кэша 1С...", "Info");
                
                await Task.Run(() => AnalyzeAndCleanAllCaches());
                
                // Обновляем финальную статистику
                Dispatcher.Invoke(() =>
                {
                    UpdateProgressBar(100);
                    StatusText.Text = "Очистка завершена!";
                    
                    FreedSizeText.Text = FormatSize(_deletedSize);
                    FreedCountText.Text = $"{_deletedCount} папок";
                });
                
                AddLogMessage($"✅ Очистка кэша успешно завершена", "Success");
                AddLogMessage($"💾 Освобождено: {FormatSize(_deletedSize)} ({_deletedCount} папок)", "Success");
                
                if (_deletedCount == 0)
                {
                    AddLogMessage("ℹ Кэш 1С не найден или уже очищен", "Info");
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    StatusText.Text = "Ошибка при очистке";
                });
                AddLogMessage($"❌ Ошибка: {ex.Message}", "Error");
                MessageBox.Show($"Произошла ошибка: {ex.Message}", "Ошибка", 
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // Разблокируем кнопку
                Dispatcher.Invoke(() =>
                {
                    DeleteCacheButton.IsEnabled = true;
                    DeleteCacheButton.Content = "🧹 Очистить кэш";
                    Mouse.OverrideCursor = null;
                });
            }
        }

        private void AnalyzeAndCleanAllCaches()
        {
            var usersPath = "C:\\Users";
            
            if (!Directory.Exists(usersPath))
            {
                Dispatcher.Invoke(() => AddLogMessage("❌ Папка C:\\Users не найдена", "Error"));
                return;
            }

            var userDirectories = Directory.GetDirectories(usersPath)
                .Where(dir => 
                {
                    var dirName = Path.GetFileName(dir);
                    return !dirName.StartsWith(".") && 
                           dirName != "Public" && 
                           dirName != "Default" && 
                           dirName != "All Users" &&
                           dirName != "Default User" &&
                           dirName != "Все пользователи";
                })
                .ToArray();
            
            Dispatcher.Invoke(() => AddLogMessage($"👤 Найдено пользователей: {userDirectories.Length}", "Info"));
            
            // Получаем значения чекбоксов
            bool cleanRoaming = false;
            bool cleanLocal = false;
            
            Dispatcher.Invoke(() =>
            {
                cleanRoaming = RoamingCacheCheckBox.IsChecked == true;
                cleanLocal = LocalCacheCheckBox.IsChecked == true;
            });
            
            Dispatcher.Invoke(() => 
            {
                if (cleanRoaming) AddLogMessage("✅ Включена очистка Roaming кэша", "Info");
                if (cleanLocal) AddLogMessage("✅ Включена очистка Local кэша", "Info");
            });
            
            // Первый проход: анализ размера кэша
            Dispatcher.Invoke(() => StatusText.Text = "Анализ размера кэша...");
            
            foreach (var userDir in userDirectories)
            {
                var userName = Path.GetFileName(userDir);
                
                if (cleanRoaming)
                {
                    AnalyzeCacheSize(
                        Path.Combine(userDir, "AppData", "Roaming", "1C", "1Cv8"),
                        $"Roaming\\{userName}"
                    );
                }
                
                if (cleanLocal)
                {
                    AnalyzeCacheSize(
                        Path.Combine(userDir, "AppData", "Local", "1C", "1Cv8"),
                        $"Local\\{userName}"
                    );
                }
            }
            
            // Обновляем UI с информацией о найденном кэше
            Dispatcher.Invoke(() =>
            {
                if (_totalDirectories > 0)
                {
                    AddLogMessage($"📊 Найдено кэша: {FormatSize(_totalSizeBefore)} ({_totalDirectories} папок)", "Info");
                }
            });
            
            // Если нет папок для очистки
            if (_totalDirectories == 0)
            {
                Dispatcher.Invoke(() =>
                {
                    AddLogMessage("ℹ Папки с кэшем 1С не найдены", "Info");
                    StatusText.Text = "Кэш не найден";
                    UpdateProgressBar(100);
                    
                    FreedSizeText.Text = "0 МБ";
                    FreedCountText.Text = "0 папок";
                });
                return;
            }
            
            _processedDirectories = 0;
            
            // Второй проход: очистка кэша
            Dispatcher.Invoke(() => StatusText.Text = "Очистка кэша...");
            
            foreach (var userDir in userDirectories)
            {
                var userName = Path.GetFileName(userDir);
                
                if (cleanRoaming)
                {
                    CleanCacheForPath(
                        Path.Combine(userDir, "AppData", "Roaming", "1C", "1Cv8"),
                        $"Roaming\\{userName}"
                    );
                }
                
                if (cleanLocal)
                {
                    CleanCacheForPath(
                        Path.Combine(userDir, "AppData", "Local", "1C", "1Cv8"),
                        $"Local\\{userName}"
                    );
                }
            }
        }

        private void AnalyzeCacheSize(string cachePath, string context)
        {
            try
            {
                var dirInfo = new DirectoryInfo(cachePath);
                
                if (!dirInfo.Exists)
                {
                    return;
                }

                var cacheDirs = dirInfo.GetDirectories("????????-????-????-????-*");
                
                if (!cacheDirs.Any())
                {
                    return;
                }

                lock (_lockObject)
                {
                    _totalDirectories += cacheDirs.Length;
                    
                    foreach (var cacheDir in cacheDirs)
                    {
                        try
                        {
                            long size = GetDirectorySize(cacheDir);
                            _totalSizeBefore += size;
                        }
                        catch (Exception ex)
                        {
                            Dispatcher.BeginInvoke(() => 
                                AddLogMessage($"⚠ Ошибка анализа {context}\\{cacheDir.Name}: {ex.Message}", "Warning"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.BeginInvoke(() => 
                    AddLogMessage($"❌ Ошибка доступа к {context}: {ex.Message}", "Error"));
            }
        }

        private void CleanCacheForPath(string cachePath, string context)
        {
            try
            {
                var dirInfo = new DirectoryInfo(cachePath);
                
                if (!dirInfo.Exists)
                {
                    return;
                }

                var cacheDirs = dirInfo.GetDirectories("????????-????-????-????-*");
                
                if (!cacheDirs.Any())
                {
                    return;
                }

                foreach (var cacheDir in cacheDirs)
                {
                    try
                    {
                        var dirName = cacheDir.Name;
                        
                        // Получаем размер папки ДО удаления
                        long dirSize = GetDirectorySize(cacheDir);
                        
                        // Удаляем папку
                        cacheDir.Delete(true);
                        
                        // Обновляем статистику
                        lock (_lockObject)
                        {
                            _deletedSize += dirSize;
                            _deletedCount++;
                        }
                        
                        int currentProgress = IncrementProgress();
                        
                        Dispatcher.BeginInvoke(() => 
                        {
                            AddLogMessage($"✅ Удален: {context}\\{dirName} ({FormatSize(dirSize)})", "Success");
                            
                            if (_totalDirectories > 0)
                            {
                                int progress = Math.Min(99, (currentProgress * 100) / _totalDirectories);
                                UpdateProgressBar(progress);
                                StatusText.Text = $"Очистка... {progress}%";
                                
                                // Обновляем статистику в реальном времени
                                FreedSizeText.Text = FormatSize(_deletedSize);
                                FreedCountText.Text = $"{_deletedCount} папок";
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        IncrementProgress();
                        
                        Dispatcher.BeginInvoke(() => 
                            AddLogMessage($"❌ Ошибка удаления {context}\\{cacheDir.Name}: {ex.Message}", "Error"));
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.BeginInvoke(() => 
                    AddLogMessage($"❌ Ошибка доступа к {context}: {ex.Message}", "Error"));
            }
        }

        private long GetDirectorySize(DirectoryInfo directoryInfo)
        {
            long size = 0;
            
            try
            {
                foreach (FileInfo file in directoryInfo.GetFiles("*", SearchOption.AllDirectories))
                {
                    try
                    {
                        size += file.Length;
                    }
                    catch { }
                }
            }
            catch { }
            
            return size;
        }

        private string FormatSize(long bytes)
        {
            if (bytes == 0)
                return "0 МБ";
            
            string[] suffixes = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
            int counter = 0;
            decimal number = bytes;
            
            while (Math.Round(number / 1024) >= 1)
            {
                number /= 1024;
                counter++;
            }
            
            return $"{number:n1} {suffixes[counter]}";
        }

        private int IncrementProgress()
        {
            lock (_lockObject)
            {
                _processedDirectories++;
                return _processedDirectories;
            }
        }

        private void UpdateProgressBar(int value)
        {
            ProgressBar.Value = value;
            ProgressPercentageText.Text = $"{value}%";
        }

        private void AddLogMessage(string message, string type)
        {
            try
            {
                var timestamp = DateTime.Now.ToString("HH:mm:ss");
                var color = type switch
                {
                    "Success" => Colors.Green,
                    "Error" => Colors.Red,
                    "Warning" => Colors.Orange,
                    "Info" => Colors.Gray,
                    _ => Colors.Black
                };
                
                var formattedMessage = $"[{timestamp}] {message}";
                
                var listBoxItem = new System.Windows.Controls.ListBoxItem
                {
                    Content = formattedMessage,
                    Foreground = new SolidColorBrush(color),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    ToolTip = formattedMessage
                };
                
                LogListBox.Items.Add(listBoxItem);
                
                // Автоскролл к последнему сообщению
                if (LogListBox.Items.Count > 0)
                {
                    LogListBox.ScrollIntoView(listBoxItem);
                }
                
                // Ограничиваем количество записей в логе (максимум 1000)
                if (LogListBox.Items.Count > 1000)
                {
                    LogListBox.Items.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка добавления в лог: {ex.Message}");
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}