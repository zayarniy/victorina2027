using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuizGame
{
    public partial class SettingsForm : Form
    {
        private UdpListener _udpListener;
        private Timer _updateTimer;

        private ListView _listViewPlayers;
        private Label _lblServerStatus;
        private Button _btnRefresh;
        private Button _btnClose;

        // Словарь игроков
        private readonly Dictionary<string, string> _players = new()
        {
            { "24:4C:AB:6C:5D:D0", "Игрок 1" },
            { "24:4C:AB:6C:9A:53", "Игрок 2" },
            { "24:4C:AB:6C:5C:98", "Игрок 3" }
        };

        public SettingsForm()
        {
            InitializeComponent();
            InitializeSettings();
        }

        private void OnHeartbeat(string mac)
        {
            int playerIndex = Array.IndexOf(_playerMacs, mac);
            if (playerIndex == -1) return;

            Console.WriteLine($"❤️ Heartbeat от {mac}");

            this.Invoke((MethodInvoker)delegate
            {
                UpdatePlayerStatus(playerIndex, true);
            });
        }

        private void OnButtonPress(string mac, ulong pressTime)
        {
            int playerIndex = Array.IndexOf(_playerMacs, mac);
            if (playerIndex == -1) return;

            Console.WriteLine($"🔴 Нажатие от {mac} (игрок {playerIndex + 1})");

            this.Invoke((MethodInvoker)delegate
            {
                UpdatePlayerPressStatus(playerIndex, true);
            });
        }

        private void UpdateAllPlayerStatuses()
        {
            for (int i = 0; i < 3; i++)
            {
                bool isAlive = _udpListener.IsAlive(_playerMacs[i]);
                UpdatePlayerStatus(i, isAlive);
            }
        }

        private void UpdatePlayerStatus(int playerIndex, bool isConnected)
        {
            if (playerIndex < 0 || playerIndex >= 3) return;

            _pbPlayerIndicators[playerIndex].BackColor = isConnected ? Color.Green : Color.Red;
            _pbPlayerIndicators[playerIndex].Refresh();

            _lblPlayerStatus[playerIndex].Text = isConnected ? "✅ Подключен" : "❌ Отключен";
            _lblPlayerStatus[playerIndex].ForeColor = isConnected ? Color.LightGreen : Color.Red;
        }

        private void BtnSettings_Click(object? sender, EventArgs e)
        {
            // Открываем окно настроек (оно будет использовать тот же UdpListener)
            var settingsForm = new SettingsForm();
            settingsForm.ShowDialog();
        }
}

        private void InitializeSettings()
        {
            // Используем общий экземпляр UdpListener
            _udpListener = UdpListener.Instance;
            _udpListener.OnHeartbeat += OnHeartbeat;

            // Таймер обновления
            _updateTimer = new Timer { Interval = 2000 };
            _updateTimer.Tick += (s, e) => UpdatePlayerList();
            _updateTimer.Start();

            // Первичное обновление
            UpdatePlayerList();
            UpdateServerStatus();
        }

        private void OnHeartbeat(string mac)
        {
            // Просто обновляем список при получении heartbeat
            this.Invoke((MethodInvoker)delegate
            {
                UpdatePlayerList();
            });
        }

        private void UpdatePlayerList()
        {
            _listViewPlayers.Items.Clear();

            foreach (var player in _players)
            {
                bool isConnected = _udpListener.IsAlive(player.Key);
                DateTime? lastTime = _udpListener.GetLastHeartbeat(player.Key);

                var item = new ListViewItem
                {
                    Text = isConnected ? "🟢" : "🔴",
                    ForeColor = isConnected ? Color.LightGreen : Color.Red
                };

                item.SubItems.Add(player.Value);
                item.SubItems.Add(player.Key);
                item.SubItems.Add(isConnected ? "✅ Подключен" : "❌ Отключен");
                item.SubItems.Add(isConnected && lastTime.HasValue ? lastTime.Value.ToString("HH:mm:ss") : "—");

                item.BackColor = isConnected ? Color.FromArgb(50, 70, 50) : Color.FromArgb(70, 50, 50);

                _listViewPlayers.Items.Add(item);
            }

            UpdateServerStatus();
        }

        private void UpdateServerStatus()
        {
            int connected = 0;
            foreach (var player in _players)
            {
                if (_udpListener.IsAlive(player.Key))
                    connected++;
            }
            _lblServerStatus.Text = $"🟢 Сервер запущен | Подключено: {connected}/{_players.Count}";
            _lblServerStatus.ForeColor = connected > 0 ? Color.LightGreen : Color.Yellow;
        }

        private void BtnRefresh_Click(object? sender, EventArgs e)
        {
            UpdatePlayerList();
        }

        private void SettingsForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _updateTimer?.Stop();
            // НЕ закрываем UdpListener — он общий для всего приложения!
        }

        private void InitializeComponent()
        {
            // ... (дизайн формы — можно взять из предыдущего ответа)
            // Важно: не создавать здесь новый UdpListener!
        }
    }
}