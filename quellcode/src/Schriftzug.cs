using System;
using System.Drawing;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>"by FrankyByte" in Amiga-Schrift. Die Punkte stammen aus der freien Schrift TopazDouble (Alex Limi, MIT), je Zeile 13 Zeichen zu 8 Punkten.</summary>
    public class Logo : Control
    {
        static readonly string[] Rows = { "6000007e00000060007c003000", "60000060000000600066003000", "7c6600607c3c7c666666667c3c", "666600786606666c667c663066", "66660060603e6678666666307e", "663c00606066666c3c663c3060", "7c180060603e6666187c181c3c", "00300000000000003000300000" };
        public static readonly Color Blue = Color.FromArgb(0, 85, 170);
        public const string Url = "https://www.franky-net.de";
        const int W = 13 * 8;

        public Logo() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); Cursor = Cursors.Hand; Size = new Size(W, 16); AccessibleName = "by FrankyByte"; }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Jeder Punkt ist doppelt so hoch wie breit, so wie auf der Workbench
            float w = Width / (float)W, h = Height / 8f;
            using (var b = new SolidBrush(Look.Logo))
                for (var y = 0; y < 8; y++)
                    for (var x = 0; x < W; x++)
                        if ((Convert.ToInt32(Rows[y].Substring(x / 4, 1), 16) >> 3 - x % 4 & 1) != 0)
                        { int l = (int)Math.Round(x * w), t = (int)Math.Round(y * h); e.Graphics.FillRectangle(b, l, t, (int)Math.Round((x + 1) * w) - l, (int)Math.Round((y + 1) * h) - t); }
        }
    }
}
