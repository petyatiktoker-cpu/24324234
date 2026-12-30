using System;
using System.Windows;

namespace StalcraftAuctionHelper
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            NativeMethods.SetProcessDPIAware();
            var app = new Application();
            app.Resources.MergedDictionaries.Add(WpfTheme.BuildResources());
            app.Run(new MainWindow());
        }
    }
}
