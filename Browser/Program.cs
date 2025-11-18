using System;
using System.Windows;

namespace CoresBrowser
{
    // ADDED: Program entry point
    public class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }
}

