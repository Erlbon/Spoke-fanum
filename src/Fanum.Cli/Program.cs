using System;
using System.Windows;

namespace Fanum.Cli
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] != "serve")
            {
                MessageBox.Show("This is Roda's screen grabber. Roda starts it: press Print Screen, or use the camera on the menu bar.", "Fanum");
                return 1;
            }
            int host = Array.IndexOf(args, "--host");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Startup += (s, e) => new Server(app.Dispatcher, host > 0 ? uint.Parse(args[host + 1]) : 0).Start(keys: Array.IndexOf(args, "--keys") > 0);
            return app.Run();
        }
    }
}
