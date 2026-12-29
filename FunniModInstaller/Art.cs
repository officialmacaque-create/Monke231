using System.Drawing;
using System.Drawing.Drawing2D;

namespace FunniModInstaller
{
    public static class Art
    {
        public static readonly Color Background = Color.FromArgb(24, 21, 32);
        public static readonly Color Card = Color.FromArgb(40, 35, 53);
        public static readonly Color Text = Color.FromArgb(244, 240, 250);
        public static readonly Color Dim = Color.FromArgb(176, 167, 194);
        public static readonly Color Banana = Color.FromArgb(255, 208, 63);
        public static readonly Color Good = Color.FromArgb(120, 220, 140);
        public static readonly Color Bad = Color.FromArgb(255, 128, 128);

        /// <summary>The app's monke, drawn at any size.</summary>
        public static Bitmap Monke(int size)
        {
            var image = new Bitmap(size, size);
            using (var g = Graphics.FromImage(image))
            using (var fur = new SolidBrush(Color.FromArgb(122, 78, 50)))
            using (var face = new SolidBrush(Color.FromArgb(232, 190, 150)))
            using (var ink = new SolidBrush(Color.FromArgb(35, 22, 18)))
            using (var pen = new Pen(Color.FromArgb(35, 22, 18), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 100f, size / 100f);
                g.FillEllipse(fur, 2, 34, 26, 30);
                g.FillEllipse(fur, 72, 34, 26, 30);
                g.FillEllipse(face, 8, 41, 14, 16);
                g.FillEllipse(face, 78, 41, 14, 16);
                g.FillEllipse(fur, 14, 8, 72, 80);
                g.FillEllipse(face, 24, 26, 30, 34);
                g.FillEllipse(face, 46, 26, 30, 34);
                g.FillEllipse(face, 22, 48, 56, 36);
                // One eye bigger than the other, for funni reasons.
                g.FillEllipse(Brushes.White, 30, 31, 19, 19);
                g.FillEllipse(Brushes.White, 54, 34, 13, 13);
                g.FillEllipse(ink, 38, 38, 8, 8);
                g.FillEllipse(ink, 57, 38, 6, 6);
                g.FillEllipse(ink, 44, 53, 4, 4);
                g.FillEllipse(ink, 52, 53, 4, 4);
                g.DrawArc(pen, 34, 52, 32, 22, 15, 150);
            }
            return image;
        }
    }
}
