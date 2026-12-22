using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// 闹钟响铃时的全屏提示
class RingAlert : Form
{
    readonly ClockForm owner;
    Rectangle rStop, rSnooze;
    string hover = "";
    Timer pulse;
    bool bright = true;

    public RingAlert(ClockForm owner)
    {
        this.owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Rectangle b = Screen.PrimaryScreen.Bounds;
        Bounds = b;
        TopMost = true;
        ShowInTaskbar = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;
        Text = "闹钟";

        int w = 240, h = 64, gap = 28;
        int totalW = w * 2 + gap;
        int x = b.Width / 2 - totalW / 2;
        int y = b.Height / 2 + 170;
        rStop = new Rectangle(x, y, w, h);
        rSnooze = new Rectangle(x + w + gap, y, w, h);

        pulse = new Timer();
        pulse.Interval = 620;
        pulse.Tick += delegate { bright = !bright; Invalidate(); };
        pulse.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var b = new SolidBrush(Color.FromArgb(242, 6, 9, 12)))
            g.FillRectangle(b, ClientRectangle);

        // 主题色柔光
        var c = Cfg.C(Cfg.TimeColor);
        using (var path = new GraphicsPath())
        {
            float r = Math.Max(Width, Height) * 0.42f;
            path.AddEllipse(Width / 2f - r, Height / 2f - r * 0.8f, r * 2, r * 1.6f);
            using (var br = new PathGradientBrush(path))
            {
                br.CenterColor = Color.FromArgb(bright ? 54 : 30, c);
                br.SurroundColors = new Color[] { Color.FromArgb(0, c.R, c.G, c.B) };
                br.FocusScales = new PointF(0.3f, 0.3f);
                g.FillPath(br, path);
            }
        }

        // 标题
        using (var f = new Font("Microsoft YaHei UI", 34f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(200, 225, 236, 243)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            g.DrawString("闹  钟", f, b, new RectangleF(0, Height / 2f - 300, Width, 50), fmt);
        }

        // 闹钟时间
        string at = Cfg.AlarmTime;
        using (var f = new Font("Bahnschrift", 190f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(bright ? 255 : 190, c)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            g.DrawString(at, f, b, new RectangleF(0, Height / 2f - 240, Width, 230), fmt);
        }

        // 当前时间
        DateTime now = DateTime.UtcNow.AddHours(8);
        using (var f = new Font("Microsoft YaHei UI", 26f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(190, 214, 228, 236)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            g.DrawString("现在是 " + now.ToString("HH:mm:ss"), f, b,
                         new RectangleF(0, Height / 2f + 20, Width, 40), fmt);
        }

        DrawBig(g, rStop, "停 止", true);
        DrawBig(g, rSnooze, "稍后 5 分钟", false);

        using (var f = new Font("Microsoft YaHei UI", 18f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(120, 190, 208, 218)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            g.DrawString("按 Esc 也能停止", f, b, new RectangleF(0, Height / 2f + 260, Width, 30), fmt);
        }
    }

    void DrawBig(Graphics g, Rectangle r, string text, bool primary)
    {
        Color c = Cfg.C(Cfg.TimeColor);
        bool hot = hover == text;
        using (var p = Round(r, r.Height / 2))
        {
            if (primary)
            {
                using (var b = new SolidBrush(Color.FromArgb(hot ? 255 : 225, c)))
                    g.FillPath(b, p);
            }
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(hot ? 46 : 26, 255, 255, 255)))
                    g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(hot ? 150 : 90, 255, 255, 255), 1.4f))
                    g.DrawPath(pen, p);
            }
        }
        using (var f = new Font("Microsoft YaHei UI", 26f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(primary ? Color.FromArgb(14, 18, 22) : Color.FromArgb(240, 245, 249)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, b, r, fmt);
        }
    }

    static GraphicsPath Round(Rectangle r, int rad)
    {
        var p = new GraphicsPath();
        int d = rad * 2;
        if (r.Width < d || r.Height < d) { p.AddRectangle(r); p.CloseFigure(); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        string h = rStop.Contains(e.Location) ? "停 止" : (rSnooze.Contains(e.Location) ? "稍后 5 分钟" : "");
        if (h != hover)
        {
            hover = h;
            Cursor = h == "" ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (rStop.Contains(e.Location)) owner.StopRingFromAlert();
        else if (rSnooze.Contains(e.Location)) owner.SnoozeFromAlert(5);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) owner.StopRingFromAlert();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        pulse.Stop();
        pulse.Dispose();
        base.OnFormClosed(e);
    }
}