
namespace MultithreadedCompressionServer
{
    using System;
    using System.IO;
    using System.IO.Compression;
    using System.Net;
    using System.Net.Sockets;
    using System.Threading;
    class Program
    {
       static int connectionsCounter = 0;

        static void Main(string[] args)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, 5000);
            listener.Start();
            Console.WriteLine($"Server started on port 5000. Waiting for clients...");
            while (true)
            {
                TcpClient client = listener.AcceptTcpClient();
                Console.WriteLine("new client connected.");
                connectionsCounter++;
                Console.WriteLine($"number of connections: {connectionsCounter}");
                ThreadPool.QueueUserWorkItem(HandleClient, client);
            }
        }
        private static void HandleClient(object clientObj)
        {
            TcpClient client = (TcpClient)clientObj;
            try
            {
                NetworkStream networkStream = client.GetStream();
                while (client.Connected)
                {

                    byte[] fileContentLengthBuffer = new byte[4];
                    int lengthBytesRead = 0;

                    networkStream.Read(fileContentLengthBuffer, lengthBytesRead, 4 - lengthBytesRead);

                    int fileContentLength = BitConverter.ToInt32(fileContentLengthBuffer, 0);

                    byte[] fileContentBuffer = new byte[fileContentLength];
                    int bytesRead = 0;
                    while (bytesRead < fileContentLength)
                    {
                        int read = networkStream.Read(fileContentBuffer, bytesRead, fileContentLength - bytesRead);
                        if (read == 0) break;
                        bytesRead += read;
                    }

                    byte[] compressedBytes;
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        using (GZipStream gzipStream = new GZipStream(memoryStream, CompressionMode.Compress, true))
                        {
                            gzipStream.Write(fileContentBuffer, 0, fileContentBuffer.Length);
                        }
                        compressedBytes = memoryStream.ToArray();
                    }

                    byte[] compressedLengthHeader = BitConverter.GetBytes(compressedBytes.Length);
                    networkStream.Write(compressedLengthHeader, 0, 4);

                    networkStream.Write(compressedBytes, 0, compressedBytes.Length);

                    Console.WriteLine($"Successfully compressed. Original: {fileContentLength} bytes ===> Compressed: {compressedBytes.Length} bytes.");
                }
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Server Thread Error: {ex.Message}");
            }
           
        }
    }  
}
