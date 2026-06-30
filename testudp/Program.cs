using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UdpListener
{
    class Program
    {
        private const int ListenPort = 41234;

        static void Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════╗");
            Console.WriteLine("║   UDP СЛУШАТЕЛЬ (ВСЕ ИНТЕРФЕЙСЫ)         ║");
            Console.WriteLine("╚═══════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"📡 Слушаем UDP-пакеты на порту {ListenPort} (на всех IP)...");
            Console.WriteLine("   (Нажмите Ctrl+C для выхода)");
            Console.WriteLine();

            try
            {
                // Слушаем на ВСЕХ IP-адресах (0.0.0.0) - это ключевое изменение!
                using (UdpClient udpServer = new UdpClient(new IPEndPoint(IPAddress.Any, ListenPort)))
                {
                    while (true)
                    {
                        IPEndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0);
                        byte[] receivedData = udpServer.Receive(ref senderEndPoint);
                        string message = Encoding.UTF8.GetString(receivedData);

                        Console.ForegroundColor = ConsoleColor.Cyan;
                        Console.Write($"[{DateTime.Now:HH:mm:ss}] ");
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write($"Отправитель: {senderEndPoint.Address}:{senderEndPoint.Port}");
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write(" → ");
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine(message);
                        Console.ResetColor();

                        string[] parts = message.Split('|');
                        if (parts.Length == 2)
                        {
                            Console.WriteLine($"   📌 MAC: {parts[0]}");
                            Console.WriteLine($"   ⏱  Время: {parts[1]} мкс");
                            Console.WriteLine();
                        }
                    }
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"❌ Ошибка сокета: {ex.Message}. Возможно, порт {ListenPort} занят.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }
    }
}