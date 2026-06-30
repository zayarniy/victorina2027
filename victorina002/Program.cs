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
        private const int WaitForOtherPlayersMs = 300;  // Ждём 300 мс, чтобы собрать все нажатия
        // =================================================

        private static readonly Dictionary<string, string> Players = new()
        {
            { "24:4C:AB:6C:5D:D0", "Игрок 1" },
            // Добавьте остальных игроков
        };

        private static bool _roundActive = false;
        private static DateTime _roundStartTime;
        private static List<(string mac, ulong pressTime)> _presses = new();
        private static bool _waitingForResults = false;
        private static DateTime _firstPressTime;

        static void Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════╗");
            Console.WriteLine("║   🎵 УГАДАЙ МЕЛОДИЮ - СЕРВЕР            ║");
            Console.WriteLine("╚═══════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"📡 Слушаем порт {ListenPort}");
            Console.WriteLine($"⏱  Пауза между раундами: {RoundPauseSeconds} сек.");
            Console.WriteLine($"⏱  Ожидание остальных игроков: {WaitForOtherPlayersMs} мс");
            Console.WriteLine();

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

                    string[] parts = message.Split('|');
                    if (parts.Length != 2) continue;

                    string mac = parts[0];
                    ulong pressTime = ulong.Parse(parts[1]);

                    // Обрабатываем нажатие
                    HandleButtonPress(mac, pressTime);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void HandleButtonPress(string mac, ulong pressTime)
        {
            // Игнорируем, если раунд не активен
            if (!_roundActive) return;

            // Проверяем, есть ли игрок
            if (!Players.TryGetValue(mac, out string? playerName)) return;

            // Запоминаем первое нажатие (для таймаута)
            if (_presses.Count == 0)
            {
                _firstPressTime = DateTime.Now;
                _waitingForResults = true;
                
                // Запускаем таймер для сбора результатов
                _ = Task.Run(async () =>
                {
                    await Task.Delay(WaitForOtherPlayersMs);
                    if (_waitingForResults && _roundActive)
                    {
                        DetermineWinner();
                    }
                });
            }

            // Добавляем нажатие в список
            _presses.Add((mac, pressTime));
            Console.WriteLine($"   📥 {playerName} нажал! (время: {pressTime})");
        }

        static void DetermineWinner()
        {
            if (!_waitingForResults || _presses.Count == 0) return;
            _waitingForResults = false;

            // Находим игрока с минимальным временем нажатия
            var winner = _presses.OrderBy(p => p.pressTime).First();
            string winnerName = Players[winner.mac];

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n🏆 {winnerName} ПОБЕДИТЕЛЬ!");
            Console.WriteLine($"   Всего нажатий в раунде: {_presses.Count}");
            Console.ResetColor();

            // Показываем всех игроков
            Console.WriteLine("\n📊 Результаты:");
            foreach (var press in _presses.OrderBy(p => p.pressTime))
            {
                string name = Players[press.mac];
                string medal = press.mac == winner.mac ? "🏆" : "  ";
                Console.WriteLine($"   {medal} {name}: {press.pressTime} мкс");
            }
            Console.WriteLine();

            // Завершаем раунд
            _roundActive = false;
            _presses.Clear();

            // Запускаем таймер на новый раунд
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
            Console.WriteLine($"   Нажимайте кнопки!");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}