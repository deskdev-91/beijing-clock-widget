using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

class AlarmForm : Form
{
    const float UI = 1.34f;
    const int MAXN = 5;

    readonly ClockForm owner;
    readonly List<Cfg.AlarmEntry> items = new List<Cfg.AlarmEntry>();

    int sel = 0;

    Rectangle rClose, rAdd, rUpH, rDnH, rUpM, rDnM, rHourBox, rMinBox, rCancel, rOk;
    Rectangle rCard;
    Rectangle[] rDay = new Rectangle[7];
    Rectangle[] rRow = new Rectangle[MAXN];
    Rectangle[] rEn = new Rectangle[MAXN];
    Rectangle[] rDel = new Rectangle[MAXN];

    string hover = "", down = "";
    Timer fader;
    Timer idleTimer;                 // 10 秒没动过就自己关掉
    const int IdleLimit = 10;
    int idleSec;
    float pressT;
    string pressKey = "";
    Bitmap bgCache;

    public AlarmForm(ClockForm owner)
    {
        this.owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = owner.TopMost;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(16, 20, 26);   // 兜底：任何未画到的边角都是深色，不会闪白
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = "闹钟";

        foreach (Cfg.AlarmEntry a in Cfg.Alarms) items.Add(new Cfg.AlarmEntry(a.H, a.M, a.On, a.Days));
        if (items.Count == 0) items.Add(new Cfg.AlarmEntry(7, 30, true));

        Layout();
        ApplySize();

        fader = new Timer();
        fader.Interval = 16;
        fader.Tick += delegate
        {
            float target = down == "" ? 0f : 1f;
            pressT += (target - pressT) * 0.048f;
            if (Math.Abs(target - pressT) < 0.004f)
            {
                pressT = target;
                if (down == "") fader.Stop();
            }
            Invalidate();
        };

        idleTimer = new Timer();
        idleTimer.Interval = 1000;
        idleTimer.Tick += delegate
        {
            if (!Visible) return;
            idleSec++;
            if (idleSec >= IdleLimit) { idleTimer.Stop(); Close(); }
        };
        idleTimer.Start();
    }

    // 任何点击、按键都算"还在用"，把倒计时清零
    void Touch() { idleSec = 0; }

    void Layout()
    {
        rClose = new Rectangle(306, 14, 20, 20);
        for (int i = 0; i < MAXN; i++)
        {
            rRow[i] = new Rectangle(20, 62 + i * 38, 300, 34);
            rEn[i] = new Rectangle(224, rRow[i].Y + 7, 42, 20);
            rDel[i] = new Rectangle(272, rRow[i].Y + 7, 22, 20);
        }
        int n = Math.Max(1, items.Count);
        int listBottom = 62 + n * 38;
        rAdd = new Rectangle(20, listBottom + 6, 118, 28);
        int cardY = rAdd.Bottom + 14;
        rCard = new Rectangle(18, cardY, 304, 136);
        rUpH = new Rectangle(56, cardY + 26, 74, 16);
        rHourBox = new Rectangle(56, cardY + 44, 74, 40);
        rDnH = new Rectangle(56, cardY + 86, 74, 16);
        rUpM = new Rectangle(150, cardY + 26, 74, 16);
        rMinBox = new Rectangle(150, cardY + 44, 74, 40);
        rDnM = new Rectangle(150, cardY + 86, 74, 16);
        for (int i = 0; i < 7; i++)
            rDay[i] = new Rectangle(62 + i * 34, cardY + 106, 28, 24);
        int btnY = cardY + 136 + 12;
        rCancel = new Rectangle(70, btnY, 92, 32);
        rOk = new Rectangle(168, btnY, 92, 32);
    }

    // 窗口高度跟着闹钟条数走，不用留大片空位
    void ApplySize()
    {
        int h = rCancel.Bottom + 12;
        ClientSize = new Size((int)(340 * UI), (int)(h * UI));
        bgCache = null;                       // 尺寸变了，背景重画，避免新露出的区域是空的
        if (IsHandleCreated)
        {
            using (var p = Round(new Rectangle(0, 0, Width, Height), (int)(14 * UI)))
                Region = new Region(p);
            Invalidate();
            Update();                         // 立刻补齐这一帧，不留一瞬白块
        }
    }

    Point L(Point p)
    {
        return new Point((int)(p.X / UI), (int)(p.Y / UI));
    }

    // 命中判定：行内的小控件优先于整行，避免被行矩形吞掉
    string Hit(Point p)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (rEn[i].Contains(p)) return "en" + i;
            if (rDel[i].Contains(p)) return "del" + i;
        }
        if (rClose.Contains(p)) return "close";
        if (rAdd.Contains(p)) return "add";
        for (int i = 0; i < 7; i++)
            if (rDay[i].Contains(p)) return "d" + i;
        if (rUpH.Contains(p)) return "uph";
        if (rDnH.Contains(p)) return "dnh";
        if (rUpM.Contains(p)) return "upm";
        if (rDnM.Contains(p)) return "dnm";
        if (rCancel.Contains(p)) return "cancel";
        if (rOk.Contains(p)) return "ok";
        for (int i = 0; i < items.Count; i++)
            if (rRow[i].Contains(p)) return "row" + i;
        return "";
    }

    Rectangle RectOf(string key)
    {
        if (key == "close") return rClose;
        if (key == "add") return rAdd;
        if (key == "uph") return rUpH;
        if (key == "dnh") return rDnH;
        if (key == "upm") return rUpM;
        if (key == "dnm") return rDnM;
        if (key == "cancel") return rCancel;
        if (key == "ok") return rOk;
        if (key.StartsWith("en")) return rEn[int.Parse(key.Substring(2))];
        if (key.Length == 2 && key[0] == 'd') return rDay[key[1] - '0'];
        if (key.StartsWith("del")) return rDel[int.Parse(key.Substring(3))];
        if (key.StartsWith("row")) return rRow[int.Parse(key.Substring(3))];
        return Rectangle.Empty;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplySize();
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

    Bitmap MakeBackground()
    {
        var bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var all = new Rectangle(0, 0, Width, Height);
            using (var lb = new LinearGradientBrush(all,
                      Color.FromArgb(255, 28, 36, 45), Color.FromArgb(255, 11, 15, 20), 68f))
                g.FillRectangle(lb, all);

            Blob(g, Width * 0.18f, Height * 0.12f, Width * 0.60f, Color.FromArgb(78, 38, 148, 168));
            Blob(g, Width * 0.86f, Height * 0.34f, Width * 0.54f, Color.FromArgb(58, 92, 78, 196));
            Blob(g, Width * 0.30f, Height * 0.92f, Width * 0.62f, Color.FromArgb(50, 26, 120, 96));

            using (var noise = new Bitmap(64, 64))
            {
                var rnd = new Random(11);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        int v = rnd.Next(0, 255);
                        noise.SetPixel(x, y, Color.FromArgb(v > 128 ? 10 : 0, 255, 255, 255));
                    }
                using (var tb = new TextureBrush(noise, WrapMode.Tile))
                    g.FillRectangle(tb, all);
            }
        }
        return bmp;
    }

    static void Blob(Graphics g, float cx, float cy, float r, Color c)
    {
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(cx - r, cy - r, r * 2, r * 2);
            using (var br = new PathGradientBrush(path))
            {
                br.CenterColor = c;
                br.SurroundColors = new Color[] { Color.FromArgb(0, c.R, c.G, c.B) };
                br.FocusScales = new PointF(0.25f, 0.25f);
                g.FillPath(br, path);
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        if (bgCache == null || bgCache.Width != Width || bgCache.Height != Height) bgCache = MakeBackground();
        g.DrawImageUnscaled(bgCache, 0, 0);

        using (var p = Round(new Rectangle(0, 0, Width - 1, Height - 1), (int)(14 * UI)))
        using (var pen = new Pen(Color.FromArgb(64, 255, 255, 255)))
            g.DrawPath(pen, p);

        using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, (int)(120 * UI)),
                  Color.FromArgb(30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
        using (var p = Round(new Rectangle(1, 1, Width - 3, (int)(118 * UI)), (int)(13 * UI)))
            g.FillPath(b, p);

        g.ScaleTransform(UI, UI);

        DrawText(g, "闹钟", 24, 18, 14f, Color.FromArgb(240, 246, 251), true);
        DrawText(g, "最多 5 条 · 可挑星期 · 10 秒没动会自动关", 24, 40, 8.6f, Color.FromArgb(162, 183, 197), false);
        DrawChip(g, rClose, "✕", false, hover == "close", 9f);

        // ---- 闹钟列表
        if (items.Count == 0)
        {
            DrawText(g, "还没有闹钟 · 点下面「添加」新建一条", 26, 74, 9.5f, Color.FromArgb(150, 172, 188), false);
        }
        for (int i = 0; i < items.Count; i++)
        {
            Cfg.AlarmEntry a = items[i];
            bool selected = i == sel;
            using (var p = Round(rRow[i], 9))
            {
                using (var b = new SolidBrush(Color.FromArgb(selected ? 34 : 14, 255, 255, 255)))
                    g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(selected ? 95 : 26, 255, 255, 255)))
                    g.DrawPath(pen, p);
            }
            Color tc = a.On ? Color.FromArgb(244, 249, 252) : Color.FromArgb(150, 165, 178);
            DrawTime(g, a.Time, new Rectangle(34, rRow[i].Y, 88, 34), 19f, tc);
            DrawText(g, a.DaysText, 126, rRow[i].Y + 12, 8.4f,
                     a.On ? Color.FromArgb(186, 206, 220) : Color.FromArgb(140, 156, 170), false);
            DrawToggle(g, rEn[i], a.On, hover == "en" + i);
            DrawChip(g, rDel[i], "✕", false, hover == "del" + i, 8.5f);
        }

        // ---- 添加
        DrawChip(g, rAdd, "+ 添加闹钟", false, hover == "add", 9f);
        if (items.Count >= MAXN)
            DrawText(g, "已达 5 条上限", 148, rAdd.Y + 8, 8.4f, Color.FromArgb(150, 172, 188), false);

        // ---- 调整选中条目
        using (var p = Round(rCard, 10))
        {
            using (var b = new SolidBrush(Color.FromArgb(16, 255, 255, 255))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawPath(pen, p);
        }
        bool has = items.Count > 0 && sel >= 0 && sel < items.Count;
        DrawText(g, has ? ("调整第 " + (sel + 1) + " 条 · " + items[sel].DaysText) : "暂无选中闹钟",
                 30, rCard.Y + 8, 8.6f, Color.FromArgb(150, 172, 188), false);
        DrawArrow(g, rUpH, true, hover == "uph");
        DrawArrow(g, rDnH, false, hover == "dnh");
        DrawArrow(g, rUpM, true, hover == "upm");
        DrawArrow(g, rDnM, false, hover == "dnm");

        using (var b = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
        {
            using (var p = Round(rHourBox, 10)) g.FillPath(b, p);
            using (var p = Round(rMinBox, 10)) g.FillPath(b, p);
        }
        if (has)
        {
            DrawCentered(g, items[sel].H.ToString("00"), rHourBox, 24f, Color.FromArgb(245, 250, 252), true);
            DrawCentered(g, items[sel].M.ToString("00"), rMinBox, 24f, Color.FromArgb(245, 250, 252), true);
        }
        DrawText(g, ":", 130, rHourBox.Y + 8, 20f, Color.FromArgb(200, 215, 224), true);

        // 星期选择：点一下切换，至少保留一天
        DrawText(g, "重复", 24, rCard.Y + 112, 8.2f, Color.FromArgb(146, 168, 182), false);
        for (int i = 0; i < 7; i++)
        {
            bool on = has && (items[sel].Days & (1 << i)) != 0;
            DrawDayChip(g, rDay[i], Cfg.AlarmEntry.DayNames[i], on, hover == "d" + i);
        }

        DrawChip(g, rCancel, "取消", false, hover == "cancel", 9.5f);
        DrawChip(g, rOk, "保存", true, hover == "ok", 9.5f);

        // 按下渐变高亮
        if (pressT > 0.01f && pressKey != "")
        {
            Rectangle pr = RectOf(pressKey);
            if (pr != Rectangle.Empty)
            {
                using (var p = Round(pr, 7))
                using (var b = new SolidBrush(Color.FromArgb((int)(78 * pressT), 255, 255, 255)))
                    g.FillPath(b, p);
            }
        }
    }

    static void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold)
    {
        using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
            g.DrawString(text, f, b, x, y);
    }

    static void DrawTime(Graphics g, string text, Rectangle r, float size, Color color)
    {
        using (var f = new Font("Bahnschrift", size, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Near;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, b, r, fmt);
        }
    }

    static void DrawCentered(Graphics g, string text, Rectangle r, float size, Color color, bool bold)
    {
        using (var f = new Font("Bahnschrift", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, b, r, fmt);
        }
    }

    static void DrawChip(Graphics g, Rectangle r, string label, bool active, bool hot, float fs)
    {
        using (var p = Round(r, 8))
        {
            int a = active ? 70 : (hot ? 40 : 18);
            using (var b = new SolidBrush(Color.FromArgb(a, 255, 255, 255))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(active ? 120 : (hot ? 70 : 30), 255, 255, 255)))
                g.DrawPath(pen, p);
        }
        using (var f = new Font("Microsoft YaHei UI", fs, active ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(active ? 245 : 208, 240, 246, 251)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(label, f, b, r, fmt);
        }
    }

    static void DrawDayChip(Graphics g, Rectangle r, string label, bool on, bool hot)
    {
        Color accent = Cfg.C(Cfg.TimeColor);
        using (var p = Round(r, 7))
        {
            Color fill = on ? Color.FromArgb(232, 230, 238, 246)
                            : Color.FromArgb(hot ? 44 : 16, 255, 255, 255);
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            using (var pen = new Pen(on ? Color.FromArgb(250, 255, 255, 255)
                                        : Color.FromArgb(hot ? 76 : 32, 255, 255, 255)))
                g.DrawPath(pen, p);
        }
        using (var f = new Font("Microsoft YaHei UI", 9f, on ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(on ? Color.FromArgb(26, 34, 42) : Color.FromArgb(196, 210, 220)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(label, f, b, r, fmt);
        }
    }

    static void DrawArrow(Graphics g, Rectangle r, bool up, bool hot)
    {
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        using (var b = new SolidBrush(Color.FromArgb(hot ? 245 : 190, 220, 236, 246)))
        {
            var pts = up
                ? new PointF[] { new PointF(cx - 6, cy + 3), new PointF(cx + 6, cy + 3), new PointF(cx, cy - 4) }
                : new PointF[] { new PointF(cx - 6, cy - 3), new PointF(cx + 6, cy - 3), new PointF(cx, cy + 4) };
            g.FillPolygon(b, pts);
        }
    }

    static void DrawToggle(Graphics g, Rectangle r, bool on, bool hot)
    {
        using (var p = Round(r, r.Height / 2))
        {
            Color fill = on ? Color.FromArgb(150, Cfg.C(Cfg.TimeColor))
                            : Color.FromArgb(hot ? 46 : 30, 255, 255, 255);
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(hot ? 90 : 50, 255, 255, 255)))
                g.DrawPath(pen, p);
        }
        int d = r.Height - 8;
        int x = on ? r.Right - d - 4 : r.X + 4;
        using (var b = new SolidBrush(on ? Color.FromArgb(250, 250, 252) : Color.FromArgb(170, 220, 232, 240)))
            g.FillEllipse(b, x, r.Y + 4, d, d);
    }

    // ---------------------------------------------------------- 交互
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        string h = Hit(L(e.Location));
        if (h != hover)
        {
            hover = h;
            Cursor = h == "" ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = "";
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Touch();
        if (e.Button != MouseButtons.Left) return;
        Point pt = L(e.Location);
        string h = Hit(pt);
        if (h != "")
        {
            down = h;
            pressKey = h;
            fader.Start();
            Invalidate();
            return;
        }
        if (pt.Y < 52)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (down != "")
        {
            down = "";
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        DoClick(Hit(L(e.Location)));
    }

    // 命中分发：真实点击和离屏自检走同一份逻辑
    void DoClick(string h)
    {
        if (h == "") return;

        if (h == "close" || h == "cancel") { Close(); return; }
        if (h == "ok")
        {
            Cfg.Alarms.Clear();
            foreach (Cfg.AlarmEntry a in items) Cfg.Alarms.Add(new Cfg.AlarmEntry(a.H, a.M, a.On, a.Days));
            Cfg.MirrorAlarms();
            Cfg.Save();
            owner.RefreshLayout();
            Close();
            return;
        }
        if (h == "add")
        {
            if (items.Count < MAXN)
            {
                items.Add(new Cfg.AlarmEntry(7, 0, true));
                sel = items.Count - 1;
                Layout();
                ApplySize();
                Invalidate();
            }
            return;
        }
        if (h.Length == 2 && h[0] == 'd')
        {
            if (items.Count == 0) return;
            int i = Math.Max(0, Math.Min(sel, items.Count - 1));
            int mask = 1 << (h[1] - '0');
            int nd = items[i].Days ^ mask;
            if ((nd & 0x7F) != 0) items[i].Days = nd;   // 至少保留一天
            sel = i;
            Invalidate();
            return;
        }
        if (h.StartsWith("row"))
        {
            sel = int.Parse(h.Substring(3));
            Invalidate();
            return;
        }
        if (h.StartsWith("en"))
        {
            int i = int.Parse(h.Substring(2));
            items[i].On = !items[i].On;
            sel = i;
            Invalidate();
            return;
        }
        if (h.StartsWith("del"))
        {
            int i = int.Parse(h.Substring(3));
            items.RemoveAt(i);
            if (sel >= items.Count) sel = Math.Max(0, items.Count - 1);
            Layout();
            ApplySize();
            Invalidate();
            return;
        }
        if (items.Count == 0) return;
        Cfg.AlarmEntry cur = items[Math.Max(0, Math.Min(sel, items.Count - 1))];
        if (h == "uph") cur.H = (cur.H + 1) % 24;
        else if (h == "dnh") cur.H = (cur.H + 23) % 24;
        else if (h == "upm") cur.M = (cur.M + 1) % 60;
        else if (h == "dnm") cur.M = (cur.M + 59) % 60;
        Invalidate();
    }

    // 离屏自检用：按逻辑坐标点一下（走真实命中逻辑，但不碰鼠标）
    public void __Click(int lx, int ly) { DoClick(Hit(new Point(lx, ly))); }

    // 离屏自检用：按控件矩形中心点一下
    public void __ClickKey(string key)
    {
        Rectangle r = RectOf(key);
        if (r == Rectangle.Empty) return;
        DoClick(Hit(new Point(r.X + r.Width / 2, r.Y + r.Height / 2)));
    }

    // 离屏自检用：走真实的 OnKeyDown（ESC 关窗）
    public void __Key(Keys k) { OnKeyDown(new KeyEventArgs(k)); }

    // 离屏自检：确认「10 秒没动作自动关」和「ESC 立刻关」都真的生效
    public string __IdleProbe()
    {
        var sb = new System.Text.StringBuilder();
        StartPosition = FormStartPosition.Manual;
        Location = new Point(-6000, -6000);
        Show();
        Application.DoEvents();
        sb.Append("阈值=").Append(IdleLimit).Append("s 打开后 Visible=").Append(Visible);
        __ClickKey("d3");
        sb.Append(" | 点一下星期后计数=").Append(idleSec);
        idleSec = IdleLimit - 1;                       // 假装已经静了 9 秒
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 2600 && Visible)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(25);
        }
        sb.Append(" | 刚才那 1 秒到点后 Visible=").Append(Visible);

        var f2 = new AlarmForm(owner);
        f2.StartPosition = FormStartPosition.Manual;
        f2.Location = new Point(-6000, -6000);
        f2.Show();
        Application.DoEvents();
        f2.__Key(Keys.Escape);
        sb.Append(" | 新窗口按 ESC 后 Visible=").Append(f2.Visible);
        if (!f2.IsDisposed) f2.Close();
        if (Visible) Close();                          // 探针用完把窗都收掉，不然进程一直挂着
        return sb.ToString();
    }

    public string __Dump()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("sel=").Append(sel).Append(" n=").Append(items.Count).Append(" |");
        foreach (Cfg.AlarmEntry a in items)
            sb.Append(" ").Append(a.Time).Append(a.On ? " on" : " off").Append(" days=").Append(a.Days)
              .Append("(").Append(a.DaysText).Append(")");
        return sb.ToString();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        Touch();
        if (e.KeyCode == Keys.Escape) Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (idleTimer != null) { idleTimer.Stop(); idleTimer.Dispose(); idleTimer = null; }
        if (fader != null) { fader.Stop(); fader.Dispose(); fader = null; }
        base.OnFormClosed(e);
    }
}