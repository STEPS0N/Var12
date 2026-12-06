using Common6;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Period = 1;
        static string Url = "https://ptpit.ru/?cat=16";
        static List<News> News = new List<News>();

        public static string DebugFile = "debug.txt";
        static Stream StreamFile = File.Create(DebugFile);
        static TextWriterTraceListener WriterTraceListener = new TextWriterTraceListener(StreamFile);

        static System.Timers.Timer Timer;

        static void Main(string[] args)
        {
            Trace.Listeners.Add(WriterTraceListener);
            Trace.AutoFlush = true;

            Console.Write("Введите частоту обновления новостей: ");
            string timeUpdate = Console.ReadLine();
            if (string.IsNullOrEmpty(timeUpdate) == false)
                TimeUpdate = Convert.ToInt32(timeUpdate);

            Console.Write("Введите период новостей (1 - за неделю, 2 - за месяц, 3 - за год): ");
            string period = Console.ReadLine();
            if (string.IsNullOrEmpty(period) == false)
            {
                int p = Convert.ToInt32(period);
                if (p == 1)
                    Period = 7;
                else if (p == 1)
                    Period = 30;
                else if (p == 3)
                    Period = 365;
            }

            AsyncGetContent();

            Timer = new System.Timers.Timer(TimeUpdate * 1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer();

            Console.Read();
            Trace.Flush();
        }

        public static void StartServer()
        {
            IPEndPoint EndPoint = new IPEndPoint(
                IPAddress.Parse("127.0.0.1"), 5000);

            Socket sListener = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream,
                ProtocolType.Tcp);
            sListener.Bind(EndPoint);
            sListener.Listen(10);

            while (true)
            {
                Socket handler = sListener.Accept();
                byte[] buffer = new byte[10485760];
                int lBuffer = handler.Receive(buffer);
                string Message = Encoding.UTF8.GetString(buffer, 0, lBuffer);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if (command.Message == "start")
                {
                    string Response = JsonConvert.SerializeObject(News);
                    buffer = Encoding.UTF8.GetBytes(Response);
                    handler.Send(buffer);
                }
            }
        }

        private static void TimerTick(object? sender, System.Timers.ElapsedEventArgs e) => AsyncGetContent();

        public static async void AsyncGetContent()
        {
            string content = await GetContent();
            ParseContent(content);
        }

        public static async Task<string> GetContent()
        {
            Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy" + ": получение контента"));
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string content = await client.GetStringAsync(Url);
                    Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy" + ": контент получен"));
                    return content;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy" + ": ошибка получения контента: " + ex.Message));
                return null;
            }
        }

        public static void ParseContent(string content)
        {
            try
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy" + ": парсинг контента"));

                News.Clear();

                var html = new HtmlDocument();
                html.LoadHtml(content);

                var document = html.DocumentNode;

                HtmlNodeCollection ContentNews = document.SelectNodes("//div[contains(@class, 'post type-post status-publish format-standard has-post-thumbnail hentry category-news')]");

                foreach (var ContentNew in ContentNews)
                {
                    string Name = ContentNew.SelectSingleNode(".//h2[@class='post-title']")?.InnerText ?? "Нету";
                    string Description = ContentNew.SelectSingleNode(".//img[@calss='emoji']")?.InnerText ?? "Нету";
                    string Date = ContentNew.SelectSingleNode(".//span[@calss='meta-date']")?.InnerText ?? "Нету";
                    string Src = ContentNew.SelectSingleNode(".//h2[@calss='post-title']//a")?.GetAttributeValue("href", "") ?? "Нету";
                    string SrcImg = ContentNew.SelectSingleNode("//img[contains(@class, 'alignnone size-medium wp-image-')]")?.GetAttributeValue("src", "") ?? "Нету";

                    if (!string.IsNullOrEmpty(Src) && Src.StartsWith("/"))
                    {
                        Src = "https://ptpit.ru" + Src;
                    }

                    DateTime DateNew = DateTime.Parse(Date);

                    if (DateNew < DateTime.Now.AddDays(-Period)) continue;

                    News.Add(new Common6.News(
                        Name,
                        Description,
                        DateNew,
                        Src,
                        SrcImg));
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy" + ": ошибка парсинга контента: " + ex.Message));
            }
        }
    }
}
