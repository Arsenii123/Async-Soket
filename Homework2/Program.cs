namespace Homework2
{
    using System.Net.Sockets;
    using System.Net;
    using System.Text;
    using System.Collections.Concurrent;

    class Server
    {
        private const int DEFAULT_BUFLEN = 512;
        private const int DEFAULT_PORT = 27015;

        // черга тепер зберігає точну кількість отриманих байт !!!
        private static ConcurrentQueue<(Socket client, byte[] data, int length)> messageQueue = new ConcurrentQueue<(Socket, byte[], int)>();

        static async Task Main()
        {
            Console.InputEncoding = System.Text.Encoding.UTF8;
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "SERVER SIDE";
            Console.WriteLine("Процес сервера запущено!");

            try
            {
                var ipAddress = IPAddress.Any;
                var localEndPoint = new IPEndPoint(ipAddress, DEFAULT_PORT);

                var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                listener.Bind(localEndPoint);
                listener.Listen(10);
                Console.WriteLine("Починається прослуховування інформації від клієнта.\nБудь ласка, запустіть клієнтську програму!");

                var clientSocket = await listener.AcceptAsync();
                Console.WriteLine("Підключення з клієнтською програмою встановлено успішно!");

                listener.Close();

                // обробка повідомлень у окремому таску
                _ = ProcessMessages();

                var buffer = new byte[DEFAULT_BUFLEN];

                while (true)
                {
                    int bytesReceived = await clientSocket.ReceiveAsync(buffer);
                    if (bytesReceived > 0)
                    {
                        // !!! копіюються тільки отримані байти
                        var messageBytes = new byte[bytesReceived];
                        Buffer.BlockCopy(buffer, 0, messageBytes, 0, bytesReceived);

                        messageQueue.Enqueue((clientSocket, messageBytes, bytesReceived));

                        var message = Encoding.UTF8.GetString(messageBytes);
                        Console.WriteLine($"Додано повідомлення до черги: {message} ({bytesReceived} байт)");
                    }
                    else
                    {
                        Console.WriteLine("Клієнт закрив з'єднання.");
                        break;
                    }
                }

                clientSocket.Close();
                Console.WriteLine("Процес сервера завершує свою роботу!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Сталася помилка: {ex.Message}");
            }
        }

        private static async Task ProcessMessages()
        {
            while (true)
            {
                if (messageQueue.TryDequeue(out var item))
                {
                    Console.OutputEncoding = Encoding.UTF8;
                    var (clientSocket, data, length) = item;

                    // !!! тут використовується точна довжина
                    // Декодируем только полученные байты и убираем лишние пробелы/символы
                    var message = Encoding.UTF8.GetString(data, 0, length).ToLower();
                    Console.WriteLine($"Сервер получил: {message}");

                    string result = "Команда не розпізнана"; // Значение по умолчанию

                    if (message.Contains("погода"))
                    {
                        result = "https://open-meteo.com";
                    }
                    else if (message.Contains("час"))
                    {
                        result = DateOnly.FromDateTime(DateTime.Now).ToString();   
                    }
                    else if (message.Contains("дата"))
                    {
                        result = DateOnly.FromDateTime(DateTime.Now).ToString();
                    }
                    else if (message.Contains("євро"))
                    {
                        result = "50.48";
                    }
                    else if (message.Contains("біткоін"))
                    {
                        result = "2925833";
                    }

                    // Отправляем ответ без лишних преобразований
                    byte[] responseBytes = Encoding.UTF8.GetBytes(result);
                    await clientSocket.SendAsync(responseBytes);
                    Console.WriteLine($"Процес сервера надсилає відповідь: {responseBytes}");

                }

                await Task.Delay(100); // трохи відпочиваємо перед перевіркою черги, бо інакше буде сильне навантаження на процесор
            }
        }
    }
}
