using System;
using System.Windows.Forms;
using FitTrack.Services;

namespace FitTrack
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            while (true)
            {
                Session.Clear();

                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        break;
                }

                // Zeynep'in MainForm'u gelince bu satırın başındaki // işaretini kaldır:
                // Application.Run(new MainForm());

                if (!Session.LogoutRequested)
                    break;
            }
        }
    }
}