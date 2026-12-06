using Common6;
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
                string Message = Encoding.UTF8.GetString(buffer);
            }
        }

        private static void TimerTick(object? sender, System.Timers.ElapsedEventArgs e)
        {
            throw new NotImplementedException();
        }
    }
}
