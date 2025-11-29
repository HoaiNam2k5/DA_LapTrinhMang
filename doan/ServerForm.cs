using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
using System.Drawing;

namespace ChatServer // <<-- NAMESPACE CỦA PROJECT SERVER
{
    public partial class ServerForm : Form
    {
        private TcpListener tcpListener;
        private readonly List<TcpClient> clientList = new List<TcpClient>();
        private bool isRunning = false;
        private Thread listenerThread;
        private const int DEFAULT_PORT = 8888;

        // Các Controls được khai báo trong Designer.cs, chỉ cần sử dụng tại đây.

        public ServerForm()
        {
            InitializeComponent();
            txtLog.ReadOnly = true;
            this.FormClosing += (s, e) => StopServer();

            // Liên kết nút Dừng Server
            this.btnStopServer.Click += new EventHandler(this.btnStopServer_Click);

            UpdateStatusUI(false);
        }

        /// <summary>
        /// Ghi Log vào TextBox (an toàn đa luồng).
        /// </summary>
        private void AppendLog(string text)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + text + Environment.NewLine);
                    UpdateClientCount();
                });
            }
        }

        /// <summary>
        /// Cập nhật số lượng Client đang kết nối (An toàn đa luồng).
        /// </summary>
        private void UpdateClientCount()
        {
            if (lblClientCount.InvokeRequired)
            {
                lblClientCount.BeginInvoke((MethodInvoker)delegate
                {
                    UpdateClientCount();
                });
                return;
            }

            int count;
            lock (clientList)
            {
                count = clientList.Count;
            }
            lblClientCount.Text = $"👥 Client đang hoạt động: {count}";
        }

        /// <summary>
        /// Cập nhật trạng thái UI của Server (An toàn đa luồng).
        /// </summary>
        private void UpdateStatusUI(bool running)
        {
            if (this.InvokeRequired)
            {
                this.Invoke((MethodInvoker)delegate { UpdateStatusUI(running); });
                return;
            }

            isRunning = running;
            if (running)
            {
                lblServerStatus.Text = "Trạng thái: ĐANG CHẠY";
                lblServerStatus.ForeColor = Color.Green;
                btnStartServer.Enabled = false;
                btnStopServer.Enabled = true;
            }
            else
            {
                lblServerStatus.Text = "Trạng thái: ĐÃ DỪNG";
                lblServerStatus.ForeColor = Color.Red;
                btnStartServer.Enabled = true;
                btnStopServer.Enabled = false;
            }
            UpdateClientCount();
        }

        private void btnStartServer_Click(object sender, EventArgs e)
        {
            if (isRunning) return;
            try
            {
                tcpListener = new TcpListener(IPAddress.Any, DEFAULT_PORT);
                tcpListener.Start();

                listenerThread = new Thread(ListenForClients) { IsBackground = true };
                listenerThread.Start();

                AppendLog("✅ Server đã khởi động tại Port: " + DEFAULT_PORT);
                UpdateStatusUI(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khởi động: " + ex.Message);
            }
        }

        private void btnStopServer_Click(object sender, EventArgs e)
        {
            StopServer();
        }

        private void ListenForClients()
        {
            while (isRunning)
            {
                try
                {
                    TcpClient client = tcpListener.AcceptTcpClient();

                    lock (clientList) clientList.Add(client);

                    AppendLog("➕ Client mới: " + client.Client.RemoteEndPoint);

                    Thread clientThread = new Thread(HandleClientComm) { IsBackground = true };
                    clientThread.Start(client);
                }
                catch (SocketException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AppendLog("❌ Listen Error: " + ex.Message);
                }
            }
        }

        private void HandleClientComm(object clientObj)
        {
            TcpClient client = (TcpClient)clientObj;
            NetworkStream stream = client.GetStream();
            byte[] message = new byte[4096];
            int bytesRead;
            string clientEndPoint = client.Client.RemoteEndPoint.ToString();

            while (client.Connected && isRunning)
            {
                bytesRead = 0;
                try
                {
                    bytesRead = stream.Read(message, 0, 4096);
                }
                catch { break; }

                if (bytesRead == 0) break;

                string received = Encoding.UTF8.GetString(message, 0, bytesRead);
                AppendLog($"Recv: {received}");

                BroadcastMessage(received, client);
            }

            CleanUpClient(client);
            AppendLog("➖ Client disconnected: " + clientEndPoint);
        }

        /// <summary>
        /// Gửi tin nhắn đến TẤT CẢ client ngoại trừ người gửi (Broadcast).
        /// </summary>
        private void BroadcastMessage(string message, TcpClient sender)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(message);

            lock (clientList)
            {
                foreach (TcpClient client in clientList.ToList())
                {
                    if (client != sender)
                    {
                        try
                        {
                            client.GetStream().Write(buffer, 0, buffer.Length);
                        }
                        catch
                        {
                            CleanUpClient(client);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Đóng và loại bỏ client khỏi danh sách.
        /// </summary>
        private void CleanUpClient(TcpClient client)
        {
            lock (clientList) clientList.Remove(client);
            try { client?.Close(); } catch { }
        }

        /// <summary>
        /// Dừng Server và đóng tất cả kết nối an toàn.
        /// </summary>
        private void StopServer()
        {
            if (!isRunning) return;

            lock (clientList)
            {
                foreach (var client in clientList.ToList()) client.Close();
                clientList.Clear();
            }

            tcpListener?.Stop();
            isRunning = false;
            listenerThread?.Join(100);

            AppendLog("🛑 Server đang dừng...");
            UpdateStatusUI(false);
            AppendLog("✅ Server đã dừng hoàn toàn.");
        }
    }
}