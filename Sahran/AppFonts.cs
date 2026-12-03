using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Sahran
{
    /// <summary>
    /// Loads the bundled Tajawal font from the executable so Arabic always looks the
    /// same on every Windows machine instead of relying on installed fonts.
    /// </summary>
    internal static class AppFonts
    {
        private static readonly PrivateFontCollection Collection = new PrivateFontCollection();

        // AddMemoryFont requires the font bytes to stay alive for the whole process.
        private static readonly List<IntPtr> Pinned = new List<IntPtr>();
        private static readonly FontFamily Bundle;

        static AppFonts()
        {
            try
            {
                var assembly = typeof(AppFonts).Assembly;
                foreach (var name in assembly.GetManifestResourceNames())
                {
                    if (!name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    using (var stream = assembly.GetManifestResourceStream(name))
                    {
                        if (stream == null || stream.Length == 0)
                        {
                            continue;
                        }

                        var data = new byte[stream.Length];
                        int read = 0;
                        while (read < data.Length)
                        {
                            int chunk = stream.Read(data, read, data.Length - read);
                            if (chunk <= 0)
                            {
                                break;
                            }

                            read += chunk;
                        }

                        if (read == 0)
                        {
                            continue;
                        }

                        IntPtr memory = Marshal.AllocHGlobal(read);
                        Marshal.Copy(data, 0, memory, read);
                        Pinned.Add(memory);
                        Collection.AddMemoryFont(memory, read);
                    }
                }

                if (Collection.Families.Length > 0)
                {
                    Bundle = Collection.Families[0];
                }
            }
            catch
            {
                // Falls back to Segoe UI below.
            }
        }

        public static bool HasBundle => Bundle != null;

        /// <summary>Font used for Arabic text (falls back to Segoe UI).</summary>
        public static Font Arabic(float size, FontStyle style = FontStyle.Regular)
        {
            return HasBundle ? new Font(Bundle, size, style) : new Font("Segoe UI", size, style);
        }

        /// <summary>Latin UI font for the English interface.</summary>
        public static Font Latin(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style);
        }
    }
}
