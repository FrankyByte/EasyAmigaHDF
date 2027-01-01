using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace EasyAmigaHdf
{
    /// <summary>
    /// Das Aussehen vom Fenster: wie immer oder in den vier Farben der Workbench 1.3 (Blau, Weiß, Schwarz, Orange).
    /// Alle Farben stehen hier. Was Windows selbst malt, zeichnet Apply neu. Gilt ab dem nächsten Start, so wie die Sprache.
    /// </summary>
    public static class Look
    {
        public static readonly string[] Codes = { "normal", "wb13" };
        public static readonly string Code;
        /// <summary>Workbench 1.3 eingestellt.</summary>
        public static readonly bool Wb;

        public static readonly Color WbBlue = Color.FromArgb(0, 85, 170), Orange = Color.FromArgb(255, 136, 0), Faint = Color.FromArgb(150, 185, 218);
        // Red, Amber und Green sind Kennungen. Auf Blau wären sie nicht zu lesen, deshalb zeichnet LabelPaint sie schwarz auf Orange oder mit einem Haken.
        public static readonly Color Grey, Text, Dim, Red, Green, Amber, Button, On, OnText, LogBack, LogText, Info, InfoText, InfoMark, InfoLine, Logo;

        static string FilePath { get { return Path.Combine(Ini.UserDir, "aussehen.txt"); } }

        static Look()
        {
            var a = Environment.GetCommandLineArgs(); var i = Array.IndexOf(a, "--aussehen");
            var c = i > 0 && i + 1 < a.Length ? a[i + 1] : Read();
            Code = Codes.Contains(c) ? c : Codes[0]; Wb = Code == "wb13";
            Func<int, int, int, Color> f = (r, g, b) => Color.FromArgb(r, g, b);
            Grey = Wb ? WbBlue : f(217, 217, 217); Text = Wb ? Color.White : Color.Black; Dim = Wb ? Color.White : f(105, 105, 105);
            Red = Wb ? f(1, 0, 0) : f(163, 32, 26); Amber = Wb ? f(0, 85, 171) : f(170, 100, 0); Green = Wb ? f(255, 255, 254) : f(24, 130, 60);
            Button = Wb ? WbBlue : f(240, 240, 240); On = Wb ? Orange : f(163, 32, 26); OnText = Wb ? Color.Black : Color.White;
            LogBack = Wb ? Color.Black : f(17, 17, 17); LogText = Wb ? Color.White : f(220, 220, 220);
            Info = Wb ? Color.White : f(214, 227, 245); InfoText = Color.Black; InfoMark = Wb ? Orange : WbBlue; InfoLine = Wb ? Color.Black : f(120, 155, 205); Logo = Wb ? Color.White : WbBlue;
        }

        static string Read()
        {
            try { return File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : ""; }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }

        public static void Save(string code) { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); File.WriteAllText(FilePath, code); }

        /// <summary>Zeile in einer Liste: nicht erkannte stehen bei der Workbench auf Orange.</summary>
        public static Color RowBack(bool bad, Color normal) { return Wb && bad ? Orange : normal; }

        /// <summary>Am Ende vom Aufbau eines Fensters aufrufen, ohne Workbench 1.3 passiert nichts.</summary>
        public static void Apply(Form f) { if (!Wb) return; f.BackColor = Grey; f.ForeColor = Text; foreach (Control c in f.Controls) Dress(c); }

        static void Dress(Control c)
        {
            if (c is LinkLabel) { var l = (LinkLabel)c; l.LinkColor = l.VisitedLinkColor = Color.White; l.ActiveLinkColor = Orange; l.DisabledLinkColor = Faint; }
            else if (c is Label) c.Paint += LabelPaint;
            else if (c is Button) { ((Button)c).FlatStyle = FlatStyle.Flat; c.Paint += ButtonPaint; }
            else if (c is CheckBox || c is RadioButton) c.Paint += CheckPaint;
            else if (c is GroupBox) c.Paint += BoxPaint;
            else if (c is ComboBox)
            {
                var b = (ComboBox)c; b.FlatStyle = FlatStyle.Flat; b.DrawMode = DrawMode.OwnerDrawFixed; b.ItemHeight = b.Font.Height + 2; b.DrawItem += ItemPaint; Field(c);
            }
            else if (c is ListBox || c is ListView) { c.BackColor = Color.White; c.ForeColor = Color.Black; }
            else if (c is TextBoxBase && !((TextBoxBase)c).ReadOnly || c is NumericUpDown) { Field(c); return; }
            foreach (Control k in c.Controls) Dress(k);
        }

        static void Field(Control c) { EventHandler h = (s, e) => c.BackColor = c.Enabled ? Color.White : Faint; c.ForeColor = Color.Black; c.EnabledChanged += h; h(null, null); }

        static float Scale(Graphics g) { return g.DpiX / 96f; }
        static bool Dark(Color c) { return c.GetBrightness() < 0.6f; }
        static Color Ghost(Control c) { return Dark(c.BackColor) ? Faint : Color.FromArgb(110, 145, 180); }
        static void Fill(Graphics g, Color c, Rectangle r) { using (var b = new SolidBrush(c)) g.FillRectangle(b, r); }
        static void Frame(Graphics g, Color c, Rectangle r, int w) { Fill(g, c, new Rectangle(r.X, r.Y, r.Width, w)); Fill(g, c, new Rectangle(r.X, r.Bottom - w, r.Width, w)); Fill(g, c, new Rectangle(r.X, r.Y, w, r.Height)); Fill(g, c, new Rectangle(r.Right - w, r.Y, w, r.Height)); }
        static void Tick(Graphics g, Color c, Rectangle r, float w)
        {
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(c, w)) g.DrawLines(p, new[] { new PointF(r.X + r.Width * 0.2f, r.Y + r.Height * 0.5f), new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.75f), new PointF(r.X + r.Width * 0.82f, r.Y + r.Height * 0.22f) });
            g.SmoothingMode = old;
        }

        static void LabelPaint(object s, PaintEventArgs e)
        {
            var l = (Label)s; bool bad = l.ForeColor == Red || l.ForeColor == Amber, good = l.ForeColor == Green;
            if (l.Text == "" || l.Enabled && !bad && !good) return;
            var g = e.Graphics; var r = l.ClientRectangle; Fill(g, l.BackColor, r); var k = Scale(g);
            var t = l.AutoSize ? TextFormatFlags.Default : l.AutoEllipsis ? TextFormatFlags.EndEllipsis : TextFormatFlags.WordBreak; t |= TextFormatFlags.NoPrefix;
            if (good) { var q = (int)(13 * k); Tick(g, l.Enabled ? Color.White : Ghost(l), new Rectangle(1, 1, q, q), 2 * k); r.X += q + 1; r.Width -= q + 1; }
            if (bad && l.Enabled) { var m = TextRenderer.MeasureText(g, l.Text, l.Font, r.Size, t); Fill(g, Orange, new Rectangle(0, 0, Math.Min(r.Width, m.Width), Math.Min(r.Height, m.Height))); }
            TextRenderer.DrawText(g, l.Text, l.Font, r, !l.Enabled ? Ghost(l) : bad ? Color.Black : Color.White, t);
        }

        static void ButtonPaint(object s, PaintEventArgs e)
        {
            var b = (Button)s; var g = e.Graphics; var r = b.ClientRectangle; var w = Math.Max(1, (int)Scale(g));
            var hot = b.Enabled && (b.BackColor == On || r.Contains(b.PointToClient(Control.MousePosition)));
            Color back = hot ? Orange : WbBlue, fore = !b.Enabled ? Faint : hot ? Color.Black : Color.White;
            Fill(g, back, r); Frame(g, fore, r, b.Enabled ? 2 * w : w);
            if (b.Focused && b.Enabled) Frame(g, fore, Rectangle.Inflate(r, -4 * w, -4 * w), w);
            TextRenderer.DrawText(g, b.Text, b.Font, r, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | (b.Text.IndexOf('\n') < 0 ? TextFormatFlags.SingleLine : TextFormatFlags.WordBreak) | TextFormatFlags.NoPrefix);
        }

        static void CheckPaint(object s, PaintEventArgs e)
        {
            var c = (ButtonBase)s; var radio = c as RadioButton; var on = radio != null ? radio.Checked : ((CheckBox)c).Checked;
            var g = e.Graphics; var r = c.ClientRectangle; var k = Scale(g); var q = (int)(13 * k); var box = new Rectangle(0, (r.Height - q) / 2, q, q);
            var fore = c.Enabled ? Color.White : Faint; Fill(g, c.BackColor, r);
            if (radio != null)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; using (var b = new SolidBrush(fore)) g.FillEllipse(b, box);
                if (on) using (var b = new SolidBrush(Color.Black)) g.FillEllipse(b, Rectangle.Inflate(box, -(int)(4 * k), -(int)(4 * k))); g.SmoothingMode = SmoothingMode.Default;
            }
            else
            {
                // Aus: nur der Rahmen. An: orange mit Haken, das sieht man auch aus dem Augenwinkel.
                Fill(g, !on ? WbBlue : c.Enabled ? Orange : Faint, box); Frame(g, fore, box, Math.Max(1, (int)k)); if (on) Tick(g, c.Enabled ? Color.Black : WbBlue, box, 2 * k);
            }
            var t = new Rectangle(q + (int)(3 * k), 0, r.Width - q - (int)(3 * k), r.Height); var f = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, c.Text, c.Font, t, fore, f);
            if (c.Focused && c.Enabled) { var m = TextRenderer.MeasureText(g, c.Text, c.Font, t.Size, f); using (var p = new Pen(Orange) { DashStyle = DashStyle.Dot }) g.DrawRectangle(p, t.X, 1, Math.Min(m.Width, t.Width - 1), r.Height - 3); }
        }

        /// <summary>Ein Rahmen wie ein Fenster der Workbench 1.3, mit weißer Titelleiste und den blauen Streifen zum Anfassen.</summary>
        static void BoxPaint(object s, PaintEventArgs e)
        {
            var c = (GroupBox)s; var g = e.Graphics; var r = c.ClientRectangle; var k = Scale(g); var h = (int)(17 * k); var w = Math.Max(1, (int)k);
            Fill(g, c.BackColor, r); Frame(g, Color.White, r, w); Fill(g, Color.White, new Rectangle(0, 0, r.Width, h));
            var f = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix; var m = TextRenderer.MeasureText(g, c.Text, c.Font, r.Size, f).Width;
            TextRenderer.DrawText(g, c.Text, c.Font, new Rectangle((int)(4 * k), 0, r.Width, h), WbBlue, f);
            var x = (int)(8 * k) + m; if (r.Width - x > 20 * k) foreach (var y in new[] { 4, 10 }) Fill(g, WbBlue, new Rectangle(x, (int)(y * k), r.Width - x - (int)(6 * k), (int)(3 * k)));
        }

        static void ItemPaint(object s, DrawItemEventArgs e)
        {
            var c = (ComboBox)s; var edit = (e.State & DrawItemState.ComboBoxEdit) != 0; var sel = (e.State & DrawItemState.Selected) != 0 && !edit;
            Fill(e.Graphics, sel ? Orange : c.Enabled ? Color.White : Faint, e.Bounds);
            if (e.Index >= 0) TextRenderer.DrawText(e.Graphics, c.GetItemText(c.Items[e.Index]), c.Font, e.Bounds, c.Enabled ? Color.Black : Color.FromArgb(70, 100, 130), TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            if (edit && (e.State & DrawItemState.Focus) != 0) using (var p = new Pen(Orange)) e.Graphics.DrawRectangle(p, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
        }
    }

    /// <summary>Fortschritt, bei der Workbench 1.3 in Orange.</summary>
    public class LookBar : ProgressBar
    {
        public LookBar() { if (Look.Wb) SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Look.Wb) { base.OnPaint(e); return; }
            var r = ClientRectangle; e.Graphics.Clear(Look.WbBlue);
            using (var b = new SolidBrush(Look.Orange)) e.Graphics.FillRectangle(b, 3, 3, (r.Width - 6) * (Value - Minimum) / Math.Max(1, Maximum - Minimum), r.Height - 6);
            using (var p = new Pen(Color.White)) e.Graphics.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
        }
    }

    /// <summary>Die Reiter. Windows malt den Streifen daneben immer grau, deshalb für die Workbench 1.3 selbst gezeichnet.</summary>
    public class LookTabs : TabControl
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        IntPtr font;

        public LookTabs() { if (Look.Wb) SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }

        /// <summary>Mit UserPaint bekommt das Windows-Element die Schrift nicht mehr von selbst und rechnet die Reiter zu schmal.</summary>
        void TellFont()
        {
            if (!Look.Wb || !IsHandleCreated || Type.GetType("Mono.Runtime") != null) return;
            var old = font; font = Font.ToHfont(); SendMessage(Handle, 0x30, font, new IntPtr(1)); if (old != IntPtr.Zero) DeleteObject(old);
        }
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); TellFont(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); TellFont(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); if (Look.Wb) Invalidate(); }
        protected override void Dispose(bool disposing) { base.Dispose(disposing); if (font != IntPtr.Zero) { DeleteObject(font); font = IntPtr.Zero; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!Look.Wb) { base.OnPaint(e); return; }
            var g = e.Graphics; g.Clear(Look.WbBlue); if (TabCount == 0) return;
            using (var white = new SolidBrush(Color.White)) using (var orange = new SolidBrush(Look.Orange)) using (var pen = new Pen(Color.White))
            {
                for (var i = 0; i < TabCount; i++)
                {
                    var r = GetTabRect(i); var on = i == SelectedIndex; r.Width -= 3;
                    if (on) g.FillRectangle(white, r); else g.DrawRectangle(pen, r.X, r.Y + 2, r.Width - 1, r.Height - 2);
                    TextRenderer.DrawText(g, TabPages[i].Text, Font, r, on ? Look.WbBlue : Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    if (on && Focused) g.FillRectangle(orange, r.X + 4, r.Bottom - 4, r.Width - 8, 2);
                }
                g.FillRectangle(white, 0, GetTabRect(0).Bottom, Width, 2);
            }
        }
    }
}
