using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CompressionClient
{
    public partial class Form1 : Form
    {
        TcpClient client;
        NetworkStream ns;
        StreamReader sr;
        StreamWriter sw;
        string filePath;
        public Form1()
        {
            InitializeComponent();
        }

        private async void Connect_Click(object sender, EventArgs e)
        {
            try
            {
                client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", 5000);
                ns = client.GetStream();
                textBox2.Text = "Connected to server"+Environment.NewLine;
                Connect.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return;

            }
        }

        private void Select_file_Click(object sender, EventArgs e)
        {
            if(client == null || !client.Connected)
            {
                MessageBox.Show("Please connect to the server first.");
                return;
            }
            using (OpenFileDialog ofd = new OpenFileDialog()) {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    filePath = ofd.FileName;
                    textBox1.Text = filePath;
                    textBox3.Clear();
                }
            }
        }

        private void Send_and_recv_Click(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(filePath)||string.IsNullOrEmpty(filePath))
                { 
                    MessageBox.Show("Please select a valid file.");
                    return;
                }
                if(client == null || !client.Connected)
                {
                    MessageBox.Show("Please connect to the server first.");
                    return;
                }

                byte[] buffer = File.ReadAllBytes(filePath);

                byte[] fileLengthBytes = BitConverter.GetBytes(buffer.Length);
                ns.Write(fileLengthBytes, 0, 4);
                ns.Write(buffer, 0, buffer.Length);
               

                byte[] compressedLenBytes = new byte[4];
                int sizeBytesRead = 0;
                
                ns.Read(compressedLenBytes, sizeBytesRead, 4 - sizeBytesRead); 
                int compressedSize = BitConverter.ToInt32(compressedLenBytes, 0);

                byte[] compressedBuffer = new byte[compressedSize];
                int totalBytesRead = 0;

                while (totalBytesRead < compressedSize)
                {
                    int read = ns.Read(compressedBuffer, totalBytesRead, compressedSize - totalBytesRead);
                    if (read == 0) break;
                    totalBytesRead += read;
                }

                string fileName = Path.GetFileName(filePath);
                string savePath = Path.Combine(Application.StartupPath,fileName+".gz");
                File.WriteAllBytes(savePath, compressedBuffer);

                textBox2.AppendText("File received and saved in: " + savePath + Environment.NewLine);
                textBox3.AppendText(savePath);
                textBox2.AppendText($"Original size: {buffer.Length} bytes, Compressed size: {compressedSize} bytes"+Environment.NewLine);
                textBox2.AppendText("============================================================="+Environment.NewLine);
                textBox1.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Client error: {ex.Message}");
            }
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            ns.Close();
            client.Close();
            textBox2.AppendText("Disconnected from server."+Environment.NewLine);
            Connect.Enabled = true;
        }
    } 
}
