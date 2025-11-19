using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Concurrent;

namespace Hw_EntryToNetwork_3
{
    internal class Program
    {
        static UdpClient server;
        static ConcurrentDictionary<string, IPEndPoint> clients = new();
        static int secretNumber;
        static bool gameOver = false;

        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            server = new UdpClient(8888);

            Console.WriteLine("UDP сервер запущен...");

            Random rnd = new Random();
            secretNumber = rnd.Next(1, 101);
            Console.WriteLine($"Загадане число: {secretNumber}");

            while (!gameOver)
            {
                UdpReceiveResult result = await server.ReceiveAsync();
                _ = Task.Run(() => HandleMessage(result));
            }

            Console.WriteLine("Гра завершена. Сервер вимкнено.");
        }

        static async Task HandleMessage(UdpReceiveResult result)
        {
            string clientKey = result.RemoteEndPoint.ToString();
            clients.TryAdd(clientKey, result.RemoteEndPoint);

            string msg = Encoding.UTF8.GetString(result.Buffer).Trim();
            Console.WriteLine($"[{clientKey}] спроба: {msg}");

            if (!int.TryParse(msg, out int guess))
            {
                await Send(result.RemoteEndPoint, "Введіть число!");
                return;
            }

            string response;

            if (guess < secretNumber) response = "Занадто мало";
            else if (guess > secretNumber) response = "Занадто багато";
            else
            {
                response = "Вгадав!";
                gameOver = true;

                await Broadcast($"Гравець {clientKey} переміг!");
            }

            await Send(result.RemoteEndPoint, response);
        }

        static async Task Send(IPEndPoint ep, string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            await server.SendAsync(data, data.Length, ep);
        }

        static async Task Broadcast(string message)
        {
            Console.WriteLine($"[Broadcast]: {message}");
            byte[] data = Encoding.UTF8.GetBytes(message);

            foreach (var ep in clients.Values)
            {
                try { await server.SendAsync(data, data.Length, ep); }
                catch { }
            }
        }
    }
}
