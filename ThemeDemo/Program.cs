using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Ollie.Demo
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            if (Array.IndexOf(args, "--dump") >= 0)
            {
                Dump.Run();
                return;
            }

            // --render <path> writes one frame to disk and exits, so the layout can
            // be eyeballed without anyone clicking a window.
            int renderIndex = Array.IndexOf(args, "--render");

            if (renderIndex >= 0 && renderIndex + 1 < args.Length)
            {
                Render(args[renderIndex + 1]);
                return;
            }

            Application.Run(new DemoForm());
        }

        private static void Render(string path)
        {
            using var form = new DemoForm();

            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(40, 40);
            form.ShowInTaskbar = false;
            form.TopMost = true;

            form.Show();
            Application.DoEvents();

            Bitmap shot = Capture(form);

            // Custom-painted controls draw in WM_PAINT only, which DrawToBitmap
            // reaches through WM_PRINT for some controls and not others. A flat
            // frame falls back to the real desktop pixels.
            if (IsFlat(shot))
            {
                shot.Dispose();
                shot = CaptureFromScreen(form);
            }

            shot.Save(path, ImageFormat.Png);
            shot.Dispose();

            form.Hide();

            Console.WriteLine($"rendered {form.Width}x{form.Height} -> {Path.GetFullPath(path)}");
        }

        private static Bitmap Capture(Control control)
        {
            var shot = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(shot, new Rectangle(0, 0, control.Width, control.Height));
            return shot;
        }

        /// <summary>
        /// Paints land on the real desktop because every control here draws in
        /// WM_PAINT, which DrawToBitmap does not always reach. A frame that comes
        /// back flat means the window was covered, so the caller falls back.
        /// </summary>
        private static Bitmap CaptureFromScreen(Form form)
        {
            var shot = new Bitmap(form.Width, form.Height);

            using (var g = Graphics.FromImage(shot))
                g.CopyFromScreen(form.Location, Point.Empty, form.Size, CopyPixelOperation.SourceCopy);

            return shot;
        }

        private static bool IsFlat(Bitmap shot)
        {
            Color first = shot.GetPixel(0, 0);

            for (int y = 0; y < shot.Height; y += 7)
                for (int x = 0; x < shot.Width; x += 7)
                    if (shot.GetPixel(x, y) != first)
                        return false;

            return true;
        }
    }
}
