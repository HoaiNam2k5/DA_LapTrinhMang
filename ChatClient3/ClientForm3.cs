using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Drawing; // Vẫn giữ để dùng Color cho trạng thái UI

namespace ChatClient3
{
    public partial class ClientForm3 : Form
    {
        private TcpClient client;
        private NetworkStream stream;
        private Thread receiveThread;
        private bool isConnected = false;

        private const string DEFAULT_IP = "127.0.0.1";
        private const int DEFAULT_PORT = 8888;

        public ClientForm3()
        {
            InitializeComponent();

            // SỬA LỖI CS0103: Gán sự kiện FormClosing TẠI ĐÂY (hoặc trong Designer, không cả hai)
            this.FormClosing += new FormClosingEventHandler(ClientForm_FormClosing);

            // Gán sự kiện cho các nút (giữ nguyên cách gọi)
            btnConnect.Click += new EventHandler(this.btnConnect_Click);
            btnDisconnect.Click += new EventHandler(this.btnDisconnect_Click);
            btnSend.Click += new EventHandler(this.btnSend_Click);

            // Gán sự kiện Enter cho TextBox
            txtMessage.KeyPress += (s, e) => { if (e.KeyChar == (char)Keys.Enter) { e.Handled = true; btnSend_Click(s, e); } };

            txtServerIP.Text = DEFAULT_IP;
            txtServerPort.Text = DEFAULT_PORT.ToString();

            UpdateConnectionUI(false);
        }

        private void UpdateConnectionUI(bool connected)
        {
            isConnected = connected;

            if (this.InvokeRequired)
            {
                this.Invoke((MethodInvoker)delegate { UpdateConnectionUI(connected); });
                return;
            }

            txtServerIP.ReadOnly = connected;
            txtServerPort.ReadOnly = connected;

            btnConnect.Enabled = !connected;
            btnDisconnect.Enabled = connected;
            btnSend.Enabled = connected;
            txtMessage.ReadOnly = !connected;

            lblConnectionStatus.Text = connected ? "Đã kết nối" : "Chưa kết nối";
            lblConnectionStatus.ForeColor = connected ? Color.ForestGreen : Color.Red;

            if (connected) txtMessage.Focus();
        }

        // HÀM GHI LOG ĐÃ ĐƯỢC ĐƠN GIẢN HÓA VÀ SỬA LỖI CS1061
        private void AppendLog(string text, Color color, bool prependTime = true)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke((MethodInvoker)delegate
                {
                    string logEntry = prependTime
                        ? DateTime.Now.ToString("HH:mm:ss") + " " + text + Environment.NewLine
                        : text + Environment.NewLine;

                    // SỬ DỤNG AppendText TIÊU CHUẨN (Loại bỏ SelectionColor)
                    txtLog.AppendText(logEntry);

                    // Tự động cuộn xuống dưới
                    txtLog.ScrollToCaret();
                });
            }
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (isConnected) return;

            string ip = txtServerIP.Text;
            if (!int.TryParse(txtServerPort.Text, out int port))
            {
                MessageBox.Show("Port không hợp lệ.");
                return;
            }

            try
            {
                client = new TcpClient();
                client.Connect(ip, port);
                stream = client.GetStream();

                Thread receiveThread = new Thread(ReceiveMessages) { IsBackground = true };
                receiveThread.Start();

                UpdateConnectionUI(true);
                AppendLog("✅ Kết nối thành công tới Server.", Color.Black);

                string clientName = this.Text.Replace("TCP Chat Client (", "").Replace(")", "").Trim();
                SendMessage($"[SYSTEM] Client Name: {clientName} connected.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối: " + ex.Message);
                CleanUp();
                AppendLog("❌ Kết nối thất bại: " + ex.Message, Color.Red);
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            if (!isConnected) return;
            AppendLog("🛑 Ngắt kết nối khỏi Server.", Color.OrangeRed);

            string clientName = this.Text.Replace("TCP Chat Client (", "").Replace(")", "").Trim();
            SendMessage($"[SYSTEM] Client Name: {clientName} disconnected.");

            CleanUp();
            UpdateConnectionUI(false);
        }

        private void CleanUp()
        {
            if (receiveThread != null && receiveThread.IsAlive)
            {
                receiveThread.Abort();
            }
            stream?.Close();
            client?.Close();
            client = null;
            stream = null;
        }

        private void ReceiveMessages()
        {
            byte[] buffer = new byte[4096];
            int bytesRead;

            while (isConnected)
            {
                bytesRead = 0;
                try
                {
                    if (stream == null) break;
                    bytesRead = stream.Read(buffer, 0, 4096);
                }
                catch
                {
                    break;
                }

                if (bytesRead == 0)
                {
                    break;
                }

                string received = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                AppendLog($"[SERVER] -> {received}", Color.Blue);
            }

            if (isConnected)
            {
                this.BeginInvoke((MethodInvoker)Disconnect);
                AppendLog("❗ Mất kết nối với Server.", Color.Red);
            }
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            string message = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(message) || !isConnected)
            {
                txtMessage.Clear();
                return;
            }

            string clientName = this.Text.Replace("TCP Chat Client (", "").Replace(")", "").Trim();
            string fullMessage = $"[{clientName}]: {message}";

            SendMessage(fullMessage);
            AppendLog($">> Tôi: {message}", Color.DarkGreen);
            txtMessage.Clear();
            txtMessage.Focus();
        }

        private void SendMessage(string message)
        {
            if (!isConnected || stream == null) return;

            try
            {
                byte[] buffer = Encoding.UTF8.GetBytes(message);
                stream.Write(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                AppendLog("❌ Lỗi gửi tin: " + ex.Message, Color.Red);
                Disconnect();
            }
        }

        // HÀM SỰ KIỆN FORM CLOSING ĐÃ ĐƯỢC SỬA LỖI CS0103
        private void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }
    }
}