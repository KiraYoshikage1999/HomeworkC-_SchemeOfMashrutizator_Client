using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Sockets;
using System.Threading;
using System.Text; // for Encoding

namespace HomeworkC__SchemeOfMashrutizator_Client
{
    public partial class Form1 : Form
    {
        TcpClient tcpClient;
        NetworkStream stream;
        CancellationTokenSource receiveCts;

        public Form1()
        {
            InitializeComponent();
            if (cmbSubscription.Items.Count >0) cmbSubscription.SelectedIndex =0;
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (tcpClient != null && tcpClient.Connected) return;
            string server = txtServer.Text.Trim();
            int port =5000;
            int.TryParse(txtPort.Text, out port);
            try
            {
                tcpClient = new TcpClient();
                tcpClient.Connect(server, port);
                stream = tcpClient.GetStream();
                Log("Connected to server");
                // send register
                string selSub = cmbSubscription.SelectedItem != null ? cmbSubscription.SelectedItem.ToString() : (cmbSubscription.Text ?? "General");
                string reg = $"REGISTER|{txtName.Text}|{selSub}";
                var bytes = Encoding.UTF8.GetBytes(reg);
                stream.Write(bytes,0,bytes.Length);
                // read ack (optional)
                var buffer = new byte[1024];
                int read = stream.Read(buffer,0,buffer.Length);
                if (read>0)
                {
                    var resp = Encoding.UTF8.GetString(buffer,0,read);
                    Log("Server: " + resp);
                }

                receiveCts = new CancellationTokenSource();
                _ = ReceiveLoopAsync(receiveCts.Token);
            }
            catch (Exception ex)
            {
                Log("Connect error: " + ex.Message);
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                receiveCts?.Cancel();
                stream?.Close();
                tcpClient?.Close();
                Log("Disconnected");
            }
            catch (Exception ex)
            {
                Log("Disconnect error: " + ex.Message);
            }
        }

        private void btnSubscribe_Click(object sender, EventArgs e)
        {
            string sub = cmbSubscription.SelectedItem != null ? cmbSubscription.SelectedItem.ToString() : (cmbSubscription.Text ?? "General");
            Log("Subscribe: " + sub);
            // send subscription update to server
            try
            {
                if (stream != null && tcpClient.Connected)
                {
                    string msg = $"SUBSCRIBE|{sub}";
                    var bytes = Encoding.UTF8.GetBytes(msg);
                    stream.Write(bytes,0,bytes.Length);
                }
            }
            catch (Exception ex)
            {
                Log("Subscribe error: " + ex.Message);
            }
        }

        async Task ReceiveLoopAsync(CancellationToken token)
        {
            var buffer = new byte[4096];
            try
            {
                while (!token.IsCancellationRequested && tcpClient != null && tcpClient.Connected)
                {
                    int read =0;
                    try
                    {
                        read = await stream.ReadAsync(buffer,0,buffer.Length, token);
                    }
                    catch
                    {
                        break;
                    }
                    if (read==0) break;
                    var msg = Encoding.UTF8.GetString(buffer,0,read);
                    // simple protocol: MESSAGE|Type|Text
                    if (msg.StartsWith("MESSAGE|"))
                    {
                        var parts = msg.Split(new[] {'|'},3);
                        if (parts.Length>=3)
                        {
                            var t = parts[1];
                            var text = parts[2];
                            AppendMessage($"{t}: {text}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Receive error: " + ex.Message);
            }
            finally
            {
                Log("Receive loop exited");
            }
        }

        delegate void LogDelegate(string text);
        void Log(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new LogDelegate(Log), text);
                return;
            }
            txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + text + Environment.NewLine);
        }

        delegate void AppendMessageDelegate(string message);
        void AppendMessage(string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new AppendMessageDelegate(AppendMessage), message);
                return;
            }
            txtMessages.AppendText(message + Environment.NewLine);
        }
    }
}
