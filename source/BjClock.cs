using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Cfg
{
    public static string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BeijingClock", "config.ini");
    public static bool Frozen;                  // true 时不落盘（离屏截图专用）

    public static string Mode = "24";          // 24 / 12
    public static string Bg = "#0E1418";
    public static string Bg2 = "";            // 第二背景色：非空则为渐变底色
    public static string TimeColor = "#6EF7A0";
    public static string DateColor = "#6E8A7C";
    public static string FontFamily = "Segoe UI";
    public static string FontStyleName = "bold";      // 字形：regular 常规 / italic 斜体 / bold 粗体 / bolditalic 粗斜体
    public static int FontSize = 54;

    // 字形名 → GDI+ 的 FontStyle；认不出来的当粗体（老版本的表现）
    public static System.Drawing.FontStyle FontStyleOf(string s)
    {
        switch ((s ?? "").ToLowerInvariant())
        {
            case "regular": return System.Drawing.FontStyle.Regular;
            case "italic": return System.Drawing.FontStyle.Italic;
            case "bolditalic": return System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic;
            default: return System.Drawing.FontStyle.Bold;
        }
    }
    public static bool ShowDate = true;
    public static bool TopMost = true;
    public static bool Metal = false;        // 金属质感：只有「金属」分类的主题开启
    public static string MetalStyle = "brush";   // 金属工艺：brush 拉丝 / mirror 镜面 / matte 哑光
    public static string Motion = "none";        // 动态背景：fog / rain / sun 可组合（+ 连接），lock（锁屏）、bow（彩虹）单独存在；none 表示全关
    public static bool ClearBg = false;          // 透明底：不画背景，只留数字和动效（可和雾/雨/阳光叠加）
    public static int RainLv = 2;                // 雨量：0 毛毛雨 / 1 小雨 / 2 中雨 / 3 大雨
    public static readonly string[] RainNames = { "毛毛雨", "小雨", "中雨", "大雨" };
    public static float Wind = 0f;               // 风力强度：0 完全无风 / 1 最强。方向不归它管，风自己随机换向
    public static int SnowFillMin = 5;           // 雪铺满一窗要几分钟（1~20）：满了就停，化干净再接着下
    public static int MeltSec = 25;              // 化雪要几秒（5~300，最长 5 分钟）：跟铺满时长同一条循环
    public static int SnowJit = 35;              // 雪面抖动强弱 0~100（0 = 完全静止，100 = 抖得最狠）

    // 只有强弱，没有左右——风往哪边吹是它自己的事
    public static string WindText()
    {
        if (Wind < 0.02f) return "无风";
        return Wind < 0.34f ? "微风" : (Wind < 0.68f ? "中风" : "强风");
    }

    // 雾、雨、阳光可以同时开着：判断某个效果是否启用
    public static bool MotionOn(string k)
    {
        if (string.IsNullOrEmpty(Motion) || Motion == "none") return false;
        return ("+" + Motion + "+").IndexOf("+" + k + "+") >= 0;
    }

    public static void MotionToggle(string k)
    {
        bool f = MotionOn("fog"), r = MotionOn("rain"), s = MotionOn("sun"), n = MotionOn("snow");
        if (k == "fog") f = !f;
        else if (k == "rain") r = !r;
        else if (k == "snow") n = !n;
        else s = !s;
        string m = "";
        if (f) m += "fog";
        if (r) m += (m == "" ? "" : "+") + "rain";
        if (s) m += (m == "" ? "" : "+") + "sun";
        if (n) m += (m == "" ? "" : "+") + "snow";
        Motion = m == "" ? "none" : m;
    }

    public static void MotionSet(string combo)
    {
        // 彩虹是独立的文字动效，三个变体各占一个值
        if (combo != null && combo.IndexOf("bow") >= 0)
        {
            Motion = combo.IndexOf("bow2") >= 0 ? "bow2" : (combo.IndexOf("bow3") >= 0 ? "bow3" : "bow");
            return;
        }
        // 锁屏是独立主题，不跟雾/雨/阳光组合
        if (combo != null && combo.IndexOf("lock") >= 0) { Motion = "lock"; return; }
        string m = "";
        if (combo.IndexOf("fog") >= 0) m += "fog";
        if (combo.IndexOf("rain") >= 0) m += (m == "" ? "" : "+") + "rain";
        if (combo.IndexOf("sun") >= 0) m += (m == "" ? "" : "+") + "sun";
        if (combo.IndexOf("snow") >= 0) m += (m == "" ? "" : "+") + "snow";
        Motion = m == "" ? "none" : m;
    }

    // 彩虹文字：字面横着一道色环，色相自己往前滚
    public static bool BowOn()
    {
        return Motion == "bow" || Motion == "bow2" || Motion == "bow3";
    }

    // 变体参数：周期（秒走一圈）、饱和度、亮度
    public static void BowArgs(out double cycle, out float sat, out float lit)
    {
        if (Motion == "bow2") { cycle = 3.4; sat = 1.0f; lit = 0.60f; }
        else if (Motion == "bow3") { cycle = 15.0; sat = 0.42f; lit = 0.74f; }
        else { cycle = 8.0; sat = 0.84f; lit = 0.62f; }
    }

    // HSL 色环上的一个点：h 0..1 → 颜色
    public static Color BowHue(float h, float sat, float lit)
    {
        h = h - (float)Math.Floor(h);
        float c = (1f - Math.Abs(2f * lit - 1f)) * sat;
        float x = c * (1f - Math.Abs((h * 6f) % 2f - 1f));
        float m = lit - c / 2f;
        float r, g, b;
        int seg = (int)(h * 6f) % 6;
        if (seg == 0) { r = c; g = x; b = 0; }
        else if (seg == 1) { r = x; g = c; b = 0; }
        else if (seg == 2) { r = 0; g = c; b = x; }
        else if (seg == 3) { r = 0; g = x; b = c; }
        else if (seg == 4) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromArgb(255,
            (int)Math.Round(Math.Min(1f, Math.Max(0f, r + m)) * 255),
            (int)Math.Round(Math.Min(1f, Math.Max(0f, g + m)) * 255),
            (int)Math.Round(Math.Min(1f, Math.Max(0f, b + m)) * 255));
    }
    public static bool AlarmOn = false;
    public static string AlarmTime = "07:30";

    public class AlarmEntry
    {
        public int H, M;
        public bool On;
        public int Days;          // 位掩码：0=周一 … 6=周日，127=每天

        public AlarmEntry(int h, int m, bool on) : this(h, m, on, 127) { }

        public AlarmEntry(int h, int m, bool on, int days)
        {
            H = h; M = m; On = on;
            Days = (days & 0x7F) == 0 ? 127 : (days & 0x7F);
        }

        public string Time { get { return H.ToString("00") + ":" + M.ToString("00"); } }

        public static readonly string[] DayNames = new string[] { "一", "二", "三", "四", "五", "六", "日" };

        public string DaysText
        {
            get
            {
                if (Days >= 127) return "每天";
                if (Days == 0x1F) return "工作日";
                if (Days == 0x60) return "周末";
                var sb = new StringBuilder();
                for (int i = 0; i < 7; i++)
                {
                    if ((Days & (1 << i)) == 0) continue;
                    if (sb.Length > 0) sb.Append(" ");
                    sb.Append(DayNames[i]);
                }
                return sb.ToString();
            }
        }

        // 周日 DayOfWeek=0，换算成 周一=0 的下标
        public bool HitToday(DayOfWeek w)
        {
            int idx = ((int)w + 6) % 7;
            return (Days & (1 << idx)) != 0;
        }
    }

    public static List<AlarmEntry> Alarms = new List<AlarmEntry>();

    // 把「有没有开启的闹钟 / 最近一条开启的闹钟」同步到旧字段，供托盘与小窗显示
    public static void MirrorAlarms()
    {
        AlarmOn = false;
        foreach (AlarmEntry a in Alarms)
        {
            if (a.On) { AlarmOn = true; AlarmTime = a.Time; break; }
        }
    }

    public static void Reset()
    {
        Mode = "24"; Bg = "#0E1418"; Bg2 = ""; TimeColor = "#6EF7A0"; DateColor = "#6E8A7C";
        FontFamily = "Segoe UI"; FontStyleName = "bold"; FontSize = 54; ShowDate = true; TopMost = true; Metal = false; MetalStyle = "brush"; Motion = "none"; ClearBg = false;
    }

    public static void Load()
    {
        try
        {
            if (!File.Exists(Path)) return;
            foreach (string line in File.ReadAllLines(Path, Encoding.UTF8))
            {
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                string k = line.Substring(0, i).Trim();
                string v = line.Substring(i + 1).Trim();
                switch (k)
                {
                    case "mode": Mode = v; break;
                    case "bg": Bg = v; break;
                    case "bg2": Bg2 = v; break;
                    case "time": TimeColor = v; break;
                    case "date": DateColor = v; break;
                    case "font": FontFamily = v; break;
                    case "style": FontStyleName = v; break;
                    case "size": int.TryParse(v, out FontSize); break;
                    case "showdate": ShowDate = v == "1"; break;
                    case "topmost": TopMost = v == "1"; break;
                    case "metal": Metal = v == "1"; break;
                    case "metals": if (v == "mirror" || v == "matte" || v == "brush") MetalStyle = v; break;
                    case "motion": MotionSet(v); break;
                    case "clearbg": ClearBg = v == "1"; break;
                    case "rainlevel": { int lv; if (int.TryParse(v, out lv) && lv >= 0 && lv <= 3) RainLv = lv; break; }
                    case "windp": { int wp; if (int.TryParse(v, out wp) && wp >= -100 && wp <= 100) Wind = wp / 100f; break; }
                    case "wind": { float wf; if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out wf)) { if (wf < 0f) wf = -wf; if (wf <= 1f) Wind = wf; } break; }   // 杆只管风量 0~1；老配置里的左右值取绝对值
                    case "snowfill": { int sf; if (int.TryParse(v, out sf) && sf >= 1 && sf <= 20) SnowFillMin = sf; break; }
                    case "meltsec": { int ms; if (int.TryParse(v, out ms) && ms >= 5 && ms <= 300) MeltSec = ms; break; }
                    case "snowjit": { int sj; if (int.TryParse(v, out sj) && sj >= 0 && sj <= 100) SnowJit = sj; break; }
                    case "alarmon": AlarmOn = v == "1"; break;
                    case "alarmtime": if (v.Length >= 4) AlarmTime = v; break;
                    case "alarms":
                        Alarms.Clear();
                        foreach (string part in v.Split('|'))
                        {
                            string[] f = part.Split(':');
                            if (f.Length < 3) continue;
                            int h, m;
                            if (!int.TryParse(f[0], out h) || !int.TryParse(f[1], out m)) continue;
                            if (h < 0 || h > 23 || m < 0 || m > 59) continue;
                            if (Alarms.Count >= 5) break;
                            int days = 127;
                            if (f.Length >= 4) { int dd; if (int.TryParse(f[3], out dd) && dd > 0 && dd <= 127) days = dd; }
                            Alarms.Add(new AlarmEntry(h, m, f[2] == "1", days));
                        }
                        break;
                }
            }
            if (FontSize < 24 || FontSize > 110) FontSize = 54;
            // 兼容旧配置：只有单个闹钟时迁移成一条列表
            if (Alarms.Count == 0 && AlarmOn)
            {
                var parts = AlarmTime.Split(':');
                int h, m;
                if (parts.Length == 2 && int.TryParse(parts[0], out h) && int.TryParse(parts[1], out m))
                    Alarms.Add(new AlarmEntry(h, m, true));
            }
            MirrorAlarms();
        }
        catch { }
    }

    public static void Save()
    {
        if (Frozen) return;                 // 离屏自检时不许写盘，避免污染用户配色
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            MirrorAlarms();
            var sb = new StringBuilder();
            sb.AppendLine("mode=" + Mode);
            sb.AppendLine("bg=" + Bg);
            sb.AppendLine("bg2=" + Bg2);
            sb.AppendLine("time=" + TimeColor);
            sb.AppendLine("date=" + DateColor);
            sb.AppendLine("font=" + FontFamily);
            sb.AppendLine("style=" + FontStyleName);
            sb.AppendLine("size=" + FontSize.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("showdate=" + (ShowDate ? "1" : "0"));
            sb.AppendLine("topmost=" + (TopMost ? "1" : "0"));
            sb.AppendLine("metal=" + (Metal ? "1" : "0"));
            sb.AppendLine("metals=" + MetalStyle);
            sb.AppendLine("motion=" + Motion);
            sb.AppendLine("clearbg=" + (ClearBg ? "1" : "0"));
            sb.AppendLine("rainlevel=" + RainLv.ToString(CultureInfo.InvariantCulture));
            // 千分位存，滑杆每一像素都能落到不同的值，不是 100 档
            sb.AppendLine("wind=" + Wind.ToString("0.000", CultureInfo.InvariantCulture));
            sb.AppendLine("snowfill=" + SnowFillMin.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("meltsec=" + MeltSec.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("snowjit=" + SnowJit.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("alarmon=" + (AlarmOn ? "1" : "0"));
            sb.AppendLine("alarmtime=" + AlarmTime);
            var list = new StringBuilder();
            foreach (AlarmEntry a in Alarms)
            {
                if (list.Length > 0) list.Append("|");
                list.Append(a.Time).Append(":").Append(a.On ? "1" : "0").Append(":").Append(a.Days.ToString(CultureInfo.InvariantCulture));
            }
            sb.AppendLine("alarms=" + list.ToString());
            File.WriteAllText(Path, sb.ToString(), Encoding.UTF8);
        }
        catch { }
    }

    public static Color C(string hex)
    {
        try { return ColorTranslator.FromHtml(hex); }
        catch { return Color.White; }
    }

    public static string Hex(Color c)
    {
        return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
    }

    // f > 0 向白色提亮，f < 0 向黑色压暗（金属高光/暗部的取色方式）
    public static Color Shade(Color c, float f)
    {
        if (f >= 0f)
        {
            if (f > 1f) f = 1f;
            return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * f),
                                        (int)(c.G + (255 - c.G) * f),
                                        (int)(c.B + (255 - c.B) * f));
        }
        if (f < -1f) f = -1f;
        f = -f;
        return Color.FromArgb(c.A, (int)(c.R * (1f - f)),
                                    (int)(c.G * (1f - f)),
                                    (int)(c.B * (1f - f)));
    }

    // 两色线性混合
    public static Color MixC(Color a, Color b, float t)
    {
        if (t < 0f) t = 0f;
        if (t > 1f) t = 1f;
        return Color.FromArgb((int)(a.A + (b.A - a.A) * t),
                              (int)(a.R + (b.R - a.R) * t),
                              (int)(a.G + (b.G - a.G) * t),
                              (int)(a.B + (b.B - a.B) * t));
    }

    // 按倍数放大/压暗，保留色相（金属底比向白色提亮更像金属）
    public static Color Mul(Color c, float k)
    {
        int r = (int)(c.R * k), gg = (int)(c.G * k), bb = (int)(c.B * k);
        if (r > 255) r = 255; if (gg > 255) gg = 255; if (bb > 255) bb = 255;
        return Color.FromArgb(c.A, r, gg, bb);
    }

    public static ColorBlend Blend(Color[] colors, float[] positions)
    {
        var cb = new ColorBlend(colors.Length);
        cb.Colors = colors;
        cb.Positions = positions;
        return cb;
    }
}

class ClockForm : Form
{
    [DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    // 透明模式（per-pixel alpha）：整窗内容推给 DWM，桌面能透出来，但鼠标不穿透
    [StructLayout(LayoutKind.Sequential)]
    struct LPoint { public int x, y; }
    [StructLayout(LayoutKind.Sequential)]
    struct LSize { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BFunc { public byte op, flags, alpha, fmt; }
    [StructLayout(LayoutKind.Sequential)]
    struct BmpInfo
    {
        public int size, width, height;
        public short planes, bitCount;
        public int compression, sizeImage, xppm, yppm, clrUsed, clrImportant;
    }
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateDIBSection(IntPtr hdc, ref BmpInfo bi, int usage, out IntPtr bits, IntPtr sect, int offset);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")]
    static extern void CopyMem(IntPtr dst, IntPtr src, int len);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr hDC);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr hDC);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr hObj);
    [DllImport("user32.dll")]
    static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr hdcDst, ref LPoint dst,
        ref LSize size, IntPtr hdcSrc, ref LPoint src, int key, ref BFunc blend, int flags);
    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint key, byte alpha, uint flags);

    const int WS_EX_LAYERED = 0x80000;

    const int WM_NCLBUTTONDOWN = 0xA1;
    const int HTCAPTION = 0x2;

    Timer timer;
    Timer anim;
    Rectangle rMode, rSet, rClose, rAlarm;
    int hover = 0;      // 0 none, 1 mode, 2 set, 3 close, 4 alarm
    int pressed = 0;    // 正在按下的按钮
    int glowIdx = 0;    // 高亮渐变动画作用的按钮
    float glow = 0f;    // 高亮强度 0..1（缓入缓出）
    bool glowOn = false;

    // 主题切换渐变：50 fps，6 秒缓入缓出
    const float ColorDur = 6000f;
    const float ColorFps = 50f;
    bool colorAnimating;
    int colorGen;
    DateTime colorAnimStart;
    string colorPendingBg, colorPendingBg2, colorPendingTc, colorPendingDc;
    bool metalPending;
    Color colorFromBg, colorFromBg2, colorFromTc, colorFromDc;
    Color colorToBg, colorToBg2, colorToTc, colorToDc;
    int colorFrames;
    bool ringing = false;
    int ringBlink = 0;
    NotifyIcon tray;
    bool exiting = false;
    bool trayHinted = false;
    DateTime snoozeUntil = DateTime.MinValue;
    RingAlert alert;
    string clockText = "--:--:--";
    string periodText = "";
    string dateText = "";

    public ClockForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Cfg.C(Cfg.Bg);
        ShowInTaskbar = true;
        DoubleBuffered = true;
        Text = "北京时间";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        TopMost = Cfg.TopMost;

        ApplySize();

        timer = new Timer();
        timer.Interval = 100;
        timer.Tick += delegate { Refresh2(); };
        timer.Start();

        anim = new Timer();
        anim.Interval = 16;
        anim.Tick += delegate
        {
            float target = glowOn ? 1f : 0f;
            glow += (target - glow) * 0.048f;   // 缓入缓出，约 0.5 秒亮满/淡尽
            if (Math.Abs(target - glow) < 0.004f)
            {
                glow = target;
                if (!glowOn) { glowIdx = 0; anim.Stop(); }
            }
            Invalidate();
        };

        BuildMenu();
        BuildTray();
        EnsureMotionTimer();
    }

    // 动态背景（雾 / 雨 / 阳光）：30 fps 自己推进，静止时完全不跑
    Timer motionTimer;
    DateTime motionStart = DateTime.Now;

    // 雨点砸在数字上溅起的水花（x, y, 出生时刻, 种子）
    readonly System.Collections.Generic.List<float[]> splashes = new System.Collections.Generic.List<float[]>();
    readonly float[] beadP = new float[20 * 5];      // 玻璃水珠：位置/大小/起点/滑距/摆速
    readonly int[] beadC = new int[20];
    RectangleF textRect = RectangleF.Empty;
    float inkTop = 26f;                              // 数字真正的上沿（不含字体上下留白），雨往这上面砸
    float[] gx0 = new float[16], gx1 = new float[16];  // 每个字符的横向范围，雨只有砸在字上才溅
    int gCount;
    string gKey = "";

    void EnsureMotionTimer()
    {
        if (motionTimer == null)
        {
            motionTimer = new Timer();
            motionTimer.Interval = 40;      // 25 fps：动效照样顺，CPU 比 30 fps 再省一点
            motionTimer.Tick += delegate { Invalidate(); };
        }
        if (string.IsNullOrEmpty(Cfg.Motion) || Cfg.Motion == "none")
        {
            if (motionTimer.Enabled) motionTimer.Stop();
        }
        else
        {
            if (!motionTimer.Enabled) { motionStart = DateTime.Now; motionTimer.Start(); }
        }
    }

    static Color Blend(Color a, Color b, float k)
    {
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * k),
            (int)(a.R + (b.R - a.R) * k),
            (int)(a.G + (b.G - a.G) * k),
            (int)(a.B + (b.B - a.B) * k));
    }

    static float Frac(float v) { return v - (float)Math.Floor(v); }

    // 动态背景统一入口：只画在窗口形状内，且永远在文字下面，不挡时间
    void DrawMotion(Graphics g, GraphicsPath path)
    {
        GraphicsState st = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        // 每帧先清掉上一帧的雪面轮廓，雪停了字马上回原色
        if (snowSurf != null) { snowSurf.Dispose(); snowSurf = null; }
        snowCover = 0f;
        float W = Width, H = Height;
        double t = (DateTime.Now - motionStart).TotalSeconds;
        Color tc = Cfg.ClearBg ? Color.White : Cfg.C(Cfg.TimeColor);
        if (Cfg.MotionOn("fog")) DrawFog(g, W, H, t, tc);
        if (Cfg.MotionOn("rain")) DrawRain(g, W, H, t, tc);
        if (Cfg.MotionOn("snow") || SnowLeft()) DrawSnow(g, W, H, t, tc);
        if (Cfg.MotionOn("sun")) DrawSun(g, W, H, t, tc);
        if (Cfg.MotionOn("rain") && Cfg.MotionOn("sun")) DrawSteam(g, W, H, t, tc);
        if (Cfg.MotionOn("lock")) DrawLock(g, W, H, t, tc);
        if (Cfg.BowOn()) DrawBowGlow(g, W, H, t);
        g.Restore(st);
    }

    // 彩虹模式：字后面一层慢慢流动的彩色辉光，颜色和字面上的色环是同一套
    void DrawBowGlow(Graphics g, float W, float H, double t)
    {
        double cycle; float sat, lit;
        Cfg.BowArgs(out cycle, out sat, out lit);
        float ph = (float)((t / (cycle * 2.4)) % 1.0);
        const int N = 10;
        var rect = new RectangleF(0, H * 0.18f, W, H * 0.82f);
        var cols = new Color[N + 1];
        var pos = new float[N + 1];
        for (int i = 0; i <= N; i++)
        {
            cols[i] = Color.FromArgb(30, Cfg.BowHue(ph + i / (float)N, sat * 0.9f, lit));
            pos[i] = i / (float)N;
        }
        using (var gb = new LinearGradientBrush(rect, cols[0], cols[N], 12f))
        {
            gb.InterpolationColors = Cfg.Blend(cols, pos);
            g.FillRectangle(gb, rect);
        }
    }

    // 锁屏：整屏像待机锁屏那样慢慢压暗再抬起，四周压出暗角，一道柔光极慢地斜扫过去
    void DrawLock(Graphics g, float W, float H, double t, Color tc)
    {
        Color c = Blend(tc, Color.White, 0.6f);
        float breath = (float)(0.5 + 0.5 * Math.Sin(t * 0.52));   // 约 12 秒一次呼吸
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // 整屏压暗：越「暗」越像锁屏待机
        int dim = (int)(8 + 14 * breath);
        using (var br = new SolidBrush(Color.FromArgb(dim, 0, 0, 0)))
            g.FillRectangle(br, 0, 0, W, H);

        // 四边暗角（三段渐变，收得软一点，不出现硬边）
        int vg = (int)(44 + 16 * breath);
        float eh = H * 0.46f, ew = W * 0.32f;
        Vignette(g, new RectangleF(0, 0, W, eh), vg, 90f, false);
        Vignette(g, new RectangleF(0, H - eh, W, eh), vg, 90f, true);
        Vignette(g, new RectangleF(0, 0, ew, H), vg, 0f, false);
        Vignette(g, new RectangleF(W - ew, 0, ew, H), vg, 0f, true);

        // 柔光斜扫：约 9 秒一轮，中间亮两边透明
        float sw = W * 0.5f;
        float x = (float)((t / 9.0 % 1.0) * (W + sw * 2.4) - sw * 1.2);
        float skew = H * 0.22f;
        using (var path = new GraphicsPath())
        {
            path.AddPolygon(new PointF[]
            {
                new PointF(x, 0f), new PointF(x + sw, 0f),
                new PointF(x + sw - skew, H), new PointF(x - skew, H)
            });
            using (var br = new LinearGradientBrush(new RectangleF(x - skew - 1, 0, sw + skew + 2, H),
                      Color.FromArgb(0, c), Color.FromArgb(26, c), 0f))
            {
                var cb = new ColorBlend(3);
                cb.Colors = new Color[] { Color.FromArgb(0, c), Color.FromArgb(26, c), Color.FromArgb(0, c) };
                cb.Positions = new float[] { 0f, 0.5f, 1f };
                br.InterpolationColors = cb;
                g.FillPath(br, path);
            }
        }

        g.SmoothingMode = old;
    }

    // 一侧渐隐压黑：三段渐变，收得软，不会出现硬边
    static void Vignette(Graphics g, RectangleF r, int alpha, float dir, bool flip)
    {
        if (alpha <= 0 || r.Width <= 0 || r.Height <= 0) return;
        Color ca = flip ? Color.FromArgb(0, 0, 0, 0) : Color.FromArgb(alpha, 0, 0, 0);
        Color cb2 = flip ? Color.FromArgb(alpha, 0, 0, 0) : Color.FromArgb(0, 0, 0, 0);
        Color cm = Color.FromArgb(alpha / 2, 0, 0, 0);
        using (var br = new LinearGradientBrush(r, ca, cb2, dir))
        {
            var cb = new ColorBlend(3);
            cb.Colors = new Color[] { ca, cm, cb2 };
            cb.Positions = new float[] { 0f, 0.45f, 1f };
            br.InterpolationColors = cb;
            g.FillRectangle(br, r);
        }
    }

    // 确定性伪随机：同一个编号永远得到同一个 0..1 值，画面不会每帧乱跳
    static float Rnd(int i, float salt)
    {
        return Frac((float)Math.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f);
    }

    // ---------------- 真随机 ----------------
    // 用系统加密随机源播种：每次启动的雨、雾、灰尘都不一样；
    // 雨滴是真的在落（逐帧推进位置），落到底就重新掷一次骰子，永远看不到重复的一轮
    static readonly System.Random Rng = new System.Random(CryptSeed());

    static int CryptSeed()
    {
        var buf = new byte[4];
        try
        {
            using (var c = new System.Security.Cryptography.RNGCryptoServiceProvider()) c.GetBytes(buf);
            return BitConverter.ToInt32(buf, 0) & 0x7fffffff;
        }
        catch { return (int)(DateTime.Now.Ticks & 0x7fffffff); }
    }

    static float R01()
    {
        lock (Rng) return (float)Rng.NextDouble();
    }

    // 静态参数表：雾团、雾粒、灰尘这类不跟着时间走的属性，从这里取真随机值
    static readonly float[] Tr = MakeTable(4096);

    static float[] MakeTable(int n)
    {
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = R01();
        return a;
    }

    static float TR(int i, int k)
    {
        return Tr[(i * 131 + k * 7919 + 4096 * 8) & 4095];
    }

    // 雾：底层薄雾 + 三层视差雾团（远小慢淡、近大快浓），形状被压扁成雾带
    // 雾移动很慢，所以画进缓存位图，每秒只重算十来次；缓存按 1/3 分辨率画——
    // 雾本来就是软边，放大看不出区别，但填充像素少了近九成，CPU 直接掉下来
    Bitmap fogCache;
    DateTime fogStamp = DateTime.MinValue;
    bool fogLowRes;
    Bitmap fogHi;                       // 全分辨率合成好的雾（放大后的雾 + 颗粒），每帧只贴这一张

    // 一团"软边椭圆"的贴图：PathGradientBrush 一帧要填十几个，太费 CPU；
    // 预先做好一张白色柔光圆，之后只是缩放贴上去，外观一样但便宜得多
    Bitmap softBlob;
    Bitmap SoftBlob()
    {
        if (softBlob != null) return softBlob;
        var b = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.Transparent);
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(0, 0, 63, 63);
                using (var br = new PathGradientBrush(p))
                {
                    br.CenterColor = Color.FromArgb(255, 255, 255, 255);
                    br.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                    br.FocusScales = new PointF(0.06f, 0.06f);
                    g.FillPath(br, p);
                }
            }
        }
        softBlob = b;
        return softBlob;
    }

    // 把柔光团按需要的大小、颜色、浓度贴上去
    void BlobFill(Graphics g, float cx, float cy, float w, float h, Color c, int alpha)
    {
        if (w < 1f || h < 1f || alpha <= 0) return;
        int dw = Math.Max(1, (int)Math.Round(w)), dh = Math.Max(1, (int)Math.Round(h));
        int dx = (int)Math.Round(cx - w * 0.5f), dy = (int)Math.Round(cy - h * 0.5f);
        if (alpha > 255) alpha = 255;
        var ia = new System.Drawing.Imaging.ImageAttributes();
        ia.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(new float[][]
        {
            new float[] { c.R / 255f, 0f, 0f, 0f, 0f },
            new float[] { 0f, c.G / 255f, 0f, 0f, 0f },
            new float[] { 0f, 0f, c.B / 255f, 0f, 0f },
            new float[] { 0f, 0f, 0f, alpha / 255f, 0f },
            new float[] { 0f, 0f, 0f, 0f, 1f }
        }));
        g.DrawImage(SoftBlob(), new Rectangle(dx, dy, dw, dh), 0, 0, 64, 64, GraphicsUnit.Pixel, ia);
        ia.Dispose();
    }

    void DrawFog(Graphics g, float W, float H, double t, Color tc)
    {
        int iw = (int)Math.Round(W), ih = (int)Math.Round(H);
        if (iw < 4 || ih < 4) return;
        int sw = Math.Max(24, iw / 3), sh = Math.Max(16, ih / 3);     // 低分辨率缓存
        if (fogCache == null || fogCache.Width != sw || fogCache.Height != sh)
        {
            if (fogCache != null) fogCache.Dispose();
            fogCache = new Bitmap(sw, sh, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            fogStamp = DateTime.MinValue;
        }
        if ((DateTime.Now - fogStamp).TotalMilliseconds > 110)
        {
            fogStamp = DateTime.Now;
            using (var cg = Graphics.FromImage(fogCache))
            {
                cg.Clear(Color.Transparent);
                fogLowRes = true;
                try { DrawFogRaw(cg, sw, sh, t, tc); }
                finally { fogLowRes = false; }
            }
            // 低分辨率的雾放大 + 全分辨率颗粒，一并在缓存里合成好，之后每帧只贴一张图
            if (fogHi == null || fogHi.Width != iw || fogHi.Height != ih)
            {
                if (fogHi != null) fogHi.Dispose();
                fogHi = new Bitmap(iw, ih, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            using (var hg = Graphics.FromImage(fogHi))
            {
                hg.Clear(Color.Transparent);
                hg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                hg.DrawImage(fogCache, new Rectangle(0, 0, iw, ih));
                Color gc = Cfg.ClearBg ? Color.White : Blend(tc, Color.White, 0.62f);
                var gl2 = GrainLayer(iw, ih, gc);
                if (gl2 != null)
                {
                    int off2 = (int)((t * 1.1) % gl2.Width);
                    hg.DrawImageUnscaled(gl2, off2, 0);
                    hg.DrawImageUnscaled(gl2, off2 - gl2.Width, 0);
                }
            }
        }
        if (fogHi != null && fogHi.Width == iw && fogHi.Height == ih)
            g.DrawImageUnscaled(fogHi, 0, 0);
        else
            g.DrawImageUnscaled(fogCache, 0, 0);
    }

    // 雾的颗粒层：一张跟窗口一样大的贴图，颜色/尺寸不变就一直用
    Bitmap grainCache;
    string grainKey = "";
    Bitmap GrainLayer(int w, int h, Color c)
    {
        if (fogLowRes) return null;
        if (w < 4 || h < 4) return null;
        string k = w + "x" + h + ":" + c.ToArgb();
        if (grainCache != null && grainKey == k) return grainCache;
        if (grainCache != null) { grainCache.Dispose(); grainCache = null; }
        var b2 = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var gg = Graphics.FromImage(b2))
        {
            gg.Clear(Color.Transparent);
            int n = (int)(w * h / 240f);
            using (var br = new SolidBrush(c))
                for (int i = 0; i < n; i++)
                {
                    float px = (float)TR(i, 11) * w, py = (float)TR(i, 12) * h;
                    float r = 0.5f + 1.1f * (float)TR(i, 13);
                    int ga = (int)(8 + 14 * (float)TR(i, 14));
                    br.Color = Color.FromArgb(ga, c);
                    gg.FillEllipse(br, px, py, r * 2, r * 2);
                }
        }
        grainCache = b2; grainKey = k;
        return grainCache;
    }

    void DrawFogRaw(Graphics g, float W, float H, double t, Color tc)
    {
        bool clear = Cfg.ClearBg;
        // 透明底时雾用纯白（壁纸多是亮的，白雾才像雾）；有底色时跟主题走
        Color c = clear ? Color.White : Blend(tc, Color.White, 0.62f);

        // 雾是一阵浓、一阵薄的：两组慢正弦相乘，不做匀速呼吸
        float thick = 0.74f + 0.28f * (float)(0.5 + 0.5 * Math.Sin(t * 0.13) * Math.Sin(t * 0.047 + 1.1));

        // 最底下那层均匀薄雾
        int veil = (int)((clear ? 13 : 20) * thick + 6 * Math.Sin(t * 0.23));
        if (veil > 0)
            using (var br = new SolidBrush(Color.FromArgb(veil, c)))
                g.FillRectangle(br, 0, 0, W, H);

        // 雾丝：几道很扁的雾带横向流动，让雾看起来在飘，而不是一块渐变贴在那儿
        // 透明底时桌面就在背后，雾要真流动才像雾，速度给足（约 20~45 px/s）
        float wFog = WindAt(t);                                   // 风也推着雾走
        float wFogY = WindYAt(t);                                 // 竖向那一路把雾往上托或往下压
        int strands = clear ? 8 : 5;
        for (int i = 0; i < strands; i++)
        {
            float bw = W * (0.55f + 0.55f * TR(i, 41));
            float bh = 4f + (clear ? 16f : 10f) * TR(i, 42);
            float sp = (clear ? 22f + 26f * TR(i, 43) : 4f + 6f * TR(i, 43));
            sp += wFog * (12f + 16f * TR(i, 48));                  // 顺风时更快，逆风时甚至倒着飘
            if ((i & 1) == 1) sp = clear ? -sp * 0.7f : sp;      // 一半往反方向，像两股气流擦过
            float raw = (float)((t * sp + TR(i, 44) * W * 1.7f) % (W + bw));
            if (raw < 0f) raw += (W + bw);
            float bx = raw - bw * 0.5f;
            float by = H * (0.06f + 0.86f * TR(i, 45))
                       + (float)(Math.Sin((clear ? 0.42 : 0.19) * t + TR(i, 46) * 6.28) * H * 0.06f)
                       + wFogY * H * 0.05f * (0.7f + 0.6f * TR(i, 49));
            int a = (int)((clear ? 15 : 11) * thick * (0.7f + 0.6f * TR(i, 47)));
            if (a < 2) continue;
            BlobFill(g, bx, by, bw, bh, c, a);
        }

        // 雾团：三层视差（远小慢淡、近大快浓），形状压扁成雾带
        for (int layer = 0; layer < 3; layer++)
        {
            int n = 5 + layer + (clear ? 2 : 0);
            for (int i = 0; i < n; i++)
            {
                int id = layer * 10 + i;
                float rw = W * (0.44f + 0.32f * TR(id, 1)) * (1f + layer * 0.24f);
                float rh = rw * (0.28f + 0.2f * TR(id, 2));
                float sp = (3f + layer * 3.2f) * (0.7f + 0.6f * TR(id, 3)) * (clear ? 4.2f : 1f);
                sp += wFog * (4.5f + 6.5f * TR(id, 8)) * (clear ? 2.6f : 1f);   // 风把整团雾往一边推
                float raw2 = (float)((t * sp + TR(id, 4) * W * 2f) % (W + rw));
                if (raw2 < 0f) raw2 += (W + rw);
                float cx = raw2 - rw * 0.5f;
                float cy = H * (0.06f + 0.84f * TR(id, 5))
                           + (float)(Math.Sin((clear ? 0.5 + layer * 0.1 : 0.33) * t + TR(id, 6) * 6.28)
                                     * H * (clear ? 0.09f : 0.06f))
                           + wFogY * H * 0.07f * (0.8f + 0.4f * TR(id, 9));
                int a = (int)((clear ? 22 + 34 * TR(id, 7) : 30 + 26 * TR(id, 7))
                              * (0.85f + 0.4f * layer) * thick);
                int cap = clear ? 104 : 104;
                if (a > cap) a = cap;
                // 透明底：雾团先垫一层极淡的灰蓝，雾才有厚度，浅壁纸上也看得出轮廓
                if (clear) BlobFill(g, cx, cy, rw, rh, Color.FromArgb(92, 104, 122), (int)(a * 0.46f));
                BlobFill(g, cx, cy, rw, rh, clear ? Color.FromArgb(250, 252, 255) : c, a);
            }
        }

        // 玻璃上的细密雾粒：给整块雾加颗粒感，不再像一块干净的渐变
        // 颗粒本身几乎不动，做成一张缓存贴图来回铺，别每帧画两百个小圆（那才是真正吃 CPU 的地方）
        if (!fogLowRes)
        {
            var gl = GrainLayer((int)Math.Round(W), (int)Math.Round(H), c);
            if (gl != null)
            {
                int gw = gl.Width;
                int off = (int)((t * 1.1) % gw);
                g.DrawImageUnscaled(gl, off, 0);
                g.DrawImageUnscaled(gl, off - gw, 0);
            }
        }

        // 有底色时：中间偏上压一层很淡的暗角，边缘反而更"透"
        // 透明底时不压暗角（会把桌面糊成一团脏灰），改成底部一层薄雾收边
        if (clear)
        {
            using (var br = new LinearGradientBrush(new Rectangle(0, (int)(H * 0.55f), (int)W, (int)(H * 0.45f) + 1),
                      Color.FromArgb(0, c), Color.FromArgb(14, c), 90f))
                g.FillRectangle(br, 0, H * 0.55f, W, H * 0.45f);
        }
        else
        {
            using (var br = new LinearGradientBrush(new Rectangle(0, 0, (int)W, (int)H + 1),
                      Color.FromArgb(0, 0, 0, 0), Color.FromArgb(26, 0, 0, 0), 90f))
                g.FillRectangle(br, 0, 0, W, H);
        }
    }

    // ---------------- 雨：真随机下落 + 雨量分级 ----------------
    // [雨量等级, 层]  层：0 远(细淡慢) 1 中 2 近(粗亮快)
    static readonly float[,] RainSpd = { { 62, 100, 148 }, { 175, 275, 410 }, { 240, 390, 580 }, { 330, 500, 740 } };
    static readonly float[,] RainLen = { { 3f, 5f, 8f }, { 8f, 15f, 24f }, { 9f, 18f, 30f }, { 14f, 26f, 42f } };
    static readonly float[,] RainWid = { { 0.55f, 0.7f, 0.85f }, { 0.8f, 1.05f, 1.3f }, { 1f, 1.4f, 1.9f }, { 1.2f, 1.65f, 2.3f } };
    static readonly float[,] RainAlp = { { 30, 46, 66 }, { 36, 58, 84 }, { 34, 58, 90 }, { 46, 78, 120 } };
    static readonly int[] RainCnt = { 56, 76, 90, 140 };        // 毛毛雨 / 小雨 / 中雨 / 大雨
    static readonly int[] RainBeads = { 4, 8, 14, 20 };
    static readonly float[] RainSlant = { 0.03f, 0.12f, 0.15f, 0.22f };
    static readonly int[] RainHaze = { 7, 13, 24, 36 };

    // 风：基础风（滑杆给的方向和强弱）+ 阵风。
    // 风只有一条杆，杆管的是「风有多大」。吹向、强弱、起歇都是它自己掷出来的：
    // 一层层不成倍数的哈希噪声叠成慢变的风向，再用一串稀疏脉冲做阵风——
    // 有的脉冲猛、有的弱，有的窗格里干脆不起风，所以是「吹一下、停一下、再吹」，
    // 不是每三秒规规矩矩换个地方。
    static float Hsh(int i)
    {
        uint h = (uint)(i * 2654435761u);
        h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
        return (h & 0xFFFFFF) / 16777216f;              // 0..1
    }

    // 一维值噪声：每 seg 秒一个随机段点，段内 smoothstep 过渡
    static float Noise1(double t, double seg, int seed)
    {
        double k = t / seg;
        int i = (int)Math.Floor(k);
        float f = (float)(k - i);
        float a = Hsh(i * 7919 + seed * 104729) * 2f - 1f;
        float b = Hsh((i + 1) * 7919 + seed * 104729) * 2f - 1f;
        float s = f * f * (3f - 2f * f);
        return a + (b - a) * s;
    }

    // 四个不同尺度叠一起：慢的定大方向，下面几层越来越碎，周期互不成倍数，
// 所以风向不是慢悠悠地漂，而是带点抽风似的小抖
    static float Fbm(double t, int seed)
    {
        return 0.44f * Noise1(t, 5.1, seed)
             + 0.26f * Noise1(t, 1.7, seed + 11)
             + 0.19f * Noise1(t, 0.53, seed + 29)
             + 0.11f * Noise1(t, 0.27, seed + 47);
    }

    // 阵风脉冲：period 秒一个窗格，窗格里**多数**时段干脆不起风（就是歇着），
    // 起风的那些，峰值、宽度、出现位置也全是随机的
    static float Gust(double t, double period, int seed)
    {
        double k = t / period;
        int i = (int)Math.Floor(k);
        float p = (float)(k - i);
        if (Hsh(i * 3571 + seed * 911) < 0.36f) return 0f;                     // 这个窗格没风
        float amp = 0.35f + 0.65f * Hsh(i * 6151 + seed * 733);
        float w = 0.38f + 0.44f * Hsh(i * 4721 + seed * 359);                  // 风头短一点，歇得更长
        if (p > w) return 0f;
        float s = (float)Math.Sin(Math.PI * (p / w));
        return amp * s * s;
    }

    static float GustSum(double t, int seed)
    {
        // 长的那层只占两成，短的那层加了两档，所以是碎着一下一下顶，不是一阵长气
        return 0.56f * Gust(t, 4.9, seed)
             + 0.28f * Gust(t, 1.9, seed + 31)
             + 0.24f * Gust(t, 1.1, seed + 67)
             + 0.16f * Gust(t, 13.7, seed + 53);
    }

    // 横向风：方向自己乱翻，速度被阵风一下一下顶起来
    static float WindAt(double t)
    {
        float mag = Cfg.Wind;
        if (mag < 0.005f) return 0f;                     // 杆拉到最左就是彻底静风
        float dir = (float)Math.Tanh(Fbm(t, 101) * 3.1); // 过零就掉头，来回摆得比先前急
        float g = GustSum(t, 7);
        // 阵风底流只留一丝：不起风的时候风速就近于零，而且是连续过去的，不会突然断掉
        float speed = 0.16f + 0.98f * g;
        float v = dir * speed * mag;
        return v > 1f ? 1f : (v < -1f ? -1f : v);
    }

    // 竖向风：另一套独立的噪声与脉冲，所以会横着刮的同时往上托、往下压
    static float WindYAt(double t)
    {
        float mag = Cfg.Wind;
        if (mag < 0.005f) return 0f;
        float dir = (float)Math.Tanh(Fbm(t, 307) * 3.0);
        float g = GustSum(t, 19);
        float speed = 0.27f + 0.94f * g;
        float v = dir * speed * mag;
        return v > 1f ? 1f : (v < -1f ? -1f : v);
    }

    sealed class RainDrop
    {
        public float x, y, sp, ln, w, sl, sl0, peek, wW, vel = 1f;
        public int a, layer;
        public bool done;                 // 这一趟是否已经砸过数字
    }

    RainDrop[] rain;
    float rainW = -1f, rainH = -1f;
    float windGate = 1f;                  // 当前风的软门（0=彻底静风，1=满风），新雨滴出生时也要按它扶正
    int rainLv = -1;
    double simT;

    void InitRain(float W, float H, int lv, double t, bool spread)
    {
        int total = RainCnt[lv];
        // 铺满这一批之前先把风的门算出来，免得初始那批雨自带斜度
        float w0 = WindAt(t), a0 = Math.Abs(w0);
        windGate = a0 < 0.02f ? 0f : Math.Min(1f, (a0 - 0.02f) / 0.22f);
        rain = new RainDrop[total];
        int n0 = (int)(total * 0.45f), n1 = (int)(total * 0.35f);
        int k = 0;
        for (int L = 0; L < 3; L++)
        {
            int n = L == 0 ? n0 : (L == 1 ? n1 : total - n0 - n1);
            for (int i = 0; i < n && k < total; i++, k++)
            {
                var d = new RainDrop();
                d.layer = L;
                SpawnRain(d, W, H, lv, spread);
                rain[k] = d;
            }
        }
        rainW = W; rainH = H; rainLv = lv;
        simT = t;
    }

    // 一滴雨落到底就重新掷一次骰子：速度、粗细、长短、亮度、角度、横向位置全换
    void SpawnRain(RainDrop d, float W, float H, int lv, bool anywhere)
    {
        int L = d.layer;
        d.sp = RainSpd[lv, L] * (0.62f + 0.85f * R01());
        d.ln = RainLen[lv, L] * (0.55f + 0.95f * R01());
        d.w = RainWid[lv, L] * (0.7f + 0.6f * R01());
        int a = (int)(RainAlp[lv, L] * (0.6f + 0.7f * R01()));
        d.a = a > 255 ? 255 : a;
        d.sl0 = RainSlant[lv] * (1f + L * 0.12f) + (R01() - 0.5f) * 0.36f;   // 每滴自带的角度差得开，静下来也得是乱的
        d.sl = d.sl0;
        d.wW = 0.60f + 0.90f * R01();            // 每滴雨吃风的轻重不一样（0.6~1.5）
        d.x = R01() * (W + 70f) - 35f;
        d.y = anywhere ? R01() * (H + d.ln * 4f) - d.ln * 2f : -d.ln * 2f - R01() * 30f;
        d.peek = d.y + (float)Math.Cos(d.sl) * d.ln;
        d.done = false;
    }

    void StepRain(double t, float W, float H)
    {
        if (rain == null || Math.Abs(W - rainW) > 0.5f || Math.Abs(H - rainH) > 0.5f || rainLv != Cfg.RainLv)
        {
            double from = t - 6.0;          // 先随机铺满，再往前推 6 秒，窗口一出来雨就在下、就在砸
            InitRain(W, H, Cfg.RainLv, from, true);
            AdvanceRain(from, t, W, H);
            return;
        }
        if (t <= simT) { InitRain(W, H, Cfg.RainLv, t, true); return; }
        AdvanceRain(simT, t, W, H);
    }

    void AdvanceRain(double from, double to, float W, float H)
    {
        const float STEP = 1f / 60f;
        if (to - from > 2.5) from = to - 2.5;      // 睡久了少补几步，别卡
        double cur = from;
        int guard = 0;
        while (cur < to - 0.0005 && guard++ < 400)
        {
            float dt = (float)Math.Min(STEP, to - cur);
            cur += dt;
            // 风一帧只算一次（风的噪声是连续的，逐滴重算既浪费又不会更准）
            float wind = WindAt(cur);
            float windY = WindYAt(cur);                  // 上下那一路风：负值往上托，正值往下压
            float aw = Math.Abs(wind);
            float gate = aw < 0.02f ? 0f : Math.Min(1f, (aw - 0.02f) / 0.22f);
            windGate = gate;
            foreach (var d in rain)
            {
                // 整滴雨顺着风走：倾角慢慢被风带过去，位置也按这个方向推进，
                // 所以雨丝的方向和落下的方向永远是一致的，看着才像真的在下雨
                // 每滴雨吃风的轻重不同，各自还有一点被风带出来的抖动，斜度才不整齐
                float windI = (wind + 0.32f * (float)Math.Sin(cur * (0.7f + d.wW) + d.sl0 * 9f) * gate) * d.wW;
                float target = d.sl0 + windI * 0.62f;
                d.sl += (target - d.sl) * Math.Min(1f, dt * (2.4f + 8f * (1f - gate)));   // 静风时立刻扶正，不留余斜

                // 竖向风改的是落速：往上托的时候这滴雨就慢下来、悬着飘，托得狠了还会被带上去一点
                float vy = 1f + windY * 1.35f * d.wW;
                if (vy < -0.28f) vy = -0.28f;
                if (vy > 2.4f) vy = 2.4f;
                d.vel = vy;

                d.peek = d.y + (float)Math.Cos(d.sl) * d.ln;
                d.y += (float)Math.Cos(d.sl) * d.sp * vy * dt;
                d.x += (float)Math.Sin(d.sl) * d.sp * dt;

                if (d.y > H + d.ln * 2.5f || d.y < -140f || d.x < -70f || d.x > W + 70f)
                {
                    SpawnRain(d, W, H, Cfg.RainLv, false);
                    // 从被吹出去的那一侧再飘进来，雨才不会越吹越空
                    if (d.x < -60f || d.x > W + 60f) d.x = wind > 0 ? -30f - R01() * 40f : W + 30f + R01() * 40f;
                    continue;
                }
                float ex = d.x - (float)Math.Sin(d.sl) * d.ln;
                float ey = d.y + (float)Math.Cos(d.sl) * d.ln;
                // 贴着字形落：这一列数字有多高，就在多高溅开（数字之间的空档直接穿过去）
                float hitY = textRect.Width > 4f ? GlyphTopAt(ex) : -1f;
                if (!d.done && hitY > 0f && d.peek <= hitY && ey > hitY)
                {
                    d.done = true;
                    // 不是每一滴都溅：只有近处那层、还带点运气才砸出水花，不然字顶会糊成一条白线
                    if (d.layer == 2 && R01() < 0.6f) AddSplash(ex, hitY, (float)cur);
                }
            }
        }
        simT = to;
    }

    // 水花：位置、六颗水星的角度/速度/大小都是当场掷出来的，每一朵都不一样
    void AddSplash(float sx, float sy, float at)
    {
        if (splashes.Count >= 18) splashes.RemoveAt(0);
        var s = new float[3 + 18];
        s[0] = sx; s[1] = sy; s[2] = at;
        for (int k = 0; k < 6; k++)
        {
            float ang = -2.05f + k * 0.82f + (R01() - 0.5f) * 0.55f;
            float sp = 30f + 66f * R01();
            s[3 + k * 3] = (float)Math.Cos(ang) * sp;
            s[4 + k * 3] = (float)Math.Sin(ang) * sp;
            s[5 + k * 3] = 1.0f + 1.2f * R01();
        }
        splashes.Add(s);
    }

    // 雨：三层雨丝（远细淡慢、近粗亮快）+ 玻璃上缓缓下滑的水珠 + 底部水汽
    void DrawRain(Graphics g, float W, float H, double t, Color tc)
    {
        Color c = Blend(tc, Color.White, 0.78f);

        StepRain(t, W, H);          // 先把每一滴雨往前推一帧（真下落，不是拿公式算位置）
        if (rain == null) return;

        // 一阵一阵的：整体浓淡缓慢起伏，不是匀速循环
        float gust = 0.80f + 0.34f * (0.5f + 0.5f * (float)(Math.Sin(t * 0.37) * Math.Sin(t * 0.113 + 1.7)));

        foreach (var d in rain)
        {
            // 竖向风改了落速，也改雨丝的「拉丝」长度：被往上托时相对空气跑得快，丝更长更直；
            // 被往下压时相对速度小，丝短一截。这样上下那一路风在画面里也看得见。
            float lnf = 1f + (1f - d.vel) * 0.42f;
            if (lnf < 0.55f) lnf = 0.55f;
            if (lnf > 1.45f) lnf = 1.45f;
            float segL = d.ln * lnf;

            float ex = d.x - (float)Math.Sin(d.sl) * segL;
            float ey = d.y + (float)Math.Cos(d.sl) * segL;
            if (ey < -d.ln * 3f || d.y > H + d.ln * 3f) continue;
            int da = (int)(d.a * gust);
            if (da < 3) continue;

            // 拖尾淡、头部亮：一根雨丝其实是运动模糊的一段
            float mx = d.x + (ex - d.x) * 0.62f, my = d.y + (ey - d.y) * 0.62f;
            // 透明底时雨落在浅色桌面上会看不见，先垫一层淡黑影，再画亮雨丝
            if (Cfg.ClearBg)
                using (var pen = new Pen(Color.FromArgb((int)(da * 0.42f), 0, 0, 0), d.w + 1.1f))
                    g.DrawLine(pen, d.x, d.y, ex, ey);

            using (var pen = new Pen(Color.FromArgb((int)(da * 0.55f), c), d.w * 0.8f))
                g.DrawLine(pen, d.x, d.y, mx, my);
            using (var pen = new Pen(Color.FromArgb(da, c), d.w))
                g.DrawLine(pen, mx, my, ex, ey);
        }

        // 玻璃上的水珠：停一会儿，再往下滑一小段；滑动时留拖尾，珠体有暗边和左上高光
        int beads = rainLv >= 0 ? RainBeads[rainLv] : 14;
        for (int i = 0; i < beads; i++)
        {
            // 每颗珠子一次滑动结束就重新掷骰子：位置、大小、滑多远、摆多快全换，不会看到同一颗珠子重复
            float seg = 4f + 7f * TR(i, 3);
            float cycle = seg * (1.4f + 1.1f * TR(i, 4)) + 1.2f;
            int bc = (int)(t / cycle);
            if (beadC[i] != bc)
            {
                beadC[i] = bc;
                beadP[i * 5 + 0] = R01() * W;
                beadP[i * 5 + 1] = 0.75f + 1.45f * R01();
                beadP[i * 5 + 2] = H * (0.04f + 0.68f * R01());
                beadP[i * 5 + 3] = 0.5f + 1.1f * R01();
                beadP[i * 5 + 4] = 0.9f + 1.6f * R01();
            }
            float bx = beadP[i * 5 + 0];
            float r = beadP[i * 5 + 1];
            float phase = (float)(t % cycle);
            float slide = phase < seg ? phase / seg : 1f;
            float baseY = beadP[i * 5 + 2];
            float by = baseY + slide * H * 0.2f * beadP[i * 5 + 3];
            float wob = (float)Math.Sin(t * beadP[i * 5 + 4] + i * 1.9) * 1.4f * slide;

            // 拖尾：越靠近珠子越亮
            float trail = slide * 16f;
            if (trail > 1.5f)
                using (var br = new LinearGradientBrush(
                          new Rectangle((int)(bx + wob - 1.2f), (int)(by - trail), 3, (int)trail + 2),
                          Color.FromArgb(0, c), Color.FromArgb(64, c), 270f))
                    g.FillRectangle(br, bx + wob - 1.2f, by - trail, 2.4f, trail);

            using (var b = new SolidBrush(Color.FromArgb(34, 0, 0, 0)))
                g.FillEllipse(b, bx + wob - r, by - r * 0.92f, r * 2, r * 2.06f);
            using (var b = new SolidBrush(Color.FromArgb(58, c)))
                g.FillEllipse(b, bx + wob - r * 0.8f, by - r * 0.8f, r * 1.6f, r * 1.6f);
            using (var b = new SolidBrush(Color.FromArgb(96, 255, 255, 255)))
                g.FillEllipse(b, bx + wob - r * 0.48f, by - r * 0.72f, r * 0.5f, r * 0.5f);
        }

        int haze = rainLv >= 0 ? RainHaze[rainLv] : 24;
        using (var br = new LinearGradientBrush(new Rectangle(0, (int)(H * 0.64f), (int)W, (int)(H * 0.36f) + 1),
                  Color.FromArgb(0, c), Color.FromArgb(haze, c), 90f))
            g.FillRectangle(br, 0, H * 0.64f, W, H * 0.36f);
    }

    // 水花：一颗珠子砸在字上沿，溅出几点水星 + 一圈扩散的涟漪，0.55 秒内收干
    void DrawSplashes(Graphics g, double t, Color tc)
    {
        Color c = Blend(tc, Color.White, 0.85f);
        for (int i = splashes.Count - 1; i >= 0; i--)
        {
            float[] s = splashes[i];
            float age = (float)t - s[2];
            if (age < 0f) { splashes.RemoveAt(i); continue; }      // 计时基准重置过
            if (age > 0.62f) { splashes.RemoveAt(i); continue; }
            float p = age / 0.62f;
            float fade = 1f - p;
            float sx = s[0], sy = s[1];

            // 溅开的弧：只画上半圈，比整圈更像水被打散
            int ra = (int)(150 * fade * fade);
            if (ra > 4)
            {
                float rr = 1.6f + 9.5f * p;
                using (var pen = new Pen(Color.FromArgb(ra, c), 1.2f))
                    g.DrawArc(pen, sx - rr, sy - rr * 0.74f, rr * 2, rr * 1.48f, 188, 164);
            }

            // 水星：几点往上、往两边弹起，再被重力拉回去（方向和力道是这朵水花自己掷出来的）
            for (int k = 0; k < 6; k++)
            {
                float vx = s[3 + k * 3], vy = s[4 + k * 3], rs = s[5 + k * 3];
                float px = sx + vx * age;
                float py = sy + vy * age + 330f * age * age;
                if (py > sy + 18f) continue;              // 落到字面上就收住
                float r2 = rs * (1f - 0.45f * p);
                if (r2 <= 0.2f) continue;
                int al2 = py > sy ? (int)(130 * fade) : (int)(195 * fade);
                using (var b = new SolidBrush(Color.FromArgb(al2, c)))
                    g.FillEllipse(b, px - r2, py - r2, r2 * 2, r2 * 2);
                if (r2 > 1.1f)
                    using (var b = new SolidBrush(Color.FromArgb((int)(120 * fade), 255, 255, 255)))
                        g.FillEllipse(b, px - r2 * 0.4f, py - r2 * 0.5f, r2 * 0.8f, r2 * 0.8f);
            }

            // 砸点本身的亮斑
            using (var b = new SolidBrush(Color.FromArgb((int)(190 * fade), 255, 255, 255)))
                g.FillEllipse(b, sx - 2.6f, sy - 1.8f, 5.2f, 3.6f);
        }
    }

    // 阳光：光源在窗外右上角，光束方向固定、只有亮度缓慢呼吸；光斑会慢慢变形，
// 空气里的微尘带一点虚焦（bokeh）感
    Bitmap sunCache;
    DateTime sunStamp = DateTime.MinValue;

    // ---- 雪：颗粒慢慢飘，风给它们带偏，落到字顶和窗口底就堆起来 ----
    class Flake
    {
        public float x, y, r, spd, ph, sw, wW;
    }
    List<Flake> flakes;
    float[] sPack;          // 底部积雪：每列多高
    float[] sCap;           // 字顶积雪：每个桶一个固定的"厚薄"权重，真正的高度看 sCapLvl
    float[] sNoise;         // 雪面起伏：一次性生成的固定形状，永远不动（风只吹空中的雪片）
    float sCapLvl;          // 字顶积雪厚度（px）
    float sBase;            // 地上雪面整体高度：下久了会一路长高，最后把窗口填满
    float snowCover;        // 雪盖住数字的比例 0~1，用来把字换成反差的颜色
    static float snowInk;   // 顶部按钮也跟着换色：雪没过按钮时改成深色
    float sMeltRate;        // 停雪时算好的化雪速度（px/s），保证 Cfg.MeltSec 秒化完
    float sMeltPackRate;    // 积雪（每列雪包）的化雪速度
    float sMeltCapRate;     // 字顶雪脊的化雪速度
    bool sFull;             // 这一轮已经铺满窗口
    float sFullT;           // 铺满之后停雪发呆的时间（秒）
    bool sMeltCycle;        // 满了一轮的自动化雪（雪还开着，只是这轮不下了）
    public static bool SnowQuiet;   // 满场停雪 / 化雪期间不下新雪（画雪片时跳过）
    float snowLineY = -1f;  // 雪面高度（y）：数字露在雪上面的部分保持原色，埋进去的部分改成深色
    GraphicsPath snowSurf; // 雪面的实际轮廓：用它当裁剪区，埋进雪里的字才贴着起伏换色
    int sCapN;
    float snowW = -1f, snowH = -1f;
    float snowT = -1f;
    const int CapBuckets = 240;

    void EnsureSnow(float W, float H)
    {
        int iw = (int)W + 2;
        if (flakes == null || Math.Abs(snowW - W) > 0.6f || Math.Abs(snowH - H) > 0.6f)
        {
            snowW = W; snowH = H;
            int n = (int)(W * H / 900f);
            if (n < 55) n = 55;
            if (n > 300) n = 300;
            flakes = new List<Flake>(n);
            for (int i = 0; i < n; i++)
            {
                var f = new Flake();
                f.r = 0.9f + 2.4f * R01() * R01() + 0.5f * R01();   // 多数是小粒，少数是大片
                f.spd = 16f + 26f * R01() * (0.6f + f.r * 0.28f);
                f.ph = R01() * 6.283f;
                f.sw = 0.5f + 1.3f * R01();
                f.wW = 0.55f + 0.9f * R01();
                f.x = R01() * W;
                f.y = R01() * H;
                flakes.Add(f);
            }
        }
        if (sPack == null || sPack.Length != iw)
        {
            var old = sPack;
            sPack = new float[iw];
            if (old != null) for (int i = 0; i < old.Length && i < sPack.Length; i++) sPack[i] = old[i];
        }
        if (sCap == null || sCap.Length != CapBuckets)
        {
            sCap = new float[CapBuckets];
            for (int i = 0; i < sCap.Length; i++) sCap[i] = 0.68f + 0.64f * R01();   // 雪面本来就不齐
        }
        // 雪面那点自然的起伏做成一块固定的石头：位置永远不变，风怎么吹它都不挪
        if (sNoise == null || sNoise.Length != iw)
        {
            sNoise = new float[iw];
            double p1 = R01() * 6.283, p2 = R01() * 6.283, p3 = R01() * 6.283;
            for (int i = 0; i < iw; i++)
                sNoise[i] = 0.55f * (float)Math.Sin(i * 0.045 + p1)
                          + 0.30f * (float)Math.Sin(i * 0.0123 + p2)
                          + 0.15f * (float)Math.Sin(i * 0.11 + p3);
        }
    }

    void StepSnow(double t, float W, float H)
    {
        EnsureSnow(W, H);
        if (snowT < 0f) { snowT = (float)t; return; }
        float dt = (float)t - snowT;
        snowT = (float)t;
        if (dt <= 0f) return;
        if (dt > 0.08f) dt = 0.08f;                  // 卡一下也不让雪瞬移

        bool falling = Cfg.MotionOn("snow");
        if (!falling) { sFull = false; sFullT = 0f; sMeltCycle = false; SnowQuiet = false; MeltOnly(dt); return; }
        // 一轮下满之后的自动循环：停雪 → 慢慢化干净 → 再从头下一场
        if (sMeltCycle)
        {
            SnowQuiet = true;
            MeltOnly(dt, true);
            if (!SnowLeft()) { sMeltCycle = false; sFull = false; sFullT = 0f; sMeltRate = 0f; sMeltPackRate = 0f; sMeltCapRate = 0f; SnowQuiet = false; }
            return;
        }
        if (sFull)
        {
            // 铺满了就停：不再积雪，先让满场白雪停一会儿，再开始化
            SnowQuiet = true;
            sFullT += dt;
            if (sFullT >= 8f) { sMeltCycle = true; sMeltRate = 0f; MeltOnly(dt, true); }
            return;
        }
        SnowQuiet = false;
        float wind = Cfg.Wind;
        // 雪面整体一层层往上长：铺满时长自己调（1~20 分钟），满了就停住不再涨
        float fillSec = Math.Max(1, Cfg.SnowFillMin) * 60f;
        if (sBase < H) sBase = Math.Min(H, sBase + (H / fillSec) * dt);
        if (sBase >= H - 0.4f) { sBase = H; sFull = true; sFullT = 0f; }
        // 每列只能在雪面上再鼓起一小包，鼓包本身不无限长
        float capH = Math.Min(13f, H * 0.10f);
        if (capH < 5f) capH = 5f;
        // 数字顶上的那层雪匀速慢慢加厚：不跟着某一片雪跳，形状一直老老实实贴着字顶
        sCapLvl = Math.Min(4.2f, sCapLvl + 0.20f * dt);
        // 风也是一阵一阵的：吹一会儿松一会儿，雪片才会一块往一边走
        float gust = 0.55f + 0.45f * (float)(Math.Sin(t * 0.31) * Math.Sin(t * 0.107 + 0.9));
        float windBase = wind * 78f * gust;

        foreach (var f in flakes)
        {
            float sway = (float)Math.Sin(t * f.sw + f.ph) * (7f + f.r * 9f);
            float vx = windBase * f.wW * (1.25f - f.r * 0.22f) + sway;
            float vy = f.spd * (0.82f + 0.5f * (float)Math.Sin(t * 0.9 + f.ph * 1.7));

            float py = f.y;
            f.y += vy * dt;
            f.x += vx * dt;

            // 飘出去就从另一边回来
            if (f.x < -10f) f.x = W + 8f;
            else if (f.x > W + 10f) f.x = -8f;

            // 落在数字顶上：只算「积到了」，厚度在下面统一慢慢长，免得雪脊被一片片雪打得一抖一抖
            float hitY = textRect.Width > 4f ? GlyphTopAt(f.x) : -1f;
            if (hitY > 0f && py <= hitY && f.y > hitY && gTopN > 0)
            {
                RespawnFlake(f, W, H, true);
                continue;
            }

            // 落到雪面上：那一列再堆高一点
            if (f.y > H - 1f - sBase - (sPack[Math.Max(0, Math.Min(sPack.Length - 1, (int)f.x))]))
            {
                int cx = (int)Math.Max(0, Math.Min(sPack.Length - 1, f.x));
                float add = 2.2f + f.r * 1.1f;
                float[] wgt = { 0.18f, 0.52f, 1f, 0.52f, 0.18f };   // 一片雪落下来会摊开四五列，不在一根柱上扎钉
                for (int k = -2; k <= 2; k++)
                {
                    int c2 = cx + k;
                    if (c2 < 0 || c2 >= sPack.Length) continue;
                    // 越接近顶棚加得越少，自然停在一条雪线上，不会一直往上长
                    float room = 1f - sPack[c2] / capH;
                    if (room < 0f) room = 0f;
                    sPack[c2] = Math.Min(capH, sPack[c2] + add * wgt[k + 2] * room * room);
                }
                RespawnFlake(f, W, H, true);
            }
        }

        MeltOnly(dt);
    }

    // 还有没有雪留在画面上（关掉之后要接着化，不能一下就没了）
    bool SnowLeft()
    {
        if (sBase > 0.06f || sCapLvl > 0.06f) return true;
        if (sPack != null) for (int i = 0; i < sPack.Length; i++) if (sPack[i] > 0.06f) return true;
        return false;
    }

    // 只化不落：下着的时候慢慢压紧，停雪（或这一轮铺满了）以后按设定时长塌干净（5~300 秒可调）
    void MeltOnly(float dt) { MeltOnly(dt, false); }

    void MeltOnly(float dt, bool force)
    {
        if (dt <= 0f) return;
        bool on = Cfg.MotionOn("snow") && !force;
        float T = Math.Max(5f, (float)Cfg.MeltSec);              // 化雪总时长（秒）
        if (on) { sBase -= 0.01f * dt; sMeltRate = 0f; }        // 还下着：雪面只往上长，几乎不回落
        else
        {
            // 停雪那一刻按当时的高度算好速度，不管堆到多厚都正好 T 秒化干净
            if (sMeltRate <= 0f)
            {
                sMeltRate = Math.Max(0.02f, sBase / T);
                float mx = 0f;
                if (sPack != null) for (int i = 0; i < sPack.Length; i++) if (sPack[i] > mx) mx = sPack[i];
                sMeltPackRate = Math.Max(0.01f, mx / T);
                sMeltCapRate = Math.Max(0.005f, sCapLvl / T);
            }
            sBase -= sMeltRate * dt;
        }
        if (sBase < 0f) sBase = 0f;
        if (sPack != null)
            for (int i = 0; i < sPack.Length; i++)
            {
                if (sPack[i] <= 0f) continue;
                if (on) sPack[i] -= (sPack[i] * 0.005f + 0.004f) * dt;      // 还下着：几乎不化，只是慢慢压紧
                else sPack[i] -= (sMeltPackRate > 0f ? sMeltPackRate : 0.62f) * dt;   // 停雪：T 秒化干净
                if (sPack[i] < 0f) sPack[i] = 0f;
            }
        if (on) sCapLvl -= (sCapLvl * 0.027f + 0.010f) * dt;
        else sCapLvl -= (sMeltCapRate > 0f ? sMeltCapRate : 0.19f) * dt;   // 字顶雪脊也 T 秒化干净
        if (sCapLvl < 0f) sCapLvl = 0f;

        // 化的时候雪面还是一边塌一边往两边摊，边缘不会立成尖刺
        if (sPack != null)
            for (int i = 1; i < sPack.Length - 1; i++)
            {
                float avg = (sPack[i - 1] + sPack[i + 1]) * 0.5f;
                sPack[i] += (avg - sPack[i]) * Math.Min(1f, 3.2f * dt);
            }
    }

    void RespawnFlake(Flake f, float W, float H, bool fromTop)
    {
        f.r = 0.9f + 2.4f * R01() * R01() + 0.5f * R01();
        f.spd = 16f + 26f * R01() * (0.6f + f.r * 0.28f);
        f.ph = R01() * 6.283f;
        f.sw = 0.5f + 1.3f * R01();
        f.wW = 0.55f + 0.9f * R01();
        f.x = R01() * W;
        f.y = fromTop ? (-6f - R01() * H * 0.22f) : R01() * H;
    }

    void DrawSnow(Graphics g, float W, float H, double t, Color tc)
    {
        StepSnow(t, W, H);
        snowCover = 0f;
        snowLineY = -1f;
        if (flakes == null) return;
        Color white = Blend(tc, Color.White, 0.92f);

        // 1) 地上积雪：雪面整体高度 + 每列的小鼓包，连成一条起伏的雪坡
        if (sPack != null && sPack.Length > 2)
        {
            bool any = sBase > 0.15f;
            if (!any) for (int i = 0; i < sPack.Length; i++) if (sPack[i] > 0.15f) { any = true; break; }
            if (any)
            {
                // 雪面：整体高度 + 起伏。有风就抖、就被吹平；没风就是一潭死水的静雪
                float w = Math.Max(0f, Math.Min(1f, Cfg.Wind));
                // 浮平：风越大，原来那点起伏被抹得越平
                float flat = 1f - 0.55f * w;
                // 天平：整片雪面慢慢往一边斜再回来，像被风压着晃（约 28 秒一个来回）
                float jp = Math.Max(0f, Math.Min(100, Cfg.SnowJit)) / 100f;   // 抖多厉害，用户在设置里自己定
                float tilt = w * 0.6f * jp * (float)Math.Sin(t * 0.22);
                // 抖动：只在大阵风来的时候抖一阵，平时几乎贴着不动；拉到 0 就彻底静止
                float jit = 2.6f * jp * w;
                if (jit > 0.001f)
                {
                    float pulse = (float)Math.Sin(t * 0.13 + 1.1);
                    if (pulse < 0f) pulse = 0f;
                    jit *= 0.05f + 0.95f * pulse * pulse * pulse;
                }
                var hm = new float[sPack.Length];
                for (int i = 0; i < hm.Length; i++)
                {
                    float nz = (sNoise != null && i < sNoise.Length) ? sNoise[i] * 3.4f * flat : 0f;
                    float sh = 0f;
                    if (w > 0.005f)
                    {
                        float u = (float)i;
                        sh = jit * (0.55f * (float)Math.Sin(t * 1.1 + u * 0.075)
                                  + 0.30f * (float)Math.Sin(t * 2.4 + u * 0.29)
                                  + 0.15f * (float)Math.Sin(t * 4.3 + u * 0.61));
                    }
                    float tl = tilt * (i / Math.Max(1f, (float)(hm.Length - 1)) - 0.5f) * 2f;
                    hm[i] = Math.Min(H, sBase + nz + sh + tl);
                }
                // 雪盖住数字多少：数字陷进雪里就换成反差的颜色
                float avg = 0f;
                for (int i = 0; i < hm.Length; i++) avg += hm[i];
                avg /= Math.Max(1, hm.Length);
                float snowTop = H - avg;
                snowLineY = snowTop;
                // 雪面涨到按钮那一行才把按钮翻成深色
                snowInk = Math.Max(0f, Math.Min(1f, (30f - snowTop) / 12f));
                if (textRect.Height > 2f)
                    snowCover = Math.Max(0f, Math.Min(1f, (textRect.Bottom - snowTop) / textRect.Height));

                using (var p = new GraphicsPath())
                {
                    float topMin = H;
                    for (int i = 0; i < hm.Length; i++) if (H - hm[i] < topMin) topMin = H - hm[i];
                    p.StartFigure();
                    p.AddLine(0, H, 0, H - hm[0]);
                    // 两列并一段：雪面本来就是缓坡，少一半线段肉眼看不出，CPU 省下来
                    for (int i = 2; i < hm.Length; i += 2)
                        p.AddLine(i - 2, H - hm[i - 2], i, H - hm[i]);
                    p.AddLine(hm.Length - 1, H - hm[hm.Length - 1], W, H);
                    p.CloseFigure();
                    // 渐变只铺在雪体本身这一段高度里：以前固定取底部 44px，雪长高以后笔刷会在上方平铺，露出横条
                    int gTop2 = Math.Max(0, (int)topMin - 1);
                    int gH2 = Math.Max(2, (int)H - gTop2);
                    using (var b = new LinearGradientBrush(new Rectangle(0, gTop2, Math.Max(1, (int)W), gH2),
                              Color.FromArgb(246, white), Color.FromArgb(232, Blend(tc, Color.White, 0.74f)), 90f))
                    {
                        b.WrapMode = System.Drawing.Drawing2D.WrapMode.TileFlipXY;   // 万一越界也只镜像，不出现硬接缝
                        g.FillPath(b, p);
                    }
                    // 留一份雪面轮廓，画字的时候拿它当裁剪区，埋在雪里的字才贴着起伏换色
                    if (snowSurf != null) snowSurf.Dispose();
                    snowSurf = (GraphicsPath)p.Clone();
                }
            }
        }

        // 2) 雪片：近处大一点亮一点，远处小而淡（雪停了空中的雪片就收掉，只留地上和字上的积雪在化）
        if (Cfg.MotionOn("snow") && !SnowQuiet)
        foreach (var f in flakes)
        {
            int a = (int)(70 + 130 * Math.Min(1f, f.r / 2.6f));
            float rr = f.r;
            if (rr > 2.6f)   // 只有最大的几片带一点点柔光
                using (var b = new SolidBrush(Color.FromArgb(a / 10, 255, 255, 255)))
                    g.FillEllipse(b, f.x - rr * 1.3f, f.y - rr * 1.3f, rr * 2.6f, rr * 2.6f);
            using (var b = new SolidBrush(Color.FromArgb(a, white)))
                g.FillEllipse(b, f.x - rr * 0.5f, f.y - rr * 0.5f, rr, rr);
        }

        // 3) 字顶积雪：顺着数字轮廓压一条连绵的雪脊，不是一排小方柱
        if (sCap != null && gTop != null && gTopN > 0 && textRect.Width > 4f)
        {
            int runStart = -1;
            // 相邻两三个桶的空档直接连上，免得雪脊被切成一根根小柱子
            bool[] vis = new bool[sCap.Length];
            for (int b = 0; b < sCap.Length; b++) vis[b] = sCapLvl > 0.12f && CapTopOf(b) >= 0f;
            for (int b = 0; b < vis.Length; b++)
            {
                if (vis[b]) continue;
                int l = b - 1, r = b;
                while (l >= 0 && !vis[l]) l--;
                while (r < vis.Length && !vis[r]) r++;
                if (l >= 0 && r < vis.Length && r - l <= 2) for (int k = l + 1; k < r; k++) vis[k] = true;
            }
            for (int b = 0; b <= sCap.Length; b++)
            {
                bool valid = b < sCap.Length && vis[b];
                if (valid && runStart < 0) runStart = b;
                if (!valid && runStart >= 0)
                {
                    DrawCapRun(g, runStart, b - 1, Blend(white, Color.FromArgb(184, 208, 226), 0.30f));
                    runStart = -1;
                }
            }
        }
    }

    // 第 b 个桶对应的字形最高点（屏幕 y）；没墨返回 -1
    float CapTopOf(int b)
    {
        if (gTop == null || gTopN <= 0) return -1f;
        int i0 = (int)((float)b * gTopN / CapBuckets);
        int i1 = (int)((float)(b + 1) * gTopN / CapBuckets);
        float top = -1f;
        for (int i = i0; i < i1 && i < gTopN; i++)
            if (gTop[i] >= 0f && (top < 0f || gTop[i] < top)) top = gTop[i];
        return top < 0f ? -1f : top + gTopY0;
    }

    // 一段连续的雪盖：上沿平滑，两侧收成薄边，底下贴着字形
    void DrawCapRun(Graphics g, int a, int b, Color white)
    {
        if (a < 0 || b < a) return;
        float xa = gTopX0 + (float)a * gTopN / CapBuckets;
        float xb = gTopX0 + (float)(b + 1) * gTopN / CapBuckets;
        int steps = (int)(xb - xa);
        if (steps < 2) return;
        if (steps > 420) steps = 420;

        var topPts = new List<PointF>();
        var botPts = new List<PointF>();
        float prevTop = -1f;
        for (int s = 0; s <= steps; s++)
        {
            int bk = a + (int)((float)(b - a + 1) * s / steps);
            if (bk > b) bk = b;
            if (bk < a) bk = a;
            float top = CapTopOf(bk);
            if (top < 0f) continue;
            // 字形之间高度一跳就是几十像素：这里断成两段，各自盖各自的雪，
            // 硬连过去会拉出一条斜的白丝挂在两个数字中间
            if (prevTop > 0f && Math.Abs(top - prevTop) > 3f)
            {
                EmitCapRun(g, topPts, botPts, white);
                topPts.Clear(); botPts.Clear();
            }
            prevTop = top;
            // 三个桶取平均，雪脊就不会一格一格地跳
            float hsum = 0f; int hn = 0;
            for (int k = -1; k <= 1; k++)
            {
                int q = bk + k;
                if (q < a || q > b) continue;
                hsum += sCap[q]; hn++;
            }
            // 只有比较平的肩膀才存得住雪，斜的和圆的会滑掉
            float tp = CapTopOf(Math.Max(a, bk - 1)), tn = CapTopOf(Math.Min(b, bk + 1));
            float slope = (tp >= 0f && tn >= 0f) ? Math.Abs(tn - tp) : 1.4f;
            float flat = Math.Max(0.45f, 1f - slope * 0.45f);
            float h = (hn > 0 ? hsum / hn : sCap[bk]) * sCapLvl * flat;
            float edge = Math.Min(1f, Math.Min(s + 1f, steps - s + 1f) / (steps * 0.18f + 0.001f));
            h *= 0.34f + 0.66f * edge;
            if (h < 0.35f) h = 0.35f;
            float x = xa + s;
            topPts.Add(new PointF(x, top - h));
            botPts.Add(new PointF(x, top + 3f));
        }
        if (topPts.Count < 2) return;
        EmitCapRun(g, topPts, botPts, white);
    }

    // 把一段雪脊画出来（填充 + 顶上一点极淡的高光）
    void EmitCapRun(Graphics g, List<PointF> topPts, List<PointF> botPts, Color white)
    {
        if (topPts == null || botPts == null) return;
        if (topPts.Count < 2) { topPts.Clear(); botPts.Clear(); return; }
        var bots = new List<PointF>(botPts);
        bots.Reverse();
        using (var p = new GraphicsPath())
        {
            p.AddLines(topPts.ToArray());
            p.AddLines(bots.ToArray());
            p.CloseFigure();
            using (var br = new SolidBrush(Color.FromArgb(236, white))) g.FillPath(br, p);
        }
        // 只在雪脊顶上扫一道极淡的高光，别描整圈：整圈描边会在字形接缝处画出竖细丝
        if (topPts.Count > 2)
        {
            using (var tp2 = new GraphicsPath())
            {
                tp2.AddLines(topPts.ToArray());
                using (var pen = new Pen(Color.FromArgb(46, 255, 255, 255), 1f)) g.DrawPath(pen, tp2);
            }
        }
    }

    void DrawSun(Graphics g, float W, float H, double t, Color tc)
    {
        int iw = (int)Math.Round(W), ih = (int)Math.Round(H);
        if (iw < 4 || ih < 4) return;
        if (sunCache == null || sunCache.Width != iw || sunCache.Height != ih)
        {
            if (sunCache != null) sunCache.Dispose();
            sunCache = new Bitmap(iw, ih);
            sunStamp = DateTime.MinValue;
        }
        // 光的呼吸很慢，110ms 重算一次足够，肉眼看不出跳帧
        if ((DateTime.Now - sunStamp).TotalMilliseconds > 110)
        {
            sunStamp = DateTime.Now;
            using (var cg = Graphics.FromImage(sunCache))
            {
                cg.Clear(Color.Transparent);
                DrawSunRaw(cg, iw, ih, t, tc);
            }
        }
        g.DrawImageUnscaled(sunCache, 0, 0);
        DrawDust(g, iw, ih, t);
    }

    void DrawSunRaw(Graphics g, float W, float H, double t, Color tc)
    {
        bool clear = Cfg.ClearBg;
        // 透明底没有底色可依托，光得自己暖一点、浓一点，才像真的晒在桌面上
        Color warm = clear ? Color.FromArgb(255, 230, 172) : Blend(tc, Color.FromArgb(255, 224, 150), 0.45f);
        float cx = W * 1.04f, cy = -H * 0.16f;
        float R = W * 1.2f + H * 0.65f;
        float breathe = 0.5f + 0.5f * (float)Math.Sin(t * 0.26);

        GraphicsState st = g.Save();
        g.SetClip(new RectangleF(0, 0, W, H), CombineMode.Intersect);

        if (clear)
        {
            // 一层斜着铺过来的暖光幕：桌面被晒到的那片
            using (var br = new LinearGradientBrush(new RectangleF(-W * 0.25f, 0, W, H),
                      Color.FromArgb(34, 255, 228, 170), Color.FromArgb(0, 255, 228, 170), 208f))
                g.FillRectangle(br, 0, 0, W, H);
        }

        float ang0 = 2.2f;                       // 指向左下方
        for (int i = 0; i < 7; i++)
        {
            float spread = (i - 3f) * 0.105f + (TR(i, 31) - 0.5f) * 0.03f;
            double ang = ang0 + spread + Math.Sin(t * 0.05 + TR(i, 32) * 6.28) * 0.01;
            float edge = 1f - Math.Abs(i - 3.0f) / 5.0f;
            float wMax = 11f + 15f * TR(i, 33);
            int baseA = clear ? 54 : 40;         // 透明底光束更实
            int brA = clear ? 34 : 24;

            // 一束光画两遍：宽而淡的一层当“边缘虚化”，窄而亮的一层当“光芯”
            for (int pass = 0; pass < 2; pass++)
            {
                float wMul = pass == 0 ? (clear ? 3.1f : 2.6f) : 1f;
                float aMul = pass == 0 ? 0.45f : 1f;
                const int SEG = 14;
                for (int k = 0; k < SEG; k++)
                {
                    float k0 = k / (float)SEG, k1 = (k + 1) / (float)SEG;
                    int a = (int)((baseA + brA * breathe) * edge * Math.Pow(1 - k0, 1.55) * aMul);
                    if (a < 2) continue;
                    float d0 = R * k0, d1 = R * k1;
                    using (var pen = new Pen(Color.FromArgb(a, warm), wMax * wMul * (1f - 0.45f * k0)))
                        g.DrawLine(pen,
                            cx + (float)Math.Cos(ang) * d0, cy + (float)Math.Sin(ang) * d0,
                            cx + (float)Math.Cos(ang) * d1, cy + (float)Math.Sin(ang) * d1);
                }
            }
        }

        // 光斑：形状随时间慢慢变形，像光穿过窗框/树叶投在玻璃上的亮块
        using (var p = new GraphicsPath())
        {
            int pts = 9;
            float bx = W * 0.80f, by = H * 0.22f, br2 = W * 0.30f + H * 0.16f;
            var list = new PointF[pts];
            for (int i = 0; i < pts; i++)
            {
                double a2 = i * Math.PI * 2 / pts;
                float rr = br2 * (0.72f + 0.34f * (float)Math.Sin(t * 0.35 + TR(i, 34) * 6.28));
                list[i] = new PointF(bx + (float)Math.Cos(a2) * rr,
                                     by + (float)Math.Sin(a2) * rr * 0.62f);
            }
            p.AddClosedCurve(list, 0.5f);
            using (var br = new PathGradientBrush(p))
            {
                br.CenterPoint = new PointF(bx, by);
                br.CenterColor = Color.FromArgb((int)((clear ? 34 : 26) + 20 * breathe), warm);
                br.SurroundColors = new Color[] { Color.FromArgb(0, warm) };
                g.FillPath(br, p);
            }
        }

        // 透明底：几颗虚焦散景，像光穿过树叶、玻璃时在空气里留下的圆光斑
        if (clear)
        {
            for (int i = 0; i < 6; i++)
            {
                float bxp = W * (0.30f + 0.66f * TR(i, 71)) + (float)Math.Sin(t * 0.23 + TR(i, 72) * 6.28) * 7f;
                float byp = H * (0.06f + 0.52f * TR(i, 73)) + (float)Math.Cos(t * 0.19 + TR(i, 74) * 6.28) * 5f;
                float rr = 4.5f + 13f * TR(i, 75);
                int aa = (int)((24 + 24 * TR(i, 76)) * (0.65f + 0.55f * breathe));
                if (aa < 2) continue;
                using (var p3 = new GraphicsPath())
                {
                    p3.AddEllipse(bxp - rr, byp - rr, rr * 2, rr * 2);
                    using (var br3 = new PathGradientBrush(p3))
                    {
                        br3.CenterColor = Color.FromArgb(aa, 255, 242, 208);
                        br3.SurroundColors = new Color[] { Color.FromArgb(0, 255, 242, 208) };
                        g.FillPath(br3, p3);
                    }
                }
                using (var b3 = new SolidBrush(Color.FromArgb((int)(aa * 0.8f), 255, 252, 236)))
                    g.FillEllipse(b3, bxp - rr * 0.2f, byp - rr * 0.2f, rr * 0.4f, rr * 0.4f);
            }
        }

        // 整片角落柔光
        using (var p = new GraphicsPath())
        {
            float gr = W * 0.95f;
            p.AddEllipse(cx - gr, cy - gr, gr * 2, gr * 2);
            using (var br = new PathGradientBrush(p))
            {
                br.CenterPoint = new PointF(cx, cy);
                br.CenterColor = Color.FromArgb((int)((clear ? 96 : 74) + 26 * breathe), warm);
                br.SurroundColors = new Color[] { Color.FromArgb(0, warm) };
                g.FillPath(br, p);
            }
        }
        g.Restore(st);
    }

    // 空气里的微尘：缓慢上浮、轻轻横摆，虚焦的小光点带一圈淡边
    void DrawDust(Graphics g, float W, float H, double t)
    {
        for (int i = 0; i < 18; i++)
        {
            float bx = TR(i, 21) * W;
            float sp = 4f + 8f * TR(i, 22);
            float y = (float)((H + 40f) - ((t * sp + TR(i, 23) * (H + 40f)) % (H + 40f)));
            float x = bx + (float)(Math.Sin(t * 0.5 + TR(i, 24) * 6.28) * 5f);
            float r = 0.8f + 1.3f * TR(i, 25);
            int a = (int)(20 + 34 * TR(i, 26));
            using (var b = new SolidBrush(Color.FromArgb((int)(a * 0.4f), 255, 244, 214)))
                g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
            using (var b = new SolidBrush(Color.FromArgb(a, 255, 250, 232)))
                g.FillEllipse(b, x - r * 0.45f, y - r * 0.45f, r * 0.9f, r * 0.9f);
        }
    }

    // 太阳雨：毛毛雨还没落地就被晒没了，数字顶上腾起一层热汽——升、散、再长出来
    void DrawSteam(Graphics g, float W, float H, double t, Color tc)
    {
        if (!(Cfg.MotionOn("rain") && Cfg.MotionOn("sun"))) return;
        if (Cfg.RainLv > 1) return;                       // 中雨大雨落得太快，轮不到蒸发；毛毛雨和小雨才晒得掉
        if (textRect.Height <= 0) return;

        bool strong = Cfg.RainLv == 1;                    // 小雨是主角：细密雨丝最容易被太阳晒成汽
        float top = inkTop + 2f;                          // 从数字顶面直接冒
        float left = textRect.Left + 8f, right = textRect.Right - 8f;
        if (right <= left) return;

        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color steam = Cfg.ClearBg ? Color.FromArgb(255, 252, 248) : Blend(Blend(tc, Color.White, 0.8f), Color.FromArgb(255, 250, 240), 0.35f);
        float windNow = WindAt(t);                        // 汽跟着风跑，风大就飘得更远
        float windYNow = WindYAt(t);                      // 竖向那一路：往上托时汽升得更快

        // 冒汽的口子落在每个数字自己的顶面上（冒号空档不冒），这样看着是「字在蒸发」
        var src = new System.Collections.Generic.List<float>();
        if (gCount > 0)
        {
            for (int i = 0; i < gCount && i < gx0.Length; i++)
            {
                char ch = clockText[i];
                if (ch == ':' || ch == ' ') continue;
                int per = strong ? 3 : 2;                 // 每个数字几个口子
                for (int k = 0; k < per; k++)
                {
                    float u = (k + 0.5f) / per;
                    float xx = gx0[i] + (gx1[i] - gx0[i]) * (u + (TR(i * 7 + k, 69) - 0.5f) * 0.95f);
                    if (xx > left && xx < right) src.Add(xx);
                }
            }
        }
        if (src.Count == 0) { src.Add((left + right) * 0.5f); }

        int n = src.Count;
        for (int i = 0; i < n; i++)
        {
            float x0 = src[i];
            // 每个口子吐出两三缕，错开相位，看着一直在冒
            for (int k = 0; k < 2; k++)
            {
                int id = i * 5 + k;
                float dur = 5.6f + 4.6f * TR(id, 61);         // 一缕汽从字顶升到顶要用 5.6~10 秒，慢悠悠地飘
                double raw = t / dur + TR(id, 62);
                float p = (float)(raw - Math.Floor(raw));
                float riseCap = Math.Max(10f, (top - 6f) * 0.94f);  // 上面就这么多地方，别顶出窗口被裁成白条
                float rise = riseCap * (0.32f + 0.68f * TR(id, 63));
                // 无风时汽笔直往上抽，只有一丝自己的呼吸；有风才被吹歪
                float st = Math.Abs(windNow) < 0.02f ? 0f : Math.Min(1f, (Math.Abs(windNow) - 0.02f) / 0.22f);
                float sway = (float)Math.Sin(p * 3.4 + TR(id, 65) * 6.28) * (1.2f + 3.0f * TR(id, 66)) * (0.22f + 0.78f * st);
                float y = top - p * rise * (1f - windYNow * 0.34f);   // 上托时升得快，下压时汽贴着字顶慢慢漫
                float w = 3.4f + p * 6.2f * (0.7f + 0.6f * TR(id, 67));
                float hh = 8.5f + p * 11f * (0.7f + 0.6f * TR(id, 69));
                float a = (float)Math.Sin(Math.PI * p);
                a = (float)Math.Pow(a, 0.7) * (strong ? 0.34f : 0.21f) * (0.55f + 0.45f * TR(id, 68));   // 升得慢了，同屏的汽更多，单缕要更淡才不糊
                int al = (int)(a * 255);
                if (al <= 2) continue;

                float cx = x0 + sway + windNow * (14f + 48f * p), cy = y;
                // 竖向拉长的两圈：像一缕热汽往上抽，不是圆点
                using (var p2 = new GraphicsPath())
                {
                    p2.AddEllipse(cx - w * 1.8f, cy - hh * 1.7f, w * 3.6f, hh * 3.4f);
                    using (var br = new PathGradientBrush(p2))
                    {
                        br.CenterColor = Color.FromArgb((int)(al * 0.40f), steam);
                        br.SurroundColors = new Color[] { Color.FromArgb(0, steam) };
                        g.FillPath(br, p2);
                    }
                }
                using (var pp = new GraphicsPath())
                {
                    pp.AddEllipse(cx - w, cy - hh, w * 2f, hh * 2f);
                    using (var br = new PathGradientBrush(pp))
                    {
                        br.CenterColor = Color.FromArgb((int)(al * 0.80f), steam);
                        br.SurroundColors = new Color[] { Color.FromArgb(0, steam) };
                        g.FillPath(br, pp);
                    }
                }
            }
        }

        // 贴着字沿压一条极淡的水汽带，像热气顺着数字往上漫
        float bandH = 13f + 9f * (strong ? 1f : 0.5f);
        var band = new RectangleF(0, top - bandH, W, bandH + 8f);
        using (var br = new LinearGradientBrush(band, Color.FromArgb(0, steam),
                  Color.FromArgb(strong ? 24 : 15, steam), 90f))
        {
            var cb = new ColorBlend(3);
            cb.Colors = new Color[] { Color.FromArgb(0, steam), Color.FromArgb(strong ? 11 : 7, steam),
                                      Color.FromArgb(strong ? 24 : 15, steam) };
            cb.Positions = new float[] { 0f, 0.62f, 1f };
            br.InterpolationColors = cb;
            g.FillRectangle(br, band);
        }

        g.SmoothingMode = old;
    }

    void BuildTray()
    {
        tray = new NotifyIcon();
        try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { tray.Icon = SystemIcons.Application; }
        tray.Text = "北京时间";
        tray.Visible = true;

        var menu = new ContextMenuStrip();
        menu.Font = new Font("Microsoft YaHei UI", 9f);
        var mShow = new ToolStripMenuItem("显示小窗");
        mShow.Click += delegate { ShowClock(); };
        var mAlarm = new ToolStripMenuItem("闹钟…");
        mAlarm.Click += delegate { ShowClock(); OpenAlarm(); };
        var mSet = new ToolStripMenuItem("外观设置…");
        mSet.Click += delegate { ShowClock(); OpenSettings(); };
        var mTheme = new ToolStripMenuItem("主题库…");
        mTheme.Click += delegate { ShowClock(); OpenThemes(); };
        var mExit = new ToolStripMenuItem("退出");
        mExit.Click += delegate { exiting = true; tray.Visible = false; Close(); };
        menu.Items.Add(mShow);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mAlarm);
        menu.Items.Add(mSet);
        menu.Items.Add(mTheme);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mExit);
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { ShowClock(); };
    }

    public void ShowClock()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;   // CS_DROPSHADOW
            if (Cfg.ClearBg) cp.ExStyle |= WS_EX_LAYERED;
            return cp;
        }
    }

    void BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Font = new Font("Microsoft YaHei UI", 9f);
        var m24 = new ToolStripMenuItem("24 小时制");
        var m12 = new ToolStripMenuItem("12 小时制");
        m24.Click += delegate { SetMode("24"); };
        m12.Click += delegate { SetMode("12"); };
        var mTop = new ToolStripMenuItem("窗口置顶");
        mTop.Checked = Cfg.TopMost;
        mTop.Click += delegate
        {
            Cfg.TopMost = !Cfg.TopMost;
            TopMost = Cfg.TopMost;
            mTop.Checked = Cfg.TopMost;
            Cfg.Save();
        };
        var mSet = new ToolStripMenuItem("外观设置…");
        mSet.Click += delegate { OpenSettings(); };
        var mAlarm = new ToolStripMenuItem("闹钟…");
        mAlarm.Click += delegate { OpenAlarm(); };
        var mExit = new ToolStripMenuItem("退出");
        mExit.Click += delegate { Close(); };
        menu.Items.Add(m24);
        menu.Items.Add(m12);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mTop);
        menu.Items.Add(mSet);
        menu.Items.Add(mAlarm);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(mExit);
        ContextMenuStrip = menu;
    }

    public void SetMode(string m)
    {
        Cfg.Mode = m;
        Cfg.Save();
        ApplySize();
        Invalidate();
    }

    void Refresh2()
    {
        DateTime bj = DateTime.UtcNow.AddHours(8);
        string hh;
        if (Cfg.Mode == "12")
        {
            int h = bj.Hour % 12;
            if (h == 0) h = 12;
            hh = h.ToString("00");
            periodText = bj.Hour < 12 ? "上午" : "下午";
        }
        else
        {
            hh = bj.Hour.ToString("00");
            periodText = "";
        }
        clockText = hh + ":" + bj.Minute.ToString("00") + ":" + bj.Second.ToString("00");
        string dateStr = bj.ToString("yyyy-MM-dd") + "  " + WeekCn(bj.DayOfWeek);
        dateText = Cfg.Mode == "12" ? (periodText + "   " + dateStr) : dateStr;

        if (!ringing)
        {
            if (snoozeUntil != DateTime.MinValue)
            {
                if (DateTime.Now >= snoozeUntil)
                {
                    snoozeUntil = DateTime.MinValue;
                    StartRing();
                }
            }
            else
            {
                for (int ai = 0; ai < Cfg.Alarms.Count; ai++)
                {
                    Cfg.AlarmEntry a = Cfg.Alarms[ai];
                    if (!a.On) continue;
                    if (!a.HitToday(bj.DayOfWeek)) continue;
                    if (bj.Hour != a.H || bj.Minute != a.M) continue;
                    string key = bj.ToString("yyyyMMddHHmm") + "#" + ai.ToString();
                    if (lastFired == key) continue;
                    lastFired = key;
                    Cfg.AlarmTime = a.Time;      // 让全屏弹窗显示是哪一条闹钟
                    StartRing();
                    break;
                }
            }
        }
        if (ringing)
        {
            if ((DateTime.Now - ringStart).TotalSeconds > 60) StopRing();
            else if ((DateTime.Now - lastBeep).TotalMilliseconds > 1200) Beep();
        }
        SyncClearStyle();
        Invalidate();
    }

    bool layeredOn;     // 当前窗口是否已经是 layered（透明）样式

    // 透明模式要换窗口样式（WS_EX_LAYERED），句柄得重建一次
    void SyncClearStyle()
    {
        bool want = Cfg.ClearBg;
        if (want == layeredOn) return;
        layeredOn = want;
        RecreateHandle();
        TopMost = Cfg.TopMost;
        UpdateRegion();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        layeredOn = Cfg.ClearBg;
        if (layeredOn) UpdateRegion();
    }
    DateTime ringStart;
    DateTime lastBeep = DateTime.MinValue;
    string lastFired = "";

    void Beep()
    {
        lastBeep = DateTime.Now;
        try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
    }

    void StartRing()
    {
        ringing = true;
        ringStart = DateTime.Now;
        ringBlink = 0;
        TopMost = true;
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        Beep();

        // 全屏提示，盖住桌面上的其它窗口
        if (alert != null)
        {
            try { alert.Close(); } catch { }
            alert = null;
        }
        alert = new RingAlert(this);
        alert.Show();
        alert.Activate();
    }

    void StopRing()
    {
        ringing = false;
        if (alert != null)
        {
            try { alert.Close(); } catch { }
            alert = null;
        }
        Invalidate();
    }

    void Snooze(int minutes)
    {
        StopRing();
        snoozeUntil = DateTime.Now.AddMinutes(minutes);
        lastFired = "";
        Invalidate();
    }

    public void StopRingFromAlert()
    {
        StopRing();
    }

    public void SnoozeFromAlert(int minutes)
    {
        Snooze(minutes);
    }

    static string WeekCn(DayOfWeek d)
    {
        switch (d)
        {
            case DayOfWeek.Monday: return "星期一";
            case DayOfWeek.Tuesday: return "星期二";
            case DayOfWeek.Wednesday: return "星期三";
            case DayOfWeek.Thursday: return "星期四";
            case DayOfWeek.Friday: return "星期五";
            case DayOfWeek.Saturday: return "星期六";
            default: return "星期日";
        }
    }

    // 这个颜色够不够亮：决定描边用深色还是亮色
    static float Lum(Color c)
    {
        return (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;
    }

    // 字体画在 top 的时候，数字真正从 top 往下几像素才开始（字体上下的留白）
    static float InkGap(Font f)
    {
        try
        {
            float em = f.FontFamily.GetEmHeight(f.Style);
            float asc = f.FontFamily.GetCellAscent(f.Style) * f.Size / em;
            float gap = asc - f.Size * 0.715f;
            if (gap < 0f) gap = 0f;
            if (gap > f.Size * 0.62f) gap = f.Size * 0.62f;
            return gap;
        }
        catch { return f.Size * 0.2f; }
    }

    // 量出每个字符占的横向范围（缓存：文字/字号/字体没变就不重量）
    void MeasureGlyphs(Graphics g, Font f, string s, float left)
    {
        string key = s + "|" + f.Size.ToString("0.##") + "|" + f.FontFamily.Name + "|" + left.ToString("0.#");
        if (key == gKey) return;
        gKey = key;
        gCount = s.Length;
        if (gx0.Length < gCount) { gx0 = new float[gCount]; gx1 = new float[gCount]; }
        float cur = left;
        using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            for (int i = 0; i < gCount; i++)
            {
                float w = g.MeasureString(s.Substring(i, 1), f, new PointF(0, 0), fmt).Width;
                gx0[i] = cur; gx1[i] = cur + w;
                cur += w;
            }
        }
    }

    // 这个横坐标是不是正落在某个数字上（冒号之间的空档不算）
    bool OnGlyph(float x)
    {
        if (gCount <= 0) return false;
        for (int i = 0; i < gCount && i < gx0.Length; i++)
        {
            char ch = clockText[i];
            if (ch == ':' || ch == ' ') continue;
            if (x >= gx0[i] - 2f && x <= gx1[i] + 2f) return true;
        }
        return false;
    }

    // ---- 数字的真实轮廓：每一列最靠上的那点墨在哪 ----
    // 以前整行只有一个「字顶」，雨一律在那条水平线溅开，看着像撞在一块看不见的玻璃上。
    // 现在按列扫出字形上沿，数字高就高、数字矮就矮（"1" 比 "8" 窄、"12" 中间有空档都能体现），
    // 雨点砸到哪一列就在那一列的高度溅开，跟着笔画的坡走。
    float[] gTop;                 // 每列墨顶（位图内行号，加 gTopY0 才是屏幕 y）；-1 表示这列没墨
    float gTopX0;                 // 第 0 列对应的屏幕 x
    float gTopY0;                 // 文字区域顶边对应的屏幕 y
    int gTopN;
    string gTopKey = "";

    void BuildGlyphTop(Graphics g, Font f, string s, RectangleF tr)
    {
        if (tr.Width < 4f || tr.Height < 4f) return;
        string key = s + "|" + f.Size.ToString("0.##") + "|" + f.FontFamily.Name + "|" + (int)f.Style
                   + "|" + ((int)tr.X) + "|" + ((int)tr.Y) + "|" + ((int)tr.Width) + "|" + ((int)tr.Height);
        if (key == gTopKey && gTop != null) return;
        gTopKey = key;

        int w = (int)Math.Ceiling(tr.Width) + 2;
        int h = (int)Math.Ceiling(tr.Height) + 2;
        if (w < 1 || h < 1 || w > 2600 || h > 1600) return;

        gTop = new float[w];
        for (int i = 0; i < w; i++) gTop[i] = -1f;
        gTopX0 = tr.X; gTopN = w; gTopY0 = tr.Y;

        try
        {
            using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var gg = Graphics.FromImage(bmp))
            using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                gg.Clear(Color.Transparent);
                gg.TextRenderingHint = TextRenderingHint.AntiAlias;
                fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                using (var br = new SolidBrush(Color.White))
                    gg.DrawString(s, f, br, 0f, 0f, fmt);   // 位图 = 文字区域本身，行号加回 tr.Y 才是屏幕 y

                var rect = new Rectangle(0, 0, w, h);
                var data = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly,
                                        System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                byte[] buf = new byte[Math.Abs(data.Stride) * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                bmp.UnlockBits(data);

                int stride = Math.Abs(data.Stride);
                for (int x = 0; x < w; x++)
                {
                    for (int y = 0; y < h; y++)
                    {
                        if (buf[y * stride + x * 4 + 3] > 72) { gTop[x] = y; break; }   // 存的是位图内坐标，用时再加回来
                    }
                }
                // 位图里是按屏幕坐标画的（已经减掉 tr.X / tr.Y），所以存下来的 y 就是屏幕绝对 y
            }
        }
        catch { gTop = null; gTopN = 0; }
    }

    // 这一列（含左右各 2 列）墨顶在哪；空档列返回 -1，雨就从缝隙里穿过去
    float GlyphTopAt(float x)
    {
        if (gTop == null || gTopN <= 0) return -1f;
        int i = (int)Math.Round(x - gTopX0);
        float best = -1f;
        for (int k = -2; k <= 2; k++)
        {
            int j = i + k;
            if (j < 0 || j >= gTopN) continue;
            float v = gTop[j];
            if (v < 0f) continue;
            if (best < 0f || v < best) best = v;
        }
        return best < 0f ? -1f : best + gTopY0;
    }

    // 自检用：导出每列墨顶，确认「雨贴字形」这张表真的跟着笔画走
    public string __GlyphDump()
    {
        var sb = new StringBuilder();
        sb.Append("text=").Append(clockText).Append(" 列数=").Append(gTopN)
          .Append(" x0=").Append(gTopX0.ToString("0.0"))
          .Append(" textRect=").Append(textRect.X.ToString("0.0")).Append(",")
          .Append(textRect.Y.ToString("0.0")).Append(" ")
          .Append(textRect.Width.ToString("0.0")).Append("x").Append(textRect.Height.ToString("0.0"))
          .AppendLine();
        if (gTop == null) { sb.AppendLine("没有表"); return sb.ToString(); }
        // 每 4 列取一个点，打印 (x, 墨顶)
        for (int i = 0; i < gTopN; i += 4)
            sb.Append('[').Append((int)(gTopX0 + i)).Append(':').Append(gTop[i] < 0 ? "-" : ((int)(gTop[i] + gTopY0)).ToString()).Append(']');
        return sb.ToString();
    }

    // 自检用：沿着字形轮廓种一圈水花，再截一张图看它们是不是真的骑在笔画上
    public string __SplashDemo(string png)
    {
        using (var b0 = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
            DrawToBitmap(b0, new Rectangle(0, 0, Width, Height));   // 先走一帧，把墨顶表建出来
        if (gTop == null || gTopN <= 0) return "没有墨顶表";
        splashes.Clear();
        var sb = new StringBuilder();
        int step = Math.Max(1, gTopN / 16);
        for (int i = 2; i < gTopN - 2; i += step)
        {
            int j = i, guard = 0;
            while (j < gTopN - 2 && gTop[j] < 0f && guard++ < 30) j++;   // 空档就顺到最近的笔画上
            if (j >= gTopN - 2 || gTop[j] < 0f) continue;
            float x = gTopX0 + j, y = gTop[j] + gTopY0;
            AddSplash(x, y, (float)simT - 0.14f);
            sb.Append('(').Append((int)x).Append(',').Append((int)y).Append(')');
        }
        string r = "text=" + clockText + " 墨顶列=" + gTopN + " 种水花=" + splashes.Count + " " + sb;
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        }
        return r;
    }

    // 自检用：手动推进十几秒雪，再截一张，确认「积雪」真的堆起来了
    public string __SnowDemo(string png, float secs)
    {
        using (var b0 = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
            DrawToBitmap(b0, new Rectangle(0, 0, Width, Height));   // 先走一帧，建立墨顶表
        int steps = (int)(secs / 0.033f);
        for (int i = 0; i < steps; i++) StepSnow(1f + i * 0.033f, Width, Height);
        float packMax = 0f, capMax = 0f;
        if (sPack != null) foreach (var v in sPack) if (v > packMax) packMax = v;
        capMax = sCapLvl;
        // 剖面自检：真正画出来的雪面（整体高度 + 固定起伏）左右两半差多少、列间起伏多大
        float pL = 0f, pR = 0f, pMx = 0f, pMn = 9999f;
        int pn = (int)Width + 2;
        if (pn > 40)
        {
            int nl = 0, nr = 0;
            for (int i = 0; i < pn; i++)
            {
                float v = sBase + ((sNoise != null && i < sNoise.Length) ? sNoise[i] * 3.4f : 0f);
                if (i < pn / 3) { pL += v; nl++; }
                else if (i >= pn * 2 / 3) { pR += v; nr++; }
                if (v > pMx) pMx = v;
                if (v < pMn) pMn = v;
            }
            pL /= Math.Max(1, nl); pR /= Math.Max(1, nr);
        }
        // 自检：字顶雪脊用了哪些高度（查有没有被算到窗口顶的假雪脊）
        float capMin = 9999f, capMaxY = -9999f;
        for (int b2 = 0; b2 < CapBuckets; b2++)
        {
            float tv = CapTopOf(b2);
            if (tv < 0f) continue;
            if (tv < capMin) capMin = tv;
            if (tv > capMaxY) capMaxY = tv;
        }
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        }
        // 同一个进程里再往前推 0.6 秒存一张对照图：两张一减，就能看出雪堆自己动没动
        for (int i = 0; i < 18; i++) StepSnow(1f + (steps + i) * 0.033f, Width, Height);
        using (var bmp2 = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp2, new Rectangle(0, 0, Width, Height));
            bmp2.Save(png + ".b.png", System.Drawing.Imaging.ImageFormat.Png);
        }
        return "推进=" + steps + " 步(" + secs.ToString("0.0") + "s) 雪面=" + sBase.ToString("0.0")
             + "px 鼓包=" + packMax.ToString("0.00") + " 字顶最厚=" + capMax.ToString("0.00")
             + "px 字顶y范围=" + capMin.ToString("0") + "~" + capMaxY.ToString("0")
             + "px 遮字=" + snowCover.ToString("0.00") + " 雪片=" + (flakes == null ? 0 : flakes.Count)
             + " 左=" + pL.ToString("0.00") + " 右=" + pR.ToString("0.00")
             + " 斜=" + (pL - pR).ToString("0.00") + " 起伏=" + (pMx - pMn).ToString("0.00")
             + " 文字=" + clockText;
    }

    // 自检用：量一下每种动态每帧要画多久，卡不卡心里有数
    public string __Perf()
    {
        var sb = new StringBuilder();
        string keep = Cfg.Motion;
        using (var bmp = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
        {
            foreach (string k in new string[] { "none", "fog", "rain", "sun", "snow", "fog+rain+snow" })
            {
                Cfg.MotionSet(k);
                for (int w = 0; w < 6; w++)
                    using (var g = Graphics.FromImage(bmp)) DrawScene(g, false);
                int n = 24;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < n; i++)
                    using (var g = Graphics.FromImage(bmp)) DrawScene(g, false);
                sw.Stop();
                sb.Append(k).Append("=").Append((sw.Elapsed.TotalMilliseconds / n).ToString("0.0")).Append("ms  ");
            }
        }
        Cfg.Motion = keep;
        // 再拆开量：雾的「缓存重建」和「每帧贴上去」各占多少
        using (var bmp = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
        {
            using (var g = Graphics.FromImage(bmp)) DrawFog(g, Width, Height, 3.0, Cfg.C(Cfg.TimeColor));
            int n2 = 20;
            var sw2 = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < n2; i++)
                using (var g = Graphics.FromImage(bmp)) DrawFog(g, Width, Height, 3.0 + i * 0.2, Cfg.C(Cfg.TimeColor));
            sw2.Stop();
            sb.Append("雾-贴图=").Append((sw2.Elapsed.TotalMilliseconds / n2).ToString("0.00")).Append("ms  ");

            n2 = 12;
            sw2 = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < n2; i++)
                using (var g = Graphics.FromImage(bmp)) DrawFogRaw(g, Width, Height, 3.0 + i * 0.2, Cfg.C(Cfg.TimeColor));
            sw2.Stop();
            sb.Append("雾-重建=").Append((sw2.Elapsed.TotalMilliseconds / n2).ToString("0.0")).Append("ms");
        }
        return sb.ToString();
    }

    public string __SnowMelt()
    {
        using (var b0 = new Bitmap(Math.Max(1, Width), Math.Max(1, Height)))
            DrawToBitmap(b0, new Rectangle(0, 0, Width, Height));
        // 一路下到铺满（最多算 20 分钟的量）
        float t = 1f;
        for (int i = 0; i < 40000 && !sFull; i++) { t += 0.033f; StepSnow(t, Width, Height); }
        var sb = new StringBuilder();
        sb.Append("堆到 ").Append(sBase.ToString("0.0")).Append("px（窗口高 ").Append(Height).Append("）");
        string keep = Cfg.Motion;
        Cfg.Motion = "fog";            // 相当于在设置页把「雪」关掉
        int T = Math.Max(5, Cfg.MeltSec);
        sb.Append(" 化雪设定=").Append(T).Append("s");
        int gone = -1;
        for (int sec = 1; sec <= T + 8; sec++)
        {
            for (int k = 0; k < 30; k++) { t += 0.033f; StepSnow(t, Width, Height); }
            if (gone < 0 && !SnowLeft()) gone = sec;
            if (T <= 40 || sec <= 6 || sec % 15 == 0) sb.Append(" | ").Append(sec).Append("s:").Append(sBase.ToString("0.0"));
        }
        sb.Append(" | 化净=").Append(gone).Append("s");
        sb.Append(" | 还有雪=").Append(SnowLeft());
        Cfg.Motion = keep;
        return sb.ToString();
    }

    Font TimeFont()
    {
        // 字形跟着设置走：常规 / 斜体 / 粗体 / 粗斜体
        FontStyle st = Cfg.FontStyleOf(Cfg.FontStyleName);
        try
        {
            var f = new Font(Cfg.FontFamily, Cfg.FontSize, st, GraphicsUnit.Pixel);
            if (f.Name != Cfg.FontFamily)
            {
                f.Dispose();
                return new Font("Segoe UI", Cfg.FontSize, st, GraphicsUnit.Pixel);
            }
            return f;
        }
        catch
        {
            try { return new Font(Cfg.FontFamily, Cfg.FontSize, FontStyle.Regular, GraphicsUnit.Pixel); }
            catch { return new Font("Segoe UI", Cfg.FontSize, st, GraphicsUnit.Pixel); }
        }
    }

    public void ApplySize()
    {
        using (var g = CreateGraphics())
        using (var f = TimeFont())
        {
            SizeF s = g.MeasureString(clockText, f, new PointF(0, 0), StringFormat.GenericTypographic);
            int periodW = Cfg.Mode == "12" ? 34 : 0;
            int w = (int)Math.Ceiling(s.Width) + periodW + 74;
            if (w < 236) w = 236;
            int h = Cfg.ShowDate ? (int)Math.Ceiling(s.Height) + 54 : (int)Math.Ceiling(s.Height) + 34;
            ClientSize = new Size(w, h);
        }
        UpdateRegion();
    }

    public void RefreshLayout()
    {
        TopMost = Cfg.TopMost;
        ApplySize();
        EnsureMotionTimer();
        Invalidate();
    }

    // 换主题时：背景（可带第二色）/ 时间字 / 日期字一起渐变过渡
    public void ApplyTheme(string bg, string tc, string dc)
    {
        ApplyTheme(bg, "", tc, dc);
    }

    public void ApplyTheme(string bg, string bg2, string tc, string dc)
    {
        ApplyTheme(bg, bg2, tc, dc, false);
    }

    // 换主题时：背景（可带第二色）/ 时间字 / 日期字一起渐变过渡
    public string __PendingBg { get { return colorPendingBg; } }
    public string __PendingTc { get { return colorPendingTc; } }
    public string __PendingDc { get { return colorPendingDc; } }

    public void ApplyTheme(string bg, string bg2, string tc, string dc, bool metal)
    {
        metalPending = metal;
        colorPendingBg = bg;
        colorPendingBg2 = bg2;
        colorPendingTc = tc;
        colorPendingDc = dc;
        colorFromBg = Cfg.C(Cfg.Bg);
        colorFromBg2 = string.IsNullOrEmpty(Cfg.Bg2) ? Cfg.C(Cfg.Bg) : Cfg.C(Cfg.Bg2);
        colorFromTc = Cfg.C(Cfg.TimeColor);
        colorFromDc = Cfg.C(Cfg.DateColor);
        colorToBg = Cfg.C(bg);
        colorToBg2 = string.IsNullOrEmpty(bg2) ? Cfg.C(bg) : Cfg.C(bg2);
        colorToTc = Cfg.C(tc);
        colorToDc = Cfg.C(dc);
        colorAnimStart = DateTime.Now;
        colorFrames = 0;
        colorAnimating = true;
        colorGen++;
        int myGen = colorGen;
        timeBeginPeriod(1);          // 1ms 精度，45 fps 才不会被系统定时器拉长
        // 独立动画线程按时间推进：WM_TIMER 精度不够（22ms 会被拉成 31ms），改用线程 + 1ms 睡眠
        var th = new System.Threading.Thread(delegate() { ColorLoop(myGen); });
        th.IsBackground = true;
        th.Start();
        Invalidate();
    }

    void ColorLoop(int gen)
    {
        double frameMs = 1000.0 / ColorFps;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        double next = 0;
        while (colorGen == gen)
        {
            double el = sw.Elapsed.TotalMilliseconds;
            if (el >= next)
            {
                next += frameMs;
                float t = (float)Math.Min(1.0, el / ColorDur);
                float e = t * t * (3f - 2f * t);                   // 缓入缓出：两头柔，中段快
                Cfg.Bg = Cfg.Hex(Mix(colorFromBg, colorToBg, e));
                Cfg.Bg2 = Cfg.Hex(Mix(colorFromBg2, colorToBg2, e));
                Cfg.TimeColor = Cfg.Hex(Mix(colorFromTc, colorToTc, e));
                Cfg.DateColor = Cfg.Hex(Mix(colorFromDc, colorToDc, e));
                colorFrames++;
                try { BeginInvoke((MethodInvoker)delegate { Invalidate(); }); } catch { }
                if (t >= 1f) break;
            }
            System.Threading.Thread.Sleep(1);
        }
        if (colorGen != gen) return;
        try { BeginInvoke((MethodInvoker)delegate { if (colorGen == gen) FinishColor(); }); } catch { }
    }

    void FinishColor()
    {
        timeEndPeriod(1);
        colorAnimating = false;
        Cfg.Bg = colorPendingBg;
        Cfg.Bg2 = colorPendingBg2;
        Cfg.TimeColor = colorPendingTc;
        Cfg.DateColor = colorPendingDc;
        Cfg.Metal = metalPending;
        Cfg.Save();
        Invalidate();
    }

    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

    static Color Mix(Color a, Color b, float t)
    {
        if (t <= 0f) return a;
        if (t >= 1f) return b;
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    // 离屏自检：按指定四色渲染一帧（用于检查渐变底）
    public void __ClockShot(string path, string bg, string bg2, string tc, string dc, bool metal)
    {
        Cfg.Bg = bg; Cfg.Bg2 = bg2; Cfg.TimeColor = tc; Cfg.DateColor = dc; Cfg.Metal = metal;
        Refresh2();
        Invalidate();
        Application.DoEvents();
        System.Threading.Thread.Sleep(80);
        Application.DoEvents();
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    // 离屏自检：透明底的一帧（输出带 alpha 的 PNG，能直接看桌面透出来的效果）
    public void __ClearShot(string path, string kind)
    {
        Cfg.MotionSet(kind);
        Cfg.ClearBg = true;
        motionStart = DateTime.Now.AddSeconds(-shotSecs);
        splashes.Clear();
        Refresh2();
        using (var bmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                DrawScene(g, true);
            }
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        Cfg.ClearBg = false;
        Cfg.Motion = "none";
    }

    // 离屏自检：抓动态背景某一时刻的一帧
    public void __MotionShot(string path, string kind, int idx, double secs)
    {
        string[] c4 = idx < 0 ? null : ThemeLibForm.ThemeAt(idx);
        if (c4 != null)
        {
            Cfg.Bg = c4[0]; Cfg.Bg2 = c4[1]; Cfg.TimeColor = c4[2]; Cfg.DateColor = c4[3];
            Cfg.Metal = (idx / 12) == 15;
        }
        Cfg.MotionSet(kind);
        Cfg.ClearBg = kind.IndexOf("clear") >= 0;
        motionStart = DateTime.Now.AddSeconds(-secs);
        Refresh2();
        Invalidate();
        Application.DoEvents();
        System.Threading.Thread.Sleep(60);
        Application.DoEvents();
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        Cfg.Motion = "none";
    }

    // 离屏自检：抓渐变中途的一帧，确认是中间的过渡色
    public void __AnimShot(string path)
    {
        ApplyTheme("#0E1418", "#6EF7A0", "#6E8A7C");
        int wait = (int)(ColorDur * 0.45f);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < wait) { Application.DoEvents(); System.Threading.Thread.Sleep(2); }
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        while (colorAnimating && sw.ElapsedMilliseconds < 16000) { Application.DoEvents(); System.Threading.Thread.Sleep(2); }
    }

    // 离屏自检：统计帧数与实际帧率
    public string __AnimProbe()
    {
        ApplyTheme("#0E1418", "#6EF7A0", "#6E8A7C");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var seen = new System.Collections.Generic.List<string>();
        string last = "";
        while (colorAnimating && sw.ElapsedMilliseconds < 16000)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(2);
            string now = Cfg.Bg + "/" + Cfg.TimeColor + "/" + Cfg.DateColor;
            if (now != last) { seen.Add(now); last = now; }
        }
        sw.Stop();
        var sb = new System.Text.StringBuilder();
        sb.Append("paintAvg=").Append(Math.Round(PaintMs / Math.Max(1, PaintCount), 1)).Append("ms ");
        sb.Append("frames=").Append(colorFrames)
          .Append(" ms=").Append(sw.ElapsedMilliseconds)
          .Append(" fps=").Append(Math.Round(colorFrames * 1000.0 / Math.Max(1.0, (double)sw.ElapsedMilliseconds), 1))
          .Append(" steps=").Append(seen.Count)
          .Append(" | final=").Append(Cfg.Bg).Append(" ").Append(Cfg.TimeColor).Append(" ").Append(Cfg.DateColor)
          .Append(" | saved=").Append(Cfg.Bg == "#0E1418" ? "yes" : "no");
        return sb.ToString();
    }

    void UpdateRegion()
    {
        if (Cfg.ClearBg)
        {
            // 透明模式整窗都是窗口，靠 alpha 决定哪里看得见（鼠标不穿透）
            Region old0 = Region;
            Region = null;
            if (old0 != null) old0.Dispose();
            return;
        }
        using (var p = Round(new Rectangle(0, 0, Width, Height), 16))
        {
            Region old = Region;
            Region = new Region(p);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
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

    public static double shotSecs = 12;
    public static double PaintMs;
    public static int PaintCount;

    protected override void OnPaint(PaintEventArgs e)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try { PaintCore(e); }
        finally { PaintMs += sw.Elapsed.TotalMilliseconds; PaintCount++; }
    }

    void PaintCore(PaintEventArgs e)
    {
        // 透明模式：先画到 ARGB 位图，再整窗推给 DWM —— 这样才是真透明
        if (Cfg.ClearBg)
        {
            using (var bmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                using (var bg = Graphics.FromImage(bmp))
                {
                    bg.Clear(Color.Transparent);
                    DrawScene(bg, true);
                }
                PushLayered(bmp);
                e.Graphics.DrawImageUnscaled(bmp, 0, 0);   // 供离屏截图用
            }
            return;
        }
        DrawScene(e.Graphics, false);
    }

    // 透明模式下普通 GDI 重绘是画不出来的（layered 窗口由 DWM 合成），
    // 所以这里把 Invalidate 改成「直接渲染一帧再推给系统」
    public new void Invalidate()
    {
        if (Cfg.ClearBg && IsHandleCreated) { RenderClearLayered(); return; }
        base.Invalidate();
    }

    public new void Invalidate(bool invalidateChildren)
    {
        if (Cfg.ClearBg && IsHandleCreated) { RenderClearLayered(); return; }
        base.Invalidate(invalidateChildren);
    }

    void RenderClearLayered()
    {
        int w = Width, h = Height;
        if (w <= 0 || h <= 0) return;
        using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                DrawScene(g, true);
            }
            PushLayered(bmp);
        }
    }

    // 把带 alpha 的整窗位图推给系统（layered window）
    // 注意：Bitmap.GetHbitmap 会把 alpha 丢掉，所以必须自己建 32 位 DIB，逐个字节拷贝
    void PushLayered(Bitmap bmp)
    {
        if (!IsHandleCreated || bmp == null) return;
        int w = bmp.Width, h = bmp.Height;
        IntPtr hdcScreen = GetDC(IntPtr.Zero);
        var bi = new BmpInfo
        {
            size = 40, width = w, height = -h, planes = 1, bitCount = 32, compression = 0
        };
        IntPtr bits;
        IntPtr memBmp = CreateDIBSection(hdcScreen, ref bi, 0, out bits, IntPtr.Zero, 0);
        if (memBmp == IntPtr.Zero) { ReleaseDC(IntPtr.Zero, hdcScreen); return; }

        var data = bmp.LockBits(new Rectangle(0, 0, w, h),
            System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        for (int y = 0; y < h; y++)
            CopyMem((IntPtr)((long)bits + (long)y * w * 4),
                    (IntPtr)((long)data.Scan0 + (long)y * data.Stride), w * 4);
        bmp.UnlockBits(data);

        IntPtr memDC = CreateCompatibleDC(hdcScreen);
        IntPtr old = SelectObject(memDC, memBmp);
        var dst = new LPoint { x = Left, y = Top };
        var size = new LSize { cx = w, cy = h };
        var src = new LPoint { x = 0, y = 0 };
        var bf = new BFunc { op = 0, flags = 0, alpha = 255, fmt = 1 };   // AC_SRC_OVER / AC_SRC_ALPHA
        UpdateLayeredWindow(Handle, hdcScreen, ref dst, ref size, memDC, ref src, 0, ref bf, 2);
        SelectObject(memDC, old);
        DeleteObject(memBmp);
        DeleteDC(memDC);
        ReleaseDC(IntPtr.Zero, hdcScreen);
    }

    // 透明底时不画底色，但数字、按钮和雾/雨/阳光照旧
    void DrawScene(Graphics g, bool clear)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = clear ? TextRenderingHint.AntiAlias : TextRenderingHint.ClearTypeGridFit;

        Color bg = Cfg.C(Cfg.Bg);
        BackColor = bg;

        // 先量出数字的位置：雨要用它来判断“砸在字上”
        using (var mf = TimeFont())
        using (var mfmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            mfmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            SizeF ms = g.MeasureString(clockText, mf, new PointF(0, 0), mfmt);
            float mx = (Width - ms.Width) / 2f;
            float mtop = (Cfg.ShowDate || ringing) ? 26f : (Height - ms.Height) / 2f + 4;
            textRect = new RectangleF(mx, mtop, ms.Width, ms.Height);
            inkTop = mtop + InkGap(mf);
            MeasureGlyphs(g, mf, clockText, mx);
            BuildGlyphTop(g, mf, clockText, textRect);
        }
        using (var path = Round(new Rectangle(0, 0, Width - 1, Height - 1), 16))
        {
            if (clear)
            {
                // 透明底：什么都不填，直接留给桌面
            }
            else if (Cfg.Metal)
            {
                FillMetalBg(g, path, bg, Cfg.C(Cfg.TimeColor));
            }
            else if (string.IsNullOrEmpty(Cfg.Bg2))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, path);
            }
            else
            {
                // 双色底：左上到右下的柔和斜向渐变
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                          bg, Cfg.C(Cfg.Bg2), 55f))
                    g.FillPath(b, path);
            }
            if (Cfg.Motion != "none") DrawMotion(g, path);
            if (!clear)
                using (var pen = new Pen(Color.FromArgb(46, 255, 255, 255)))
                    g.DrawPath(pen, path);
        }

        // 顶部按钮（小窗自动缩小）
        int bh = Width < 280 ? 17 : 18;
        int bMode = Width < 280 ? 30 : 34;
        int bSet = Width < 280 ? 21 : 23;
        int bClose = 16;
        int gap = 4;
        rClose = new Rectangle(Width - 6 - bClose, 6, bClose, bh);
        rAlarm = new Rectangle(rClose.X - gap - bSet, 6, bSet, bh);
        rSet = new Rectangle(rAlarm.X - gap - bSet, 6, bSet, bh);
        rMode = new Rectangle(rSet.X - gap - bMode, 6, bMode, bh);
        DrawPill(g, rMode, Cfg.Mode + "H", hover == 1, 1);
        DrawPill(g, rSet, null, hover == 2, 2);
        DrawGear(g, rSet, hover == 2, glowIdx == 2 ? glow : 0f);
        DrawPill(g, rAlarm, null, hover == 4, 4);
        DrawBell(g, rAlarm, hover == 4, glowIdx == 4 ? glow : 0f, Cfg.AlarmOn);
        DrawPill(g, rClose, "✕", hover == 3, 3);

        // 时间
        using (var f = TimeFont())
        using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            SizeF ts = g.MeasureString(clockText, f, new PointF(0, 0), fmt);
            float x = (Width - ts.Width) / 2f;
            float top = (Cfg.ShowDate || ringing) ? 26f : (Height - ts.Height) / 2f + 4;
            Color tc = Cfg.C(Cfg.TimeColor);   // 透明底也用你自己设的颜色，只是外面裹一层反差描边
            if (Cfg.BowOn()) tc = Cfg.BowHue(0.13f, 0.55f, 0.70f);   // 彩虹下描边/水花按亮色取，才衬得住彩色字面
            // 雪埋到数字上：露在雪上的部分保持原色，埋进去的那截改成深色，切成两段才自然
            textRect = new RectangleF(x, top, ts.Width, ts.Height);   // 雨落到这里会溅开
            inkTop = top + InkGap(f);                                  // 数字真正的上沿
            MeasureGlyphs(g, f, clockText, x);
            BuildGlyphTop(g, f, clockText, textRect);   // 雨贴字形落，靠这张每列墨顶表

            // 透明底：描边颜色跟字色反着来——亮字配深边、深字配亮边，换什么壁纸都看得清
            if (clear)
            {
                bool light = Lum(tc) > 0.5f;
                Color halo = light ? Color.FromArgb(66, 0, 0, 0) : Color.FromArgb(58, 255, 255, 255);
                using (var p = new GraphicsPath())
                {
                    var rr = RectangleF.Inflate(textRect, 18f, 11f);
                    p.AddEllipse(rr);
                    using (var br = new PathGradientBrush(p))
                    {
                        br.CenterColor = halo;
                        br.SurroundColors = new Color[] { Color.FromArgb(0, halo) };
                        g.FillPath(br, p);
                    }
                }
                // 先用字色自己铺一层很淡的光晕，字心看着是实的，不至于只剩一圈黑边
                using (var gy = new SolidBrush(Color.FromArgb(72, tc)))
                {
                    for (int k = 0; k < 12; k++)
                    {
                        double oa = Math.PI * 2 * k / 12;
                        g.DrawString(clockText, f, gy,
                            x + (float)Math.Cos(oa) * 2.4f, top + (float)Math.Sin(oa) * 2.4f, fmt);
                    }
                }
                using (var sb = new SolidBrush(light ? Color.FromArgb(74, 0, 0, 0) : Color.FromArgb(64, 255, 255, 255)))
                {
                    for (int k = 0; k < 8; k++)
                    {
                        double oa = Math.PI * 2 * k / 8;
                        g.DrawString(clockText, f, sb,
                            x + (float)Math.Cos(oa) * 1.0f, top + (float)Math.Sin(oa) * 1.0f, fmt);
                    }
                }
                using (var sb2 = new SolidBrush(light ? Color.FromArgb(28, 0, 0, 0) : Color.FromArgb(24, 255, 255, 255)))
                {
                    for (int k = 0; k < 8; k++)
                    {
                        double oa = Math.PI * 2 * k / 8 + 0.39;
                        g.DrawString(clockText, f, sb2,
                            x + (float)Math.Cos(oa) * 1.9f, top + (float)Math.Sin(oa) * 1.9f, fmt);
                    }
                }
            }

            using (Brush brush = (clear && !Cfg.BowOn()) ? new SolidBrush(tc) : TextBrush(tc, x, top, ts, 1f))
                g.DrawString(clockText, f, brush, x, top, fmt);

            // 埋在雪里的那截：按雪面的真实轮廓裁剪，只有陷进雪里的笔画换成深色，贴着起伏走
            if (snowSurf != null && snowCover > 0.01f)
            {
                GraphicsState gs0 = g.Save();
                g.SetClip(snowSurf, CombineMode.Intersect);
                using (var pen0 = new SolidBrush(Color.FromArgb(238, 18, 28, 38)))
                    g.DrawString(clockText, f, pen0, x, top, fmt);
                g.Restore(gs0);
            }

            if (Cfg.ShowDate || ringing)
            {
                string caption = ringing ? ("闹钟 " + Cfg.AlarmTime + " · 单击停止")
                                   : (snoozeUntil != DateTime.MinValue
                                        ? ("闹钟 " + snoozeUntil.ToString("HH:mm") + " 再响 · 单击取消")
                                        : dateText);
                bool bright = !ringing || (DateTime.Now.Millisecond / 500) % 2 == 0;
                Color dc = ringing ? (bright ? tc : Color.FromArgb(110, tc))
                                   : (Cfg.BowOn() ? BowDateInk() : Cfg.C(Cfg.DateColor));
                using (var df = new Font("Microsoft YaHei UI", Math.Max(9f, Cfg.FontSize * 0.19f),
                                         FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    SizeF ds = g.MeasureString(caption, df, new PointF(0, 0), fmt);
                    float dx = (Width - ds.Width) / 2f;
                    float dy = top + ts.Height - 2;
                    if (clear)
                    {
                        bool dlight = Lum(dc) > 0.5f;
                        using (var sb = new SolidBrush(dlight ? Color.FromArgb(84, 0, 0, 0) : Color.FromArgb(74, 255, 255, 255)))
                        {
                            for (int k = 0; k < 8; k++)
                            {
                                double oa = Math.PI * 2 * k / 8;
                                g.DrawString(caption, df, sb,
                                    dx + (float)Math.Cos(oa) * 0.9f, dy + (float)Math.Sin(oa) * 0.9f, fmt);
                            }
                        }
                        using (var db = new SolidBrush(dc))
                            g.DrawString(caption, df, db, dx, dy, fmt);
                    }
                    else
                    {
                        using (Brush db = TextBrush(dc, dx, dy, ds, 0.55f))
                            g.DrawString(caption, df, db, dx, dy, fmt);
                    }
                    // 陷进雪里的那部分日期也换成深色，跟时间一个规则
                    if (snowSurf != null && snowCover > 0.01f)
                    {
                        GraphicsState gd = g.Save();
                        g.SetClip(snowSurf, CombineMode.Intersect);
                        using (var db2 = new SolidBrush(Color.FromArgb(235, 26, 38, 50)))
                            g.DrawString(caption, df, db2, dx, dy, fmt);
                        g.Restore(gd);
                    }
                }
            }

            // 水花画在字之上，才像雨点砸在数字上弹开
            if (Cfg.MotionOn("rain"))
            {
                double mt = (DateTime.Now - motionStart).TotalSeconds;
                if (clear) DrawSplashes(g, mt, tc);
                else
                {
                    using (var sp = Round(new Rectangle(0, 0, Width - 1, Height - 1), 16))
                    {
                        GraphicsState sst = g.Save();
                        g.SetClip(sp, CombineMode.Intersect);
                        DrawSplashes(g, mt, tc);
                        g.Restore(sst);
                    }
                }
            }
        }
    }

    // 金属质感：三种工艺 —— 拉丝 / 镜面 / 哑光（小窗与主题库卡片共用同一套绘制）
    void FillMetalBg(Graphics g, GraphicsPath path, Color bg, Color tc)
    {
        MetalPaint.Fill(g, path, new Rectangle(0, 0, Width, Height), MetalPaint.Plate(bg, tc), Cfg.MetalStyle);
    }

    // 金属字：竖向渐变（顶部亮 → 中部本色 → 底部压暗），像抛光过的金属反光
    // 彩虹日期：从同一条色环上取一点，比字面慢半拍，看着像被字面的颜色带着走
    Color BowDateInk()
    {
        double cycle; float sat, lit;
        Cfg.BowArgs(out cycle, out sat, out lit);
        double t = (DateTime.Now - motionStart).TotalSeconds;
        float ph = (float)(((t / cycle) + 0.45) % 1.0);
        return Cfg.BowHue(ph, sat * 0.78f, Math.Min(0.82f, lit + 0.12f));
    }
    Brush TextBrush(Color tc, float x, float y, SizeF ts, float amp)
    {
        // 彩虹：字面横着一道完整色环，色相自己往前滚，所以每隔几秒颜色就换一遍
        if (Cfg.BowOn())
        {
            double cycle; float sat, lit;
            Cfg.BowArgs(out cycle, out sat, out lit);
            double t = (DateTime.Now - motionStart).TotalSeconds;
            float ph = (float)((t / cycle) % 1.0);
            const int N = 8;
            var cols = new Color[N + 1];
            var pos = new float[N + 1];
            for (int i = 0; i <= N; i++)
            {
                cols[i] = Cfg.BowHue(ph + i / (float)N, sat, lit);
                pos[i] = i / (float)N;
            }
            var rr = new Rectangle((int)x - 3, (int)y - 3,
                                   Math.Max(8, (int)ts.Width) + 6, Math.Max(8, (int)ts.Height) + 6);
            var gb = new LinearGradientBrush(rr, cols[0], cols[N], 0f);
            gb.InterpolationColors = Cfg.Blend(cols, pos);
            return gb;
        }
        if (!Cfg.Metal) return new SolidBrush(tc);
        var r = new Rectangle((int)x - 2, (int)y - 2,
                              Math.Max(4, (int)ts.Width) + 4, Math.Max(4, (int)ts.Height) + 4);
        float hiTop = 0.85f, hiMid = 0.40f, loMid = -0.20f, loBot = -0.55f;
        if (Cfg.MetalStyle == "mirror") { hiTop = 0.98f; hiMid = 0.55f; loMid = -0.30f; loBot = -0.62f; }
        else if (Cfg.MetalStyle == "matte") { hiTop = 0.42f; hiMid = 0.18f; loMid = -0.10f; loBot = -0.28f; }
        hiTop *= amp; hiMid *= amp; loMid *= amp; loBot *= amp;
        var lb = new LinearGradientBrush(r, Cfg.Shade(tc, hiTop), Cfg.Shade(tc, loBot), 90f);
        lb.InterpolationColors = Cfg.Blend(
            new Color[] { Cfg.Shade(tc, hiTop), Cfg.Shade(tc, hiMid), tc,
                          Cfg.Shade(tc, loMid), Cfg.Shade(tc, loBot) },
            new float[] { 0f, 0.26f, 0.52f, 0.80f, 1f });
        return lb;
    }

    void DrawPill(Graphics g, Rectangle r, string text, bool hot, int idx)
    {
        bool down = pressed == idx && idx > 0;
        float lit = glowIdx == idx ? glow : 0f;
        if (lit > 1f) lit = 1f;
        Rectangle rr = r;
        using (var p = Round(rr, 5))
        {
            int a = 22 + (hot ? 24 : 0) + (int)(82 * lit);
            if (a > 150) a = 150;
            Color fill = snowInk > 0.55f ? Color.FromArgb(a, 18, 26, 34) : Color.FromArgb(a, 255, 255, 255);
            if (Cfg.ClearBg)
            {
                // 透明底时按钮下面是桌面，补一层深色打底，浅色壁纸上也看得见
                using (var b = new SolidBrush(Color.FromArgb(76, 0, 0, 0))) g.FillPath(b, p);
            }
            if (Cfg.Metal)
            {
                // 金属主题下按钮也走同一工艺：镜面更亮、哑光更平，高光从上往下
                int top = a + (Cfg.MetalStyle == "mirror" ? 46 : (Cfg.MetalStyle == "matte" ? 8 : 26));
                int bot = Math.Max(6, a - 12);
                if (top > 170) top = 170;
                using (var lb = new LinearGradientBrush(rr,
                          Color.FromArgb(top, 255, 255, 255), Color.FromArgb(bot, 255, 255, 255), 90f))
                    g.FillPath(lb, p);
            }
            else
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            }
            int pa = 46 + (hot ? 54 : 0) + (int)(70 * lit);
            if (pa > 170) pa = 170;
            using (var pen = new Pen(snowInk > 0.55f ? Color.FromArgb(pa, 18, 26, 34) : Color.FromArgb(pa, 255, 255, 255)))
                g.DrawPath(pen, p);
        }
        using (var f = new Font("Microsoft YaHei UI", r.Height >= 18 ? 8.6f : 7.8f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(lit > 0.5f ? Color.FromArgb(210, 16, 22, 27)
                                                 : (snowInk > 0.55f ? Color.FromArgb(hot ? 240 : 190, 18, 26, 34)
                                                                    : Color.FromArgb(hot ? 245 : 190, 235, 245, 250))))
        using (var fmt = new StringFormat())
        {
            fmt.Alignment = StringAlignment.Center;
            fmt.LineAlignment = StringAlignment.Center;
            // 小字号在深色底上用 ClearType 会出现彩边，这里改用灰度抗锯齿
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            if (text != null) g.DrawString(text, f, b, r, fmt);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }
    }

    static void DrawBell(Graphics g, Rectangle r, bool hot, float lit, bool on)
    {
        var c = new PointF(r.X + r.Width / 2f, r.Y + r.Height / 2f + 0.4f);
        Color col = lit > 0.5f ? Color.FromArgb(215, 16, 22, 27)
                               : (on ? Cfg.C(Cfg.TimeColor)
                                     : (snowInk > 0.55f ? Color.FromArgb(hot ? 245 : 195, 20, 28, 36)
                                                        : Color.FromArgb(hot ? 245 : 195, 235, 245, 250)));
        using (var pen = new Pen(col, 1.2f))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            // 钟身：上方收口，下沿张开
            using (var path = new GraphicsPath())
            {
                path.AddBezier(c.X - 3.6f, c.Y + 2.0f, c.X - 3.4f, c.Y - 2.6f, c.X - 1.6f, c.Y - 3.4f, c.X, c.Y - 3.4f);
                path.AddBezier(c.X, c.Y - 3.4f, c.X + 1.6f, c.Y - 3.4f, c.X + 3.4f, c.Y - 2.6f, c.X + 3.6f, c.Y + 2.0f);
                g.DrawPath(pen, path);
            }
            g.DrawLine(pen, c.X - 4.2f, c.Y + 2.0f, c.X + 4.2f, c.Y + 2.0f);
            // 铃舌
            g.DrawLine(pen, c.X, c.Y + 2.0f, c.X, c.Y + 3.0f);
            g.DrawLine(pen, c.X, c.Y - 3.4f, c.X, c.Y - 4.4f);
        }
    }

    static void DrawGear(Graphics g, Rectangle r, bool hot, float lit)
    {
        var c = new PointF(r.X + r.Width / 2f, r.Y + r.Height / 2f + 0.3f);
        float r0 = 3.1f, R = 4.5f;
        Color col = lit > 0.5f ? Color.FromArgb(215, 16, 22, 27)
                               : (snowInk > 0.55f ? Color.FromArgb(hot ? 245 : 195, 20, 28, 36)
                                                  : Color.FromArgb(hot ? 245 : 195, 235, 245, 250));
        using (var pen = new Pen(col, 1.25f))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawEllipse(pen, c.X - r0, c.Y - r0, r0 * 2, r0 * 2);
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI / 4 * i;
                var p1 = new PointF(c.X + (float)Math.Cos(a) * (r0 - 0.5f), c.Y + (float)Math.Sin(a) * (r0 - 0.5f));
                var p2 = new PointF(c.X + (float)Math.Cos(a) * R, c.Y + (float)Math.Sin(a) * R);
                g.DrawLine(pen, p1, p2);
            }
        }
    }

    int HitTest(Point p)
    {
        if (rMode.Contains(p)) return 1;
        if (rSet.Contains(p)) return 2;
        if (rClose.Contains(p)) return 3;
        if (rAlarm.Contains(p)) return 4;
        return 0;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitTest(e.Location);
        if (h != hover)
        {
            hover = h;
            Cursor = h == 0 ? Cursors.SizeAll : Cursors.Hand;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = 0;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int h = HitTest(e.Location);
        // 稍后提醒期间，任意单击小窗即取消（拖动窗口时也会一并取消）
        if (e.Button == MouseButtons.Left && snoozeUntil != DateTime.MinValue && h == 0)
        {
            snoozeUntil = DateTime.MinValue;
            Invalidate();
        }
        if (e.Button == MouseButtons.Left && h != 0)
        {
            pressed = h;
            glowIdx = h;
            glowOn = true;
            anim.Start();
            Invalidate();
            return;
        }
        if (e.Button == MouseButtons.Left && h == 0)
        {
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (pressed != 0)
        {
            // 抬起后高亮缓慢淡出，形成柔和的点击回弹
            glowOn = false;
            anim.Start();
            pressed = 0;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = HitTest(e.Location);
        if (ringing) { StopRing(); return; }
        if (snoozeUntil != DateTime.MinValue && h == 0) { snoozeUntil = DateTime.MinValue; Invalidate(); return; }
        if (h == 1) SetMode(Cfg.Mode == "24" ? "12" : "24");
        else if (h == 2) OpenSettings();
        else if (h == 3) Close();
        else if (h == 4) OpenAlarm();
    }

    public void OpenAlarm()
    {
        if (ringing) StopRing();
        using (var dlg = new AlarmForm(this))
        {
            dlg.ShowDialog(this);
        }
        ApplySize();
        Invalidate();
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        if (HitTest(PointToClient(Cursor.Position)) == 0)
            SetMode(Cfg.Mode == "24" ? "12" : "24");
    }

    public void OpenSettings()
    {
        using (var dlg = new GlassSettings(this))
        {
            dlg.ShowDialog(this);
        }
        RefreshLayout();
    }

    public void OpenThemes()
    {
        if (ringing) StopRing();
        using (var dlg = new ThemeLibForm(this))
        {
            dlg.ShowDialog(this);
        }
        RefreshLayout();
    }

    public void Snapshot(string file)
    {
        Refresh2();
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    // 截图自检用：静态呈现“按住/脉冲”状态
    public void SimulatePress(int idx)
    {
        glowIdx = idx;
        glow = 0.62f;
        glowOn = false;
        anim.Stop();
        pressed = 0;
    }

    // 截图自检用：直接呈现响铃态
    public void SimulateRing()
    {
        StartRing();
        ringStart = DateTime.Now;   // 保留 60 秒超时窗口
    }

    public RingAlert GetAlert()
    {
        return alert;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // 点 ✕ 只收进托盘，闹钟继续计时；真退出走托盘菜单
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            if (!trayHinted)
            {
                trayHinted = true;
                try
                {
                    tray.ShowBalloonTip(2600, "北京时间",
                        "已收入托盘，闹钟仍会照常响。右键托盘图标可退出。", ToolTipIcon.Info);
                }
                catch { }
            }
            return;
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
        base.OnFormClosed(e);
    }
}

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    static void RunAlarmProbe(ClockForm form, string log)
    {
        var sb = new StringBuilder();
        string backup = Cfg.Path + ".probe.bak";
        try { if (File.Exists(Cfg.Path)) File.Copy(Cfg.Path, backup, true); } catch { }
        try
        {
            var a = new AlarmForm(form);
            sb.AppendLine("A0 初始 " + a.__Dump());
            a.__ClickKey("d5"); sb.AppendLine("A1 点六 " + a.__Dump());
            a.__ClickKey("d6"); sb.AppendLine("A2 点日 " + a.__Dump());
            a.__ClickKey("d0"); sb.AppendLine("A3 点一 " + a.__Dump());
            a.__ClickKey("d1"); sb.AppendLine("A4 点二 " + a.__Dump());
            a.__ClickKey("ok");
            sb.AppendLine("A5 保存后内存 " + DumpCfg());
            sb.AppendLine("A6 文件 " + AlarmsLine());

            var b = new AlarmForm(form);
            b.__ClickKey("d1"); b.__ClickKey("d2"); b.__ClickKey("d3");
            b.__ClickKey("d4"); b.__ClickKey("d5"); b.__ClickKey("d6"); b.__ClickKey("d0");
            sb.AppendLine("B1 全部点一遍 " + b.__Dump());

            var c = new AlarmForm(form);
            c.__ClickKey("add"); sb.AppendLine("C1 加一条 " + c.__Dump());
            c.__ClickKey("en0"); sb.AppendLine("C2 关第1条 " + c.__Dump());
            c.__ClickKey("row1"); c.__ClickKey("uph"); c.__ClickKey("dnm");
            sb.AppendLine("C3 第2条+1时-1分 " + c.__Dump());
            c.__ClickKey("del0"); sb.AppendLine("C4 删第1条 " + c.__Dump());
            for (int i = 0; i < 6; i++) c.__ClickKey("add");
            sb.AppendLine("C5 连加到上限 " + c.__Dump());
            c.__ClickKey("cancel");

            var t1 = new Cfg.AlarmEntry(7, 0, true, 1);
            Cfg.Alarms.Clear();
            Cfg.Alarms.Add(new Cfg.AlarmEntry(6, 0, true, 1));
            var e1 = new AlarmForm(form);
            e1.__ClickKey("d0"); sb.AppendLine("E1 只剩周一再点一 " + e1.__Dump());
            e1.__ClickKey("d2"); sb.AppendLine("E2 再点三 " + e1.__Dump());
            e1.__ClickKey("cancel");

            var t2 = new Cfg.AlarmEntry(7, 0, true, 0x60);
            var t3 = new Cfg.AlarmEntry(7, 0, true, 127);
            var t4 = new Cfg.AlarmEntry(7, 0, true, 0);
            sb.AppendLine("D1 仅周一: 周一=" + t1.HitToday(DayOfWeek.Monday) + " 周二=" + t1.HitToday(DayOfWeek.Tuesday) + " 周日=" + t1.HitToday(DayOfWeek.Sunday));
            sb.AppendLine("D2 周末: 周六=" + t2.HitToday(DayOfWeek.Saturday) + " 周日=" + t2.HitToday(DayOfWeek.Sunday) + " 周五=" + t2.HitToday(DayOfWeek.Friday));
            sb.AppendLine("D3 每天: 周三=" + t3.HitToday(DayOfWeek.Wednesday) + " 周一=" + t3.HitToday(DayOfWeek.Monday));
            sb.AppendLine("D4 空掩码回落=" + t4.Days + " " + t4.DaysText);
            sb.AppendLine("F1 自动关窗 " + new AlarmForm(form).__IdleProbe());
        }
        catch (Exception ex) { sb.AppendLine("ERR " + ex); }
        try { if (File.Exists(backup)) File.Copy(backup, Cfg.Path, true); } catch { }
        try { File.WriteAllText(log, sb.ToString(), Encoding.UTF8); } catch { }
    }

    static string DumpCfg()
    {
        var sb = new StringBuilder();
        foreach (Cfg.AlarmEntry a in Cfg.Alarms)
            sb.Append(a.Time).Append(a.On ? "/on" : "/off").Append("/").Append(a.Days).Append("  ");
        return sb.ToString();
    }

    static string AlarmsLine()
    {
        try
        {
            foreach (string line in File.ReadAllLines(Cfg.Path, Encoding.UTF8))
                if (line.StartsWith("alarms=")) return line;
        }
        catch { }
        return "(无)";
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(IntPtr h, int cmd);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);

    static System.Threading.Mutex single;

    // 统一写日志：出错留证，不弹窗打扰
    static void Log(string msg)
    {
        try
        {
            string dir = System.IO.Path.GetDirectoryName(Cfg.Path);
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "error.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n", Encoding.UTF8);
        }
        catch { }
    }

    // 已有实例在后台：把它的窗口叫到前面，自己安静退出
    static void WakeExisting()
    {
        // 对方可能刚启动还没建好窗口，最多等 1.8 秒再放弃
        for (int i = 0; i < 12; i++)
        {
            IntPtr h = FindWindow(null, "北京时间");
            if (h != IntPtr.Zero)
            {
                ShowWindowAsync(h, 5);      // SW_SHOW：可能被收进托盘
                ShowWindowAsync(h, 9);      // SW_RESTORE：可能被最小化
                SetForegroundWindow(h);
                return;
            }
            System.Threading.Thread.Sleep(150);
        }
        Log("第二次启动没找到已有窗口，已安静退出（不重复开进程）");
    }

    [STAThread]
    static void Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }

        // 单实例锁：桌面图标怎么点都只有一个后台进程（自检命令不受限）
        bool fresh = false;
        try
        {
            single = new System.Threading.Mutex(true, "Local\\BeijingClock_SingleInstance", out fresh);
        }
        catch { fresh = true; }
        if (!fresh && args.Length == 0)
        {
            WakeExisting();
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
        {
            Log("界面异常：" + e.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
        {
            Log("未处理异常：" + e.ExceptionObject);
        };

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Cfg.Load();

        string shot = null, shotPanel = null, shotAlarm = null, shotPalette = null, shotAlert = null;
        bool openSettings = false;
        int pressDemo = 0;
        int paletteCat = -1;
        string paletteOff = null;
        string panelOff = null;
        string themeOff = null;
        int themeCat = -1; int themePage = 0; string fontsOff = null;
        bool ringDemo = false;
        bool ringTest = false;
        string probe = null;
        string animProbe = null;
        string animShot = null;
        string clockOff = null;
        int clockIdx = 156;
        string shineArg = null;
        string motionOff = null, motionKind = "fog", motionT = "2.0";
        string clearOff = null, clearKind = "rain";
        string splashDemo = null, snowDemo = null, snowMelt = null, perfOut = null;
        float snowSecs = 14f;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--shot" && i + 1 < args.Length) shot = args[i + 1];
            if (args[i] == "--panel-shot" && i + 1 < args.Length) shotPanel = args[i + 1];
            if (args[i] == "--alarm-shot" && i + 1 < args.Length) shotAlarm = args[i + 1];
            if (args[i] == "--palette-shot" && i + 1 < args.Length) shotPalette = args[i + 1];
            if (args[i] == "--alert-shot" && i + 1 < args.Length) shotAlert = args[i + 1];
            if (args[i] == "--open-settings") openSettings = true;
            if (args[i] == "--press-demo" && i + 1 < args.Length) pressDemo = int.Parse(args[i + 1]);
            if (args[i] == "--ring-demo") ringDemo = true;
            if (args[i] == "--ring-test") ringTest = true;
            if (args[i] == "--alarm-probe" && i + 1 < args.Length) probe = args[i + 1];
            if (args[i] == "--palette-cat" && i + 1 < args.Length) paletteCat = int.Parse(args[i + 1]);
            if (args[i] == "--palette-off" && i + 1 < args.Length) paletteOff = args[i + 1];
            if (args[i] == "--panel-off" && i + 1 < args.Length) panelOff = args[i + 1];
            if (args[i] == "--theme-off" && i + 1 < args.Length) themeOff = args[i + 1];
            if (args[i] == "--theme-cat" && i + 1 < args.Length) themeCat = int.Parse(args[i + 1]);
            if (args[i] == "--theme-page" && i + 1 < args.Length) themePage = int.Parse(args[i + 1]);
            if (args[i] == "--fonts-off" && i + 1 < args.Length) fontsOff = args[i + 1];
            if (args[i] == "--anim-probe" && i + 1 < args.Length) animProbe = args[i + 1];
            if (args[i] == "--anim-shot" && i + 1 < args.Length) animShot = args[i + 1];
            if (args[i] == "--clock-off" && i + 1 < args.Length) clockOff = args[i + 1];
            if (args[i] == "--theme-idx" && i + 1 < args.Length) clockIdx = int.Parse(args[i + 1]);
            if (args[i] == "--metal-shine" && i + 1 < args.Length) shineArg = args[i + 1];
            if (args[i] == "--motion-off" && i + 1 < args.Length) motionOff = args[i + 1];
            if (args[i] == "--motion-kind" && i + 1 < args.Length) motionKind = args[i + 1];
            if (args[i] == "--motion-t" && i + 1 < args.Length) motionT = args[i + 1];
            if (args[i] == "--clear-off" && i + 1 < args.Length) clearOff = args[i + 1];
            if (args[i] == "--splash-demo" && i + 1 < args.Length) splashDemo = args[i + 1];
            if (args[i] == "--snow-demo" && i + 1 < args.Length)
            {
                snowDemo = args[i + 1];
                if (i + 2 < args.Length) float.TryParse(args[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out snowSecs);
            }
            if (args[i] == "--snow-melt" && i + 1 < args.Length) snowMelt = args[i + 1];
            if (args[i] == "--perf" && i + 1 < args.Length) perfOut = args[i + 1];
            if (args[i] == "--clear-kind" && i + 1 < args.Length) clearKind = args[i + 1];
        }

        // 任何离屏截图/自检都不许改用户配置
        if (motionOff != null || clearOff != null || clockOff != null || themeOff != null || panelOff != null
            || paletteOff != null || animShot != null || animProbe != null)
            Cfg.Frozen = true;

        var form = new ClockForm();
        if (motionOff != null)
        {
            string om0 = Cfg.Motion;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            form.Show();
            Application.DoEvents();
            form.__MotionShot(motionOff, motionKind, clockIdx,
                double.Parse(motionT, System.Globalization.CultureInfo.InvariantCulture));
            Cfg.Motion = om0;
            Cfg.Save();
            form.Close();
            return;
        }
        if (snowDemo != null)
        {
            string om0 = Cfg.Motion;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            Cfg.Frozen = true;
            Cfg.MotionSet("snow");
            form.Show();
            Application.DoEvents();
            var wt3 = System.Diagnostics.Stopwatch.StartNew();
            while (wt3.ElapsedMilliseconds < 1200) { Application.DoEvents(); System.Threading.Thread.Sleep(30); }
            File.WriteAllText(snowDemo + ".txt", form.__SnowDemo(snowDemo, snowSecs > 0f ? snowSecs : 14f), Encoding.UTF8);
            Cfg.Motion = om0;
            Cfg.Save();            // 自检不许把「雪」写进用户配置
            form.Close();
            return;
        }
        if (snowMelt != null)
        {
            string om0 = Cfg.Motion;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            Cfg.Frozen = true;
            Cfg.MotionSet("snow");
            form.Show();
            Application.DoEvents();
            var wt4 = System.Diagnostics.Stopwatch.StartNew();
            while (wt4.ElapsedMilliseconds < 1200) { Application.DoEvents(); System.Threading.Thread.Sleep(30); }
            File.WriteAllText(snowMelt, form.__SnowMelt(), Encoding.UTF8);
            Cfg.Motion = om0;
            Cfg.Save();
            form.Close();
            return;
        }
        if (perfOut != null)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            Cfg.Frozen = true;
            form.Show();
            Application.DoEvents();
            var wt5 = System.Diagnostics.Stopwatch.StartNew();
            while (wt5.ElapsedMilliseconds < 1200) { Application.DoEvents(); System.Threading.Thread.Sleep(30); }
            File.WriteAllText(perfOut, form.__Perf(), Encoding.UTF8);
            form.Close();
            return;
        }
        if (splashDemo != null)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            Cfg.Frozen = true;
            form.Show();
            Application.DoEvents();
            var wt2 = System.Diagnostics.Stopwatch.StartNew();
            while (wt2.ElapsedMilliseconds < 1400) { Application.DoEvents(); System.Threading.Thread.Sleep(30); }
            File.WriteAllText(splashDemo + ".txt", form.__SplashDemo(splashDemo), Encoding.UTF8);
            form.Close();
            return;
        }
        if (clearOff != null && clearOff.EndsWith(".txt"))
        {
            // 自检：把「每列墨顶」导出来，核对雨是不是真的贴着笔画
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            Cfg.Frozen = true;
            form.Show();
            Application.DoEvents();
            var wt = System.Diagnostics.Stopwatch.StartNew();
            while (wt.ElapsedMilliseconds < 1400) { Application.DoEvents(); System.Threading.Thread.Sleep(30); }   // 等首帧时间文本出来
            using (var bmp = new Bitmap(form.Width, form.Height))
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
            File.WriteAllText(clearOff, form.__GlyphDump(), Encoding.UTF8);
            form.Close();
            return;
        }
        if (clearOff != null)
        {
            string om1 = Cfg.Motion;
            bool ob0 = Cfg.ClearBg;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            form.Show();
            Application.DoEvents();
            ClockForm.shotSecs = double.Parse(motionT, System.Globalization.CultureInfo.InvariantCulture);
            form.__ClearShot(clearOff, clearKind);
            Cfg.Motion = om1;
            Cfg.ClearBg = ob0;
            form.Close();
            return;
        }
        if (clockOff != null)
        {
            string ob1 = Cfg.Bg, ob2 = Cfg.Bg2, ot1 = Cfg.TimeColor, od1 = Cfg.DateColor;
            bool om = Cfg.Metal;
            string osm = Cfg.MetalStyle;
            if (shineArg != null) Cfg.MetalStyle = shineArg;
            string[] c4 = ThemeLibForm.ThemeAt(clockIdx);
            int cCat = clockIdx / 12;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            form.Show();
            Application.DoEvents();
            form.__ClockShot(clockOff, c4[0], c4[1], c4[2], c4[3], cCat == 15);
            Cfg.Bg = ob1; Cfg.Bg2 = ob2; Cfg.TimeColor = ot1; Cfg.DateColor = od1;
            Cfg.Metal = om; Cfg.MetalStyle = osm;
            Cfg.Save();                      // 截图里的临时配色不能留在磁盘上
            form.Close();
            return;
        }
        if (animShot != null)
        {
            string ob0 = Cfg.Bg, ot0 = Cfg.TimeColor, od0 = Cfg.DateColor;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            form.Show();
            Application.DoEvents();
            form.__AnimShot(animShot);
            Cfg.Bg = ob0; Cfg.TimeColor = ot0; Cfg.DateColor = od0;
            Cfg.Save();
            form.Close();
            return;
        }
        if (animProbe != null)
        {
            string ob = Cfg.Bg, ot = Cfg.TimeColor, od = Cfg.DateColor;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-6000, -6000);
            form.Show();
            Application.DoEvents();
            string r = form.__AnimProbe();
            Cfg.Bg = ob; Cfg.TimeColor = ot; Cfg.DateColor = od;
            Cfg.Save();
            form.Close();
            File.WriteAllText(animProbe, r, Encoding.UTF8);
            return;
        }
        if (probe != null)
        {
            RunAlarmProbe(form, probe);
            return;
        }
        if (fontsOff != null)
        {
            // 导出当前字体表，确认"能不能加"这件事真的通了
            string txt;
            try
            {
                txt = string.Join("\r\n", GlassSettings.__Fonts) + "\r\n共 " + GlassSettings.__Fonts.Length + " 种";
            }
            catch (Exception ex)
            {
                txt = "ERR " + ex.GetType().Name + " :: " + ex.Message;
                if (ex.InnerException != null) txt += " | inner " + ex.InnerException.Message;
            }
            File.WriteAllText(fontsOff, txt, Encoding.UTF8);
            return;
        }
        if (themeOff != null)
        {
            var dlg = new ThemeLibForm(form);
            if (themeCat >= 0) dlg.__SetCatPage(themeCat, themePage);
            if (themeOff.EndsWith(".txt"))
            {
                File.WriteAllText(themeOff, dlg.__Probe(), Encoding.UTF8);
                return;
            }
            if (themeOff.EndsWith(".click"))
            {
                // 主题库自检：2500 套逐个点一遍
                File.WriteAllText(themeOff, dlg.__ClickAllThemes(), Encoding.UTF8);
                return;
            }
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.Location = new Point(-6000, -6000);
            dlg.Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(dlg.Width, dlg.Height))
            {
                dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
                bmp.Save(themeOff, System.Drawing.Imaging.ImageFormat.Png);
            }
            dlg.Close();
            return;
        }
        if (panelOff != null)
        {
            var dlg = new GlassSettings(form);
            if (panelOff.EndsWith(".click"))
            {
                // 逐控件点一遍的自检：每个可点的位置都按一下，看有没有点了没反应的
                File.WriteAllText(panelOff, dlg.__Probe() + "\r\n" + dlg.__ClickAll(), Encoding.UTF8);
                return;
            }
            if (panelOff.EndsWith(".txt"))
            {
                File.WriteAllText(panelOff, dlg.__Probe(), Encoding.UTF8);
                return;
            }
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.Location = new Point(-6000, -6000);
            dlg.Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(dlg.Width, dlg.Height))
            {
                dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
                bmp.Save(panelOff, System.Drawing.Imaging.ImageFormat.Png);
            }
            dlg.Close();
            return;
        }
        if (paletteOff != null)
        {
            var dlg = new PaletteForm(form);
            if (paletteCat >= 0) dlg.__SetCat(paletteCat);
            if (paletteOff.EndsWith(".click"))
            {
                // 颜色库自检：2500 个色块逐个点一遍
                File.WriteAllText(paletteOff, dlg.__ClickAll(), Encoding.UTF8);
                return;
            }
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.Location = new Point(-6000, -6000);
            dlg.Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(dlg.Width, dlg.Height))
            {
                dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
                bmp.Save(paletteOff, System.Drawing.Imaging.ImageFormat.Png);
            }
            dlg.Close();
            return;
        }
        if (ringTest)
        {
            form.Shown += delegate
            {
                var t = new System.Windows.Forms.Timer();
                t.Interval = 900;
                t.Tick += delegate { t.Stop(); t.Dispose(); form.SimulateRing(); };
                t.Start();
            };
        }
        if (openSettings)
        {
            form.Shown += delegate { form.OpenSettings(); };
        }
        if (shotAlarm != null)
        {
            // 单独抓闹钟面板：挪到屏幕外，不闪用户屏幕
            var dlg2 = new AlarmForm(form);
            Cfg.Frozen = true;
            dlg2.StartPosition = FormStartPosition.Manual;
            dlg2.Location = new Point(-6000, -6000);
            dlg2.Show();
            Application.DoEvents();
            using (var bmp = new Bitmap(dlg2.Width, dlg2.Height))
            {
                dlg2.DrawToBitmap(bmp, new Rectangle(0, 0, dlg2.Width, dlg2.Height));
                bmp.Save(shotAlarm, System.Drawing.Imaging.ImageFormat.Png);
            }
            dlg2.Close();
            return;
        }
        if (shot != null)
        {
            form.Show();
            Application.DoEvents();
            try
            {
                if (pressDemo > 0)
                {
                    form.SimulatePress(pressDemo);
                    Application.DoEvents();
                }
                if (ringDemo)
                {
                    form.SimulateRing();
                    Application.DoEvents();
                }
                form.Snapshot(shot);
                if (shotPanel != null)
                {
                    var dlg = new GlassSettings(form);
                    dlg.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(dlg.Width, dlg.Height))
                    {
                        dlg.DrawToBitmap(bmp, new Rectangle(0, 0, dlg.Width, dlg.Height));
                        bmp.Save(shotPanel, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    dlg.Close();
                }
                if (shotAlarm != null)
                {
                    var dlg2 = new AlarmForm(form);
                    dlg2.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(dlg2.Width, dlg2.Height))
                    {
                        dlg2.DrawToBitmap(bmp, new Rectangle(0, 0, dlg2.Width, dlg2.Height));
                        bmp.Save(shotAlarm, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    dlg2.Close();
                }
                if (shotPalette != null)
                {
                    var dlg3 = new PaletteForm(form);
                    if (paletteCat >= 0) dlg3.__SetCat(paletteCat);
                    dlg3.StartPosition = FormStartPosition.Manual;
                    dlg3.Location = new Point(-6000, -6000);   // 挪到屏幕外，抓图时不打扰
                    dlg3.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(dlg3.Width, dlg3.Height))
                    {
                        dlg3.DrawToBitmap(bmp, new Rectangle(0, 0, dlg3.Width, dlg3.Height));
                        bmp.Save(shotPalette, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    dlg3.Close();
                }
                if (shotAlert != null)
                {
                    form.SimulateRing();
                    Application.DoEvents();
                    var a = form.GetAlert();
                    if (a != null)
                    {
                        a.Location = new Point(-4000, 0);   // 挪到屏幕外再抓图，避免闪一下
                        Application.DoEvents();
                        using (var bmp = new Bitmap(a.Width, a.Height))
                        {
                            a.DrawToBitmap(bmp, new Rectangle(0, 0, a.Width, a.Height));
                            bmp.Save(shotAlert, System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                    form.StopRingFromAlert();
                }
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(shot + ".err.txt", ex.ToString()); } catch { }
            }
            return;
        }
        Application.Run(form);
    }

}

// 金属板面绘制：拉丝 / 镜面 / 哑光（小窗与主题库预览共用）
static class MetalPaint
{
    public static Color Plate(Color bg, Color tc) { return Cfg.MixC(bg, tc, 0.15f); }

    public static void Fill(Graphics g, GraphicsPath path, Rectangle r, Color plate, string style)
    {
        Fill(g, path, r, plate, style, 1f);
    }

    // scale < 1 时把明暗对比压平：主题库小卡片用它，保证主题名字还看得清
    public static void Fill(Graphics g, GraphicsPath path, Rectangle r, Color plate, string style, float s)
    {
        if (style == "mirror") { Mirror(g, path, r, plate, s); return; }
        if (style == "matte") { Matte(g, path, r, plate, s); return; }
        Brushed(g, path, r, plate, s);
    }

    static Color M(Color plate, float f, float s) { return Cfg.Mul(plate, 1f + (f - 1f) * s); }

    static int A(int a, float s)
    {
        int v = (int)(a * s);
        return v < 0 ? 0 : (v > 255 ? 255 : v);
    }

    // 拉丝：上亮下暗的多段渐变 + 细横纹 + 一条斜向柔光
    static void Brushed(Graphics g, GraphicsPath path, Rectangle r, Color plate, float s)
    {
        Color lite = M(plate, 1.52f, s), soft = M(plate, 1.08f, s);
        Color hi = M(plate, 1.30f, s), dark = M(plate, 0.46f, s);
        using (var b = new LinearGradientBrush(r, lite, dark, 90f))
        {
            b.InterpolationColors = Cfg.Blend(
                new Color[] { lite, soft, plate, hi, dark },
                new float[] { 0f, 0.24f, 0.50f, 0.74f, 1f });
            g.FillPath(b, path);
        }
        Color glow = Cfg.Shade(plate, 0.80f * s);
        if (s > 0.35f)
        {
            g.SetClip(path);
            for (int y = r.Top + 2; y < r.Bottom; y += 3)
            {
                int a = A(5 + (((y - r.Top) / 3) % 3) * 4, s);
                using (var pen = new Pen(Color.FromArgb(a, glow)))
                    g.DrawLine(pen, r.Left, y, r.Right, y);
            }
            g.ResetClip();
        }
        using (var hb = new LinearGradientBrush(r, Color.FromArgb(0, glow), Color.FromArgb(0, glow), 24f))
        {
            hb.InterpolationColors = Cfg.Blend(
                new Color[] { Color.FromArgb(0, glow), Color.FromArgb(A(8, s), glow),
                              Color.FromArgb(A(26, s), glow), Color.FromArgb(A(8, s), glow),
                              Color.FromArgb(0, glow) },
                new float[] { 0f, 0.28f, 0.47f, 0.66f, 1f });
            g.FillPath(hb, path);
        }
    }

    // 镜面：强对比斜向渐变 + 两条锐利高光带
    static void Mirror(Graphics g, GraphicsPath path, Rectangle r, Color plate, float s)
    {
        Color lite = M(plate, 2.35f, s), mid = M(plate, 0.92f, s), dark = M(plate, 0.28f, s);
        using (var b = new LinearGradientBrush(r, lite, dark, 90f))
        {
            b.InterpolationColors = Cfg.Blend(
                new Color[] { lite, M(plate, 1.30f, s), mid, M(plate, 0.58f, s), dark },
                new float[] { 0f, 0.18f, 0.46f, 0.72f, 1f });
            g.FillPath(b, path);
        }
        Color glow = Cfg.Shade(plate, 0.92f * s);
        using (var hb = new LinearGradientBrush(r, Color.FromArgb(0, glow), Color.FromArgb(0, glow), 24f))
        {
            hb.InterpolationColors = Cfg.Blend(
                new Color[] { Color.FromArgb(0, glow), Color.FromArgb(A(190, s), glow),
                              Color.FromArgb(A(12, s), glow), Color.FromArgb(A(120, s), glow),
                              Color.FromArgb(0, glow) },
                new float[] { 0f, 0.16f, 0.30f, 0.44f, 1f });
            g.FillPath(hb, path);
        }
    }

    // 哑光：平缓明暗过渡，无高光无纹理，像喷砂铝
    static void Matte(Graphics g, GraphicsPath path, Rectangle r, Color plate, float s)
    {
        Color lite = M(plate, 1.26f, s), dark = M(plate, 0.66f, s);
        using (var b = new LinearGradientBrush(r, lite, dark, 90f))
        {
            b.InterpolationColors = Cfg.Blend(
                new Color[] { lite, M(plate, 1.08f, s), plate, M(plate, 0.82f, s), dark },
                new float[] { 0f, 0.28f, 0.52f, 0.76f, 1f });
            g.FillPath(b, path);
        }
    }
}
