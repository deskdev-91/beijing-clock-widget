using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Glass
{
    [StructLayout(LayoutKind.Sequential)]
    struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    public static void Enable(IntPtr hwnd, int tintArgb)
    {
        try
        {
            var accent = new AccentPolicy();
            accent.AccentState = 4;             // ACCENT_ENABLE_ACRYLICBLURBEHIND
            accent.AccentFlags = 2;
            accent.GradientColor = tintArgb;    // 0xAABBGGRR
            int size = Marshal.SizeOf(accent);
            IntPtr ptr = Marshal.AllocHGlobal(size);
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new WindowCompositionAttributeData();
            data.Attribute = 19;                // WCA_ACCENT_POLICY
            data.SizeOfData = size;
            data.Data = ptr;
            SetWindowCompositionAttribute(hwnd, ref data);
            Marshal.FreeHGlobal(ptr);
        }
        catch { }
    }

    public static void Drag(IntPtr handle)
    {
        ReleaseCapture();
        SendMessage(handle, 0xA1, 0x2, 0);
    }
}

class GlassSettings : Form
{
    readonly ClockForm owner;
    readonly Dictionary<Rectangle, string> hits = new Dictionary<Rectangle, string>();
    readonly int[] sizeList = { 40, 54, 70, 86 };
    readonly string[] sizeNames = { "小", "中", "大", "特大" };

    // 先排这几套，其余中文字体按名字跟在后面；没装的自动跳过，不会点了没反应（必须声明在 fontList 之前）
    static readonly string[] fontFirst = {
        "Microsoft YaHei UI", "Segoe UI", "Bahnschrift", "DengXian", "SimSun",
        "SimHei", "KaiTi", "FangSong", "Microsoft YaHei", "微软雅黑", "等线", "宋体",
        "黑体", "楷体", "仿宋", "Consolas", "Cascadia Mono", "Cascadia Code",
        "华文细黑", "华文楷体", "华文宋体", "华文中宋", "华文琥珀", "华文新魏",
        "华文行楷", "华文隶书", "华文彩云", "幼圆", "隶书", "新宋体", "微软正黑体",
        "MingLiU", "Microsoft JhengHei", "Segoe UI Semibold", "Segoe UI Light",
        "Arial", "Arial Black", "Calibri", "Cambria", "Georgia", "Tahoma", "Verdana",
        "Times New Roman", "Courier New", "Franklin Gothic Medium", "Impact",
        "Trebuchet MS", "Rockwell", "Palatino Linotype", "Bookman Old Style",
        "Garamond", "Century Gothic", "Copperplate Gothic Bold", "Bodoni MT" };

    static readonly string[] fontList = FontPool();          // 按本机实际装了哪些字体生成
    public static string[] __Fonts { get { return fontList; } }

    static string[] FontPool()
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var want in fontFirst)
            if (FontInstalled(want) && seen.Add(want)) list.Add(want);
        // 再补上系统里其它能显示中文的字体（雅黑系、思源、方正、汉仪之类）
        try
        {
            using (var col = new InstalledFontCollection())
                foreach (var fam in col.Families)
                {
                    string n = fam.Name;
                    if (!CjkLooking(n)) continue;
                    if (seen.Add(n)) list.Add(n);
                }
        }
        catch { }
        if (list.Count == 0) list.Add("Microsoft YaHei UI");
        return list.ToArray();
    }

    static bool FontInstalled(string name)
    {
        try
        {
            using (var f = new Font(name, 12f))
                return string.Compare(f.Name, name, true) == 0
                    || string.Compare(f.OriginalFontName, name, true) == 0;
        }
        catch { return false; }
    }

    // 名字里带中文字，或属于常见中文字体家族，才算候选
    static bool CjkLooking(string name)
    {
        foreach (char ch in name) if (ch >= 0x4E00 && ch <= 0x9FFF) return true;
        string[] keys = { "YaHei", "DengXian", "SimSun", "SimHei", "KaiTi", "FangSong",
                          "NSimSun", "YouYuan", "LiSu", "STXihei", "STKaiti", "STSong",
                          "STHupo", "STXinwei", "STXingkai", "STLiti", "FZ", "Source Han",
                          "Noto Sans CJK", "Noto Serif CJK", "PingFang" };
        foreach (var k in keys)
            if (name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    Rectangle rClose, rSeg24, rSeg12, rDate;
    Rectangle rSizeChip0, rSizeChip1, rSizeChip2, rSizeChip3;
    Rectangle rFontPrev, rFontNext, rSizePrev, rSizeNext;
    Rectangle[] rSty = new Rectangle[4];          // 字形：常规 / 斜体 / 粗体 / 粗斜体
    Rectangle rSw0, rSw1, rSw2;
    Rectangle rTop, rReset, rDone, rMore, rThemes, rMs0, rMs1, rMs2, rMo0, rMo1, rMo2, rMo3, rMo4, rMo5, rClear;
    Rectangle rRl0, rRl1, rRl2, rRl3;
    Rectangle rSfMinus, rSfVal, rSfPlus;    // 雪铺满时长：减 / 数值 / 加
    Rectangle rMlMinus, rMlVal, rMlPlus;    // 雪化雪时长：减 / 数值 / 加（跟铺满时长并联，同一条循环）
    Rectangle rJit;                         // 雪面抖动滑杆
    bool jitDrag;                           // 正拖着抖动滑杆
    Rectangle rWind;                        // 风力滑动条
    bool windDrag;                          // 正拖着滑块
    string hover = "";
    string down = "";
    bool dragging;
    const float UI = 1.34f;          // 界面整体放大倍数
    Timer fader;
    float pressT;
    string pressKey = "";

    public GlassSettings(ClockForm owner)
    {
        this.owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = owner.TopMost;
        ClientSize = new Size((int)(620 * UI), (int)(796 * UI));
        DoubleBuffered = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = "外观设置";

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

        Layout();
        BuildHits();
    }

    void Layout()
    {
        // 宽体两列：左列 x=20..305，右列 x=320..600，外边距 20
        rClose = new Rectangle(576, 16, 24, 24);

        // 左列 · 字号与字体
        int cy = 90, cw = 60, gap = 5;
        rSizeChip0 = new Rectangle(34 + 0 * (cw + gap), cy, cw, 26);
        rSizeChip1 = new Rectangle(34 + 1 * (cw + gap), cy, cw, 26);
        rSizeChip2 = new Rectangle(34 + 2 * (cw + gap), cy, cw, 26);
        rSizeChip3 = new Rectangle(34 + 3 * (cw + gap), cy, cw, 26);

        rFontPrev = new Rectangle(74, 124, 22, 24);
        rFontNext = new Rectangle(250, 124, 22, 24);
        rSizePrev = new Rectangle(74, 154, 22, 24);
        rSizeNext = new Rectangle(142, 154, 22, 24);
        for (int i = 0; i < 4; i++) rSty[i] = new Rectangle(76 + i * 57, 184, 52, 24);

        // 右列 · 时间显示
        rSeg24 = new Rectangle(406, 92, 84, 26);
        rSeg12 = new Rectangle(490, 92, 84, 26);
        rDate = new Rectangle(496, 126, 46, 24);

        // 左列 · 窗口置顶（跟在字号卡下面）
        rTop = new Rectangle(34, 274, 46, 24);

        // 右列 · 风力滑块（整条都能点、能拖）
        rWind = new Rectangle(334, 232, 232, 30);

        // 右列 · 透明底
        rClear = new Rectangle(334, 330, 180, 22);

        // 右列 · 颜色（挪到最下面）
        rSw0 = new Rectangle(334, 430, 210, 24);
        rSw1 = new Rectangle(334, 468, 210, 24);
        rSw2 = new Rectangle(334, 506, 210, 24);
        rMore = new Rectangle(334, 544, 190, 26);

        // 左列 · 雨量
        rRl0 = new Rectangle(34, 352, 62, 24);
        rRl1 = new Rectangle(102, 352, 62, 24);
        rRl2 = new Rectangle(170, 352, 62, 24);
        rRl3 = new Rectangle(238, 352, 62, 24);

        // 左列 · 主题配色、金属、动态
        rThemes = new Rectangle(34, 440, 230, 26);
        rMs0 = new Rectangle(88, 494, 62, 22);
        rMs1 = new Rectangle(154, 494, 62, 22);
        rMs2 = new Rectangle(220, 494, 62, 22);
        rMo0 = new Rectangle(34, 538, 40, 22);
        rMo1 = new Rectangle(78, 538, 40, 22);
        rMo2 = new Rectangle(122, 538, 40, 22);
        rMo3 = new Rectangle(166, 538, 40, 22);
        rMo4 = new Rectangle(210, 538, 40, 22);
        rMo5 = new Rectangle(254, 538, 40, 22);

        // 底部 · 雪场节奏（横跨两列，放得宽敞）：第一行铺满时长，第二行化雪时长，并联在同一场雪上
        rSfMinus = new Rectangle(438, 606, 28, 26);
        rSfVal = new Rectangle(470, 606, 96, 26);
        rSfPlus = new Rectangle(570, 606, 28, 26);
        rMlMinus = new Rectangle(438, 660, 28, 26);
        rMlVal = new Rectangle(470, 660, 96, 26);
        rMlPlus = new Rectangle(570, 660, 28, 26);
        rJit = new Rectangle(292, 706, 300, 30);      // 抖动滑杆的整条可点/可拖区域

        rReset = new Rectangle(410, 752, 90, 30);
        rDone = new Rectangle(512, 752, 88, 30);
    }

    // 化雪时长的写法：5~59 秒按秒，60 以上按分秒
    static string MeltText(int s)
    {
        if (s < 60) return s + " 秒";
        int m = s / 60, r = s % 60;
        return r == 0 ? (m + " 分钟") : (m + " 分 " + r + " 秒");
    }

    void BuildHits()
    {
        hits.Clear();
        hits[rClose] = "close";
        hits[rSeg24] = "seg24";
        hits[rSeg12] = "seg12";
        hits[rDate] = "date";
        hits[rSizeChip0] = "size0";
        hits[rSizeChip1] = "size1";
        hits[rSizeChip2] = "size2";
        hits[rSizeChip3] = "size3";
        hits[rFontPrev] = "fontprev";
        hits[rFontNext] = "fontnext";
        hits[rSizePrev] = "sizeprev";
        hits[rSizeNext] = "sizenext";
        for (int i = 0; i < 4; i++) hits[rSty[i]] = "sty" + i;
        hits[rSw0] = "sw0";
        hits[rSw1] = "sw1";
        hits[rSw2] = "sw2";
        hits[rThemes] = "themes";
        hits[rMs0] = "ms0";
        hits[rMs1] = "ms1";
        hits[rMs2] = "ms2";
        hits[rMo0] = "mo0";
        hits[rMo1] = "mo1";
        hits[rMo2] = "mo2";
        hits[rMo3] = "mo3";
        hits[rMo4] = "mo4";
        hits[rMo5] = "mo5";
        hits[rRl0] = "rl0";
        hits[rRl1] = "rl1";
        hits[rRl2] = "rl2";
        hits[rRl3] = "rl3";
        hits[rWind] = "wind";
        hits[rClear] = "clear";
        hits[rTop] = "top";
        hits[rReset] = "reset";
        hits[rDone] = "done";
        hits[rSfMinus] = "sfm";
        hits[rSfPlus] = "sfp";
        hits[rMlMinus] = "mlm";
        hits[rMlPlus] = "mlp";
        hits[rJit] = "sjit";
        hits[rMore] = "more";
    }

    Bitmap bgCache;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        using (var p = Round(new Rectangle(0, 0, Width, Height), (int)(14 * UI)))
        {
            Region = new Region(p);
        }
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

            Blob(g, Width * 0.16f, Height * 0.12f, Width * 0.62f, Color.FromArgb(78, 38, 148, 168));
            Blob(g, Width * 0.92f, Height * 0.30f, Width * 0.58f, Color.FromArgb(60, 92, 78, 196));
            Blob(g, Width * 0.28f, Height * 0.92f, Width * 0.66f, Color.FromArgb(52, 26, 120, 96));
            Blob(g, Width * 0.75f, Height * 0.78f, Width * 0.42f, Color.FromArgb(32, 150, 210, 190));

            // 细颗粒，模拟玻璃磨砂质感
            using (var noise = new Bitmap(64, 64))
            {
                var rnd = new Random(7);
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

    // ---------------------------------------------------------- 绘制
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

    static GraphicsPath Round(RectangleF rf, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        if (rf.Width < d || rf.Height < d) { p.AddRectangle(rf); p.CloseFigure(); return p; }
        p.AddArc(rf.X, rf.Y, d, d, 180, 90);
        p.AddArc(rf.Right - d, rf.Y, d, d, 270, 90);
        p.AddArc(rf.Right - d, rf.Bottom - d, d, d, 0, 90);
        p.AddArc(rf.X, rf.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        if (bgCache == null) bgCache = MakeBackground();
        g.DrawImageUnscaled(bgCache, 0, 0);

        using (var p = Round(new Rectangle(0, 0, Width - 1, Height - 1), (int)(14 * UI)))
        using (var pen = new Pen(Color.FromArgb(64, 255, 255, 255)))
            g.DrawPath(pen, p);

        // 顶部高光
        using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, (int)(130 * UI)),
                  Color.FromArgb(30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
        using (var p = Round(new Rectangle(1, 1, Width - 3, (int)(128 * UI)), (int)(13 * UI)))
        {
            g.FillPath(b, p);
        }

        // 以下内容按逻辑坐标绘制，整体放大
        g.ScaleTransform(UI, UI);

        DrawText(g, "外观设置", 24, 20, 14f, Color.FromArgb(240, 246, 251), true);
        DrawText(g, "北京时间 · 小窗时钟", 24, 40, 9f, Color.FromArgb(162, 183, 197), false);
        DrawText(g, "v1.3.14", 528, 40, 9f, Color.FromArgb(146, 206, 180), false);

        // 关闭
        DrawChip(g, rClose, "✕", false, hover == "close", 9f);

        // --- 左列 · 卡片 1：字号与字体
        Card(g, new Rectangle(20, 64, 285, 152));
        DrawText(g, "字号与字体", 34, 72, 9.5f, Color.FromArgb(162, 183, 197), false);
        DrawChip(g, rSizeChip0, sizeNames[0], Cfg.FontSize <= 46, hover == "size0", 9.5f);
        DrawChip(g, rSizeChip1, sizeNames[1], Cfg.FontSize > 46 && Cfg.FontSize <= 62, hover == "size1", 9.5f);
        DrawChip(g, rSizeChip2, sizeNames[2], Cfg.FontSize > 62 && Cfg.FontSize <= 78, hover == "size2", 9.5f);
        DrawChip(g, rSizeChip3, sizeNames[3], Cfg.FontSize > 78, hover == "size3", 9.5f);

        DrawText(g, "字体", 34, 130, 9.5f, Color.FromArgb(210, 224, 233), false);
        DrawArrow(g, rFontPrev, false, hover == "fontprev");
        DrawCenteredFit(g, Cfg.FontFamily, new Rectangle(96, 124, 154, 24), 9.5f,
                        Color.FromArgb(236, 243, 249));
        DrawArrow(g, rFontNext, true, hover == "fontnext");

        DrawText(g, "字号", 34, 160, 9.5f, Color.FromArgb(210, 224, 233), false);
        DrawArrow(g, rSizePrev, false, hover == "sizeprev");
        DrawCentered(g, Cfg.FontSize.ToString(), new Rectangle(96, 154, 42, 24), 9.5f,
                     Color.FromArgb(236, 243, 249), true);
        DrawArrow(g, rSizeNext, true, hover == "sizenext");
        DrawText(g, "每次 ±4", 172, 160, 8.5f, Color.FromArgb(150, 172, 188), false);

        // 字形：同一个字体也能换斜 / 粗
        DrawText(g, "字形", 34, 190, 9.5f, Color.FromArgb(210, 224, 233), false);
        DrawChip(g, rSty[0], "常规", Cfg.FontStyleName == "regular", hover == "sty0", 8.8f);
        DrawChip(g, rSty[1], "斜体", Cfg.FontStyleName == "italic", hover == "sty1", 8.8f);
        DrawChip(g, rSty[2], "粗体", Cfg.FontStyleName == "bold", hover == "sty2", 8.8f);
        DrawChip(g, rSty[3], "粗斜", Cfg.FontStyleName == "bolditalic", hover == "sty3", 8.8f);

        // --- 右列 · 卡片 1：时间显示
        Card(g, new Rectangle(320, 64, 280, 120));
        DrawText(g, "时间显示", 334, 72, 9.5f, Color.FromArgb(162, 183, 197), false);
        DrawText(g, "时间格式", 334, 98, 9.5f, Color.FromArgb(210, 224, 233), false);
        DrawSeg(g, rSeg24, rSeg12, "24 小时制", "12 小时制", Cfg.Mode != "12");
        DrawText(g, "显示日期", 334, 130, 9.5f, Color.FromArgb(210, 224, 233), false);
        DrawToggle(g, rDate, Cfg.ShowDate, hover == "date");

        // --- 左列 · 卡片 2：窗口置顶
        Card(g, new Rectangle(20, 228, 285, 84));
        DrawText(g, "窗口置顶", 34, 236, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "让它一直待在最前面", 34, 252, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawToggle(g, rTop, Cfg.TopMost, hover == "top");

        // --- 右列 · 卡片 2：风力（一条杆，左端无风、右端最强，方向随机）
        Card(g, new Rectangle(320, 196, 280, 76));
        DrawText(g, "风力", 334, 204, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "往哪吹、几时停，它自己乱来", 376, 205, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawWindSlider(g);

        // --- 右列 · 卡片 3：透明底
        Card(g, new Rectangle(320, 284, 280, 84));
        DrawText(g, "透明底", 334, 292, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "背景不画，数字和动效都留着", 334, 308, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawChip(g, rClear, Cfg.ClearBg ? "已开启 · 点按关闭" : "开启透明底", Cfg.ClearBg, hover == "clear", 9f);

        // --- 左列 · 卡片 3：雨量
        Card(g, new Rectangle(20, 324, 285, 76));
        DrawText(g, "雨量", 34, 332, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "开「雨」之后才生效", 76, 333, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawChip(g, rRl0, Cfg.RainNames[0], Cfg.RainLv == 0, hover == "rl0", 9f);
        DrawChip(g, rRl1, Cfg.RainNames[1], Cfg.RainLv == 1, hover == "rl1", 9f);
        DrawChip(g, rRl2, Cfg.RainNames[2], Cfg.RainLv == 2, hover == "rl2", 9f);
        DrawChip(g, rRl3, Cfg.RainNames[3], Cfg.RainLv == 3, hover == "rl3", 9f);

        // --- 左列 · 卡片 4：主题配色
        Card(g, new Rectangle(20, 412, 285, 176));
        DrawText(g, "主题配色", 34, 420, 9.5f, Color.FromArgb(162, 183, 197), false);
        DrawText(g, "整套背景与字色", 100, 421, 8.4f, Color.FromArgb(140, 162, 178), false);
        DrawChip(g, rThemes, "打开主题库 · " + ThemeLibForm.__Total + " 套", false, hover == "themes", 9f);
        DrawText(g, "金属工艺", 34, 478, 9f, Color.FromArgb(210, 224, 233), false);
        DrawChip(g, rMs0, "拉丝", Cfg.MetalStyle == "brush", hover == "ms0", 9f);
        DrawChip(g, rMs1, "镜面", Cfg.MetalStyle == "mirror", hover == "ms1", 9f);
        DrawChip(g, rMs2, "哑光", Cfg.MetalStyle == "matte", hover == "ms2", 9f);
        DrawText(g, "动态", 34, 522, 9f, Color.FromArgb(210, 224, 233), false);
        DrawChip(g, rMo0, "无", Cfg.Motion == "none", hover == "mo0", 9f);
        DrawChip(g, rMo1, "雾", Cfg.MotionOn("fog"), hover == "mo1", 9f);
        DrawChip(g, rMo2, "雨", Cfg.MotionOn("rain"), hover == "mo2", 9f);
        DrawChip(g, rMo3, "阳光", Cfg.MotionOn("sun"), hover == "mo3", 9f);
        DrawChip(g, rMo4, "彩虹", Cfg.BowOn(), hover == "mo4", 9f);
        DrawChip(g, rMo5, "雪", Cfg.MotionOn("snow"), hover == "mo5", 9f);
        DrawText(g, "雾雨光雪可叠，彩虹单独开着", 34, 568, 7.8f, Color.FromArgb(140, 162, 178), false);

        // --- 右列 · 卡片 4：颜色（最下面）
        Card(g, new Rectangle(320, 380, 280, 208));
        DrawText(g, "颜色", 334, 388, 9.5f, Color.FromArgb(162, 183, 197), false);
        DrawText(g, "点色块改色，或进颜色库挑", 334, 402, 8.4f, Color.FromArgb(140, 162, 178), false);
        DrawColorRow(g, "背景", 334, rSw0, Cfg.Bg, hover == "sw0");
        DrawColorRow(g, "时间字", 334, rSw1, Cfg.TimeColor, hover == "sw1");
        DrawColorRow(g, "日期字", 334, rSw2, Cfg.DateColor, hover == "sw2");
        DrawChip(g, rMore, "打开颜色库 · " + PaletteForm.__Total + " 色", false, hover == "more", 9f);

        // --- 底部长条：雪的节奏（铺满 + 化雪 + 抖动，都作用在同一场雪上）
        Card(g, new Rectangle(20, 592, 580, 148));
        DrawText(g, "雪 · 铺满一窗", 34, 600, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "下多久把窗口铺满，满了就停雪", 34, 618, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawChip(g, rSfMinus, "−", false, hover == "sfm", 11f);
        DrawChip(g, rSfVal, Cfg.SnowFillMin + " 分钟", false, false, 9.5f);
        DrawChip(g, rSfPlus, "+", false, hover == "sfp", 11f);

        DrawText(g, "雪 · 化雪时长", 34, 654, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "化干净要多久，化完接着下一场", 34, 672, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawChip(g, rMlMinus, "−", false, hover == "mlm", 11f);
        DrawChip(g, rMlVal, MeltText(Cfg.MeltSec), false, false, 9.5f);
        DrawChip(g, rMlPlus, "+", false, hover == "mlp", 11f);

        DrawText(g, "雪 · 抖动", 34, 702, 9.5f, Color.FromArgb(226, 238, 246), false);
        DrawText(g, "风一吹雪面抖多厉害，0 就一动不动", 34, 720, 7.8f, Color.FromArgb(140, 162, 178), false);
        DrawJitSlider(g);

        // --- 底部
        DrawChip(g, rReset, "恢复默认", false, hover == "reset", 9.5f);
        DrawChip(g, rDone, "完成", true, hover == "done", 9.5f);

        // 按下反馈：被按住的目标缓慢亮起，松手后缓慢淡去
        if (pressT > 0.01f && pressKey != "")
        {
            foreach (var kv in hits)
            {
                if (kv.Value != pressKey) continue;
                using (var p = Round(kv.Key, 7))
                using (var b = new SolidBrush(Color.FromArgb((int)(78 * pressT), 255, 255, 255)))
                    g.FillPath(b, p);
                break;
            }
        }
    }

        // 风力滑块：「一条一杆」，左端无风、右端最强，拖着是连续值
// 中间一道竖线标零点，圆头拖到哪就是哪，文案也照它写「右风 · 中风」
    void DrawWindSlider(Graphics g)
    {
        int left = WLeft, right = WRight, cy = rWind.Y + rWind.Height / 2;
        float cx = left + Cfg.Wind * (right - left);
        bool hot = windDrag || hover == "wind";

        // 轨道
        using (var b = new SolidBrush(Color.FromArgb(38, 255, 255, 255)))
        using (var p = Round(new Rectangle(left, cy - 3, right - left, 6), 3))
            g.FillPath(b, p);

        // 一条杆：从左端（无风）往右填，填多长就是多少风量
        if (cx - left > 0.5f)
        {
            using (var b = new SolidBrush(Color.FromArgb(215, 146, 206, 180)))
            using (var p = Round(new RectangleF(left, cy - 3, Math.Max(2f, cx - left), 6), 3))
                g.FillPath(b, p);
        }

        // 滑块头：白圆 + 一圈描边，拖着的时候描边变亮
        using (var sh = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
            g.FillEllipse(sh, cx - 8.5f, cy - 7.5f, 17f, 17f);
        using (var b = new SolidBrush(Color.FromArgb(255, 251, 254, 253)))
            g.FillEllipse(b, cx - 7f, cy - 7f, 14f, 14f);
        using (var pen = new Pen(hot ? Color.FromArgb(240, 146, 206, 180) : Color.FromArgb(200, 176, 194, 202), 1.6f))
            g.DrawEllipse(pen, cx - 7f, cy - 7f, 14f, 14f);

        // 右侧：只报风量，两位小数；风往哪边吹不在这里显示，它自己随机
        string wtxt = Cfg.Wind < 0.005f ? "无风 0.00" : "风量 " + Cfg.Wind.ToString("0.00");
        bool calm = Math.Abs(Cfg.Wind) < 0.02f;
        using (var f = new Font("Microsoft YaHei UI", 8.6f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(calm ? Color.FromArgb(150, 162, 176) : Color.FromArgb(196, 158, 216, 190)))
        {
            SizeF ts = g.MeasureString(wtxt, f);
            g.DrawString(wtxt, f, b, 586 - ts.Width, cy - ts.Height / 2);
        }
    }

    const int WLeft = 348, WRight = 516;   // 轨道两端，右边给风量数字留位置

        // 横坐标换成风量：左端 0、右端 1
    void SetWindByX(int x)
    {
        float v = (x - WLeft) / (float)(WRight - WLeft);   // 一条杆：左端 0（无风），右端 1（最强）
        if (v > 1f) v = 1f;
        if (v < 0f) v = 0f;
        if (v < 0.01f) v = 0f;                            // 贴住最左端才是绝对无风
        if (Math.Abs(v - Cfg.Wind) < 0.0005f) return;
        Cfg.Wind = v;
        owner.RefreshLayout();
        Invalidate();
    }

    const int JDLeft = 300, JDRight = 506;   // 抖动滑杆两端，右边留给百分比

    // 雪面抖动滑杆：一条杆，最左端是完全不动（0）
    void DrawJitSlider(Graphics g)
    {
        int cy = rJit.Y + rJit.Height / 2;
        float k = Math.Max(0f, Math.Min(1f, Cfg.SnowJit / 100f));
        float cx = JDLeft + k * (JDRight - JDLeft);
        bool hot = jitDrag || hover == "sjit";

        using (var b = new SolidBrush(Color.FromArgb(38, 255, 255, 255)))
        using (var p = Round(new Rectangle(JDLeft, cy - 3, JDRight - JDLeft, 6), 3))
            g.FillPath(b, p);

        if (cx - JDLeft > 0.5f)
        {
            using (var b = new SolidBrush(Color.FromArgb(205, 184, 208, 226)))
            using (var p = Round(new RectangleF(JDLeft, cy - 3, Math.Max(2f, cx - JDLeft), 6), 3))
                g.FillPath(b, p);
        }

        using (var sh = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
            g.FillEllipse(sh, cx - 8.5f, cy - 7.5f, 17f, 17f);
        using (var b = new SolidBrush(Color.FromArgb(255, 251, 254, 253)))
            g.FillEllipse(b, cx - 7f, cy - 7f, 14f, 14f);
        using (var pen = new Pen(hot ? Color.FromArgb(240, 184, 208, 226) : Color.FromArgb(200, 176, 194, 202), 1.6f))
            g.DrawEllipse(pen, cx - 7f, cy - 7f, 14f, 14f);

        string vt = Cfg.SnowJit <= 0 ? "不动" : (Cfg.SnowJit + "%");
        using (var f = new Font("Microsoft YaHei UI", 8.6f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Cfg.SnowJit <= 0 ? Color.FromArgb(150, 162, 176) : Color.FromArgb(196, 196, 214, 226)))
        {
            SizeF ts = g.MeasureString(vt, f);
            g.DrawString(vt, f, b, 596 - ts.Width, cy - ts.Height / 2);
        }
    }

    void SetJitByX(int x)
    {
        float v = (x - JDLeft) / (float)(JDRight - JDLeft);
        if (v > 1f) v = 1f;
        if (v < 0f) v = 0f;
        int iv = (int)Math.Round(v * 100f);
        if (iv < 4) iv = 0;                    // 贴近最左端就是完全不动
        if (iv == Cfg.SnowJit) return;
        Cfg.SnowJit = iv;
        Invalidate();
    }

    void Card(Graphics g, Rectangle r)
    {
        using (var p = Round(r, 10))
        {
            using (var b = new SolidBrush(Color.FromArgb(16, 255, 255, 255))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(26, 255, 255, 255))) g.DrawPath(pen, p);
        }
    }

    void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold)
    {
        using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        {
            g.DrawString(text, f, b, x, y);
        }
    }

    void DrawCentered(Graphics g, string text, Rectangle r, float size, Color color, bool bold)
    {
        using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, b, r, fmt);
        }
    }

    // 名字太长（Franklin Gothic Medium 这种）就缩字号，绝不撑出格子
    void DrawCenteredFit(Graphics g, string text, Rectangle r, float size, Color color)
    {
        float fs = size;
        while (fs > 6.8f)
        {
            float w;
            using (var f = new Font("Microsoft YaHei UI", fs, FontStyle.Regular, GraphicsUnit.Pixel))
                w = g.MeasureString(text, f).Width;
            if (w <= r.Width - 8) break;
            fs -= 0.3f;
        }
        DrawCentered(g, text, r, fs, color, false);
    }

    void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold, Font fontOverride)
    {
        using (var b = new SolidBrush(color))
            g.DrawString(text, fontOverride, b, x, y);
    }

    void DrawChip(Graphics g, Rectangle r, string label, bool active, bool hot, float fs)
    {
        using (var p = Round(r, 7))
        {
            int a = active ? 70 : (hot ? 40 : 18);
            using (var b = new SolidBrush(Color.FromArgb(a, 255, 255, 255))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(active ? 120 : (hot ? 70 : 30), 255, 255, 255)))
                g.DrawPath(pen, p);
        }
        using (var f = new Font("Microsoft YaHei UI", fs, active ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(active ? 245 : 205, 240, 246, 251)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(label, f, b, r, fmt);
        }
    }

    void DrawSeg(Graphics g, Rectangle r1, Rectangle r2, string t1, string t2, bool firstOn)
    {
        var all = new Rectangle(r1.X, r1.Y, r2.Right - r1.X, r1.Height);
        using (var p = Round(all, 8))
        {
            using (var b = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(30, 255, 255, 255))) g.DrawPath(pen, p);
        }
        DrawSegHalf(g, r1, t1, firstOn, hover == "seg24");
        DrawSegHalf(g, r2, t2, !firstOn, hover == "seg12");
    }

    void DrawSegHalf(Graphics g, Rectangle r, string text, bool on, bool hot)
    {
        if (on)
        {
            using (var p = Round(new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), 6))
            {
                using (var b = new LinearGradientBrush(p.GetBounds(),
                          Color.FromArgb(70, 255, 255, 255), Color.FromArgb(46, 255, 255, 255), 90f))
                    g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawPath(pen, p);
            }
        }
        using (var f = new Font("Microsoft YaHei UI", 9.5f, on ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Color.FromArgb(on || hot ? 240 : 150, 236, 243, 249)))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, b, r, fmt);
        }
    }

    void DrawToggle(Graphics g, Rectangle r, bool on, bool hot)
    {
        using (var p = Round(r, r.Height / 2))
        {
            Color fill = on ? Color.FromArgb(190, 90, 210, 150) : Color.FromArgb(hot ? 46 : 28, 255, 255, 255);
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255))) g.DrawPath(pen, p);
        }
        int knob = r.Height - 6;
        int kx = on ? r.Right - knob - 3 : r.X + 3;
        using (var b = new SolidBrush(on ? Color.FromArgb(255, 12, 24, 18) : Color.FromArgb(220, 235, 243, 249)))
            g.FillEllipse(b, kx, r.Y + 3, knob, knob);
    }

    void DrawArrow(Graphics g, Rectangle r, bool right, bool hot)
    {
        if (hot)
            using (var p = Round(r, 6))
            using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                g.FillPath(b, p);
        using (var pen = new Pen(Color.FromArgb(hot ? 245 : 170, 235, 243, 249), 1.6f))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            if (right)
            {
                g.DrawLine(pen, cx - 3, cy - 4, cx + 2, cy);
                g.DrawLine(pen, cx + 2, cy, cx - 3, cy + 4);
            }
            else
            {
                g.DrawLine(pen, cx + 3, cy - 4, cx - 2, cy);
                g.DrawLine(pen, cx - 2, cy, cx + 3, cy + 4);
            }
        }
    }

    void DrawColorRow(Graphics g, string label, int labelX, Rectangle r, string hex, bool hot)
    {
        DrawText(g, label, labelX, r.Y + 9, 9.5f, Color.FromArgb(206, 220, 230), false);
        Color c = Cfg.C(hex);
        using (var p = Round(r, 6))
        {
            using (var b = new SolidBrush(c)) g.FillPath(b, p);
            using (var pen = new Pen(Color.FromArgb(hot ? 110 : 40, 255, 255, 255))) g.DrawPath(pen, p);
        }
        int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
        int ty = r.Y + (r.Height - 13) / 2;
        using (var f = new Font("Consolas", 9f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(lum > 140 ? Color.FromArgb(30, 34, 38) : Color.FromArgb(240, 245, 250)))
        {
            g.DrawString(hex.ToUpper(), f, b, r.X + 9, ty);
        }
        DrawText(g, "单击修改", r.Right + 12, ty, 8.5f, Color.FromArgb(170, 190, 204), false);
    }

    // ---------------------------------------------------------- 交互
    Point L(Point p)
    {
        return new Point((int)(p.X / UI), (int)(p.Y / UI));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        // 拖着滑块：手指到哪，档位就跟到哪
        if (windDrag)
        {
            SetWindByX(L(e.Location).X);
            return;
        }
        if (jitDrag)
        {
            SetJitByX(L(e.Location).X);
            return;
        }

        string h = Hit(L(e.Location));
        if (h != hover)
        {
            hover = h;
            Cursor = h == "" ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    string Hit(Point p)
    {
        foreach (var kv in hits)
            if (kv.Key.Contains(p)) return kv.Value;
        return "";
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Point pt = L(e.Location);

        // 风力滑块：按下就跳到该处，并进入拖动状态（不走普通点击流程，否则松手会再切一次）
        if (rWind.Contains(pt))
        {
            windDrag = true;
            SetWindByX(pt.X);
            return;
        }
        // 抖动滑杆：同样按下即跳、拖着连续调
        if (rJit.Contains(pt))
        {
            jitDrag = true;
            SetJitByX(pt.X);
            Invalidate();
            return;
        }

        string h = Hit(pt);
        if (h != "")
        {
            down = h;
            pressKey = h;
            fader.Start();
            Invalidate();
            return;
        }
        if (pt.Y < 56)
        {
            dragging = true;
            Glass.Drag(Handle);
            dragging = false;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (windDrag)
        {
            windDrag = false;
            Cfg.Save();                  // 松手才落盘，拖的过程中不反复写配置
            return;
        }
        if (jitDrag)
        {
            jitDrag = false;
            Cfg.Save();
            return;
        }
        if (down != "")
        {
            down = "";
            Invalidate();
        }
    }

    // 离屏自检：确认每个控件中心都能被命中
    public string __Probe()
    {
        var sb = new System.Text.StringBuilder();
        int miss = 0;
        if (Hit(C(rThemes)) != "themes") { miss++; sb.Append("MISS themes=").Append(Hit(C(rThemes))).Append("  "); }
        sb.Append("miss=").Append(miss);
        sb.Append(" | close=").Append(Hit(C(rClose))).Append(" done=").Append(Hit(C(rDone)))
          .Append(" reset=").Append(Hit(C(rReset))).Append(" more=").Append(Hit(C(rMore)))
          .Append(" themes=").Append(Hit(C(rThemes)))
          .Append(" top=").Append(Hit(C(rTop))).Append(" seg12=").Append(Hit(C(rSeg12)))
          .Append(" seg24=").Append(Hit(C(rSeg24))).Append(" date=").Append(Hit(C(rDate)))
          .Append(" sw0=").Append(Hit(C(rSw0))).Append(" sw2=").Append(Hit(C(rSw2)))
          .Append(" size3=").Append(Hit(C(rSizeChip3))).Append(" fontprev=").Append(Hit(C(rFontPrev)))
          .Append(" fontnext=").Append(Hit(C(rFontNext))).Append(" sizeprev=").Append(Hit(C(rSizePrev)))
          .Append(" sizenext=").Append(Hit(C(rSizeNext)))
          .Append(" ms0=").Append(Hit(C(rMs0))).Append(" ms1=").Append(Hit(C(rMs1)))
          .Append(" ms2=").Append(Hit(C(rMs2)))
          .Append(" mo0=").Append(Hit(C(rMo0))).Append(" mo1=").Append(Hit(C(rMo1)))
          .Append(" mo2=").Append(Hit(C(rMo2))).Append(" mo3=").Append(Hit(C(rMo3))).Append(" mo4=").Append(Hit(C(rMo4))).Append(" mo5=").Append(Hit(C(rMo5)))
          .Append(" clear=").Append(Hit(C(rClear)))
          .Append(" sfm=").Append(Hit(C(rSfMinus))).Append(" sfp=").Append(Hit(C(rSfPlus)))
          .Append(" mlm=").Append(Hit(C(rMlMinus))).Append(" mlp=").Append(Hit(C(rMlPlus)))
          .Append(" 铺满=").Append(Cfg.SnowFillMin).Append("分")
          .Append(" 化雪=").Append(Cfg.MeltSec).Append("秒")
          .Append(" sjit=").Append(Hit(C(rJit))).Append(" 抖动=").Append(Cfg.SnowJit);
        sb.Append(" | rl0=").Append(Hit(C(rRl0))).Append(" rl1=").Append(Hit(C(rRl1)))
          .Append(" rl2=").Append(Hit(C(rRl2))).Append(" rl3=").Append(Hit(C(rRl3)));
        sb.Append(" | wind=").Append(Hit(C(rWind))).Append(" 值=").Append(Cfg.Wind.ToString("0.00"))
          .Append(" 说明=").Append(Cfg.WindText());
        sb.Append(" | 窗口高=").Append(ClientSize.Height).Append(" 按钮底=").Append(rDone.Bottom);
        return sb.ToString();
    }

    static Point C(Rectangle r) { return new Point(r.X + r.Width / 2, r.Y + r.Height / 2); }

    // 自检用：把每个可点的位置都按一遍，看有没有点了没反应的
    public string __ClickAll()
    {
        var sb = new System.Text.StringBuilder();
        string keepMotion = Cfg.Motion, keepBg = Cfg.Bg, keepT = Cfg.TimeColor, keepD = Cfg.DateColor;
        int keepSize = Cfg.FontSize, keepRl = Cfg.RainLv, keepSf = Cfg.SnowFillMin, keepMl = Cfg.MeltSec, keepJit = Cfg.SnowJit;
        float keepWd = Cfg.Wind;
        string keepFont = Cfg.FontFamily, keepMs = Cfg.MetalStyle, keepSty = Cfg.FontStyleName;
        bool keepDate = Cfg.ShowDate, keepTop = Cfg.TopMost, keepClear = Cfg.ClearBg;
        bool fz0 = Cfg.Frozen;
        Cfg.Frozen = true;          // 逐个点的时候一律不落盘，免得中间值漏进用户配置
        int ok = 0, bad = 0, same = 0;
        string[] skip = { "close", "done", "more", "themes", "sw0", "sw1", "sw2" };   // 这几个会弹窗/关窗，单列
        foreach (var kv in hits)
        {
            string h = kv.Value;
            bool isSkip = false;
            foreach (var s in skip) if (s == h) { isSkip = true; break; }
            if (isSkip) continue;
            string before = State();
            try
            {
                Fire(h);
                string after = State();
                if (before == after)
                {
                    // 很可能这一项本来就是当前值（比如已经在「拉丝」上再点「拉丝」）：
                    // 再点一次，还是不变就记成「本来就是该值」，不算故障
                    Fire(h);
                    if (State() == before) { same++; sb.Append("SAME ").Append(h).Append(" "); }
                    else ok++;
                }
                else ok++;
            }
            catch (Exception ex)
            {
                bad++;
                sb.Append("ERR ").Append(h).Append("=").Append(ex.GetType().Name).Append(" ");
            }
        }
        // 复原用户设置
        Cfg.Motion = keepMotion; Cfg.Bg = keepBg; Cfg.TimeColor = keepT; Cfg.DateColor = keepD;
        Cfg.FontSize = keepSize; Cfg.RainLv = keepRl; Cfg.Wind = keepWd; Cfg.SnowFillMin = keepSf;
        Cfg.MeltSec = keepMl; Cfg.SnowJit = keepJit;
        Cfg.FontFamily = keepFont; Cfg.MetalStyle = keepMs; Cfg.FontStyleName = keepSty;
        Cfg.ShowDate = keepDate; Cfg.TopMost = keepTop; Cfg.ClearBg = keepClear;
        Cfg.Frozen = fz0;
        Cfg.Save();            // 自检点完必须把用户原设置写回去，不能留下「雪」之类的临时状态
        sb.Append(" | changed=").Append(ok).Append(" same=").Append(same).Append(" bad=").Append(bad);
        return sb.ToString();
    }

    string State()
    {
        return Cfg.Mode + "|" + Cfg.ShowDate + "|" + Cfg.TopMost + "|" + Cfg.FontSize + "|" + Cfg.FontFamily
             + "|" + Cfg.FontStyleName
             + "|" + Cfg.MetalStyle + "|" + Cfg.Motion + "|" + Cfg.RainLv + "|" + Cfg.Wind.ToString("0.00") + "|" + Cfg.ClearBg + "|" + Cfg.SnowFillMin + "|" + Cfg.MeltSec + "|" + Cfg.SnowJit;
    }

    // 点击分派：鼠标点击和自检都走这里
    void Fire(string h)
    {

        if (h == "close" || h == "done") { Close(); return; }
        if (h == "more")
        {
            using (var pf = new PaletteForm(owner))
            {
                pf.ShowDialog(this);
            }
            Invalidate();
            return;
        }
        if (h == "seg24") { Cfg.Mode = "24"; Done(); }
        else if (h == "seg12") { Cfg.Mode = "12"; Done(); }
        else if (h == "date") { Cfg.ShowDate = !Cfg.ShowDate; Done(); }
        else if (h == "top") { Cfg.TopMost = !Cfg.TopMost; Done(); }
        else if (h == "size0") { Cfg.FontSize = sizeList[0]; Done(); }
        else if (h == "size1") { Cfg.FontSize = sizeList[1]; Done(); }
        else if (h == "size2") { Cfg.FontSize = sizeList[2]; Done(); }
        else if (h == "size3") { Cfg.FontSize = sizeList[3]; Done(); }
        else if (h == "fontprev") { CycleFont(-1); }
        else if (h == "fontnext") { CycleFont(1); }
        else if (h == "sizeprev") { Cfg.FontSize = Math.Max(22, Cfg.FontSize - 4); Done(); }
        else if (h == "sizenext") { Cfg.FontSize = Math.Min(96, Cfg.FontSize + 4); Done(); }
        else if (h == "sty0") { Cfg.FontStyleName = "regular"; Done(); }
        else if (h == "sty1") { Cfg.FontStyleName = "italic"; Done(); }
        else if (h == "sty2") { Cfg.FontStyleName = "bold"; Done(); }
        else if (h == "sty3") { Cfg.FontStyleName = "bolditalic"; Done(); }
        else if (h == "sw0") { Pick("bg", Cfg.Bg); }
        else if (h == "sw1") { Pick("time", Cfg.TimeColor); }
        else if (h == "sw2") { Pick("date", Cfg.DateColor); }
        else if (h == "reset") { Cfg.Reset(); Done(); }
        else if (h == "ms0") { Cfg.MetalStyle = "brush"; Done(); }
        else if (h == "ms1") { Cfg.MetalStyle = "mirror"; Done(); }
        else if (h == "ms2") { Cfg.MetalStyle = "matte"; Done(); }
        else if (h == "mo0") { Cfg.Motion = "none"; Done(); }
        else if (h == "mo1") { Cfg.MotionToggle("fog"); Done(); }
        else if (h == "mo2") { Cfg.MotionToggle("rain"); Done(); }
        else if (h == "mo3") { Cfg.MotionToggle("sun"); Done(); }
        else if (h == "mo4") { Cfg.MotionSet("bow"); Done(); }
        else if (h == "mo5") { Cfg.MotionToggle("snow"); Done(); }
        else if (h == "sfm")
        {
            Cfg.SnowFillMin = Cfg.SnowFillMin <= 1 ? 20 : Cfg.SnowFillMin - 1;   // 到 1 再减就绕回 20
            Done();
        }
        else if (h == "sfp")
        {
            Cfg.SnowFillMin = Cfg.SnowFillMin >= 20 ? 1 : Cfg.SnowFillMin + 1;
            Done();
        }
        else if (h == "mlm")
        {
            Cfg.MeltSec = Cfg.MeltSec <= 5 ? 300 : Math.Max(5, Cfg.MeltSec - 5);    // 到 5 秒再减就绕回 5 分钟
            Done();
        }
        else if (h == "mlp")
        {
            Cfg.MeltSec = Cfg.MeltSec >= 300 ? 5 : Math.Min(300, Cfg.MeltSec + 5);  // 最长 5 分钟
            Done();
        }
        else if (h == "clear") { Cfg.ClearBg = !Cfg.ClearBg; Done(); }
        else if (h == "rl0") { Cfg.RainLv = 0; Done(); }
        else if (h == "rl1") { Cfg.RainLv = 1; Done(); }
        else if (h == "rl2") { Cfg.RainLv = 2; Done(); }
        else if (h == "rl3") { Cfg.RainLv = 3; Done(); }
        else if (h == "sjit") { Cfg.SnowJit = Cfg.SnowJit >= 100 ? 0 : Cfg.SnowJit + 25; Done(); }   // 自检用：0→25→50→75→100→0
        else if (h == "wind") { Cfg.Wind = Cfg.Wind >= 0.99f ? 0f : Cfg.Wind + 0.5f; Done(); }   // 自检用：0 → 0.5 → 1 → 0 扫一遍
        else if (h == "themes")
        {
            using (var tf = new ThemeLibForm(owner))
            {
                tf.ShowDialog(this);
            }
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        string h = Hit(L(e.Location));
        if (h == "") return;
        if (h == "wind") return;                 // 滑块在按下/拖动里就处理完了，别再切一次
        if (h == "close" || h == "done") { Close(); return; }
        Fire(h);
    }

    void CycleFont(int dir)
    {
        int idx = Array.IndexOf(fontList, Cfg.FontFamily);
        if (idx < 0) idx = 0;
        idx = (idx + dir + fontList.Length) % fontList.Length;
        Cfg.FontFamily = fontList[idx];
        Done();
    }

    void Pick(string key, string current)
    {
        using (var d = new ColorDialog())
        {
            d.Color = Cfg.C(current);
            d.FullOpen = true;
            if (d.ShowDialog(this) == DialogResult.OK)
            {
                string hex = Cfg.Hex(d.Color);
                if (key == "bg") { Cfg.Bg = hex; Cfg.Bg2 = ""; }   // 手动改背景就退出渐变底
                else if (key == "time") Cfg.TimeColor = hex;
                else Cfg.DateColor = hex;
                Done();
            }
        }
    }

    void Done()
    {
        Cfg.Save();
        owner.RefreshLayout();
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
