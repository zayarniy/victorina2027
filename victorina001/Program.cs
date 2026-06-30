using System.Net;
using System.Net.Sockets;
using System.Text;

namespace QuizGameServer
{
    class Program
    {
        // ==================== НАСТРОЙКИ ====================
        private const int ListenPort = 41234;          // Порт для приёма UDP
        private const int RoundPauseSeconds = 5;       // Пауза между раундами (в секундах)
        // =================================================

        // Словарь для хранения игроков (MAC-адрес → Имя)
        private static readonly Dictionary<string, string> Players = new()
        {
            { "24:4C:AB:6C:5D:D0", "Игрок 1" },
            // Добавьте сюда MAC-адреса ваших пультов
             { "24:4C:AB:6C:5C:98", "Игрок 2" },
            // { "AA:BB:CC:DD:EE:03", "Игрок 3" },
            // { "AA:BB:CC:DD:EE:04", "Игрок 4" },
        };

        // Игровое состояние
        private static bool _roundActive = false;
        private static DateTime _roundStartTime;
        private static string? _winnerMac = null;
        private static DateTime _roundEndTime;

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
                // Создаём UDP-сокет для приёма пакетов
                Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Bind(new IPEndPoint(IPAddress.Any, ListenPort));

                byte[] buffer = new byte[1024];

                while (true)
                {
                    // Принимаем пакет
                    EndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    int received = socket.ReceiveFrom(buffer, ref senderEndPoint);
                    string message = Encoding.UTF8.GetString(buffer, 0, received);

                    // Парсим пакет (формат: MAC|время_нажатия)
                    string[] parts = message.Split('|');
                    if (parts.Length != 2) continue;

                    string mac = parts[0];
                    string pressTime = parts[1];

                    // Логируем полученный пакет
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] 📥 Пакет от {mac}");
                    Console.ResetColor();

                    // Обрабатываем нажатие
                    HandleButtonPress(mac);
                }
            }
            catch (SocketException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Ошибка сокета: {ex.Message}");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Обрабатывает нажатие кнопки
        /// </summary>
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

            // Это первый нажавший — он победитель!
            _winnerMac = mac;
            double reactionTime = (DateTime.Now - _roundStartTime).TotalMilliseconds;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"🏆 {playerName} ПОБЕДИТЕЛЬ!");
            Console.WriteLine($"   ⏱ Реакция: {reactionTime:F0} мс");
            Console.ResetColor();

            // Запоминаем время окончания раунда
            _roundEndTime = DateTime.Now;

            // Запускаем таймер для начала нового раунда
            StartRoundEndTimer();
        }

        /// <summary>
        /// Запускает таймер для окончания раунда и начала нового
        /// </summary>
        static async void StartRoundEndTimer()
        {
            // Ждём указанное количество секунд
            await Task.Delay(RoundPauseSeconds * 1000);

            // Запускаем новый раунд
            StartNewRound();
        }

        /// <summary>
        /// Начинает новый раунд
        /// </summary>
        static void StartNewRound()
        {
            _roundActive = true;
            _winnerMac = null;
            _roundStartTime = DateTime.Now;

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"🎵 НОВЫЙ РАУНД НАЧАЛСЯ!");
            Console.WriteLine($"   Нажмите кнопку, чтобы стать победителем!");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}