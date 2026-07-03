using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace QuizGame
{
    public class UdpListener : IDisposable
    {
        public event Action<string, ulong> OnPress;
        public event Action<string> OnHeartbeat;

        private Socket _socket;
        private Thread _listenThread;
        private volatile bool _isRunning;
        private int _port;
        private Dictionary<string, DateTime> _lastHeartbeat = new Dictionary<string, DateTime>();

        // ===== СИНГЛТОН =====
        private static UdpListener _instance;
        private static readonly object _lock = new object();

        public static UdpListener Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new UdpListener(41234);
                        }
                    }
                }
                return _instance;
            }
        }
        // ====================

        private UdpListener(int port)
        {
            _port = port;
        }

        public void Start()
        {
            if (_isRunning) return;

            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                _socket.Bind(new IPEndPoint(IPAddress.Any, _port));
                _isRunning = true;
                _listenThread = new Thread(Listen);
                _listenThread.IsBackground = true;
                _listenThread.Start();

                // Запускаем проверку heartbeat
                _ = Task.Run(CheckHeartbeats);

                Console.WriteLine($"✅ UDP сервер запущен на порту {_port}");
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"❌ Ошибка запуска UDP: {ex.Message}");
                Console.WriteLine($"   Порт {_port} может быть занят.");
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _socket?.Close();
            _listenThread?.Join(1000);
            Console.WriteLine("⏹ UDP сервер остановлен");
        }

        private void Listen()
        {
            byte[] buffer = new byte[1024];

            while (_isRunning)
            {
                try
                {
                    EndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    int received = _socket.ReceiveFrom(buffer, ref senderEndPoint);
                    string message = Encoding.UTF8.GetString(buffer, 0, received);

                    // Логируем в консоль для отладки
                    Console.WriteLine($"📥 Получен пакет: {message}");

                    string[] parts = message.Split('|');
                    if (parts.Length >= 2)
                    {
                        string mac = parts[0];
                        string data = parts[1];

                        // Обновляем heartbeat для любого пакета
                        _lastHeartbeat[mac] = DateTime.Now;

                        // Вызываем событие heartbeat
                        OnHeartbeat?.Invoke(mac);

                        // Если это нажатие (data != "0" и это число)
                        if (data != "0" && ulong.TryParse(data, out ulong pressTime))
                        {
                            OnPress?.Invoke(mac, pressTime);
                        }
                    }
                }
                catch (SocketException)
                {
                    // Игнорируем
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"UDP Error: {ex.Message}");
                }
            }
        }

        private async Task CheckHeartbeats()
        {
            while (_isRunning)
            {
                await Task.Delay(5000);
                var now = DateTime.Now;
                foreach (var mac in _lastHeartbeat.Keys)
                {
                    if ((now - _lastHeartbeat[mac]).TotalSeconds > 15)
                    {
                        _lastHeartbeat.Remove(mac);
                    }
                }
            }
        }

        public bool IsAlive(string mac)
        {
            return _lastHeartbeat.ContainsKey(mac);
        }

        public DateTime? GetLastHeartbeat(string mac)
        {
            if (_lastHeartbeat.TryGetValue(mac, out DateTime time))
                return time;
            return null;
        }

        public void Dispose()
        {
            Stop();
        }
    }
}