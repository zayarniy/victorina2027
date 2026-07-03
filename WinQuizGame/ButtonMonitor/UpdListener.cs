using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ButtonMonitor
{
    public class UdpListener : IDisposable
    {
        // События
        public event Action<string, ulong>? OnPress;      // mac, pressTime
        public event Action<string>? OnHeartbeat;         // mac

        private Socket? _socket;
        private Thread? _listenThread;
        private volatile bool _isRunning;
        private readonly int _port;
        private readonly Dictionary<string, DateTime> _lastHeartbeat = new();

        public UdpListener(int port = 41234)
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

                // Запускаем фоновую проверку heartbeat
                _ = Task.Run(CheckHeartbeats);

                Console.WriteLine($"[UDP] Сервер запущен на порту {_port}");
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"[UDP] Ошибка: {ex.Message}");
                Console.WriteLine($"[UDP] Порт {_port} занят. Закройте другие программы.");
            }
        }

        public void Stop()
        {
            _isRunning = false;
            _socket?.Close();
            _listenThread?.Join(1000);
            Console.WriteLine("[UDP] Сервер остановлен");
        }

        private void Listen()
        {
            byte[] buffer = new byte[1024];

            while (_isRunning)
            {
                try
                {
                    EndPoint senderEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    int received = _socket!.ReceiveFrom(buffer, ref senderEndPoint);
                    string message = Encoding.UTF8.GetString(buffer, 0, received);

                    Console.WriteLine($"[UDP] Получен: {message}");

                    string[] parts = message.Split('|');
                    if (parts.Length >= 2)
                    {
                        string mac = parts[0];
                        string data = parts[1];

                        // Обновляем heartbeat для любого пакета
                        lock (_lastHeartbeat)
                        {
                            _lastHeartbeat[mac] = DateTime.Now;
                        }

                        // Вызываем событие heartbeat
                        OnHeartbeat?.Invoke(mac);

                        // Если это нажатие (не "0" и это число)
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
                    Console.WriteLine($"[UDP] Ошибка: {ex.Message}");
                }
            }
        }

        private async Task CheckHeartbeats()
        {
            while (_isRunning)
            {
                await Task.Delay(5000);
                var now = DateTime.Now;
                lock (_lastHeartbeat)
                {
                    var toRemove = new List<string>();
                    foreach (var kvp in _lastHeartbeat)
                    {
                        if ((now - kvp.Value).TotalSeconds > 15)
                        {
                            toRemove.Add(kvp.Key);
                        }
                    }
                    foreach (var mac in toRemove)
                    {
                        _lastHeartbeat.Remove(mac);
                    }
                }
            }
        }

        public bool IsAlive(string mac)
        {
            lock (_lastHeartbeat)
            {
                return _lastHeartbeat.ContainsKey(mac);
            }
        }

        public DateTime? GetLastHeartbeat(string mac)
        {
            lock (_lastHeartbeat)
            {
                if (_lastHeartbeat.TryGetValue(mac, out DateTime time))
                    return time;
                return null;
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}