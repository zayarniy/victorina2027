using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace UdpMonitor
{
    public class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private ListBox _lbLog;
        private Button _btnStart;
        private Button _btnStop;
        private Label _lblStatus;
        private Socket _socket;
        private Thread _thread;
        private bool _running;

        public MainForm()
        {
            this.Text = "UDP Монитор";
            this.Size = new Size(600, 400);

            _lblStatus = new Label
            {
                Text = "⏹ Остановлен",
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.LightGray
            };
            this.Controls.Add(_lblStatus);

            var panel = new Panel { Dock = DockStyle.Top, Height = 40 };
            _btnStart = new Button { Text = "▶ Старт", Location = new Point(10, 5), Size = new Size(80, 30) };
            _btnStart.Click += (s, e) => StartServer();
            panel.Controls.Add(_btnStart);

            _btnStop = new Button { Text = "⏹ Стоп", Location = new Point(100, 5), Size = new Size(80, 30), Enabled = false };
            _btnStop.Click += (s, e) => StopServer();
            panel.Controls.Add(_btnStop);

            this.Controls.Add(panel);

            _lbLog = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 10)
            };
            this.Controls.Add(_lbLog);

            this.FormClosing += (s, e) => StopServer();
        }

        private void StartServer()
        {
            if (_running) return;

            try
            {
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                _socket.Bind(new IPEndPoint(IPAddress.Any, 41234));
                _running = true;
                _thread = new Thread(Listen);
                _thread.IsBackground = true;
                _thread.Start();

                _btnStart.Enabled = false;
                _btnStop.Enabled = true;
                _lblStatus.Text = "🟢 Слушаем порт 41234...";
                _lblStatus.BackColor = Color.LightGreen;
                Log("✅ Сервер запущен");
            }
            catch (Exception ex)
            {
                Log($"❌ Ошибка: {ex.Message}");
                MessageBox.Show(ex.Message);
            }
        }

        private void StopServer()
        {
            _running = false;
            _socket?.Close();
            _thread?.Join(500);

            _btnStart.Enabled = true;
            _btnStop.Enabled = false;
            _lblStatus.Text = "⏹ Остановлен";
            _lblStatus.BackColor = Color.LightGray;
            Log("⏹ Сервер остановлен");
        }

        private void Listen()
        {
            byte[] buffer = new byte[1024];

            while (_running)
            {
                try
                {
                    EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    int received = _socket.ReceiveFrom(buffer, ref sender);
                    string message = Encoding.UTF8.GetString(buffer, 0, received);

                    // Показываем в списке
                    this.Invoke((MethodInvoker)delegate
                    {
                        Log($"[{((IPEndPoint)sender).Address}] {message}");
                    });

                    Console.WriteLine($"Получено: {message}");
                }
                catch { }
            }
        }

        private void Log(string text)
        {
            if (_lbLog.InvokeRequired)
            {
                _lbLog.Invoke((MethodInvoker)delegate { Log(text); });
                return;
            }

            _lbLog.Items.Add($"{DateTime.Now:HH:mm:ss} {text}");
            _lbLog.SelectedIndex = _lbLog.Items.Count - 1;
        }
    }
}