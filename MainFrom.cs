using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace ChateauPanel
{
    // ====================================================================== wyglad (styl okna)
    // Kolory, czcionki i kontrolki w stylu 332 Manager (Potassium).

    // ====================================================================== theme (hex values from Potassium's own theme page)
    static class Theme
    {
        public static readonly Color AppBg = Color.FromArgb(12, 12, 14);       // #151517
        public static readonly Color TitleBg = Color.FromArgb(16, 16, 18);     // #1a1a1d
        public static readonly Color SideBg = Color.FromArgb(13, 13, 15);      // #161618
        public static readonly Color EditorBg = Color.FromArgb(17, 17, 19);    // #1c1c1f
        public static readonly Color PanelBg = Color.FromArgb(16, 16, 18);     // #171719
        public static readonly Color StatusBg = Color.FromArgb(10, 10, 12);    // #141416
        public static readonly Color Elevated = Color.FromArgb(27, 27, 30);    // #212126
        public static readonly Color Card = Color.FromArgb(23, 23, 26);
        public static readonly Color InputBg = Color.FromArgb(9, 9, 11);     // #101012
        public static readonly Color InputLine = Color.FromArgb(35, 35, 37);
        public static readonly Color Line = Color.FromArgb(34, 34, 38);
        public static readonly Color Sep = Color.FromArgb(39, 39, 41);
        public static readonly Color CardLine = Color.FromArgb(40, 40, 45);
        public static readonly Color BtnLine = Color.FromArgb(50, 50, 55);
        public static readonly Color StatusLine = Color.FromArgb(38, 38, 40);
        public static readonly Color ConsoleLine = Color.FromArgb(46, 46, 49);
        public static readonly Color Sel = Color.FromArgb(46, 46, 48);
        public static readonly Color ToggleLine = Color.FromArgb(54, 54, 56);
        public static readonly Color Text = Color.FromArgb(229, 229, 232);     // #e5e5e8
        public static readonly Color Muted = Color.FromArgb(154, 154, 163);    // #9a9aa3
        public static readonly Color Faint = Color.FromArgb(109, 109, 118);    // #6d6d76
        public static readonly Color White = Color.FromArgb(232, 232, 236);    // accent #ffffff
        public static readonly Color OnAccent = Color.FromArgb(22, 22, 26);    // #16161a
        public static readonly Color Ok = Color.FromArgb(88, 214, 141);        // #4ac776
        public static readonly Color Warn = Color.FromArgb(224, 179, 65);      // #e0b341
        public static readonly Color Danger = Color.FromArgb(240, 106, 99);    // #f06a63

        // white overlay of the given strength (0-255) on a background - Potassium's hover / selection / border colors
        public static Color Over(Color bg, int a)
        {
            return Color.FromArgb(bg.R + (255 - bg.R) * a / 255, bg.G + (255 - bg.G) * a / 255, bg.B + (255 - bg.B) * a / 255);
        }
    }

    static class Fonts
    {
        public static readonly Font Body = Make("Segoe UI", 14f);
        public static readonly Font BodySemi = Make("Segoe UI Semibold", 14f);
        public static readonly Font Small = Make("Segoe UI", 13f);
        public static readonly Font SmallSemi = Make("Segoe UI Semibold", 13f);
        public static readonly Font Caps = Make("Segoe UI Semibold", 12f);
        public static readonly Font Heading = Make("Segoe UI Semibold", 17f);

        static Font Make(string family, float px)
        {
            try { return new Font(family, px, FontStyle.Regular, GraphicsUnit.Pixel); }
            catch { return new Font(FontFamily.GenericSansSerif, px, FontStyle.Regular, GraphicsUnit.Pixel); }
        }
    }

    static class Ui
    {
        public const TextFormatFlags LeftFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        public const TextFormatFlags RightFlags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        public const TextFormatFlags CenterFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        public const TextFormatFlags MeasureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

        public static GraphicsPath RR(RectangleF r, float rad)
        {
            float d = rad * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRR(Graphics g, Color c, RectangleF r, float rad)
        {
            using (GraphicsPath p = RR(r, rad))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        // 1 px border drawn inside the rectangle
        public static void StrokeRR(Graphics g, Color c, RectangleF r, float rad)
        {
            RectangleF ir = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (GraphicsPath p = RR(ir, rad))
            using (Pen pen = new Pen(c))
                g.DrawPath(pen, p);
        }

        public static int TextW(string t, Font f)
        {
            return TextRenderer.MeasureText(t, f, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
        }

        // Potassium switch: 40 x 22
        public static void DrawToggle(Graphics g, float x, float y, bool on)
        {
            RectangleF r = new RectangleF(x, y, 40f, 22f);
            if (on)
            {
                FillRR(g, Theme.White, r, 11f);
            }
            else
            {
                FillRR(g, Theme.InputBg, r, 11f);
                StrokeRR(g, Theme.ToggleLine, r, 11f);
            }
            float kx = on ? x + 40f - 4f - 14f : x + 4f;
            using (SolidBrush b = new SolidBrush(on ? Theme.OnAccent : Theme.Faint))
                g.FillEllipse(b, kx, y + 4f, 14f, 14f);
        }
    }

    // Line icons (24 x 24 grid, round caps) in the style Potassium uses.
    static class Icons
    {
        static PointF Polar(float r, double a)
        {
            return new PointF(12f + (float)(r * Math.Cos(a)), 12f + (float)(r * Math.Sin(a)));
        }

        static void Poly(Graphics g, Pen p, params float[] xy)
        {
            PointF[] pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[2 * i], xy[2 * i + 1]);
            g.DrawLines(p, pts);
        }

        static void Rounded(Graphics g, Pen p, float x, float y, float w, float h, float rad)
        {
            using (GraphicsPath gp = Ui.RR(new RectangleF(x, y, w, h), rad)) g.DrawPath(p, gp);
        }

        public static void Draw(Graphics g, string name, float cx, float cy, float size, Color c)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(cx - size / 2f, cy - size / 2f);
            float k = size / 24f;
            g.ScaleTransform(k, k);
            using (Pen p = new Pen(c, 2.25f))
            using (SolidBrush b = new SolidBrush(c))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                switch (name)
                {
                    case "search":
                        g.DrawEllipse(p, 3.5f, 3.5f, 14f, 14f);
                        g.DrawLine(p, 16f, 16f, 20.5f, 20.5f);
                        break;
                    case "chevL": Poly(g, p, 15f, 5f, 8f, 12f, 15f, 19f); break;
                    case "chevR": Poly(g, p, 9f, 5f, 16f, 12f, 9f, 19f); break;
                    case "chevD": Poly(g, p, 5f, 9f, 12f, 16f, 19f, 9f); break;
                    case "chevU": Poly(g, p, 5f, 15f, 12f, 8f, 19f, 15f); break;
                    case "plus":
                        g.DrawLine(p, 12f, 5f, 12f, 19f);
                        g.DrawLine(p, 5f, 12f, 19f, 12f);
                        break;
                    case "minus":
                        g.DrawLine(p, 5f, 12f, 19f, 12f);
                        break;
                    case "x":
                        g.DrawLine(p, 6f, 6f, 18f, 18f);
                        g.DrawLine(p, 18f, 6f, 6f, 18f);
                        break;
                    case "check":
                        Poly(g, p, 4.5f, 12.5f, 9.5f, 17.5f, 19.5f, 7f);
                        break;
                    case "play":
                        {
                            PointF[] tri = new PointF[] { new PointF(7f, 4.5f), new PointF(19.5f, 12f), new PointF(7f, 19.5f) };
                            g.FillPolygon(b, tri);
                            g.DrawPolygon(p, tri);
                        }
                        break;
                    case "playc":
                        {
                            g.DrawEllipse(p, 3f, 3f, 18f, 18f);
                            PointF[] tri2 = new PointF[] { new PointF(10f, 8f), new PointF(16f, 12f), new PointF(10f, 16f) };
                            g.FillPolygon(b, tri2);
                        }
                        break;
                    case "power":
                        g.DrawArc(p, 3f, 3f, 18f, 18f, -45f, 270f);
                        g.DrawLine(p, 12f, 2.5f, 12f, 12f);
                        break;
                    case "gear":
                        {
                            // cog: 8 rounded teeth around a ring with a hub in the middle
                            const int teeth = 8;
                            double step = 2.0 * Math.PI / teeth;
                            List<PointF> cog = new List<PointF>();
                            for (int i = 0; i < teeth; i++)
                            {
                                double a = i * step - Math.PI / 2.0;
                                cog.Add(Polar(7.8f, a - 0.28 * step));
                                cog.Add(Polar(10.4f, a - 0.16 * step));
                                cog.Add(Polar(10.4f, a + 0.16 * step));
                                cog.Add(Polar(7.8f, a + 0.28 * step));
                            }
                            g.DrawPolygon(p, cog.ToArray());
                            g.DrawEllipse(p, 8.8f, 8.8f, 6.4f, 6.4f);
                        }
                        break;
                    case "monitor":
                        Rounded(g, p, 3f, 4f, 18f, 12f, 2.5f);
                        g.DrawLine(p, 8f, 20f, 16f, 20f);
                        g.DrawLine(p, 12f, 16f, 12f, 20f);
                        break;
                    case "user":
                        g.DrawEllipse(p, 8f, 3.5f, 8f, 8f);
                        g.DrawArc(p, 4.5f, 14f, 15f, 12f, 180f, 180f);
                        break;
                    case "cpu":
                        Rounded(g, p, 6f, 6f, 12f, 12f, 2f);
                        Rounded(g, p, 9.5f, 9.5f, 5f, 5f, 1f);
                        g.DrawLine(p, 9f, 2.5f, 9f, 6f);
                        g.DrawLine(p, 15f, 2.5f, 15f, 6f);
                        g.DrawLine(p, 9f, 18f, 9f, 21.5f);
                        g.DrawLine(p, 15f, 18f, 15f, 21.5f);
                        g.DrawLine(p, 2.5f, 9f, 6f, 9f);
                        g.DrawLine(p, 2.5f, 15f, 6f, 15f);
                        g.DrawLine(p, 18f, 9f, 21.5f, 9f);
                        g.DrawLine(p, 18f, 15f, 21.5f, 15f);
                        break;
                    case "window":
                        Rounded(g, p, 3f, 4.5f, 18f, 15f, 2.5f);
                        g.DrawLine(p, 3f, 9.5f, 21f, 9.5f);
                        break;
                    case "chat":
                        Rounded(g, p, 3f, 4f, 18f, 12.5f, 3f);
                        Poly(g, p, 8f, 16.5f, 8f, 20.5f, 12.5f, 16.5f);
                        break;
                    case "box":
                        g.DrawPolygon(p, new PointF[] { new PointF(12f, 3f), new PointF(20f, 7.5f), new PointF(20f, 16.5f), new PointF(12f, 21f), new PointF(4f, 16.5f), new PointF(4f, 7.5f) });
                        g.DrawLine(p, 12f, 12f, 12f, 21f);
                        g.DrawLine(p, 12f, 12f, 4f, 7.5f);
                        g.DrawLine(p, 12f, 12f, 20f, 7.5f);
                        break;
                    case "gauge":
                        g.DrawArc(p, 3f, 6f, 18f, 18f, 180f, 180f);
                        g.DrawLine(p, 12f, 15f, 16.5f, 9.5f);
                        g.DrawLine(p, 3f, 15f, 21f, 15f);
                        break;
                    case "wifi":
                        for (int ri = 1; ri <= 3; ri++)
                        {
                            float rr = 3.8f * ri;
                            g.DrawArc(p, 12f - rr, 19f - rr, rr * 2f, rr * 2f, 220f, 100f);
                        }
                        g.DrawEllipse(p, 11.2f, 18.2f, 1.6f, 1.6f);
                        break;
                    case "trash":
                        g.DrawLine(p, 4f, 7f, 20f, 7f);
                        Poly(g, p, 6f, 7f, 7f, 20f, 17f, 20f, 18f, 7f);
                        Poly(g, p, 9f, 7f, 9f, 4f, 15f, 4f, 15f, 7f);
                        break;
                    case "pencil":
                        Poly(g, p, 4f, 20f, 5.5f, 14.5f, 16f, 4f, 20f, 8f, 9.5f, 18.5f, 4f, 20f);
                        break;
                }
            }
            g.Restore(st);
        }
    }

    // ====================================================================== custom controls
    // Minimize / maximize / restore / close in the title bar (thin 1 px glyphs like Potassium).
    class CaptionBtn : Control
    {
        public int Kind; // 0 minimize, 1 maximize, 2 restore, 3 close
        bool hover, down;

        public CaptionBtn(int kind)
        {
            Kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Size = new Size(46, 40);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color bg = Theme.TitleBg;
            if (hover || down) bg = (Kind == 3) ? Color.FromArgb(196, 43, 28) : Theme.Over(Theme.TitleBg, down ? 30 : 20);
            g.Clear(bg);
            Color fg = (Kind == 3 && (hover || down)) ? Color.White : Theme.Text;
            float cx = Width / 2f;
            float cy = Height / 2f;
            using (Pen p = new Pen(fg, 1f))
            {
                if (Kind == 0)
                {
                    g.DrawLine(p, cx - 5f, (float)Math.Floor(cy) + 0.5f, cx + 5f, (float)Math.Floor(cy) + 0.5f);
                }
                else if (Kind == 1)
                {
                    g.DrawRectangle(p, (float)Math.Floor(cx) - 5f + 0.5f, (float)Math.Floor(cy) - 5f + 0.5f, 9f, 9f);
                }
                else if (Kind == 2)
                {
                    float rx = (float)Math.Floor(cx);
                    float ry = (float)Math.Floor(cy);
                    g.DrawRectangle(p, rx - 2f + 0.5f, ry - 5f + 0.5f, 7f, 7f);
                    using (SolidBrush fb = new SolidBrush(bg)) g.FillRectangle(fb, rx - 5f, ry - 2f, 8f, 8f);
                    g.DrawRectangle(p, rx - 5f + 0.5f, ry - 2f + 0.5f, 7f, 7f);
                }
                else
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawLine(p, cx - 5f, cy - 5f, cx + 5f, cy + 5f);
                    g.DrawLine(p, cx + 5f, cy - 5f, cx - 5f, cy + 5f);
                }
            }
        }
    }

    // Potassium button: 32 px high, radius 6. Kind 0 = primary (white, like Run), 1 = outline (like Attach), 2 = ghost.
    class Btn : Control
    {
        public string Icon = "";
        public string Caption = "";
        public int Kind;
        public int IconSize = 16;
        public Color IconColor = Color.Empty;
        public Color IconHoverColor = Color.Empty;
        public bool Armed;
        bool hover, down;

        public Btn(string icon, string caption, int kind)
        {
            Icon = icon;
            Caption = caption;
            Kind = kind;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            Size = new Size(PreferredWidth(), 32);
        }

        public int PreferredWidth()
        {
            if (Caption.Length == 0) return 32;
            int w = 11 + 11 + 8 + Ui.TextW(Caption, Fonts.Body); // +8 zapasu: tekst nie moze byc obciety
            if (Icon.Length > 0) w += IconSize + 7;
            return w;
        }

        public void FitWidth()
        {
            Width = PreferredWidth();
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color pbg = BackColor;
            g.Clear(pbg);
            bool on = Enabled;
            Color fill = pbg;
            Color line = Color.Empty;
            Color fg;
            if (Kind == 0)
            {
                fill = !on ? Color.FromArgb(84, 84, 90) : (down ? Color.FromArgb(200, 200, 205) : (hover ? Theme.Text : Theme.White));
                fg = Theme.OnAccent;
            }
            else if (Kind == 1)
            {
                fill = down ? Theme.Over(Theme.Elevated, 34) : (hover && on ? Theme.Over(Theme.Elevated, 17) : Theme.Elevated);
                line = Theme.BtnLine;
                fg = on ? Theme.Text : Theme.Faint;
                if (Armed) { line = Theme.Danger; fg = Theme.Danger; }
            }
            else
            {
                fill = ((hover || down) && on) ? Theme.Over(pbg, down ? 30 : 20) : pbg;
                fg = (hover && on) ? Theme.Text : Theme.Muted;
            }
            RectangleF rf = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, fill, rf, 9f);
            if (!line.IsEmpty) Ui.StrokeRR(g, line, rf, 9f);

            int gw = Icon.Length > 0 ? IconSize : 0;
            int cw = Caption.Length > 0 ? Ui.TextW(Caption, Fonts.Body) : 0;
            int total = gw + cw + ((gw > 0 && cw > 0) ? 7 : 0);
            int x0 = (Width - total) / 2;
            Color ic = IconColor.IsEmpty ? fg : IconColor;
            if (hover && on && !IconHoverColor.IsEmpty) ic = IconHoverColor;
            if (gw > 0)
            {
                Icons.Draw(g, Icon, x0 + gw / 2f, Height / 2f, IconSize, ic);
                x0 += gw + 7;
            }
            if (cw > 0)
                TextRenderer.DrawText(g, Caption, Fonts.Body, new Rectangle(x0, 0, cw + 12, Height), fg,
                    (Ui.LeftFlags & ~TextFormatFlags.EndEllipsis) | TextFormatFlags.NoClipping);
        }
    }

    // Rounded dark input (optionally with an icon and placeholder text; optionally multi-line).
    class InputBox : Control
    {
        public TextBox Tb;
        string icon;
        string cue = "";
        bool focused;

        public InputBox(string iconName, bool multiline)
        {
            icon = iconName;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Tb = new TextBox();
            Tb.BorderStyle = BorderStyle.None;
            Tb.BackColor = Theme.InputBg;
            Tb.ForeColor = Theme.Text;
            Tb.Font = Fonts.Body;
            if (multiline)
            {
                Tb.Multiline = true;
                Tb.WordWrap = true;
                Tb.AcceptsReturn = true;
            }
            Tb.GotFocus += delegate { focused = true; Invalidate(); };
            Tb.LostFocus += delegate { focused = false; Invalidate(); };
            Tb.HandleCreated += delegate { if (Tb.Multiline) Win.DarkScroll(Tb); };
            Controls.Add(Tb);
            Size = new Size(200, 32);
            LayoutInner();
        }

        public string Cue
        {
            get { return cue; }
            set
            {
                cue = value ?? "";
                Tb.PlaceholderText = cue;
            }
        }

        void LayoutInner()
        {
            if (Tb == null) return;
            if (Tb.Multiline)
            {
                Tb.SetBounds(12, 9, Math.Max(10, Width - 24), Math.Max(10, Height - 18));
                return;
            }
            int left = icon.Length > 0 ? 38 : 12;
            Tb.Location = new Point(left, Math.Max(0, (Height - Tb.Height) / 2));
            Tb.Width = Math.Max(10, Width - left - 12);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutInner();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF rf = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, Theme.InputBg, rf, 8f);
            Ui.StrokeRR(g, focused ? Color.FromArgb(90, 90, 96) : Theme.InputLine, rf, 8f);
            if (icon.Length > 0) Icons.Draw(g, icon, 20f, Height / 2f, 16f, Theme.Faint);
        }
    }

    // Potassium switch.
    class Toggle : Control
    {
        bool on;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return on; }
            set
            {
                if (on == value) return;
                on = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            Size = new Size(40, 22);
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            Ui.DrawToggle(g, 0f, 0f, on);
        }
    }

    // Settings card: rows with a title + description on the left and a control on the right.
    class Card : Control
    {
        class RowInfo
        {
            public string Title, Desc;
            public int Top, H, CW, CH;
            public Control Ctl;
        }

        readonly List<RowInfo> rows = new List<RowInfo>();
        int used;

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Height = 2;
        }

        public void AddRow(string title, string desc, Control ctl, int cw, int ch)
        {
            RowInfo r = new RowInfo();
            r.Title = title;
            r.Desc = desc ?? "";
            r.H = r.Desc.Length > 0 ? 65 : 55;
            r.Top = 1 + used;
            r.Ctl = ctl;
            r.CW = cw;
            r.CH = ch;
            used += r.H + 1;
            rows.Add(r);
            if (ctl != null)
            {
                ctl.BackColor = Theme.Card;
                ctl.Size = new Size(cw, ch);
                Controls.Add(ctl);
            }
            Height = 2 + used - 1;
            PlaceControls();
            Invalidate();
        }

        public string AllText()
        {
            StringBuilder sb = new StringBuilder();
            foreach (RowInfo r in rows) sb.Append(r.Title).Append(' ').Append(r.Desc).Append(' ');
            return sb.ToString().ToLowerInvariant();
        }

        void PlaceControls()
        {
            foreach (RowInfo r in rows)
                if (r.Ctl != null) r.Ctl.Location = new Point(Width - 16 - r.CW, r.Top + (r.H - r.CH) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceControls();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF rf = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, Theme.Card, rf, 10f);
            for (int i = 0; i < rows.Count; i++)
            {
                RowInfo r = rows[i];
                if (i < rows.Count - 1)
                {
                    using (Pen lp = new Pen(Theme.CardLine)) g.DrawLine(lp, 1, r.Top + r.H, Width - 2, r.Top + r.H);
                }
                int tw = Math.Max(40, Width - 32 - r.CW - 24);
                if (r.Desc.Length > 0)
                {
                    TextRenderer.DrawText(g, r.Title, Fonts.Body, new Rectangle(16, r.Top + 12, tw, 22), Theme.Text, Ui.LeftFlags);
                    TextRenderer.DrawText(g, r.Desc, Fonts.Small, new Rectangle(16, r.Top + 35, tw, 20), Theme.Muted, Ui.LeftFlags);
                }
                else
                {
                    TextRenderer.DrawText(g, r.Title, Fonts.Body, new Rectangle(16, r.Top, tw, r.H), Theme.Text, Ui.LeftFlags);
                }
            }
            Ui.StrokeRR(g, Theme.CardLine, rf, 10f);
        }
    }

    // Bottom status bar (left items, right items, and a final dot + status).
    class StatusBarCtl : Control
    {
        public List<string> LeftItems = new List<string>();
        public List<string> RightItems = new List<string>();
        public string Indicator = "";
        public Color LeftDot = Theme.Faint;
        public Color IndicatorDot = Theme.Faint;

        public StatusBarCtl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.StatusBg);
            using (Pen p = new Pen(Theme.StatusLine)) g.DrawLine(p, 0, 0, Width, 0);

            int x = 14;
            for (int i = 0; i < LeftItems.Count; i++)
            {
                if (i == 0)
                {
                    using (SolidBrush lb = new SolidBrush(LeftDot)) g.FillEllipse(lb, x, Height / 2f - 3.5f, 7f, 7f);
                    x += 14;
                }
                int lw = Ui.TextW(LeftItems[i], Fonts.Small);
                TextRenderer.DrawText(g, LeftItems[i], Fonts.Small, new Rectangle(x, 0, lw + 4, Height), Theme.Muted, Ui.LeftFlags);
                x += lw + 24;
            }

            int rx = Width - 34;
            if (Indicator.Length > 0)
            {
                int iw = Ui.TextW(Indicator, Fonts.Small);
                rx -= iw;
                TextRenderer.DrawText(g, Indicator, Fonts.Small, new Rectangle(rx, 0, iw + 4, Height), Theme.Muted, Ui.LeftFlags);
                rx -= 14;
                using (SolidBrush ib = new SolidBrush(IndicatorDot)) g.FillEllipse(ib, rx, Height / 2f - 3.5f, 7f, 7f);
                rx -= 24;
            }
            for (int j = RightItems.Count - 1; j >= 0; j--)
            {
                int rw = Ui.TextW(RightItems[j], Fonts.Small);
                rx -= rw;
                TextRenderer.DrawText(g, RightItems[j], Fonts.Small, new Rectangle(rx, 0, rw + 4, Height), Theme.Muted, Ui.LeftFlags);
                rx -= 24;
            }
        }
    }

    // Potassium-style drop-down: closed it looks like an input, open it shows a small dark list.
    class Dropdown : Control
    {
        public string[] Items;
        int sel;
        bool hover;
        DateTime lastClosed = DateTime.MinValue;
        public event EventHandler SelectedIndexChanged;

        public Dropdown(string[] items)
        {
            Items = items;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            Size = new Size(180, 32);
        }

        public int SelectedIndex
        {
            get { return sel; }
            set
            {
                int v = Math.Max(0, Math.Min(Items.Length - 1, value));
                if (v == sel) return;
                sel = v;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if ((DateTime.Now - lastClosed).TotalMilliseconds < 250) return; // the click that closed the list must not reopen it
            DropdownPopup pop = new DropdownPopup(Items, sel, Width);
            pop.Location = PointToScreen(new Point(0, Height + 4));
            pop.Picked += delegate(int i) { SelectedIndex = i; };
            pop.FormClosed += delegate { lastClosed = DateTime.Now; };
            pop.Show(FindForm());
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF rf = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, Theme.InputBg, rf, 8f);
            Ui.StrokeRR(g, hover ? Color.FromArgb(70, 70, 76) : Theme.InputLine, rf, 8f);
            TextRenderer.DrawText(g, Items[sel], Fonts.Body, new Rectangle(12, 0, Math.Max(10, Width - 40), Height), Theme.Text, Ui.LeftFlags);
            Icons.Draw(g, "chevD", Width - 18f, Height / 2f, 16f, Theme.Muted);
        }
    }

    class DropdownPopup : Form
    {
        readonly string[] items;
        readonly int selected;
        int hoverIdx = -1;
        bool closing;
        public event Action<int> Picked;
        const int RowH = 30;

        public DropdownPopup(string[] list, int sel, int width)
        {
            items = list;
            selected = sel;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Elevated;
            Font = Fonts.Body;
            DoubleBuffered = true;
            ClientSize = new Size(Math.Max(width, 160), 8 + list.Length * RowH);
            using (GraphicsPath gp = Ui.RR(new RectangleF(0f, 0f, ClientSize.Width, ClientSize.Height), 8f))
                Region = new Region(gp);
            Deactivate += delegate { CloseOnce(); };
        }

        void CloseOnce()
        {
            if (closing) return;
            closing = true;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message m, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                CloseOnce();
                return true;
            }
            return base.ProcessCmdKey(ref m, keyData);
        }

        int IndexAt(int y)
        {
            int i = (y - 4) / RowH;
            if (y < 4 || i < 0 || i >= items.Length) return -1;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Y);
            if (i != hoverIdx)
            {
                hoverIdx = i;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = IndexAt(e.Y);
            if (i >= 0 && Picked != null) Picked(i);
            CloseOnce();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Elevated);
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = new Rectangle(4, 4 + i * RowH, Width - 8, RowH - 2);
                if (i == hoverIdx) Ui.FillRR(g, Theme.Over(Theme.Elevated, 22), r, 6f);
                TextRenderer.DrawText(g, items[i], Fonts.Body, new Rectangle(r.X + 10, r.Y, r.Width - 40, r.Height), Theme.Text, Ui.LeftFlags);
                if (i == selected) Icons.Draw(g, "check", r.Right - 16f, r.Y + r.Height / 2f, 14f, Theme.Text);
            }
            Ui.StrokeRR(g, Theme.BtnLine, new RectangleF(0f, 0f, Width, Height), 8f);
        }
    }

    // Message / question window in the style of the app (replaces the grey Windows message boxes).
    class AppDialog : Form
    {
        int result = -1;
        readonly string title;
        readonly string text;
        readonly Rectangle textRect;

        // buttons are shown left to right; the last one is the main (white) button. Returns the index clicked, or -1 for Esc.
        public static int Ask(Form owner, string title, string text, params string[] buttons)
        {
            using (AppDialog d = new AppDialog(title, text, buttons))
            {
                if (owner != null) d.ShowDialog(owner);
                else { d.StartPosition = FormStartPosition.CenterScreen; d.ShowDialog(); }
                return d.result;
            }
        }

        AppDialog(string titleText, string body, string[] buttons)
        {
            title = titleText;
            text = body;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.EditorBg;
            Font = Fonts.Body;
            DoubleBuffered = true;
            int w = 460;
            int textH = TextRenderer.MeasureText(body, Fonts.Small, new Size(w - 48, 2000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height;
            textRect = new Rectangle(24, 60, w - 48, textH);
            int h = 60 + textH + 28 + 32 + 24;
            ClientSize = new Size(w, h);
            int x = w - 24;
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                Btn b = new Btn("", buttons[i], i == buttons.Length - 1 ? 0 : 1);
                x -= b.Width;
                b.Location = new Point(x, h - 24 - 32);
                int idx = i;
                b.Click += delegate
                {
                    result = idx;
                    DialogResult = DialogResult.OK;
                };
                Controls.Add(b);
                x -= 8;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.EditorBg);
            TextRenderer.DrawText(g, title, Fonts.Heading, new Rectangle(24, 18, Width - 48, 30), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, text, Fonts.Small, textRect, Theme.Muted,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.Top);
            using (Pen p = new Pen(Theme.CardLine)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 56)
            {
                Win.DragWindow(this);
            }
        }

        protected override bool ProcessCmdKey(ref Message m, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }
            return base.ProcessCmdKey(ref m, keyData);
        }
    }

    // Male pomocnicze wywolania WinAPI dla nowego wygladu (przeciaganie okna, ciemne scrollbary).
    internal static class Win
    {
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] private static extern int SetWindowTheme(IntPtr h, string app, string idList);

        public static void DragWindow(Form f)
        {
            ReleaseCapture();
            SendMessage(f.Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // WM_NCLBUTTONDOWN, HTCAPTION
        }

        // ciemne scrollbary (Windows 10+)
        public static void DarkScroll(Control c)
        {
            try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }
            catch { }
        }
    }

    // Gorny pasek okna: tytul na srodku, przyciski okna dokladane z prawej.
    class TitleBar : Control
    {
        public string Title = "";

        public TitleBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.TitleBg);
            using (Pen p = new Pen(Theme.Line)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            TextRenderer.DrawText(g, Title, Fonts.Body, new Rectangle(0, 0, Width, Height - 1), Theme.Muted, Ui.CenterFlags);
        }
    }

    // Wiersz konta w panelu bocznym: kropka statusu, nick, ID oraz przyciski ustawien i zamkniecia sesji.
    class AccountRow : Control
    {
        public string Title = "";
        public string SubText = "";
        public Color Dot = Theme.Faint;
        public event EventHandler RowClicked;
        public event EventHandler SettingsClicked;
        public event EventHandler CloseClicked;
        bool hover;
        int hoverPart; // 0 = caly wiersz, 1 = ustawienia, 2 = zamknij sesje
        int downPart;

        public AccountRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            Size = new Size(206, 44);
        }

        Rectangle SettingsRect() { return new Rectangle(Width - 62, (Height - 24) / 2, 24, 24); }
        Rectangle CloseRect() { return new Rectangle(Width - 34, (Height - 24) / 2, 24, 24); }

        int PartAt(Point p)
        {
            if (SettingsRect().Contains(p)) return 1;
            if (CloseRect().Contains(p)) return 2;
            return 0;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            hoverPart = 0;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int p = PartAt(e.Location);
            if (p != hoverPart) { hoverPart = p; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            downPart = PartAt(e.Location);
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !ClientRectangle.Contains(e.Location)) return;
            int part = PartAt(e.Location);
            if (part != downPart) return;
            if (part == 1) { if (SettingsClicked != null) SettingsClicked(this, EventArgs.Empty); }
            else if (part == 2) { if (CloseClicked != null) CloseClicked(this, EventArgs.Empty); }
            else { if (RowClicked != null) RowClicked(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            if (hover) Ui.FillRR(g, Theme.Over(Theme.SideBg, 15), new RectangleF(0f, 0f, Width, Height), 8f);

            using (SolidBrush db = new SolidBrush(Dot))
                g.FillEllipse(db, 14f, (Height - 8f) / 2f, 8f, 8f);

            int tw = Math.Max(10, Width - 34 - 70);
            TextRenderer.DrawText(g, Title, Fonts.Body, new Rectangle(34, 4, tw, 20), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, SubText, Fonts.Small, new Rectangle(34, 23, tw, 17), Theme.Faint, Ui.LeftFlags);

            Rectangle sr = SettingsRect();
            Rectangle cr = CloseRect();
            bool hs = hover && hoverPart == 1;
            bool hc = hover && hoverPart == 2;
            if (hs) Ui.FillRR(g, Color.FromArgb(64, 64, 70), new RectangleF(sr.X, sr.Y, sr.Width, sr.Height), 6f);
            Icons.Draw(g, "gear", sr.X + 12f, sr.Y + 12f, 16f, hs ? Theme.Text : Theme.Muted);
            if (hc) Ui.FillRR(g, Color.FromArgb(64, 64, 70), new RectangleF(cr.X, cr.Y, cr.Width, cr.Height), 6f);
            Icons.Draw(g, "x", cr.X + 12f, cr.Y + 12f, 14f, hc ? Theme.Danger : Theme.Muted);
        }
    }

    // Wspolna baza okien dialogowych: bez ramki, ciemne tlo, naglowek, przycisk X, przeciaganie za gore.
    class StyledDialog : Form
    {
        protected string Heading = "";
        protected Btn BtnClose;

        protected StyledDialog(int w, int h, string heading)
        {
            Heading = heading;
            Text = heading;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(w, h);
            BackColor = Theme.EditorBg;
            ForeColor = Theme.Text;
            Font = Fonts.Body;
            DoubleBuffered = true;

            BtnClose = new Btn("x", "", 2);
            BtnClose.Size = new Size(28, 28);
            BtnClose.BackColor = Theme.EditorBg;
            BtnClose.Location = new Point(w - 24 - 28 + 8, 16);
            BtnClose.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(BtnClose);
        }

        protected virtual void PaintBody(Graphics g) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.EditorBg);
            TextRenderer.DrawText(g, Heading, Fonts.Heading, new Rectangle(24, 20, Width - 90, 28), Theme.Text, Ui.LeftFlags);
            PaintBody(g);
            using (Pen p = new Pen(Theme.CardLine)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 56) Win.DragWindow(this);
        }
    }


    // ========== Multi-instancja ==========
    public static class MultiInstance
    {
        private const string MutexName = @"Local\ROBLOX_singletonEvent";
        private static Mutex _mtx;
        public static bool Enable()
        {
            if (_mtx != null) return true;
            try { _mtx = new Mutex(false, MutexName); return true; }
            catch { return false; }
        }
        public static void Disable()
        {
            if (_mtx != null) { try { _mtx.Dispose(); } catch { } _mtx = null; }
        }
    }

    // ========== Wyciszanie Robloxa ==========
    internal static class AudioMuter
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        internal class MMDeviceEnumeratorComObject { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices); [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface); }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioSessionManager2 { [PreserveSig] int GetAudioSessionControl(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSimpleAudioVolume(IntPtr a, int b, out IntPtr c); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e); }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session); }
        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IAudioSessionControl2 { [PreserveSig] int GetState(out int state); [PreserveSig] int GetDisplayName(out IntPtr name); [PreserveSig] int SetDisplayName(IntPtr value, ref Guid ctx); [PreserveSig] int GetIconPath(out IntPtr path); [PreserveSig] int SetIconPath(IntPtr value, ref Guid ctx); [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(ref Guid g, ref Guid ctx); [PreserveSig] int RegisterAudioSessionNotification(IntPtr n); [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n); [PreserveSig] int GetSessionIdentifier(out IntPtr id); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id); [PreserveSig] int GetProcessId(out int pid); [PreserveSig] int IsSystemSoundsSession(); [PreserveSig] int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut); }
        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface ISimpleAudioVolume { [PreserveSig] int SetMasterVolume(float level, ref Guid ctx); [PreserveSig] int GetMasterVolume(out float level); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute); }

        public static void SetMute(HashSet<int> pids, bool mute)
        {
            if (pids == null || pids.Count == 0) return;
            IMMDeviceEnumerator en = null; IMMDevice dev = null; IAudioSessionManager2 mgr = null; IAudioSessionEnumerator ses = null;
            try
            {
                en = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return;
                Guid iid = typeof(IAudioSessionManager2).GUID;
                object o;
                if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || o == null) return;
                mgr = (IAudioSessionManager2)o;
                if (mgr.GetSessionEnumerator(out ses) != 0 || ses == null) return;
                int count; ses.GetCount(out count);
                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl2 ctl = null;
                    try
                    {
                        if (ses.GetSession(i, out ctl) != 0 || ctl == null) continue;
                        int pid; ctl.GetProcessId(out pid);
                        if (!pids.Contains(pid)) continue;
                        var vol = ctl as ISimpleAudioVolume;
                        if (vol != null) { Guid g = Guid.Empty; vol.SetMute(mute, ref g); }
                    }
                    catch { }
                    finally { if (ctl != null) Marshal.ReleaseComObject(ctl); }
                }
            }
            catch { }
            finally
            {
                try { if (ses != null) Marshal.ReleaseComObject(ses); } catch { }
                try { if (mgr != null) Marshal.ReleaseComObject(mgr); } catch { }
                try { if (dev != null) Marshal.ReleaseComObject(dev); } catch { }
                try { if (en != null) Marshal.ReleaseComObject(en); } catch { }
            }
        }
    }

    // ========== Modele ==========
    // Stan konta pokazywany kropka: Offline = czerwona, Starting / Waiting = zolta (okno jest, ale konto nie jest jeszcze w grze), Online = zielona.
    public enum AccState { Offline, Starting, Waiting, Online }

    // Roblox odmowil biletu logowania i zada captchy / weryfikacji (odpowiedz 403 z naglowkami rblx-challenge-*).
    public class ChallengeRequiredException : Exception
    {
        public ChallengeRequiredException(string message) : base(message) { }
    }

    public class Account
    {
        public string Cookie { get; set; }
        public string Username { get; set; }
        public string UserId { get; set; }
        public int PresenceType { get; set; }
        public string ServerJobId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public IntPtr RobloxWindowHandle { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public int RobloxPid { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public DateTime LaunchTime { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public string AssignedJobId { get; set; } // serwer przydzielony z puli (tryb "inny serwer na konto")
        // -1 = brak pomiaru (proces nie dziala albo nie udalo sie odczytac)
        [System.Text.Json.Serialization.JsonIgnore] public double CpuPercent { get; set; } = -1;
        [System.Text.Json.Serialization.JsonIgnore] public long RamBytes { get; set; } = -1;

        // --- stan kropki i captcha (tylko w pamieci, nie trafia do accounts.json) ---
        [System.Text.Json.Serialization.JsonIgnore] public AccState State { get; set; } = AccState.Offline;
        [System.Text.Json.Serialization.JsonIgnore] public string StateNote { get; set; } = "";
        [System.Text.Json.Serialization.JsonIgnore] public bool CaptchaSuspected { get; set; }   // tytul okna Robloxa wskazuje na captche / weryfikacje
        [System.Text.Json.Serialization.JsonIgnore] public bool ChallengePending { get; set; }   // Roblox odmowil biletu logowania i wymaga captchy
        [System.Text.Json.Serialization.JsonIgnore] public DateTime ChallengeAtUtc { get; set; } = DateTime.MinValue;
        [System.Text.Json.Serialization.JsonIgnore] public bool WaitNotified { get; set; }       // powiadomienie dla tego uruchomienia juz pokazane
        [System.Text.Json.Serialization.JsonIgnore] public bool EverOnline { get; set; }         // konto bylo w grze od ostatniego startu (pozniejszy wylot to nie captcha przy starcie)
        [System.Text.Json.Serialization.JsonIgnore] public DateTime PresenceAt { get; set; } = DateTime.MinValue;     // UTC ostatniego udanego odczytu obecnosci
        [System.Text.Json.Serialization.JsonIgnore] public DateTime NextPresenceAt { get; set; } = DateTime.MinValue; // UTC kiedy pytac ponownie
        [System.Text.Json.Serialization.JsonIgnore] public int PresenceFails { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public string Csrf { get; set; }             // token CSRF do zapytan o obecnosc (o polowe mniej zapytan)
    }

    public class AppSettings
    {
        public long DefaultPlaceId { get; set; }
        public string ServerJobId { get; set; }
        public bool UniqueServerPerAccount { get; set; } // kazde konto na innym publicznym serwerze (pula z API Robloxa)
        public bool AutoTrim { get; set; }
        public int TrimIntervalMs { get; set; }
        public string Resolution { get; set; }
        public bool OptimizeCpu { get; set; }
        public bool OptimizeGraphics { get; set; }
        public int MaxFps { get; set; }
        public bool CaptureKeys { get; set; }
        public bool PotatoGraphics { get; set; }
        public bool LowRes { get; set; }
        public bool MuteSound { get; set; }
        public string DiscordWebhook { get; set; }

        // === NOWE: limity CPU i przycinanie RAM tylko w tle ===
        public bool TrimOnlyBackground { get; set; }
        public int BackgroundCpuCapPercent { get; set; }
        public int ActiveCpuCapPercent { get; set; }
        public int BackgroundCores { get; set; }
        public bool EcoQosBackground { get; set; }

        // === NOWE: potato zgodne ze skryptami executora, usuwanie tekstur ===
        public int PotatoFps { get; set; }               // FPS klientow w potato (flaga + GlobalBasicSettings)
        public bool PotatoScriptSafe { get; set; }       // true = potato bez Idle/EcoQoS i bez blokad assetow (skrypty maja chodzic)
        public bool RemoveTextures { get; set; }         // skrypt autoexec kasuje Decal/Texture (meshe zostaja)
        public string AutoExecDir { get; set; }          // foldery autoexec executora (oddzielone ;)

        public AppSettings()
        {
            DefaultPlaceId = 4483381587;
            ServerJobId = "";
            AutoTrim = false;
            TrimIntervalMs = 30000;
            Resolution = "1024x768";
            OptimizeCpu = false;
            OptimizeGraphics = false;
            MaxFps = 60;
            CaptureKeys = true;
            PotatoGraphics = false;
            LowRes = true;
            MuteSound = true;
            DiscordWebhook = "";

            TrimOnlyBackground = true;
            BackgroundCpuCapPercent = 0;
            ActiveCpuCapPercent = 0;
            BackgroundCores = 0;
            EcoQosBackground = false;
            PotatoFps = 10;
            PotatoScriptSafe = true;
            RemoveTextures = false;
            AutoExecDir = "";
        }
    }

    public class UserInfo
    {
        public string Username { get; set; }
        public string UserId { get; set; }
    }

    // Tab in the strip above the content (icon + text, white 2 px line on the active one).
    class TabBtn : Control
    {
        public string Icon = "";
        public string Caption = "";
        public string Badge = "";
        public bool Active;
        bool hover;

        public TabBtn(string icon, string caption)
        {
            Icon = icon;
            Caption = caption;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
            Size = new Size(130, 45);
        }

        public int PreferredWidth()
        {
            int w = 14 + 16 + 8 + Ui.TextW(Caption, Fonts.Body) + 22;
            if (Badge.Length > 0) w += 8 + Ui.TextW(Badge, Fonts.Small);
            return Math.Max(112, w);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Active ? Theme.EditorBg : Theme.TitleBg);
            if (Active)
            {
                using (SolidBrush wb = new SolidBrush(Theme.White)) g.FillRectangle(wb, 0, 0, Width, 2);
            }
            else
            {
                using (Pen bp = new Pen(Theme.Line)) g.DrawLine(bp, 0, Height - 1, Width, Height - 1);
            }
            using (Pen rp = new Pen(Theme.Line)) g.DrawLine(rp, Width - 1, 0, Width - 1, Height);
            Color tc = (Active || hover) ? Theme.Text : Theme.Muted;
            float cy = (Height - 1) / 2f + 1f;
            Icons.Draw(g, Icon, 14f + 8f, cy, 16f, tc);
            int tx = 14 + 16 + 8;
            int tw = Ui.TextW(Caption, Fonts.Body);
            TextRenderer.DrawText(g, Caption, Fonts.Body, new Rectangle(tx, 1, tw + 4, Height - 1), tc, Ui.LeftFlags);
            if (Badge.Length > 0)
                TextRenderer.DrawText(g, Badge, Fonts.Small, new Rectangle(tx + tw + 8, 1, Ui.TextW(Badge, Fonts.Small) + 4, Height - 1), Theme.Faint, Ui.LeftFlags);
        }
    }

    class NavItem
    {
        public string Icon, Text;
        public bool Visible = true;
        public NavItem(string icon, string text) { Icon = icon; Text = text; }
    }

    // Left navigation of the settings page.
    class NavList : Control
    {
        public List<NavItem> Items = new List<NavItem>();
        public int SelectedIndex;
        public event EventHandler SelectionChanged;
        int hoverIdx = -1;

        public NavList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
        }

        int IndexAt(int y)
        {
            int ord = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                if (!Items[i].Visible) continue;
                int top = 2 + ord * 34;
                if (y >= top && y < top + 30) return i;
                ord++;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Y);
            if (i != hoverIdx)
            {
                hoverIdx = i;
                Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIdx = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = IndexAt(e.Y);
            if (i >= 0 && i != SelectedIndex)
            {
                SelectedIndex = i;
                Invalidate();
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            int ord = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                NavItem it = Items[i];
                if (!it.Visible) continue;
                Rectangle r = new Rectangle(0, 2 + ord * 34, Width, 30);
                bool sel = i == SelectedIndex;
                if (sel) Ui.FillRR(g, Theme.Sel, r, 8f);
                else if (i == hoverIdx) Ui.FillRR(g, Theme.Over(Theme.SideBg, 15), r, 8f);
                Color tc = sel ? Theme.Text : Theme.Muted;
                Icons.Draw(g, it.Icon, r.X + 17f, r.Y + 15f, 16f, tc);
                TextRenderer.DrawText(g, it.Text, Fonts.Body, new Rectangle(r.X + 34, r.Y, Math.Max(10, r.Width - 40), r.Height), tc, Ui.LeftFlags);
                ord++;
            }
        }
    }

    // "- 15 +" number box (type a number or use the buttons).
    class Stepper : Control
    {
        public TextBox Tb;
        public int Min, Max, Step;
        int val;
        int hoverPart;
        public event EventHandler ValueChanged;

        public Stepper(int min, int max, int step)
        {
            Min = min;
            Max = max;
            Step = step;
            val = min;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(114, 32);
            Tb = new TextBox();
            Tb.BorderStyle = BorderStyle.None;
            Tb.BackColor = Theme.InputBg;
            Tb.ForeColor = Theme.Text;
            Tb.Font = Fonts.Body;
            Tb.TextAlign = HorizontalAlignment.Center;
            Tb.Text = min.ToString();
            Tb.Leave += delegate { Commit(); };
            Tb.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    Commit();
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(Tb);
            Place();
        }

        void Place()
        {
            if (Tb == null) return; // Size is set in the constructor before the text box exists
            Tb.SetBounds(34, Math.Max(0, (Height - Tb.Height) / 2), Math.Max(10, Width - 68), Tb.Height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Place();
        }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(Min, Math.Min(Max, value));
                bool changed = v != val;
                val = v;
                Tb.Text = v.ToString();
                Invalidate();
                if (changed && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        void Commit()
        {
            int v;
            if (int.TryParse(Tb.Text.Trim(), out v)) Value = v;
            else Tb.Text = val.ToString();
        }

        int PartAt(int x)
        {
            if (x < 34) return 1;
            if (x >= Width - 34) return 2;
            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int p = PartAt(e.X);
            if (p != hoverPart)
            {
                hoverPart = p;
                Cursor = p == 0 ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverPart = 0;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int p = PartAt(e.X);
            if (p == 1) Value = val - Step;
            else if (p == 2) Value = val + Step;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF rf = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, Theme.InputBg, rf, 8f);
            Ui.StrokeRR(g, Theme.InputLine, rf, 8f);
            Color c1 = val <= Min ? Theme.Faint : (hoverPart == 1 ? Theme.Text : Theme.Muted);
            Color c2 = val >= Max ? Theme.Faint : (hoverPart == 2 ? Theme.Text : Theme.Muted);
            Icons.Draw(g, "minus", 17f, Height / 2f, 16f, c1);
            Icons.Draw(g, "plus", Width - 17f, Height / 2f, 16f, c2);
        }
    }

    // Strona "Konta": kafelki kont (kropka statusu, nick, ID, ustawienia, uruchom / pokaz, zamknij sesje).
    class AccountGrid : Control
    {
        public List<Account> Items = new List<Account>();
        public Func<Account, bool> IsRunning = delegate { return false; };
        public event Action<Account> LaunchClicked;
        public event Action<Account> SettingsClicked;
        public event Action<Account> KillClicked;

        const int TileW = 224, TileH = 128, Gap = 12, PadX = 24, PadY = 8, SepY = 78;
        int scroll;
        int hoverIdx = -1;
        int hoverPart; // 0 = kafelek, 1 = ustawienia, 2 = zamknij sesje, 3 = uruchom / pokaz

        public AccountGrid()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = false;
        }

        int Cols() { return Math.Max(1, (Width - 2 * PadX + Gap) / (TileW + Gap)); }

        Rectangle Slot(int i)
        {
            int cols = Cols();
            return new Rectangle(PadX + (i % cols) * (TileW + Gap), PadY + (i / cols) * (TileH + Gap) - scroll, TileW, TileH);
        }

        int ContentHeight()
        {
            int cols = Cols();
            int rows = (Items.Count + cols - 1) / cols;
            return PadY * 2 + rows * TileH + Math.Max(0, rows - 1) * Gap;
        }

        void ClampScroll()
        {
            int max = Math.Max(0, ContentHeight() - Height);
            if (scroll > max) scroll = max;
            if (scroll < 0) scroll = 0;
        }

        static Rectangle KillRect(Rectangle r) { return new Rectangle(r.Right - 10 - 24, r.Y + 8, 24, 24); }
        static Rectangle SettingsRect(Rectangle r) { return new Rectangle(r.X + 8, r.Y + SepY + 9, 112, 32); }
        static Rectangle LaunchRect(Rectangle r) { return new Rectangle(r.Right - 14 - 86, r.Y + SepY + 11, 86, 28); }

        bool CanKill(Account a)
        {
            return a.RobloxPid > 0 || IsRunning(a);
        }

        int TileAt(Point p)
        {
            for (int i = 0; i < Items.Count; i++)
                if (Slot(i).Contains(p)) return i;
            return -1;
        }

        int PartAt(int idx, Point p)
        {
            Rectangle r = Slot(idx);
            if (CanKill(Items[idx]) && KillRect(r).Contains(p)) return 2;
            if (SettingsRect(r).Contains(p)) return 1;
            if (LaunchRect(r).Contains(p)) return 3;
            return 0;
        }

        static string FormatBytes(long bytes)
        {
            double mb = bytes / (1024d * 1024d);
            return mb >= 1024d ? (mb / 1024d).ToString("0.0") + " GB" : mb.ToString("0") + " MB";
        }

        static string UsageText(Account a, bool running)
        {
            if (!running) return "proces nieaktywny";
            string cpu = a.CpuPercent >= 0 ? a.CpuPercent.ToString("0.0") + "%" : "\u2013";
            string ram = a.RamBytes >= 0 ? FormatBytes(a.RamBytes) : "\u2013";
            return "CPU " + cpu + "  \u00B7  RAM " + ram;
        }

        void PaintTile(Graphics g, Account a, Rectangle r, bool hover, int part)
        {
            RectangleF rf = new RectangleF(r.X, r.Y, r.Width, r.Height);
            Ui.FillRR(g, Theme.Card, rf, 10f);
            Ui.StrokeRR(g, hover ? Color.FromArgb(70, 70, 76) : Theme.CardLine, rf, 10f);

            bool running = IsRunning(a);
            bool canKill = CanKill(a);
            // zielona = w grze, zolta = okno jest, ale konto startuje / czeka na weryfikacje, czerwona = zamkniete
            Color dotColor = a.State == AccState.Online ? Theme.Ok : (a.State == AccState.Offline ? (running ? Theme.Warn : Theme.Danger) : Theme.Warn);
            using (SolidBrush db = new SolidBrush(dotColor))
                g.FillEllipse(db, r.X + 16f, r.Y + 20f, 8f, 8f);

            int rightX = r.Right - 14;
            if (canKill) rightX -= 24;
            string rt = a.State == AccState.Online ? "Uruchomione"
                      : a.State == AccState.Starting ? "Uruchamianie"
                      : a.State == AccState.Waiting ? (running ? "Weryfikacja" : "Captcha!")
                      : (running ? "Uruchamianie" : "Zamknięte");
            int rw = Ui.TextW(rt, Fonts.Small);
            TextRenderer.DrawText(g, rt, Fonts.Small, new Rectangle(rightX - rw, r.Y + 12, rw + 4, 24), a.State == AccState.Waiting ? Theme.Warn : Theme.Faint, Ui.LeftFlags);
            string name = string.IsNullOrEmpty(a.Username) ? "Nieznane" : a.Username;
            TextRenderer.DrawText(g, name, Fonts.BodySemi, new Rectangle(r.X + 32, r.Y + 12, Math.Max(10, rightX - rw - 8 - (r.X + 32)), 24), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, UsageText(a, running), Fonts.Small, new Rectangle(r.X + 32, r.Y + 34, r.Width - 32 - 14, 20), running ? Theme.Muted : Theme.Faint, Ui.LeftFlags);
            TextRenderer.DrawText(g, "ID: " + (a.UserId ?? "?"), Fonts.Small, new Rectangle(r.X + 32, r.Y + 55, r.Width - 32 - 14, 20), Theme.Faint, Ui.LeftFlags);

            if (canKill)
            {
                Rectangle kr = KillRect(r);
                bool kh = hover && part == 2;
                if (kh) Ui.FillRR(g, Color.FromArgb(62, 62, 68), new RectangleF(kr.X, kr.Y, kr.Width, kr.Height), 6f);
                Icons.Draw(g, "x", kr.X + 12f, kr.Y + 12f, 14f, kh ? Theme.Danger : Theme.Muted);
            }

            using (Pen lp = new Pen(Theme.CardLine)) g.DrawLine(lp, r.X + 1, r.Y + SepY, r.Right - 2, r.Y + SepY);

            Rectangle sr = SettingsRect(r);
            bool sh = hover && part == 1;
            if (sh) Ui.FillRR(g, Color.FromArgb(46, 46, 52), new RectangleF(sr.X, sr.Y, sr.Width, sr.Height), 8f);
            Icons.Draw(g, "gear", sr.X + 18f, sr.Y + 16f, 16f, sh ? Theme.Text : Theme.Muted);
            TextRenderer.DrawText(g, "Ustawienia", Fonts.Body, new Rectangle(sr.X + 34, sr.Y, sr.Width - 34, sr.Height), sh ? Theme.Text : Theme.Muted, Ui.LeftFlags);

            Rectangle lr = LaunchRect(r);
            bool lh = hover && part == 3;
            RectangleF lrf = new RectangleF(lr.X, lr.Y, lr.Width, lr.Height);
            if (running)
            {
                Ui.FillRR(g, lh ? Theme.Over(Theme.Elevated, 17) : Theme.Elevated, lrf, 9f);
                Ui.StrokeRR(g, Theme.BtnLine, lrf, 9f);
                TextRenderer.DrawText(g, "Pokaż", Fonts.Body, lr, Theme.Text, Ui.CenterFlags);
            }
            else
            {
                Ui.FillRR(g, lh ? Theme.Text : Theme.White, lrf, 9f);
                TextRenderer.DrawText(g, "Uruchom", Fonts.Body, lr, Theme.OnAccent, Ui.CenterFlags);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            ClampScroll();
            int n = Items.Count;
            if (n == 0)
            {
                TextRenderer.DrawText(g, "Brak kont", Fonts.Body, new Rectangle(0, Height / 2 - 24, Width, 24), Theme.Muted, Ui.CenterFlags);
                TextRenderer.DrawText(g, "Kliknij „dodaj konto”, żeby dodać pierwsze konto Roblox.", Fonts.Small, new Rectangle(0, Height / 2, Width, 22), Theme.Faint, Ui.CenterFlags);
                return;
            }

            for (int i = 0; i < n; i++)
            {
                Rectangle r = Slot(i);
                if (r.Bottom < 0 || r.Y > Height) continue;
                PaintTile(g, Items[i], r, i == hoverIdx, hoverPart);
            }

            int total = ContentHeight();
            if (total > Height)
            {
                int th = Math.Max(24, (int)((long)Height * Height / total));
                int ty = (int)((Height - th) * (scroll / (float)Math.Max(1, total - Height)));
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(58, 58, 64))) g.FillRectangle(sb, Width - 6, ty, 3, th);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Form f = FindForm();
            if (!Focused && f != null && f == Form.ActiveForm) Focus(); // zeby dzialalo kolko myszy
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = TileAt(e.Location);
            int part = idx >= 0 ? PartAt(idx, e.Location) : 0;
            if (idx != hoverIdx || part != hoverPart)
            {
                hoverIdx = idx;
                hoverPart = part;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIdx = -1;
            hoverPart = 0;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = TileAt(e.Location);
            if (idx < 0) return;
            Account a = Items[idx];
            int part = PartAt(idx, e.Location);
            if (part == 2) { if (KillClicked != null) KillClicked(a); }
            else if (part == 1) { if (SettingsClicked != null) SettingsClicked(a); }
            else { if (LaunchClicked != null) LaunchClicked(a); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            scroll -= (e.Delta / 120) * 60;
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }
    }

    // Przewija strone ustawien kolkiem myszy, nawet gdy fokus siedzi w polu tekstowym.
    class WheelRouter : IMessageFilter
    {
        readonly Func<Panel> target;
        public WheelRouter(Func<Panel> t) { target = t; }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x020A) return false; // WM_MOUSEWHEEL
            Panel p = target();
            if (p == null || !p.Visible) return false;
            Point pt = p.PointToClient(Cursor.Position);
            if (!p.ClientRectangle.Contains(pt)) return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            int y = -p.AutoScrollPosition.Y - (delta / 120) * 60;
            p.AutoScrollPosition = new Point(0, Math.Max(0, y));
            return true;
        }
    }

    // ========== Okno dodawania konta ==========
    internal class AddAccountForm : StyledDialog
    {
        public string CookieValue { get; private set; }
        private TextBox _txtCookie;

        public AddAccountForm() : base(480, 264, "Dodaj konto")
        {
            var ibCookie = new InputBox("", true);
            ibCookie.SetBounds(24, 84, 432, 100);
            ibCookie.Tb.Font = new Font("Consolas", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            ibCookie.Tb.ScrollBars = ScrollBars.Vertical;
            _txtCookie = ibCookie.Tb;

            int by = 264 - 24 - 32;
            var btnOk = new Btn("", "Dodaj", 0);
            btnOk.Location = new Point(480 - 24 - btnOk.Width, by);
            btnOk.Click += (s, e) => { string c = _txtCookie.Text.Trim(); if (string.IsNullOrEmpty(c)) return; CookieValue = c; this.DialogResult = DialogResult.OK; this.Close(); };

            var btnCancel = new Btn("", "Anuluj", 1);
            btnCancel.Location = new Point(btnOk.Left - 8 - btnCancel.Width, by);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            this.Controls.Add(ibCookie); this.Controls.Add(btnCancel); this.Controls.Add(btnOk);
        }

        protected override void PaintBody(Graphics g)
        {
            TextRenderer.DrawText(g, "Wklej cookie (.ROBLOSECURITY):", Fonts.Small, new Rectangle(24, 62, 432, 18), Theme.Muted, Ui.LeftFlags);
        }
    }

    // ========== Ustawienia pojedynczego konta ==========
    internal class AccountSettingsDialog : StyledDialog
    {
        private readonly TextBox _txtServerJobId;
        private readonly TextBox _txtCookie;
        private readonly string _accountName;
        public string ServerJobId { get; private set; }
        public string NewCookie { get; private set; }
        public bool RejoinRequested { get; private set; }
        public bool DeleteRequested { get; private set; }

        public AccountSettingsDialog(Account account) : base(480, 300, "Ustawienia konta")
        {
            _accountName = account.Username ?? "Konto";

            var ibJob = new InputBox("", false);
            ibJob.SetBounds(24, 112, 432, 34);
            ibJob.Cue = "puste = domyślny serwer";
            _txtServerJobId = ibJob.Tb;

            var ibCookie = new InputBox("", false);
            ibCookie.SetBounds(24, 184, 432, 34);
            ibCookie.Cue = "wklej nowe .ROBLOSECURITY";
            _txtCookie = ibCookie.Tb;

            int by = 300 - 24 - 32;

            var btnDelete = new Btn("", "Usuń konto", 1);
            btnDelete.Armed = true;
            btnDelete.Location = new Point(24, by);
            btnDelete.Click += (s, e) =>
            {
                int confirm = AppDialog.Ask(this, "Usuń konto", "Usunąć konto " + (account.Username ?? "") + " z panelu?", "Nie", "Tak");
                if (confirm == 1) { DeleteRequested = true; DialogResult = DialogResult.Abort; Close(); }
            };

            var btnSave = new Btn("", "Zapisz", 0);
            btnSave.Location = new Point(480 - 24 - btnSave.Width, by);
            btnSave.Click += (s, e) => { ServerJobId = _txtServerJobId.Text.Trim(); NewCookie = _txtCookie.Text.Trim(); DialogResult = DialogResult.OK; Close(); };

            var btnRejoin = new Btn("", "Rejoin", 1);
            btnRejoin.Location = new Point(btnSave.Left - 8 - btnRejoin.Width, by);
            btnRejoin.Click += (s, e) => { ServerJobId = _txtServerJobId.Text.Trim(); NewCookie = _txtCookie.Text.Trim(); RejoinRequested = true; DialogResult = DialogResult.Yes; Close(); };

            var btnCancel = new Btn("", "Anuluj", 1);
            btnCancel.Location = new Point(btnRejoin.Left - 8 - btnCancel.Width, by);
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(ibJob); Controls.Add(ibCookie);
            Controls.Add(btnDelete); Controls.Add(btnCancel); Controls.Add(btnRejoin); Controls.Add(btnSave);
        }

        protected override void PaintBody(Graphics g)
        {
            TextRenderer.DrawText(g, _accountName, Fonts.Body, new Rectangle(24, 54, 432, 22), Theme.Muted, Ui.LeftFlags);
            TextRenderer.DrawText(g, "Server JobId dla tego konta (puste = domyślny)", Fonts.Small, new Rectangle(24, 92, 432, 18), Theme.Muted, Ui.LeftFlags);
            TextRenderer.DrawText(g, "Nowe cookie (puste = bez zmian)", Fonts.Small, new Rectangle(24, 164, 432, 18), Theme.Muted, Ui.LeftFlags);
        }
    }

    // ========== Główne okno ==========
    // ====================================================================== tryb potato: grafika + malutki menedzer + toast
    // Bez zakladek, ustawien, embeda gry: lista kont (start/stop), statystyki na zywo, join all, stop all, powrot do normalnego trybu.
    // Nie zna MainForm - dostaje tylko delegaty.

    static class PotatoArt
    {
        public static readonly Color Accent = Color.FromArgb(240, 170, 60);
        public static readonly Color SpudLight = Color.FromArgb(222, 178, 116);
        public static readonly Color SpudDark = Color.FromArgb(150, 104, 58);
        public static readonly Color SpudLine = Color.FromArgb(104, 70, 38);

        // wektorowy ziemniak z oczkami i usmiechem; wobble = kat przechylu w stopniach
        public static void DrawPotato(Graphics g, float cx, float cy, float size, float wobble)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(cx, cy);
            g.RotateTransform(wobble);
            float w = size, h = size * 0.78f;
            RectangleF r = new RectangleF(-w / 2f, -h / 2f, w, h);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(r);
                using (LinearGradientBrush br = new LinearGradientBrush(r, SpudLight, SpudDark, 55f)) g.FillPath(br, p);
                using (Pen pen = new Pen(SpudLine, Math.Max(1f, size / 16f))) g.DrawPath(pen, p);
            }
            using (SolidBrush b = new SolidBrush(SpudLine))
            {
                float e = Math.Max(1.6f, size * 0.07f);
                g.FillEllipse(b, -w * 0.20f - e / 2f, -h * 0.12f - e / 2f, e, e);
                g.FillEllipse(b, w * 0.14f - e / 2f, -h * 0.12f - e / 2f, e, e);
                g.FillEllipse(b, w * 0.30f, h * 0.10f, e * 0.8f, e * 0.8f);   // brodawka
                g.FillEllipse(b, -w * 0.34f, h * 0.12f, e * 0.8f, e * 0.8f);  // brodawka
            }
            using (Pen sm = new Pen(SpudLine, Math.Max(1f, size / 20f)))
            {
                sm.StartCap = LineCap.Round; sm.EndCap = LineCap.Round;
                g.DrawArc(sm, -w * 0.15f, -h * 0.02f, w * 0.30f, h * 0.30f, 20, 140);
            }
            g.Restore(st);
        }
    }

    // naglowek mini-menedzera: ziemniak, tytul, nazwa uzytkownika, uptime potato, plakietka "1 FPS", X
    internal class PotatoHeader : Control
    {
        public string User = "";
        public DateTime Started = DateTime.Now;
        public Func<double> Phase = () => 0.0;
        public Action DragRequested, CloseRequested;
        private bool _hoverX;

        public PotatoHeader()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.TitleBg;
        }

        private Rectangle XRect { get { return new Rectangle(Width - 40, 0, 40, Height); } }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = XRect.Contains(e.Location);
            if (h != _hoverX) { _hoverX = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverX) { _hoverX = false; Cursor = Cursors.Default; Invalidate(); }
            base.OnMouseLeave(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (XRect.Contains(e.Location)) { if (CloseRequested != null) CloseRequested(); }
                else if (DragRequested != null) DragRequested();
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.TitleBg);

            // gradientowy pasek akcentu na dole
            Rectangle bar = new Rectangle(0, Height - 2, Math.Max(2, Width), 2);
            using (LinearGradientBrush br = new LinearGradientBrush(bar, PotatoArt.Accent, Theme.TitleBg, 0f)) g.FillRectangle(br, bar);

            double ph = Phase();
            PotatoArt.DrawPotato(g, 26f, (Height - 2) / 2f, 26f, (float)(Math.Sin(ph * 2.2) * 9.0));

            TimeSpan t = DateTime.Now - Started;
            string sub = "użytkownik: " + User + "  \u00B7  " + string.Format("{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
            int pillW = 54;
            int textRight = Width - 40 - pillW - 12;
            TextRenderer.DrawText(g, "POTATO MODE", Fonts.SmallSemi, new Rectangle(48, 6, Math.Max(10, textRight - 48), 18), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, sub, Fonts.Small, new Rectangle(48, 25, Math.Max(10, textRight - 48), 16), Theme.Faint, Ui.LeftFlags);

            RectangleF pill = new RectangleF(Width - 40 - pillW - 6, (Height - 2 - 22) / 2f, pillW, 22);
            Ui.FillRR(g, Color.FromArgb(40, PotatoArt.Accent), pill, 11f);
            Ui.StrokeRR(g, Color.FromArgb(130, PotatoArt.Accent), pill, 11f);
            TextRenderer.DrawText(g, PotatoMiniForm.FpsLabel + " FPS", Fonts.Caps, Rectangle.Round(pill), PotatoArt.Accent, Ui.CenterFlags);

            Color xc = _hoverX ? Theme.Danger : Theme.Muted;
            using (Pen pen = new Pen(xc, 1.6f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                float cx = Width - 20f, cy = (Height - 2) / 2f;
                g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(pen, cx - 5, cy + 5, cx + 5, cy - 5);
            }
        }
    }

    // jeden wiersz konta: karta z pulsujacym kolkiem, nazwa, podpis (RAM) i przycisk start/stop
    internal class PotatoRow : Control
    {
        public Account Acc;
        public string Title = "";
        public string Sub = "";
        public bool Running;
        public Func<double> Phase = () => 0.0;

        public PotatoRow()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.AppBg;
        }

        // odswiezamy tylko kolko (przycisk po prawej zostaje w spokoju - zero migotania)
        public void PulseInvalidate() { Invalidate(new Rectangle(0, 0, 36, Height)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.AppBg);
            RectangleF r = new RectangleF(0f, 0f, Width, Height);
            Ui.FillRR(g, Theme.Card, r, 9f);
            Ui.StrokeRR(g, Theme.CardLine, r, 9f);

            float cx = 18f, cy = Height / 2f;
            if (Running)
            {
                // zielona = w grze, zolta = okno jest, ale konto startuje / czeka na weryfikacje
                Color dc = (Acc != null && (Acc.State == AccState.Starting || Acc.State == AccState.Waiting)) ? Theme.Warn : Theme.Ok;
                float p = (float)(0.5 + 0.5 * Math.Sin(Phase() * 3.2));
                float rad = 4f + 4f * p;
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(80 * (1f - p)) + 15, dc)))
                    g.FillEllipse(b, cx - rad, cy - rad, rad * 2f, rad * 2f);
                using (SolidBrush b = new SolidBrush(dc)) g.FillEllipse(b, cx - 4f, cy - 4f, 8f, 8f);
            }
            else
            {
                Color off = (Acc != null && Acc.State == AccState.Waiting) ? Theme.Warn : Theme.Danger;   // zolta takze, gdy Roblox wymaga captchy przed startem
                using (SolidBrush b = new SolidBrush(off)) g.FillEllipse(b, cx - 4f, cy - 4f, 8f, 8f);
            }
            int tw = Math.Max(10, Width - 34 - 76);
            TextRenderer.DrawText(g, Title, Fonts.SmallSemi, new Rectangle(34, 4, tw, 17), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, Sub, Fonts.Small, new Rectangle(34, 21, tw, 16), Theme.Faint, Ui.LeftFlags);
        }
    }

    // pasek statystyk: ile gier, RAM, CPU + mini wykres CPU
    internal class PotatoStats : Control
    {
        private int _running, _total;
        private long _ram;
        private float _cpu;
        private readonly List<float> _hist = new List<float>();

        public PotatoStats()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.StatusBg;
        }

        public void SetValues(int running, int total, long ram, float cpu)
        {
            _running = running; _total = total; _ram = ram; _cpu = cpu;
            _hist.Add(cpu);
            if (_hist.Count > 40) _hist.RemoveAt(0);
            Invalidate();
        }

        private static readonly TextFormatFlags Plain = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        private int Seg(Graphics g, int x, string t, Font f, Color c)
        {
            int w = Ui.TextW(t, f);
            TextRenderer.DrawText(g, t, f, new Rectangle(x, 0, w + 10, Height), c, Plain);
            return x + w + 4;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.StatusBg);
            using (Pen line = new Pen(Theme.Line)) g.DrawLine(line, 0, 0, Width, 0);

            int x = 12;
            x = Seg(g, x, "gry", Fonts.Small, Theme.Faint);
            x = Seg(g, x, _running + "/" + _total, Fonts.SmallSemi, _running > 0 ? Theme.Ok : Theme.Text) + 8;
            x = Seg(g, x, "RAM", Fonts.Small, Theme.Faint);
            x = Seg(g, x, PotatoMiniForm.FormatRam(_ram), Fonts.SmallSemi, Theme.Text) + 8;
            x = Seg(g, x, "CPU", Fonts.Small, Theme.Faint);
            Seg(g, x, _cpu.ToString("0") + "%", Fonts.SmallSemi, Theme.Text);

            // sparkline CPU
            int sw = 64, sx = Width - 12 - sw, sy = 7, sh = Height - 14;
            if (_hist.Count >= 2 && sh > 4)
            {
                float max = 10f;
                foreach (float v in _hist) if (v > max) max = v;
                PointF[] pts = new PointF[_hist.Count];
                for (int i = 0; i < pts.Length; i++)
                    pts[i] = new PointF(sx + sw * i / (float)(_hist.Count - 1), sy + sh - sh * Math.Min(1f, _hist[i] / max));
                using (Pen pen = new Pen(PotatoArt.Accent, 1.5f)) { pen.LineJoin = LineJoin.Round; g.DrawLines(pen, pts); }
            }
        }
    }

    internal class PotatoMiniForm : Form
    {
        private const int W = 320, HeaderH = 46, RowH = 44, StatsH = 28, FooterH = 76, MaxRows = 5;
        private readonly Func<List<Account>> _getAccounts;
        private readonly Func<Account, bool> _isRunning;
        private readonly Action<Account> _toggle;
        private readonly Action _joinAll, _stopAll, _leave;
        private readonly PotatoHeader _head;
        private readonly Panel _list;
        private readonly PotatoStats _stats;
        private readonly Label _status;
        private readonly System.Windows.Forms.Timer _anim, _statTimer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<PotatoRow> _rows = new List<PotatoRow>();
        private readonly Dictionary<int, TimeSpan> _cpuPrev = new Dictionary<int, TimeSpan>();
        private readonly Dictionary<int, long> _ramByPid = new Dictionary<int, long>();
        private DateTime _cpuPrevT = DateTime.MinValue;
        private string _sig;
        private bool _placed;

        public PotatoMiniForm(Func<List<Account>> getAccounts, Func<Account, bool> isRunning, Action<Account> toggle,
            Action joinAll, Action stopAll, Action leave)
        {
            _getAccounts = getAccounts; _isRunning = isRunning; _toggle = toggle;
            _joinAll = joinAll; _stopAll = stopAll; _leave = leave;

            Text = "chateau panel - potato";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            BackColor = Theme.CardLine;          // 1 px ramki dzieki Padding
            Padding = new Padding(1);
            Font = Fonts.Small;
            ForeColor = Theme.Text;
            Opacity = 0.0;                       // wejscie: fade-in
            try { Icon = new Icon("logoapp.ico"); } catch { }

            Func<double> phase = () => _clock.Elapsed.TotalSeconds;

            _head = new PotatoHeader { Dock = DockStyle.Top, Height = HeaderH, User = Environment.UserName, Phase = phase };
            _head.DragRequested = () => Win.DragWindow(this);
            _head.CloseRequested = () => Close();

            _list = new Panel { Dock = DockStyle.Fill, BackColor = Theme.AppBg, AutoScroll = true };
            _stats = new PotatoStats { Dock = DockStyle.Bottom, Height = StatsH };

            Panel foot = new Panel { Dock = DockStyle.Bottom, Height = FooterH, BackColor = Theme.StatusBg };
            _status = new Label
            {
                Text = "Gotowy", ForeColor = Theme.Muted, Font = Fonts.Small, AutoSize = false, AutoEllipsis = true,
                Location = new Point(12, 6), Size = new Size(W - 26, 22), TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            Btn bJoin = MakeBtn("join all", 0); bJoin.Click += (s, e) => _joinAll();
            Btn bStop = MakeBtn("stop all", 1); bStop.Click += (s, e) => _stopAll();
            Btn bLeave = MakeBtn("normalny", 1); bLeave.Click += (s, e) => _leave();
            int by = 36;
            bJoin.Location = new Point(12, by);
            bStop.Location = new Point(bJoin.Right + 6, by);
            bLeave.Location = new Point(W - 2 - 12 - bLeave.Width, by);
            foot.Controls.Add(_status); foot.Controls.Add(bJoin); foot.Controls.Add(bStop); foot.Controls.Add(bLeave);

            // kolejnosc: Fill pierwszy, potem dolne (ostatnio dodane = najblizej krawedzi), na koncu gorny
            Controls.Add(_list); Controls.Add(_stats); Controls.Add(foot); Controls.Add(_head);

            Tick();
            SampleStats();

            _anim = new System.Windows.Forms.Timer { Interval = 66 };
            _anim.Tick += (s, e) =>
            {
                if (Opacity < 1.0) Opacity = Math.Min(1.0, _clock.ElapsedMilliseconds / 260.0);
                else if (_anim.Interval < 150) _anim.Interval = 150;   // po fade-in animacja w ~7 klatkach/s zamiast 15
                if (WindowState == FormWindowState.Minimized) return;  // zminimalizowany = nic nie rysujemy
                _head.Invalidate();
                foreach (PotatoRow r in _rows) if (r.Running) r.PulseInvalidate();
            };
            _anim.Start();

            _statTimer = new System.Windows.Forms.Timer { Interval = 3000 };
            _statTimer.Tick += (s, e) => { if (WindowState == FormWindowState.Minimized) return; Tick(); SampleStats(); };
            _statTimer.Start();

            FormClosed += (s, e) => { _anim.Stop(); _anim.Dispose(); _statTimer.Stop(); _statTimer.Dispose(); };
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            try
            {
                using (GraphicsPath p = Ui.RR(new RectangleF(0f, 0f, Width, Height), 12f))
                {
                    Region old = Region;
                    Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            }
            catch { }
        }

        internal static string FormatRam(long bytes)
        {
            double mb = bytes / 1048576.0;
            if (mb >= 1024.0) return (mb / 1024.0).ToString("0.0") + " GB";
            return ((long)mb) + " MB";
        }

        private Btn MakeBtn(string caption, int kind)
        {
            Btn b = new Btn("", caption, kind);
            b.BackColor = Theme.StatusBg;
            b.Size = new Size(b.PreferredWidth(), 30);
            return b;
        }

        public void SetStatus(string msg)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(SetStatus), msg); } catch { } return; }
            _status.Text = msg;
        }

        // lista odbudowywana tylko gdy zmienia sie nazwy kont / stan uruchomienia
        internal static string FpsLabel = "10";   // ustawiane z MainForm (SyncPotatoUi), zeby napisy zgadzaly sie z ustawieniem FPS potato

        private void Tick()
        {
            List<Account> accs = _getAccounts() ?? new List<Account>();
            string sig = string.Join("|", accs.Select(a => (a.Username ?? "") + ":" + (_isRunning(a) ? "1" : "0") + ":" + (int)a.State));
            if (sig == _sig && _placed) return;
            _sig = sig;
            Rebuild(accs);
            UpdateSubs();
        }

        // pomiar RAM / CPU wszystkich procesow Robloxa (tanio, raz na ~3 s)
        private void SampleStats()
        {
            long ram = 0; int count = 0; double cpuMs = 0;
            DateTime now = DateTime.UtcNow;
            Dictionary<int, TimeSpan> seen = new Dictionary<int, TimeSpan>();
            _ramByPid.Clear();
            Process[] ps;
            try { ps = Process.GetProcessesByName("RobloxPlayerBeta"); } catch { return; }
            foreach (Process p in ps)
            {
                try
                {
                    count++;
                    long ws = p.WorkingSet64;
                    ram += ws; _ramByPid[p.Id] = ws;
                    TimeSpan t = p.TotalProcessorTime;
                    seen[p.Id] = t;
                    TimeSpan prev;
                    if (_cpuPrev.TryGetValue(p.Id, out prev)) cpuMs += (t - prev).TotalMilliseconds;
                }
                catch { }
                finally { p.Dispose(); }
            }
            double wall = _cpuPrevT == DateTime.MinValue ? 0.0 : (now - _cpuPrevT).TotalMilliseconds;
            float cpu = wall > 0.0 ? (float)Math.Min(100.0, cpuMs / (wall * Environment.ProcessorCount) * 100.0) : 0f;
            _cpuPrev.Clear();
            foreach (KeyValuePair<int, TimeSpan> kv in seen) _cpuPrev[kv.Key] = kv.Value;
            _cpuPrevT = now;

            List<Account> accs = _getAccounts() ?? new List<Account>();
            _stats.SetValues(count, accs.Count, ram, cpu);
            UpdateSubs();
        }

        private void UpdateSubs()
        {
            foreach (PotatoRow r in _rows)
            {
                string sub = (r.Acc != null && r.Acc.State == AccState.Waiting) ? "wymaga captcha" : "zatrzymany";
                if (r.Running)
                {
                    long ws;
                    string fps = FpsLabel + " FPS  \u00B7  ";
                    string note = r.Acc == null ? null : (r.Acc.State == AccState.Waiting ? "czeka na weryfikację" : (r.Acc.State == AccState.Starting ? "uruchamianie" : null));
                    sub = (r.Acc != null && r.Acc.RobloxPid > 0 && _ramByPid.TryGetValue(r.Acc.RobloxPid, out ws))
                        ? fps + (note ?? ("RAM " + FormatRam(ws)))
                        : fps + (note ?? "działa");
                }
                if (r.Sub != sub) { r.Sub = sub; r.Invalidate(); }
            }
        }

        private void Rebuild(List<Account> accs)
        {
            _list.SuspendLayout();
            foreach (Control c in _list.Controls.Cast<Control>().ToList()) { _list.Controls.Remove(c); c.Dispose(); }
            _rows.Clear();

            bool scroll = accs.Count > MaxRows;
            int rowW = W - 2 - (scroll ? SystemInformation.VerticalScrollBarWidth : 0);
            int y = 4;
            Func<double> phase = () => _clock.Elapsed.TotalSeconds;
            if (accs.Count == 0)
            {
                _list.Controls.Add(new Label
                {
                    Text = "brak kont - dodaj je w trybie normalnym", ForeColor = Theme.Faint, Font = Fonts.Small, AutoSize = false,
                    Location = new Point(12, 4), Size = new Size(W - 26, RowH), TextAlign = ContentAlignment.MiddleLeft
                });
            }
            foreach (Account acc in accs)
            {
                Account captured = acc;
                bool run = _isRunning(acc);
                PotatoRow row = new PotatoRow
                {
                    Acc = acc, Running = run, Phase = phase,
                    Title = string.IsNullOrEmpty(acc.Username) ? "Nieznane" : acc.Username,
                    Location = new Point(8, y), Size = new Size(rowW - 16, RowH - 4)
                };
                Btn b = new Btn("", run ? "stop" : "start", 1) { BackColor = Theme.Card };
                b.Size = new Size(58, 26);
                b.Location = new Point(row.Width - 58 - 8, (row.Height - 26) / 2);
                b.Click += (s, e) => _toggle(captured);
                row.Controls.Add(b);
                _list.Controls.Add(row);
                _rows.Add(row);
                y += RowH;
            }
            _list.ResumeLayout();
            if (scroll) { try { Win.DarkScroll(_list); } catch { } }

            int visible = Math.Max(1, Math.Min(accs.Count, MaxRows));
            int oldH = Height;
            ClientSize = new Size(W, HeaderH + visible * RowH + 8 + StatsH + FooterH + 2);
            if (!_placed)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);
                _placed = true;
            }
            else Top -= (Height - oldH); // dol okna zostaje w miejscu
        }
    }

    // wjezdzajacy toast: efekt pisania na maszynie, kiwajacy sie ziemniak, odliczanie. Klik = zamknij.
    internal class PotatoToast : Form
    {
        private const int W = 400, H = 104;
        private const double InMs = 380, HoldMs = 6600, OutMs = 520;
        private const string Line1 = "PROTOKUŁ POTATO-MODE";
        private const string Prefix = "DLA UŻYTKOWNIKA";
        private readonly string _user;
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer _t;
        private readonly int _x0, _x1;
        private double _skip;

        public static void ShowFor(string user)
        {
            PotatoToast t = new PotatoToast(user);
            t.Show();
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW (bez przycisku na pasku zadan)
                return cp;
            }
        }

        private PotatoToast(string user)
        {
            _user = user ?? "";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            Opacity = 0.0;
            ClientSize = new Size(W, H);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _x1 = wa.Right - W - 16;
            _x0 = wa.Right + 4;
            Location = new Point(_x0, wa.Top + 16);

            try
            {
                using (GraphicsPath p = Ui.RR(new RectangleF(0f, 0f, W, H), 14f))
                    Region = new Region(p);
            }
            catch { }

            MouseClick += (s, e) => { double now = Elapsed; if (now < HoldMs) _skip += HoldMs - now; };

            _t = new System.Windows.Forms.Timer { Interval = 16 };
            _t.Tick += (s, e) => Step();
            _t.Start();
            FormClosed += (s, e) => { _t.Stop(); _t.Dispose(); };
        }

        private double Elapsed { get { return _sw.ElapsedMilliseconds + _skip; } }

        private void Step()
        {
            double ms = Elapsed;
            if (ms < InMs)
            {
                double k = ms / InMs; k = 1.0 - Math.Pow(1.0 - k, 3.0); // ease-out
                Left = (int)(_x0 + (_x1 - _x0) * k);
                Opacity = Math.Min(1.0, ms / 220.0);
            }
            else if (ms < HoldMs) { Left = _x1; Opacity = 1.0; }
            else if (ms < HoldMs + OutMs)
            {
                double k = (ms - HoldMs) / OutMs;
                Opacity = 1.0 - k;
                Left = _x1 + (int)(36 * k);
            }
            else { _t.Stop(); Close(); return; }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);
            double ms = Elapsed;

            // lewy pasek akcentu
            using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, 6, H), PotatoArt.Accent, PotatoArt.SpudDark, 90f))
                g.FillRectangle(br, 0, 0, 6, H);

            // kiwajacy sie ziemniak
            PotatoArt.DrawPotato(g, 52f, H / 2f - 2f, 46f, (float)(Math.Sin(ms / 170.0) * 10.0));

            // pisanie na maszynie
            int n = Math.Max(0, (int)((ms - 260.0) / 26.0));
            int n1 = Math.Min(Line1.Length, n);
            string full2 = Prefix + " " + _user;
            int n2 = Math.Max(0, Math.Min(full2.Length, n - Line1.Length));
            int tx = 92, tw = W - tx - 14;
            TextRenderer.DrawText(g, Line1.Substring(0, n1), Fonts.Heading, new Rectangle(tx, 20, tw, 26), Theme.Text, Ui.LeftFlags);

            if (n2 > 0)
            {
                string typed = full2.Substring(0, n2);
                string pre = typed.Length <= Prefix.Length ? typed : Prefix;
                TextRenderer.DrawText(g, pre, Fonts.BodySemi, new Rectangle(tx, 54, tw, 22), Theme.Muted, Ui.LeftFlags);
                if (typed.Length > Prefix.Length + 1)
                {
                    string name = typed.Substring(Prefix.Length + 1);
                    int nx = tx + Ui.TextW(Prefix, Fonts.BodySemi) + 7;
                    TextRenderer.DrawText(g, name, Fonts.BodySemi, new Rectangle(nx, 54, Math.Max(10, W - nx - 14), 22), PotatoArt.Accent, Ui.LeftFlags);
                }
            }

            // pasek odliczania
            double frac = 1.0 - Math.Max(0.0, Math.Min(1.0, (ms - InMs) / (HoldMs - InMs)));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, PotatoArt.Accent)))
                g.FillRectangle(b, 0, H - 3, (int)(W * frac), 3);

            Ui.StrokeRR(g, Theme.BtnLine, new RectangleF(0f, 0f, W, H), 14f);
        }
    }

    // Boczne powiadomienie o captchy / weryfikacji: wjezdza z prawej strony, kilka naraz uklada sie w stos, klik = zamknij.
    internal class AlertToast : Form
    {
        private const int W = 380, H = 92, Gap = 10, MaxSlots = 5;
        private const double InMs = 300, HoldMs = 10000, OutMs = 420;
        private static readonly AlertToast[] Slots = new AlertToast[MaxSlots];
        private readonly string _title, _who, _note;
        private readonly int _slot, _x0, _x1;
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer _t;
        private double _skip;

        public static void ShowAlert(string title, string who, string note)
        {
            int slot = -1;
            for (int i = 0; i < MaxSlots; i++)
                if (Slots[i] == null || Slots[i].IsDisposed) { slot = i; break; }
            if (slot < 0)
            {
                // wszystkie miejsca zajete: najstarsze powiadomienie (slot 0) ustepuje nowemu
                try { Slots[0].Close(); } catch { }
                slot = 0;
            }
            AlertToast tt = new AlertToast(title, who, note, slot);
            Slots[slot] = tt;
            tt.Show();
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW (bez przycisku na pasku zadan)
                return cp;
            }
        }

        private AlertToast(string title, string who, string note, int slot)
        {
            _title = title ?? ""; _who = who ?? ""; _note = note ?? ""; _slot = slot;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            Opacity = 0.0;
            ClientSize = new Size(W, H);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            _x1 = wa.Right - W - 16;
            _x0 = wa.Right + 4;
            Location = new Point(_x0, wa.Top + 16 + slot * (H + Gap));

            try
            {
                using (GraphicsPath p = Ui.RR(new RectangleF(0f, 0f, W, H), 14f))
                    Region = new Region(p);
            }
            catch { }

            MouseClick += (s, e) => { double now = Elapsed; if (now < HoldMs) _skip += HoldMs - now; };

            _t = new System.Windows.Forms.Timer { Interval = 33 };
            _t.Tick += (s, e) => Step();
            _t.Start();
            FormClosed += (s, e) =>
            {
                _t.Stop(); _t.Dispose();
                if (Slots[_slot] == this) Slots[_slot] = null;
            };
        }

        private double Elapsed { get { return _sw.ElapsedMilliseconds + _skip; } }

        private void Step()
        {
            double ms = Elapsed;
            if (ms < InMs)
            {
                double k = ms / InMs; k = 1.0 - Math.Pow(1.0 - k, 3.0); // ease-out
                Left = (int)(_x0 + (_x1 - _x0) * k);
                Opacity = Math.Min(1.0, ms / 200.0);
            }
            else if (ms < HoldMs)
            {
                Left = _x1; Opacity = 1.0;
                if (_t.Interval != 250) _t.Interval = 250;   // w trakcie trzymania wystarczy odswiezac pasek odliczania
            }
            else if (ms < HoldMs + OutMs)
            {
                if (_t.Interval != 33) _t.Interval = 33;
                double k = (ms - HoldMs) / OutMs;
                Opacity = 1.0 - k;
                Left = _x1 + (int)(36 * k);
            }
            else { _t.Stop(); Close(); return; }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Card);
            double ms = Elapsed;

            using (SolidBrush b = new SolidBrush(Theme.Warn)) g.FillRectangle(b, 0, 0, 6, H);   // lewy pasek akcentu: zolty = czeka

            // znak ostrzezenia: zolte kolo z wykrzyknikiem
            using (SolidBrush b = new SolidBrush(Color.FromArgb(46, Theme.Warn)))
                g.FillEllipse(b, 20f, H / 2f - 20f, 40f, 40f);
            TextRenderer.DrawText(g, "!", Fonts.Heading, new Rectangle(20, (int)(H / 2f - 20f), 40, 40), Theme.Warn, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int tx = 76, tw = W - tx - 14;
            TextRenderer.DrawText(g, _title, Fonts.Heading, new Rectangle(tx, 12, tw, 26), Theme.Text, Ui.LeftFlags);
            TextRenderer.DrawText(g, _who, Fonts.BodySemi, new Rectangle(tx, 40, tw, 22), Theme.Warn, Ui.LeftFlags);
            TextRenderer.DrawText(g, _note, Fonts.Small, new Rectangle(tx, 62, tw, 20), Theme.Muted, Ui.LeftFlags);

            // pasek odliczania
            double frac = 1.0 - Math.Max(0.0, Math.Min(1.0, (ms - InMs) / (HoldMs - InMs)));
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, Theme.Warn)))
                g.FillRectangle(b, 0, H - 3, (int)(W * frac), 3);

            Ui.StrokeRR(g, Theme.BtnLine, new RectangleF(0f, 0f, W, H), 14f);
        }
    }

    public class MainForm : Form
    {
        private const string BloxstrapPath = @"C:\Users\ksiaz\AppData\Local\Bloxstrap\Bloxstrap.exe";
        private const string AccountsFile = "accounts.json";
        private const string SettingsFile = "settings.json";
        private string DiscordMessageStateFile => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChateauPanel",
            "discord_message_state.json");

        private static readonly Random _rnd = new Random();
        private List<Account> _accounts = new List<Account>();
        private AppSettings _settings = new AppSettings();
        private readonly HashSet<string> _usedJobIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // pula publicznych serwerow dla trybu "kazde konto na innym serwerze"
        private const int ServerPoolMaxPages = 8;          // 8 x 100 = do 800 serwerow; API i tak potrafi urwac paginacje wczesniej (~700)
        private const int ServerPoolMaxAgeSeconds = 120;   // starsza pule pobieramy od nowa, bo serwery sie zamykaja
        private readonly List<(string Id, int Playing, int Max)> _serverPool = new List<(string Id, int Playing, int Max)>();
        private long _serverPoolPlace;
        private DateTime _serverPoolTime = DateTime.MinValue;
        private readonly SemaphoreSlim _poolLock = new SemaphoreSlim(1, 1);

        // === NOWE: limiter CPU / rdzeni / EcoQoS / priorytetu pamieci ===
        private readonly ProcessLimiter _limiter = new ProcessLimiter();

        // === TRYB POTATO: wspolne ustawienia oszczednosci ===
        // FPS potato jest teraz w ustawieniach (AppSettings.PotatoFps). Dawne sztywne 5 FPS spowalnialo kazdy skrypt executora ok. 12x wzgledem 60 FPS.
        private const int PotatoFpsDefault = 10;
        private const int PotatoTrimIntervalMs = 30000;       // potato przycina RAM co najwyzej co tyle (bylo 15000: ciagla lawina bledow strony przy wielu kontach)
        private const int TrimMinAgeSeconds = 90;             // NIEOKALIBROWANE: swiezo uruchomionego klienta nie przycinamy (laduje sie, przyciecie spowalnia wejscie do gry)
        // domyslny twardy limit CPU na klienta w potato (gdy w ustawieniach nie ustawiono limitu dla tla): ~2 rdzenie maszyny na caly zestaw
        private static readonly int PotatoDefaultCpuCap = ProcessLimiter.NormalizeCap(Math.Max(10, 200 / Math.Max(1, Environment.ProcessorCount)));

        // okna kont w tle / przy zminimalizowanym panelu / w potato sa ZAPARKOWANE (zminimalizowane + ukryte): Roblox nie renderuje klatek, ktorych nikt nie widzi.
        // Gdyby cos sie dziwnie zachowywalo z oknami - ustaw na false (wroci stare chowanie samym SW_HIDE).
        private const bool ParkBackgroundWindows = true;

        // przycinanie RAM: nie przycinamy ponownie procesu, ktory od ostatniego przyciecia prawie nie urosl (przycinanie = lawina bledow strony = skok CPU)
        private const long TrimRegrowBytes = 64L * 1024 * 1024;
        private readonly Dictionary<int, long> _trimmedWs = new Dictionary<int, long>();
        private readonly object _trimLock = new object();

        // wyciszanie: pelne przejscie po sesjach audio tylko gdy zmienil sie zestaw procesow (i chwile po tym) albo raz na kilkanascie sekund
        private string _muteSig = "";
        private DateTime _muteLastRun = DateTime.MinValue, _muteBurstUntil = DateTime.MinValue;

        // okresowe odchudzanie pamieci samego panelu, gdy jest zminimalizowany
        private System.Windows.Forms.Timer _selfTrimTimer;

        private FlowLayoutPanel _accountsList;
        private Panel _robloxHostPanel;
        private Label _lblNoGame;
        private StatusBarCtl _statusBar;
        private CaptionBtn _btnFullscreen;
        private Btn _btnMinimizeGame;
        private Panel _toolbar;
        private Btn _btnGear, _btnRejoinAll, _btnJoinAll, _btnStopAll, _btnAddAcc;
        private const int TitleH = 41, CrumbH = 30, NavW = 221;

        // zakladki Konta / Clienty
        private TabBtn _tabAccounts, _tabClients;
        private Panel _pAccounts;
        private AccountGrid _accGrid;
        private Label _crumb;
        private string _page = "clients";

        // strona ustawien (nakladka na okno)
        private Panel _settingsRoot, _navPanel, _contentPanel;
        private InputBox _navSearch;
        private NavList _nav;
        private Btn _btnSettingsClose;
        private readonly List<Panel> _settingsPages = new List<Panel>();
        private readonly List<List<Card>> _pageCards = new List<List<Card>>();
        private WheelRouter _wheel;
        private bool _wheelOn;
        private TextBox _txtDefPlace, _txtServerJobId, _txtWebhook;
        private Dropdown _cmbResolution;
        private Stepper _stMaxFps, _stTrimSec, _stBgCap, _stActiveCap, _stBgCores;
        private Toggle _tgUniqueServer, _tgCaptureKeys, _tgMute, _tgOptGfx, _tgPotato, _tgLowRes, _tgOptCpu, _tgAutoTrim, _tgTrimBg, _tgEco;
        private bool _fullscreen = false;
        private bool _restarting = false;

        // ===== ochrona przed przeciazeniem przy wielu kontach =====
        // Kazdy start klienta przechodzi przez jedna bramke: jeden start naraz, przerwa miedzy startami i kontrola wolnej pamieci.
        // Liczby ponizej sa NIEOKALIBROWANE (dobrane na oko) - dopasuj do swojego sprzetu.
        private readonly SemaphoreSlim _launchGate = new SemaphoreSlim(1, 1);
        private DateTime _lastLaunchEndUtc = DateTime.MinValue;
        private const int LaunchSpacingMs = 4000;      // minimum od pojawienia sie okna jednego klienta do startu nastepnego
        private const int MinFreeRamMb = 1536;         // ponizej tyle wolnego RAM-u (razem z cache) czekamy z kolejnym startem
        private const int MaxCommitPercent = 92;       // powyzej tego zajecia limitu pamieci zatwierdzonej tez czekamy
        private const int LowMemWaitMaxMs = 120000;    // po tylu ms bez poprawy pomijamy konto zamiast dociazac system
        private bool _stopping;

        // ===== kropki statusu i powiadomienia o captchy =====
        private const int StartGraceSeconds = 45;      // tyle sekund po starcie okno jest "uruchamianie" (zolta), potem uznajemy, ze cos je blokuje
        private const int WaitNotifySeconds = 75;      // NIEOKALIBROWANE: po tylu sekundach bez wejscia do gry pokazujemy powiadomienie
        private const int PresenceFastSec = 8, PresenceSlowSec = 60, PresenceFailsAssumeOnline = 3;
        // Slowa w tytule dodatkowego okna Robloxa uznawane za captche / weryfikacje. LISTA NIEPEWNA - nie mam prawdziwego tytulu okna:
        // zobacz go w System Informer (zakladka Windows przy procesie RobloxPlayerBeta) i dopisz tutaj.
        private static readonly string[] CaptchaTitleHints = { "captcha", "verif", "weryfik", "challenge", "arkose" };
        // jeden wspolny klient HTTP (bez nowego polaczenia TLS i gniazda przy kazdym zapytaniu); ciasteczka podajemy recznie w naglowku
        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler { UseCookies = false }) { Timeout = TimeSpan.FromSeconds(15) };
        private readonly SemaphoreSlim _presenceGate = new SemaphoreSlim(3, 3);   // max 3 zapytania o obecnosc naraz
        private int _stateBusy;
        private NotifyIcon _alertIcon;
        private System.Windows.Forms.Timer _alertIconTimer;

        // podpisy konfiguracji klienta: kiedy zapisywac pliki i kiedy restartowac dzialajace gry
        private string _appliedRestartSig, _writtenClientSig;
        private DateTime _lastConfigWriteUtc = DateTime.MinValue;
        private readonly HashSet<string> _autoExecWritten = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // limiter: ostatnio zastosowane limity per proces (nie wolamy go co 3 s bez zmian)
        private struct AppliedPrio { public int Cap, Cores; public bool Eco, Mem; public ProcessPriorityClass Prio; public DateTime At; }
        private readonly Dictionary<int, AppliedPrio> _prioCache = new Dictionary<int, AppliedPrio>();
        private const int PrioRefreshSeconds = 30;
        private int _muteBusy, _mutePending;

        private TextBox _txtAutoExec;
        private Stepper _stPotatoFps;
        private Toggle _tgPotatoScripts, _tgNoTex;
        private string _discordMessageId;
        private string _discordWebhookFingerprint;
        private bool _discordSendInProgress;
        private bool _discordForceNewPending;

        // ===== wyglad embeda na Discordzie =====
        private const string EmojiChateau = "<:chateau:1573445190226550784>";
        private const string EmojiAccounts = "<:accounts:1573447750253805719>";
        private const string EmojiOnline = "<:online:1573457786673561640>";
        private const string EmojiOffline = "<:offline2:1573457756487155843>";
        private const string EmojiChip = "<:Minimalistna_ikona_mikroprocesor:1573452476760334366>";
        private const string EmojiRamIcon = "<:BiaamoduowapamiRAMnaprzezroczyst:1573452331691941928>";
        private const string EmojiTime = "<:Time:1573453152064241794>";
        private const int EmbedColor = 0x202020;

        private readonly Dictionary<int, (DateTime Time, TimeSpan Cpu)> _cpuSamples =
            new Dictionary<int, (DateTime Time, TimeSpan Cpu)>();

        private sealed class DiscordWebhookState
        {
            public string WebhookFingerprint { get; set; }
            public string MessageId { get; set; }
        }

        private Account _activeAccount;
        private readonly HashSet<Keys> _heldKeys = new HashSet<Keys>();

        private System.Windows.Forms.Timer _presenceTimer, _muteTimer, _priorityTimer, _embedTimer, _webhookTimer, _usageTimer;
        // pomiary CPU/RAM dla kafelkow w zakladce Konta (osobny slownik, zeby nie psuc pomiaru dla embeda Discorda)
        private readonly Dictionary<int, (DateTime Time, TimeSpan Cpu)> _uiCpuSamples = new Dictionary<int, (DateTime Time, TimeSpan Cpu)>();
        private int _usageBusy;
        // ustawiane na watku UI, czytane przez petle przycinania RAM
        private volatile bool _panelMinimized;
        private CancellationTokenSource _trimCts;
        // tryb potato: malutki menedzer zamiast calego okna
        private PotatoMiniForm _potatoForm;
        private bool _potatoClosing;

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr SetFocus(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint uCode, uint uMapType);
        private const uint WM_KEYDOWN = 0x0100; private const uint WM_KEYUP = 0x0101;

        [DllImport("psapi.dll")] private static extern bool EmptyWorkingSet(IntPtr hProcess);
        // Przycinanie: otwieramy proces z JEDNYM prawem (PROCESS_SET_QUOTA), bo reszta praw bywa odcinana Robloxowi.
        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetProcessWorkingSetSize(IntPtr h, IntPtr min, IntPtr max);
        private const uint PROCESS_SET_QUOTA = 0x0100;
        [DllImport("psapi.dll", SetLastError = true)] private static extern bool QueryWorkingSet(IntPtr hProcess, IntPtr pv, int cb);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern IntPtr GetParent(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

        // --- pamiec systemu, nazwa obrazu procesu, okna procesu ---
        [StructLayout(LayoutKind.Sequential)]
        private class MemoryStatusEx
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx buffer);
        [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint exitCode);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder exeName, ref int size);
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        private const int GWL_STYLE = -16; private const int GWL_EXSTYLE = -20;
        private const int RobloxHostLeftInset = 6;
        private const int RobloxHostBottomInset = 4; // zapas na dole, zeby dol okna gry nie wypadal poza panel
        private const int WS_CHILD = 0x40000000; private const int WS_VISIBLE = 0x10000000;
        private const int WS_EX_APPWINDOW = 0x00040000; private const int SW_SHOW = 5; private const int SW_HIDE = 0;

        // === stale do przywracania paska tytulu Windows na oknie Robloxa ===
        private const int WS_CAPTION     = 0x00C00000;
        private const int WS_SYSMENU     = 0x00080000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;
        private const int WS_THICKFRAME  = 0x00040000;
        private const int WS_POPUP       = unchecked((int)0x80000000);
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_NOZORDER     = 0x0004;
        private const uint SWP_NOACTIVATE   = 0x0010;
        private const int SW_MINIMIZE       = 6;
        private const int SW_RESTORE        = 9;

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        public MainForm()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            if (!MultiInstance.Enable()) AppDialog.Ask(null, "Multi-instancja", "Nie udało się włączyć multi-instancji. Uruchom jako administrator.", "OK");

            LoadSettings(); _appliedRestartSig = ClientConfigSig(_settings, true); LoadAccounts(); SetupUI(); RefreshAccountList(); SetupTimers();

            this.KeyPreview = true;
            this.KeyDown += MainForm_KeyDown; this.KeyUp += MainForm_KeyUp;
            // jesli potato byl wlaczony przy zamknieciu - od razu startujemy w mini-menedzerze
            this.Shown += (s, e) => { if (_settings.PotatoGraphics) SyncPotatoUi(); };
            this.FormClosing += (s, e) =>
            {
                ClosePotatoForm();
                StopTrimLoop();
                _limiter.Dispose();
                try { if (_alertIcon != null) { _alertIcon.Visible = false; _alertIcon.Dispose(); } } catch { }
                MultiInstance.Disable(); SaveAccounts(); SaveSettings();
                try { if (File.Exists(GbsPath)) File.SetAttributes(GbsPath, FileAttributes.Normal); } catch { }
            };
        }

        private bool GameHasFocus()
        {
            if (_activeAccount == null || _activeAccount.RobloxWindowHandle == IntPtr.Zero) return false;
            IntPtr fg = GetForegroundWindow();
            return fg == _activeAccount.RobloxWindowHandle || fg == this.Handle;
        }

        // ===== tanie narzedzia: weryfikacja procesu, zapas pamieci, okna procesu =====

        // Czy pid to zywy RobloxPlayerBeta? Bez zrzutu listy WSZYSTKICH procesow systemu (Process.ProcessName robi go przy kazdym wywolaniu,
        // a przy 25 kontach wolalismy to kilka razy na sekunde).
        private static bool IsLiveRobloxPid(int pid)
        {
            if (pid <= 0) return false;
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h != IntPtr.Zero)
            {
                try
                {
                    uint code;
                    if (GetExitCodeProcess(h, out code) && code != 259) return false;   // 259 = STILL_ACTIVE
                    var sb = new StringBuilder(1024);
                    int size = sb.Capacity;
                    if (QueryFullProcessImageName(h, 0, sb, ref size))
                        return string.Equals(Path.GetFileName(sb.ToString()), "RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase);
                }
                finally { CloseHandle(h); }
            }
            else if (Marshal.GetLastWin32Error() == 87) return false;   // ERROR_INVALID_PARAMETER: takiego procesu nie ma
            // brak uprawnien albo nietypowy blad: stara, wolniejsza metoda
            try
            {
                using (var p = Process.GetProcessById(pid))
                    return !p.HasExited && string.Equals(p.ProcessName, "RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        // Zapas pamieci przed kolejnym startem klienta (RAM z cache liczy sie jako wolny; commit = limit pamieci zatwierdzonej).
        private static bool MemoryHeadroomOk(out string why)
        {
            why = "";
            try
            {
                var m = new MemoryStatusEx();
                if (!GlobalMemoryStatusEx(m)) return true;   // nie umiemy zmierzyc = nie blokujemy
                long freeMb = (long)(m.ullAvailPhys / (1024UL * 1024UL));
                double commit = m.ullTotalPageFile > 0 ? 100.0 * (1.0 - (double)m.ullAvailPageFile / (double)m.ullTotalPageFile) : 0.0;
                if (freeMb < MinFreeRamMb) { why = "wolne " + freeMb + " MB RAM"; return false; }
                if (commit > MaxCommitPercent) { why = "commit " + commit.ToString("0") + "%"; return false; }
            }
            catch { }
            return true;
        }

        private static HashSet<int> SnapshotRobloxPids()
        {
            var ids = new HashSet<int>();
            Process[] ps = null;
            try { ps = Process.GetProcessesByName("RobloxPlayerBeta"); foreach (var p in ps) ids.Add(p.Id); }
            catch { }
            finally { if (ps != null) foreach (var p in ps) p.Dispose(); }
            return ids;
        }

        private static string WindowTitle(IntPtr h)
        {
            if (h == IntPtr.Zero) return "";
            var sb = new StringBuilder(256);
            return GetWindowText(h, sb, sb.Capacity) > 0 ? sb.ToString() : "";
        }

        // tytuly okien najwyzszego poziomu podanych procesow (wykrywanie captchy w osobnym oknie Robloxa)
        private static Dictionary<int, List<string>> TopLevelTitlesByPid(HashSet<int> pids)
        {
            var map = new Dictionary<int, List<string>>();
            if (pids == null || pids.Count == 0) return map;
            EnumWindowsProc cb = (h, l) =>
            {
                int pid;
                GetWindowThreadProcessId(h, out pid);
                if (!pids.Contains(pid)) return true;
                string title = WindowTitle(h);
                if (title.Length == 0) return true;
                List<string> list;
                if (!map.TryGetValue(pid, out list)) { list = new List<string>(); map[pid] = list; }
                list.Add(title);
                return true;
            };
            try { EnumWindows(cb, IntPtr.Zero); } catch { }
            GC.KeepAlive(cb);
            return map;
        }

        private static int PotatoFpsOf(AppSettings s)
        {
            int v = s.PotatoFps <= 0 ? PotatoFpsDefault : s.PotatoFps;
            return Math.Max(1, Math.Min(60, v));
        }

        private static bool ProcessTooYoung(Process p)
        {
            try { return (DateTime.Now - p.StartTime).TotalSeconds < TrimMinAgeSeconds; }
            catch { return false; }
        }

        // Podpis wszystkiego, co klient czyta przy starcie. forRestart = true: tylko to, co wymaga restartu DZIALAJACYCH gier
        // (dzwiek wyciszamy na zywo, wiec go pomijamy; Place ID / serwer zmieniaja miejsce gry, wiec je dodajemy).
        private static string ClientConfigSig(AppSettings s, bool forRestart)
        {
            var sb = new StringBuilder();
            foreach (var kv in BuildFlags(s).OrderBy(k => k.Key, StringComparer.Ordinal)) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            sb.Append("|fps=").Append(s.PotatoGraphics ? PotatoFpsOf(s) : s.MaxFps);
            sb.Append("|gfx=").Append(s.OptimizeGraphics || s.LowRes || s.PotatoGraphics);
            sb.Append("|notex=").Append(s.RemoveTextures);
            if (s.RemoveTextures) sb.Append('@').Append(s.AutoExecDir ?? "");   // sama zmiana sciezki przy wylaczonej opcji nic nie zmienia
            if (forRestart) sb.Append("|place=").Append(s.DefaultPlaceId).Append('/').Append(s.ServerJobId).Append('/').Append(s.UniqueServerPerAccount);
            else sb.Append("|mute=").Append(s.MuteSound);
            return sb.ToString();
        }

        // Zapis plikow konfiguracji klienta przy kazdym starcie to byly zbedne operacje na dysku przy wielu kontach:
        // pomijamy go, gdy konfiguracja sie nie zmienila i byla zapisana w ostatniej minucie.
        private void WriteGameConfigIfStale()
        {
            if (ClientConfigSig(_settings, false) == _writtenClientSig && (DateTime.UtcNow - _lastConfigWriteUtc).TotalSeconds < 60) return;
            WriteGameConfig();
        }

        // Czeka na przerwe miedzy startami i na zapas pamieci. false = system zbyt dlugo zajety, to konto pomijamy.
        private async Task<bool> WaitForLaunchBudgetAsync(Account acc)
        {
            double sinceEnd = (DateTime.UtcNow - _lastLaunchEndUtc).TotalMilliseconds;
            if (sinceEnd < LaunchSpacingMs) await Task.Delay((int)(LaunchSpacingMs - sinceEnd));
            var sw = Stopwatch.StartNew();
            string why;
            while (!MemoryHeadroomOk(out why))
            {
                if (sw.ElapsedMilliseconds >= LowMemWaitMaxMs)
                {
                    UpdateStatus("Pominięto " + acc.Username + ": za mało pamięci (" + why + ") od " + (LowMemWaitMaxMs / 1000) + " s.");
                    return false;
                }
                UpdateStatus("Za mało wolnej pamięci (" + why + ") - czekam z uruchomieniem " + acc.Username + "...");
                await Task.Delay(3000);
            }
            return true;
        }

        // ===== kropki statusu: czerwona = zamkniete, zolta = okno jest, ale konto jeszcze nie w grze (start / weryfikacja), zielona = w grze =====
        private static Color StateColor(AccState s)
        {
            switch (s)
            {
                case AccState.Online: return Theme.Ok;
                case AccState.Offline: return Theme.Danger;
                default: return Theme.Warn;
            }
        }

        // krotki podpis pod nickiem w bocznej liscie (miejsca na ok. 14 znakow); null = pokaz zwykle ID
        private static string StateShort(Account a)
        {
            switch (a.State)
            {
                case AccState.Starting: return "uruchamianie\u2026";
                case AccState.Waiting: return (a.CaptchaSuspected || a.ChallengePending) ? "captcha?" : "czeka\u2026";
                default: return null;
            }
        }

        private void ComputeState(Account a, DateTime nowUtc) { ComputeStateCore(a, IsAccRunning(a), nowUtc, DateTime.Now); }

        // Czysta funkcja decyzyjna (bez okien i API Windows), zeby dalo sie ja sprawdzic bez gry.
        private static void ComputeStateCore(Account a, bool running, DateTime nowUtc, DateTime nowLocal)
        {
            if (a.ChallengePending && (nowUtc - a.ChallengeAtUtc).TotalMinutes > 15) a.ChallengePending = false;   // stare wyzwanie wygasa samo
            if (!running)
            {
                if (a.ChallengePending) { a.State = AccState.Waiting; a.StateNote = "wymaga captcha"; }
                else { a.State = AccState.Offline; a.StateNote = ""; a.CaptchaSuspected = false; a.WaitNotified = false; a.EverOnline = false; }
                return;
            }
            double since = a.LaunchTime == DateTime.MinValue ? 9999.0 : (nowLocal - a.LaunchTime).TotalSeconds;
            // odczyt obecnosci liczy sie dopiero, gdy powstal PO starcie (stare "w grze" z poprzedniej sesji nie moze dac zielonej kropki)
            DateTime freshAfter = a.LaunchTime == DateTime.MinValue ? DateTime.MinValue : a.LaunchTime.ToUniversalTime().AddMilliseconds(JoinConfirmMinMs);
            bool fresh = a.PresenceAt > freshAfter;
            if (fresh && a.PresenceType == 2) { a.State = AccState.Online; a.StateNote = ""; a.CaptchaSuspected = false; a.WaitNotified = false; a.EverOnline = true; return; }
            if (a.CaptchaSuspected) { a.State = AccState.Waiting; a.StateNote = "czeka na weryfikację"; return; }
            if (since < StartGraceSeconds) { a.State = AccState.Starting; a.StateNote = "uruchamianie"; return; }
            if (fresh) { a.State = AccState.Waiting; a.StateNote = "nie w grze (weryfikacja?)"; return; }
            if (a.PresenceFails >= PresenceFailsAssumeOnline) { a.State = AccState.Online; a.StateNote = "obecność nieznana"; a.EverOnline = true; return; }
            a.State = AccState.Starting; a.StateNote = "uruchamianie";
        }

        // Czy pokazac powiadomienie: pewne (captcha / wyzwanie) od razu; niepewne ("nie weszlo do gry") tylko przy starcie i po WaitNotifySeconds.
        // Konto, ktore juz bylo w grze, a potem wylecialo, dostaje zolta kropke bez powiadomienia o captchy.
        private static bool ShouldAlert(Account a, DateTime nowLocal, out bool sure)
        {
            sure = a.CaptchaSuspected || a.ChallengePending;
            if (a.State != AccState.Waiting || a.WaitNotified) return false;
            double since = a.LaunchTime == DateTime.MinValue ? 0.0 : (nowLocal - a.LaunchTime).TotalSeconds;
            return sure || (!a.EverOnline && since >= WaitNotifySeconds);
        }

        // Przelicza stany wszystkich kont, odswieza kropki w miejscu (bez przebudowy listy) i pokazuje powiadomienia.
        private void UpdateAccountStates()
        {
            DateTime nowUtc = DateTime.UtcNow;
            bool changed = false;
            foreach (var a in _accounts.ToList())
            {
                AccState prev = a.State; string prevNote = a.StateNote;
                ComputeState(a, nowUtc);
                if (a.State != prev || a.StateNote != prevNote) changed = true;
                bool sure;
                if (ShouldAlert(a, DateTime.Now, out sure)) { a.WaitNotified = true; NotifyAccountAlert(a, sure); }
            }
            if (changed) ApplyStateToRows();
        }

        private void ApplyStateToRows()
        {
            if (_accountsList != null)
            {
                foreach (Control c in _accountsList.Controls)
                {
                    var row = c as AccountRow;
                    var a = row != null ? row.Tag as Account : null;
                    if (a == null) continue;
                    Color dot = StateColor(a.State);
                    string sub = StateShort(a) ?? ("ID: " + (a.UserId ?? "?"));
                    if (row.Dot != dot || row.SubText != sub) { row.Dot = dot; row.SubText = sub; row.Invalidate(); }
                }
            }
            UpdateHeader();   // zakladki + kafelki na liscie klientow
        }

        // Roblox odrzucil bilet logowania i wymaga captchy: zolta kropka + powiadomienie (konto nie ma jeszcze okna).
        private void NoteChallenge(Account acc)
        {
            acc.ChallengePending = true; acc.ChallengeAtUtc = DateTime.UtcNow; acc.WaitNotified = false;
            UpdateAccountStates();
        }

        private void NotifyAccountAlert(Account a, bool confirmed)
        {
            string who = string.IsNullOrEmpty(a.Username) ? "(konto bez nazwy)" : a.Username;
            string title = confirmed ? "Captcha / weryfikacja" : "Konto nie weszło do gry";
            string note = confirmed
                ? (a.ChallengePending ? "Roblox wymaga captchy - rozwiąż ją ręcznie" : "okno Robloxa czeka na weryfikację")
                : "po " + WaitNotifySeconds + " s - możliwa captcha lub weryfikacja";
            UpdateStatus(who + ": " + title + " (" + note + ")");
            try { AlertToast.ShowAlert(title, who, note); } catch { }
            ShowAlertBalloon(title, who + " - " + note);
        }

        // natywny dymek Windowsa (zostaje w centrum powiadomien); jedna wspolna ikona w zasobniku zamiast nowej przy kazdym alercie
        private void ShowAlertBalloon(string title, string text)
        {
            try
            {
                if (_alertIcon == null)
                {
                    _alertIcon = new NotifyIcon();
                    _alertIcon.Icon = this.Icon ?? SystemIcons.Application;
                    _alertIconTimer = new System.Windows.Forms.Timer { Interval = 12000 };
                    _alertIconTimer.Tick += (s, e) => { _alertIconTimer.Stop(); if (_alertIcon != null) _alertIcon.Visible = false; };
                }
                _alertIcon.Visible = true;
                _alertIcon.BalloonTipTitle = title;
                _alertIcon.BalloonTipText = text;
                _alertIcon.BalloonTipIcon = ToolTipIcon.Warning;
                _alertIcon.ShowBalloonTip(8000);
                _alertIconTimer.Stop(); _alertIconTimer.Start();
            }
            catch { }
        }

        private static bool TitleLooksLikeCaptcha(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string lt = title.ToLowerInvariant();
            foreach (string h in CaptchaTitleHints) if (lt.Contains(h)) return true;
            return false;
        }

        // Szuka dodatkowego okna procesu Robloxa (albo zmienionego tytulu glownego okna) wskazujacego na captche / weryfikacje.
        // Tylko dla kont jeszcze nie w grze. To HEURYSTYKA oparta na CaptchaTitleHints - patrz komentarz przy liscie.
        private void ScanCaptchaWindows()
        {
            var byPid = new Dictionary<int, Account>();
            foreach (var a in _accounts.ToList())
            {
                if (a.State == AccState.Online || a.CaptchaSuspected || !IsAccRunning(a)) continue;
                if (TitleLooksLikeCaptcha(WindowTitle(a.RobloxWindowHandle))) { a.CaptchaSuspected = true; continue; }
                int pid = ResolveRobloxPid(a);
                if (pid > 0) byPid[pid] = a;
            }
            if (byPid.Count == 0) return;
            foreach (var kv in TopLevelTitlesByPid(new HashSet<int>(byPid.Keys)))
                if (kv.Value.Any(TitleLooksLikeCaptcha)) byPid[kv.Key].CaptchaSuspected = true;
        }

        private static bool HasChallengeHeaders(HttpResponseMessage r)
        {
            foreach (var h in r.Headers)
                if (h.Key.StartsWith("rblx-challenge", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void PresenceOk(Account a, int type)
        {
            DateTime now = DateTime.UtcNow;
            a.PresenceType = type; a.PresenceAt = now; a.PresenceFails = 0;
            // zielone konta pytamy rzadko i z losowym rozrzutem (zeby 25 kont nie pytalo API w tej samej sekundzie)
            a.NextPresenceAt = now.AddSeconds(type == 2 ? PresenceSlowSec + _rnd.Next(0, 15) : PresenceFastSec);
        }

        private static void PresenceFailed(Account a, int retrySec)
        {
            a.PresenceFails++;
            a.NextPresenceAt = DateTime.UtcNow.AddSeconds(retrySec);
        }

        // ===== usuwanie tekstur (skrypt autoexec executora) =====
        private const string AutoExecFileName = "chateau_notextures.lua";
        private const string AutoExecMarker = "-- chateau-panel:notextures";
        // Luau: kasuje Decal i Texture (Texture dziedziczy po Decal) w Workspace, tez te dodane pozniej. MeshPart / SpecialMesh i ich tekstury zostaja.
        private const string NoTexturesLua = @"-- chateau-panel:notextures
-- Wygenerowane przez Chateau Panel (Ustawienia > Grafika i dzwiek > Usun tekstury). Skasuj pierwsza linie, zeby zachowac wlasne zmiany.
-- Kasuje Decal i Texture w Workspace. MeshPart / SpecialMesh oraz ich tekstury (TextureID, SurfaceAppearance) zostaja bez zmian.
if not game:IsLoaded() then game.Loaded:Wait() end
local ws = game:GetService('Workspace')

local function wipe(inst)
    if inst:IsA('Decal') then pcall(function() inst:Destroy() end) end
end

task.spawn(function()
    local n = 0
    for _, inst in ipairs(ws:GetDescendants()) do
        wipe(inst)
        n += 1
        if n % 400 == 0 then task.wait() end
    end
end)

ws.DescendantAdded:Connect(function(inst)
    task.defer(wipe, inst)
end)
";

        private static List<string> AutoExecDirs(AppSettings s)
        {
            var list = new List<string>();
            foreach (string d in (s.AutoExecDir ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string p = d.Trim().Trim('"');
                if (p.Length > 0) list.Add(p);
            }
            return list;
        }

        private static bool HasValidAutoExecDir(AppSettings s)
        {
            foreach (string d in AutoExecDirs(s)) { try { if (Directory.Exists(d)) return true; } catch { } }
            return false;
        }

        // Opcja wlaczona = zapisuje skrypt w folderach autoexec, wylaczona = usuwa go. Rusza TYLKO plik, ktory sami stworzylismy
        // (pierwsza linia = znacznik). Bez istniejacego folderu autoexec ta funkcja nie robi nic (komunikat w Ustawieniach), reszta programu dziala.
        private void WriteAutoExecScript()
        {
            var dirs = AutoExecDirs(_settings);
            if (_settings.RemoveTextures)
            {
                foreach (string d in dirs)
                {
                    try
                    {
                        if (!Directory.Exists(d)) continue;
                        string path = Path.Combine(d, AutoExecFileName);
                        string existing = File.Exists(path) ? File.ReadAllText(path) : null;
                        if (existing != null && !existing.StartsWith(AutoExecMarker, StringComparison.Ordinal)) continue;   // cudzy plik o tej nazwie - nie ruszamy
                        if (existing != NoTexturesLua) File.WriteAllText(path, NoTexturesLua, new UTF8Encoding(false));
                        _autoExecWritten.Add(d);
                    }
                    catch { }
                }
            }
            else
            {
                foreach (string d in dirs.Concat(_autoExecWritten).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
                {
                    try
                    {
                        string path = Path.Combine(d, AutoExecFileName);
                        if (File.Exists(path) && File.ReadAllText(path).StartsWith(AutoExecMarker, StringComparison.Ordinal)) File.Delete(path);
                        _autoExecWritten.Remove(d);
                    }
                    catch { }
                }
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.F11: ToggleFullscreen(); e.Handled = true; return;
            }
            if (!_settings.CaptureKeys) return;
            if (!GameHasFocus()) return;
            if (e.KeyCode == Keys.ProcessKey) return;
            if (_activeAccount == null) return;
            if (_heldKeys.Add(e.KeyCode)) SendKeyToGame(e.KeyCode, true);
            e.Handled = true;
        }

        private void MainForm_KeyUp(object sender, KeyEventArgs e)
        {
            if (!_settings.CaptureKeys) return;
            if (_activeAccount == null) return;
            if (_heldKeys.Remove(e.KeyCode)) SendKeyToGame(e.KeyCode, false);
        }

        private void SendKeyToGame(Keys key, bool down)
        {
            if (_activeAccount == null || _activeAccount.RobloxWindowHandle == IntPtr.Zero) return;
            if (!IsWindow(_activeAccount.RobloxWindowHandle)) return;
            int vk = (int)key & 0xFFFF;
            uint scan = MapVirtualKey((uint)vk, 0);
            long lp = 1 | (scan << 16);
            if (!down) lp |= (1 << 30) | (1 << 31);
            PostMessage(_activeAccount.RobloxWindowHandle, down ? WM_KEYDOWN : WM_KEYUP, (IntPtr)vk, (IntPtr)lp);
        }

        private void ToggleFullscreen()
        {
            _fullscreen = !_fullscreen;
            if (_fullscreen)
            {
                _accountsList.Visible = false; _statusBar.Visible = false; _btnFullscreen.Kind = 2; _btnFullscreen.Invalidate();
            }
            else
            {
                _accountsList.Visible = true; _statusBar.Visible = true; _btnFullscreen.Kind = 1; _btnFullscreen.Invalidate();
            }
            this.PerformLayout(); ResizeActiveWindow();
        }

        private Button CreateRoundButton(string text, int x, int y, int w, int h, Color bg)
        {
            var btn = new Button();
            btn.Text = text; btn.Location = new Point(x, y); btn.Size = new Size(w, h);
            btn.BackColor = bg; btn.ForeColor = Color.White; btn.Font = new Font("Segoe UI Semibold", 9.75f);
            btn.FlatStyle = FlatStyle.Flat; btn.FlatAppearance.BorderSize = 0;
            btn.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                var path = new GraphicsPath(); path.AddArc(0, 0, 10, 10, 180, 90);
                path.AddArc(w - 10, 0, 10, 10, 270, 90); path.AddArc(w - 10, h - 10, 10, 10, 0, 90);
                path.AddArc(0, h - 10, 10, 10, 90, 90); path.CloseFigure(); btn.Region = new Region(path);
            };
            return btn;
        }

        private void SetupUI()
        {
            this.Text = "chateau panel"; this.Size = new Size(1300, 750);
            this.BackColor = Theme.AppBg; this.ForeColor = Theme.Text; this.Font = Fonts.Body;
            this.StartPosition = FormStartPosition.CenterScreen; this.FormBorderStyle = FormBorderStyle.None;
            try { this.Icon = new Icon("logoapp.ico"); } catch { }

            // ---- pasek tytulu
            var titleBar = new TitleBar();
            titleBar.Dock = DockStyle.Top; titleBar.Height = TitleH;
            titleBar.Title = "chateau panel";
            titleBar.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Win.DragWindow(this); };

            var picLogo = new PictureBox();
            picLogo.Size = new Size(28, 28); picLogo.Location = new Point(12, (TitleH - 28) / 2);
            picLogo.SizeMode = PictureBoxSizeMode.Zoom; picLogo.BackColor = Theme.TitleBg;
            try
            {
                using (Image img = Image.FromFile("logo.png"))
                {
                    Bitmap bmp = new Bitmap(28, 28);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.DrawImage(img, 0, 0, 28, 28);
                    }
                    picLogo.Image = bmp;
                }
            }
            catch { }
            picLogo.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Win.DragWindow(this); };
            titleBar.Controls.Add(picLogo);

            var btnMin = new CaptionBtn(0);
            btnMin.Size = new Size(46, TitleH);
            btnMin.Click += (s, e) => { this.WindowState = FormWindowState.Minimized; };
            _btnFullscreen = new CaptionBtn(1);
            _btnFullscreen.Size = new Size(46, TitleH);
            _btnFullscreen.Click += (s, e) => ToggleFullscreen();
            var btnClose = new CaptionBtn(3);
            btnClose.Size = new Size(46, TitleH);
            btnClose.Click += (s, e) => { this.Close(); };
            titleBar.Controls.Add(btnMin);
            titleBar.Controls.Add(_btnFullscreen);
            titleBar.Controls.Add(btnClose);
            titleBar.Resize += (s, e) =>
            {
                btnClose.Location = new Point(titleBar.Width - 46, 0);
                _btnFullscreen.Location = new Point(titleBar.Width - 92, 0);
                btnMin.Location = new Point(titleBar.Width - 138, 0);
            };

            // ---- panel boczny z kontami
            var sidebar = new Panel();
            sidebar.Dock = DockStyle.Left; sidebar.Width = 251;
            sidebar.BackColor = Theme.SideBg;

            var sideLine = new Panel();
            sideLine.Dock = DockStyle.Right; sideLine.Width = 1; sideLine.BackColor = Theme.Sep;

            var sideHead = new Panel();
            sideHead.Dock = DockStyle.Top; sideHead.Height = 46; sideHead.BackColor = Theme.SideBg;
            sideHead.Paint += (s, e) =>
            {
                TextRenderer.DrawText(e.Graphics, "konta", Fonts.BodySemi, new Rectangle(22, 0, 180, 46), Theme.Text, Ui.LeftFlags);
            };

            var addHost = new Panel();
            addHost.Dock = DockStyle.Bottom; addHost.Height = 60; addHost.BackColor = Theme.SideBg;
            addHost.Padding = new Padding(14, 14, 14, 14);
            var btnAdd = new Btn("plus", "dodaj konto", 0);
            btnAdd.BackColor = Theme.SideBg;
            btnAdd.Dock = DockStyle.Fill;
            btnAdd.Click += BtnAdd_Click;
            addHost.Controls.Add(btnAdd);

            var accountsContainer = new Panel();
            accountsContainer.Dock = DockStyle.Fill;
            accountsContainer.Padding = new Padding(12, 0, 12, 0);
            accountsContainer.BackColor = Theme.SideBg;

            _accountsList = new FlowLayoutPanel();
            _accountsList.Dock = DockStyle.Fill;
            _accountsList.AutoScroll = true;
            _accountsList.BackColor = Theme.SideBg;
            _accountsList.FlowDirection = FlowDirection.TopDown;
            _accountsList.WrapContents = false;
            _accountsList.Padding = new Padding(0);
            _accountsList.HandleCreated += (s, e) => Win.DarkScroll(_accountsList);
            accountsContainer.Controls.Add(_accountsList);

            sidebar.Controls.Add(accountsContainer);
            sidebar.Controls.Add(addHost);
            sidebar.Controls.Add(sideHead);
            sidebar.Controls.Add(sideLine);

            // ---- obszar glowny: zakladki + okruszki + (strona Konta / ekran gry)
            var main = new Panel();
            main.Dock = DockStyle.Fill; main.BackColor = Theme.EditorBg;

            _robloxHostPanel = new Panel();
            _robloxHostPanel.Dock = DockStyle.Fill; _robloxHostPanel.BackColor = Theme.EditorBg;
            _robloxHostPanel.Padding = new Padding(RobloxHostLeftInset, 0, 0, 0);
            _robloxHostPanel.SizeChanged += (s, e) => ResizeActiveWindow();

            _lblNoGame = new Label();
            _lblNoGame.Text = "ekran gry (kiedy jest kilka otwartych kont to zmieniajac konta w pasku po lewo ekran zmienia sie na ta gre z konta)";
            _lblNoGame.Dock = DockStyle.Fill; _lblNoGame.TextAlign = ContentAlignment.MiddleCenter;
            _lblNoGame.ForeColor = Theme.Faint; _lblNoGame.BackColor = Theme.EditorBg; _lblNoGame.Font = Fonts.Body;
            _robloxHostPanel.Controls.Add(_lblNoGame);

            // strona "Konta"
            _pAccounts = new Panel();
            _pAccounts.Dock = DockStyle.Fill; _pAccounts.BackColor = Theme.EditorBg;
            _pAccounts.Visible = false;

            _accGrid = new AccountGrid();
            _accGrid.BackColor = Theme.EditorBg;
            _accGrid.Items = _accounts;
            _accGrid.IsRunning = IsAccRunning;
            _accGrid.LaunchClicked += LaunchOrActivate;
            _accGrid.SettingsClicked += OpenAccountSettings;
            _accGrid.KillClicked += CloseAccountSession;

            _btnAddAcc = new Btn("plus", "dodaj konto", 0);
            _btnAddAcc.IconSize = 13; _btnAddAcc.FitWidth();
            _btnAddAcc.BackColor = Theme.EditorBg;
            _btnAddAcc.Click += BtnAdd_Click;

            _pAccounts.Controls.Add(_btnAddAcc);
            _pAccounts.Controls.Add(_accGrid);
            EventHandler layoutAccountsPage = (s, e) =>
            {
                _btnAddAcc.FitWidth();
                _btnAddAcc.Location = new Point(Math.Max(8, _pAccounts.ClientSize.Width - 24 - _btnAddAcc.Width), 8);
                _accGrid.SetBounds(0, 48, _pAccounts.ClientSize.Width, Math.Max(20, _pAccounts.ClientSize.Height - 48));
            };
            _pAccounts.Resize += layoutAccountsPage;
            _pAccounts.VisibleChanged += layoutAccountsPage;

            // okruszki
            _crumb = new Label();
            _crumb.AutoSize = false;
            _crumb.Dock = DockStyle.Top; _crumb.Height = CrumbH;
            _crumb.Padding = new Padding(18, 0, 0, 0);
            _crumb.Font = Fonts.Small; _crumb.ForeColor = Theme.Muted; _crumb.BackColor = Theme.EditorBg;
            _crumb.TextAlign = ContentAlignment.MiddleLeft;

            // pasek zakladek + przyciski
            _toolbar = new Panel();
            _toolbar.Dock = DockStyle.Top; _toolbar.Height = 45; _toolbar.BackColor = Theme.TitleBg;
            _toolbar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, _toolbar.Height - 1, _toolbar.Width, _toolbar.Height - 1);
            };

            _tabAccounts = new TabBtn("user", "Konta");
            _tabClients = new TabBtn("monitor", "Clienty");
            _tabAccounts.Click += (s, e) => ShowPage("accounts");
            _tabClients.Click += (s, e) => ShowPage("clients");

            _btnRejoinAll = new Btn("", "rejoin all", 1);
            _btnRejoinAll.BackColor = Theme.TitleBg;
            _btnRejoinAll.Click += async (s, e) => { ShowPage("clients"); await RejoinAllAccountsAsync(); };

            _btnJoinAll = new Btn("play", "join all", 0);
            _btnJoinAll.IconSize = 13; _btnJoinAll.FitWidth();
            _btnJoinAll.BackColor = Theme.TitleBg;
            _btnJoinAll.Click += async (s, e) => { ShowPage("clients"); await JoinAllAccountsAsync(); };

            _btnStopAll = new Btn("power", "stop all", 1);
            _btnStopAll.IconHoverColor = Theme.Danger;
            _btnStopAll.BackColor = Theme.TitleBg;
            _btnStopAll.Click += (s, e) => StopAllAccounts();

            // === przycisk: minimalizuj / przywroc aktywne okno Robloxa ===
            _btnMinimizeGame = new Btn("", "min", 2);
            _btnMinimizeGame.BackColor = Theme.TitleBg;
            _btnMinimizeGame.Click += (s, e) => ToggleMinimizeActiveGame();

            _btnGear = new Btn("gear", "", 2);
            _btnGear.BackColor = Theme.TitleBg;
            _btnGear.Click += (s, e) => ShowSettings(true);

            _toolbar.Controls.Add(_tabAccounts);
            _toolbar.Controls.Add(_tabClients);
            _toolbar.Controls.Add(_btnRejoinAll);
            _toolbar.Controls.Add(_btnJoinAll);
            _toolbar.Controls.Add(_btnStopAll);
            _toolbar.Controls.Add(_btnMinimizeGame);
            _toolbar.Controls.Add(_btnGear);
            _toolbar.Resize += (s, e) => PlaceToolbar();

            main.Controls.Add(_robloxHostPanel);
            main.Controls.Add(_pAccounts);
            main.Controls.Add(_crumb);
            main.Controls.Add(_toolbar);

            // ---- pasek statusu
            _statusBar = new StatusBarCtl();
            _statusBar.Dock = DockStyle.Bottom; _statusBar.Height = 30;
            _statusBar.LeftItems.Add("Gotowy");
            _statusBar.VisibleChanged += (s, e) => LayoutSettings();

            this.Controls.Add(main); this.Controls.Add(sidebar);
            this.Controls.Add(_statusBar); this.Controls.Add(titleBar);

            // ---- strona ustawien (nakladka na cale okno pod paskiem tytulu)
            BuildSettingsPage();
            this.Controls.Add(_settingsRoot);
            this.Resize += (s, e) => LayoutSettings();
            this.SizeChanged += (s, e) =>
            {
                bool wasMin = _panelMinimized;
                bool nowMin = this.WindowState == FormWindowState.Minimized || _potatoForm != null;
                _panelMinimized = nowMin;
                // panel wrocil z minimalizacji -> pokaz z powrotem okno aktywnego konta (bylo zaparkowane)
                if (wasMin && !nowMin && _activeAccount != null && IsHandleCreated)
                {
                    var back = _activeAccount;
                    BeginInvoke(new Action(() =>
                    {
                        if (!IsDisposed && _potatoForm == null && WindowState != FormWindowState.Minimized && back == _activeAccount)
                            ActivateAccountWindow(back);
                    }));
                }
            };

            _tabClients.Active = true;
            PlaceToolbar();
            UpdateHeader();
        }

        // zakladki po lewej, przyciski po prawej
        private void PlaceToolbar()
        {
            if (_toolbar == null || _btnGear == null || _btnMinimizeGame == null || _tabAccounts == null) return;
            int y = 6;
            _tabAccounts.SetBounds(0, 0, _tabAccounts.PreferredWidth(), _toolbar.Height);
            _tabClients.SetBounds(_tabAccounts.Width, 0, _tabClients.PreferredWidth(), _toolbar.Height);
            _btnGear.Location = new Point(_toolbar.Width - 14 - _btnGear.Width, y);
            _btnMinimizeGame.Location = new Point(_btnGear.Left - 6 - _btnMinimizeGame.Width, y);
            _btnStopAll.Location = new Point(_btnMinimizeGame.Left - 8 - _btnStopAll.Width, y);
            _btnJoinAll.Location = new Point(_btnStopAll.Left - 8 - _btnJoinAll.Width, y);
            _btnRejoinAll.Location = new Point(_btnJoinAll.Left - 8 - _btnRejoinAll.Width, y);
        }

        // ------------------------------------------------------------ strony: Konta / Clienty
        private bool IsAccRunning(Account a)
        {
            return a.RobloxWindowHandle != IntPtr.Zero && IsWindow(a.RobloxWindowHandle);
        }

        private static string PlKonto(int n)
        {
            if (n == 1) return "konto";
            int m10 = n % 10, m100 = n % 100;
            return (m10 >= 2 && m10 <= 4 && !(m100 >= 12 && m100 <= 14)) ? "konta" : "kont";
        }

        private void ShowPage(string p)
        {
            _page = p;
            _tabAccounts.Active = (p == "accounts");
            _tabClients.Active = (p == "clients");
            _pAccounts.Visible = (p == "accounts");
            if (p == "accounts") { _pAccounts.BringToFront(); _accGrid.Invalidate(); RefreshUsage(); }
            _tabAccounts.Invalidate();
            _tabClients.Invalidate();
            UpdateHeader();
        }

        private void UpdateHeader()
        {
            if (_crumb == null || _tabAccounts == null || _tabClients == null) return;
            int running = _accounts.Count(IsAccRunning);
            _tabAccounts.Badge = _accounts.Count > 0 ? _accounts.Count.ToString() : "";
            _tabClients.Badge = running > 0 ? running.ToString() : "";
            PlaceToolbar();
            _tabAccounts.Invalidate();
            _tabClients.Invalidate();
            if (_page == "accounts")
                _crumb.Text = "Konta  \u203A  " + _accounts.Count + " " + PlKonto(_accounts.Count) + "  \u00B7  uruchomione: " + running;
            else
                _crumb.Text = "Clienty  \u203A  Place " + _settings.DefaultPlaceId + "  \u00B7  uruchomione: " + running;
            if (_accGrid != null) _accGrid.Invalidate();
        }

        // ------------------------------------------------------------ strona ustawien
        private Panel NewPage()
        {
            Panel p = new Panel();
            p.BackColor = Theme.EditorBg;
            p.AutoScroll = true;
            p.AutoScrollMargin = new Size(0, 24);
            p.Visible = false;
            p.HandleCreated += delegate { Win.DarkScroll(p); };
            _settingsPages.Add(p);
            _pageCards.Add(new List<Card>());
            return p;
        }

        private Label PageHead(Panel pg, string text, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Fonts.Heading;
            l.ForeColor = Theme.Text;
            l.BackColor = Theme.EditorBg;
            l.AutoSize = true;
            l.Location = new Point(28, y);
            pg.Controls.Add(l);
            return l;
        }

        private Card NewCard(Panel pg, int y)
        {
            Card c = new Card();
            c.BackColor = Theme.EditorBg;
            c.Location = new Point(28, y);
            c.Width = 640;
            pg.Controls.Add(c);
            _pageCards[_settingsPages.IndexOf(pg)].Add(c);
            return c;
        }

        private InputBox NewInput(string cue)
        {
            InputBox ib = new InputBox("", false);
            if (!string.IsNullOrEmpty(cue)) ib.Cue = cue;
            return ib;
        }

        private void BuildSettingsPage()
        {
            _settingsRoot = new Panel();
            _settingsRoot.BackColor = Theme.EditorBg;
            _settingsRoot.Visible = false;

            _navPanel = new Panel();
            _navPanel.BackColor = Theme.SideBg;
            _navPanel.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Theme.Sep)) e.Graphics.DrawLine(p, _navPanel.Width - 1, 0, _navPanel.Width - 1, _navPanel.Height);
            };
            _navSearch = new InputBox("search", false);
            _navSearch.Cue = "Szukaj";
            _navSearch.BackColor = Theme.SideBg;
            _navSearch.Tb.TextChanged += delegate { FilterNav(); };
            _nav = new NavList();
            _nav.BackColor = Theme.SideBg;
            _nav.Items.Add(new NavItem("playc", "Gra"));
            _nav.Items.Add(new NavItem("window", "Grafika i dźwięk"));
            _nav.Items.Add(new NavItem("cpu", "Wydajność"));
            _nav.Items.Add(new NavItem("gauge", "Limity"));
            _nav.Items.Add(new NavItem("chat", "Discord"));
            _nav.SelectionChanged += delegate { ShowSettingsPage(_nav.SelectedIndex); };
            _navPanel.Controls.Add(_navSearch);
            _navPanel.Controls.Add(_nav);

            _contentPanel = new Panel();
            _contentPanel.BackColor = Theme.EditorBg;
            _btnSettingsClose = new Btn("x", "", 2);
            _btnSettingsClose.Size = new Size(28, 28);
            _btnSettingsClose.BackColor = Theme.EditorBg;
            _btnSettingsClose.Click += delegate { CloseSettings(false); };

            // ---- Gra
            Panel pg1 = NewPage();
            int y = 38;
            PageHead(pg1, "Gra", y);
            y += 32;
            Card c1 = NewCard(pg1, y);
            InputBox ibPlace = NewInput("Place ID");
            _txtDefPlace = ibPlace.Tb;
            c1.AddRow("Domyślne Place ID", null, ibPlace, 160, 32);
            InputBox ibJob = NewInput("puste = domyślny serwer");
            _txtServerJobId = ibJob.Tb;
            c1.AddRow("Server JobId", null, ibJob, 300, 32);
            _tgUniqueServer = new Toggle();
            c1.AddRow("Każde konto na innym serwerze", "pula publicznych serwerów z API Robloxa", _tgUniqueServer, 40, 22);
            _cmbResolution = new Dropdown(new string[] { "800x600", "1024x768", "1280x720", "1366x768", "1600x900", "1920x1080" });
            c1.AddRow("Rozdzielczość", null, _cmbResolution, 140, 32);
            _stMaxFps = new Stepper(0, 999, 5);
            c1.AddRow("Max FPS", "w trybie potato obowiązuje FPS potato", _stMaxFps, 114, 32);
            y += c1.Height + 22;
            PageHead(pg1, "Sterowanie", y);
            y += 32;
            Card c1b = NewCard(pg1, y);
            _tgCaptureKeys = new Toggle();
            c1b.AddRow("Przechwytuj klawisze", "WASD, spacja itd.", _tgCaptureKeys, 40, 22);

            // ---- Grafika i dzwiek
            Panel pg2 = NewPage();
            y = 38;
            PageHead(pg2, "Grafika i dźwięk", y);
            y += 32;
            Card c2 = NewCard(pg2, y);
            _tgMute = new Toggle();
            c2.AddRow("Wycisz dźwięk Robloxa", null, _tgMute, 40, 22);
            _tgOptGfx = new Toggle();
            c2.AddRow("Optymalizacja grafiki", "niska jakość", _tgOptGfx, 40, 22);
            _tgPotato = new Toggle();
            c2.AddRow("Tryb potato", "mały menedżer, niski FPS, bez cieni i efektów", _tgPotato, 40, 22);
            _tgLowRes = new Toggle();
            c2.AddRow("Niska rozdzielczość renderu", "mniej CPU", _tgLowRes, 40, 22);
            _stPotatoFps = new Stepper(1, 60, 1);
            c2.AddRow("FPS w trybie potato", "mniej = mniej CPU, ale wolniejsze skrypty", _stPotatoFps, 114, 32);
            _tgPotatoScripts = new Toggle();
            c2.AddRow("Potato zgodne ze skryptami", "bez Idle/EcoQoS i blokad assetów (executor)", _tgPotatoScripts, 40, 22);
            _tgNoTex = new Toggle();
            c2.AddRow("Usuń tekstury (meshe zostają)", "skrypt autoexec kasuje Decal/Texture w grze", _tgNoTex, 40, 22);
            InputBox ibAutoExec = NewInput("foldery autoexec, oddziel ;");
            _txtAutoExec = ibAutoExec.Tb;
            c2.AddRow("Foldery autoexec executora", "wymagane dla usuwania tekstur", ibAutoExec, 300, 32);

            // ---- Wydajnosc
            Panel pg3 = NewPage();
            y = 38;
            PageHead(pg3, "Wydajność", y);
            y += 32;
            Card c3 = NewCard(pg3, y);
            _tgOptCpu = new Toggle();
            c3.AddRow("Dynamiczny priorytet CPU", null, _tgOptCpu, 40, 22);
            _tgAutoTrim = new Toggle();
            c3.AddRow("Przycinaj RAM", null, _tgAutoTrim, 40, 22);
            _stTrimSec = new Stepper(1, 3600, 5);
            c3.AddRow("Przycinaj RAM co", "sekund", _stTrimSec, 114, 32);
            _tgTrimBg = new Toggle();
            c3.AddRow("Przycinaj RAM tylko w tle", "aktywne nietknięte", _tgTrimBg, 40, 22);

            // ---- Limity
            Panel pg4 = NewPage();
            y = 38;
            PageHead(pg4, "Limity CPU", y);
            y += 32;
            Card c4 = NewCard(pg4, y);
            _stBgCap = new Stepper(0, 100, 5);
            c4.AddRow("Limit CPU dla tła", "% CPU maszyny (0 = bez limitu)", _stBgCap, 114, 32);
            _stActiveCap = new Stepper(0, 100, 5);
            c4.AddRow("Limit CPU dla aktywnego", "% CPU maszyny (0 = bez limitu)", _stActiveCap, 114, 32);
            _stBgCores = new Stepper(0, Environment.ProcessorCount, 1);
            c4.AddRow("Rdzenie dla tła", "0 = wszystkie, max " + Environment.ProcessorCount, _stBgCores, 114, 32);
            _tgEco = new Toggle();
            c4.AddRow("Tryb EcoQoS dla tła", "niższe taktowanie", _tgEco, 40, 22);

            // ---- Discord
            Panel pg5 = NewPage();
            y = 38;
            PageHead(pg5, "Discord", y);
            y += 32;
            Card c5 = NewCard(pg5, y);
            InputBox ibHook = NewInput("https://discord.com/api/webhooks/...");
            _txtWebhook = ibHook.Tb;
            c5.AddRow("Discord Webhook", null, ibHook, 300, 32);
            Btn btnSendEmbed = new Btn("", "Wyślij embed", 1);
            btnSendEmbed.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtWebhook.Text))
                {
                    AppDialog.Ask(this, "Brak webhooka", "Najpierw wpisz webhook Discorda.", "OK");
                    return;
                }
                CloseSettings(true);
            };
            c5.AddRow("Embed Discorda", null, btnSendEmbed, btnSendEmbed.Width, 32);

            foreach (Panel pg in _settingsPages) _contentPanel.Controls.Add(pg);
            _contentPanel.Controls.Add(_btnSettingsClose);
            _settingsRoot.Controls.Add(_contentPanel);
            _settingsRoot.Controls.Add(_navPanel);
            _nav.SelectedIndex = 0;
            ShowSettingsPage(0);

            _wheel = new WheelRouter(() => (_settingsRoot != null && _settingsRoot.Visible && _nav.SelectedIndex >= 0 && _nav.SelectedIndex < _settingsPages.Count) ? _settingsPages[_nav.SelectedIndex] : null);
        }

        private void ShowSettingsPage(int index)
        {
            for (int i = 0; i < _settingsPages.Count; i++) _settingsPages[i].Visible = (i == index);
            _nav.SelectedIndex = index;
            _nav.Invalidate();
        }

        private void FilterNav()
        {
            string needle = _navSearch.Tb.Text.Trim().ToLowerInvariant();
            int first = -1;
            for (int i = 0; i < _nav.Items.Count; i++)
            {
                bool match = needle.Length == 0 || _nav.Items[i].Text.ToLowerInvariant().Contains(needle);
                if (!match)
                {
                    foreach (Card c in _pageCards[i])
                        if (c.AllText().Contains(needle)) { match = true; break; }
                }
                _nav.Items[i].Visible = match;
                if (match && first < 0) first = i;
            }
            if (first >= 0 && !_nav.Items[_nav.SelectedIndex].Visible) ShowSettingsPage(first);
            _nav.Invalidate();
        }

        private void LayoutSettings()
        {
            if (_settingsRoot == null || _statusBar == null) return;
            int top = TitleH;
            int bottom = _statusBar.Visible ? _statusBar.Height : 0;
            _settingsRoot.SetBounds(0, top, ClientSize.Width, Math.Max(10, ClientSize.Height - top - bottom));
            if (!_settingsRoot.Visible) return;
            int w = _settingsRoot.Width, h = _settingsRoot.Height;
            _navPanel.SetBounds(0, 0, NavW, h);
            _navSearch.SetBounds(9, 20, NavW - 1 - 18, 30);
            _nav.SetBounds(9, 66, NavW - 1 - 18, Math.Max(40, h - 66));
            _contentPanel.SetBounds(NavW, 0, w - NavW, h);
            int cw = w - NavW;
            _btnSettingsClose.SetBounds(cw - 20 - 28, 12, 28, 28);
            foreach (Panel pg in _settingsPages) pg.SetBounds(0, 0, cw, h);
            int cardW = Math.Max(340, Math.Min(760, cw - 56));
            foreach (List<Card> cards in _pageCards)
                foreach (Card c in cards) c.Width = cardW;
            _btnSettingsClose.BringToFront();
        }

        private void ShowSettings(bool show)
        {
            if (show)
            {
                LoadSettingsUi();
                _settingsRoot.Visible = true;
                LayoutSettings();
                _settingsRoot.BringToFront();
                if (!_wheelOn) { Application.AddMessageFilter(_wheel); _wheelOn = true; }
            }
            else
            {
                _settingsRoot.Visible = false;
                if (_wheelOn) { Application.RemoveMessageFilter(_wheel); _wheelOn = false; }
            }
        }

        // zamyka strone ustawien; zmiany sa stosowane (jak wczesniej po "Zapisz") tylko gdy cos sie zmienilo
        private async void CloseSettings(bool sendEmbed)
        {
            AppSettings s = ReadSettingsUi();
            ShowSettings(false);
            bool changed = JsonSerializer.Serialize(s) != JsonSerializer.Serialize(_settings);
            if (changed)
            {
                _settings = s;
                ApplySettings();
                UpdateHeader();
                if (s.RemoveTextures && !HasValidAutoExecDir(s))
                    AppDialog.Ask(this, "Usuwanie tekstur", "Opcja jest włączona, ale nie podano istniejącego folderu autoexec executora (Ustawienia > Grafika i dźwięk). Bez niego skrypt nie ma gdzie trafić i tekstury nie będą usuwane.", "OK");
            }
            if (sendEmbed) await SendDiscordStatusAsync(true);
        }

        private void LoadSettingsUi()
        {
            _txtDefPlace.Text = _settings.DefaultPlaceId.ToString();
            _txtServerJobId.Text = _settings.ServerJobId ?? "";
            _tgUniqueServer.Checked = _settings.UniqueServerPerAccount;
            int ri = Array.IndexOf(_cmbResolution.Items, _settings.Resolution);
            _cmbResolution.SelectedIndex = ri >= 0 ? ri : 1;
            _stMaxFps.Value = _settings.MaxFps;
            _tgCaptureKeys.Checked = _settings.CaptureKeys;
            _tgMute.Checked = _settings.MuteSound;
            _tgOptGfx.Checked = _settings.OptimizeGraphics;
            _tgPotato.Checked = _settings.PotatoGraphics;
            _tgLowRes.Checked = _settings.LowRes;
            _tgOptCpu.Checked = _settings.OptimizeCpu;
            _tgAutoTrim.Checked = _settings.AutoTrim;
            _stTrimSec.Value = _settings.TrimIntervalMs / 1000;
            _tgTrimBg.Checked = _settings.TrimOnlyBackground;
            _stBgCap.Value = _settings.BackgroundCpuCapPercent;
            _stActiveCap.Value = _settings.ActiveCpuCapPercent;
            _stBgCores.Value = _settings.BackgroundCores;
            _tgEco.Checked = _settings.EcoQosBackground;
            _txtWebhook.Text = _settings.DiscordWebhook ?? "";
            _stPotatoFps.Value = PotatoFpsOf(_settings);
            _tgPotatoScripts.Checked = _settings.PotatoScriptSafe;
            _tgNoTex.Checked = _settings.RemoveTextures;
            _txtAutoExec.Text = _settings.AutoExecDir ?? "";
        }

        // wartosc steppera, takze gdy ktos wpisal liczbe i od razu kliknal X (bez opuszczenia pola)
        private static int StepVal(Stepper st)
        {
            int v;
            if (int.TryParse(st.Tb.Text.Trim(), out v)) return Math.Max(st.Min, Math.Min(st.Max, v));
            return st.Value;
        }

        private AppSettings ReadSettingsUi()
        {
            AppSettings s = JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(_settings));
            long dp; if (!long.TryParse(_txtDefPlace.Text.Trim(), out dp)) dp = s.DefaultPlaceId;
            int sec = StepVal(_stTrimSec);
            int fps = StepVal(_stMaxFps);

            s.DefaultPlaceId = dp; s.ServerJobId = _txtServerJobId.Text.Trim();
            s.UniqueServerPerAccount = _tgUniqueServer.Checked;
            s.AutoTrim = _tgAutoTrim.Checked; s.TrimIntervalMs = Math.Max(1000, sec * 1000);
            s.Resolution = _cmbResolution.Items[_cmbResolution.SelectedIndex];
            s.MaxFps = Math.Max(0, fps); s.OptimizeCpu = _tgOptCpu.Checked;
            s.OptimizeGraphics = _tgOptGfx.Checked; s.PotatoGraphics = _tgPotato.Checked;
            s.CaptureKeys = _tgCaptureKeys.Checked; s.MuteSound = _tgMute.Checked;
            s.LowRes = _tgLowRes.Checked;
            s.DiscordWebhook = _txtWebhook.Text.Trim();

            s.BackgroundCpuCapPercent = ProcessLimiter.NormalizeCap(StepVal(_stBgCap));
            s.ActiveCpuCapPercent = ProcessLimiter.NormalizeCap(StepVal(_stActiveCap));
            s.BackgroundCores = Math.Max(0, Math.Min(Environment.ProcessorCount, StepVal(_stBgCores)));
            s.TrimOnlyBackground = _tgTrimBg.Checked;
            s.EcoQosBackground = _tgEco.Checked;
            s.PotatoFps = Math.Max(1, Math.Min(60, StepVal(_stPotatoFps)));
            s.PotatoScriptSafe = _tgPotatoScripts.Checked;
            s.RemoveTextures = _tgNoTex.Checked;
            s.AutoExecDir = _txtAutoExec.Text.Trim();
            return s;
        }

        private void ApplySettings()
        {
            // Dzialajace gry restartujemy TYLKO gdy zmienilo sie to, co klient czyta przy starcie (flagi, FPS, jakosc grafiki, skrypt autoexec, Place ID / serwer).
            // Dawniej KAZDA zmiana (np. webhook Discorda) zabijala i odpalala od nowa wszystkie konta naraz - przy ~25 kontach to byl ogromny skok obciazenia.
            string restartSig = ClientConfigSig(_settings, true);
            bool clientCfgChanged = restartSig != _appliedRestartSig;
            _appliedRestartSig = restartSig;
            SaveSettings(); SyncPotatoUi(); WriteGameConfig(); ApplyMute(); ApplyPriorities(); RestartTrimLoop();
            bool anyRunning = _accounts.Any(a => a.RobloxWindowHandle != IntPtr.Zero && IsWindow(a.RobloxWindowHandle));
            if (anyRunning && clientCfgChanged) { var ignored = RestartRunningGamesAsync(); }
            else UpdateStatus(anyRunning ? "Zapisano i zastosowano (gry bez restartu - ta zmiana nie dotyczy konfiguracji klienta)." : "Zapisano i zastosowano.");
        }

        private string GbsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "GlobalBasicSettings_13.xml");

        private void WriteGlobalBasicSettings()
        {
            try
            {
                string path = GbsPath;
                string backupPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gbs_backup.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                XDocument doc = null;
                if (File.Exists(path))
                {
                    File.SetAttributes(path, FileAttributes.Normal);
                    try { doc = XDocument.Load(path); } catch { return; }
                }
                else { doc = new XDocument(new XElement("roblox", new XElement("Item", new XAttribute("class", "UserGameSettings"), new XAttribute("referent", "RBX0"), new XElement("Properties")))); }

                var item = doc.Descendants("Item").FirstOrDefault(i => (string)i.Attribute("class") == "UserGameSettings");
                if (item == null) return;
                var props = item.Element("Properties") ?? new XElement("Properties");
                if (item.Element("Properties") == null) item.Add(props);

                Action<string, string, string> setProp = (type, name, value) =>
                {
                    var el = props.Elements().FirstOrDefault(e => (string)e.Attribute("name") == name);
                    if (el == null) { el = new XElement(type, new XAttribute("name", name)); props.Add(el); }
                    el.Value = value;
                };

                var backup = new Dictionary<string, string>();
                try { if (File.Exists(backupPath)) backup = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(backupPath, Encoding.UTF8)) ?? new Dictionary<string, string>(); } catch { }

                setProp("int", "FramerateCap", _settings.PotatoGraphics ? PotatoFpsOf(_settings).ToString() : Math.Max(0, _settings.MaxFps).ToString()); // potato = FPS potato z ustawien
                var volEl = props.Elements().FirstOrDefault(e => (string)e.Attribute("name") == "MasterVolume");

                if (_settings.MuteSound)
                {
                    if (!backup.ContainsKey("MasterVolume") && volEl != null && volEl.Value != "0") backup["MasterVolume"] = volEl.Value;
                    setProp("float", "MasterVolume", "0");
                }
                else if (backup.ContainsKey("MasterVolume"))
                {
                    setProp("float", "MasterVolume", backup["MasterVolume"]);
                    backup.Remove("MasterVolume");
                }

                // najnizszy poziom jakosci grafiki dla: optymalizacji grafiki / niskiej rozdzielczosci / potato.
                // Po wylaczeniu wszystkich trzech wracamy do wartosci z backupu (albo usuwamy wpis, jesli go wczesniej nie bylo).
                bool lowGfx = _settings.OptimizeGraphics || _settings.LowRes || _settings.PotatoGraphics;
                Action<string, string, string> managed = (type, name, wantValue) =>
                {
                    var el = props.Elements().FirstOrDefault(e => (string)e.Attribute("name") == name);
                    if (wantValue != null)
                    {
                        if (!backup.ContainsKey(name)) backup[name] = el != null ? el.Value : "";
                        setProp(type, name, wantValue);
                    }
                    else if (backup.ContainsKey(name))
                    {
                        if (backup[name] == "") { if (el != null) el.Remove(); }
                        else setProp(type, name, backup[name]);
                        backup.Remove(name);
                    }
                };
                managed("int", "GraphicsQualityLevel", lowGfx ? "1" : null);
                managed("token", "SavedQualityLevel", lowGfx ? "1" : null);

                var xws = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
                using (var w = XmlWriter.Create(path, xws)) doc.Save(w);
                File.WriteAllText(backupPath, JsonSerializer.Serialize(backup), new UTF8Encoding(false));
                File.SetAttributes(path, FileAttributes.ReadOnly);
            }
            catch { }
        }

        // === FastFlagi ===
        private static Dictionary<string, string> BuildFlags(AppSettings s)
        {
            var flags = new Dictionary<string, string>
            {
                { "DFFlagTextureQualityOverrideEnabled", "True" },
                { "DFIntTextureQualityOverride", "0" },
                { "FIntGrassMovementReducedMotionFactor", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistance", "1" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
                { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" },
                { "DFIntDebugFRMQualityLevelOverride", "1" },
                { "FIntDebugForceMSAASamples", "1" },
                { "FIntFRMMinGrassDistance", "0" },
                { "FIntFRMMaxGrassDistance", "0" },
                { "DFFlagDebugPauseVoxelizer", "True" },
                { "FFlagDebugSkyGray", "True" },
                { "DFFlagDisableDPIScale", "True" },
                { "FFlagDebugGraphicsPreferD3D11", "True" },
                { "FFlagDebugGraphicsPreferVulkan", "False" },
                { "FFlagDebugGraphicsPreferOpenGL", "False" },

                // zawsze (takze tryb normalny): lekkie oszczednosci CPU/RAM bez wiekszej zmiany wygladu
                { "FIntDebugTextureManagerSkipMips", "2" },
                { "FIntRomarkStartWithGraphicQualityLevel", "1" },
                { "FFlagGlobalWindRendering", "False" },
                { "FFlagGlobalWindActivated", "False" },
                { "FIntRenderGrassDetailStrands", "0" },
                { "FFlagDebugDisableTelemetryEphemeralCounter", "True" },
                { "FFlagDebugDisableTelemetryEphemeralStat", "True" },
                { "FFlagDebugDisableTelemetryEventIngest", "True" },
                { "FFlagDebugDisableTelemetryPoint", "True" },
                { "FFlagDebugDisableTelemetryV2Counter", "True" },
                { "FFlagDebugDisableTelemetryV2Event", "True" },
                { "FFlagDebugDisableTelemetryV2Stat", "True" }
            };

            // (po wylaczeniu trybu jego flagi znikaja z "wanted", a WriteClientFlags sam przywraca stare wartosci z backupu)
            bool optGfx = s.OptimizeGraphics, lowRes = s.LowRes, potato = s.PotatoGraphics;

            // "Optymalizacja grafiki" / "Niska rozdzielczosc renderu" / potato: mniej pracy dla CPU i GPU, mniej RAM-u na tekstury
            if (optGfx || lowRes || potato)
            {
                int skipMips = potato ? 6 : (lowRes ? 4 : 3);   // pomijane poziomy mipmap = mniejsze tekstury w pamieci
                flags["FIntDebugTextureManagerSkipMips"] = skipMips.ToString();
                flags["FIntRenderShadowIntensity"] = "0";
            }
            if (lowRes || potato) flags["FFlagDisablePostFx"] = "True";

            // TRYB POTATO: twardy limit FPS + najtanszy mozliwy rendering, bez dociagania zasobow na zapas
            if (potato)
            {
                flags["DFIntTaskSchedulerTargetFps"] = PotatoFpsOf(s).ToString();   // FPS petli zadan Robloxa = takze tempo skryptow (task.wait, Heartbeat)
                flags["DFFlagDebugRenderForceTechnologyVoxel"] = "True";   // najtansze oswietlenie
                // 3 flagi ponizej to OSTRY profil (jak dawniej): blokuja skladanie tekstur postaci i preload assetow. Skrypty czekajace na wyglad postaci / zaladowanie assetow moga przez nie stanac - dlatego tylko gdy "Potato zgodne ze skryptami" jest WYLACZONE.
                if (!s.PotatoScriptSafe) flags["DFIntTextureCompositorActiveJobs"] = "0";           // bez skladania tekstur postaci
                if (!s.PotatoScriptSafe) flags["DFIntNumAssetsMaxToPreload"] = "0";                 // bez preloadu zasobow na zapas (mniej RAM)
                if (!s.PotatoScriptSafe) flags["DFIntAssetPreloading"] = "0";
            }
            return flags;
        }

        private List<string> GetClientSettingsDirs()
        {
            var dirs = new List<string>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            dirs.Add(Path.Combine(local, "Bloxstrap", "Modifications", "ClientSettings"));
            try
            {
                string exeDir = Path.GetDirectoryName(BloxstrapPath);
                if (!string.IsNullOrEmpty(exeDir) && Directory.Exists(Path.Combine(exeDir, "Modifications")))
                    dirs.Add(Path.Combine(exeDir, "Modifications", "ClientSettings"));
            }
            catch { }
            foreach (var root in new[] { Path.Combine(local, "Bloxstrap", "Versions"), Path.Combine(local, "Roblox", "Versions") })
            {
                try
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (var d in Directory.GetDirectories(root))
                        if (File.Exists(Path.Combine(d, "RobloxPlayerBeta.exe"))) dirs.Add(Path.Combine(d, "ClientSettings"));
                }
                catch { }
            }
            return dirs;
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s.ToLowerInvariant()) h = h * 31 + c;
                return Math.Abs(h);
            }
        }

        private void WriteClientFlags()
        {
            var wanted = BuildFlags(_settings);
            var allManaged = wanted.Keys.ToList();
            foreach (var dir in GetClientSettingsDirs())
            {
                try
                {
                    string file = Path.Combine(dir, "ClientAppSettings.json");
                    string backupFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "flagbackup_" + StableHash(dir) + ".json");
                    var merged = new Dictionary<string, object>();
                    if (File.Exists(file))
                    {
                        try { var old = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(file, Encoding.UTF8)); if (old != null) foreach (var kv in old) merged[kv.Key] = kv.Value; } catch { }
                    }
                    var backup = new Dictionary<string, object>();
                    if (File.Exists(backupFile))
                    {
                        try { var b = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(backupFile, Encoding.UTF8)); if (b != null) foreach (var kv in b) backup[kv.Key] = kv.Value.ValueKind == JsonValueKind.Null ? null : (object)kv.Value; } catch { }
                    }
                    if (wanted.Count == 0 && backup.Count == 0 && !File.Exists(file)) continue;
                    var keys = new HashSet<string>(allManaged);
                    foreach (var k in backup.Keys) keys.Add(k);
                    foreach (var key in keys)
                    {
                        if (wanted.ContainsKey(key))
                        {
                            if (!backup.ContainsKey(key)) { object ov; backup[key] = merged.TryGetValue(key, out ov) ? ov : null; }
                            merged[key] = wanted[key];
                        }
                        else if (backup.ContainsKey(key))
                        {
                            if (backup[key] == null) merged.Remove(key);
                            else merged[key] = backup[key];
                            backup.Remove(key);
                        }
                    }
                    var opts = new JsonSerializerOptions { WriteIndented = true };
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(file, JsonSerializer.Serialize(merged, opts), new UTF8Encoding(false));
                    File.WriteAllText(backupFile, JsonSerializer.Serialize(backup, opts), new UTF8Encoding(false));
                }
                catch { }
            }
        }

        private void WriteGameConfig()
        {
            WriteGlobalBasicSettings(); WriteClientFlags(); WriteAutoExecScript();
            _writtenClientSig = ClientConfigSig(_settings, false);
            _lastConfigWriteUtc = DateTime.UtcNow;
        }

        private async Task RestartRunningGamesAsync()
        {
            if (_restarting) return;
            var running = _accounts.Where(a => a.RobloxWindowHandle != IntPtr.Zero && IsWindow(a.RobloxWindowHandle)).ToList();
            if (running.Count == 0) return;
            _restarting = true;
            try
            {
                var prevActive = _activeAccount;
                UpdateStatus("Restart gier z nowymi ustawieniami...");
                foreach (var acc in running) { KillRobloxForAccount(acc); await Task.Delay(120); }   // po kolei: ~25 klientow D3D konczacych sie naraz to skok obciazenia sterownika grafiki
                await Task.Delay(1500);
                foreach (var acc in running)
                {
                    // przerwy miedzy startami i kontrole pamieci robi LaunchCoreAsync (bramka _launchGate)
                    try { await LaunchCoreAsync(acc); }
                    catch (ChallengeRequiredException) { NoteChallenge(acc); }
                    catch { }
                }
                var target = (prevActive != null && running.Contains(prevActive) && prevActive.RobloxWindowHandle != IntPtr.Zero) ? prevActive : running.FirstOrDefault(a => a.RobloxWindowHandle != IntPtr.Zero);
                if (target != null) ActivateAccountWindow(target);
                UpdateStatus("Gry zrestartowane.");
            }
            finally { _restarting = false; }
        }

        // Wyciszanie przez COM (sesje audio) potrafi chwilami blokowac - robimy to w tle, nie na watku UI (timer co 2 s przy 25 kontach).
        private void ApplyMute()
        {
            if (Interlocked.Exchange(ref _muteBusy, 1) == 1) { Interlocked.Exchange(ref _mutePending, 1); return; }   // trwa: powtorzymy po zakonczeniu
            Task.Run(() =>
            {
                try
                {
                    do { Interlocked.Exchange(ref _mutePending, 0); ApplyMuteCore(_settings.MuteSound); }
                    while (Interlocked.Exchange(ref _mutePending, 0) == 1);
                }
                catch { }
                finally { Interlocked.Exchange(ref _muteBusy, 0); }
                if (Interlocked.Exchange(ref _mutePending, 0) == 1) { try { BeginInvoke((Action)ApplyMute); } catch { } }
            });
        }

        private void ApplyMuteCore(bool mute)
        {
            var pids = new HashSet<int>();
            foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta")) { pids.Add(p.Id); p.Dispose(); }
            if (pids.Count == 0) { _muteSig = ""; return; }

            string sig = mute + ":" + string.Join(",", pids.OrderBy(x => x));
            DateTime now = DateTime.UtcNow;
            if (sig != _muteSig) { _muteSig = sig; _muteBurstUntil = now.AddSeconds(15); }   // nowy proces: przez chwile sprawdzamy czesto (sesja audio powstaje z opoznieniem)
            else if (now > _muteBurstUntil && (now - _muteLastRun).TotalSeconds < 12) return;
            _muteLastRun = now;
            AudioMuter.SetMute(pids, mute);
        }

        // === ZMIENIONE: priorytet + limity CPU / rdzenie / EcoQoS / priorytet pamieci ===
        // Co 3 s przy ~25 kontach: proces sprawdzamy tanio (IsLiveRobloxPid, bez zrzutu listy procesow), a limiter i priorytet ruszamy tylko gdy cos sie zmienilo (albo co ~30 s).
        private void ApplyPriorities()
        {
            var live = new HashSet<int>();
            bool potato = _settings.PotatoGraphics;
            bool safe = potato && _settings.PotatoScriptSafe;   // potato bez Idle/EcoQoS: skrypty executora w procesie Robloxa nie sa glodzone
            DateTime now = DateTime.UtcNow;
            foreach (var acc in _accounts)
            {
                int pid = acc.RobloxPid;
                if (pid <= 0) continue;
                try
                {
                    if (!IsLiveRobloxPid(pid)) continue;
                    live.Add(pid);
                    bool active = acc == _activeAccount;
                    // potato: duze okno jest ukryte, wiec zadne konto nie jest "na wierzchu" - wszystkie liczymy jak tlo
                    bool bg = !active || potato;

                    ProcessPriorityClass want = ProcessPriorityClass.Normal;
                    if (potato) want = safe ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Idle;
                    else if (_settings.OptimizeCpu && !active) want = ProcessPriorityClass.BelowNormal;

                    int capPct = bg ? _settings.BackgroundCpuCapPercent : _settings.ActiveCpuCapPercent;
                    if (potato && capPct <= 0) capPct = PotatoDefaultCpuCap;   // potato zawsze ma jakis limit CPU
                    int cores = bg ? _settings.BackgroundCores : 0;
                    bool eco = bg && (_settings.EcoQosBackground || (potato && !safe));   // ostry potato = zawsze tryb oszczedzania energii (EcoQoS)
                    bool mem = bg && (_settings.AutoTrim || potato);                       // potato = zawsze niski priorytet pamieci

                    AppliedPrio prev;
                    if (_prioCache.TryGetValue(pid, out prev) && prev.Cap == capPct && prev.Cores == cores && prev.Eco == eco && prev.Mem == mem
                        && prev.Prio == want && (now - prev.At).TotalSeconds < PrioRefreshSeconds) continue;

                    using (var p = Process.GetProcessById(pid))
                    {
                        if (p.HasExited) continue;
                        try { if (p.PriorityClass != want) p.PriorityClass = want; } catch { }
                        _limiter.Apply(p, capPct, cores, eco, mem);
                    }
                    _prioCache[pid] = new AppliedPrio { Cap = capPct, Cores = cores, Eco = eco, Mem = mem, Prio = want, At = now };
                }
                catch { }
            }
            _limiter.Prune(live);
            foreach (int dead in _prioCache.Keys.Where(k => !live.Contains(k)).ToList()) _prioCache.Remove(dead);
            string problem = _limiter.TakeProblem();
            if (problem != null) UpdateStatus(problem);
        }

        private void RefreshAccountList()
        {
            _accountsList.SuspendLayout();
            var oldRows = _accountsList.Controls.Cast<Control>().ToList();
            _accountsList.Controls.Clear();
            foreach (var oldRow in oldRows) oldRow.Dispose();   // Clear() nie zwalnia kontrolek: bez tego uchwyty okien i GDI rosly przy kazdym odswiezeniu listy
            DateTime nowUtc = DateTime.UtcNow;
            foreach (var acc in _accounts) ComputeState(acc, nowUtc);
            foreach (var acc in _accounts)
            {
                var captured = acc;

                var row = new AccountRow();
                row.Width = 206;
                row.BackColor = Theme.SideBg;
                row.Margin = new Padding(0, 0, 0, 2);
                row.Title = string.IsNullOrEmpty(acc.Username) ? "Nieznane" : acc.Username;
                row.Tag = captured;
                row.SubText = StateShort(captured) ?? ("ID: " + (acc.UserId ?? "?"));
                row.Dot = StateColor(captured.State);

                row.CloseClicked += (s, e) => CloseAccountSession(captured);
                row.SettingsClicked += (s, e) => OpenAccountSettings(captured);
                row.RowClicked += (s, e) => LaunchOrActivate(captured);

                _accountsList.Controls.Add(row);
            }
            _accountsList.ResumeLayout();
            UpdateHeader();
        }


        // ========== CPU i RAM per konto (zakladka Konta) ==========
        private int ResolveRobloxPid(Account acc)
        {
            int pid = acc.RobloxPid;
            if (acc.RobloxWindowHandle != IntPtr.Zero && IsWindow(acc.RobloxWindowHandle))
            {
                int wpid;
                GetWindowThreadProcessId(acc.RobloxWindowHandle, out wpid);
                if (wpid > 0) pid = wpid;
            }
            return pid;
        }

        private void RefreshUsage()
        {
            if (_page != "accounts" || _panelMinimized || _pAccounts == null || !_pAccounts.Visible) return;
            if (Interlocked.Exchange(ref _usageBusy, 1) == 1) return;

            var targets = new List<KeyValuePair<Account, int>>();
            foreach (var acc in _accounts)
                targets.Add(new KeyValuePair<Account, int>(acc, IsAccRunning(acc) || acc.RobloxPid > 0 ? ResolveRobloxPid(acc) : 0));

            Task.Run(() =>
            {
                var results = new List<Tuple<Account, double, long>>();
                try
                {
                    var alive = new HashSet<int>();
                    foreach (var t in targets)
                    {
                        double cpu = -1; long ram = -1;
                        if (t.Value > 0)
                        {
                            alive.Add(t.Value);
                            SampleRobloxUsage(t.Value, out cpu, out ram);
                        }
                        results.Add(Tuple.Create(t.Key, cpu, ram));
                    }
                    foreach (int stale in _uiCpuSamples.Keys.Where(k => !alive.Contains(k)).ToList())
                        _uiCpuSamples.Remove(stale);
                }
                catch { }

                try
                {
                    if (IsHandleCreated && !IsDisposed)
                        BeginInvoke(new Action(() =>
                        {
                            foreach (var r in results) { r.Item1.CpuPercent = r.Item2; r.Item1.RamBytes = r.Item3; }
                            if (_accGrid != null) _accGrid.Invalidate();
                        }));
                }
                catch { }
                finally { Interlocked.Exchange(ref _usageBusy, 0); }
            });
        }

        private void SampleRobloxUsage(int pid, out double cpuPercent, out long ramBytes)
        {
            cpuPercent = -1; ramBytes = -1;
            try
            {
                using (var p = Process.GetProcessById(pid))
                {
                    if (p.HasExited || !IsLiveRobloxPid(pid)) return;

                    long priv = -1;
                    try { priv = GetPrivateWorkingSetBytes(p); } catch { }
                    if (priv < 0) { p.Refresh(); priv = p.WorkingSet64; } // gdy QueryWorkingSet jest zablokowane: zwykly working set
                    ramBytes = priv;

                    DateTime now = DateTime.UtcNow;
                    TimeSpan total = p.TotalProcessorTime;
                    (DateTime Time, TimeSpan Cpu) prev;
                    if (_uiCpuSamples.TryGetValue(pid, out prev))
                    {
                        double wallMs = (now - prev.Time).TotalMilliseconds;
                        double cpuMs = (total - prev.Cpu).TotalMilliseconds;
                        if (wallMs >= 250 && wallMs <= 15000 && cpuMs >= 0) // stary pomiar (np. po powrocie na zakladke) pomijamy
                            cpuPercent = Math.Min(999d, 100d * cpuMs / (wallMs * Math.Max(1, Environment.ProcessorCount)));
                    }
                    _uiCpuSamples[pid] = (now, total);
                }
            }
            catch { }
        }

        // zamkniecie sesji konta (X przy koncie)
        private void CloseAccountSession(Account captured)
        {
            if (captured.RobloxPid > 0 || (captured.RobloxWindowHandle != IntPtr.Zero && IsWindow(captured.RobloxWindowHandle)))
            {
                KillRobloxForAccount(captured);
                RefreshAccountList();
            }
        }

        // klik w konto: pokaz okno gry albo uruchom
        private async void LaunchOrActivate(Account captured)
        {
            ShowPage("clients");
            if (captured.RobloxWindowHandle != IntPtr.Zero && IsWindow(captured.RobloxWindowHandle))
                ActivateAccountWindow(captured);
            else
                await LaunchAccountAsync(captured);
        }

        // ustawienia pojedynczego konta (kolko zebate)
        private async void OpenAccountSettings(Account captured)
        {
            using (var dialog = new AccountSettingsDialog(captured))
            {
                var result = dialog.ShowDialog(this);
                if (dialog.DeleteRequested || result == DialogResult.Abort)
                {
                    KillRobloxForAccount(captured);
                    _accounts.Remove(captured);
                    if (_activeAccount == captured) { _activeAccount = null; _lblNoGame.Visible = true; }
                    SaveAccounts(); RefreshAccountList();
                    UpdateStatus("Usunięto konto: " + captured.Username);
                }
                else if (result == DialogResult.OK || result == DialogResult.Yes)
                {
                    captured.ServerJobId = dialog.ServerJobId ?? "";
                    if (!string.IsNullOrWhiteSpace(dialog.NewCookie))
                    {
                        try
                        {
                            UserInfo info = await GetUserInfo(dialog.NewCookie);
                            captured.Cookie = dialog.NewCookie;
                            captured.Username = info.Username;
                            captured.UserId = info.UserId;
                            UpdateStatus("Zaktualizowano cookie: " + info.Username);
                        }
                        catch (Exception ex)
                        {
                            AppDialog.Ask(this, "Błąd", "Nie zaktualizowano cookie: " + ex.Message, "OK");
                        }
                    }
                    SaveAccounts();
                    if (result == DialogResult.Yes) await RejoinAccountAsync(captured);
                    RefreshAccountList();
                }
            }
        }

        // ===== Kolejka Join all / Rejoin all: nastepne konto rusza dopiero, gdy poprzednie dolaczylo do serwera =====
        private bool _queueRunning;
        private const int JoinConfirmMinMs = 8000;       // tyle minimum czekamy po pojawieniu sie okna (stara obecnosc "w grze" nie moze zaliczyc dolaczenia)
        private const int JoinConfirmPollMs = 3000;      // co ile pytamy o obecnosc
        private const int JoinConfirmTimeoutMs = 120000; // po tym czasie lecimy dalej bez potwierdzenia
        private const int JoinConfirmFallbackMs = 20000; // gdy API obecnosci nie odpowiada, tyle czekamy i lecimy dalej

        // userPresenceType z API obecnosci dla konta (0 offline, 1 online, 2 w grze); -1 = nie udalo sie odczytac
        private async Task<int> GetPresenceTypeAsync(Account acc)
        {
            long uid;
            if (!long.TryParse(acc.UserId, out uid)) { PresenceFailed(acc, 60); return -1; }
            try
            {
                string cleanCookie = CleanCookie(acc.Cookie);
                string body = JsonSerializer.Serialize(new Dictionary<string, object> { { "userIds", new List<long> { uid } } });
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    using (var req = new HttpRequestMessage(HttpMethod.Post, "https://presence.roblox.com/v1/presence/users"))
                    {
                        req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                        req.Headers.Add("Referer", "https://www.roblox.com/");
                        if (acc.Csrf != null) req.Headers.Add("X-CSRF-TOKEN", acc.Csrf);   // token zapamietany z poprzedniego zapytania: o polowe mniej ruchu
                        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                        using (var resp = await _http.SendAsync(req))
                        {
                            if ((int)resp.StatusCode == 403 && resp.Headers.Contains("X-CSRF-TOKEN"))
                            {
                                acc.Csrf = string.Join("", resp.Headers.GetValues("X-CSRF-TOKEN"));
                                continue;
                            }
                            if ((int)resp.StatusCode == 429) { PresenceFailed(acc, 30); return -1; }   // limit zapytan: odpuszczamy to konto na chwile
                            if (!resp.IsSuccessStatusCode) { PresenceFailed(acc, PresenceFastSec); return -1; }
                            string json = await resp.Content.ReadAsStringAsync();
                            using (var doc = JsonDocument.Parse(json))
                            {
                                if (!doc.RootElement.TryGetProperty("userPresences", out var arr)) { PresenceFailed(acc, PresenceFastSec); return -1; }
                                foreach (var item in arr.EnumerateArray())
                                    if (item.TryGetProperty("userPresenceType", out var p) && p.ValueKind == JsonValueKind.Number)
                                    {
                                        int type = p.GetInt32();
                                        PresenceOk(acc, type);
                                        return type;
                                    }
                                PresenceFailed(acc, PresenceFastSec);
                                return -1;
                            }
                        }
                    }
                }
            }
            catch { }
            PresenceFailed(acc, PresenceFastSec);
            return -1;
        }

        // Czeka az konto dolaczy do serwera (obecnosc "w grze" dwa razy z rzedu) albo skonczy sie czas / zniknie okno gry.
        private async Task<bool> WaitUntilJoinedAsync(Account acc, string label)
        {
            var sw = Stopwatch.StartNew();
            int streak = 0, fails = 0;
            while (sw.ElapsedMilliseconds < JoinConfirmTimeoutMs)
            {
                await Task.Delay(JoinConfirmPollMs);

                if (acc.RobloxWindowHandle == IntPtr.Zero || !IsWindow(acc.RobloxWindowHandle))
                {
                    UpdateStatus(label + acc.Username + ": okno gry zniknęło, idę dalej.");
                    return false;
                }

                int type = await GetPresenceTypeAsync(acc);
                if (type < 0)
                {
                    fails++;
                    if (fails >= 3 && sw.ElapsedMilliseconds >= JoinConfirmFallbackMs)
                    {
                        UpdateStatus(label + acc.Username + ": brak odpowiedzi API obecności, idę dalej bez potwierdzenia.");
                        return false;
                    }
                    continue;
                }

                fails = 0;
                acc.PresenceType = type;
                if (type == 2 && sw.ElapsedMilliseconds >= JoinConfirmMinMs) streak++; else streak = 0;
                if (streak >= 2)
                {
                    UpdateStatus(label + acc.Username + " dołączył do serwera.");
                    RefreshAccountList();
                    return true;
                }
                UpdateStatus(label + "czekam, aż " + acc.Username + " dołączy do serwera... (" + (sw.ElapsedMilliseconds / 1000) + " s)");
            }
            UpdateStatus(label + acc.Username + ": nie potwierdzono dołączenia w " + (JoinConfirmTimeoutMs / 1000) + " s, idę dalej.");
            return false;
        }

        private async Task JoinAllAccountsAsync()
        {
            if (_accounts.Count == 0) { UpdateStatus("Brak kont do uruchomienia."); return; }
            if (_queueRunning) { UpdateStatus("Kolejka już działa – poczekaj, aż się skończy."); return; }
            _queueRunning = true;
            try
            {
                var list = _accounts.ToList();
                for (int i = 0; i < list.Count; i++)
                {
                    var acc = list[i];
                    if (TryRestoreAccountWindow(acc)) continue;

                    string label = "Kolejka " + (i + 1) + "/" + list.Count + ": ";
                    UpdateStatus(label + "uruchamianie " + acc.Username + "...");
                    bool ok = false;
                    try { ok = await LaunchCoreAsync(acc); }
                    catch (ChallengeRequiredException) { NoteChallenge(acc); }   // captcha: powiadomienie + zolta kropka, kolejka idzie dalej
                    catch (Exception ex) { UpdateStatus(label + acc.Username + ": " + ex.Message); }   // jeden zly cookie nie moze przerwac calej kolejki
                    if (ok)
                    {
                        ActivateAccountWindow(acc);
                        await WaitUntilJoinedAsync(acc, label);
                    }
                    else
                    {
                        UpdateStatus(label + "nie udało się uruchomić " + acc.Username + ".");
                        await Task.Delay(1500);
                    }
                }
                UpdateStatus("Join all zakończone.");
                RefreshAccountList();
            }
            finally { _queueRunning = false; }
        }

        private async Task RejoinAllAccountsAsync()
        {
            if (_accounts.Count == 0) { UpdateStatus("Brak kont do ponownego połączenia."); return; }
            if (_queueRunning) { UpdateStatus("Kolejka już działa – poczekaj, aż się skończy."); return; }
            _queueRunning = true;
            try
            {
                var list = _accounts.ToList();
                UpdateStatus("Ponowne łączenie wszystkich kont...");
                foreach (var acc in list) { KillRobloxForAccount(acc); await Task.Delay(120); }   // po kolei (patrz StopAllAccounts)
                _activeAccount = null; _lblNoGame.Visible = true; RefreshAccountList();
                await Task.Delay(1500);

                for (int i = 0; i < list.Count; i++)
                {
                    var acc = list[i];
                    string label = "Kolejka " + (i + 1) + "/" + list.Count + ": ";
                    UpdateStatus(label + "rejoin " + acc.Username + "...");
                    bool ok = false;
                    try { ok = await LaunchCoreAsync(acc); }
                    catch (ChallengeRequiredException) { NoteChallenge(acc); }
                    catch (Exception ex) { UpdateStatus(label + acc.Username + ": " + ex.Message); }
                    if (ok) await WaitUntilJoinedAsync(acc, label);
                    else await Task.Delay(1500);
                }
                UpdateStatus("Rejoin all zakończone.");
                RefreshAccountList();
            }
            finally { _queueRunning = false; }
        }

        private async void StopAllAccounts()
        {
            if (_stopping) return;
            _stopping = true;
            try
            {
                foreach (var acc in _accounts.ToList())
                {
                    KillRobloxForAccount(acc);
                    await Task.Delay(120);   // po kolei: zamykanie ~25 klientow D3D naraz to skok obciazenia sterownika grafiki
                }
            }
            finally { _stopping = false; }

            _activeAccount = null;
            _heldKeys.Clear();
            if (_lblNoGame != null) _lblNoGame.Visible = true;
            RefreshAccountList();
            UpdateStatus("Zatrzymano wszystkie uruchomione konta.");
        }

        private async Task RejoinAccountAsync(Account acc)
        {
            UpdateStatus("Ponowne łączenie: " + acc.Username + "...");
            KillRobloxForAccount(acc);
            if (_activeAccount == acc) { _activeAccount = null; _lblNoGame.Visible = true; }
            RefreshAccountList();
            await Task.Delay(1000);
            await LaunchAccountAsync(acc);
        }

        private Color GetPresenceColor(int type)
        {
            switch (type) { case 2: return Color.LimeGreen; case 1: return Color.Gold; default: return Color.IndianRed; }
        }

        private void KillRobloxForAccount(Account acc)
        {
            if (!string.IsNullOrEmpty(acc.ServerJobId))
                _usedJobIds.Remove(acc.ServerJobId);
            if (!string.IsNullOrEmpty(acc.AssignedJobId))
            {
                _usedJobIds.Remove(acc.AssignedJobId);
                acc.AssignedJobId = null;
            }

            if (acc.RobloxWindowHandle != IntPtr.Zero && IsWindow(acc.RobloxWindowHandle))
            {
                int pid; GetWindowThreadProcessId(acc.RobloxWindowHandle, out pid);
                if (pid > 0) { try { using (var kp = Process.GetProcessById(pid)) kp.Kill(); } catch { } }
            }
            else if (acc.RobloxPid > 0) { try { using (var kp = Process.GetProcessById(acc.RobloxPid)) kp.Kill(); } catch { } }

            acc.RobloxWindowHandle = IntPtr.Zero;
            acc.RobloxPid = 0;
            acc.LaunchTime = DateTime.MinValue;

            if (_activeAccount == acc) _activeAccount = null;
            acc.CaptchaSuspected = false; acc.WaitNotified = false; acc.PresenceType = 0; acc.PresenceAt = DateTime.MinValue;
            ComputeState(acc, DateTime.UtcNow);
            UpdateStatus("Zamknięto proces dla " + acc.Username);
        }

        private async void BtnAdd_Click(object sender, EventArgs e)
        {
            using (var dialog = new AddAccountForm())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string cookie = dialog.CookieValue;
                UpdateStatus("Pobieranie nicku...");
                try
                {
                    UserInfo info = await GetUserInfo(cookie);
                    var acc = new Account();
                    acc.Cookie = cookie; acc.Username = info.Username; acc.UserId = info.UserId; acc.PresenceType = 0;
                    _accounts.Add(acc); SaveAccounts(); RefreshAccountList();
                    UpdateStatus("Dodano: " + info.Username);
                }
                catch (Exception ex)
                {
                    AppDialog.Ask(this, "Błąd", "Błąd: " + ex.Message + "\n\nCookie może być wygasłe lub nieprawidłowe.", "OK");
                    UpdateStatus("Błąd dodawania.");
                }
            }
        }

        private static string CleanCookie(string cookie)
        {
            string c = cookie.Trim();
            if (c.StartsWith(".ROBLOSECURITY=", StringComparison.OrdinalIgnoreCase)) c = c.Substring(".ROBLOSECURITY=".Length);
            return c;
        }

        private async Task<UserInfo> GetUserInfo(string cookie)
        {
            string cleanCookie = CleanCookie(cookie);
            using (var handler = new HttpClientHandler { UseCookies = false })
            using (var client = new HttpClient(handler))
            {
                var req = new HttpRequestMessage(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated");
                req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                req.Headers.Add("Referer", "https://www.roblox.com/");
                req.Headers.Add("User-Agent", "Mozilla/5.0");
                var resp = await client.SendAsync(req);
                if (!resp.IsSuccessStatusCode) throw new Exception("Cookie odrzucone (kod " + (int)resp.StatusCode + ").");
                string json = await resp.Content.ReadAsStringAsync();
                using (var doc = JsonDocument.Parse(json))
                {
                    var info = new UserInfo();
                    info.Username = doc.RootElement.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : "?";
                    info.UserId = doc.RootElement.TryGetProperty("id", out var idProp) ? idProp.GetInt64().ToString() : "?";
                    return info;
                }
            }
        }

        private async Task<List<string>> GetPublicServersAsync(long placeId, string cookie)
        {
            var servers = new List<string>();
            string cleanCookie = CleanCookie(cookie);
            try
            {
                using (var handler = new HttpClientHandler { UseCookies = false })
                using (var client = new HttpClient(handler))
                {
                    string url = $"https://games.roblox.com/v1/games/{placeId}/servers/Public?sortOrder=Asc&limit=100&excludeFullGames=true";
                    var req = new HttpRequestMessage(HttpMethod.Get, url);
                    req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                    req.Headers.Add("User-Agent", "Mozilla/5.0");
                    var resp = await client.SendAsync(req);
                    if (!resp.IsSuccessStatusCode) return servers;
                    string json = await resp.Content.ReadAsStringAsync();
                    using (var doc = JsonDocument.Parse(json))
                    {
                        if (!doc.RootElement.TryGetProperty("data", out var dataArray)) return servers;
                        foreach (var s in dataArray.EnumerateArray())
                        {
                            string id = s.TryGetProperty("id", out var i) ? i.GetString() : null;
                            int playing = s.TryGetProperty("playing", out var p) ? p.GetInt32() : 0;
                            int max = s.TryGetProperty("maxPlayers", out var m) ? m.GetInt32() : 0;
                            if (!string.IsNullOrEmpty(id) && max > 0 && playing <= max - 2)
                            {
                                if (!_usedJobIds.Contains(id))
                                    servers.Add(id);
                            }
                        }
                    }
                }
            }
            catch { }
            return servers;
        }


        // Pobiera do ServerPoolMaxPages stron publicznych serwerow (limit=100, kursor nextPageCursor).
        private async Task<List<(string Id, int Playing, int Max)>> FetchServerPoolAsync(long placeId, string cookie)
        {
            var result = new List<(string Id, int Playing, int Max)>();
            string cleanCookie = CleanCookie(cookie);
            string cursor = null;
            using (var handler = new HttpClientHandler { UseCookies = false })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) })
            {
                for (int page = 0; page < ServerPoolMaxPages; page++)
                {
                    string url = $"https://games.roblox.com/v1/games/{placeId}/servers/Public?sortOrder=Asc&limit=100&excludeFullGames=true"
                                 + (cursor != null ? "&cursor=" + Uri.EscapeDataString(cursor) : "");
                    string json = null;
                    for (int attempt = 0; attempt < 3 && json == null; attempt++)
                    {
                        try
                        {
                            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                            {
                                req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                                req.Headers.Add("User-Agent", "Mozilla/5.0");
                                using (var resp = await client.SendAsync(req))
                                {
                                    if ((int)resp.StatusCode == 429) { await Task.Delay(2000 * (attempt + 1)); continue; }
                                    if (!resp.IsSuccessStatusCode) break;
                                    json = await resp.Content.ReadAsStringAsync();
                                }
                            }
                        }
                        catch { break; }
                    }
                    if (json == null) break;

                    string next = null;
                    try
                    {
                        using (var doc = JsonDocument.Parse(json))
                        {
                            if (doc.RootElement.TryGetProperty("data", out var data))
                            {
                                foreach (var sv in data.EnumerateArray())
                                {
                                    string id = sv.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() : null;
                                    int playing = sv.TryGetProperty("playing", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0;
                                    int max = sv.TryGetProperty("maxPlayers", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : 0;
                                    if (!string.IsNullOrEmpty(id) && max > 0 && playing < max)
                                        result.Add((id, playing, max));
                                }
                            }
                            if (doc.RootElement.TryGetProperty("nextPageCursor", out var nc) && nc.ValueKind == JsonValueKind.String)
                                next = nc.GetString();
                        }
                    }
                    catch { break; }

                    if (string.IsNullOrEmpty(next)) break;
                    cursor = next;
                    await Task.Delay(350); // odstep miedzy stronami, zeby nie dostac 429
                }
            }
            return result;
        }

        // Zwraca JobId serwera, na ktorym nie siedzi zadne inne konto panelu; null gdy puli nie da sie zbudowac.
        private async Task<string> TakeUniqueServerAsync(long placeId, string cookie)
        {
            await _poolLock.WaitAsync();
            try
            {
                _serverPool.RemoveAll(x => _usedJobIds.Contains(x.Id));
                bool stale = _serverPoolPlace != placeId || (DateTime.UtcNow - _serverPoolTime).TotalSeconds > ServerPoolMaxAgeSeconds;
                if (_serverPool.Count == 0 || stale)
                {
                    UpdateStatus("Pobieranie listy serwerów...");
                    var fresh = await FetchServerPoolAsync(placeId, cookie);
                    fresh.RemoveAll(x => _usedJobIds.Contains(x.Id));
                    _serverPool.Clear();
                    _serverPool.AddRange(fresh);
                    _serverPoolPlace = placeId;
                    _serverPoolTime = DateTime.UtcNow;
                    UpdateStatus("Pula serwerów: " + _serverPool.Count + ".");
                }
                if (_serverPool.Count == 0) return null;

                // wolimy serwery z co najmniej 2 wolnymi miejscami, zeby dolaczenie sie nie wywrocilo na pelnym serwerze
                var roomy = _serverPool.Where(x => x.Max - x.Playing >= 2).ToList();
                var source = roomy.Count > 0 ? roomy : _serverPool;
                var pick = source[_rnd.Next(source.Count)];
                _serverPool.RemoveAll(x => x.Id == pick.Id);
                _usedJobIds.Add(pick.Id);
                return pick.Id;
            }
            finally { _poolLock.Release(); }
        }

        private ProcessStartInfo BuildLaunchPsi(string uri) => new ProcessStartInfo { FileName = BloxstrapPath, Arguments = uri, UseShellExecute = true };

        private async Task<string> BuildLaunchUriAsync(Account acc)
        {
            string ticket = await GetAuthTicket(acc.Cookie);
            if (string.IsNullOrEmpty(ticket)) throw new Exception("Nieprawidłowe cookie.");
            long placeId = _settings.DefaultPlaceId;
            long btid = 55393295400 + _rnd.Next(1, 10000);
            long lt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // kolejnosc: JobId ustawiony na koncie > tryb "inny serwer na konto" > globalny JobId z ustawien
            string jobId = (acc.ServerJobId ?? "").Trim();
            if (jobId.Length == 0 && _settings.UniqueServerPerAccount)
            {
                if (!string.IsNullOrEmpty(acc.AssignedJobId)) { _usedJobIds.Remove(acc.AssignedJobId); acc.AssignedJobId = null; }
                string picked = await TakeUniqueServerAsync(placeId, acc.Cookie);
                if (picked != null) { jobId = picked; acc.AssignedJobId = picked; }
                else UpdateStatus("Brak wolnego serwera w puli, " + acc.Username + " dołącza na domyślny serwer.");
            }
            else if (jobId.Length == 0)
                jobId = (_settings.ServerJobId ?? "").Trim();

            if (!string.IsNullOrEmpty(jobId))
                _usedJobIds.Add(jobId);

            string pl;
            if (!string.IsNullOrEmpty(jobId))
                pl = "https://www.roblox.com/Game/PlaceLauncher.ashx?request=RequestGameJob&browserTrackerId=" + btid + "&placeId=" + placeId + "&gameId=" + jobId + "&isPlayTogetherGame=false";
            else
                pl = "https://www.roblox.com/Game/PlaceLauncher.ashx?request=RequestGame&browserTrackerId=" + btid + "&placeId=" + placeId + "&isPlayTogetherGame=false";

            return "roblox-player:1+launchmode:play+gameinfo:" + ticket + "+launchtime:" + lt + "+placelauncherurl:" + Uri.EscapeDataString(pl) + "+browsertrackerid:" + btid + "+robloxLocale:pl_pl+gameLocale:pl_pl+channel:+LaunchExp:InApp";
        }

        private bool TryRestoreAccountWindow(Account acc)
        {
            if (acc.RobloxWindowHandle != IntPtr.Zero && IsWindow(acc.RobloxWindowHandle)) return true;
            if (acc.RobloxPid <= 0) return false;
            try
            {
                using (var proc = Process.GetProcessById(acc.RobloxPid))
                {
                    if (proc.HasExited) { acc.RobloxPid = 0; return false; }
                    IntPtr handle = proc.MainWindowHandle;
                    if (handle != IntPtr.Zero && IsWindow(handle))
                    {
                        acc.RobloxWindowHandle = handle;
                        EmbedWindow(handle);
                        return true;
                    }
                }
            }
            catch { acc.RobloxPid = 0; }
            return false;
        }

        private async Task<bool> LaunchCoreAsync(Account acc)
        {
            if (TryRestoreAccountWindow(acc)) return true;
            // Jeden start klienta naraz + przerwa + kontrola pamieci: ~25 klientow ladujacych sie jednoczesnie to skok CPU / GPU / RAM,
            // ktory przy slabszym sprzecie konczy sie zawieszeniem calego systemu.
            await _launchGate.WaitAsync();
            bool started = false;
            try
            {
                if (TryRestoreAccountWindow(acc)) return true;   // okno moglo powstac, gdy stalismy w kolejce
                if (!await WaitForLaunchBudgetAsync(acc)) return false;

                acc.ChallengePending = false; acc.CaptchaSuspected = false; acc.WaitNotified = false; acc.EverOnline = false;
                WriteGameConfigIfStale(); _robloxHostPanel.Visible = true;
                string uri = await BuildLaunchUriAsync(acc);
                var beforeIds = SnapshotRobloxPids();
                started = true;
                using (Process.Start(BuildLaunchPsi(uri))) { }
                acc.RobloxWindowHandle = await WaitForNewRobloxWindowAsync(beforeIds, 60000, acc);
                if (acc.RobloxWindowHandle == IntPtr.Zero) return false;

                acc.LaunchTime = DateTime.Now;
                acc.PresenceType = 0; acc.PresenceAt = DateTime.MinValue; acc.NextPresenceAt = DateTime.MinValue; acc.PresenceFails = 0;   // stara obecnosc "w grze" nie moze dac zielonej kropki
                EmbedWindow(acc.RobloxWindowHandle); ApplyMute();
                UpdateAccountStates();
                return true;
            }
            finally
            {
                if (started) _lastLaunchEndUtc = DateTime.UtcNow;
                _launchGate.Release();
            }
        }

        private async Task LaunchAccountAsync(Account acc)
        {
            UpdateStatus("Uruchamianie " + acc.Username + "...");
            try
            {
                if (await LaunchCoreAsync(acc)) { ActivateAccountWindow(acc); UpdateStatus("Uruchomiono: " + acc.Username); }
                else UpdateStatus("Nie wykryto okna Robloxa dla " + acc.Username);
                RefreshAccountList();
            }
            catch (ChallengeRequiredException) { NoteChallenge(acc); RefreshAccountList(); }   // captcha: zolta kropka + powiadomienie zamiast okna bledu
            catch (Exception ex) { AppDialog.Ask(this, "Błąd", "Błąd dla " + acc.Username + ": " + ex.Message, "OK"); }
        }

        private async Task<IntPtr> WaitForNewRobloxWindowAsync(HashSet<int> beforeIds, int timeoutMs, Account acc)
        {
            int elapsed = 0;
            while (elapsed < timeoutMs)
            {
                var procs = Process.GetProcessesByName("RobloxPlayerBeta");
                IntPtr found = IntPtr.Zero;
                try
                {
                    foreach (var p in procs)
                    {
                        if (found != IntPtr.Zero || beforeIds.Contains(p.Id)) continue;
                        try
                        {
                            IntPtr mw = p.MainWindowHandle;
                            if (mw != IntPtr.Zero && IsWindowVisible(mw)) { acc.RobloxPid = p.Id; found = mw; }
                        }
                        catch { }
                    }
                }
                finally { foreach (var p in procs) p.Dispose(); }   // dawniej obiekty Process z kazdej petli 500 ms nie byly zwalniane
                if (found != IntPtr.Zero) return found;
                await Task.Delay(500); elapsed += 500;
            }
            return IntPtr.Zero;
        }

        private async Task<string> GetAuthTicket(string cookie)
        {
            string cleanCookie = CleanCookie(cookie);
            string csrf = null;
            using (var r1req = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/"))
            {
                r1req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                r1req.Headers.Add("Referer", "https://www.roblox.com/");
                r1req.Content = new StringContent("");
                using (var r1 = await _http.SendAsync(r1req))
                    if (r1.Headers.Contains("X-CSRF-TOKEN")) csrf = string.Join("", r1.Headers.GetValues("X-CSRF-TOKEN"));
            }
            if (string.IsNullOrEmpty(csrf)) throw new Exception("Nie udało się pobrać CSRF (cookie nieprawidłowe?).");
            using (var r2req = new HttpRequestMessage(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket/"))
            {
                r2req.Headers.Add("Cookie", ".ROBLOSECURITY=" + cleanCookie);
                r2req.Headers.Add("X-CSRF-TOKEN", csrf);
                r2req.Headers.Add("Referer", "https://www.roblox.com/");
                r2req.Content = new StringContent("");
                using (var r2 = await _http.SendAsync(r2req))
                {
                    if (r2.Headers.Contains("rbx-authentication-ticket")) return string.Join("", r2.Headers.GetValues("rbx-authentication-ticket"));
                    // 403 z naglowkami rblx-challenge-* (albo "challenge"/"captcha" w tresci) = Roblox chce captche / weryfikacje, zanim wyda bilet.
                    // NIEZWERYFIKOWANE na zywym Robloxie - rozpoznajemy po prefiksie naglowka, bo nie mam pelnej listy nazw.
                    bool challenge = (int)r2.StatusCode == 403 && HasChallengeHeaders(r2);
                    if (!challenge && (int)r2.StatusCode == 403)
                    {
                        string bodyText = "";
                        try { bodyText = await r2.Content.ReadAsStringAsync(); } catch { }
                        challenge = bodyText.IndexOf("challenge", StringComparison.OrdinalIgnoreCase) >= 0 || bodyText.IndexOf("captcha", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                    if (challenge) throw new ChallengeRequiredException("Roblox wymaga captchy / weryfikacji.");
                    throw new Exception("Nie udało się pobrać biletu. Kod: " + r2.StatusCode);
                }
            }
        }

        // Zastepuje dawne anonimowe zapytanie o obecnosc co 30 s (ono wymagalo logowania i po kazdej odpowiedzi przebudowywalo cala liste kont).
        // Teraz: ciasteczkiem konta, tylko konta z uruchomionym oknem i tylko gdy "maja termin" (zolte co kilka sekund, zielone rzadko), max 3 zapytania naraz.
        private async Task CheckAllPresenceAsync()
        {
            if (Interlocked.Exchange(ref _stateBusy, 1) == 1) { UpdateAccountStates(); return; }
            try
            {
                DateTime nowUtc = DateTime.UtcNow;
                var due = new List<Account>();
                foreach (var acc in _accounts.ToList())
                    if (IsAccRunning(acc) && nowUtc >= acc.NextPresenceAt) due.Add(acc);

                if (due.Count > 0)
                {
                    var tasks = due.Select(async a =>
                    {
                        await _presenceGate.WaitAsync();
                        try { await GetPresenceTypeAsync(a); }
                        catch { }
                        finally { _presenceGate.Release(); }
                    }).ToList();
                    await Task.WhenAll(tasks);
                }
                ScanCaptchaWindows();
            }
            catch { }
            finally { Interlocked.Exchange(ref _stateBusy, 0); }
            UpdateAccountStates();
        }

        // ========== DISCORD WEBHOOK ==========
        private void LoadDiscordMessageState(string webhook)
        {
            using (var sha = SHA256.Create())
                _discordWebhookFingerprint = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(webhook)));

            _discordMessageId = null;
            try
            {
                if (!File.Exists(DiscordMessageStateFile)) return;
                var state = JsonSerializer.Deserialize<DiscordWebhookState>(File.ReadAllText(DiscordMessageStateFile, Encoding.UTF8));
                if (state != null && state.WebhookFingerprint == _discordWebhookFingerprint)
                    _discordMessageId = state.MessageId;
            }
            catch { _discordMessageId = null; }
        }

        private void SaveDiscordMessageState()
        {
            try
            {
                var state = new DiscordWebhookState
                {
                    WebhookFingerprint = _discordWebhookFingerprint,
                    MessageId = _discordMessageId
                };
                string stateDirectory = Path.GetDirectoryName(DiscordMessageStateFile);
                if (!string.IsNullOrEmpty(stateDirectory)) Directory.CreateDirectory(stateDirectory);
                File.WriteAllText(DiscordMessageStateFile, JsonSerializer.Serialize(state), new UTF8Encoding(false));
            }
            catch { }
        }

        // szybki odczyt prywatnego working setu (jedno wywolanie zamiast przegladania wszystkich stron procesu)
        [StructLayout(LayoutKind.Sequential)]
        private struct ProcMemCountersEx2
        {
            public uint cb; public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage,
                           QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage,
                           PrivateUsage, PrivateWorkingSetSize;
            public ulong SharedCommitUsage;
        }
        [DllImport("psapi.dll", EntryPoint = "GetProcessMemoryInfo", SetLastError = true)]
        private static extern bool GetProcessMemoryInfoEx2(IntPtr hProcess, ref ProcMemCountersEx2 counters, uint cb);
        private static bool _fastPwsBroken;

        private static long TryGetPrivateWorkingSetFast(Process process)
        {
            if (_fastPwsBroken) return -1;
            try
            {
                var c = new ProcMemCountersEx2();
                c.cb = (uint)Marshal.SizeOf(typeof(ProcMemCountersEx2));
                if (!GetProcessMemoryInfoEx2(process.Handle, ref c, c.cb)) return -1;
                long v = unchecked((long)c.PrivateWorkingSetSize.ToUInt64());
                if (v > 0) return v;
                _fastPwsBroken = true;   // system nie wypelnia tego pola - zostajemy przy starej metodzie
                return -1;
            }
            catch (EntryPointNotFoundException) { _fastPwsBroken = true; return -1; }
            catch { return -1; }
        }

        private long GetPrivateWorkingSetBytes(Process process)
        {
            long fast = TryGetPrivateWorkingSetFast(process);
            if (fast >= 0) return fast;

            const int ErrorBadLength = 24;
            long pageSize = Environment.SystemPageSize;
            long capacity = Math.Max(4096L, process.WorkingSet64 / pageSize + 4096L);

            for (int attempt = 0; attempt < 6; attempt++)
            {
                long bufferLength = IntPtr.Size + capacity * IntPtr.Size;
                if (bufferLength > int.MaxValue) return -1;

                IntPtr buffer = Marshal.AllocHGlobal((int)bufferLength);
                try
                {
                    if (QueryWorkingSet(process.Handle, buffer, (int)bufferLength))
                    {
                        ulong entryCount = IntPtr.Size == 8
                            ? unchecked((ulong)Marshal.ReadInt64(buffer))
                            : unchecked((uint)Marshal.ReadInt32(buffer));

                        if (entryCount > (ulong)capacity)
                        {
                            capacity = (long)entryCount + 4096L;
                            continue;
                        }

                        const ulong SharedPageMask = 1UL << 8;
                        long privatePages = 0;

                        if (IntPtr.Size == 8)
                        {
                            // kopiowanie porcjami zamiast ReadInt64 na kazda strone (duzo mniej CPU, bez duzych tablic)
                            long[] tmp = new long[8192];
                            long done = 0, total = unchecked((long)entryCount);
                            while (done < total)
                            {
                                int cnt = (int)Math.Min(tmp.Length, total - done);
                                Marshal.Copy(IntPtr.Add(buffer, checked(IntPtr.Size + (int)(done * 8))), tmp, 0, cnt);
                                for (int k = 0; k < cnt; k++)
                                    if ((unchecked((ulong)tmp[k]) & SharedPageMask) == 0) privatePages++;
                                done += cnt;
                            }
                        }
                        else
                        {
                            for (ulong i = 0; i < entryCount; i++)
                            {
                                int offset = checked(IntPtr.Size + checked((int)i * IntPtr.Size));
                                ulong flags = unchecked((uint)Marshal.ReadInt32(buffer, offset));
                                if ((flags & SharedPageMask) == 0)
                                    privatePages++;
                            }
                        }

                        return privatePages * pageSize;
                    }

                    if (Marshal.GetLastWin32Error() != ErrorBadLength)
                        return -1;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }

                capacity *= 2;
            }

            return -1;
        }

        private void GetRobloxUsage(Account acc, out string ram, out string processor)
        {
            ram = "-";
            processor = "-";
            try
            {
                int processId = acc.RobloxPid;

                if (acc.RobloxWindowHandle != IntPtr.Zero && IsWindow(acc.RobloxWindowHandle))
                {
                    int windowProcessId;
                    GetWindowThreadProcessId(acc.RobloxWindowHandle, out windowProcessId);
                    if (windowProcessId > 0) processId = windowProcessId;
                }

                if (processId <= 0) return;

                using (var process = Process.GetProcessById(processId))
                {
                    if (process.HasExited || !IsLiveRobloxPid(processId)) return;

                    process.Refresh();
                    acc.RobloxPid = process.Id;

                    long privateWorkingSetBytes = GetPrivateWorkingSetBytes(process);
                    if (privateWorkingSetBytes >= 0)
                        ram = $"{privateWorkingSetBytes / (1024d * 1024d):0.0} MB";

                    DateTime now = DateTime.UtcNow;
                    TimeSpan total = process.TotalProcessorTime;
                    (DateTime Time, TimeSpan Cpu) previous;
                    if (_cpuSamples.TryGetValue(process.Id, out previous))
                    {
                        double wallMs = (now - previous.Time).TotalMilliseconds;
                        double cpuMs = (total - previous.Cpu).TotalMilliseconds;
                        if (wallMs >= 250 && cpuMs >= 0)
                        {
                            double percent = 100d * cpuMs / (wallMs * Math.Max(1, Environment.ProcessorCount));
                            processor = Math.Min(999d, percent).ToString("0.0") + "%";
                        }
                    }
                    _cpuSamples[process.Id] = (now, total);
                }
            }
            catch { }
        }

        private static string FormatUptime(TimeSpan span)
        {
            if (span < TimeSpan.Zero) span = TimeSpan.Zero;
            if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{span.Minutes}m {span.Seconds}s";
        }

        private async Task SendDiscordStatusAsync(bool createNew = false)
        {
            string webhook = (_settings.DiscordWebhook ?? "").Trim();
            if (string.IsNullOrWhiteSpace(webhook)) return;
            if (_discordSendInProgress)
            {
                if (createNew) _discordForceNewPending = true;
                return;
            }
            _discordSendInProgress = true;

            try
            {
                using (var sha = SHA256.Create())
                {
                    string fingerprint = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(webhook)));
                    if (_discordWebhookFingerprint != fingerprint)
                        LoadDiscordMessageState(webhook);
                }

                var sb = new StringBuilder();
                sb.AppendLine($"**accounts** {EmojiAccounts}");
                sb.AppendLine();

                foreach (var acc in _accounts)
                {
                    bool isRunning = acc.RobloxWindowHandle != IntPtr.Zero && IsWindow(acc.RobloxWindowHandle);
                    string statusEmoji = isRunning ? EmojiOnline : EmojiOffline;
                    string uptime = "-";
                    string ram = "-";
                    string processor = "-";

                    if (isRunning)
                    {
                        if (acc.LaunchTime != DateTime.MinValue)
                            uptime = FormatUptime(DateTime.Now - acc.LaunchTime);

                        GetRobloxUsage(acc, out ram, out processor);
                    }

                    sb.AppendLine($"╭─ {acc.Username} {statusEmoji}");
                    sb.AppendLine($"╰─ {EmojiRamIcon} `{ram}` {EmojiChip} `{processor}` {EmojiTime} `{uptime}`");
                    sb.AppendLine();
                }

                string description = sb.ToString().TrimEnd();
                if (description.Length > 4000)
                    description = description.Substring(0, 3990) + "\n…";

                var now = DateTime.Now;
                var embed = new
                {
                    embeds = new[]
                    {
                        new
                        {
                            title = $"{EmojiChateau} chateau panel status",
                            description = description,
                            color = EmbedColor,
                            footer = new { text = $"ostatnia aktualizacja {now:HH:mm:ss}" }
                        }
                    }
                };

                string json = JsonSerializer.Serialize(embed);
                HttpClient client = _http;   // wspolny klient: bez nowego polaczenia TLS i gniazda co 45 s
                {
                    if (!createNew && !string.IsNullOrEmpty(_discordMessageId))
                    {
                        string editUrl = webhook.TrimEnd('/') + "/messages/" + Uri.EscapeDataString(_discordMessageId);
                        using (var request = new HttpRequestMessage(new HttpMethod("PATCH"), editUrl))
                        {
                            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                            using (var response = await client.SendAsync(request))
                            {
                                if (response.IsSuccessStatusCode) return;
                                return;
                            }
                        }
                    }

                    if (!createNew) return;

                    string separator = webhook.Contains("?") ? "&" : "?";
                    using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                    using (var response = await client.PostAsync(webhook + separator + "wait=true", content))
                    {
                        if (!response.IsSuccessStatusCode) return;
                        string responseJson = await response.Content.ReadAsStringAsync();
                        using (var doc = JsonDocument.Parse(responseJson))
                        {
                            if (doc.RootElement.TryGetProperty("id", out var id))
                            {
                                _discordMessageId = id.GetString();
                                SaveDiscordMessageState();
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                _discordSendInProgress = false;
                if (_discordForceNewPending)
                {
                    _discordForceNewPending = false;
                    var ignored = SendDiscordStatusAsync(true);
                }
            }
        }

        private void SetupTimers()
        {
            _presenceTimer = new System.Windows.Forms.Timer { Interval = 3000 };   // stan kropek + obecnosc (kto jest "w terminie" - patrz CheckAllPresenceAsync)
            _presenceTimer.Tick += async (s, e) => await CheckAllPresenceAsync();
            _presenceTimer.Start();

            _muteTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _muteTimer.Tick += (s, e) => { if (_settings.MuteSound) ApplyMute(); };
            _muteTimer.Start();

            // ZMIENIONE: tick dziala zawsze (tani), bo limiter musi tez COFAC limity po ich wylaczeniu.
            _priorityTimer = new System.Windows.Forms.Timer { Interval = 3000 };
            _priorityTimer.Tick += (s, e) => ApplyPriorities();
            _priorityTimer.Start();

            RestartTrimLoop();

            // === NAPRAWA: brak czarnego tla z napisem przy minimalizacji okna Robloxa ===
            // Okno Robloxa zostaje w panelu (jako WS_CHILD), minimalizacja zwija je do paska zadan.
            // Po przywroceniu wraca do panelu, a host (czarne tlo) jest zawsze pod spodem.
            _usageTimer = new System.Windows.Forms.Timer { Interval = 3000 };
            _usageTimer.Tick += (s, e) => RefreshUsage();
            _usageTimer.Start();

            _embedTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _embedTimer.Tick += (s, e) =>
            {
                foreach (var acc in _accounts)
                {
                    if (acc.RobloxPid <= 0) continue;
                    if (acc.RobloxWindowHandle == IntPtr.Zero || !IsWindow(acc.RobloxWindowHandle))
                    {
                        // proces zniknal (okno zamkniete / crash): czyscimy pid zamiast rzucac wyjatek co sekunde
                        if (!IsLiveRobloxPid(acc.RobloxPid)) { acc.RobloxWindowHandle = IntPtr.Zero; acc.RobloxPid = 0; continue; }
                        try
                        {
                            IntPtr h;
                            using (var proc = Process.GetProcessById(acc.RobloxPid)) h = proc.MainWindowHandle;
                            if (h != IntPtr.Zero && IsWindow(h)) { acc.RobloxWindowHandle = h; }
                            else continue;
                        }
                        catch { acc.RobloxWindowHandle = IntPtr.Zero; continue; }
                    }

                    // jesli okno wypadlo z hosta, osadz je z powrotem
                    if (GetParent(acc.RobloxWindowHandle) != _robloxHostPanel.Handle)
                    {
                        EmbedWindow(acc.RobloxWindowHandle);
                        if (acc == _activeAccount) ActivateAccountWindow(acc);
                    }
                    else if (acc == _activeAccount && !IsIconic(acc.RobloxWindowHandle) && _potatoForm == null) // w potato duze okno jest ukryte - nie dopasowujemy co sekunde
                    {
                        // jesli aktywne okno jest zminimalizowane, NIE ruszaj go.
                        // Jesli jest przywrocone, upewnij sie, ze wypelnia hosta.
                        FitGameWindow(acc.RobloxWindowHandle);
                    }

                    // potato / zminimalizowany panel / konto w tle: okno zaparkowane = brak renderowania
                    if (_potatoForm != null || _panelMinimized || (_activeAccount != null && acc != _activeAccount))
                    {
                        IntPtr hw = acc.RobloxWindowHandle;
                        if (IsWindow(hw) && (!IsIconic(hw) || IsWindowVisible(hw))) ParkWindow(hw);
                    }
                }

                // napis "ekran gry" pokazujemy TYLKO gdy nie ma aktywnego konta.
                // Przy zminimalizowanym oknie host jest pusty (czarne tlo) - bez napisu.
                if (_activeAccount == null)
                    _lblNoGame.Visible = true;
                else
                    _lblNoGame.Visible = false;

                // w potato / przy zminimalizowanym panelu nic nie dzieje sie na ekranie - sprawdzamy rzadziej (mniej wybudzen CPU)
                int wantMs = (_potatoForm != null || _panelMinimized) ? 3000 : 1000;
                if (_embedTimer.Interval != wantMs) _embedTimer.Interval = wantMs;
            };
            _embedTimer.Start();

            // zminimalizowany panel = odchudzamy jego pamiec (GC + przyciecie working setu) raz na minute
            _selfTrimTimer = new System.Windows.Forms.Timer { Interval = 60000 };
            _selfTrimTimer.Tick += (s, e) =>
            {
                if (!_panelMinimized) return;
                var ignoredSelf = Task.Run(() =>
                {
                    try { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); } catch { }
                    TrimSelfMemory();
                });
            };
            _selfTrimTimer.Start();

            _webhookTimer = new System.Windows.Forms.Timer { Interval = 45000 };
            _webhookTimer.Tick += async (s, e) => await SendDiscordStatusAsync();
            _webhookTimer.Start();
            var ignoredWebhookUpdate = SendDiscordStatusAsync();
        }


        [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);
        private string _lastFitWarning = "";

        // Dopasowuje okno Robloxa do hosta i sprawdza, czy rzeczywiscie sie miesci (Roblox potrafi wymusic wiekszy rozmiar).
        private void FitGameWindow(IntPtr h)
        {
            if (h == IntPtr.Zero || _robloxHostPanel == null || !IsWindow(h)) return;
            Size host = _robloxHostPanel.ClientSize;
            int w = Math.Max(0, host.Width - RobloxHostLeftInset);
            int ht = Math.Max(0, host.Height - RobloxHostBottomInset);

            // okno ma juz wlasciwe miejsce i rozmiar -> zero pracy (bez MoveWindow + przerysowania co sekunde)
            NativeRect cur;
            if (GetWindowRect(h, out cur))
            {
                Rectangle cr = _robloxHostPanel.RectangleToClient(Rectangle.FromLTRB(cur.Left, cur.Top, cur.Right, cur.Bottom));
                if (cr.X == RobloxHostLeftInset && cr.Y == 0 && cr.Width == w && cr.Height == ht) { _lastFitWarning = ""; return; }
            }
            MoveWindow(h, RobloxHostLeftInset, 0, w, ht, true);

            NativeRect rc;
            if (!GetWindowRect(h, out rc)) return;
            Rectangle r = _robloxHostPanel.RectangleToClient(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom));
            int overX = Math.Max(0, r.Right - host.Width);
            int overY = Math.Max(0, r.Bottom - host.Height);
            if (overX == 0 && overY == 0) { _lastFitWarning = ""; return; }

            MoveWindow(h, RobloxHostLeftInset, 0, Math.Max(0, w - overX), Math.Max(0, ht - overY), true);
            if (!GetWindowRect(h, out rc)) return;
            r = _robloxHostPanel.RectangleToClient(Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom));
            if (r.Bottom > host.Height || r.Right > host.Width)
            {
                string msg = "Okno Robloxa wymusza rozmiar " + r.Width + "x" + r.Height + ", host ma " + host.Width + "x" + host.Height + ".";
                if (msg != _lastFitWarning) { _lastFitWarning = msg; UpdateStatus(msg); }
            }
        }

        private void EmbedWindow(IntPtr childHandle)
        {
            SetParent(childHandle, _robloxHostPanel.Handle);

            int style = GetWindowLong(childHandle, GWL_STYLE);
            style &= ~WS_POPUP;
            style |= WS_CHILD | WS_VISIBLE
                   | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_THICKFRAME;
            SetWindowLong(childHandle, GWL_STYLE, style);

            int exStyle = GetWindowLong(childHandle, GWL_EXSTYLE);
            exStyle &= ~WS_EX_APPWINDOW;
            SetWindowLong(childHandle, GWL_EXSTYLE, exStyle);

            SetWindowPos(childHandle, IntPtr.Zero, 0, 0, 0, 0,
                SWP_FRAMECHANGED | SWP_NOZORDER | SWP_NOACTIVATE);

            FitGameWindow(childHandle);
        }

        private void ResizeActiveWindow()
        {
            if (_activeAccount != null && _activeAccount.RobloxWindowHandle != IntPtr.Zero && IsWindow(_activeAccount.RobloxWindowHandle))
                FitGameWindow(_activeAccount.RobloxWindowHandle);
        }

        // zaparkowane okno = zminimalizowane + ukryte: Roblox przestaje renderowac (ogromna oszczednosc CPU/GPU), a gra dalej dziala
        private void ParkWindow(IntPtr h)
        {
            if (h == IntPtr.Zero || !IsWindow(h)) return;
            if (ParkBackgroundWindows && !IsIconic(h)) ShowWindow(h, SW_MINIMIZE);
            ShowWindow(h, SW_HIDE);
        }

        private void ActivateAccountWindow(Account acc)
        {
            if (acc.RobloxWindowHandle == IntPtr.Zero || !IsWindow(acc.RobloxWindowHandle)) { UpdateStatus("Okno dla " + acc.Username + " nie istnieje."); return; }
            _activeAccount = acc; _heldKeys.Clear();
            _lblNoGame.Visible = false;
            foreach (var a in _accounts)
            {
                if (a.RobloxWindowHandle == IntPtr.Zero || !IsWindow(a.RobloxWindowHandle)) continue;
                if (a == acc)
                {
                    // jesli zminimalizowane - przywroc
                    if (IsIconic(a.RobloxWindowHandle))
                        ShowWindow(a.RobloxWindowHandle, SW_RESTORE);

                    FitGameWindow(a.RobloxWindowHandle);
                    ShowWindow(a.RobloxWindowHandle, SW_SHOW);
                    SetForegroundWindow(a.RobloxWindowHandle); SetFocus(a.RobloxWindowHandle);
                }
                else { ParkWindow(a.RobloxWindowHandle); }
            }
            ApplyPriorities();
        }

        // === minimalizuj / przywroc aktywne okno Robloxa (przycisk w headerze) ===
        private void ToggleMinimizeActiveGame()
        {
            // Jesli jest aktywne konto - dzialaj na nim. Jesli nie - na wszystkich uruchomionych.
            var targets = new List<Account>();
            if (_activeAccount != null && _activeAccount.RobloxWindowHandle != IntPtr.Zero && IsWindow(_activeAccount.RobloxWindowHandle))
                targets.Add(_activeAccount);
            else
                targets.AddRange(_accounts.Where(a => a.RobloxWindowHandle != IntPtr.Zero && IsWindow(a.RobloxWindowHandle)));

            if (targets.Count == 0) { UpdateStatus("Brak uruchomionych gier."); return; }

            // Jesli chociaz jedno jest zminimalizowane -> przywroc wszystkie. W przeciwnym razie zminimalizuj.
            bool anyIconic = targets.Any(a => IsIconic(a.RobloxWindowHandle));

            foreach (var a in targets)
            {
                if (anyIconic)
                {
                    ShowWindow(a.RobloxWindowHandle, SW_RESTORE);
                    if (a == _activeAccount)
                    {
                        FitGameWindow(a.RobloxWindowHandle);
                        SetForegroundWindow(a.RobloxWindowHandle); SetFocus(a.RobloxWindowHandle);
                    }
                }
                else
                {
                    ShowWindow(a.RobloxWindowHandle, SW_MINIMIZE);
                }
            }

            _btnMinimizeGame.Caption = anyIconic ? "min" : "max";
            _btnMinimizeGame.FitWidth();
            PlaceToolbar();
            _btnMinimizeGame.Invalidate();
            UpdateStatus(anyIconic ? "Przywrocono okno gry." : "Zminimalizowano okno gry.");
        }

        // ========== Przycinanie RAM: osobna petla w tle, niezalezna od UI ==========
        private void RestartTrimLoop()
        {
            StopTrimLoop();
            bool potato = _settings.PotatoGraphics;
            if (!_settings.AutoTrim && !potato) return;   // potato przycina RAM zawsze
            int interval = Math.Max(1000, _settings.AutoTrim ? _settings.TrimIntervalMs : PotatoTrimIntervalMs);
            if (potato) interval = Math.Min(interval, PotatoTrimIntervalMs);
            var cts = new CancellationTokenSource();
            _trimCts = cts;
            Task.Run(() => TrimLoopAsync(interval, cts.Token));
        }

        private void StopTrimLoop()
        {
            var cts = _trimCts;
            _trimCts = null;
            if (cts == null) return;
            try { cts.Cancel(); cts.Dispose(); } catch { }
        }

        private async Task TrimLoopAsync(int intervalMs, CancellationToken token)
        {
            var sw = Stopwatch.StartNew();
            long next = intervalMs;
            while (!token.IsCancellationRequested)
            {
                long wait = next - sw.ElapsedMilliseconds;
                if (wait > 0)
                {
                    try { await Task.Delay((int)wait, token); }
                    catch (OperationCanceledException) { return; }
                }
                if (token.IsCancellationRequested) return;

                try
                {
                    int failed, lastError;
                    int n = TrimRobloxMemoryCore(out failed, out lastError);
                    if (_settings.PotatoGraphics) TrimSelfMemory();
                    string msg = null;
                    if (failed > 0)
                        msg = "Przycinanie RAM nie powiod\u0142o si\u0119 dla " + failed + " proces\u00F3w (kod b\u0142\u0119du Windows: " + lastError + ").";
                    else if (n > 0)
                        msg = "Przyci\u0119to RAM dla " + n + " proces\u00F3w.";
                    if (msg != null && IsHandleCreated && !IsDisposed)
                        BeginInvoke(new Action(() => UpdateStatus(msg)));
                }
                catch { } // jeden wyjatek nie moze zabic petli przycinania

                next += intervalMs;
                long now = sw.ElapsedMilliseconds;
                if (now > next) next = now + intervalMs; // pomijamy zaleglosci zamiast odpalac serie
            }
        }

        // Przy TrimOnlyBackground aktywne okno jest pomijane TYLKO gdy panel jest widoczny, a okno gry nie jest zminimalizowane.
        // Gdy panel albo gra sa zminimalizowane, aktywne konto tez jest "w tle" i jest przycinane.
        private bool ActiveAccountIsForeground()
        {
            var active = _activeAccount;
            if (active == null || _panelMinimized) return false;
            IntPtr h = active.RobloxWindowHandle;
            if (h != IntPtr.Zero && IsWindow(h) && IsIconic(h)) return false;
            return true;
        }

        private bool TrimWorthIt(Process p)
        {
            try
            {
                p.Refresh();
                long ws = p.WorkingSet64;
                lock (_trimLock)
                {
                    long last;
                    if (_trimmedWs.TryGetValue(p.Id, out last) && ws < last + TrimRegrowBytes) return false;
                }
            }
            catch { }
            return true;
        }

        private void RememberTrim(Process p)
        {
            try
            {
                p.Refresh();
                long ws = p.WorkingSet64;
                lock (_trimLock) { _trimmedWs[p.Id] = ws; }
            }
            catch { }
        }

        // przycina tez RAM samego panelu (w potato panel ma byc jak najlzejszy)
        private static void TrimSelfMemory()
        {
            try { using (var me = Process.GetCurrentProcess()) EmptyWorkingSet(me.Handle); }
            catch { }
        }

        private static bool TrimProcess(int pid, out int error)
        {
            error = 0;
            IntPtr h = OpenProcess(PROCESS_SET_QUOTA, false, pid);
            if (h == IntPtr.Zero) { error = Marshal.GetLastWin32Error(); return false; }
            try
            {
                if (SetProcessWorkingSetSize(h, (IntPtr)(-1), (IntPtr)(-1))) return true;
                error = Marshal.GetLastWin32Error();
                return false;
            }
            finally { CloseHandle(h); }
        }

        // zwraca liczbe przycietych procesow; failed/lastError opisuja te, ktorych nie udalo sie przyciac
        private int TrimRobloxMemoryCore(out int failed, out int lastError)
        {
            failed = 0; lastError = 0;
            var settings = _settings;
            int skipPid = 0;
            if (settings.TrimOnlyBackground && !settings.PotatoGraphics && ActiveAccountIsForeground())
            {
                var active = _activeAccount;
                skipPid = active != null ? ResolveRobloxPid(active) : 0;
            }

            int n = 0;
            Process[] procs;
            try { procs = Process.GetProcessesByName("RobloxPlayerBeta"); }
            catch { return 0; }

            var alive = new HashSet<int>();
            foreach (var p in procs)
            {
                try
                {
                    int pid = p.Id;
                    alive.Add(pid);
                    if (pid == skipPid) continue;
                    if (ProcessTooYoung(p)) continue;   // klient dopiero sie laduje: przyciecie teraz = lawina bledow strony i wolniejsze wejscie do gry
                    if (!TrimWorthIt(p)) continue;   // prawie nie urosl od ostatniego przyciecia - pomijamy
                    int err;
                    if (TrimProcess(pid, out err)) { n++; RememberTrim(p); }
                    else { failed++; lastError = err; }
                    if (procs.Length > 1) Thread.Sleep(250);   // procesy po kolei, z przerwa - zeby skoki CPU sie nie nakladaly
                }
                catch { failed++; }
                finally { p.Dispose(); }
            }
            lock (_trimLock)
            {
                foreach (int dead in _trimmedWs.Keys.Where(k => !alive.Contains(k)).ToList()) _trimmedWs.Remove(dead);
            }
            return n;
        }

        private void SaveAccounts() { try { File.WriteAllText(AccountsFile, JsonSerializer.Serialize(_accounts), Encoding.UTF8); } catch { } }
        private void LoadAccounts()
        {
            try
            {
                if (File.Exists(AccountsFile))
                    _accounts = JsonSerializer.Deserialize<List<Account>>(File.ReadAllText(AccountsFile, Encoding.UTF8)) ?? new List<Account>();
            }
            catch { _accounts = new List<Account>(); }
        }
        private void SaveSettings() { try { File.WriteAllText(SettingsFile, JsonSerializer.Serialize(_settings), Encoding.UTF8); } catch { } }
        private void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsFile))
                    _settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile, Encoding.UTF8)) ?? new AppSettings();
            }
            catch { _settings = new AppSettings(); }
        }

        // ========== TRYB POTATO: mini-menedzer + powiadomienie ==========
        // Synchronizuje wyglad z ustawieniem PotatoGraphics: wlaczone = ukrywamy duze okno i pokazujemy malutki panel,
        // wylaczone = wracamy do pelnego okna. Gry, przycinanie RAM, limity CPU, webhook itd. dzialaja caly czas dalej.
        private void SyncPotatoUi()
        {
            PotatoMiniForm.FpsLabel = PotatoFpsOf(_settings).ToString();
            bool want = _settings.PotatoGraphics;
            if (want && _potatoForm == null)
            {
                var mini = new PotatoMiniForm(
                    () => _accounts,
                    IsAccRunning,
                    PotatoToggleAccount,
                    () => { var ignored = JoinAllAccountsAsync(); },
                    StopAllAccounts,
                    PotatoLeave);
                // zamkniecie mini (X / Alt+F4) = zamkniecie calej aplikacji, tak jak zamkniecie duzego okna
                mini.FormClosed += (s, e) => { if (!_potatoClosing && !IsDisposed) BeginInvoke(new Action(Close)); };
                _potatoForm = mini;
                _panelMinimized = true; // duze okno ukryte = wszystkie konta traktowane jak "w tle" (przycinanie RAM dziala na wszystkich)
                mini.Show();
                this.Hide();
                ShowPotatoNotification();
                // ukryte duze okno = zwalniamy pamiec panelu
                var ignoredSelfTrim = Task.Run(() =>
                {
                    try { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); } catch { }
                    TrimSelfMemory();
                });
            }
            else if (!want && _potatoForm != null)
            {
                ClosePotatoForm();
                if (this.WindowState == FormWindowState.Minimized) this.WindowState = FormWindowState.Normal;
                this.Show();
                _panelMinimized = false;
                this.Activate();
                UpdateHeader();
                // okna byly zaparkowane w potato - przywroc widok aktywnego (albo pierwszego dzialajacego) konta
                var showAcc = _activeAccount ?? _accounts.FirstOrDefault(a => a.RobloxWindowHandle != IntPtr.Zero && IsWindow(a.RobloxWindowHandle));
                if (showAcc != null) ActivateAccountWindow(showAcc);
            }
        }

        private void ClosePotatoForm()
        {
            var pf = _potatoForm;
            _potatoForm = null;
            if (pf == null) return;
            _potatoClosing = true;
            try { if (!pf.IsDisposed) pf.Close(); }
            catch { }
            finally { _potatoClosing = false; }
        }

        // przycisk "normalny" w mini-menedzerze
        private void PotatoLeave()
        {
            _settings.PotatoGraphics = false;
            if (_tgPotato != null) _tgPotato.Checked = false;
            ApplySettings();
        }

        // start / stop konta z mini-menedzera (bez przelaczania widoku i bez kradniecia fokusu)
        private async void PotatoToggleAccount(Account acc)
        {
            try
            {
                if (IsAccRunning(acc)) { KillRobloxForAccount(acc); RefreshAccountList(); return; }
                UpdateStatus("Uruchamianie " + acc.Username + "...");
                if (await LaunchCoreAsync(acc)) UpdateStatus("Uruchomiono: " + acc.Username + " (" + PotatoFpsOf(_settings) + " FPS)");
                else UpdateStatus("Nie wykryto okna Robloxa dla " + acc.Username);
                RefreshAccountList();
            }
            catch (ChallengeRequiredException) { NoteChallenge(acc); RefreshAccountList(); }
            catch (Exception ex) { UpdateStatus("Błąd: " + ex.Message); }
        }

        // powiadomienie: wjezdzajacy toast (animowany) + natywny dymek Windowsa (zostaje w centrum powiadomien)
        private void ShowPotatoNotification()
        {
            string user = Environment.UserName;
            try { PotatoToast.ShowFor(user); } catch { }
            try
            {
                var ni = new NotifyIcon();
                ni.Icon = this.Icon ?? SystemIcons.Application;
                ni.Visible = true;
                ni.BalloonTipTitle = "chateau panel";
                ni.BalloonTipText = "PROTOKUŁ POTATO-MODE DLA UŻYTKOWNIKA " + user;
                ni.BalloonTipIcon = ToolTipIcon.Info;
                ni.ShowBalloonTip(6000);
                var t = new System.Windows.Forms.Timer { Interval = 9000 };
                t.Tick += (s, e) => { t.Stop(); t.Dispose(); ni.Visible = false; ni.Dispose(); };
                t.Start();
            }
            catch { }
        }

        private void UpdateStatus(string msg)
        {
            var pf = _potatoForm;
            if (pf != null && !pf.IsDisposed) pf.SetStatus(msg ?? "");
            if (_statusBar == null) return;
            _statusBar.LeftItems.Clear();
            _statusBar.LeftItems.Add(msg ?? "");
            _statusBar.Invalidate();
        }
    }

}