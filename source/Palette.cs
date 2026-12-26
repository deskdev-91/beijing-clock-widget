using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// 分类配色库：30 类 · 3500 色（每类 116~117 色：15 手工调配 + 同色系偏色/明暗衍生）
class PaletteForm : Form
{
    const float UI = 1.34f;

    readonly ClockForm owner;
    readonly Dictionary<Rectangle, string> hits = new Dictionary<Rectangle, string>();

    static readonly string[] catNames = { "基础", "莫兰迪", "霓虹", "马卡龙", "自然", "暖阳", "深海",
                                          "咖啡", "樱花", "极光", "蒸汽", "大地", "雾霭", "柑橘",
                                          "莓果", "薄荷", "香槟", "复古", "宝石", "和风",
                                          "水墨", "极地", "丛林", "沙海", "花火", "电子", "奶咖", "夜店", "灰阶",
                                          "精选" };

    // 手工调配的基础色板（每类 15 色）
    static readonly string[][] seedColors = new string[][]
    {
        new string[] { "#000000","#111111","#1C1F22","#2E3238","#3F454C","#6B7178",
                       "#9AA1A8","#C7CDD3","#E8EDF2","#FFFFFF","#F4F6F8","#0E1418",
                       "#08090A","#4A5057","#DDE3E8" },
        new string[] { "#A8A39B","#C2B8AE","#CFC6BC","#B7A99A","#9C9384","#8A8F8C",
                       "#A3B0A8","#93A5A0","#B5A9A0","#C7B8B2","#8F8A96","#B0AAB4",
                       "#B8B0A4","#A9B5AC","#BBA6A6" },
        new string[] { "#00F5D4","#00E5FF","#4DA3FF","#7C4DFF","#B14DFF","#FF3DAE",
                       "#FF4D6D","#FF7A00","#FFD400","#B6FF00","#39FF14","#00FF9D",
                       "#FF6E3D","#8AF0FF","#FFC2E8" },
        new string[] { "#FFD1DC","#FFE5B4","#FFF3B0","#D4F0C0","#B8E6DA","#B8D8F0",
                       "#C9C6F2","#E0C3F0","#F5C6D6","#FFE0CC","#E8F0C8","#D9E8F5",
                       "#FAD9C9","#CDEBD8","#E9DFF5" },
        new string[] { "#1B3B2F","#26543F","#3C6E4F","#5E8C61","#7FA86B","#A3BE8C",
                       "#C9D6A0","#6E5A3E","#8C6E4A","#B08968","#D9B382","#E6D5B8",
                       "#33603F","#8FAE74","#C9B088" },
        new string[] { "#3B1E0F","#6B2E12","#9C4012","#C25E1B","#E07B24","#F29E38",
                       "#FFC46B","#FFD9A0","#FFE9C7","#7A3B2E","#B4593F","#E08A6B",
                       "#4E2610","#F09234","#F7CBA0" },
        new string[] { "#050A18","#0A1220","#0E1B33","#12294D","#173B6B","#1F5288",
                       "#2A6FA8","#3E93C4","#66B7DE","#9AD4EC","#C9E9F5","#EAF7FC",
                       "#1A2E52","#4E8FBF","#8FC6E6" },
        new string[] { "#2A1B12","#3D2718","#4E3320","#5F4029","#6F4E33","#8A6547",
                       "#A67C5B","#C09A78","#D8B896","#E8D2B8","#F3E6D5","#1B120C",
                       "#563A26","#B58E6C","#E2C8AC" },
        new string[] { "#3A1520","#5C2233","#7E2F47","#A03C5B","#C24A70","#E05A87",
                       "#FF7FA8","#FFA5C2","#FFC2D6","#FFD9E4","#FFEAF1","#2B0F17",
                       "#8E3550","#E87898","#FFB8CC" },
        new string[] { "#04121A","#072430","#0A3A45","#0E5560","#137A72","#16A085",
                       "#22C1A8","#3FE0C0","#6FF3D8","#A5FFEA","#D6FFF7","#0B2430",
                       "#0F4A52","#2FD6B8","#8FF5E2" },
        new string[] { "#1A0B2E","#2B1147","#3D1A63","#4F2280","#6A2FA0","#8A3FC0",
                       "#B04FE0","#D96BF0","#F08CFF","#FFA6F0","#33E1FF","#12C4E0",
                       "#5E2B8A","#C06BE8","#EFA0FF" },
        new string[] { "#2B2418","#3C3322","#4E422B","#5F5235","#716140","#8A7850",
                       "#A08C63","#B69F78","#CBB592","#DDC9AC","#EBDCC6","#1F1A11",
                       "#52462F","#B4A07A","#D9C6A0" },
        new string[] { "#1E2429","#2A3138","#384249","#46525A","#56646D","#6C7B85",
                       "#84949E","#9DADB7","#B7C6CE","#D0DCE2","#E7EEF2","#12171B",
                       "#42505A","#A8B8C0","#D8E2E8" },
        new string[] { "#3A1F00","#5C3200","#7D4700","#9E5C00","#C07000","#E08400",
                       "#FF9A1F","#FFB347","#FFC96B","#FFDD95","#FFEFC2","#2A1700",
                       "#8A4C00","#FFA838","#FFDCA0" },
        new string[] { "#2A0A1E","#4A1030","#6B1544","#8C1A58","#AE206C","#D12A80",
                       "#EE4E9B","#FF7AB5","#FFA0CB","#FFC2DE","#FFE0EE","#1C0713",
                       "#9C2264","#F064A6","#FFB4D6" },
        new string[] { "#0A1F1C","#0F332C","#14473C","#1A5C4C","#21735E","#2A8C72",
                       "#38A98A","#52C6A3","#7DDFC0","#A9F0DA","#D2FBEF","#061412",
                       "#1F6B58","#4CCFA8","#A6F0DC" },
        new string[] { "#221A0E","#3A2C16","#523E20","#6B5029","#856434","#A17C41",
                       "#BF9852","#D9B36B","#EBCB8D","#F6E1B4","#FCF0D6","#17110A",
                       "#624A28","#CDA85C","#F2DCB0" },
        new string[] { "#2B241C","#3E3325","#574733","#6E5A40","#8A7254","#A88D6B",
                       "#C4AA84","#DCC7A4","#EBDCC0","#7A3B2E","#9C5540","#C07A5C",
                       "#6E5740","#B89674","#D8BC9C" },
        new string[] { "#0B3B2E","#0F5A46","#147A5E","#1A9C78","#2FBF95","#5CE0B8",
                       "#0A1A3B","#12306B","#1A4A9C","#2F6FD0","#5C97E8","#9CC3F5",
                       "#167A5E","#3E9CD8","#7CB4F0" },
        new string[] { "#2A1A1E","#4A2A30","#7A4048","#A8505C","#C86A72","#E08A90",
                       "#E8D8C0","#D8C8A8","#C0B090","#8A7A5C","#5C5040","#3A3428",
                       "#8C4650","#C8A088","#706048" },
        // ---- 水墨
        new string[] { "#08090B","#101214","#1A1D20","#262A2E","#343A3F","#4A5157",
                       "#646C73","#868F97","#AEB7BE","#D2D9DE","#EDF1F4","#F8FAFB",
                       "#14171A","#5A6268","#C4CDD3" },
        // ---- 极地
        new string[] { "#040A12","#071A26","#0B2A38","#0F3A4A","#17566A","#2E7E92",
                       "#5AA8B8","#8FCAD8","#BFE4EC","#DFF2F7","#F2FAFD","#FFFFFF",
                       "#1E4A5E","#6FB4C8","#C8E8F0" },
        // ---- 丛林
        new string[] { "#06120C","#0A1E12","#0F2C18","#17421F","#1F5C28","#2E7A34",
                       "#449A44","#66B85C","#8FD07C","#B8E4A0","#DCF2C8","#F2FAE0",
                       "#12341C","#56A854","#A8DC88" },
        // ---- 沙海
        new string[] { "#120E08","#1E1810","#2C2216","#3E301E","#564228","#6E5434",
                       "#8A6A44","#A8885C","#C4A87C","#DCC8A0","#EFE0C4","#F8F0DC",
                       "#4A3820","#B89268","#E8D4B0" },
        // ---- 花火
        new string[] { "#06050A","#120810","#2A0A18","#4A0E20","#7A1430","#B01E3C",
                       "#E03A50","#FF6A6A","#FF9C6A","#FFC85C","#FFE89C","#FFF6D8",
                       "#5A1228","#FF8A4C","#FFD97C" },
        // ---- 电子
        new string[] { "#060A08","#0A1210","#0E1A18","#122622","#16403A","#1E6A5C",
                       "#2E9C82","#4FC8A0","#7FE8C0","#B0F8DC","#D8FFF0","#F0FFFA",
                       "#125A4C","#66D8B8","#C0F8E4" },
        // ---- 奶咖
        new string[] { "#241A12","#33261A","#463424","#5A442E","#6E5438","#866A48",
                       "#A08460","#B8A080","#CDBBA0","#DED0B8","#EFE6D6","#F8F2E8",
                       "#624A34","#B8A088","#E8DCC8" },
        // ---- 夜店
        new string[] { "#08060C","#140A18","#22102A","#34163C","#4A1E52","#64286A",
                       "#843484","#A8448C","#C85C94","#E07C98","#F0A0A8","#FFC8C0",
                       "#56226A","#B85C9C","#E894B0" },
        // ---- 灰阶
        new string[] { "#0A0B0C","#141517","#1E2022","#2A2C2F","#383B3E","#4A4D50",
                       "#626568","#7E8184","#9A9DA0","#B8BBBE","#D4D7DA","#EDEFF1",
                       "#323538","#8C8F92","#C4C7CA" },
        // ---- 精选（15 色）
        new string[] { "#0F1A20","#FF6F61","#FFB86B","#FFE066","#8BD450",
                       "#4FD1C5","#4A9EFF","#9B7BFF","#FF7BC0","#F5F0EA",
                       "#FF3D6E","#5CFFC8","#FFD36E","#2B2B33","#3EE0A8" }
    };

    const int TargetTotal = 3500;         // 全库目标色数，按分类均分
    static readonly string[][] catColors;

    // 在种子色上衍生：色相轻微偏移 + 饱和度浮动 + 明暗浮动，保持同一色系但不重样
    static string[] Grow(string[] seed, int extra, int ci)
    {
        var list = new List<string>(seed);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in seed) seen.Add(s);
        var rnd = new Random(7919 * (ci + 1) + 13);
        for (int k = 0; k < extra; k++)
        {
            Color s0 = Cfg.C(seed[k % seed.Length]);
            double h, s, v;
            ToHsv(s0, out h, out s, out v);
            double hue = (h + 14 - rnd.NextDouble() * 28 + 360) % 360;
            double sat = Clamp01(s * (s < 0.12 ? 0.85 + rnd.NextDouble() * 0.20     // 近中性色别染上色偏
                                                 : 0.74 + rnd.NextDouble() * 0.52));
            double dl = rnd.NextDouble() * 2 - 1;                  // -1 压暗 … +1 提亮
            if (dl > 0 && 1 - v < 0.06) dl = -dl;                  // 已经接近纯白就只能压暗
            if (dl < 0 && v < 0.06) dl = -dl;                      // 已经接近纯黑就只能提亮
            double vv = Clamp01(v + dl * (dl >= 0 ? 1 - v : v) * 0.92);
            string hex = Cfg.Hex(FromHsv(hue, sat, vv));
            for (int guard = 0; guard < 6 && seen.Contains(hex); guard++)   // 撞色就再挪一点
            {
                vv = Clamp01(vv + (guard % 2 == 0 ? 0.012 : -0.012) * (guard + 1));
                hex = Cfg.Hex(FromHsv(hue, sat, vv));
            }
            seen.Add(hex);
            list.Add(hex);
        }
        return list.ToArray();
    }

    static double Clamp01(double x) { return x < 0 ? 0 : (x > 1 ? 1 : x); }
    static int Clamp255(double x) { int i = (int)Math.Round(x); return i < 0 ? 0 : (i > 255 ? 255 : i); }

    static void ToHsv(Color c, out double h, out double s, out double v)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
        v = mx;
        double d = mx - mn;
        s = mx <= 0 ? 0 : d / mx;
        if (d <= 0) { h = 0; return; }
        if (mx == r) h = ((g - b) / d) % 6;
        else if (mx == g) h = (b - r) / d + 2;
        else h = (r - g) / d + 4;
        h *= 60;
        if (h < 0) h += 360;
    }

    static Color FromHsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        return Color.FromArgb(Clamp255((r + m) * 255), Clamp255((g + m) * 255), Clamp255((b + m) * 255));
    }

    static PaletteForm()
    {
        int seedTotal = 0;
        for (int c = 0; c < seedColors.Length; c++) seedTotal += seedColors[c].Length;
        int extras = TargetTotal - seedTotal;
        int per = extras / seedColors.Length, rem = extras - per * seedColors.Length;
        catColors = new string[seedColors.Length][];
        for (int c = 0; c < seedColors.Length; c++)
            catColors[c] = Grow(seedColors[c], per + (c < rem ? 1 : 0), c);
    }

    // 每个分类实际有几色（数量取自 catColors 各组长度）
    static int CatCount(int c)
    {
        if (c < 0 || c >= catColors.Length) return 0;
        return catColors[c].Length;
    }

    public static int __Total { get { return TotalColors(); } }

    static int TotalColors()
    {
        int n = 0;
        foreach (var a in catColors) n += a.Length;
        return n;
    }

    const int perPage = 18;             // 一页 18 格，多了翻页
    static int page;

    static int PageCount(int c)
    {
        int n = CatCount(c);
        return n == 0 ? 1 : (n + perPage - 1) / perPage;
    }

    int cat;
    int target;              // 0 背景 1 时间字 2 日期字
    Rectangle rClose, rPrev, rNext;
    Rectangle[] rCat = new Rectangle[32];
    Rectangle[] rTarget = new Rectangle[3];
    Rectangle[] rSwatch = new Rectangle[18];
    Rectangle rDone;
    string hover = "";
    Bitmap bgCache;

    public PaletteForm(ClockForm owner)
    {
        this.owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = owner.TopMost;
        ClientSize = new Size((int)(520 * UI), (int)(410 * UI));
        DoubleBuffered = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = "颜色库";

        rClose = new Rectangle(486, 14, 20, 20);
        rPrev = new Rectangle(398, 14, 22, 22);
        rNext = new Rectangle(452, 14, 22, 22);
        for (int i = 0; i < 3; i++) rTarget[i] = new Rectangle(34 + i * 104, 58, 96, 26);
        for (int i = 0; i < catNames.Length; i++)
            rCat[i] = new Rectangle(34 + (i % 6) * 78, 92 + (i / 6) * 28, 70, 24);
        for (int i = 0; i < rSwatch.Length; i++)
            rSwatch[i] = new Rectangle(34 + (i % 6) * 78, 240 + (i / 6) * 42, 70, 36);
        rDone = new Rectangle(212, 366, 96, 30);

        hits.Clear();
        hits[rClose] = "close";
        for (int i = 0; i < 3; i++) hits[rTarget[i]] = "t" + i;
        for (int i = 0; i < catNames.Length; i++) hits[rCat[i]] = "c" + i;
        hits[rDone] = "done";
        SyncSwatchHits();
        SyncPagerHits();
    }

    Point L(Point p) { return new Point((int)(p.X / UI), (int)(p.Y / UI)); }

    // 切换分类 / 翻页后重算有效色块（超出本页的空格不算命中）
    void SyncSwatchHits()
    {
        int n = CatCount(cat);
        int first = page * perPage;
        for (int i = 0; i < rSwatch.Length; i++)
        {
            int gi = first + i;
            if (gi < n) hits[rSwatch[i]] = "s" + gi;
            else hits.Remove(rSwatch[i]);
        }
    }

    void SyncPagerHits()
    {
        int pc = PageCount(cat);
        if (pc > 1)
        {
            if (page > 0) hits[rPrev] = "prev"; else hits.Remove(rPrev);
            if (page < pc - 1) hits[rNext] = "next"; else hits.Remove(rNext);
        }
        else { hits.Remove(rPrev); hits.Remove(rNext); }
    }

    string Hit(Point p)
    {
        foreach (var kv in hits)
            if (kv.Key.Contains(p)) return kv.Value;
        return "";
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        using (var p = Round(new Rectangle(0, 0, Width, Height), (int)(14 * UI)))
            Region = new Region(p);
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
            Blob(g, Width * 0.18f, Height * 0.14f, Width * 0.58f, Color.FromArgb(74, 38, 148, 168));
            Blob(g, Width * 0.88f, Height * 0.42f, Width * 0.52f, Color.FromArgb(56, 92, 78, 196));
            Blob(g, Width * 0.32f, Height * 0.92f, Width * 0.60f, Color.FromArgb(48, 26, 120, 96));
            using (var noise = new Bitmap(64, 64))
            {
                var rnd = new Random(13);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        noise.SetPixel(x, y, Color.FromArgb(rnd.Next(0, 255) > 128 ? 10 : 0, 255, 255, 255));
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

        if (bgCache == null) bgCache = MakeBackground();
        g.DrawImageUnscaled(bgCache, 0, 0);
        using (var p = Round(new Rectangle(0, 0, Width - 1, Height - 1), (int)(14 * UI)))
        using (var pen = new Pen(Color.FromArgb(64, 255, 255, 255)))
            g.DrawPath(pen, p);

        g.ScaleTransform(UI, UI);

        DrawText(g, "颜色库", 24, 16, 14f, Color.FromArgb(240, 246, 251), true);
        DrawText(g, TotalColors() + " 色 · 先选要改的部位，再点色块立即生效", 24, 38, 8.6f, Color.FromArgb(162, 183, 197), false);
        DrawChip(g, rClose, "✕", false, hover == "close", 9f);

        // 分页箭头
        int pc = PageCount(cat);
        if (pc > 1)
        {
            DrawChip(g, rPrev, "‹", false, hover == "prev", 12f);
            DrawChip(g, rNext, "›", false, hover == "next", 12f);
            using (var f = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(196, 214, 226)))
            {
                var fmt = new StringFormat();
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString((page + 1) + "/" + pc, f, b,
                    new RectangleF(420, 14, 32, 22), fmt);
            }
        }

        // 目标
        string[] tg = { "背景", "时间字", "日期字" };
        string[] tv = { Cfg.Bg, Cfg.TimeColor, Cfg.DateColor };
        for (int i = 0; i < 3; i++)
        {
            DrawChip(g, rTarget[i], tg[i], target == i, hover == "t" + i, 9f);
            Color c = Cfg.C(tv[i]);
            using (var b = new SolidBrush(c))
            using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255)))
            {
                var dot = new Rectangle(rTarget[i].X + 12, rTarget[i].Y + 8, 16, 16);
                g.FillEllipse(b, dot);
                g.DrawEllipse(pen, dot);
            }
        }

        // 分类
        for (int i = 0; i < catNames.Length; i++)
            DrawChip(g, rCat[i], catNames[i], cat == i, hover == "c" + i, 8.6f);

        // 色块（当前页）
        var colors = catColors[cat];
        int n = CatCount(cat);
        int first = page * perPage;
        for (int i = 0; i < perPage; i++)
        {
            int gi = first + i;
            if (gi >= n) break;
            Color c = Cfg.C(colors[gi]);
            using (var p = Round(rSwatch[i], 7))
            {
                using (var b = new SolidBrush(c)) g.FillPath(b, p);
                bool hot = hover == "s" + gi;
                using (var pen = new Pen(Color.FromArgb(hot ? 220 : 70, 255, 255, 255), hot ? 2f : 1f))
                    g.DrawPath(pen, p);
            }
            int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
            using (var f = new Font("Consolas", 7.6f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(lum > 140 ? Color.FromArgb(30, 34, 38) : Color.FromArgb(240, 245, 250)))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.DrawString(colors[gi].Substring(1), f, b, rSwatch[i].X + 6, rSwatch[i].Y + 21);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            }
        }

        DrawChip(g, rDone, "完成", true, hover == "done", 9.5f);
    }

    static void DrawText(Graphics g, string text, int x, int y, float size, Color color, bool bold)
    {
        using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular,
                                GraphicsUnit.Pixel))
        using (var b = new SolidBrush(color))
            g.DrawString(text, f, b, x, y);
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
            if (label != "背景" && label != "时间字" && label != "日期字")
                g.DrawString(label, f, b, r, fmt);
            else
                g.DrawString(label, f, b, new Rectangle(r.X + 30, r.Y, r.Width - 30, r.Height), fmt);
        }
    }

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
        if (e.Button == MouseButtons.Left && L(e.Location).Y < 50 && Hit(L(e.Location)) == "")
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        string h = Hit(L(e.Location));
        if (h == "") return;
        if (h == "close" || h == "done") { Close(); return; }
        if (h == "prev" || h == "next")
        {
            int np = page + (h == "next" ? 1 : -1);
            if (np >= 0 && np < PageCount(cat)) { page = np; SyncSwatchHits(); SyncPagerHits(); Invalidate(); }
            return;
        }
        if (h.StartsWith("t")) { target = int.Parse(h.Substring(1)); Invalidate(); return; }
        if (h.StartsWith("c")) { cat = int.Parse(h.Substring(1)); page = 0; SyncSwatchHits(); SyncPagerHits(); Invalidate(); return; }
        if (h.StartsWith("s"))
        {
            int gi = int.Parse(h.Substring(1));
            if (gi < CatCount(cat)) Apply(catColors[cat][gi]);
            return;
        }
    }

    void Apply(string hex)
    {
        if (target == 0) Cfg.Bg = hex;
        else if (target == 1) Cfg.TimeColor = hex;
        else Cfg.DateColor = hex;
        Cfg.Save();
        owner.RefreshLayout();
        Invalidate();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    // 离屏自检用
    public void __SetCat(int i) { __SetCatPage(i, 0); }
    public void __SetCatPage(int i, int p)
    {
        if (i < 0 || i >= catNames.Length) return;
        cat = i;
        page = (p >= 0 && p < PageCount(i)) ? p : 0;
        SyncSwatchHits();
        SyncPagerHits();
    }
    public int __CatCount { get { return catNames.Length; } }
    public string[] __CatNames { get { return catNames; } }
    public string[] __Colors(int i) { return catColors[i]; }

    // 离屏自检：把全部色块逐个"点"一遍，看命中区和取色对不对
    public string __ClickAll()
    {
        var sb = new System.Text.StringBuilder();
        string keepBg = Cfg.Bg, keepT = Cfg.TimeColor, keepD = Cfg.DateColor;
        int keepTg = target;
        int miss = 0, ok = 0, bad = 0;
        for (int c = 0; c < catNames.Length; c++)
        {
            int pages = PageCount(c);
            for (int p = 0; p < pages; p++)
            {
                __SetCatPage(c, p);
                int n = CatCount(c);
                for (int i = 0; i < rSwatch.Length; i++)
                {
                    int gi = page * perPage + i;
                    var pt = new Point(rSwatch[i].X + 12, rSwatch[i].Y + 12);
                    string h = Hit(pt);
                    if (gi < n)
                    {
                        if (h != "s" + gi) { miss++; sb.Append("MISS c").Append(c).Append(" s").Append(gi).Append(" "); }
                        string want = catColors[c][gi];
                        target = 0;
                        Apply(want);
                        if (string.Compare(Cfg.Bg, want, true) != 0) { bad++; sb.Append("BAD c").Append(c).Append(" s").Append(gi).Append(" "); }
                        else ok++;
                    }
                    else if (h != "") { miss++; sb.Append("GHOST c").Append(c).Append(" s").Append(gi).Append(" "); }
                }
            }
        }
        Cfg.Bg = keepBg; Cfg.TimeColor = keepT; Cfg.DateColor = keepD;
        target = keepTg;
        __SetCat(0);
        Invalidate();
        return sb.ToString() + "palette total=" + TotalColors() + " ok=" + ok + " bad=" + bad + " miss=" + miss;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
