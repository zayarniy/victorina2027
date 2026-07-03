using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace ButtonMonitor
{
    public partial class MainForm : Form
    {
        // ===== КОНФИГУРАЦИЯ ИГРОКОВ =====
        private readonly List<PlayerConfig> _players = new()
        {
            new PlayerConfig { Id = 1, Name = "Игрок 1", Mac = "24:4C:AB:6C:5D:D0", Color = Color.Red },
            new PlayerConfig { Id = 2, Name = "Игрок 2", Mac = "24:4C:AB:6C:9A:53", Color = Color.Blue },
            new PlayerConfig { Id = 3, Name = "Игрок 3", Mac = "24:4C:AB:6C:5C:98", Color = Color.Green }
        };

        // ===== КОМПОНЕНТЫ =====
        private UdpListener _udpListener;
        private System.Windows.Forms.Timer _updateTimer;

        // Контролы
        private Panel _statusPanel;
        private Label _lblTitle;
        private Label _lblStatus;
        private ListView _listView;
        private Button _btnStart;
        private Button _btnStop;
        private Button _btnClear;
        private RichTextBox _rtbLog;

        public MainForm()
        {
            InitializeComponent();
            InitializeGame();
        }

        private void InitializeComponent()
        {
            this.Text = "🎯 Мониторинг кнопок";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(30, 30, 45);
            this.FormClosing += MainForm_FormClosing;

            // ===== ВЕРХНЯЯ ПАНЕЛЬ =====
            _lblTitle = new Label
            {
                Text = "🎯 МОНИТОРИНГ КНОПОК",
                ForeColor = Color.White,
                Font = new Font("Arial", 18, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(40, 40, 60)
            };
            this.Controls.Add(_lblTitle);

            // ===== СТАТУС =====
            _lblStatus = new Label
            {
                Text = "🟡 Ожидание подключения...",
                ForeColor = Color.Yellow,
                Font = new Font("Arial", 12),
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(35, 35, 50)
            };
            this.Controls.Add(_lblStatus);

            // ===== LISTVIEW СО СТАТУСОМ ИГРОКОВ =====
            _listView = new ListView
            {
                Dock = DockStyle.Top,
                Height = 200,
                BackColor = Color.FromArgb(45, 45, 65),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11),
                FullRowSelect = true,
                GridLines = false,
                BorderStyle = BorderStyle.None,
                View = View.Details
            };
            _listView.Columns.Add("Статус", 70, HorizontalAlignment.Center);
            _listView.Columns.Add("Игрок", 120, HorizontalAlignment.Left);
            _listView.Columns.Add("MAC-адрес", 180, HorizontalAlignment.Left);
            _listView.Columns.Add("Состояние", 130, HorizontalAlignment.Left);
            _listView.Columns.Add("Последний сигнал", 160, HorizontalAlignment.Left);
            _listView.Columns.Add("Нажатий", 100, HorizontalAlignment.Center);
            this.Controls.Add(_listView);

            // ===== КНОПКИ УПРАВЛЕНИЯ =====
            var buttonPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 50,
                BackColor = Color.FromArgb(40, 40, 60)
            };

            _btnStart = new Button
            {
                Text = "▶ Старт",
                Size = new Size(100, 35),
                Location = new Point(10, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 180, 0),
                ForeColor = Color.White,
                Font = new Font("Arial", 10, FontStyle.Bold)
            };
            _btnStart.Click += BtnStart_Click;
            buttonPanel.Controls.Add(_btnStart);

            _btnStop = new Button
            {
                Text = "⏹ Стоп",
                Size = new Size(100, 35),
                Location = new Point(120, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(180, 0, 0),
                ForeColor = Color.White,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Enabled = false
            };
            _btnStop.Click += BtnStop_Click;
            buttonPanel.Controls.Add(_btnStop);

            _btnClear = new Button
            {
                Text = "🗑 Очистить",
                Size = new Size(100, 35),
                Location = new Point(230, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 80),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _btnClear.Click += (s, e) => _rtbLog.Clear();
            buttonPanel.Controls.Add(_btnClear);

            // Статус подключения в углу
            var lblCount = new Label
            {
                Text = "Подключено: 0/3",
                ForeColor = Color.LightGray,
                Font = new Font("Arial", 10),
                Location = new Point(700, 15),
                Width = 150,
                TextAlign = ContentAlignment.MiddleRight
            };
            lblCount.Name = "lblCount";
            buttonPanel.Controls.Add(lblCount);

            this.Controls.Add(buttonPanel);

            // ===== ЛОГ СОБЫТИЙ =====
            var lblLogTitle = new Label
            {
                Text = "📋 Лог событий",
                ForeColor = Color.LightGray,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25,
                Padding = new Padding(5, 5, 0, 0),
                BackColor = Color.FromArgb(35, 35, 50)
            };
            this.Controls.Add(lblLogTitle);

            _rtbLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(20, 20, 30),
                ForeColor = Color.LightGreen,
                Font = new Font("Consolas", 10),
                ReadOnly = true,
                BorderStyle = BorderStyle.None
            };
            this.Controls.Add(_rtbLog);
        }

        private void InitializeGame()
        {
            // Создаём UDP-слушатель
            _udpListener = new UdpListener(41234);
            _udpListener.OnPress += OnButtonPress;
            _udpListener.OnHeartbeat += OnHeartbeat;

            // Таймер обновления UI
            _updateTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _updateTimer.Tick += (s, e) => UpdateStatus();
            _updateTimer.Start();

            // Заполняем список игроков
            UpdatePlayerList();
            UpdateStatus();
        }

        private void BtnStart_Click(object? sender, EventArgs e)
        {
            _udpListener.Start();
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
            _lblStatus.Text = "🟢 Сервер запущен. Ожидание подключений...";
            _lblStatus.ForeColor = Color.LightGreen;
            Log("🚀 Сервер запущен на порту 41234");
        }

        private void BtnStop_Click(object? sender, EventArgs e)
        {
            _udpListener.Stop();
            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
            _lblStatus.Text = "🔴 Сервер остановлен";
            _lblStatus.ForeColor = Color.Red;
            Log("⏹ Сервер остановлен");
            UpdatePlayerList();
        }

        private void OnHeartbeat(string mac)
        {
            this.Invoke((MethodInvoker)delegate
            {
                var player = _players.Find(p => p.Mac == mac);
                if (player != null)
                {
                    player.LastHeartbeat = DateTime.Now;
                    Log($"💓 Heartbeat от {player.Name} ({mac})", Color.DarkGray);
                    UpdatePlayerList();
                    UpdateStatus();
                }
            });
        }

        private void OnButtonPress(string mac, ulong pressTime)
        {
            this.Invoke((MethodInvoker)delegate
            {
                var player = _players.Find(p => p.Mac == mac);
                if (player != null)
                {
                    player.PressCount++;
                    player.LastPressTime = DateTime.Now;
                    Log($"🔴 НАЖАТИЕ! {player.Name} (время: {pressTime} мкс)", Color.LightGreen);
                    UpdatePlayerList();
                    UpdateStatus();
                }
                else
                {
                    Log($"⚠️ Неизвестный MAC: {mac}", Color.Yellow);
                }
            });
        }

        private void UpdateStatus()
        {
            int connected = 0;
            foreach (var p in _players)
            {
                if (_udpListener.IsAlive(p.Mac))
                    connected++;
            }

            var lblCount = this.Controls.Find("lblCount", true)[0] as Label;
            if (lblCount != null)
            {
                lblCount.Text = $"Подключено: {connected}/{_players.Count}";
                lblCount.ForeColor = connected > 0 ? Color.LightGreen : Color.Red;
            }
        }

        private void UpdatePlayerList()
        {
            _listView.Items.Clear();

            foreach (var player in _players)
            {
                bool isConnected = _udpListener.IsAlive(player.Mac);
                DateTime? lastHb = _udpListener.GetLastHeartbeat(player.Mac);
                string lastHbStr = lastHb.HasValue ? lastHb.Value.ToString("HH:mm:ss") : "—";

                var item = new ListViewItem
                {
                    Text = isConnected ? "🟢" : "🔴",
                    ForeColor = isConnected ? Color.LightGreen : Color.Red
                };

                item.SubItems.Add(player.Name);
                item.SubItems.Add(player.Mac);
                item.SubItems.Add(isConnected ? "✅ Подключен" : "❌ Отключен");
                item.SubItems.Add(lastHbStr);
                item.SubItems.Add(player.PressCount.ToString());

                item.BackColor = isConnected ? Color.FromArgb(50, 70, 50) : Color.FromArgb(70, 50, 50);

                _listView.Items.Add(item);
            }

            // Подсветка последнего нажатия
            foreach (ListViewItem item in _listView.Items)
            {
                var player = _players.Find(p => p.Name == item.SubItems[1].Text);
                if (player != null && player.PressCount > 0)
                {
                    // Можно подсветить
                }
            }
        }

        private void Log(string message, Color? color = null)
        {
            if (_rtbLog.InvokeRequired)
            {
                _rtbLog.Invoke((MethodInvoker)delegate { Log(message, color); });
                return;
            }

            var time = DateTime.Now.ToString("HH:mm:ss");
            var text = $"[{time}] {message}";

            if (color.HasValue)
            {
                _rtbLog.SelectionStart = _rtbLog.TextLength;
                _rtbLog.SelectionLength = 0;
                _rtbLog.SelectionColor = color.Value;
                _rtbLog.AppendText(text + "\n");
                _rtbLog.SelectionColor = _rtbLog.ForeColor;
            }
            else
            {
                _rtbLog.AppendText(text + "\n");
            }

            _rtbLog.ScrollToCaret();
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _udpListener?.Dispose();
            _updateTimer?.Stop();
        }
    }

    // ===== КЛАСС ИГРОКА =====
    public class PlayerConfig
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Mac { get; set; } = "";
        public Color Color { get; set; } = Color.White;
        public int PressCount { get; set; } = 0;
        public DateTime? LastHeartbeat { get; set; }
        public DateTime? LastPressTime { get; set; }
    }
}