using System.Net;
using System.Net.Sockets;
using System.Text;

namespace QuizGameServer
{
    class Program
    {
        // ==================== НАСТРОЙКИ ====================
        private const int ListenPort = 41234;
        private const int RoundPauseSeconds = 5;
        private const int WaitForOtherPlayersMs = 300;
        private const int HeartbeatTimeoutMs = 15000;  // 15 секунд без heartbeat = отключён
        // =================================================

        private static readonly Dictionary<string, string> Players = new()
        {
            { "24:4C:AB:6C:5D:D0", "Игрок 1" },
            { "24:4C:AB:6C:9A:53", "Игрок 2" },
            {"24:4C:AB:6C:5C:98", "Игрок 3" }
            // Добавьте остальных игроков
        };

        // Словарь для отслеживания последнего heartbeat
        private static readonly Dictionary<string, DateTime> _lastHeartbeat = new();

        private static bool _roundActive = false;
        private static List<(string mac, ulong pressTime)> _presses = new();
        private static bool _waitingForResults = false;

        static void Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════╗");
            Console.WriteLine("║   🎵 УГАДАЙ МЕЛОДИЮ - СЕРВЕР            ║");
            Console.WriteLine("╚═══════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"📡 Слушаем порт {ListenPort}");
            Console.WriteLine($"⏱  Пауза между раундами: {RoundPauseSeconds} сек.");
            Console.WriteLine($"⏱  Ожидание остальных игроков: {WaitForOtherPlayersMs} мс");
            Console.WriteLine($"💓 Heartbeat таймаут: {HeartbeatTimeoutMs / 1000} сек.");
            Console.WriteLine();

            // Запускаем фоновую задачу для проверки heartbeat
            _ = Task.Run(CheckHeartbeats);

            StartNewRound();

            try
            {
                Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Bind(new IPEndPoint(IPAddress.Any, ListenPort));

                byte[] buffer = new byte[1024];

                while (true)
                {
                    EndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    int received = socket.ReceiveFrom(buffer, ref senderEndPoint);
                    string message = Encoding.UTF8.GetString(buffer, 0, received);

                    ProcessPacket(message);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void ProcessPacket(string message)
        {
            string[] parts = message.Split('|');
            if (parts.Length < 2) return;

            string type = parts[0];
            string mac = parts[1];

            // Обновляем время последнего heartbeat для любого пакета
            if (Players.ContainsKey(mac))
            {
                _lastHeartbeat[mac] = DateTime.Now;
            }

            switch (type)
            {
                case "HEARTBEAT":
                    HandleHeartbeat(mac);
                    break;

                case "PRESS":
                    if (parts.Length == 3 && ulong.TryParse(parts[2], out ulong pressTime))
                    {
                        HandlePress(mac, pressTime);
                    }
                    break;
            }
        }

        static void HandleHeartbeat(string mac)
        {
            if (Players.TryGetValue(mac, out string? name))
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"💓 Heartbeat от {name} ({mac})");
                Console.ResetColor();
            }
        }

        static void HandlePress(string mac, ulong pressTime)
        {
            if (!_roundActive) return;
            if (!Players.TryGetValue(mac, out string? playerName)) return;

            if (_presses.Count == 0)
            {
                _waitingForResults = true;
                _ = Task.Run(async () =>
                {
                    await Task.Delay(WaitForOtherPlayersMs);
                    if (_waitingForResults && _roundActive)
                    {
                        DetermineWinner();
                    }
                });
            }

            _presses.Add((mac, pressTime));
            Console.WriteLine($"   📥 {playerName} нажал! (время: {pressTime})");
        }

        static void DetermineWinner()
        {
            if (!_waitingForResults || _presses.Count == 0) return;
            _waitingForResults = false;

            var winner =_presses[0]; // _presses.OrderBy(p => p.pressTime).First();
            string winnerName = Players[winner.mac];

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n🏆 {winnerName} ПОБЕДИТЕЛЬ!");
            Console.WriteLine($"   Всего нажатий в раунде: {_presses.Count}");
            Console.ResetColor();

            Console.WriteLine("\n📊 Результаты:");
            foreach (var press in _presses.OrderBy(p => p.pressTime))
            {
                string name = Players[press.mac];
                string medal = press.mac == winner.mac ? "🏆" : "  ";
                Console.WriteLine($"   {medal} {name}: {press.pressTime} мкс");
            }
            Console.WriteLine();

            _roundActive = false;
            _presses.Clear();

            _ = Task.Run(async () =>
            {
                await Task.Delay(RoundPauseSeconds * 1000);
                StartNewRound();
            });
        }

        static void StartNewRound()
        {
            _roundActive = true;
            _waitingForResults = false;
            _presses.Clear();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"🎵 НОВЫЙ РАУНД НАЧАЛСЯ!");
            Console.ResetColor();
            Console.WriteLine();
        }

        // ===== ФОНОВАЯ ЗАДАЧА: Проверка heartbeat =====
        static async Task CheckHeartbeats()
        {
            while (true)
            {
                await Task.Delay(5000);  // Проверяем каждые 5 секунд

                var now = DateTime.Now;
                foreach (var player in Players)
                {
                    if (_lastHeartbeat.TryGetValue(player.Key, out DateTime lastTime))
                    {
                        if ((now - lastTime).TotalMilliseconds > HeartbeatTimeoutMs)
                        {
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine($"⚠️ {player.Value} ОТКЛЮЧИЛСЯ (нет heartbeat)");
                            Console.ResetColor();
                            _lastHeartbeat.Remove(player.Key);
                        }
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"⏳ {player.Value} ещё не подключился (ожидание heartbeat)");
                        Console.ResetColor();
                    }
                }
                Console.WriteLine();
            }
        }
    }
}