using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PatternRush3
{
    public partial class MainWindow : Window
    {
        private List<Key> currentPattern = new List<Key>();
        private List<Key> playerInput = new List<Key>();
        private int Round = 1;
        private int Score = 0;
        private int Record = 0;
        private DispatcherTimer _timer;
        private DispatcherTimer _displayTimer;
        private double _totalTime = 10;
        private double _currentTime;
        private bool _isRunning = false;
        private bool _isDisplayingPattern = false;
        private Random _random = new Random();
        private TextBlock[] _patternElements;
        private string _resultsFilePath;

        // Пользовательские клавиши управления
        private Key _customUpKey = Key.Up;
        private Key _customDownKey = Key.Down;
        private Key _customLeftKey = Key.Left;
        private Key _customRightKey = Key.Right;

        private AudioManager audioManager;
        private bool _gameMusicStartedThisRound = false;
        public MainWindow()
        {
            InitializeComponent();

            // Инициализация темы
            var uri = new Uri("DarkTheme.xaml", UriKind.Relative);
            ResourceDictionary resourceDict = Application.LoadComponent(uri) as ResourceDictionary;
            Application.Current.Resources.Clear();
            Application.Current.Resources.MergedDictionaries.Add(resourceDict);

            // Инициализация звука
            InitializeAudio();

            // Остальная инициализация
            InitializeTimers();
            InitializeResultsFile();
            LoadCustomKeys();

            // Запускаем музыку ожидания при старте программы
            audioManager?.PlayWaitingMusic();

            StartNewRound();
        }

        private void InitializeAudio()
        {
            try
            {
                audioManager = new AudioManager();

                string soundsDirectory = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds");

                Console.WriteLine($"Инициализация звука. Папка: {soundsDirectory}");

                bool initialized = audioManager.Initialize(soundsDirectory);

                if (initialized)
                {
                    Console.WriteLine("Аудио менеджер успешно инициализирован");

                    // Проверяем наличие звуковых файлов
                    if (Directory.Exists(soundsDirectory))
                    {
                        var files = Directory.GetFiles(soundsDirectory, "*.wav");
                        Console.WriteLine($"Найдено {files.Length} звуковых файлов:");

                        foreach (var file in files)
                        {
                            Console.WriteLine($"  - {System.IO.Path.GetFileName(file)}");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("Ошибка инициализации аудио менеджера");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка инициализации звука: {ex.Message}");
            }
        }

        private void LoadCustomKeys()
        {
            // Устанавливаем значения по умолчанию в TextBox
            KeyU.Text = _customUpKey.ToString();
            KeyD.Text = _customDownKey.ToString();
            KeyL.Text = _customLeftKey.ToString();
            KeyR.Text = _customRightKey.ToString();
        }
        // Сохранение пользовательских клавиш
        private void SaveCustomKeys()
        {
            try
            {
                // Обновляем клавиши из TextBox
                if (!string.IsNullOrEmpty(KeyU.Text))
                    _customUpKey = (Key)Enum.Parse(typeof(Key), KeyU.Text);
                if (!string.IsNullOrEmpty(KeyD.Text))
                    _customDownKey = (Key)Enum.Parse(typeof(Key), KeyD.Text);
                if (!string.IsNullOrEmpty(KeyL.Text))
                    _customLeftKey = (Key)Enum.Parse(typeof(Key), KeyL.Text);
                if (!string.IsNullOrEmpty(KeyR.Text))
                    _customRightKey = (Key)Enum.Parse(typeof(Key), KeyR.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении клавиш: {ex.Message}\nИспользуются клавиши по умолчанию.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                ResetToDefaultKeys();
            }
        }

        // Сброс к клавишам по умолчанию
        private void ResetToDefaultKeys()
        {
            _customUpKey = Key.Up;
            _customDownKey = Key.Down;
            _customLeftKey = Key.Left;
            _customRightKey = Key.Right;
            LoadCustomKeys();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_isDisplayingPattern)
            {
                return;
            }

            bool keyProcessed = false;
            Key pressedKey = Key.None;

            // Проверяем пользовательские клавиши
            if (e.Key == _customUpKey)
            {
                pressedKey = Key.Up;
                keyProcessed = true;
            }
            else if (e.Key == _customDownKey)
            {
                pressedKey = Key.Down;
                keyProcessed = true;
            }
            else if (e.Key == _customLeftKey)
            {
                pressedKey = Key.Left;
                keyProcessed = true;
            }
            else if (e.Key == _customRightKey)
            {
                pressedKey = Key.Right;
                keyProcessed = true;
            }

            // Также поддерживаем стандартные клавиши (WASD и стрелки)
            if (!keyProcessed)
            {
                switch (e.Key)
                {
                    case Key.Up:
                    case Key.W:
                        pressedKey = Key.Up;
                        keyProcessed = true;
                        break;
                    case Key.Left:
                    case Key.A:
                        pressedKey = Key.Left;
                        keyProcessed = true;
                        break;
                    case Key.Down:
                    case Key.S:
                        pressedKey = Key.Down;
                        keyProcessed = true;
                        break;
                    case Key.Right:
                    case Key.D:
                        pressedKey = Key.Right;
                        keyProcessed = true;
                        break;
                }
            }

            if (keyProcessed && pressedKey != Key.None)
            {
                if (!_gameMusicStartedThisRound)
                {
                    audioManager?.PlayGameMusic();
                    _gameMusicStartedThisRound = true;
                }

                PlayKeyPressSound();

                playerInput.Add(pressedKey);

                if (!_isRunning)
                {
                    StartTimer();
                }

                CheckPlayerInput();
            }
        }

        private void PlayKeyPressSound()
        {
            // Звук нажатия клавиши (игровая музыка продолжает играть на фоне)
            audioManager?.PlaySound("correct");
        }

        private void InitializeResultsFile()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string appFolder = System.IO.Path.Combine(appDataPath, "PatternRush3");

            // Создаем папку приложения, если она не существует
            if (!Directory.Exists(appFolder))
            {
                Directory.CreateDirectory(appFolder);
            }

            _resultsFilePath = System.IO.Path.Combine(appFolder, "failurefull.txt");

            // Создаем файл с заголовком, если он не существует
            if (!File.Exists(_resultsFilePath))
            {
                string header = "=== PATTERN RUSH - ИСТОРИЯ РЕЗУЛЬТАТОВ ===\n" +
                               "Файл создан: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "\n" +
                               "============================================\n\n";
                File.WriteAllText(_resultsFilePath, header, Encoding.UTF8);
            }
        }

        private void CheckPlayerInput()
        {
            int currentIndex = playerInput.Count - 1;

            if (currentIndex < currentPattern.Count)
            {
                if (playerInput[currentIndex] == currentPattern[currentIndex])
                {
                    // Правильный ввод
                    if (_patternElements != null && currentIndex < _patternElements.Length)
                    {
                        _patternElements[currentIndex].Foreground = new SolidColorBrush(Colors.Orange);
                    }

                    if (playerInput.Count == currentPattern.Count)
                    {
                        CompleteRound();
                    }
                }
                else
                {
                    HandleIncorrectInput();
                }
            }
        }

        private void HandleIncorrectInput()
        {
            SetPatternColor(Colors.Red);
            audioManager?.PlaySound("error");

            playerInput.Clear();

            Task.Delay(800).ContinueWith(_ =>
            {
                Dispatcher.Invoke(() =>
                {
                    ResetPatternDisplay();
                });
            });
        }

        private void SetPatternColor(Color color)
        {
            if (_patternElements == null)
                return;

            foreach (var element in _patternElements)
            {
                element.Foreground = new SolidColorBrush(color);
            }
        }

        private void ResetPatternDisplay()
        {
            if (_patternElements == null)
                return;

            // Используем цвет из текущей темы
            UpdatePatternColorForTheme();
        }

        private void CompleteRound()
        {
            Console.WriteLine($"Завершение раунда {Round}");

            _currentTime += 1.0;
            if (_currentTime > _totalTime)
                _currentTime = _totalTime;

            int roundScore = 10 * Round + (int)(_currentTime * 0.5);
            Score += roundScore;
            Round++;

            ScoreCount.Text = Score.ToString();
            RoundCount.Text = Round.ToString();

            if (Score > Record)
            {
                Record = Score;
                RecordCount.Text = Record.ToString();
                // Без звука при рекорде
            }

            SetPatternColor(Colors.Green);
            UpdateProgress();

            // Игровая музыка ПРОДОЛЖАЕТ играть
            Task.Delay(100).ContinueWith(_ =>
            {
                Dispatcher.Invoke(() =>
                {
                    StartNewRound();
                });
            });
        }

        private void InitializeTimers()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(100);
            _timer.Tick += Timer_Tick;

            _displayTimer = new DispatcherTimer();
            _displayTimer.Interval = TimeSpan.FromMilliseconds(800);
            _displayTimer.Tick += DisplayTimer_Tick;

            if (Timer_time != null && !string.IsNullOrEmpty(Timer_time.Text))
            {
                if (double.TryParse(Timer_time.Text, out double duration))
                {
                    _totalTime = duration;
                }
            }

            _currentTime = _totalTime;
            UpdateProgress();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            _currentTime -= 0.1;

            if (_currentTime <= 0)
            {
                _currentTime = 0;
                StopTimer();
                SetPatternColor(Colors.Red);

                audioManager?.PlaySound("failurefull");

                audioManager?.PlaySadMusic();

                _isDisplayingPattern = true;
                ShowTimeUpMessage();
                UpdateProgress();
            }

            UpdateProgress();
        }

        private void ShowTimeUpMessage()
        {
            // Очищаем панель с паттерном
            PatternDisplayPanel.Children.Clear();

            // Создаем сообщение о конце времени
            var timeUpText = new TextBlock
            {
                Text = "ВРЕМЯ ВЫШЛО!",
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Colors.Red),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            PatternDisplayPanel.Children.Add(timeUpText);
        }

        private void ResetGame()
        {
            StopTimer();
            playerInput.Clear();

            Score = 0;
            Round = 1;
            ScoreCount.Text = Score.ToString();
            RoundCount.Text = Round.ToString();

            _currentTime = _totalTime;
            UpdateProgress();

            _isDisplayingPattern = false;
            _gameMusicStartedThisRound = false;

            // Звук сброса
            audioManager?.PlaySound("correct");

            // Переключаемся на музыку ожидания (до начала игры)
            audioManager?.PlayWaitingMusic();

            StartNewRound();

            Console.WriteLine("Игра сброшена. Включена музыка ожидания.");
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            ResetGame();
        }

        private void DisplayTimer_Tick(object sender, EventArgs e)
        {
            _displayTimer.Stop();
            _isDisplayingPattern = false;

            Console.WriteLine("Паттерн показан. Ожидание первого нажатия клавиши...");
        }

        private void UpdateProgress()
        {
            // Обновляем значение прогресс-бара
            double progress = Math.Max(0, _currentTime / _totalTime);
            progressBar.Value = progress * 100; // Прогресс-бар работает от 0 до 100

            // Меняем цвет в зависимости от оставшегося времени
            if (progress <= 0.2) // Меньше 20% времени
            {
                progressBar.Foreground = new SolidColorBrush(Colors.Red);
            }
            else if (progress <= 0.5) // Меньше 50% времени
            {
                progressBar.Foreground = new SolidColorBrush(Colors.Yellow);
            }
            else // Больше 50% времени
            {
                progressBar.Foreground = new SolidColorBrush(Colors.Orange);
            }

            // Обновляем отображение времени если есть элемент TimeText
            if (TimeText != null)
                TimeText.Text = $"Время: {_currentTime:F1}с";
        }

        private void StartTimer()
        {
            if (!_isRunning)
            {
                _timer.Start();
                _isRunning = true;
                UpdateProgress();
            }
        }

        private void StopTimer()
        {
            _timer.Stop();
            _isRunning = false;
        }

        private void StartNewRound()
        {
            playerInput.Clear();
            _gameMusicStartedThisRound = false; // Сбрасываем флаг при новом раунде

            // При начале нового раунда НЕ меняем музыку, она продолжает играть
            GenerateCombination();
            DisplayPatternToPlayer();

            if (_patternElements != null)
            {
                ResetPatternDisplay();
            }

            Console.WriteLine($"Новый раунд {Round}. Музыка продолжает играть.");
        }

        private void GenerateCombination()
        {
            currentPattern.Clear();
            int patternLength = GetPatternLengthForRound();

            for (int i = 0; i < patternLength; i++)
            {
                Key randomKey = GetRandomArrowKey();
                currentPattern.Add(randomKey);
            }
        }

        private Key GetRandomArrowKey()
        {
            Key[] arrowKeys = { Key.Up, Key.Down, Key.Left, Key.Right };
            return arrowKeys[_random.Next(arrowKeys.Length)];
        }

        private int GetPatternLengthForRound()
        {
            if (Round <= 3)
                return 3;
            else if (Round <= 6)
                return _random.Next(4, 6);
            else if (Round <= 10)
                return _random.Next(5, 8);
            else if (Round <= 15)
                return _random.Next(6, 9);
            else
                return _random.Next(7, 11);
        }

        private void DisplayPatternToPlayer()
        {
            _isDisplayingPattern = true;

            PatternDisplayPanel.Children.Clear();
            _patternElements = new TextBlock[currentPattern.Count];

            for (int i = 0; i < currentPattern.Count; i++)
            {
                var textBlock = new TextBlock
                {
                    Text = KeyToSymbol(currentPattern[i])
                };

                // Применяем стиль из ресурсов
                var patternStyle = Application.Current.TryFindResource("PatternElementStyle") as Style;
                if (patternStyle != null)
                {
                    textBlock.Style = patternStyle;
                }
                else
                {
                    // Стиль по умолчанию, если ресурс не найден
                    textBlock.FontSize = 40;
                    textBlock.FontWeight = FontWeights.Bold;
                    textBlock.Margin = new Thickness(10, 5, 10, 5);
                }

                _patternElements[i] = textBlock;
                PatternDisplayPanel.Children.Add(textBlock);
            }

            ResetPatternDisplay();

            // Показываем комбинацию
            _displayTimer.Interval = TimeSpan.FromMilliseconds(100);
            _displayTimer.Start();
        }

        private string KeyToSymbol(Key key)
        {
            switch (key)
            {
                case Key.Up: return "↑";
                case Key.Down: return "↓";
                case Key.Left: return "←";
                case Key.Right: return "→";
                default: return "?";
            }
        }

        private void Image_MouseUp(object sender, MouseButtonEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void Menubutton_Click(object sender, RoutedEventArgs e)
        {
            if (isPanelOpen)
            {
                ClosePanel();
            }
            else
            {
                OpenPanel();
            }
        }

        private bool isPanelOpen = false;

        private void OpenPanel()
        {
            Overlay.Visibility = Visibility.Visible;
            DoubleAnimation overlayAnimation = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromMilliseconds(300)
            };
            Overlay.BeginAnimation(Rectangle.OpacityProperty, overlayAnimation);
            DoubleAnimation panelAnimation = new DoubleAnimation
            {
                To = 250,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            SlidePanel.BeginAnimation(Border.WidthProperty, panelAnimation);
            Menubutton.Content = "✕";
            isPanelOpen = true;
        }

        private void ClosePanel()
        {
            DoubleAnimation overlayAnimation = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300)
            };
            overlayAnimation.Completed += (s, e) => Overlay.Visibility = Visibility.Collapsed;
            Overlay.BeginAnimation(Rectangle.OpacityProperty, overlayAnimation);
            DoubleAnimation panelAnimation = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            SlidePanel.BeginAnimation(Border.WidthProperty, panelAnimation);
            Menubutton.Content = "☰";
            isPanelOpen = false;
        }

        private void Lighttheme_Checked(object sender, RoutedEventArgs e)
        {
            if (Lighttheme.IsChecked == true)
            {
                var uri = new Uri("LightTheme.xaml", UriKind.Relative);
                ResourceDictionary resourceDict = Application.LoadComponent(uri) as ResourceDictionary;
                Application.Current.Resources.Clear();
                Application.Current.Resources.MergedDictionaries.Add(resourceDict);

                // Обновляем цвет паттерна
                UpdatePatternColorForTheme();

                // Пересоздаем отображение паттерна
                if (!_isDisplayingPattern && currentPattern.Count > 0)
                {
                    DisplayPatternToPlayer();
                }
            }
        }

        private void Darktheme_Checked(object sender, RoutedEventArgs e)
        {
            if (Darktheme.IsChecked == true)
            {
                var uri = new Uri("DarkTheme.xaml", UriKind.Relative);
                ResourceDictionary resourceDict = Application.LoadComponent(uri) as ResourceDictionary;
                Application.Current.Resources.Clear();
                Application.Current.Resources.MergedDictionaries.Add(resourceDict);

                // Обновляем цвет паттерна
                UpdatePatternColorForTheme();

                // Пересоздаем отображение паттерна
                if (!_isDisplayingPattern && currentPattern.Count > 0)
                {
                    DisplayPatternToPlayer();
                }
            }
        }

        private void UpdatePatternColorForTheme()
        {
            if (_patternElements == null || _patternElements.Length == 0)
                return;
            var brush = Application.Current.TryFindResource("PatternForegroundBrush") as SolidColorBrush;
            Color newColor;

            if (brush != null)
            {
                newColor = brush.Color;
            }
            else
            {
                newColor = Application.Current.Resources.MergedDictionaries.Any(d => d.Source?.OriginalString?.Contains("Light") == true)
                    ? Colors.DarkGray : Colors.White;
            }
            SetPatternColor(newColor);
        }

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            if (Timer_time != null && !string.IsNullOrEmpty(Timer_time.Text))
            {
                if (double.TryParse(Timer_time.Text, out double newDuration) && newDuration > 0)
                {
                    _totalTime = newDuration;
                    _currentTime = _totalTime;
                    UpdateProgress();
                }
                else
                {
                    Timer_time.Text = _totalTime.ToString();
                }
            }

            SaveCustomKeys();

            ClosePanel();

        }

        private void Cansel_Click(object sender, RoutedEventArgs e)
        {
            ClosePanel();
        }

        private void SaveResults_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveCurrentGameResult();

                // Показываем сообщение с предложением открыть файл
                var result = MessageBox.Show(
                    "Результаты успешно сохранены!\nХотите открыть файл с результатами?",
                    "Сохранение завершено",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    OpenResultsFile();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении результатов:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Метод для сохранения текущего результата игры
        private void SaveCurrentGameResult()
        {
            string resultEntry = GenerateResultEntry();

            // Добавляем запись в конец файла
            File.AppendAllText(_resultsFilePath, resultEntry + "\n", Encoding.UTF8);
        }

        // Метод для генерации записи результата
        private string GenerateResultEntry()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"--- Игровая сессия {DateTime.Now:dd.MM.yyyy HH:mm:ss} ---");
            sb.AppendLine($"Завершенный раунд: {Round}");
            sb.AppendLine($"Финальный счет: {Score}");
            sb.AppendLine($"Рекорд сессии: {Record}");
            sb.AppendLine($"Длительность таймера: {_totalTime} сек");
            sb.AppendLine($"Уровень сложности: {GetDifficultyLevel()}");
            sb.AppendLine("----------------------------");

            return sb.ToString();
        }

        // Метод для определения уровня сложности
        private string GetDifficultyLevel()
        {
            if (Round <= 3) return "Новичок";
            else if (Round <= 6) return "Легкий";
            else if (Round <= 10) return "Средний";
            else if (Round <= 15) return "Сложный";
            else return "Эксперт";
        }

        // Метод для открытия файла с результатами
        private void OpenResultsFile()
        {
            try
            {
                if (File.Exists(_resultsFilePath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = _resultsFilePath,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть файл:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Метод для просмотра результатов без сохранения текущей игры
        private void ViewResults_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (File.Exists(_resultsFilePath))
                {
                    string content = File.ReadAllText(_resultsFilePath, Encoding.UTF8);

                    // Показываем результаты в сообщении (можно заменить на отдельное окно)
                    MessageBox.Show(content, "История результатов",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Файл с результатами не найден.",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при чтении файла:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void KeyU_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleKeyInput(sender, e);
        }

        private void KeyD_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleKeyInput(sender, e);
        }

        private void KeyL_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleKeyInput(sender, e);
        }

        private void KeyR_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleKeyInput(sender, e);
        }

        private void HandleKeyInput(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl ||
                e.Key == Key.LeftAlt || e.Key == Key.RightAlt ||
                e.Key == Key.LeftShift || e.Key == Key.RightShift ||
                e.Key == Key.LWin || e.Key == Key.RWin ||
                e.Key == Key.Apps)
            {
                return;
            }
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                textBox.Text = e.Key.ToString();
                ShowKeyAssignedMessage(textBox.Name, e.Key.ToString());
            }
        }
        private void ShowKeyAssignedMessage(string controlName, string keyName)
        {
            string direction = "";
            switch (controlName)
            {
                case "KeyU": direction = "ВВЕРХ"; break;
                case "KeyD": direction = "ВНИЗ"; break;
                case "KeyL": direction = "ВЛЕВО"; break;
                case "KeyR": direction = "ВПРАВО"; break;
            }

            // Можно добавить временное сообщение, например:
            // StatusText.Text = $"Клавиша {keyName} назначена для {direction}";
        }

        private void SoundToggleButton_Click(object sender, RoutedEventArgs e)
        {
            audioManager?.ToggleMute();

            // Обновляем текст кнопки
            if (audioManager?.IsMuted == true)
            {
                SoundToggleButton.Content = "🔇 Вкл звук";
            }
            else
            {
                SoundToggleButton.Content = "🔊 Выкл звук";
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            audioManager?.Dispose();
            base.OnClosed(e);
        }
    }
}