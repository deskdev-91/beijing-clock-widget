using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

// 独立主题库：31 类 · 3500 套整套配色（背景 / 时间字 / 日期字；渐变类为双色底）
class ThemeLibForm : Form
{
    const float UI = 1.34f;

    readonly ClockForm owner;
    readonly Dictionary<Rectangle, string> hits = new Dictionary<Rectangle, string>();

    static readonly string[] catNames = { "暗夜", "霓虹", "暖阳", "自然", "蓝紫", "浅色", "复古", "糖果",
                                         "莫兰迪", "赛博", "蒸汽波", "暮色", "古风", "渐变",
                                         "矿石", "金属", "极简", "雨后", "夜航", "和风",
                                         "水墨", "极地", "丛林", "沙海", "花火", "电子", "奶咖", "夜店", "灰阶",
                                         "精选", "典藏", "动态" };

    // 「动态」是虚拟分类：配色完全沿用当前这套，只让背景动起来
    static readonly int dynCat = 31;

    // 每类手工调配的种子套数（默认 12；「极地」24，「精选」14，「典藏」52）
    static readonly int[] seedSize = BuildSeedSizes();
    static int[] BuildSeedSizes()
    {
        var a = new int[catNames.Length];
        for (int i = 0; i < a.Length; i++) a[i] = 12;
        a[13] = 24;      // 渐变
        a[21] = 24;      // 极地
        a[28] = 24;      // 灰阶
        a[29] = 14;      // 精选
        a[30] = 52;      // 典藏
        a[dynCat] = 0;   // 动态是虚拟分类
        return a;
    }

    const int TargetTotal = 3500;
    static readonly int[] catSize;
    static readonly int[] catStart;
    static readonly string[,] themes;

    static int SeedStart(int c)
    {
        int t = 0;
        for (int i = 0; i < c; i++) t += seedSize[i];
        return t;
    }

    static ThemeLibForm()
    {
        int real = catNames.Length - 1;
        int seedTotal = 0;
        foreach (int s in seedSize) seedTotal += s;
        int extras = TargetTotal - seedTotal;
        int per = extras / real, rem = extras - per * real;

        catSize = new int[catNames.Length];
        for (int c = 0; c < catNames.Length; c++)
        {
            if (c == dynCat) { catSize[c] = 0; continue; }
            catSize[c] = seedSize[c] + per + (c < rem ? 1 : 0);
        }
        catStart = new int[catNames.Length];
        int s0 = 0;
        for (int c = 0; c < catNames.Length; c++) { catStart[c] = s0; s0 += catSize[c]; }

        themes = new string[TargetTotal, 4];
        int row = 0;
        for (int c = 0; c < real; c++)
        {
            int sc = seedSize[c], seedBase = SeedStart(c);
            for (int k = 0; k < sc; k++)
                for (int q = 0; q < 4; q++)
                    themes[row + k, q] = seedThemes[seedBase + k, q];
            row += sc;
            for (int k = 0; k < catSize[c] - sc; k++)
            {
                string[] g = GenTheme(c, k);
                themes[row, 0] = g[0]; themes[row, 1] = g[1]; themes[row, 2] = g[2]; themes[row, 3] = g[3];
                row++;
            }
        }
    }

    // 在某一类的种子配色上衍生一套：背景做同色系的偏色 + 明暗漂移，文字取够反差的颜色
    static string[] GenTheme(int c, int k)
    {
        int si = SeedStart(c) + (k % seedSize[c]);
        Color bg0 = Cfg.C(seedThemes[si, 1]);
        double h, s, v;
        ToHsv(bg0, out h, out s, out v);
        double hue = (h + (Rnd01(c, k, 1) * 30 - 15) + 360) % 360;   // 同色系里轻微换调
        double sat = Clamp01(s * (s < 0.12 ? 0.85 + Rnd01(c, k, 2) * 0.20       // 近中性色别染上色偏
                                         : 0.78 + Rnd01(c, k, 2) * 0.44));
        double dl = Rnd01(c, k, 3) * 2 - 1;
        if (dl > 0 && 1 - v < 0.06) dl = -dl;
        if (dl < 0 && v < 0.06) dl = -dl;
        double vv = Clamp01(v + dl * (dl >= 0 ? 1 - v : v) * 0.55);
        // 中间调的底色配什么字都发灰，往两侧推出去，卡片才有干净的明暗反差
        if (vv > 0.32 && vv < 0.52) vv = Math.Max(0.02, vv - 0.15);
        else if (vv >= 0.52 && vv < 0.68) vv = Math.Min(0.98, vv + 0.16);
        Color bg = FromHsv(hue, sat, vv);
        float lum = (0.299f * bg.R + 0.587f * bg.G + 0.114f * bg.B) / 255f;
        Color tc, dc;
        if (lum < 0.5f) { tc = Cfg.Shade(bg, 0.86f); dc = Cfg.Shade(bg, 0.42f); }
        else            { tc = Cfg.Shade(bg, -0.88f); dc = Cfg.Shade(bg, -0.62f); }   // 浅底/中间调：文字都往两端拉开，避免糊在底上
        return new string[] { catNames[c] + "·" + (k + 1), Cfg.Hex(bg), Cfg.Hex(tc), Cfg.Hex(dc) };
    }

    // 由 (分类, 序号, 用途) 直接算出的确定性随机数，保证每次启动生成的配色完全一样
    static double Rnd01(int a, int b, int salt)
    {
        unchecked
        {
            int x = a * 374761393 + b * 668265263 + salt * 1274126177;
            x = (x ^ (x >> 13)) * 1274126177;
            x ^= x >> 16;
            return (x & 0x7FFFFFFF) / (double)0x7FFFFFFF;
        }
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

    const int perPage = 12;          // 一页放 12 套，多了就翻页

    public static int __Total { get { return TotalThemes(); } }

    static int TotalThemes()
    {
        int n = 0;
        foreach (int s in catSize) n += s;
        return n;
    }
    static readonly string[] dynNames = { "雾", "雨", "阳光", "太阳雨", "雾 + 雨", "雾 + 光", "雾雨光", "锁屏", "透明",
                                          "彩虹", "霓虹虹", "柔彩虹" };
    static readonly string[] dynKinds = { "fog", "rain", "sun", "rain+sun", "fog+rain", "fog+sun", "fog+rain+sun", "lock", "clear",
                                          "bow", "bow2", "bow3" };

    static readonly string[,] seedThemes = new string[,]
    {
        // ---- 暗夜
        { "墨绿",  "#0E1418", "#6EF7A0", "#6E8A7C" },
        { "暗夜蓝", "#0A1220", "#8FD3FF", "#6C89A6" },
        { "靛紫",  "#0F0A1E", "#B49CFF", "#7B6FA6" },
        { "星紫",  "#12101F", "#C9B6FF", "#7D74A6" },
        { "石墨",  "#1C1F22", "#E8EEF3", "#9AA6AE" },
        { "极简灰", "#22262B", "#F2F6FA", "#9BA6B0" },
        { "午夜蓝", "#080C1C", "#8CA6FF", "#5F6E9C" },
        { "深海",  "#050E18", "#5FD8E8", "#5D8090" },
        { "夜樱",  "#1A1016", "#FFB3C7", "#96687A" },
        { "品红",  "#1A0E18", "#FF8FD0", "#A06E8C" },
        { "烟草",  "#1A1512", "#D6B98C", "#8E7A62" },
        { "冷钢",  "#10151A", "#A9C7E0", "#6F8A9C" },
        // ---- 霓虹
        { "荧光粉", "#12060E", "#FF4FA8", "#A0537E" },
        { "电子绿", "#06120A", "#39FF88", "#4E9E6E" },
        { "赛博橙", "#150A04", "#FF8A3D", "#A05E33" },
        { "冰蓝",  "#06121A", "#35D6FF", "#4E96AE" },
        { "电紫",  "#0E0518", "#C04BFF", "#7E56A6" },
        { "柠檬",  "#12140A", "#E4FF3D", "#8E9A3E" },
        { "珊瑚",  "#1E1210", "#FF9E7A", "#A87563" },
        { "玫红",  "#1B0E14", "#FF7BA8", "#A9708A" },
        { "青柠",  "#0B1A12", "#C6F76E", "#7FA06A" },
        { "天青",  "#0A1618", "#7FE6F0", "#5F9296" },
        { "火红",  "#17090A", "#FF5C6C", "#A0535E" },
        { "亮紫",  "#120B1E", "#9D7BFF", "#6E63A0" },
        // ---- 暖阳
        { "琥珀",  "#171008", "#FFC46B", "#8A6B45" },
        { "焦糖",  "#1C1208", "#E0A46B", "#9C7A54" },
        { "沙漠",  "#1E1A12", "#E8D48A", "#A08F62" },
        { "香槟",  "#221A0E", "#D9B36B", "#8E7852" },
        { "玫瑰金", "#1A0F12", "#F0BFA0", "#A88A76" },
        { "沙棕",  "#1B1510", "#E8C48E", "#9C8460" },
        { "蜂蜜",  "#1A1408", "#FFD166", "#907B47" },
        { "赤陶",  "#170F0C", "#E0784E", "#96604A" },
        { "落日",  "#180D0A", "#FF8C5A", "#9C6047" },
        { "南瓜",  "#1A1006", "#F59E42", "#94703F" },
        { "奶油",  "#1C1710", "#FFE7B8", "#9C8C6C" },
        { "柿子",  "#190C08", "#FFA45C", "#9A6440" },
        // ---- 自然
        { "森绿",  "#0F1A14", "#9CE8A0", "#6F8F78" },
        { "苔藓",  "#12180C", "#B4D97A", "#7C8F5E" },
        { "竹青",  "#0B1614", "#7FD9A8", "#5E8C7A" },
        { "松针",  "#0A1510", "#5FD08A", "#4E7D68" },
        { "薄荷",  "#081613", "#58E0C0", "#48897C" },
        { "橄榄",  "#14160A", "#C9D86E", "#868F55" },
        { "浅苔",  "#0F140E", "#A8D08A", "#75896C" },
        { "湖绿",  "#081418", "#5FCFC0", "#4A8A85" },
        { "雨林",  "#06100C", "#4FD98D", "#41835F" },
        { "青瓷",  "#0D1A18", "#A8E6D0", "#6B9C8E" },
        { "茶绿",  "#10150E", "#9FC49A", "#6E8A6C" },
        { "冰川绿", "#0A161A", "#9FE8E0", "#66979A" },
        // ---- 蓝紫
        { "靛青",  "#0A1420", "#6FA8FF", "#5E7BA6" },
        { "冰川",  "#0E1620", "#BFE3FF", "#7E9CB4" },
        { "雾蓝",  "#12181E", "#9FD7FF", "#6E8598" },
        { "葡萄",  "#150B1E", "#C89BFF", "#8568A6" },
        { "紫罗兰", "#100A1C", "#B98CFF", "#75619C" },
        { "蓝钢",  "#0C141C", "#8FB8D9", "#5F7C92" },
        { "夜空",  "#080E1A", "#A0B8FF", "#66759C" },
        { "堇紫",  "#140A18", "#D08CFF", "#8A5E9C" },
        { "潮蓝",  "#09121A", "#5FA8D9", "#4E7A93" },
        { "银蓝",  "#101820", "#B8D4E6", "#7A93A3" },
        { "暗紫",  "#0F0812", "#B47AC4", "#7A5A85" },
        { "海雾",  "#0C1618", "#8FD3D9", "#638F94" },
        // ---- 浅色
        { "浅色",  "#F4F6F8", "#1F2A33", "#6B7A85" },
        { "冷白",  "#FAFBFD", "#141A22", "#7A8794" },
        { "米白",  "#F7F3EC", "#2A241C", "#8A7F6E" },
        { "纸白",  "#FBF9F4", "#26221A", "#8E8674" },
        { "雾白",  "#F2F5F7", "#233038", "#78888F" },
        { "奶白",  "#FDFBF3", "#2A2A20", "#948E76" },
        { "冰白",  "#F5FAFD", "#12232E", "#6E8792" },
        { "砂白",  "#F8F4EC", "#2C271E", "#8E8168" },
        { "灰白",  "#EFF2F4", "#202830", "#75828C" },
        { "樱白",  "#FBF4F6", "#3A2028", "#94727C" },
        { "青白",  "#F3FAF8", "#16302A", "#6E8A82" },
        { "蓝白",  "#F4F8FD", "#182636", "#7286A0" },
        // ---- 复古
        { "胶片",  "#1A1410", "#D8B98C", "#8E7C64" },
        { "暗红",  "#170B0C", "#C8505C", "#8A5058" },
        { "军绿",  "#12140C", "#9CA86E", "#6E7855" },
        { "赭石",  "#1A1208", "#C98A5C", "#8A6A4E" },
        { "旧金",  "#181206", "#C9A85C", "#8A7A4E" },
        { "铁灰",  "#15181A", "#A8B0B8", "#74808A" },
        { "砖红",  "#180C0A", "#C46A52", "#8A5648" },
        { "墨蓝",  "#0C1018", "#7A8CA8", "#5A6A80" },
        { "酒红",  "#160A0E", "#B85C78", "#8A5468" },
        { "铜色",  "#191006", "#C08A4E", "#8A6A44" },
        { "深棕",  "#140E0A", "#B08860", "#7E6650" },
        { "冷战",  "#101416", "#8FA8A0", "#6A8078" },
        // ---- 糖果
        { "马卡龙粉", "#FFE9EF", "#7A2E44", "#A87284" },
        { "薄荷糖", "#E4F7EF", "#1E5C4A", "#5E8E7E" },
        { "柠檬糖", "#FBF6D8", "#6B5A12", "#8E8340" },
        { "蜜桃",  "#FFEDE2", "#7A3D22", "#A87A5E" },
        { "天蓝糖", "#E6F2FB", "#1E4A6B", "#5E7E96" },
        { "紫薯",  "#F0E6FA", "#4A2A6B", "#7A5E93" },
        { "抹茶",  "#EFF5E2", "#3A4A1E", "#6E7A50" },
        { "玫瑰糖", "#FBE6EC", "#6B2438", "#9A6272" },
        { "奶油糖", "#FFF6E4", "#6B5320", "#9A8660" },
        { "青提",  "#E9F7E4", "#2A4E20", "#5E7A52" },
        { "海盐",  "#E6F4F7", "#164A52", "#5E828A" },
        { "可可",  "#F4E9E0", "#4A2E1E", "#7E6552" },
        // ---- 莫兰迪
        { "灰粉",  "#E8DFDC", "#7A6060", "#A89490" },
        { "灰绿",  "#DDE0D8", "#5E6759", "#8C9488" },
        { "灰蓝",  "#D9DFE3", "#53626B", "#88949A" },
        { "灰紫",  "#E2DCE4", "#6A5C6C", "#988CA0" },
        { "燕麦",  "#E6DFD2", "#6E6350", "#9C9280" },
        { "雾灰",  "#DCDDDE", "#565A5E", "#8A8E93" },
        { "豆沙",  "#E7DAD4", "#7A5A50", "#A08880" },
        { "苔灰",  "#DCDCD0", "#5E6050", "#8E9080" },
        { "天青灰", "#D6E0DE", "#4E6560", "#849690" },
        { "藕荷",  "#E4DCE6", "#66566E", "#988AA0" },
        { "沙灰",  "#E3DBCE", "#6A5F4C", "#9A9080" },
        { "冷砂",  "#DEDCD4", "#5A5A52", "#8C8C84" },
        // ---- 赛博
        { "霓虹紫", "#0A0410", "#C24BFF", "#7A4BA0" },
        { "品红霓虹", "#0E0410", "#FF2FA0", "#A0406E" },
        { "青紫",  "#04101A", "#00E5FF", "#3C8FA0" },
        { "毒绿",  "#08140A", "#7CFF3D", "#5BA03E" },
        { "洋红青", "#10040E", "#FF3DBE", "#A03E7E" },
        { "电黄",  "#14100A", "#FFE53D", "#A0943E" },
        { "蓝紫霓虹", "#06061A", "#6B5BFF", "#54509E" },
        { "橙粉",  "#14060E", "#FF7A3D", "#A05E3E" },
        { "冰紫",  "#080A18", "#9FD0FF", "#6E8AA6" },
        { "血红霓虹", "#12040A", "#FF3D5C", "#A03E4E" },
        { "电子青", "#04140E", "#3DFFC0", "#3EA08A" },
        { "暗霓虹", "#0A0A12", "#B47AFF", "#7A5EA0" },
        // ---- 蒸汽波
        { "落日粉", "#1A0A1E", "#FF8FD0", "#A06E8C" },
        { "紫晶",  "#12081C", "#B08FFF", "#756BA0" },
        { "海沫",  "#08181E", "#58E8E0", "#48909A" },
        { "桃色",  "#1A0C14", "#FFAEC0", "#A67E8E" },
        { "蓝粉",  "#0A1020", "#7FB8FF", "#6A85A6" },
        { "薄荷紫", "#0C1418", "#8FE8D0", "#6A9A8E" },
        { "靛粉",  "#0E0A20", "#C9A0FF", "#7E6EA6" },
        { "落日橙", "#1C0E10", "#FFB07A", "#A68060" },
        { "霓虹青", "#061418", "#5FFFD0", "#4A9A86" },
        { "深夜粉", "#100814", "#E88FD0", "#9E7A98" },
        { "紫霞",  "#0C0818", "#A87AFF", "#7262A0" },
        { "雾粉",  "#141018", "#FFC0D8", "#A68C9C" },
        // ---- 暮色
        { "暮蓝",  "#14202E", "#A8C8E8", "#7890A0" },
        { "暮紫",  "#1A1626", "#C0A8E0", "#8A7EA0" },
        { "暮橙",  "#241610", "#FFB27A", "#A0846A" },
        { "暮青",  "#0E1E22", "#8FD8D8", "#6A9494" },
        { "暮红",  "#201214", "#E88F98", "#A0727A" },
        { "暮金",  "#221C10", "#E8C88A", "#9C8C68" },
        { "暮绿",  "#12201A", "#9CD8B0", "#6E9080" },
        { "暮粉",  "#1E1418", "#E8A8C0", "#A08090" },
        { "暮褐",  "#1C1610", "#C8A882", "#8E7C64" },
        { "暮银",  "#182024", "#C8D8E0", "#8A98A0" },
        { "暮靛",  "#101826", "#8FA8E8", "#64789C" },
        { "暮灰",  "#1A1C1E", "#C0C8CE", "#868E94" },
        // ---- 古风
        { "宣纸",  "#F3EADA", "#2B241C", "#7D6E56" },
        { "月白",  "#E9EFF2", "#1F2A33", "#6E7E88" },
        { "黛青",  "#1A2A33", "#CFE3E8", "#7E969E" },
        { "胭脂",  "#F6E3E4", "#7A2334", "#A56A72" },
        { "朱砂",  "#F7E7DD", "#A63A2A", "#B07A66" },
        { "竹月",  "#E4EDE4", "#2C4433", "#6F8A76" },
        { "秋香",  "#F2EEDC", "#5A4A1E", "#8E8054" },
        { "缃色",  "#F8F0D8", "#6E5A18", "#9A8A50" },
        { "天水碧", "#E2F0EE", "#1E4A46", "#5E807C" },
        { "青金",  "#1C2436", "#A8C4E8", "#6E82A0" },
        { "鸦青",  "#171B20", "#C0CBD6", "#7A8794" },
        { "紫棠",  "#241826", "#D6B8E0", "#8E7A96" },
        // ---- 渐变（双色底，只有这一类是渐变）
        { "极光",  "#0B1220", "#8FE8FF", "#5E8A9C" },
        { "晚霞",  "#2A1020", "#FFB07A", "#A5705E" },
        { "深空",  "#05070F", "#A8B8FF", "#6A6E9C" },
        { "日出",  "#2B1A10", "#FFD08A", "#B08A62" },
        { "海沟",  "#04141A", "#5FE0D0", "#4E8A86" },
        { "樱雾",  "#1A1018", "#FFC0D0", "#A0808E" },
        { "墨夜",  "#0A0A0C", "#E8ECF2", "#8A8E96" },
        { "森涧",  "#08120E", "#9FE8B0", "#6E907A" },
        { "铜锈",  "#14100A", "#D8B87A", "#967E54" },
        { "紫电",  "#0A0614", "#C09CFF", "#7E6AA6" },
        { "寒霜",  "#101820", "#C8E4F0", "#8098A6" },
        { "暖木",  "#171310", "#E8C8A0", "#A08A6E" },
        { "暮光",  "#141020", "#C0A8FF", "#7E76A0" },
        { "熔岩",  "#1A0A08", "#FF8A5C", "#A26650" },
        { "冰火",  "#06141E", "#7FD8FF", "#4E7E9A" },
        { "星云",  "#0A0818", "#B08CFF", "#6E5E9C" },
        { "麦浪",  "#1A1608", "#E8D070", "#9C8C50" },
        { "深海蓝", "#04101C", "#5FB0E0", "#48748E" },
        { "珊瑚礁", "#1A0E12", "#FF8FA0", "#A87280" },
        { "紫夜",  "#0C0818", "#A88CFF", "#6A5E94" },
        { "青苔",  "#0A1410", "#8FD0A0", "#5E8A70" },
        { "琥珀光", "#1A1208", "#FFC070", "#9C7C50" },
        { "雨林晨", "#08161A", "#7FE0C8", "#4E8A82" },
        { "钢蓝",  "#0A1018", "#8FB4D8", "#5A7290" },
        // ---- 矿石
        { "铁灰",  "#1A1D20", "#D2D8DE", "#8A949C" },
        { "赤铁",  "#1E1412", "#D8A88E", "#96766A" },
        { "青铜",  "#16201A", "#B8D0A8", "#7C9078" },
        { "黄铜",  "#1E1A10", "#E0C48A", "#9C8C60" },
        { "不锈钢", "#191C1E", "#C8D2D8", "#82909A" },
        { "氧化铜", "#0E1C1A", "#7CC8B0", "#5A9084" },
        { "铅灰",  "#1C1E20", "#B0B8BE", "#7A8288" },
        { "钛白",  "#E8ECEE", "#2A3238", "#7E8A92" },
        { "钨金",  "#181614", "#C0AE96", "#87816E" },
        { "锡灰",  "#202224", "#C6CCD2", "#8C949A" },
        { "铑银",  "#F0F2F4", "#232A30", "#7A868E" },
        { "氧化铁", "#1E120E", "#C08060", "#8E6852" },
        // ---- 金属
        { "黄金",  "#1A1408", "#FFD257", "#A08B4E" },
        { "纯银",  "#16181B", "#E6ECF2", "#94A0AA" },
        { "玫瑰金", "#1B1210", "#F0B49C", "#A87E70" },
        { "镀铬",  "#101316", "#F2F7FB", "#8C98A2" },
        { "古铜",  "#171210", "#C8925E", "#8E6A4C" },
        { "紫铜",  "#191008", "#E09068", "#96705A" },
        { "钴蓝",  "#0A1224", "#7FB0FF", "#5A76A8" },
        { "枪灰",  "#141618", "#B8C0C6", "#7E888E" },
        { "钛金",  "#17181A", "#CFC6B4", "#8E8878" },
        { "铂金",  "#1C1D20", "#EDEAF0", "#9C98A4" },
        { "汞银",  "#101214", "#DDE6EE", "#8A96A0" },
        { "乌金",  "#0E0E10", "#C0A878", "#8A7C5E" },
        // ---- 极简
        { "纯黑",  "#000000", "#FFFFFF", "#9A9A9A" },
        { "纯白",  "#FFFFFF", "#000000", "#8C8C8C" },
        { "深灰",  "#141414", "#F0F0F0", "#9C9C9C" },
        { "浅灰",  "#F2F2F2", "#101010", "#8A8A8A" },
        { "炭黑",  "#1C1C1C", "#E6E6E6", "#9A9A9A" },
        { "银灰",  "#DADADA", "#1A1A1A", "#868686" },
        { "墨",    "#0A0A0A", "#DCDCDC", "#888888" },
        { "雪",    "#FAFAFA", "#1E1E1E", "#909090" },
        { "石灰",  "#B8B8B8", "#101010", "#5E5E5E" },
        { "夜灰",  "#242424", "#F4F4F4", "#A0A0A0" },
        { "云白",  "#E6E6E6", "#161616", "#7E7E7E" },
        { "黑金",  "#0C0C0C", "#D8C08A", "#9A8C6A" },
        // ---- 雨后
        { "雨雾",  "#E4EBEE", "#2A3A42", "#7A8C96" },
        { "湿苔",  "#E6EDE4", "#33453A", "#7C8E82" },
        { "水洼",  "#E0EAF0", "#23404E", "#6E8896" },
        { "云隙",  "#EDEFF2", "#2E3540", "#828A96" },
        { "青石板", "#DEE4E6", "#2C3A3E", "#74848A" },
        { "雨后蓝", "#E2EDF5", "#1E4058", "#64829A" },
        { "淡紫灰", "#EAE4EE", "#3A2E44", "#887E92" },
        { "湿木",  "#E8E2D8", "#3A3228", "#8A8070" },
        { "苔痕",  "#E9EFE6", "#2E4234", "#7A8E7E" },
        { "檐水",  "#E4EEEA", "#23443C", "#6A8C82" },
        { "灰绿",  "#E5E9E4", "#33403A", "#7C8880" },
        { "冷雾",  "#E8EDF0", "#2A3A48", "#7A8A98" },
        // ---- 夜航
        { "夜航",  "#07101E", "#8FB4E8", "#5A779E" },
        { "远洋",  "#050E1A", "#6FA8D8", "#4C7A9C" },
        { "灯塔",  "#0A1218", "#FFD08A", "#A08A66" },
        { "甲板",  "#0C1418", "#A8C8D8", "#6E8A98" },
        { "鲸背",  "#060C14", "#7C9CC8", "#55708E" },
        { "星空",  "#04070F", "#C0D4FF", "#6E7EA6" },
        { "深流",  "#081018", "#6FA0B8", "#4E7486" },
        { "暗礁",  "#0A1014", "#8AB0B8", "#5E7E86" },
        { "罗盘",  "#101008", "#E0C88A", "#948460" },
        { "潮汐",  "#06121A", "#8FD0E0", "#5A8A98" },
        { "锚链",  "#0E1216", "#A0B0BC", "#707E8A" },
        { "子午",  "#05080E", "#9CB4E0", "#64789C" },
        // ---- 和风（日本传统色）
        { "桜",    "#1C0F14", "#FFC3D0", "#A0808C" },
        { "藍",    "#0A1220", "#6E9BD8", "#5A7194" },
        { "若竹",  "#0E1814", "#8FD8B0", "#6A9078" },
        { "茜",    "#160C10", "#E0606E", "#94646E" },
        { "藤",    "#12101E", "#B39CE0", "#7E72A0" },
        { "山吹",  "#181408", "#F0C85C", "#9C8A50" },
        { "常磐",  "#0A1410", "#5FB08A", "#4C7E68" },
        { "鳩羽",  "#14161C", "#9AA8C0", "#6E7A90" },
        { "朱",    "#1A0F0A", "#F08050", "#A06848" },
        { "瓶覗",  "#0C1618", "#A8DCD8", "#6E9290" },
        { "紫苑",  "#12101A", "#A8A0E0", "#7874A0" },
        { "利休",  "#16140E", "#C8BC8C", "#8C8462" },
        // ---- 水墨
        { "松烟",  "#121316", "#E6E9EC", "#8B9196" },
        { "焦墨",  "#0C0D0F", "#DADEE2", "#7E848A" },
        { "浓墨",  "#16181B", "#C9D0D6", "#767E85" },
        { "淡墨",  "#22262A", "#E8EDF1", "#9AA2A8" },
        { "宿墨",  "#1A1B1E", "#BFC7CE", "#727A81" },
        { "破墨",  "#0F1114", "#F0F3F6", "#868E95" },
        { "泼墨",  "#131417", "#A8B2BA", "#666E75" },
        { "留白",  "#F2F4F6", "#1A1D21", "#7C848B" },
        { "宣白",  "#E9EDF0", "#14171A", "#6E767D" },
        { "墨青",  "#10161A", "#A8C6D2", "#6A7E88" },
        { "墨赭",  "#171310", "#D8BC9E", "#8E7C68" },
        { "铁线",  "#0E1013", "#B0BCC4", "#6E7880" },
        // ---- 极地
        { "冰原",  "#E8EFF4", "#16303C", "#6E8894" },
        { "白夜",  "#F4F8FB", "#10222C", "#7C93A0" },
        { "极昼",  "#FAFCFE", "#0E2430", "#8298A4" },
        { "冰川裂", "#DCEAF2", "#12303E", "#5E8090" },
        { "蓝冰",  "#C9DFEC", "#0F2C3A", "#5C7E8E" },
        { "极光带", "#08161E", "#7FE8D0", "#4E8A80" },
        { "蓝时",  "#0B1A26", "#9FD4F0", "#5A7E92" },
        { "极夜",  "#040A12", "#8FC0F0", "#4E6A88" },
        { "雪盲",  "#FFFFFF", "#1A2329", "#88949C" },
        { "冰洞",  "#0A1E28", "#6FD8F0", "#45808E" },
        { "冻原",  "#1A2630", "#C8E0EC", "#7E92A0" },
        { "寒白",  "#F0F6FA", "#1C2E38", "#768C98" },
        { "浮冰",  "#101C24", "#B8E4F0", "#6E8A98" },
        { "冰裂",  "#0C1A22", "#8FD8E8", "#5A7E8C" },
        { "雪原",  "#F2F7FA", "#16262E", "#788C96" },
        { "冻湖",  "#0A1820", "#6FC8E0", "#4A7A8C" },
        { "极光绿", "#06120E", "#6FFFC0", "#3E9C7E" },
        { "极光紫", "#0A0818", "#A88CFF", "#6E5C9C" },
        { "雪檐",  "#E4EEF4", "#14303C", "#6C8A96" },
        { "冰晶",  "#0E1E28", "#C8ECF8", "#7494A2" },
        { "寒流",  "#08141C", "#7FB8D8", "#52788E" },
        { "白霜",  "#DCE8EE", "#12222A", "#68808A" },
        { "极寒",  "#040810", "#9CC8F0", "#54708C" },
        { "雪线",  "#EFF5F8", "#1A2A32", "#7C909A" },
        // ---- 丛林
        { "深林",  "#0A1510", "#8FE0A0", "#5E8A70" },
        { "藤蔓",  "#0C1712", "#A8E8B0", "#6C9376" },
        { "蕨叶",  "#101A0E", "#B8E874", "#7A9455" },
        { "苔原",  "#0E1610", "#7FC890", "#547A64" },
        { "树影",  "#08120E", "#5FC88A", "#437C64" },
        { "雨林夜", "#060F0C", "#4FE0A8", "#3C8A70" },
        { "藤黄",  "#141A08", "#E0E06A", "#94954E" },
        { "沼绿",  "#0A1410", "#6FA888", "#4E7864" },
        { "兰花",  "#12160E", "#C8E8A0", "#84966E" },
        { "腐叶",  "#15120C", "#B8A878", "#847A5E" },
        { "溪石",  "#0E1614", "#9CC8B8", "#6A8E84" },
        { "萤火",  "#06120C", "#9FFFD0", "#4E9A76" },
        // ---- 沙海
        { "沙丘夜", "#1E1810", "#F0D8A8", "#A08E6E" },
        { "骆驼",  "#1C1710", "#D8B888", "#96805E" },
        { "干河",  "#201A12", "#E8C88A", "#9C8862" },
        { "沙暴",  "#241A10", "#E8A868", "#9C7850" },
        { "月牙泉", "#0C1618", "#9FE0D8", "#5E8A88" },
        { "盐湖",  "#10181C", "#C0E8F0", "#7898A2" },
        { "落日沙", "#221510", "#FFB478", "#A8805E" },
        { "沙脊",  "#1A1610", "#E0BC90", "#94805E" },
        { "岩画",  "#1C140E", "#C89060", "#8A6E50" },
        { "绿洲",  "#0A1610", "#7FD8A0", "#52846A" },
        { "黑夜沙", "#0E0C0A", "#C0A888", "#7A6E60" },
        { "白金砂", "#E8E2D4", "#2A2418", "#8E8570" },
        // ---- 花火
        { "金火花", "#0A0806", "#FFD070", "#9C8450" },
        { "银火花", "#0A0A0C", "#E8F0F8", "#8A96A0" },
        { "红牡丹", "#0C0608", "#FF5C6C", "#A04E58" },
        { "蓝烟火", "#06080E", "#5CA8FF", "#4A6E9C" },
        { "绿柳",  "#060C08", "#6CFF9C", "#4C9C6E" },
        { "紫冠",  "#0A0610", "#B86CFF", "#7A5AA0" },
        { "金雨",  "#0C0A06", "#FFC24E", "#9E7E48" },
        { "双色环", "#08060C", "#FF7AD8", "#9E6E96" },
        { "银冠菊", "#0A0A0A", "#C8D8E8", "#7E8C9C" },
        { "橙爆",  "#0E0806", "#FF8A3C", "#A06244" },
        { "青爆",  "#06090C", "#4FF0E0", "#3E9690" },
        { "夜幕金", "#0E0C08", "#E0B868", "#8E7C54" },
        // ---- 电子
        { "终端",  "#0A0E0C", "#4FFFB0", "#3E9C74" },
        { "数据流", "#080C10", "#4FD8FF", "#3E7E9C" },
        { "主板",  "#0C0E10", "#8FD05C", "#5E8444" },
        { "芯片",  "#0E1012", "#B0C8D8", "#6E7E8C" },
        { "光缆",  "#080A10", "#FF6AD0", "#9C5290" },
        { "采样",  "#0A0C0E", "#D8E0E8", "#7A8590" },
        { "屏显",  "#06080A", "#E8FF6A", "#8E9C4A" },
        { "矩阵",  "#060C08", "#3CFF7C", "#2E9C5A" },
        { "电压",  "#0C0808", "#FF5A5A", "#9C4E4E" },
        { "硅灰",  "#141618", "#C8D4DC", "#7E8A94" },
        { "云端",  "#0A1016", "#8FC8E8", "#5E8098" },
        { "二进制", "#080A0C", "#9AA8B4", "#66727E" },
        // ---- 奶咖
        { "拿铁",  "#EFE6DA", "#4A382A", "#8E7A66" },
        { "卡布",  "#E8D8C8", "#463222", "#8A7460" },
        { "摩卡",  "#E0CDBC", "#3E2A1E", "#86705C" },
        { "澳白",  "#F6F0E8", "#3A3028", "#8E8478" },
        { "焦糖奶", "#EEDCC8", "#5A3E24", "#967A5E" },
        { "抹茶奶", "#E8F0DC", "#34421E", "#74805A" },
        { "草莓奶", "#FBE4E8", "#6B2A38", "#A47280" },
        { "豆乳",  "#F4F0E2", "#3E3A28", "#8A8470" },
        { "黑糖",  "#E6D6C4", "#402C1C", "#8A7160" },
        { "燕麦奶", "#F2EAD8", "#463C28", "#8E8470" },
        { "可可奶", "#EADCCE", "#3C281A", "#83705F" },
        { "冷萃",  "#DCD0C4", "#33261C", "#7C6E62" },
        // ---- 夜店
        { "紫灯",  "#0C0612", "#C46AFF", "#7E549C" },
        { "蓝灯",  "#060A14", "#5AA8FF", "#44709C" },
        { "红灯",  "#12060A", "#FF5A7A", "#9C4E66" },
        { "绿灯",  "#060E0A", "#5AFFA0", "#3E9C6E" },
        { "粉灯",  "#10060C", "#FF6AC0", "#9C528A" },
        { "橙灯",  "#120A06", "#FF8A4E", "#9C6448" },
        { "冷白灯", "#0A0C10", "#E6F0FF", "#8896A8" },
        { "激光",  "#08060E", "#7C5CFF", "#5A4A9C" },
        { "烟雾紫", "#161018", "#B08CC8", "#74688A" },
        { "混色",  "#0A0810", "#9C7CFF", "#6A5A9C" },
        { "低音",  "#0C0808", "#C86A6A", "#7C5254" },
        { "闭店",  "#121212", "#A8A8A8", "#6E6E6E" },
        // ---- 灰阶
        { "铅灰",  "#2A2C2E", "#F2F4F5", "#A6AAAD" },
        { "石灰",  "#34363A", "#EDEFF1", "#A2A6AA" },
        { "水泥",  "#3E4043", "#F0F2F4", "#AAADB0" },
        { "雾灰",  "#4A4C4F", "#F6F8F9", "#B4B7BA" },
        { "烟灰",  "#222426", "#E8EAEC", "#9A9EA1" },
        { "炭灰",  "#18191B", "#F4F6F7", "#96999C" },
        { "银灰",  "#C9CCCF", "#1A1C1E", "#5E6164" },
        { "月灰",  "#DDE0E2", "#17191B", "#64676A" },
        { "冷灰",  "#262A2E", "#E4EAEE", "#98A0A6" },
        { "暖灰",  "#2E2B28", "#F4F1EE", "#A8A29C" },
        { "墨灰",  "#101112", "#E0E3E5", "#8A8E91" },
        { "纸灰",  "#EDEEEF", "#141618", "#6A6E71" },
        { "石墨",  "#1A1C1E", "#F0F2F4", "#9A9EA2" },
        { "石英",  "#D5D8DA", "#141618", "#5E6265" },
        { "铅白",  "#E2E4E6", "#1C1E20", "#6C7074" },
        { "玄武",  "#141516", "#DCDEE0", "#8A8E92" },
        { "霜灰",  "#E8EBED", "#202428", "#767E84" },
        { "铁灰",  "#2E3134", "#ECEFF1", "#A4A8AB" },
        { "砂灰",  "#3A3733", "#F2EFEC", "#ABA5A0" },
        { "雾白",  "#F5F6F7", "#22262A", "#7E858B" },
        { "深灰",  "#202224", "#E6E9EB", "#949A9E" },
        { "中灰",  "#565A5D", "#F8FAFB", "#C0C4C7" },
        { "焦灰",  "#0C0D0E", "#C8CCD0", "#85898D" },
        { "雪灰",  "#EFF1F2", "#16191C", "#70767C" },
        // ---- 精选（14 套）
        { "晨光",  "#12161C", "#FFD9A8", "#9C8C78" },
        { "午夜绿", "#06120E", "#7FF0B0", "#4E8A6E" },
        { "雪夜",  "#EDF1F6", "#1A2430", "#74849A" },
        { "熔金",  "#150C06", "#FFB860", "#A07440" },
        { "冷焰",  "#08101C", "#7FD8FF", "#4E7E9A" },
        { "檀木",  "#1A120C", "#D8A878", "#96785C" },
        { "青柠气泡", "#0A1A12", "#B8F070", "#78A05E" },
        { "沙丘",  "#1E1A12", "#F0DCB0", "#A0937A" },
        { "磁暴",  "#0A0618", "#9A7CFF", "#6E5EA6" },
        { "薄雾",  "#E7EDF0", "#2A3A44", "#7A8C96" },
        { "深井",  "#081A1E", "#6FE0E8", "#46888E" },
        { "落霞",  "#2A1414", "#FF9C7A", "#A87A62" },
        { "夜鹰",  "#0C1014", "#B4C8D8", "#748494" },
        { "蜜",    "#1C1608", "#FFD86A", "#9C8A50" },
        // ---- 典藏（52 套）
        { "墨玉",  "#101412", "#8CE8B0", "#6E8A78" },
        { "玄青",  "#0C1216", "#7CC8E8", "#5E7E8C" },
        { "黛紫",  "#140E1E", "#C9A8FF", "#8674A6" },
        { "苍灰",  "#24282B", "#E4E9EC", "#98A0A6" },
        { "炭黑",  "#151719", "#D8DCE0", "#888E94" },
        { "靛夜",  "#0A1024", "#7FA8FF", "#5E749E" },
        { "墨蓝",  "#081420", "#5FC8D8", "#4E7E8C" },
        { "夜梅",  "#180E14", "#F0A8BC", "#966878" },
        { "胭脂",  "#1C0E16", "#FF9CC4", "#A06E86" },
        { "茶褐",  "#1A140E", "#D8B98C", "#8E7A5E" },
        { "霜钢",  "#12181E", "#B8D4E4", "#6E8A9E" },
        { "松烟",  "#0E1610", "#8CC99C", "#5E8668" },
        { "檀橙",  "#1A0E06", "#FFC06B", "#8A6440" },
        { "焦糖褐", "#1E1208", "#E0A468", "#9C7A52" },
        { "金砂",  "#1E1A10", "#E8D08A", "#A08C60" },
        { "鎏金",  "#221A0C", "#D9B066", "#8E7650" },
        { "玫瑰铜", "#1A0E12", "#F0BE9E", "#A88874" },
        { "栗棕",  "#1B140E", "#E8C28A", "#9C825E" },
        { "蜜柑",  "#1A1206", "#FFD166", "#8E7A44" },
        { "陶土",  "#170E0A", "#E0784C", "#965E48" },
        { "夕照",  "#180C08", "#FF8C58", "#9C5E44" },
        { "南瓜",  "#1A1004", "#F59C40", "#946E3C" },
        { "奶白",  "#1C1610", "#FFE6B6", "#9C8A68" },
        { "柿红",  "#190C06", "#FFA25A", "#9A623E" },
        { "森苔",  "#101A12", "#9CE89E", "#6E8E76" },
        { "苔绿",  "#12180C", "#B4D878", "#7A8E5C" },
        { "竹露",  "#0B1612", "#7FD9A6", "#5C8A78" },
        { "松翠",  "#0A150E", "#5FCF88", "#4C7B66" },
        { "薄荷露", "#081612", "#58E0BE", "#46877A" },
        { "橄榄风", "#14160A", "#C8D86C", "#848D52" },
        { "浅苔",  "#0F140C", "#A8D088", "#73876A" },
        { "湖青",  "#081416", "#5FCFBE", "#488882" },
        { "雨林影", "#06100A", "#4ED88B", "#3F815D" },
        { "青瓷韵", "#0D1A16", "#A8E6CE", "#699A8C" },
        { "茶岚",  "#10150C", "#9EC498", "#6C886A" },
        { "冰川青", "#0A1618", "#9EE8DE", "#649598" },
        { "靛蓝",  "#0A1422", "#6FA6FF", "#5C79A4" },
        { "冰峰",  "#0E1622", "#BFE2FF", "#7C9AB2" },
        { "星河",  "#121020", "#C8B4FF", "#7B72A2" },
        { "紫罗兰", "#100A1C", "#B08CFF", "#765FA0" },
        { "蔚蓝",  "#0A121E", "#5EC8F0", "#4E86A6" },
        { "青空",  "#0C161C", "#88D8F0", "#5F8E9E" },
        { "紫霞",  "#160E1E", "#D0A0F0", "#8A68A6" },
        { "夜航蓝", "#081018", "#7FA0D8", "#5A7296" },
        { "云白",  "#EDEFF2", "#22282E", "#7A828A" },
        { "雾灰",  "#DDE3E6", "#333C42", "#7C868C" },
        { "米杏",  "#EFE6D6", "#3A3228", "#8C8068" },
        { "浅藕",  "#EADCE0", "#44343C", "#8E747E" },
        { "雪青",  "#E4ECF0", "#2E3A44", "#74849A" },
        { "春溪",  "#DCEBE2", "#2E4438", "#6E8676" },
        { "霓粉",  "#14080E", "#FF6FAE", "#A0547E" },
        { "碧电",  "#081210", "#46F0B8", "#4E9E7E" }
    };

    // 渐变类的第二个底色（与上面最后 12 套一一对应）
    static readonly string[] grad2 = {
        "#123B4A", "#4A1A18", "#1A1030", "#6B3A18", "#0A2A2A", "#3A1A26",
        "#1C1C22", "#123020", "#2E2412", "#1E1038", "#2A3A44", "#302018",
        "#3A1E52", "#5C1A0E", "#3A1418", "#2A1A5C", "#3A2C10", "#0A2A44",
        "#2A1420", "#1A0C34", "#1A2A18", "#3A2410", "#143034", "#22303C"
    };

    // 供离屏自检取某套配色的四个值：bg、bg2、时间字色、日期字色
    public static string[] ThemeAt(int i)
    {
        return new string[] { themes[i, 1], Bg2Of(i), themes[i, 2], themes[i, 3] };
    }

    // 某个分类这一页有多少套（「动态」是虚拟分类；超一页就靠 page 翻）
    static int CatCount(int c)
    {
        if (c == dynCat) return dynNames.Length;
        if (c < 0 || c >= catSize.Length) return 0;
        int left = catSize[c] - page * perPage;
        if (left < 0) left = 0;
        return left > perPage ? perPage : left;
    }

    static int PageCount(int c)
    {
        if (c == dynCat) return 1;
        if (c < 0 || c >= catSize.Length) return 1;
        return (catSize[c] + perPage - 1) / perPage;
    }

    static string Bg2Of(int i)
    {
        const int gradCat = 13;                 // 「渐变」是第 14 个分类
        int baseIdx = catStart[gradCat];
        int last = baseIdx + catSize[gradCat];
        if (i < baseIdx || i >= last) return "";
        int k = i - baseIdx;
        if (k < grad2.Length) return grad2[k];
        // 衍生的渐变套：第二个底色换一段色相，并沿同一明暗方向拉开一点亮度
        // （暗底更暗、亮底更亮），文字反差按第一个底色算出来仍然成立
        Color a = Cfg.C(themes[i, 1]);
        double h, s, v;
        ToHsv(a, out h, out s, out v);
        double lum = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) / 255.0;
        double h2 = (h + 40 + Rnd01(gradCat, k, 7) * 40) % 360;
        double v2 = Clamp01(v + (lum < 0.5 ? 0.12 : -0.14));
        Color b = FromHsv(h2, Clamp01(s * 0.95 + 0.10), v2);
        return Cfg.Hex(b);
    }

    int cat;
    static int page;    // 当前分类翻到第几页
    int sel = -1;       // 刚点下的那套（渐变过程中也保持白框）
    Rectangle rClose, rPrev, rNext;
    Rectangle[] rCat = new Rectangle[32];
    int cardTop, doneY, hintY;
    Rectangle[] rCard = new Rectangle[16];
    Rectangle rDone;
    string hover = "";
    Bitmap bgCache;

    public ThemeLibForm(ClockForm owner)
    {
        this.owner = owner;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = owner.TopMost;
        DoubleBuffered = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        Text = "主题库";

        // 分类多了就自动加高：每行 7 个分类，卡片整体下移，窗口高度按分类里的套数算
        int catRows = (catNames.Length + 6) / 7;
        cardTop = 58 + catRows * 32 + 6;

        rClose = new Rectangle(486, 14, 20, 20);
        rPrev = new Rectangle(398, 14, 22, 22);
        rNext = new Rectangle(452, 14, 22, 22);
        for (int i = 0; i < catNames.Length; i++)
            rCat[i] = new Rectangle(34 + (i % 7) * 64, 58 + (i / 7) * 32, 58, 26);
        for (int i = 0; i < rCard.Length; i++)
            rCard[i] = new Rectangle(34 + (i % 4) * 118, cardTop + (i / 4) * 80, 110, 72);

        hits.Clear();
        hits[rClose] = "close";
        for (int i = 0; i < catNames.Length; i++) hits[rCat[i]] = "c" + i;
        for (int i = 0; i < CatCount(cat); i++) hits[rCard[i]] = "k" + i;
        hits[rDone] = "done";

        // 打开时定位到当前配色所在分类
        cat = FindCurrentCat();
        RebuildCardHits();
        ApplySize();
    }

    // 分类变化/翻页时重算卡片和翻页箭头的命中区
    void RebuildCardHits()
    {
        for (int i = 0; i < rCard.Length; i++)
        {
            if (i < CatCount(cat)) hits[rCard[i]] = "k" + i;
            else hits.Remove(rCard[i]);
        }
        SyncPagerHits();
    }

    void SyncPagerHits()
    {
        if (PageCount(cat) > 1)
        {
            if (page > 0) hits[rPrev] = "prev"; else hits.Remove(rPrev);
            if (page < PageCount(cat) - 1) hits[rNext] = "next"; else hits.Remove(rNext);
        }
        else { hits.Remove(rPrev); hits.Remove(rNext); }
    }

    int FindCurrentCat()
    {
        page = 0;
        if (Cfg.Motion != "none") return dynCat;
        int total = themes.GetLength(0);
        for (int i = 0; i < total; i++)
        {
            if (Same(Cfg.Bg, themes[i, 1]) && Same(Cfg.TimeColor, themes[i, 2]))
            {
                for (int c = 0; c < catSize.Length; c++)
                    if (i >= catStart[c] && i < catStart[c] + catSize[c])
                    {
                        page = (i - catStart[c]) / perPage;
                        return c;
                    }
                return 0;
            }
        }
        return 0;
    }

    static bool Same(string a, string b) { return string.Compare(a, b, true) == 0; }

    // 动态卡片：配色跟当前这套完全一样，只预览动态效果
    void DrawDynCard(Graphics g, int k)
    {
        Rectangle r = rCard[k];
        Color bg = Cfg.C(Cfg.Bg);
        Color tc = Cfg.C(Cfg.TimeColor);
        Color dc = Cfg.C(Cfg.DateColor);
        bool hot = hover == "k" + k;
        string kd = dynKinds[k];
        bool cur = kd == "clear" ? Cfg.ClearBg : (Cfg.Motion == dynKinds[k]);

        using (var p = Round(r, 9))
        {
            if (kd == "clear")
            {
                // 透明卡：用棋盘格表示“这里是透的”
                GraphicsState cs = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                using (var b = new SolidBrush(Color.FromArgb(214, 236, 241))) g.FillRectangle(b, r);
                using (var b = new SolidBrush(Color.FromArgb(199, 219, 226)))
                    for (int yy = 0; yy < r.Height; yy += 12)
                        for (int xx = ((yy / 12) % 2) * 12; xx < r.Width; xx += 24)
                            g.FillRectangle(b, r.X + xx, r.Y + yy, 12, 12);
                g.Restore(cs);
            }
            else if (Cfg.Metal) MetalPaint.Fill(g, p, r, MetalPaint.Plate(bg, tc), Cfg.MetalStyle, 0.5f);
            else if (string.IsNullOrEmpty(Cfg.Bg2))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
            }
            else
            {
                using (var b = new LinearGradientBrush(r, bg, Cfg.C(Cfg.Bg2), 55f)) g.FillPath(b, p);
            }

            // 卡片里画一眼能看懂的示意，多效果就叠着画
            GraphicsState st = g.Save();
            g.SetClip(p, CombineMode.Intersect);
            if (kd.IndexOf("fog") >= 0)
            {
                Color c = BlendC(tc, Color.White, 0.6f);
                for (int i = 0; i < 3; i++)
                    using (var b = new SolidBrush(Color.FromArgb(34 - i * 8, c)))
                        g.FillEllipse(b, r.X + 30 + i * 26, r.Y + 34 + i * 7, 58, 30);
            }
            if (kd.IndexOf("rain") >= 0)
            {
                Color c = BlendC(tc, Color.White, 0.72f);
                for (int i = 0; i < 12; i++)
                {
                    float x = r.X + 8 + (i * 9) % 96;
                    float y = r.Y + 16 + (i * 13) % 46;
                    using (var pen = new Pen(Color.FromArgb(70, c), 1.2f))
                        g.DrawLine(pen, x, y, x - 4, y + 11);
                }
            }
            if (kd.IndexOf("sun") >= 0)
            {
                Color warm = BlendC(tc, Color.FromArgb(255, 226, 158), 0.6f);
                for (int i = 4; i >= 1; i--)
                    using (var b = new SolidBrush(Color.FromArgb(12 + i * 8, warm)))
                        g.FillEllipse(b, r.X + 78 - i * 12, r.Y + 22 - i * 12, i * 24, i * 24);
                using (var pen = new Pen(Color.FromArgb(44, warm), 5f))
                    for (int i = 0; i < 5; i++)
                    {
                        double ang = 2.2 + (i - 2) * 0.12;
                        g.DrawLine(pen, r.X + 78, r.Y + 22,
                            r.X + 78 + (float)Math.Cos(ang) * 40, r.Y + 22 + (float)Math.Sin(ang) * 40);
                    }
            }
            if (kd.IndexOf("lock") >= 0)
            {
                Color w = BlendC(tc, Color.White, 0.8f);
                // 整卡压暗 + 四边暗角，做出待机锁屏的暗场
                using (var b = new SolidBrush(Color.FromArgb(46, 0, 0, 0))) g.FillRectangle(b, r);
                using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width, 26),
                          Color.FromArgb(56, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90f))
                    g.FillRectangle(b, r.X, r.Y, r.Width, 26);
                using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Bottom - 22, r.Width, 22),
                          Color.FromArgb(0, 0, 0, 0), Color.FromArgb(56, 0, 0, 0), 90f))
                    g.FillRectangle(b, r.X, r.Bottom - 22, r.Width, 22);
                // 柔光斜扫
                using (var p2 = new GraphicsPath())
                {
                    p2.AddPolygon(new PointF[] {
                        new PointF(r.X + 30, r.Y), new PointF(r.X + 56, r.Y),
                        new PointF(r.X + 44, r.Bottom), new PointF(r.X + 18, r.Bottom) });
                    using (var b = new SolidBrush(Color.FromArgb(34, w))) g.FillPath(b, p2);
                }
                // 小锁图标
                using (var pen = new Pen(Color.FromArgb(150, w), 1.6f))
                {
                    g.DrawArc(pen, r.X + 77, r.Y + 30, 13, 13, 180, 180);
                    g.DrawRectangle(pen, r.X + 75, r.Y + 36, 17, 12);
                }
            }
            if (kd.IndexOf("bow") >= 0)
            {
                // 彩虹：右上角一条小色环当标记，真正的彩虹留到字上（下面单独用彩虹刷画）
                float sat = kd == "bow2" ? 1.0f : (kd == "bow3" ? 0.40f : 0.84f);
                float lit = kd == "bow2" ? 0.60f : (kd == "bow3" ? 0.76f : 0.62f);
                const int NB = 10;
                var cs = new Color[NB + 1];
                var ps = new float[NB + 1];
                for (int i = 0; i <= NB; i++)
                {
                    cs[i] = Cfg.BowHue(i / (float)NB, sat, lit);
                    ps[i] = i / (float)NB;
                }
                var band = new Rectangle(r.Right - 48, r.Y + 9, 38, 6);
                using (var gb = new LinearGradientBrush(band, cs[0], cs[NB], 0f))
                {
                    gb.InterpolationColors = Cfg.Blend(cs, ps);
                    g.FillRectangle(gb, band);
                }
            }
            g.Restore(st);

            if (cur) using (var pen = new Pen(Color.FromArgb(240, 252, 253, 255), 2f)) g.DrawPath(pen, p);
            else using (var pen = new Pen(Color.FromArgb(hot ? 150 : 46, 255, 255, 255), hot ? 2f : 1f))
                    g.DrawPath(pen, p);
        }

        bool bowCard = kd.IndexOf("bow") >= 0;
        Color inkT = kd == "clear" ? Color.FromArgb(40, 46, 56) : (bowCard ? Color.FromArgb(255, 251, 253, 255) : tc);
        Color inkD = kd == "clear" ? Color.FromArgb(92, 102, 116) : (bowCard ? Color.FromArgb(228, 233, 238, 244) : dc);

        using (var f = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(inkD))
            g.DrawString(dynNames[k], f, b, r.X + 10, r.Y + 7);

        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (var f = new Font("Bahnschrift", 17f, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            if (bowCard)
            {
                // 缩略图上也让「12:34」自己带上色环，跟小窗里的样子对得上
                float sat = kd == "bow2" ? 1.0f : (kd == "bow3" ? 0.40f : 0.84f);
                float lit = kd == "bow2" ? 0.60f : (kd == "bow3" ? 0.76f : 0.62f);
                const int NB = 10;
                var cs = new Color[NB + 1];
                var ps = new float[NB + 1];
                for (int i = 0; i <= NB; i++)
                {
                    cs[i] = Cfg.BowHue(i / (float)NB, sat, lit);
                    ps[i] = i / (float)NB;
                }
                var tr = new Rectangle(r.X + 8, r.Y + 20, 86, 22);
                using (var gb = new LinearGradientBrush(tr, cs[0], cs[NB], 0f))
                {
                    gb.InterpolationColors = Cfg.Blend(cs, ps);
                    g.DrawString("12:34", f, gb, r.X + 10, r.Y + 22);
                }
            }
            else
                using (var b = new SolidBrush(inkT))
                    g.DrawString("12:34", f, b, r.X + 10, r.Y + 22);
        }
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var f = new Font("Microsoft YaHei UI", 7.2f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(inkD))
            g.DrawString(cur ? "正在使用" : "点一下启用", f, b, r.X + 10, r.Y + 52);
    }

    static Color BlendC(Color a, Color b, float k)
    {
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * k),
            (int)(a.R + (b.R - a.R) * k),
            (int)(a.G + (b.G - a.G) * k),
            (int)(a.B + (b.B - a.B) * k));
    }

    Point L(Point p) { return new Point((int)(p.X / UI), (int)(p.Y / UI)); }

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

    // 分类里套数少（动态/精选）就自动收矮窗口，不留大片空白
    void ApplySize()
    {
        int rows = (CatCount(cat) + 3) / 4;
        if (rows < 1) rows = 1;
        int gridBottom = cardTop + rows * 80 - 8;
        doneY = gridBottom + 14;
        hintY = doneY + 32;

        // 页面不满三行时，完成按钮靠右，左边那行留给说明文字，互不压
        bool compact = rows < 3;
        ClientSize = new Size((int)(520 * UI), (int)((doneY + 52) * UI));
        rDone = compact ? new Rectangle(310, doneY, 96, 30) : new Rectangle(212, doneY, 96, 30);
        hits[rDone] = "done";
        bgCache = null;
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

        DrawText(g, "主题库", 24, 16, 14f, Color.FromArgb(240, 246, 251), true);
        DrawText(g, TotalThemes() + " 套配色 + " + dynNames.Length + " 套动态 · 点一下立即换上", 24, 38, 8.6f,
                 Color.FromArgb(162, 183, 197), false);
        DrawChip(g, rClose, "✕", false, hover == "close", 9f);

        // 分页：一类超过 12 套时，标题右边出箭头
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

        for (int i = 0; i < catNames.Length; i++)
            DrawChip(g, rCat[i], catNames[i], cat == i, hover == "c" + i, 8.6f);

        int baseIdx = catStart[cat] + page * perPage;
        for (int i = 0; i < CatCount(cat); i++)
        {
            if (cat == dynCat) DrawDynCard(g, i);
            else DrawCard(g, baseIdx + i, i);
        }

        // 这一页不满或用分页时，把说明放在完成按钮左边，避免大片空白
        int cnt = CatCount(cat);
        if (cnt < perPage)
        {
            string tip;
            if (cat == dynCat) tip = "动态 · 配色不变，只让背景动";
            else if (pc > 1) tip = catNames[cat] + " · 第 " + (page + 1) + "/" + pc + " 页，共 " + catSize[cat] + " 套";
            else tip = catNames[cat] + " · " + catSize[cat] + " 套手工调配，其余每页 12 套";
            DrawText(g, tip, 34, doneY + 11, 8.2f, Color.FromArgb(148, 170, 188), false);
        }

        DrawChip(g, rDone, "完成", true, hover == "done", 9.5f);

        // 底部提示
        DrawText(g, "白框 = 当前正在用的配色", 24, hintY, 7.8f, Color.FromArgb(140, 162, 178), false);
    }

    void DrawCard(Graphics g, int i, int slot)
    {
        Rectangle r = rCard[slot];
        Color bg = Cfg.C(themes[i, 1]);
        string bg2 = Bg2Of(i);
        Color tc = Cfg.C(themes[i, 2]);
        Color dc = Cfg.C(themes[i, 3]);
        bool cur = sel >= 0 ? sel == i
                   : (Same(Cfg.Bg, themes[i, 1]) && Same(Cfg.TimeColor, themes[i, 2])
                      && Same(Cfg.DateColor, themes[i, 3]));
        bool hot = hover == "k" + slot;

        using (var p = Round(r, 9))
        {
            if (cat == 15)
            {
                // 金属分类：卡片预览也用同一套金属工艺，跟小窗保持一致
                MetalPaint.Fill(g, p, r, MetalPaint.Plate(bg, tc), Cfg.MetalStyle, 0.5f);
            }
            else if (bg2 == "")
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, p);
            }
            else
            {
                using (var b = new LinearGradientBrush(r, bg, Cfg.C(bg2), 55f)) g.FillPath(b, p);
            }
            if (cur)
            {
                using (var pen = new Pen(Color.FromArgb(240, 252, 253, 255), 2f)) g.DrawPath(pen, p);
            }
            else
            {
                using (var pen = new Pen(Color.FromArgb(hot ? 150 : 46, 255, 255, 255), hot ? 2f : 1f))
                    g.DrawPath(pen, p);
            }
        }

        using (var f = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(dc))
            g.DrawString(themes[i, 0], f, b, r.X + 10, r.Y + 7);

        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (var f = new Font("Bahnschrift", 17f, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(tc))
            g.DrawString("12:34", f, b, r.X + 10, r.Y + 22);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var f = new Font("Microsoft YaHei UI", 7.2f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(dc))
            g.DrawString("周一 12-14", f, b, r.X + 10, r.Y + 52);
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
            g.DrawString(label, f, b, r, fmt);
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
        if (e.Button == MouseButtons.Left && L(e.Location).Y < 56 && Hit(L(e.Location)) == "")
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        DoClick(Hit(L(e.Location)));
    }

    void DoClick(string h)
    {
        if (h == "") return;
        if (h == "close" || h == "done") { Close(); return; }
        if (h == "prev" || h == "next")
        {
            int np = page + (h == "next" ? 1 : -1);
            if (np >= 0 && np < PageCount(cat)) { page = np; RebuildCardHits(); ApplySize(); Invalidate(); }
            return;
        }
        if (h.StartsWith("c")) { cat = int.Parse(h.Substring(1)); page = 0; RebuildCardHits(); ApplySize(); Invalidate(); return; }
        if (h.StartsWith("k"))
        {
            int k = int.Parse(h.Substring(1));
            if (cat == dynCat)
            {
                // 动态分类：配色一个字都不改，只切换背景动效
                if (k >= 0 && k < dynKinds.Length)
                {
                    if (dynKinds[k] == "clear")
                    {
                        // 透明卡：只切背景透不透明，动效和配色都不动
                        Cfg.ClearBg = !Cfg.ClearBg;
                    }
                    else
                    {
                        // 再点一次同一个组合就关掉；否则按卡片的组合设置（可以和别的效果叠加）
                        Cfg.Motion = (Cfg.Motion == dynKinds[k]) ? "none" : dynKinds[k];
                    }
                    Cfg.Save();
                    owner.RefreshLayout();
                    Invalidate();
                }
                return;
            }
            int i = catStart[cat] + page * perPage + k;
            if (i >= 0 && i < themes.GetLength(0))
            {
                sel = i;
                bool metal = cat == 15;                  // 只有「金属」分类带金属质感
                owner.ApplyTheme(themes[i, 1], Bg2Of(i), themes[i, 2], themes[i, 3], metal);
                Invalidate();
            }
        }
    }

    // 离屏自检：所有分类、所有页、每张卡逐个"点"一遍，看命中区和换色目标对不对
    public string __ClickAllThemes()
    {
        var sb = new System.Text.StringBuilder();
        string kb = Cfg.Bg, kb2 = Cfg.Bg2, kt = Cfg.TimeColor, kd = Cfg.DateColor;
        int ok = 0, bad = 0, miss = 0, pages = 0;
        for (int c = 0; c < catNames.Length - 1; c++)
        {
            for (int p = 0; p < PageCount(c); p++)
            {
                __SetCatPage(c, p);
                pages++;
                int n = CatCount(c);
                for (int k = 0; k < n; k++)
                {
                    string h = Hit(Center(rCard[k]));
                    if (h != "k" + k) { miss++; sb.Append("MISS c").Append(c).Append("p").Append(p).Append("k").Append(k).Append(" "); }
                    int i = catStart[c] + p * perPage + k;
                    DoClick(h);
                    if (!Same(owner.__PendingBg, themes[i, 1]) || !Same(owner.__PendingTc, themes[i, 2])
                        || !Same(owner.__PendingDc, themes[i, 3]))
                    { bad++; sb.Append("BAD c").Append(c).Append("p").Append(p).Append("k").Append(k).Append(" "); }
                    else ok++;
                }
            }
        }
        Cfg.Bg = kb; Cfg.Bg2 = kb2; Cfg.TimeColor = kt; Cfg.DateColor = kd;
        __SetCatPage(0, 0);
        return sb.ToString() + "themes=" + themes.GetLength(0) + " pages=" + pages +
               " ok=" + ok + " bad=" + bad + " miss=" + miss;
    }

    public void __SetCatPage(int i, int p)
    {
        if (i < 0 || i >= catNames.Length) return;
        cat = i;
        page = (p >= 0 && p < PageCount(i)) ? p : 0;
        RebuildCardHits();
        ApplySize();
    }

    public void __SetCat(int i) { __SetCatPage(i, 0); }
    public void __ClickKey(string key) { DoClick(Hit(Center(RectOf(key)))); }

    Rectangle RectOf(string key)
    {
        if (key == "close") return rClose;
        if (key == "done") return rDone;
        if (key.StartsWith("c")) return rCat[int.Parse(key.Substring(1))];
        if (key.StartsWith("k")) return rCard[int.Parse(key.Substring(1))];
        return Rectangle.Empty;
    }

    static Point Center(Rectangle r) { return new Point(r.X + r.Width / 2, r.Y + r.Height / 2); }

    public string __Probe()
    {
        var sb = new System.Text.StringBuilder();
        int miss = 0;
        for (int c = 0; c < catNames.Length; c++)
        {
            cat = c;
            RebuildCardHits();
            int n = CatCount(c);
            for (int k = 0; k < n; k++)
            {
                string h = Hit(Center(rCard[k]));
                if (h != "k" + k) { miss++; sb.Append("MISS c").Append(c).Append("k").Append(k).Append("=").Append(h).Append(" "); }
            }
            string hc = Hit(Center(rCat[c]));
            if (hc != "c" + c) { miss++; sb.Append("MISS cat").Append(c).Append("=").Append(hc).Append(" "); }
        }
        cat = 0;
        RebuildCardHits();
        ApplySize();
        sb.Append("cats=").Append(catNames.Length)
          .Append(" themes=").Append(themes.GetLength(0))
          .Append(" lastCat=").Append(CatCount(catNames.Length - 2))
          .Append(" miss=").Append(miss);
        sb.Append(" | close=").Append(Hit(Center(rClose))).Append(" done=").Append(Hit(Center(rDone)));
        sb.Append(" | 卡片底=").Append(rCard[11].Bottom).Append(" 完成底=").Append(rDone.Bottom);
        return sb.ToString();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }
}
