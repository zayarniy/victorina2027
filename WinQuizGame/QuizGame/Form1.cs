using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace QuizGame
{
    public partial class Form1 : Form
    {
        // === ЭЛЕМЕНТЫ УПРАВЛЕНИЯ ===
        private ListBox _lstCategories;
        private Label _lblCategoryInfo;
        private Label _lblStatus;
        private Button _btnStartRound;
        private Button _btnPause;
        private Button _btnStop;
        private Button _btnRandom;
        private Button _btnSettings;

        private UdpListener _udpListener;
        private Timer _uiUpdateTimer;

        // === ПАНЕЛИ СТАТУСА ИГРОКОВ ===
        private Panel _playerStatusPanel;
        private Label[] _lblPlayerNames;
        private Label[] _lblPlayerMacs;
        private Label[] _lblPlayerStatus;
        private Label[] _lblPlayerScores;
        private Label[] _lblPlayerPressStatus;
        private PictureBox[] _pbPlayerIndicators;

        // === ДАННЫЕ ===
        private string _selectedCategory = "";
        private List<string> _musicFiles = new List<string>();
        private Dictionary<string, bool> _playerConnectionStatus = new Dictionary<string, bool>();

        // === ИГРОКИ (MAC-адреса) ===
        private readonly string[] _playerMacs = new string[]
        {
            "AA:BB:CC:DD:EE:01",  // Игрок 1
            "AA:BB:CC:DD:EE:02",  // Игрок 2
            "AA:BB:CC:DD:EE:03"   // Игрок 3
        };
        private readonly string[] _playerNames = new string[]
        {
            "Игрок 1",
            "Игрок 2",
            "Игрок 3"
        };
        private readonly Color[] _playerColors = new Color[]
        {
            Color.Red,
            Color.Blue,
            Color.Green
        };

        public Form1()
        {
            InitializeComponent();
            InitializeGame();
        }

        private void InitializeComponent()
        {
            _udpListener = UdpListener.Instance;
            _udpListener.OnPress += OnButtonPress;
            _udpListener.OnHeartbeat += OnHeartbeat;
            _udpListener.Start();

            // Таймер для обновления UI (статус подключения)
            _uiUpdateTimer = new Timer { Interval = 2000 };
            _uiUpdateTimer.Tick += (s, e) => UpdateAllPlayerStatuses();
            _uiUpdateTimer.Start();

            // Инициализация
            for (int i = 0; i < 3; i++)
            {
                UpdatePlayerStatus(i, false);
            }
            // ============================================
            // 1. НАСТРОЙКА ФОРМЫ
            // ============================================
            this.Text = "🎵 Угадай мелодию";
            this.Size = new Size(1600, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 45);

            // ============================================
            // 2. ЛЕВАЯ ПАНЕЛЬ - КАТЕГОРИИ
            // ============================================
            var leftPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 350,
                BackColor = Color.FromArgb(40, 40, 60),
                Padding = new Padding(15)
            };

            var lblTitle = new Label
            {
                Text = "🎵 ВЫБОР ТЕМЫ",
                ForeColor = Color.White,
                Font = new Font("Arial", 16, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 40
            };
            leftPanel.Controls.Add(lblTitle);

            _lstCategories = new ListBox
            {
                Dock = DockStyle.Top,
                Height = 400,
                BackColor = Color.FromArgb(50, 50, 70),
                ForeColor = Color.White,
                Font = new Font("Arial", 12),
                BorderStyle = BorderStyle.None
            };
            leftPanel.Controls.Add(_lstCategories);

            _lblCategoryInfo = new Label
            {
                Dock = DockStyle.Top,
                ForeColor = Color.LightGray,
                Font = new Font("Arial", 10),
                Height = 40,
                Text = "Выберите тему"
            };
            leftPanel.Controls.Add(_lblCategoryInfo);

            var btnScan = new Button
            {
                Text = "🔄 Обновить",
                Dock = DockStyle.Top,
                Height = 35,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            btnScan.Click += (s, e) => LoadCategories();
            leftPanel.Controls.Add(btnScan);

            _btnSettings = new Button
            {
                Text = "⚙️ Настройки пультов",
                Dock = DockStyle.Bottom,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White
            };
            _btnSettings.Click += BtnSettings_Click;
            leftPanel.Controls.Add(_btnSettings);

            this.Controls.Add(leftPanel);

            // ============================================
            // 3. ЦЕНТРАЛЬНАЯ ПАНЕЛЬ - ИГРА
            // ============================================
            var centerPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };

            _lblStatus = new Label
            {
                Text = "🎵 ГОТОВ К ИГРЕ",
                ForeColor = Color.White,
                Font = new Font("Arial", 28, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 70,
                TextAlign = ContentAlignment.MiddleCenter
            };
            centerPanel.Controls.Add(_lblStatus);

            // Кнопки управления
            var buttonPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 60,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 10, 0, 0)
            };

            _btnStartRound = new Button
            {
                Text = "▶ НАЧАТЬ РАУНД",
                Size = new Size(180, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 200, 0),
                ForeColor = Color.White,
                Font = new Font("Arial", 12, FontStyle.Bold),
                Enabled = false
            };
            buttonPanel.Controls.Add(_btnStartRound);

            _btnPause = new Button
            {
                Text = "⏸ Пауза",
                Size = new Size(100, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                Font = new Font("Arial", 10),
                Visible = false
            };
            buttonPanel.Controls.Add(_btnPause);

            _btnStop = new Button
            {
                Text = "⏹ Стоп",
                Size = new Size(100, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                Font = new Font("Arial", 10),
                Visible = false
            };
            buttonPanel.Controls.Add(_btnStop);

            _btnRandom = new Button
            {
                Text = "🎲 Случайно",
                Size = new Size(100, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                Font = new Font("Arial", 10),
                Visible = false
            };
            buttonPanel.Controls.Add(_btnRandom);

            centerPanel.Controls.Add(buttonPanel);

            // Подписка на события
            _lstCategories.SelectedIndexChanged += CategorySelected;
            _btnStartRound.Click += BtnStartRound_Click;

            this.Controls.Add(centerPanel);

            // ============================================
            // 4. ПРАВАЯ ПАНЕЛЬ - СТАТУС ИГРОКОВ
            // ============================================
            _playerStatusPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 300,
                BackColor = Color.FromArgb(40, 40, 60),
                Padding = new Padding(10)
            };

            var statusTitle = new Label
            {
                Text = "🟢 СТАТУС ПУЛЬТОВ",
                ForeColor = Color.White,
                Font = new Font("Arial", 14, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 40,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _playerStatusPanel.Controls.Add(statusTitle);

            // Создаём панели для каждого игрока
            _lblPlayerNames = new Label[3];
            _lblPlayerMacs = new Label[3];
            _lblPlayerStatus = new Label[3];
            _lblPlayerScores = new Label[3];
            _lblPlayerPressStatus = new Label[3];
            _pbPlayerIndicators = new PictureBox[3];

            for (int i = 0; i < 3; i++)
            {
                var playerPanel = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 110,
                    BackColor = Color.FromArgb(50, 50, 70),
                    Margin = new Padding(0, 5, 0, 5),
                    Padding = new Padding(10)
                };

                // Индикатор подключения (круг)
                _pbPlayerIndicators[i] = new PictureBox
                {
                    Location = new Point(10, 10),
                    Size = new Size(20, 20),
                    BackColor = Color.Gray,
                    BorderStyle = BorderStyle.None
                };
                // Рисуем круг
                _pbPlayerIndicators[i].Paint += (s, e) =>
                {
                    var pb = s as PictureBox;
                    if (pb != null)
                    {
                        e.Graphics.FillEllipse(new SolidBrush(pb.BackColor), 0, 0, pb.Width - 1, pb.Height - 1);
                    }
                };
                playerPanel.Controls.Add(_pbPlayerIndicators[i]);

                // Имя игрока
                _lblPlayerNames[i] = new Label
                {
                    Text = _playerNames[i],
                    ForeColor = _playerColors[i],
                    Font = new Font("Arial", 14, FontStyle.Bold),
                    Location = new Point(40, 8),
                    Width = 120
                };
                playerPanel.Controls.Add(_lblPlayerNames[i]);

                // MAC-адрес
                _lblPlayerMacs[i] = new Label
                {
                    Text = _playerMacs[i],
                    ForeColor = Color.LightGray,
                    Font = new Font("Consolas", 9),
                    Location = new Point(40, 32),
                    Width = 200
                };
                playerPanel.Controls.Add(_lblPlayerMacs[i]);

                // Статус подключения
                _lblPlayerStatus[i] = new Label
                {
                    Text = "⏳ Ожидание...",
                    ForeColor = Color.Yellow,
                    Font = new Font("Arial", 9),
                    Location = new Point(40, 52),
                    Width = 150
                };
                playerPanel.Controls.Add(_lblPlayerStatus[i]);

                // Статус нажатия в раунде
                _lblPlayerPressStatus[i] = new Label
                {
                    Text = "⏸ Не нажал",
                    ForeColor = Color.Gray,
                    Font = new Font("Arial", 9),
                    Location = new Point(40, 72),
                    Width = 150
                };
                playerPanel.Controls.Add(_lblPlayerPressStatus[i]);

                // Очки
                _lblPlayerScores[i] = new Label
                {
                    Text = "⭐ 0",
                    ForeColor = Color.Gold,
                    Font = new Font("Arial", 12, FontStyle.Bold),
                    Location = new Point(180, 8),
                    Width = 100,
                    TextAlign = ContentAlignment.MiddleRight
                };
                playerPanel.Controls.Add(_lblPlayerScores[i]);

                _playerStatusPanel.Controls.Add(playerPanel);
            }

            this.Controls.Add(_playerStatusPanel);

            // ============================================
            // 5. ПОДПИСКА НА СОБЫТИЯ
            // ============================================
            _btnPause.Click += (s, e) => { /* Логика паузы */ };
            _btnStop.Click += (s, e) => { /* Логика стоп */ };
            _btnRandom.Click += (s, e) => { /* Логика случайной песни */ };

            // ============================================
            // 6. ЗАГРУЗКА КАТЕГОРИЙ
            // ============================================
            LoadCategories();
        }

        private void InitializeGame()
        {
            // Инициализация статуса подключения
            foreach (var mac in _playerMacs)
            {
                _playerConnectionStatus[mac] = false;
            }
        }

        private void LoadCategories()
        {
            string musicPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Music");

            if (!Directory.Exists(musicPath))
            {
                Directory.CreateDirectory(musicPath);
                _lstCategories.Items.Add("(Создайте папки с музыкой)");
                return;
            }

            var categories = Directory.GetDirectories(musicPath)
                                      .Select(Path.GetFileName)
                                      .Where(d => d != null)
                                      .ToList();

            _lstCategories.Items.Clear();
            foreach (var cat in categories)
            {
                _lstCategories.Items.Add(cat);
            }

            if (_lstCategories.Items.Count > 0)
            {
                _lstCategories.SelectedIndex = 0;
            }
        }

        private void CategorySelected(object? sender, EventArgs e)
        {
            if (_lstCategories == null || _lblCategoryInfo == null) return;
            if (_lstCategories.SelectedItem == null) return;

            _selectedCategory = _lstCategories.SelectedItem.ToString();
            string musicPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Music", _selectedCategory);

            if (!Directory.Exists(musicPath))
            {
                _lblCategoryInfo.Text = $"❌ Папка '{_selectedCategory}' не найдена!";
                _musicFiles = new List<string>();
                _btnStartRound.Enabled = false;
                return;
            }

            _musicFiles = Directory.GetFiles(musicPath, "*.mp3").ToList();
            _musicFiles.AddRange(Directory.GetFiles(musicPath, "*.wav"));
            _musicFiles.AddRange(Directory.GetFiles(musicPath, "*.flac"));

            _lblCategoryInfo.Text = $"🎵 {_selectedCategory} ({_musicFiles.Count} песен)";
            _btnStartRound.Enabled = _musicFiles.Count > 0;
        }

        private void BtnStartRound_Click(object? sender, EventArgs e)
        {
            if (_musicFiles == null || _musicFiles.Count == 0)
            {
                MessageBox.Show("Нет музыкальных файлов!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _lblStatus.Text = "🎵 РАУНД НАЧАЛСЯ!";
            _lblStatus.ForeColor = Color.Yellow;
            _btnStartRound.Enabled = false;
            _btnPause.Visible = true;
            _btnStop.Visible = true;
            _btnRandom.Visible = true;

            // Сброс статусов нажатия
            for (int i = 0; i < 3; i++)
            {
                _lblPlayerPressStatus[i].Text = "⏸ Не нажал";
                _lblPlayerPressStatus[i].ForeColor = Color.Gray;
            }

            // Выбираем случайную песню
            var random = new Random();
            string randomSong = _musicFiles[random.Next(_musicFiles.Count)];
            string songName = Path.GetFileName(randomSong);

            _lblStatus.Text = $"🎵 ИГРАЕТ: {songName}";
            _lblStatus.ForeColor = Color.LightGreen;

            // В реальной игре здесь будет вызов MusicPlayer.Play(randomSong)
            Console.WriteLine($"Воспроизводится: {randomSong}");
        }

        private void BtnSettings_Click(object? sender, EventArgs e)
        {
            // Открываем окно настроек
            //MessageBox.Show("Настройки пультов будут здесь", "Настройки", MessageBoxButtons.OK);
            var settingsForm = new SettingsForm();
    settingsForm.ShowDialog();
        }

        /// <summary>
        /// Обновляет статус подключения игрока
        /// </summary>
        public void UpdatePlayerStatus(int playerIndex, bool isConnected)
        {
            if (playerIndex < 0 || playerIndex >= 3) return;

            _playerConnectionStatus[_playerMacs[playerIndex]] = isConnected;

            // Обновляем индикатор
            _pbPlayerIndicators[playerIndex].BackColor = isConnected ? Color.Green : Color.Red;
            _pbPlayerIndicators[playerIndex].Refresh();

            // Обновляем текстовый статус
            _lblPlayerStatus[playerIndex].Text = isConnected ? "✅ Подключен" : "❌ Отключен";
            _lblPlayerStatus[playerIndex].ForeColor = isConnected ? Color.LightGreen : Color.Red;
        }

        /// <summary>
        /// Обновляет статус нажатия игрока в текущем раунде
        /// </summary>
        public void UpdatePlayerPressStatus(int playerIndex, bool hasPressed)
        {
            if (playerIndex < 0 || playerIndex >= 3) return;

            if (hasPressed)
            {
                _lblPlayerPressStatus[playerIndex].Text = "✅ НАЖАЛ!";
                _lblPlayerPressStatus[playerIndex].ForeColor = Color.LightGreen;
            }
            else
            {
                _lblPlayerPressStatus[playerIndex].Text = "⏸ Не нажал";
                _lblPlayerPressStatus[playerIndex].ForeColor = Color.Gray;
            }
        }

        /// <summary>
        /// Обновляет очки игрока
        /// </summary>
        public void UpdatePlayerScore(int playerIndex, int score)
        {
            if (playerIndex < 0 || playerIndex >= 3) return;
            _lblPlayerScores[playerIndex].Text = $"⭐ {score}";
        }

        /// <summary>
        /// Обработчик нажатия кнопки (вызывается из UdpListener)
        /// </summary>
        public void OnButtonPress(string mac, ulong pressTime)
        {
            // Ищем игрока по MAC-адресу
            int playerIndex = Array.IndexOf(_playerMacs, mac);
            if (playerIndex == -1) return;

            // Обновляем статус нажатия
            UpdatePlayerPressStatus(playerIndex, true);

            // Здесь будет логика определения победителя
            // и звуковое сопровождение

            Console.WriteLine($"🔴 Игрок {playerIndex + 1} нажал кнопку!");
        }
    }
}