using System;
using System.Windows.Forms;
using MC2RobotIntegration31.Forms;

namespace MC2RobotIntegration31
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}
