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
        // =================================================

        private static readonly Dictionary<string, string> Players = new()
        {
            { "24:4C:AB:6C:5D:D0", "Игрок 1" },
            { "24:4C:AB:6C:9A:53", "Игрок 2" },
            {"24:4C:AB:6C:5C:98", "Игрок 3" }
            // Добавьте остальных игроков
        };

        private static bool _roundActive = false;
        private static string? _winnerMac = null;

        static void Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════╗");
            Console.WriteLine("║   🎵 УГАДАЙ МЕЛОДИЮ - СЕРВЕР            ║");
            Console.WriteLine("╚═══════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"📡 Слушаем UDP-пакеты на порту {ListenPort}");
            Console.WriteLine($"⏱  Пауза между раундами: {RoundPauseSeconds} сек.");
            Console.WriteLine("   (Нажмите Ctrl+C для выхода)");
            Console.WriteLine();

            // Запускаем первый раунд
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

                    // Парсим пакет (формат: MAC|время_нажатия)
                    string[] parts = message.Split('|');
                    if (parts.Length < 1) continue;

                    string mac = parts[0];
                    string pressTime = parts.Length > 1 ? parts[1] : "неизвестно";

                    // Проверяем, что это не Heartbeat
                    if (pressTime == "HB" || pressTime == "HEARTBEAT")
                    {
                        Console.WriteLine($"💓 Heartbeat от {GetPlayerName(mac)}");
                        continue;
                    }

                    // Обрабатываем нажатие
                    HandleButtonPress(mac);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static string GetPlayerName(string mac)
        {
            return Players.TryGetValue(mac, out string? name) ? name : "Неизвестный";
        }

        static void HandleButtonPress(string mac)
        {
            // Игнорируем, если раунд не активен
            if (!_roundActive)
            {
                Console.WriteLine($"   ⏸ Раунд не активен (игнорируем)");
                return;
            }

            // Игнорируем, если уже есть победитель
            if (_winnerMac != null)
            {
                Console.WriteLine($"   ⏸ Уже есть победитель (игнорируем)");
                return;
            }

            // Проверяем, есть ли такой игрок в списке
            if (!Players.TryGetValue(mac, out string? playerName))
            {
                Console.WriteLine($"   ⚠ Неизвестный MAC: {mac}");
                return;
            }

            // ===== ЭТОТ ИГРОК НАЖАЛ ПЕРВЫМ! =====
            _winnerMac = mac;

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"🏆 {playerName} ПОБЕДИТЕЛЬ!");
            Console.ResetColor();

            // Завершаем раунд
            _roundActive = false;

            // Запускаем таймер для начала нового раунда
            _ = Task.Run(async () =>
            {
                await Task.Delay(RoundPauseSeconds * 1000);
                StartNewRound();
            });
        }

        static void StartNewRound()
        {
            _roundActive = true;
            _winnerMac = null;

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"🎵 НОВЫЙ РАУНД НАЧАЛСЯ!");
            Console.WriteLine($"   Нажмите кнопку, чтобы стать победителем!");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}