using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Threading.Tasks;
using System.Windows;

namespace PatternRush3
{
    public class AudioManager : IDisposable
    {
        private SoundPlayer _waitingMusicPlayer;
        private SoundPlayer _gameMusicPlayer;
        private SoundPlayer _sadMusicPlayer;
        private readonly Dictionary<string, string> _soundFiles;
        private bool _isMuted = false;
        private bool _disposed = false;
        private string _soundsDirectory;
        private MusicMode _currentMusicMode = MusicMode.None;

        private enum MusicMode
        {
            None,
            Waiting,
            Game,
            Sad
        }

        public bool IsMuted => _isMuted;

        public AudioManager()
        {
            _soundFiles = new Dictionary<string, string>();
            _waitingMusicPlayer = new SoundPlayer();
            _gameMusicPlayer = new SoundPlayer();
            _sadMusicPlayer = new SoundPlayer();
        }

        public bool Initialize(string soundsDirectory)
        {
            try
            {
                _soundsDirectory = soundsDirectory;

                if (!Directory.Exists(soundsDirectory))
                {
                    Directory.CreateDirectory(soundsDirectory);

                    MessageBox.Show($"Папка для звуков создана:\n{soundsDirectory}\n\n" +
                                  "Добавьте WAV файлы:\n" +
                                  "• waiting.wav - музыка ожидания (до начала игры)\n" +
                                  "• game.wav - игровая музыка (во время раунда)\n" +
                                  "• sad.wav - грустная музыка (при проигрыше)\n" +
                                  "• correct.wav - звук нажатия клавиши\n" +
                                  "• error.wav - звук ошибки\n" +
                                  "• failurefull.wav - звук проигрыша",
                                  "Настройка звуков",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);
                }

                LoadSoundFiles();
                PreloadMusic();

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка инициализации звука: {ex.Message}");
                return false;
            }
        }

        private void LoadSoundFiles()
        {
            try
            {
                if (Directory.Exists(_soundsDirectory))
                {
                    var files = Directory.GetFiles(_soundsDirectory, "*.wav");
                    foreach (var file in files)
                    {
                        string fileName = Path.GetFileNameWithoutExtension(file).ToLower();
                        _soundFiles[fileName] = file;
                        Console.WriteLine($"Загружен звук: {fileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки файлов: {ex.Message}");
            }
        }

        private void PreloadMusic()
        {
            try
            {
                // Предзагружаем музыку ожидания
                if (_soundFiles.ContainsKey("waiting"))
                {
                    _waitingMusicPlayer.SoundLocation = _soundFiles["waiting"];
                    _waitingMusicPlayer.LoadAsync();
                    Console.WriteLine("Музыка ожидания предзагружена");
                }
                else if (_soundFiles.ContainsKey("menu") || _soundFiles.ContainsKey("background"))
                {
                    // Альтернативные названия для музыки ожидания
                    string altName = _soundFiles.ContainsKey("menu") ? "menu" : "background";
                    _waitingMusicPlayer.SoundLocation = _soundFiles[altName];
                    _waitingMusicPlayer.LoadAsync();
                    Console.WriteLine($"Альтернативная музыка ожидания предзагружена: {altName}");
                }

                // Предзагружаем игровую музыку
                if (_soundFiles.ContainsKey("game"))
                {
                    _gameMusicPlayer.SoundLocation = _soundFiles["game"];
                    _gameMusicPlayer.LoadAsync();
                    Console.WriteLine("Игровая музыка предзагружена");
                }
                else if (_soundFiles.ContainsKey("playing") || _soundFiles.ContainsKey("ingame"))
                {
                    // Альтернативные названия для игровой музыки
                    string altName = _soundFiles.ContainsKey("playing") ? "playing" : "ingame";
                    _gameMusicPlayer.SoundLocation = _soundFiles[altName];
                    _gameMusicPlayer.LoadAsync();
                    Console.WriteLine($"Альтернативная игровая музыка предзагружена: {altName}");
                }

                // Предзагружаем грустную музыку
                if (_soundFiles.ContainsKey("sad"))
                {
                    _sadMusicPlayer.SoundLocation = _soundFiles["sad"];
                    _sadMusicPlayer.LoadAsync();
                    Console.WriteLine("Грустная музыка предзагружена");
                }
                else if (_soundFiles.ContainsKey("failure") || _soundFiles.ContainsKey("lose"))
                {
                    // Альтернативные названия для грустной музыки
                    string altName = _soundFiles.ContainsKey("failure") ? "failure" : "lose";
                    _sadMusicPlayer.SoundLocation = _soundFiles[altName];
                    _sadMusicPlayer.LoadAsync();
                    Console.WriteLine($"Альтернативная грустная музыка предзагружена: {altName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка предзагрузки музыки: {ex.Message}");
            }
        }

        public void PlaySound(string soundName)
        {
            if (_isMuted || _disposed) return;

            Task.Run(() =>
            {
                try
                {
                    string soundKey = soundName.ToLower();

                    if (_soundFiles.ContainsKey(soundKey))
                    {
                        using (var player = new SoundPlayer(_soundFiles[soundKey]))
                        {
                            player.Play();
                        }
                    }
                    else
                    {
                        PlaySystemSound(soundKey);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка воспроизведения звука {soundName}: {ex.Message}");
                }
            });
        }

        private void PlaySystemSound(string soundName)
        {
            try
            {
                if (soundName.Contains("correct") || soundName.Contains("click"))
                    SystemSounds.Beep.Play();
                else if (soundName.Contains("error"))
                    SystemSounds.Hand.Play();
                else if (soundName.Contains("failure"))
                    SystemSounds.Exclamation.Play();
                else
                    SystemSounds.Beep.Play();
            }
            catch { }
        }

        // Музыка ожидания (играет до начала игры)
        public void PlayWaitingMusic()
        {
            if (_isMuted || _disposed) return;

            try
            {
                // Останавливаем всю музыку
                StopAllMusic();

                // Пытаемся воспроизвести музыку ожидания
                if (_soundFiles.ContainsKey("waiting"))
                {
                    _waitingMusicPlayer.SoundLocation = _soundFiles["waiting"];
                    _waitingMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Waiting;
                    Console.WriteLine("Запущена музыка ожидания");
                }
                else if (_soundFiles.ContainsKey("menu"))
                {
                    _waitingMusicPlayer.SoundLocation = _soundFiles["menu"];
                    _waitingMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Waiting;
                    Console.WriteLine("Запущена музыка меню (как ожидание)");
                }
                else if (_soundFiles.ContainsKey("background"))
                {
                    _waitingMusicPlayer.SoundLocation = _soundFiles["background"];
                    _waitingMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Waiting;
                    Console.WriteLine("Запущена фоновая музыка (как ожидание)");
                }
                else
                {
                    Console.WriteLine("Файл музыки ожидания не найден (ожидаются: waiting.wav, menu.wav, background.wav)");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка воспроизведения музыки ожидания: {ex.Message}");
                _currentMusicMode = MusicMode.None;
            }
        }

        // Игровая музыка (играет во время раунда)
        public void PlayGameMusic()
        {
            if (_isMuted || _disposed) return;

            try
            {
                StopAllMusic();

                if (_soundFiles.ContainsKey("game"))
                {
                    _gameMusicPlayer.SoundLocation = _soundFiles["game"];
                    _gameMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Game;                   
                }
                else if (_soundFiles.ContainsKey("playing"))
                {
                    _gameMusicPlayer.SoundLocation = _soundFiles["playing"];
                    _gameMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Game;
                }
                else if (_soundFiles.ContainsKey("ingame"))
                {
                    _gameMusicPlayer.SoundLocation = _soundFiles["ingame"];
                    _gameMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Game;
                }
            }
            catch (Exception ex)
            {
                _currentMusicMode = MusicMode.None;
            }
        }

        // Грустная музыка (при завершении времени)
        public void PlaySadMusic()
        {
            if (_isMuted || _disposed) return;

            try
            {
                // Останавливаем всю музыку
                StopAllMusic();

                // Пытаемся воспроизвести грустную музыку
                if (_soundFiles.ContainsKey("sad"))
                {
                    _sadMusicPlayer.SoundLocation = _soundFiles["sad"];
                    _sadMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Sad;
                    Console.WriteLine("Запущена грустная музыка");
                }
                else if (_soundFiles.ContainsKey("failure"))
                {
                    _sadMusicPlayer.SoundLocation = _soundFiles["failure"];
                    _sadMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Sad;
                    Console.WriteLine("Запущена музыка провала (как грустная)");
                }
                else if (_soundFiles.ContainsKey("lose"))
                {
                    _sadMusicPlayer.SoundLocation = _soundFiles["lose"];
                    _sadMusicPlayer.PlayLooping();
                    _currentMusicMode = MusicMode.Sad;
                    Console.WriteLine("Запущена музыка проигрыша");
                }
                else
                {
                    Console.WriteLine("Файл грустной музыки не найден (ожидаются: sad.wav, failure.wav, lose.wav)");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка воспроизведения грустной музыки: {ex.Message}");
                _currentMusicMode = MusicMode.None;
            }
        }

        public void StopAllMusic()
        {
            try
            {
                _waitingMusicPlayer?.Stop();
                _gameMusicPlayer?.Stop();
                _sadMusicPlayer?.Stop();
                _currentMusicMode = MusicMode.None;
                Console.WriteLine("Вся музыка остановлена");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка остановки музыки: {ex.Message}");
            }
        }

        public void Mute()
        {
            _isMuted = true;
            StopAllMusic();
            Console.WriteLine("Звук выключен");
        }

        public void Unmute()
        {
            _isMuted = false;
            Console.WriteLine("Звук включен");

            // Восстанавливаем предыдущий режим музыки
            switch (_currentMusicMode)
            {
                case MusicMode.Waiting:
                    PlayWaitingMusic();
                    break;
                case MusicMode.Game:
                    PlayGameMusic();
                    break;
                case MusicMode.Sad:
                    PlaySadMusic();
                    break;
            }
        }

        public void ToggleMute()
        {
            if (_isMuted)
                Unmute();
            else
                Mute();
        }

        public void Dispose()
        {
            _disposed = true;
            StopAllMusic();
            _waitingMusicPlayer?.Dispose();
            _gameMusicPlayer?.Dispose();
            _sadMusicPlayer?.Dispose();
            Console.WriteLine("AudioManager освобожден");
        }
    }
}