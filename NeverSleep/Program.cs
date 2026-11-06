using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace NeverSleep
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Hidden helper used for design previews: --snapshot <file> [on|off]
            if (args.Length >= 2 && args[0] == "--snapshot")
            {
                Snapshot(args);
                return;
            }

            Application.Run(new MainForm());
        }

        private static void Snapshot(string[] args)
        {
            using (var form = new MainForm())
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-6000, -6000);
                form.Show();

                if (args.Length >= 3 && args[2] == "on")
                {
                    form.SetActive(true);
                }

                Application.DoEvents();

                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(args[1], ImageFormat.Png);
                }

                form.Close();
            }
        }
    }
}
