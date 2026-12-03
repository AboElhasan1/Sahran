using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Sahran
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Hidden helper used for design previews: --snapshot <file> [on|off] [en|ar]
            if (args.Length >= 2 && args[0] == "--snapshot")
            {
                Snapshot(args);
                return;
            }

            // Hidden helper for the close prompt: --snapshot-prompt <file> [en|ar]
            if (args.Length >= 2 && args[0] == "--snapshot-prompt")
            {
                SnapshotPrompt(args);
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

                if (args.Length >= 4)
                {
                    form.SetLanguage(args[3] == "ar" ? AppLang.Ar : AppLang.En, false);
                }

                if (args.Length >= 3 && args[2] == "off")
                {
                    form.SetActive(false);
                }

                form.Show();
                Application.DoEvents();

                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(args[1], ImageFormat.Png);
                }

                form.ForceCloseForTest();
            }
        }

        private static void SnapshotPrompt(string[] args)
        {
            bool arabic = args.Length >= 3 && args[2] == "ar";
            float scale;
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                scale = g.DpiX / 96f;
            }

            using (var prompt = new ClosePrompt(arabic, scale))
            {
                prompt.StartPosition = FormStartPosition.Manual;
                prompt.Location = new Point(-6000, -6000);
                prompt.Show();
                Application.DoEvents();

                using (var bmp = new Bitmap(prompt.Width, prompt.Height))
                {
                    prompt.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                    bmp.Save(args[1], ImageFormat.Png);
                }

                prompt.Close();
            }
        }
    }
}
