using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace HalcyonDesktop
{
    static class Theme
    {
        // 外观偏好：light 浅色（默认）/ default 深蓝灰 / dark 深色 / system 跟随系统
        public static string Preference = "light";
        public static string Current = "light"; // 实际生效：light / default / dark
        // 强调色偏好：blue 蓝色（默认）/ cyan 青色 / pink 粉色 / gpt 雾紫 / claude 暖橙 / gemini 鸢紫 / deepseek 藏蓝
        // 只改“亮起来”的强调色及随强调色染色的表面，不改界面明暗底子；一律用原值加透明度
        public static string AccentPreference = "blue";
        public static event Action Changed;

        public static Color WinBg, SideBg, SideSel, SideSelLine, SideHover;
        public static Color TextPri, TextSec, TextTer;
        public static Color Accent, AccentHover, AccentInk, AccentLine, AccentSoft, AccentDown, OnAccent;
        public static Color UserBubble, UserBubbleLine, UserText, BotBubble, BotBubbleLine;
        public static Color LineCol, InputBg, InputLine, InputDeep, CardBg, CardBorder;
        public static Color Thumb, ThumbHover, Track;
        public static Color PillBg, PillHover, PillBorder, PillHoverBorder;
        public static Color MenuBg, MenuBorder, MenuSelBg, MenuHoverBg, MenuShadow;
        public static Color NavSelBg, NavHoverBg, CloseHoverBg;
        public static Color OverlayBase, OverlayMask, PanelBg, PanelBorder, Shadow;
        public static Color Divider, Divider2, IndentLine;
        public static Color ThinkLine, ThinkBodyLine, ThinkText, ThinkBodyText, StepText;
        public static Color TableHeadBg, TableLine, MsgText;
        public static Color Ok, Warn, Danger, DangerHover, ErrorText;
        public static Color BtnDisabledBg, BtnDisabledFg, BtnBusyBg;
        public static Color ToggleOff, ToggleOffHover, ToggleKnobOff;
        public static Color HeaderChipBg, PopupBg, PopupBorder;
        public static Color TitleBtnBg, TitleBtnHover, CloseHoverRed, TitleIcon;

        static Theme()
        {
            LoadDefault();
            try
            {
                string pref = LoadPreference();
                Preference = pref;
                Current = Resolve(pref);
                AccentPreference = LoadAccentPreference();
                ApplyPalette(Current);
            }
            catch { }
        }

        public static bool IsLight { get { return Current == "light"; } }

        private static string SettingsFile()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui-settings.json");
        }

        public static string LoadPreference()
        {
            try
            {
                string p = SettingsFile();
                if (!File.Exists(p)) return "light";
                var js = new JavaScriptSerializer();
                var d = js.DeserializeObject(File.ReadAllText(p, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null || !d.ContainsKey("appearance")) return "light";
                string s = d["appearance"] as string;
                if (s == "light" || s == "dark" || s == "system" || s == "default") return s;
                return "light";
            }
            catch { return "light"; }
        }

        private static void SavePreference(string pref)
        {
            try
            {
                string p = SettingsFile();
                var js = new JavaScriptSerializer();
                Dictionary<string, object> d = null;
                if (File.Exists(p))
                {
                    try { d = js.DeserializeObject(File.ReadAllText(p, Encoding.UTF8)) as Dictionary<string, object>; } catch { }
                }
                if (d == null) d = new Dictionary<string, object>();
                d["appearance"] = pref;
                File.WriteAllText(p, js.Serialize(d), new UTF8Encoding(false));
            }
            catch { }
        }

        public static bool IsAccentId(string s)
        {
            return s == "blue" || s == "gpt" || s == "claude" || s == "gemini" || s == "deepseek" || s == "cyan" || s == "pink";
        }

        public static string LoadAccentPreference()
        {
            try
            {
                string p = SettingsFile();
                if (!File.Exists(p)) return "blue";
                var js = new JavaScriptSerializer();
                var d = js.DeserializeObject(File.ReadAllText(p, Encoding.UTF8)) as Dictionary<string, object>;
                if (d == null || !d.ContainsKey("accent")) return "blue";
                string s = d["accent"] as string;
                if (IsAccentId(s)) return s;
                return "blue";
            }
            catch { return "blue"; }
        }

        private static void SaveAccentPreference(string id)
        {
            try
            {
                string p = SettingsFile();
                var js = new JavaScriptSerializer();
                Dictionary<string, object> d = null;
                if (File.Exists(p))
                {
                    try { d = js.DeserializeObject(File.ReadAllText(p, Encoding.UTF8)) as Dictionary<string, object>; } catch { }
                }
                if (d == null) d = new Dictionary<string, object>();
                d["accent"] = id;
                File.WriteAllText(p, js.Serialize(d), new UTF8Encoding(false));
            }
            catch { }
        }

        // 各档强调色的原值（唯一的颜色来源；其余档位全靠透明度拉开层次，不再另算变体色）
        public static Color AccentBase(string id)
        {
            switch (id)
            {
                case "gpt": return C(211, 203, 226);      // #D3CBE2 淡紫
                case "claude": return C(226, 135, 88);    // #E28758 橙色
                case "gemini": return C(191, 158, 243);   // #BF9EF3 紫色
                case "deepseek": return C(68, 80, 130);   // #445082 藏蓝
                case "cyan": return C(14, 143, 160);      // #0E8FA0 青色
                case "pink": return C(214, 86, 142);      // #D6568E 粉色
                default: return C(77, 107, 254);          // #4D6BFE 蓝色
            }
        }

        public static Color WithAlphaPub(Color c, float k) { return WithAlpha(c, k); }

        private static Color WithAlpha(Color c, float k)
        {
            int al = (int)Math.Round(255 * Math.Max(0f, Math.Min(1f, k)));
            return Color.FromArgb(al, c.R, c.G, c.B);
        }

        // 设置面板里各档强调色的预览色点（与当前外观无关，取主色）
        public static Color AccentSwatch(string id)
        {
            return AccentBase(id);
        }

        // Windows 应用浅色模式（设置 → 个性化 → 颜色 → 选择默认应用模式）
        public static bool SystemPrefersLight()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v is int) return (int)v != 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static string Resolve(string pref)
        {
            if (pref == "light" || pref == "default" || pref == "dark") return pref;
            if (pref == "system") return SystemPrefersLight() ? "light" : "dark";
            return "light";
        }

        public static void Apply(string pref, bool persist)
        {
            if (pref != "light" && pref != "dark" && pref != "system" && pref != "default") pref = "light";
            Preference = pref;
            string eff = Resolve(pref);
            bool same = eff == Current;
            Current = eff;
            ApplyPalette(eff);
            if (persist) SavePreference(pref);
            if (!same && Changed != null) Changed();
        }

        public static void ApplyPalette(string name)
        {
            if (name == "light") LoadLight();
            else if (name == "dark") LoadDark();
            else LoadDefault();
            ApplyAccentScheme(AccentPreference);
        }

        // 切换强调色：重新铺底再套用强调色，并通知所有页面重绘
        public static void SetAccent(string id, bool persist)
        {
            if (!IsAccentId(id)) id = "blue";
            AccentPreference = id;
            if (persist) SaveAccentPreference(id);
            ApplyPalette(Current);
            if (Changed != null) Changed();
        }

        // 在三套外观的底子上叠加强调色：只改强调色本身与随强调色染色的表面（选中态、气泡等），
        // 文字明暗、背景层级、边框灰阶全部沿用原外观。强调色一律用原值加透明度，深浅主题各一套档位。
        private static void ApplyAccentScheme(string id)
        {
            if (!IsAccentId(id)) return;
            bool light = Current == "light";
            Color a = AccentBase(id);
            Accent = a;
            AccentHover = WithAlpha(a, light ? 0.88f : 0.92f);
            AccentDown = WithAlpha(a, light ? 0.76f : 0.84f);
            AccentInk = a;
            AccentLine = WithAlpha(a, light ? 0.42f : 0.50f);
            AccentSoft = WithAlpha(a, light ? 0.27f : 0.34f);
            OnAccent = Color.White;
            SideSel = WithAlpha(a, light ? 0.12f : 0.17f);
            SideSelLine = WithAlpha(a, light ? 0.32f : 0.42f);
            UserBubble = WithAlpha(a, light ? 0.12f : 0.15f);
            UserBubbleLine = WithAlpha(a, light ? 0.27f : 0.30f);
            MenuSelBg = WithAlpha(a, light ? 0.12f : 0.20f);
            BtnBusyBg = WithAlpha(a, light ? 0.55f : 0.62f);
        }

        private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        private static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }

        private static void LoadDefault()
        {
            WinBg = C(23, 24, 27); SideBg = C(27, 29, 33); SideSel = C(34, 42, 74); SideSelLine = C(54, 67, 122); SideHover = C(33, 36, 42);
            TextPri = C(238, 240, 244); TextSec = C(154, 161, 173); TextTer = C(108, 114, 128);
            Accent = C(77, 107, 254); AccentHover = C(100, 124, 255); AccentInk = C(169, 184, 255);
            AccentLine = C(72, 94, 190); AccentSoft = C(92, 77, 107, 254); AccentDown = C(62, 86, 214); OnAccent = Color.White;
            UserBubble = C(42, 51, 80); UserBubbleLine = C(58, 70, 120); UserText = C(238, 241, 247);
            BotBubble = C(32, 35, 41); BotBubbleLine = C(43, 47, 56);
            LineCol = C(43, 46, 54); InputBg = C(30, 32, 38); InputLine = C(46, 50, 58); InputDeep = C(20, 22, 27);
            CardBg = C(30, 32, 37); CardBorder = C(43, 46, 54);
            Thumb = C(58, 63, 74); ThumbHover = C(89, 96, 110); Track = C(23, 24, 27);
            PillBg = C(38, 41, 48); PillHover = C(45, 49, 58); PillBorder = C(54, 58, 68); PillHoverBorder = C(68, 74, 90);
            MenuBg = C(38, 41, 48); MenuBorder = C(62, 66, 78); MenuSelBg = C(38, 48, 86); MenuHoverBg = C(47, 51, 61); MenuShadow = C(55, 0, 0, 0);
            NavSelBg = C(42, 46, 55); NavHoverBg = C(33, 36, 42); CloseHoverBg = C(46, 50, 59);
            OverlayBase = C(15, 16, 19); OverlayMask = C(122, 0, 0, 0); PanelBg = C(30, 32, 37); PanelBorder = C(52, 56, 66); Shadow = C(11, 0, 0, 0);
            Divider = C(45, 48, 56); Divider2 = C(34, 37, 43); IndentLine = C(48, 52, 62);
            ThinkLine = C(44, 48, 58); ThinkBodyLine = C(48, 53, 64); ThinkText = C(128, 136, 152); ThinkBodyText = C(150, 158, 172); StepText = C(196, 204, 218);
            TableHeadBg = C(27, 30, 37); TableLine = C(44, 48, 58); MsgText = C(230, 233, 239);
            Ok = C(92, 194, 130); Warn = C(228, 176, 84); Danger = C(220, 96, 96); DangerHover = C(232, 116, 124); ErrorText = C(229, 128, 138);
            BtnDisabledBg = C(44, 48, 57); BtnDisabledFg = C(122, 128, 140); BtnBusyBg = C(70, 88, 170);
            ToggleOff = C(44, 48, 56); ToggleOffHover = C(54, 58, 68); ToggleKnobOff = C(190, 196, 208);
            HeaderChipBg = C(30, 33, 39); PopupBg = C(24, 26, 31); PopupBorder = C(48, 53, 64);
            TitleBtnBg = C(38, 41, 48); TitleBtnHover = C(45, 48, 55); CloseHoverRed = C(226, 32, 42); TitleIcon = C(190, 196, 205);
        }

        private static void LoadDark()
        {
            WinBg = C(17, 17, 18); SideBg = C(21, 21, 23); SideSel = C(32, 34, 40); SideSelLine = C(54, 58, 68); SideHover = C(27, 27, 29);
            TextPri = C(242, 242, 244); TextSec = C(162, 162, 168); TextTer = C(114, 114, 120);
            Accent = C(77, 107, 254); AccentHover = C(100, 124, 255); AccentInk = C(169, 184, 255);
            AccentLine = C(72, 94, 190); AccentSoft = C(92, 77, 107, 254); AccentDown = C(62, 86, 214); OnAccent = Color.White;
            UserBubble = C(36, 36, 40); UserBubbleLine = C(52, 52, 58); UserText = C(242, 242, 245);
            BotBubble = C(27, 27, 29); BotBubbleLine = C(40, 40, 43);
            LineCol = C(38, 38, 41); InputBg = C(25, 25, 27); InputLine = C(42, 42, 46); InputDeep = C(15, 15, 16);
            CardBg = C(24, 24, 26); CardBorder = C(40, 40, 43);
            Thumb = C(58, 58, 62); ThumbHover = C(90, 90, 96); Track = C(17, 17, 18);
            PillBg = C(32, 32, 34); PillHover = C(40, 40, 43); PillBorder = C(48, 48, 51); PillHoverBorder = C(64, 64, 68);
            MenuBg = C(32, 32, 34); MenuBorder = C(56, 56, 60); MenuSelBg = C(36, 44, 72); MenuHoverBg = C(42, 42, 45); MenuShadow = C(55, 0, 0, 0);
            NavSelBg = C(36, 36, 39); NavHoverBg = C(27, 27, 29); CloseHoverBg = C(42, 42, 45);
            OverlayBase = C(12, 12, 13); OverlayMask = C(132, 0, 0, 0); PanelBg = C(24, 24, 26); PanelBorder = C(46, 46, 50); Shadow = C(16, 0, 0, 0);
            Divider = C(38, 38, 41); Divider2 = C(30, 30, 32); IndentLine = C(42, 42, 46);
            ThinkLine = C(38, 38, 42); ThinkBodyLine = C(40, 40, 44); ThinkText = C(128, 128, 134); ThinkBodyText = C(150, 150, 156); StepText = C(200, 200, 206);
            TableHeadBg = C(24, 24, 26); TableLine = C(38, 38, 42); MsgText = C(234, 234, 237);
            Ok = C(92, 194, 130); Warn = C(228, 176, 84); Danger = C(220, 96, 96); DangerHover = C(232, 116, 124); ErrorText = C(229, 128, 138);
            BtnDisabledBg = C(40, 40, 43); BtnDisabledFg = C(122, 122, 128); BtnBusyBg = C(70, 88, 170);
            ToggleOff = C(40, 40, 43); ToggleOffHover = C(50, 50, 53); ToggleKnobOff = C(192, 192, 198);
            HeaderChipBg = C(26, 26, 28); PopupBg = C(20, 20, 22); PopupBorder = C(44, 44, 47);
            TitleBtnBg = C(34, 34, 37); TitleBtnHover = C(42, 42, 45); CloseHoverRed = C(226, 32, 42); TitleIcon = C(190, 190, 196);
        }

        private static void LoadLight()
        {
            WinBg = C(255, 255, 255); SideBg = C(247, 247, 248); SideSel = C(232, 237, 255); SideSelLine = C(196, 207, 255); SideHover = C(238, 238, 240);
            TextPri = C(31, 31, 35); TextSec = C(102, 102, 108); TextTer = C(146, 146, 152);
            Accent = C(77, 107, 254); AccentHover = C(62, 90, 230); AccentInk = C(54, 84, 214);
            AccentLine = C(120, 140, 240); AccentSoft = C(70, 77, 107, 254); AccentDown = C(52, 78, 210); OnAccent = Color.White;
            UserBubble = C(232, 237, 255); UserBubbleLine = C(206, 215, 255); UserText = C(28, 35, 60);
            BotBubble = C(246, 246, 247); BotBubbleLine = C(228, 228, 231);
            LineCol = C(229, 229, 232); InputBg = C(255, 255, 255); InputLine = C(219, 219, 222); InputDeep = C(248, 248, 249);
            CardBg = C(255, 255, 255); CardBorder = C(229, 229, 232);
            Thumb = C(204, 204, 209); ThumbHover = C(168, 168, 176); Track = C(245, 245, 246);
            PillBg = C(244, 244, 245); PillHover = C(236, 236, 239); PillBorder = C(219, 219, 222); PillHoverBorder = C(197, 197, 204);
            MenuBg = C(255, 255, 255); MenuBorder = C(219, 219, 222); MenuSelBg = C(232, 237, 255); MenuHoverBg = C(243, 243, 245); MenuShadow = C(26, 0, 0, 0);
            NavSelBg = C(234, 234, 238); NavHoverBg = C(238, 238, 240); CloseHoverBg = C(236, 236, 239);
            OverlayBase = C(240, 240, 242); OverlayMask = C(90, 0, 0, 0); PanelBg = C(255, 255, 255); PanelBorder = C(223, 223, 228); Shadow = C(10, 0, 0, 0);
            Divider = C(233, 233, 236); Divider2 = C(233, 233, 236); IndentLine = C(217, 217, 222);
            ThinkLine = C(222, 222, 226); ThinkBodyLine = C(222, 222, 226); ThinkText = C(130, 130, 136); ThinkBodyText = C(106, 106, 112); StepText = C(60, 60, 65);
            TableHeadBg = C(247, 247, 248); TableLine = C(226, 226, 230); MsgText = C(28, 28, 32);
            Ok = C(46, 160, 100); Warn = C(196, 138, 30); Danger = C(214, 80, 80); DangerHover = C(228, 96, 104); ErrorText = C(200, 70, 80);
            BtnDisabledBg = C(232, 232, 235); BtnDisabledFg = C(160, 160, 168); BtnBusyBg = C(140, 156, 225);
            ToggleOff = C(218, 218, 222); ToggleOffHover = C(206, 206, 212); ToggleKnobOff = C(255, 255, 255);
            HeaderChipBg = C(244, 244, 245); PopupBg = C(255, 255, 255); PopupBorder = C(219, 219, 222);
            TitleBtnBg = C(236, 236, 239); TitleBtnHover = C(226, 226, 230); CloseHoverRed = C(226, 32, 42); TitleIcon = C(86, 86, 92);
        }

        // 供 WebView 页面注入用的十六进制色值
        public static string Hex(Color c)
        {
            return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2");
        }

        // 带透明度的 rgba()，给页面注入半透明的强调色档位用
        public static string Rgba(Color c)
        {
            string al = (c.A / 255f).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            return "rgba(" + c.R + "," + c.G + "," + c.B + "," + al + ")";
        }
    }

    // 品牌标记：brand/ 里的 PNG（由 brand/make-logo.cs 生成）
    // 按当前强调色在内存里做色相偏移/去饱和，原始 PNG 不动，默认蓝直接使用原图
    static class Brand
    {
        static readonly int[] PickSizes = new int[] { 16, 20, 24, 30, 32, 40, 48, 64, 72, 128, 256 };
        static int PickSize(int size) { foreach (int s in PickSizes) if (s >= size) return s; return 256; }
        static readonly Dictionary<string, Bitmap> _base = new Dictionary<string, Bitmap>();
        static readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>();
        public static Bitmap Mark(int size)
        {
            string scheme = Theme.AccentPreference ?? "blue";
            if (!Theme.IsAccentId(scheme)) scheme = "blue";
            string key = size + "|" + scheme;
            Bitmap b;
            if (_cache.TryGetValue(key, out b)) return b;
            int pick = PickSize(size);
            Bitmap src = LoadScheme(scheme, pick);
            if (src == null)
            {
                var baseBlue = LoadScheme("blue", pick);
                if (baseBlue != null) src = Recolor(baseBlue, scheme);
            }
            if (src == null) { _cache[key] = null; return null; }
            b = new Bitmap(src);
            _cache[key] = b;
            return b;
        }

        // 每个主题色各有一份自己画的图（星随主题色、水波固定蓝），找不到时才拿蓝图转色兜底
        private static Bitmap LoadScheme(string scheme, int pick)
        {
            string k = scheme + "|" + pick;
            Bitmap src;
            if (_base.TryGetValue(k, out src)) return src;
            src = null;
            try
            {
                string file = scheme == "blue" ? ("halcyon-" + pick + ".png") : ("halcyon-" + scheme + "-" + pick + ".png");
                string fp = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "brand", file);
                if (File.Exists(fp)) { using (var raw = new Bitmap(fp)) src = new Bitmap(raw); }
            }
            catch { src = null; }
            _base[k] = src;
            return src;
        }

        // 以蓝色原图为基准：紫/青/粉做色相旋转（保留星点高光与水线的层次），灰做去饱和
        private static Bitmap Recolor(Bitmap src, string scheme)
        {
            float delta = 0f, satScale = 1f;
            if (scheme == "deepseek") { delta = -4f; satScale = 0.30f; }
            else if (scheme == "claude") { delta = 150f; satScale = 0.72f; }
            else if (scheme == "gemini") { delta = 33f; satScale = 0.80f; }
            else if (scheme == "gpt") { delta = 40f; satScale = 0.34f; }
            else if (scheme == "cyan") delta = -34f;
            else if (scheme == "pink") delta = 108f;
            else return new Bitmap(src);
            int w = src.Width, h = src.Height;
            var dst = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var rect = new Rectangle(0, 0, w, h);
            var sd = src.LockBits(rect, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var dd = dst.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                int count = Math.Abs(sd.Stride) * h;
                byte[] buf = new byte[count];
                Marshal.Copy(sd.Scan0, buf, 0, count);
                for (int i = 0; i < count; i += 4)
                {
                    byte bb = buf[i], gg = buf[i + 1], rr = buf[i + 2], aa = buf[i + 3];
                    if (aa == 0) continue;
                    float r = rr / 255f, g = gg / 255f, bl = bb / 255f;
                    float mx = Math.Max(r, Math.Max(g, bl)), mn = Math.Min(r, Math.Min(g, bl));
                    float l = (mx + mn) / 2f;
                    float s = 0f, hh = 0f;
                    if (mx != mn)
                    {
                        float d = mx - mn;
                        s = l > 0.5f ? d / (2f - mx - mn) : d / (mx + mn);
                        if (mx == r) hh = (g - bl) / d + (g < bl ? 6f : 0f);
                        else if (mx == g) hh = (bl - r) / d + 2f;
                        else hh = (r - g) / d + 4f;
                        hh *= 60f;
                    }
                    s *= satScale;
                    hh = (hh + delta) % 360f;
                    if (hh < 0f) hh += 360f;
                    float c = (1f - Math.Abs(2f * l - 1f)) * s;
                    float x = c * (1f - Math.Abs((hh / 60f) % 2f - 1f));
                    float m = l - c / 2f;
                    float r2 = 0f, g2 = 0f, b2 = 0f;
                    if (hh < 60f) { r2 = c; g2 = x; }
                    else if (hh < 120f) { r2 = x; g2 = c; }
                    else if (hh < 180f) { g2 = c; b2 = x; }
                    else if (hh < 240f) { g2 = x; b2 = c; }
                    else if (hh < 300f) { r2 = x; b2 = c; }
                    else { r2 = c; b2 = x; }
                    buf[i] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round((b2 + m) * 255f)));
                    buf[i + 1] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round((g2 + m) * 255f)));
                    buf[i + 2] = (byte)Math.Max(0, Math.Min(255, (int)Math.Round((r2 + m) * 255f)));
                }
                Marshal.Copy(buf, 0, dd.Scan0, count);
            }
            finally
            {
                src.UnlockBits(sd);
                dst.UnlockBits(dd);
            }
            return dst;
        }
        public static bool Draw(Graphics g, Rectangle r)
        {
            var b = Mark(r.Width);
            if (b == null) return false;
            var old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(b, r);
            g.InterpolationMode = old;
            return true;
        }
    }

    static class Ui
    {
        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath RoundRectF(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            if (radius <= 0) { p.AddRectangle(r); return p; }
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static long NowMs() { return DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond; }

        public static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        public static float EaseOutCubic(float t)
        {
            t = Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        // 带回弹的 easeOutBack：c1 越大回弹越明显（1.7 为常用值）
        public static float EaseOutBack(float t, float c1)
        {
            t = Clamp01(t);
            float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Clamp01(t);
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        // 呼吸圆点（参考 ui-moments 的 Breath Orb）：连接中/断开/中断中时状态点柔光呼吸并轻微缩放
        public static void DrawBreathDot(Graphics g, float cx, float cy, Color col, long nowMs)
        {
            float p = (nowMs % 1800) / 1800f;
            float s = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * p)); // 0→1→0，首尾连续
            // 柔光光晕：向外晕开的同时变淡
            float hr = 4.4f + 3.2f * s;
            int ha = (int)(78f * (1f - s * 0.85f));
            if (ha > 2)
            {
                using (var hb = new SolidBrush(Color.FromArgb(ha, col)))
                    g.FillEllipse(hb, cx - hr, cy - hr, hr * 2f, hr * 2f);
            }
            // 实心点：半径 2.7 → 3.4 → 2.7 轻微呼吸
            float r = 2.7f + 0.7f * s;
            using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f);
        }

        // 消息气泡：靠边的一角收小，像贴着头像的气泡
        public static GraphicsPath BubbleRect(Rectangle r, int radius, bool tailRight)
        {
            // 四角统一圆角（不再把外侧下角收小）；tailRight 保留参数只为兼容既有调用
            var p = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // 四角星，品牌标记与空状态用
        public static GraphicsPath Sparkle(RectangleF b)
        {
            float cx = b.X + b.Width / 2f, cy = b.Y + b.Height / 2f;
            float rx = b.Width / 2f, ry = b.Height / 2f;
            float k = 0.22f;
            var p = new GraphicsPath();
            p.AddLine(cx, cy - ry, cx + rx * k, cy - ry * k);
            p.AddLine(cx + rx * k, cy - ry * k, cx + rx, cy);
            p.AddLine(cx + rx, cy, cx + rx * k, cy + ry * k);
            p.AddLine(cx + rx * k, cy + ry * k, cx, cy + ry);
            p.AddLine(cx, cy + ry, cx - rx * k, cy + ry * k);
            p.AddLine(cx - rx * k, cy + ry * k, cx - rx, cy);
            p.AddLine(cx - rx, cy, cx - rx * k, cy - ry * k);
            p.AddLine(cx - rx * k, cy - ry * k, cx, cy - ry);
            p.CloseFigure();
            return p;
        }

        public static void Invoke(Control c, Action a)
        {
            if (c == null || c.IsDisposed) return;
            try { c.BeginInvoke(a); } catch { }
        }
    }

    public class TraceStep
    {
        public string Name;
        public string Label;
        public string Category;
        public bool Ok;
        public long Ms;
        public string Detail;
        public string Action;
        public string ts;
        public string Id;       // 稳定标识（工具调用 id / 档案 call），用于记住步骤展开状态
        public string Status;   // running | ok | fail | cancelled
        public string Args;     // 展开详情：参数
        public string Output;   // 展开详情：输出/结果
        public bool Running { get { return Status == "running"; } }
    }

    // 当前回合的实时阶段（插件从执行档案 + 流式回调合成）：DSH 式动态状态行（等待响应中 / 正在读取任务输出…）
    public class LiveStatus
    {
        public string Phase;    // waiting_model | reasoning | preparing | tool | reading_output | replying
        public string Label;
        public string Detail;
        public int Round;
        public long ElapsedMs;
    }

    public class Evt
    {
        public string role;
        public string text;
        public string ts;
        public string id;
        public bool steered;
        public long thinkMs;
        public List<TraceStep> steps;
        public string reasoning;
        public List<ReasonPart> reasonParts; // 分段思考正文（含每段起始 ts），为空时回退整段 reasoning
        public string personaId;
        public string personaName;
        public List<Image> images;
        public LiveStatus liveStatus;        // 仅 __live 事件带：当前阶段与动态文案
        public string replyTs;               // 正文开始流出的时间（reply_ts）：回复原子的排序键，实时态与落盘后共用，位置不跳
        public List<ReasonPart> interimParts;  // 工具调用前流出过的正文段（interim_parts：text + 首 chunk ts），独立显示在对应工具步骤之前
        public bool interrupted;             // 被中断（停止生成/出错）的轮次：主干不落盘，插件补的进度事件带此标记
        public string interruptReason;       // 中断原因（aborted 或错误信息）
    }

    public class ReasonPart
    {
        public string text;
        public string ts;
    }

    public class SessionItem
    {
        public string Id;
        public string Name;
        public string Title;
        public string Preview;
        public string UpdatedAt;
        public string Platform;
        public override string ToString() { return string.IsNullOrEmpty(Title) ? (Name ?? Id) : Title; }
    }

    static class J
    {
        public static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object>; }
        public static string S(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null) return Convert.ToString(v);
            return "";
        }
        public static bool B(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                if (v is bool) return (bool)v;
                return Convert.ToString(v) == "true";
            }
            return false;
        }
        public static long N(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToInt64(v); } catch { }
            }
            return 0;
        }
        public static Dictionary<string, object> ObjF(Dictionary<string, object> d, string k)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v)) return v as Dictionary<string, object>;
            return null;
        }
        public static List<Dictionary<string, object>> ListOf(Dictionary<string, object> d, string k)
        {
            var res = new List<Dictionary<string, object>>();
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return res;
            var arr = v as object[];
            if (arr == null) return res;
            foreach (var o in arr) { var dd = o as Dictionary<string, object>; if (dd != null) res.Add(dd); }
            return res;
        }
    }

    static class Api
    {
        // 目标实例地址：由 --port 启动参数或本实例根目录 config/config.json 的 web.port 决定，
        // 不再写死 9270。连接前还要确认监听这个端口的进程确实属于本实例（见 RefreshConfirmed）。
        public static string Host = "127.0.0.1";
        public static int Port = 0;
        public static bool Confirmed = false;
        public static string Base { get { return "http://" + Host + ":" + (Port > 0 ? Port : 9270); } }
        public static string PluginBase { get { return Base + "/plugins/whalelife-console"; } }

        private static string _cookie = null;
        private static readonly object _lock = new object();
        private static long _lastConfirmMs = 0;
        private static bool _lastConfirmOk = false;

        // 统一路径写法，比较实例根目录用
        public static string NormPath(string p)
        {
            try
            {
                if (string.IsNullOrEmpty(p)) return "";
                return Path.GetFullPath(p).TrimEnd('\\', '/').ToLowerInvariant();
            }
            catch { return (p ?? "").TrimEnd('\\', '/').ToLowerInvariant(); }
        }

        public static string NormalizeRoot() { return NormPath(ResolveRoot()); }

        // 读本实例根目录 config 里的 web.port（--port 没给时用）
        private static int ReadWebPort()
        {
            try
            {
                string root = ResolveRoot();
                if (string.IsNullOrEmpty(root)) return 0;
                string cfg = Path.Combine(root, "config", "config.json");
                if (!File.Exists(cfg)) return 0;
                var js = new JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                var d = (Dictionary<string, object>)js.DeserializeObject(File.ReadAllText(cfg, Encoding.UTF8));
                var web = d.ContainsKey("web") ? d["web"] as Dictionary<string, object> : null;
                if (web == null || !web.ContainsKey("port") || web["port"] == null) return 0;
                int pp;
                return int.TryParse(Convert.ToString(web["port"]), out pp) ? pp : 0;
            }
            catch { return 0; }
        }

        // 启动时调用一次：定下目标端口（--port 优先，其次本实例 config 的 web.port）
        public static void Init(string[] args)
        {
            if (args != null)
            {
                for (int i = 0; i < args.Length - 1; i++)
                {
                    int ap;
                    if (args[i] == "--port" && int.TryParse(args[i + 1], out ap) && ap > 0 && ap < 65536)
                    {
                        Port = ap;
                        break;
                    }
                }
            }
            _rootCache = null;
            ResolveRoot();
            if (Port <= 0)
            {
                int cp = ReadWebPort();
                Port = cp > 0 ? cp : 0;
            }
            RefreshConfirmed(true);
        }

        // 确认监听 Port 的进程属于本实例：该进程（WL 工作进程）的命令行/路径能回溯到同一个根目录。
        // 认不准就返回 false —— 此时不登录（不把密码送过去），也不去停止任何进程。
        public static bool RefreshConfirmed(bool force)
        {
            long now = Ui.NowMs();
            if (!force && now - _lastConfirmMs < 2500) return _lastConfirmOk;
            bool ok = false;
            try
            {
                if (Port > 0)
                {
                    int pid = MainForm.FindListeningPid(Port);
                    if (pid > 0)
                    {
                        string mine = ResolveRoot();
                        string theirs = RootFromProcess(pid);
                        ok = !string.IsNullOrEmpty(mine) && !string.IsNullOrEmpty(theirs) && NormPath(mine) == NormPath(theirs);
                    }
                }
            }
            catch { ok = false; }
            _lastConfirmMs = now;
            _lastConfirmOk = ok;
            Confirmed = ok;
            return ok;
        }

        // ===== 本体根目录解析（兼容插件商店安装、插件与本体分离、盘符/路径变化） =====
        // 优先级：环境变量 WHALELIFE_ROOT → 插件目录/父目录的 root 指针 → 逐级向上找标记
        //         → 正在监听 9270 的本体进程命令行/模块路径反推 → 注册表 → 快捷方式/常见位置
        private static string _rootCache = null;
        public static string ResolveRoot()
        {
            if (_rootCache != null) return _rootCache;
            string r = FindRoot();
            if (!string.IsNullOrEmpty(r)) _rootCache = r;
            return r ?? "";
        }

        private static bool LooksLikeRoot(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return false;
                bool hasCfg = File.Exists(Path.Combine(dir, "config", "config.json"));
                bool hasBat = File.Exists(Path.Combine(dir, "start.bat"));
                bool hasCore = Directory.Exists(Path.Combine(dir, "core"));
                return hasCfg && (hasBat || hasCore);
            }
            catch { return false; }
        }

        private static string FindRoot()
        {
            // 1) 显式环境变量（商店/用户可配置，最高优先级）
            try
            {
                string env = Environment.GetEnvironmentVariable("WHALELIFE_ROOT");
                if (!string.IsNullOrWhiteSpace(env))
                {
                    string p = Path.GetFullPath(env.Trim().Trim('"'));
                    if (LooksLikeRoot(p)) return p;
                }
            }
            catch { }

            // 2) 插件自身目录或桌面端目录的根指针文件
            try
            {
                string here = AppDomain.CurrentDomain.BaseDirectory;
                string[] ptrs = new string[] {
                    Path.Combine(here, "whalelife-root.txt"),
                    Path.Combine(here, "root.txt"),
                    Path.GetFullPath(Path.Combine(here, "..", "whalelife-root.txt")),
                    Path.GetFullPath(Path.Combine(here, "..", "..", "whalelife-root.txt"))
                };
                foreach (string fp in ptrs)
                {
                    if (!File.Exists(fp)) continue;
                    string txt = File.ReadAllText(fp, Encoding.UTF8).Trim().Trim('"');
                    if (string.IsNullOrEmpty(txt)) continue;
                    string p = Path.GetFullPath(txt);
                    if (LooksLikeRoot(p)) return p;
                }
            }
            catch { }

            // 3) 从 exe 所在目录逐级向上找（兼容「插件与本体同树」安装）
            try
            {
                string dir = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
                for (int i = 0; i < 10; i++)
                {
                    if (LooksLikeRoot(dir)) return dir;
                    string up = Path.GetDirectoryName(dir);
                    if (string.IsNullOrEmpty(up) || up == dir) break;
                    dir = up;
                }
            }
            catch { }

            // 4) 从监听本实例端口的本体进程命令行 / 可执行路径反推（插件与本体分离时最有效）
            //    端口还没定（手动双击启动、没读到 --port 或 config）就不猜 9270，免得摸到别的实例身上
            try
            {
                if (Port > 0 && Port < 65536)
                {
                    int pid = MainForm.FindListeningPid(Port);
                    if (pid > 0)
                    {
                        string fromProc = RootFromProcess(pid);
                        if (!string.IsNullOrEmpty(fromProc)) return fromProc;
                    }
                }
            }
            catch { }

            // 5) 注册表安装位置
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\WhaleLife"))
                {
                    string v = key == null ? null : key.GetValue("InstallDir") as string;
                    if (!string.IsNullOrWhiteSpace(v))
                    {
                        string p = Path.GetFullPath(v.Trim().Trim('"'));
                        if (LooksLikeRoot(p)) return p;
                    }
                }
            }
            catch { }

            return "";
        }

        // 从给定文件或目录向上回溯，找最近的一个本体根
        private static string RootNear(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return "";
                string dir = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(dir)) return "";
                dir = Path.GetFullPath(dir);
                for (int i = 0; i < 12; i++)
                {
                    if (LooksLikeRoot(dir)) return dir;
                    string up = Path.GetDirectoryName(dir);
                    if (string.IsNullOrEmpty(up) || up == dir) break;
                    dir = up;
                }
            }
            catch { }
            return "";
        }

        public static string RootFromProcess(int pid)
        {
            try
            {
                using (var searcher = new System.Management.ManagementObjectSearcher(
                    "SELECT CommandLine, ExecutablePath FROM Win32_Process WHERE ProcessId=" + pid))
                {
                    foreach (var mo in searcher.Get())
                    {
                        string cmd = mo["CommandLine"] as string;
                        string exe = mo["ExecutablePath"] as string;
                        if (!string.IsNullOrEmpty(cmd))
                        {
                            foreach (Match m in Regex.Matches(cmd, @"[A-Za-z]:\\[^\s""]+"))
                            {
                                string tok = m.Value.Trim('"');
                                string r = RootNear(tok);
                                if (!string.IsNullOrEmpty(r)) return r;
                            }
                        }
                        if (!string.IsNullOrEmpty(exe))
                        {
                            string r = RootNear(Path.GetDirectoryName(exe));
                            if (!string.IsNullOrEmpty(r)) return r;
                        }
                    }
                }
            }
            catch { }
            return "";
        }

        private static string ReadWebPassword()
        {
            try
            {
                string root = ResolveRoot();
                if (string.IsNullOrEmpty(root)) return "";
                var cfg = Path.Combine(root, "config", "config.json");
                if (!File.Exists(cfg)) return "";
                var js = new JavaScriptSerializer();
                js.MaxJsonLength = int.MaxValue;
                var d = (Dictionary<string, object>)js.DeserializeObject(File.ReadAllText(cfg, Encoding.UTF8));
                var web = d.ContainsKey("web") ? d["web"] as Dictionary<string, object> : null;
                if (web == null || !web.ContainsKey("password") || web["password"] == null) return "";
                return Convert.ToString(web["password"]);
            }
            catch { return ""; }
        }

        private class LongWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var r = base.GetWebRequest(address);
                if (r != null) { r.Timeout = 1800000; }
                return r;
            }
        }

        public static string Login()
        {
            lock (_lock)
            {
                // 认不准这个端口是谁的，就别把密码送过去
                if (!RefreshConfirmed(false)) return null;
                using (var wc = new LongWebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Proxy = null;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    var js = new JavaScriptSerializer();
                    string json = js.Serialize(new Dictionary<string, object> { { "password", ReadWebPassword() } });
                    wc.UploadString(Base + "/api/login", "POST", json);
                    var sc = wc.ResponseHeaders["Set-Cookie"] ?? "";
                    var pair = sc.Split(';')[0];
                    if (pair.StartsWith("whale=")) _cookie = pair;
                }
                return _cookie;
            }
        }

        public static string CookieHeader()
        {
            lock (_lock) { if (_cookie != null) return _cookie; }
            return Login();
        }

        // 桌面端锁屏用：按用户输入的密码登录，成功就记下这次会话的 cookie
        public static bool TryLogin(string password)
        {
            lock (_lock)
            {
                if (!RefreshConfirmed(false)) return false;
                using (var wc = new LongWebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Proxy = null;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    var js = new JavaScriptSerializer();
                    string json = js.Serialize(new Dictionary<string, object> { { "password", password ?? "" } });
                    try
                    {
                        wc.UploadString(Base + "/api/login", "POST", json);
                    }
                    catch (WebException ex)
                    {
                        var r = ex.Response as HttpWebResponse;
                        if (r != null && (int)r.StatusCode == 401) return false;
                        throw;
                    }
                    var sc = wc.ResponseHeaders["Set-Cookie"] ?? "";
                    var pair = sc.Split(';')[0];
                    if (!pair.StartsWith("whale=")) return false;
                    _cookie = pair;
                    return true;
                }
            }
        }

        // 网页端访问密码是否已设置：有密码时桌面端启动默认上锁，没有则直接进入
        public static bool HasWebPassword()
        {
            try { return ReadWebPassword().Length > 0; }
            catch { return false; }
        }

        private static bool Is401(WebException ex)
        {
            var r = ex.Response as HttpWebResponse;
            return r != null && (int)r.StatusCode == 401;
        }

        private static string GetOnce(string url)
        {
            using (var wc = new LongWebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Proxy = null;
                string ck = CookieHeader();
                if (!string.IsNullOrEmpty(ck)) wc.Headers[HttpRequestHeader.Cookie] = ck;
                return wc.DownloadString(url);
            }
        }

        private static byte[] GetBytesOnce(string url)
        {
            using (var wc = new LongWebClient())
            {
                wc.Proxy = null;
                string ck = CookieHeader();
                if (!string.IsNullOrEmpty(ck)) wc.Headers[HttpRequestHeader.Cookie] = ck;
                return wc.DownloadData(url);
            }
        }

        // 取二进制（带图消息的图片原文件）；401 时重登一次
        public static byte[] GetBytes(string url)
        {
            try { return GetBytesOnce(url); }
            catch (WebException ex)
            {
                if (!Is401(ex)) throw;
                if (string.IsNullOrEmpty(Login())) throw;
                return GetBytesOnce(url);
            }
        }

        private static string PostOnce(string url, string json)
        {
            using (var wc = new LongWebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Proxy = null;
                string ck = CookieHeader();
                if (!string.IsNullOrEmpty(ck)) wc.Headers[HttpRequestHeader.Cookie] = ck;
                wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                return wc.UploadString(url, "POST", json);
            }
        }

        public static string Get(string url)
        {
            try { return GetOnce(url); }
            catch (WebException ex)
            {
                if (!Is401(ex)) throw;
                if (string.IsNullOrEmpty(Login())) throw;
                return GetOnce(url);
            }
        }

        public static string Post(string url, string json)
        {
            try { return PostOnce(url, json); }
            catch (WebException ex)
            {
                if (!Is401(ex)) throw;
                if (string.IsNullOrEmpty(Login())) throw;
                return PostOnce(url, json);
            }
        }

        public static string Core(string path) { return Get(Base + path); }
        public static string CorePost(string path, string json) { return Post(Base + path, json); }

        public static Dictionary<string, object> ParseObj(string s)
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return (Dictionary<string, object>)js.DeserializeObject(s);
        }

        public static Dictionary<string, object> CoreObj(string path) { return ParseObj(Core(path)); }
    }

    public class StatusLine : Panel
    {
        private string _text = "连接中…";
        private Color _dot = Theme.Warn;
        private readonly Font _font = new Font("Microsoft YaHei UI", 8F);
        private System.Windows.Forms.Timer dotTimer;

        public StatusLine()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Height = 36;
            BackColor = Theme.SideBg;
            dotTimer = new System.Windows.Forms.Timer();
            dotTimer.Interval = 33;
            dotTimer.Tick += delegate { Invalidate(); };
            if (_dot != Theme.Ok) dotTimer.Start();
        }

        public void Set(string text, Color dot)
        {
            if (_text == text && _dot == dot) return;
            _text = text;
            _dot = dot;
            bool breathe = _dot != Theme.Ok;
            if (breathe) { if (dotTimer != null && !dotTimer.Enabled) dotTimer.Start(); }
            else if (dotTimer != null && dotTimer.Enabled) dotTimer.Stop();
            Invalidate();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.SideBg;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.SideBg)) g.FillRectangle(b, 0, 0, Width, Height);
            if (_dot != Theme.Ok)
            {
                Ui.DrawBreathDot(g, 21f, Height / 2f, _dot, Ui.NowMs());
            }
            else
            {
                using (var b = new SolidBrush(_dot)) g.FillEllipse(b, 18, Height / 2 - 3, 6, 6);
            }
            using (var b = new SolidBrush(Theme.TextTer))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center })
                g.DrawString(_text, _font, b, new RectangleF(30, 0, Width - 36, Height), sf);
        }
    }

    // 推理等级下拉菜单（替代原生 <select>）：淡入+上滑出场，悬停胶囊在选项间滑动，选中项带对勾
    public class ReasonPopup : Form
    {
        private static readonly string[] Values = { "off", "low", "high", "max" };
        private static readonly string[] Labels = { "Off", "Low", "High", "Max" };
        private static readonly string[] Descs = { "关闭推理", "轻量思考", "默认深度", "最大推理强度" };
        private readonly string active;
        private readonly Action<string> onPick;
        private readonly Font nameFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        private readonly Font descFont = new Font("Microsoft YaHei UI", 8F);
        private const int Pad = 6;
        private const int RowH = 42;
        private const int OpenMs = 170;
        private const int PillMs = 140;
        private int hover = -1;
        private float pillY = -1f, pillFromY = -1f, pillToY = -1f, pillT = 1f;
        private long pillTick = 0;
        private System.Windows.Forms.Timer animTimer;
        private System.Windows.Forms.Timer pillTimer;
        private long openTick = 0;
        private float openT = 1f;
        private int targetY;
        private bool opening = false;
        private long shownAt = 0;
        // 选择/键盘关闭后把焦点还给输入框；点别处关闭则不抢焦点
        public bool ReturnFocus = false;
        // 是否是因为点到弹窗外部而关闭，用于区分“点胶囊收起菜单”
        public bool ClosedByDeactivate = false;
        private int reactivateCount = 0;
        private static ReasonPopup openInstance = null;
        private static PopupClickFilter clickFilter = null;

        // 弹窗开着时，鼠标按在弹窗外任何地方（包括本程序其它控件/胶囊）就把弹窗关掉。
        // 不依赖 Form.Deactivate：WebView2 有时会在点击后一两百毫秒把焦点抢回主窗口，
        // 之前按 Deactivate 关闭会导致弹窗刚打开又自己消失（“点了没反应”）。
        private class PopupClickFilter : IMessageFilter
        {
            public bool PreFilterMessage(ref Message m)
            {
                int msg = m.Msg;
                bool down = msg == 0x0201 || msg == 0x0204 || msg == 0x0207 ||
                            msg == 0x0203 || msg == 0x0206 || msg == 0x0209 ||
                            msg == 0x00A1 || msg == 0x00A4 || msg == 0x00A7;
                if (!down) return false;
                var p = openInstance;
                if (p == null || p.IsDisposed || !p.Visible) return false;
                Point sp;
                try { sp = Cursor.Position; } catch { return false; }
                if (p.Bounds.Contains(sp)) return false;
                p.ClosedByDeactivate = true;
                try { p.Close(); } catch { }
                return false;
            }
        }

        public ReasonPopup(string active, Action<string> onPick)
        {
            this.active = string.IsNullOrEmpty(active) ? "high" : active;
            this.onPick = onPick;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.PopupBg;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = 136;
            Height = Pad * 2 + RowH * Values.Length;
            try
            {
                using (var p = Ui.RoundRect(new Rectangle(0, 0, Width, Height), 14))
                    Region = new Region(p);
            }
            catch { }
            int idx = Array.IndexOf(Values, this.active);
            hover = idx >= 0 ? idx : 2;
            pillY = RowY(hover);
            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 15;
            animTimer.Tick += delegate { StepOpen(); };
            pillTimer = new System.Windows.Forms.Timer();
            pillTimer.Interval = 15;
            pillTimer.Tick += delegate { StepPill(); };
            Deactivate += delegate
            {
                if (Ui.NowMs() - shownAt < 120) return;
                if (IsDisposed || !Visible) return;
                // 只是本程序内的窗口（如 WebView2）抢回焦点：不关闭，稍后把焦点拿回来
                var af = Form.ActiveForm;
                if (af == null || af == this) return;
                if (reactivateCount >= 4) return;
                reactivateCount++;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (!IsDisposed && Visible && Form.ActiveForm != this) { try { Activate(); } catch { } }
                    }));
                }
                catch { }
            };
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { ReturnFocus = true; Close(); return; }
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
                {
                    int n = Values.Length;
                    int nh = (hover + (e.KeyCode == Keys.Down ? 1 : n - 1)) % n;
                    if (nh != hover) { MovePill(nh); hover = nh; Invalidate(); }
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.Enter)
                {
                    int pick = hover;
                    ReturnFocus = true;
                    Close();
                    if (onPick != null && pick >= 0 && pick < Values.Length) onPick(Values[pick]);
                }
            };
        }

        private static int RowY(int idx) { return Pad + idx * RowH; }

        // 默认向下展开（原生下拉习惯），只有屏幕底部真的放不下才翻到胶囊上方
        public void ShowAt(Rectangle anchorScreen, IWin32Window owner)
        {
            var sc = Screen.FromRectangle(anchorScreen);
            var bounds = sc.Bounds;
            var wa = sc.WorkingArea;
            int x = anchorScreen.Right - Width;
            if (x < bounds.Left + 4) x = bounds.Left + 4;
            if (x + Width > bounds.Right - 4) x = bounds.Right - 4 - Width;
            int y = anchorScreen.Bottom + 8;
            bool overTaskbar = false;
            if (y + Height > bounds.Bottom - 4)
            {
                y = anchorScreen.Top - Height - 8;
                if (y < bounds.Top + 4) y = Math.Max(bounds.Top + 4, bounds.Bottom - Height - 4);
            }
            else if (y + Height > wa.Bottom - 4) overTaskbar = true;
            TopMost = overTaskbar;
            targetY = y;
            Location = new Point(x, y - 6);
            Opacity = 0;
            shownAt = Ui.NowMs();
            openInstance = this;
            if (clickFilter == null)
            {
                clickFilter = new PopupClickFilter();
                try { Application.AddMessageFilter(clickFilter); } catch { }
            }
            if (owner != null) Show(owner); else Show();
            Activate();
            openTick = Ui.NowMs();
            openT = 0f;
            opening = true;
            animTimer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (openInstance == this) openInstance = null;
            if (clickFilter != null)
            {
                try { Application.RemoveMessageFilter(clickFilter); } catch { }
                clickFilter = null;
            }
            base.OnFormClosed(e);
        }

        // 切到别的程序（Alt+Tab、点任务栏等）时关闭
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x001C && m.WParam == IntPtr.Zero && Visible)
            {
                try
                {
                    BeginInvoke(new Action(delegate { if (!IsDisposed) Close(); }));
                }
                catch { }
            }
            base.WndProc(ref m);
        }

        private void StepOpen()
        {
            if (!opening) { animTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - openTick) / 1000f;
            openTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            openT += dt / (OpenMs / 1000f);
            if (openT >= 1f) { openT = 1f; opening = false; animTimer.Stop(); }
            float e = Ui.EaseOutCubic(openT);
            try { Opacity = e; } catch { }
            Location = new Point(Location.X, targetY - (int)Math.Round(6f * (1f - e)));
            Invalidate();
        }

        private void MovePill(int idx)
        {
            pillFromY = pillY;
            pillToY = RowY(idx);
            pillT = 0f;
            pillTick = Ui.NowMs();
            pillTimer.Start();
        }

        private void StepPill()
        {
            if (pillT >= 1f) { pillTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - pillTick) / 1000f;
            pillTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            pillT += dt / (PillMs / 1000f);
            if (pillT >= 1f) { pillT = 1f; pillTimer.Stop(); }
            float e = Ui.EaseOutCubic(pillT);
            pillY = pillFromY + (pillToY - pillFromY) * e;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = (e.Y - Pad) / RowH;
            if (idx < 0 || idx >= Values.Length) idx = -1;
            if (idx != hover)
            {
                if (idx >= 0) MovePill(idx);
                hover = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1) { hover = -1; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = (e.Y - Pad) / RowH;
            if (idx < 0 || idx >= Values.Length) return;
            string v = Values[idx];
            ReturnFocus = true;
            Close();
            if (onPick != null) onPick(v);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var b = new SolidBrush(Theme.PopupBg)) g.FillRectangle(b, ClientRectangle);
            if (pillY >= 0f && hover >= 0)
            {
                var pr = new Rectangle(Pad, (int)Math.Round(pillY) + 3, Width - Pad * 2, RowH - 6);
                using (var p = Ui.RoundRect(pr, 9))
                using (var b = new SolidBrush(Theme.SideHover)) g.FillPath(b, p);
            }
            for (int i = 0; i < Values.Length; i++)
            {
                int ry = Pad + i * RowH;
                bool sel = Values[i] == active;
                bool hov = i == hover;
                Color c1 = sel ? Theme.AccentInk : (hov ? Theme.TextPri : Theme.TextSec);
                TextRenderer.DrawText(g, Labels[i], nameFont, new Rectangle(Pad + 9, ry + 4, Width - Pad * 2 - 36, 18), c1,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, Descs[i], descFont, new Rectangle(Pad + 9, ry + 21, Width - Pad * 2 - 36, 16), Theme.TextTer,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (sel)
                {
                    float cx = Width - Pad - 14f, cy = ry + RowH / 2f;
                    using (var pen = new Pen(Theme.AccentInk, 1.8f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                        g.DrawLines(pen, new PointF[] { new PointF(cx - 5f, cy), new PointF(cx - 1.2f, cy + 3.8f), new PointF(cx + 5.5f, cy - 4f) });
                    }
                }
            }
            using (var p = Ui.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14))
            using (var pen = new Pen(Theme.PopupBorder, 1f)) g.DrawPath(pen, p);
        }
    }

    // 输入框上方的队列条（对齐 DSH QueueDock，适配 Halcyon 自绘风格）：
    // 单条直接显示；多条折叠为「N 条排队消息」可展开；每行带 编辑 / 删除 / 插话发送 按钮
    public class QueueDock : Control, IWheelTarget
    {
        public class Row
        {
            public string Id = "";
            public string Text = "";
            public bool HasImages;
            public string Session = "";
        }

        public event Action<Row> SteerClicked;
        public event Action<Row, string> EditSubmitted;
        public event Action<Row> RemoveClicked;

        private readonly List<Row> rows = new List<Row>();
        private bool canSteer = false;
        private bool running = false;
        private bool expanded = false;
        private int scrollPx = 0;
        private int hoverHeader = 0;      // 1 = 标题栏悬停
        private int hoverRow = -1;
        private int hoverAct = -1;        // 0 编辑 / 1 删除 / 2 插话
        private int hoverCheck = -1;      // 编辑中：0 保存 / 1 取消
        private Rectangle headerRect = Rectangle.Empty;
        private Rectangle listRect = Rectangle.Empty;
        private Rectangle checkRect = Rectangle.Empty;
        private Rectangle cancelRect = Rectangle.Empty;
        private Rectangle editBoxRect = Rectangle.Empty;
        private readonly List<Rectangle> rowRects = new List<Rectangle>();
        private readonly List<Rectangle> editRects = new List<Rectangle>();
        private readonly List<Rectangle> removeRects = new List<Rectangle>();
        private readonly List<Rectangle> steerRects = new List<Rectangle>();
        private int editingRow = -1;
        private string editingId = "";
        private TextBox editBox = null;
        private ToolTip tip = null;
        private string tipText = "";
        private const int PadX = 8;
        private const int HeadH = 36;
        private const int RowH = 40;
        private const int MaxListH = 180;
        private const int ActW = 28;
        private const int ActGap = 4;
        private const int TopGap = 8;
        private const int ColMax = 860;
        private readonly Font headFont = new Font("Microsoft YaHei UI", 9F);
        private readonly Font textFont = new Font("Microsoft YaHei UI", 9F);

        public QueueDock()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 0;
            Visible = false;
            tip = new ToolTip();
            tip.InitialDelay = 350;
            tip.ReshowDelay = 100;
            tip.AutoPopDelay = 6000;
            tip.ShowAlways = true;
        }

        public int Count { get { return rows.Count; } }

        private int FrameX()
        {
            int w = Width - 64;
            if (w > ColMax) return (Width - ColMax) / 2;
            return 32;
        }

        private Rectangle CardRect()
        {
            int fx = FrameX();
            int fw = Math.Max(160, Width - fx * 2);
            return new Rectangle(fx, TopGap, fw, Math.Max(0, Height - TopGap));
        }

        private int ListHeight()
        {
            if (rows.Count <= 0) return 0;
            int visible = rows.Count > 1 && !expanded ? 0 : rows.Count;
            int h = visible * RowH;
            if (h > MaxListH) h = MaxListH;
            return h;
        }

        private int ContentHeight()
        {
            if (rows.Count <= 0) return 0;
            int h = 0;
            if (rows.Count > 1) h += HeadH;
            h += ListHeight();
            return h;
        }

        private void SyncHeight()
        {
            int want = rows.Count == 0 ? 0 : TopGap + ContentHeight();
            if (Height != want) Height = want;
            bool vis = rows.Count > 0;
            if (Visible != vis) Visible = vis;
            if (editingRow >= 0) LayoutEditBox();
        }

        // 仅在队列内容真正变化时重建，避免轮询反复触发布局
        public void SetState(bool steer, bool run, List<Row> items)
        {
            var next = items ?? new List<Row>();
            bool same = steer == canSteer && run == running && next.Count == rows.Count;
            if (same)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].Id != next[i].Id || rows[i].Text != next[i].Text ||
                        rows[i].HasImages != next[i].HasImages || rows[i].Session != next[i].Session)
                    {
                        same = false;
                        break;
                    }
                }
            }
            if (same) return;
            canSteer = steer;
            running = run;
            rows.Clear();
            rows.AddRange(next);
            if (rows.Count <= 1) { expanded = false; scrollPx = 0; }
            if (rows.Count == 0) { expanded = false; scrollPx = 0; hoverRow = -1; hoverAct = -1; }
            if (editingRow >= 0)
            {
                int found = -1;
                for (int i = 0; i < rows.Count; i++) if (rows[i].Id == editingId) { found = i; break; }
                if (found >= 0) editingRow = found;
                else CancelEdit();
            }
            SyncHeight();
            Invalidate();
        }

        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            if (editBox != null)
            {
                editBox.BackColor = Theme.InputBg;
                editBox.ForeColor = Theme.TextPri;
            }
            Invalidate();
        }

        private static void DrawQueueGlyph(Graphics g, Rectangle r, Color col)
        {
            float x = r.X + 1f, y = r.Y;
            float w = r.Width - 2f;
            using (var pen = new Pen(col, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++)
                {
                    float yy = y + 2.5f + i * 5f;
                    g.DrawLine(pen, x + 3.5f, yy, x + w, yy);
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, x, yy - 1.1f, 2.2f, 2.2f);
                }
            }
        }

        // 行内图标按钮（编辑 / 删除 / 保存 / 取消）：Halcyon 风格 28px 透明圆按钮，1.5px 圆头线性图标
        // 0 编辑（铅笔）/ 1 删除（垃圾桶）/ 3 保存（勾）/ 4 取消（叉）
        private void DrawGhostIcon(Graphics g, Rectangle r, int kind, bool hover, bool disabled)
        {
            if (hover && !disabled)
            {
                using (var b = new SolidBrush(Theme.AccentSoft)) g.FillEllipse(b, r);
            }
            Color col = disabled
                ? Color.FromArgb(Theme.IsLight ? 105 : 85, Theme.TextTer)
                : (hover ? Theme.AccentInk : Theme.TextSec);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
            using (var pen = new Pen(col, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (kind == 0)
                {
                    g.DrawLine(pen, cx - 4.6f, cy + 4.6f, cx + 3.4f, cy - 5.4f);
                    g.DrawLine(pen, cx - 4.6f, cy + 4.6f, cx - 2.4f, cy + 3.4f);
                    g.DrawLine(pen, cx + 3.4f, cy - 5.4f, cx + 5.2f, cy - 3.6f);
                }
                else if (kind == 1)
                {
                    g.DrawLine(pen, cx - 5f, cy - 4f, cx + 5f, cy - 4f);
                    g.DrawLine(pen, cx - 2f, cy - 5.4f, cx + 2f, cy - 5.4f);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(cx - 4f, cy - 4f), new PointF(cx - 3.4f, cy + 5f),
                        new PointF(cx + 3.4f, cy + 5f), new PointF(cx + 4f, cy - 4f) });
                    g.DrawLine(pen, cx - 1.4f, cy - 1.8f, cx - 1.4f, cy + 2.8f);
                    g.DrawLine(pen, cx + 1.4f, cy - 1.8f, cx + 1.4f, cy + 2.8f);
                }
                else if (kind == 3)
                {
                    g.DrawLines(pen, new PointF[] {
                        new PointF(cx - 4.5f, cy + 0.2f), new PointF(cx - 1.4f, cy + 3.2f), new PointF(cx + 4.6f, cy - 3.4f) });
                }
                else
                {
                    g.DrawLine(pen, cx - 3.6f, cy - 3.6f, cx + 3.6f, cy + 3.6f);
                    g.DrawLine(pen, cx + 3.6f, cy - 3.6f, cx - 3.6f, cy + 3.6f);
                }
            }
        }

        // 插话发送按钮：与输入框发送键同一套视觉（强调色实心圆 + 纸飞机，禁用时灰底灰机）
        private void DrawSteerAction(Graphics g, Rectangle r, bool hover, bool enabled)
        {
            using (var p = Ui.RoundRect(r, r.Width / 2))
            using (var b = new SolidBrush(enabled ? (hover ? Theme.AccentHover : Theme.Accent) : Theme.BtnDisabledBg))
                g.FillPath(b, p);
            DrawPlane(g, r.X + r.Width / 2f, r.Y + r.Height / 2f, enabled ? Theme.OnAccent : Theme.BtnDisabledFg, 0.78f, 1.55f);
        }

        // 与输入栏发送键同源的纸飞机线性图标（缩放适配 28px 圆按钮）
        private static void DrawPlane(Graphics g, float cx, float cy, Color col, float s, float stroke)
        {
            var st = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                Func<float, float, PointF> P = delegate(float x, float y)
                {
                    return new PointF((x - 10f) * s, (y - 10f) * s + 0.3f);
                };
                using (var pen = new Pen(col, stroke))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    // 折痕：机头到中心
                    g.DrawLine(pen, P(17.5f, 2.5f), P(9f, 11f));
                    // 机身：机头 → 机尾 → 中心折点 → 左翼 → 机头
                    g.DrawLines(pen, new PointF[] {
                        P(17.5f, 2.5f), P(12.5f, 17.5f), P(9f, 11f), P(2.5f, 7.5f), P(17.5f, 2.5f) });
                }
            }
            finally { g.Restore(st); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var bg = new SolidBrush(Theme.WinBg)) g.FillRectangle(bg, ClientRectangle);
            rowRects.Clear();
            editRects.Clear();
            removeRects.Clear();
            steerRects.Clear();
            headerRect = Rectangle.Empty;
            listRect = Rectangle.Empty;
            checkRect = Rectangle.Empty;
            cancelRect = Rectangle.Empty;
            editBoxRect = Rectangle.Empty;
            if (rows.Count == 0) return;
            for (int i = 0; i < rows.Count; i++)
            {
                rowRects.Add(Rectangle.Empty);
                editRects.Add(Rectangle.Empty);
                removeRects.Add(Rectangle.Empty);
                steerRects.Add(Rectangle.Empty);
            }
            var card = CardRect();
            if (card.Width <= 0 || card.Height <= 0) return;
            // 与输入卡片同宽同位，底色/描边套用主题强调色染色面（SideSel / SideSelLine），读作输入区向上延伸的一体面板
            using (var p = Ui.RoundRect(card, 20))
            using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, p);
            using (var p = Ui.RoundRect(card, 20))
            using (var pen = new Pen(Theme.SideSelLine, 1.1f)) g.DrawPath(pen, p);

            int y = card.Y;
            int w = card.Width;
            if (rows.Count > 1)
            {
                headerRect = new Rectangle(card.X + PadX, card.Y + 2, w - PadX * 2, HeadH - 2);
                if (hoverHeader == 1)
                {
                    using (var p = Ui.RoundRect(headerRect, 10))
                    using (var b = new SolidBrush(Theme.AccentSoft)) g.FillPath(b, p);
                }
                DrawQueueGlyph(g, new Rectangle(headerRect.X + 10, headerRect.Y + (headerRect.Height - 16) / 2, 16, 16), Theme.AccentInk);
                TextRenderer.DrawText(g, rows.Count + " 条排队消息", headFont,
                    new Rectangle(headerRect.X + 34, headerRect.Y, headerRect.Width - 72, headerRect.Height), Theme.TextPri,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                // 折叠时箭头朝上（向上展开），展开后朝下
                float ax = headerRect.Right - 16f, ay = headerRect.Y + headerRect.Height / 2f;
                using (var pen = new Pen(Theme.TextTer, 1.5f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    if (expanded)
                        g.DrawLines(pen, new PointF[] { new PointF(ax - 4f, ay - 2f), new PointF(ax, ay + 2f), new PointF(ax + 4f, ay - 2f) });
                    else
                        g.DrawLines(pen, new PointF[] { new PointF(ax - 4f, ay + 2f), new PointF(ax, ay - 2f), new PointF(ax + 4f, ay + 2f) });
                }
                y += HeadH;
            }
            if (rows.Count == 1 || expanded)
            {
                int listH = ListHeight();
                listRect = new Rectangle(card.X + PadX, y, w - PadX * 2, listH);
                var st = g.Save();
                try
                {
                    g.SetClip(listRect, CombineMode.Intersect);
                    int maxScroll = Math.Max(0, rows.Count * RowH - listH);
                    if (scrollPx > maxScroll) scrollPx = maxScroll;
                    if (scrollPx < 0) scrollPx = 0;
                    for (int i = 0; i < rows.Count; i++)
                    {
                        int ry = listRect.Y + i * RowH - scrollPx;
                        if (ry + RowH <= listRect.Y || ry >= listRect.Bottom) continue;
                        DrawRow(g, i, new Rectangle(listRect.X, ry, listRect.Width, RowH));
                    }
                }
                finally { g.Restore(st); }
            }
            if (editingRow >= 0) LayoutEditBox();
        }

        private void DrawRow(Graphics g, int i, Rectangle r)
        {
            var row = rows[i];
            rowRects[i] = r;
            bool single = rows.Count == 1;
            if (i > 0)
            {
                using (var pen = new Pen(Theme.Divider, 1f))
                    g.DrawLine(pen, r.X + 2, r.Y, r.Right - 2, r.Y);
            }
            int lx = r.X;
            if (single)
            {
                DrawQueueGlyph(g, new Rectangle(r.X + 6, r.Y + (RowH - 16) / 2, 16, 16), Theme.AccentInk);
                lx += 28;
            }
            bool editing = editingRow == i;
            int btnCount = editing ? 2 : (canSteer ? 3 : 2);
            int btnTotal = btnCount * ActW + (btnCount - 1) * ActGap;
            int btnStart = r.Right - 2 - btnTotal;
            if (editing)
            {
                checkRect = new Rectangle(btnStart, r.Y + (RowH - ActW) / 2, ActW, ActW);
                cancelRect = new Rectangle(checkRect.Right + ActGap, checkRect.Y, ActW, ActW);
                editBoxRect = new Rectangle(lx + 4, r.Y + (RowH - 30) / 2, Math.Max(60, btnStart - lx - 12), 30);
                using (var p = Ui.RoundRect(editBoxRect, 10))
                using (var b = new SolidBrush(Theme.InputBg)) g.FillPath(b, p);
                using (var p = Ui.RoundRect(editBoxRect, 10))
                using (var pen = new Pen(Theme.AccentLine, 1.2f)) g.DrawPath(pen, p);
                DrawGhostIcon(g, checkRect, 3, hoverCheck == 0, false);
                DrawGhostIcon(g, cancelRect, 4, hoverCheck == 1, false);
                return;
            }
            string txt = row.Text ?? "";
            if (row.HasImages && txt.Length == 0) txt = "[图片]";
            else if (row.HasImages) txt = "[图片] " + txt;
            TextRenderer.DrawText(g, txt, textFont,
                new Rectangle(lx + (single ? 0 : 6), r.Y, Math.Max(20, btnStart - lx - 14), RowH), Theme.TextSec,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            int bx = btnStart;
            int by = r.Y + (RowH - ActW) / 2;
            editRects[i] = new Rectangle(bx, by, ActW, ActW);
            DrawGhostIcon(g, editRects[i], 0, hoverAct == 0 && hoverRow == i, row.HasImages);
            bx += ActW + ActGap;
            removeRects[i] = new Rectangle(bx, by, ActW, ActW);
            DrawGhostIcon(g, removeRects[i], 1, hoverAct == 1 && hoverRow == i, false);
            bx += ActW + ActGap;
            if (canSteer)
            {
                steerRects[i] = new Rectangle(bx, by, ActW, ActW);
                bool steerOn = running && !row.HasImages;
                DrawSteerAction(g, steerRects[i], hoverAct == 2 && hoverRow == i, steerOn);
            }
        }

        // 命中测试：返回标题栏 / 行号 / 动作
        private void HitTest(Point p, out int header, out int row, out int act, out int check)
        {
            header = 0;
            row = -1;
            act = -1;
            check = -1;
            if (!headerRect.IsEmpty && headerRect.Contains(p)) header = 1;
            if (editingRow >= 0)
            {
                if (!checkRect.IsEmpty && checkRect.Contains(p)) check = 0;
                else if (!cancelRect.IsEmpty && cancelRect.Contains(p)) check = 1;
                return;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (i >= editRects.Count) break;
                if (!editRects[i].IsEmpty && editRects[i].Contains(p)) { row = i; act = 0; return; }
                if (!removeRects[i].IsEmpty && removeRects[i].Contains(p)) { row = i; act = 1; return; }
                if (!steerRects[i].IsEmpty && steerRects[i].Contains(p)) { row = i; act = 2; return; }
            }
        }

        private void UpdateCursorAndTip()
        {
            bool hand = hoverHeader == 1 || hoverRow >= 0 || hoverCheck >= 0;
            Cursor = hand ? Cursors.Hand : Cursors.Default;
            string txt = "";
            if (hoverCheck == 0) txt = "保存排队消息";
            else if (hoverCheck == 1) txt = "取消编辑";
            else if (hoverRow >= 0 && hoverAct >= 0 && hoverRow < rows.Count)
            {
                var row = rows[hoverRow];
                if (hoverAct == 0) txt = row.HasImages ? "包含非文本内容，暂不支持编辑" : "编辑排队消息";
                else if (hoverAct == 1) txt = "删除排队消息";
                else if (hoverAct == 2) txt = (running && !row.HasImages) ? "插话发送" : "仅运行中可插话发送";
            }
            if (txt != tipText)
            {
                tipText = txt;
                if (tip != null)
                {
                    try { tip.Hide(this); tip.SetToolTip(this, txt); } catch { }
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int nh, nr, na, nc;
            HitTest(e.Location, out nh, out nr, out na, out nc);
            if (nh != hoverHeader || nr != hoverRow || na != hoverAct || nc != hoverCheck)
            {
                hoverHeader = nh;
                hoverRow = nr;
                hoverAct = na;
                hoverCheck = nc;
                UpdateCursorAndTip();
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverHeader != 0 || hoverRow != -1 || hoverAct != -1 || hoverCheck != -1)
            {
                hoverHeader = 0;
                hoverRow = -1;
                hoverAct = -1;
                hoverCheck = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
            if (tip != null && tipText.Length > 0)
            {
                try { tip.Hide(this); } catch { }
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int nh, nr, na, nc;
            HitTest(e.Location, out nh, out nr, out na, out nc);
            if (editingRow >= 0)
            {
                if (nc == 0) { CommitEdit(); return; }
                if (nc == 1) { CancelEdit(); return; }
                return;
            }
            if (nh == 1 && rows.Count > 1)
            {
                expanded = !expanded;
                scrollPx = 0;
                SyncHeight();
                Invalidate();
                return;
            }
            if (nr < 0 || nr >= rows.Count) return;
            var row = rows[nr];
            if (na == 0)
            {
                if (!row.HasImages) BeginEdit(nr);
            }
            else if (na == 1)
            {
                if (RemoveClicked != null) RemoveClicked(row);
            }
            else if (na == 2)
            {
                if (canSteer && running && !row.HasImages && SteerClicked != null) SteerClicked(row);
            }
        }

        private double wheelCarry = 0;

        public bool WheelAt(Point clientPoint, int delta)
        {
            if (rows.Count <= 1 || !expanded) return false;
            int listH = ListHeight();
            int maxScroll = Math.Max(0, rows.Count * RowH - listH);
            if (maxScroll <= 0) return false;
            int px = WheelUtil.Px(delta, RowH, ref wheelCarry);
            if (px == 0) return true;
            int ns = scrollPx - px;
            if (ns < 0) ns = 0;
            if (ns > maxScroll) ns = maxScroll;
            if (ns == scrollPx) return true;
            scrollPx = ns;
            Invalidate();
            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            WheelAt(e.Location, e.Delta);
        }

        private void BeginEdit(int i)
        {
            if (i < 0 || i >= rows.Count) return;
            editingRow = i;
            editingId = rows[i].Id ?? "";
            if (editBox == null)
            {
                editBox = new TextBox();
                editBox.BorderStyle = BorderStyle.None;
                editBox.Font = new Font("Microsoft YaHei UI", 9F);
                editBox.BackColor = Theme.InputBg;
                editBox.ForeColor = Theme.TextPri;
                editBox.KeyDown += delegate(object s, KeyEventArgs ke)
                {
                    if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; CommitEdit(); }
                    else if (ke.KeyCode == Keys.Escape) { ke.SuppressKeyPress = true; CancelEdit(); }
                };
                Controls.Add(editBox);
            }
            editBox.Text = rows[i].Text ?? "";
            editBox.Visible = true;
            hoverRow = -1;
            hoverAct = -1;
            UpdateCursorAndTip();
            Invalidate();
            Update();
            LayoutEditBox();
            try
            {
                editBox.Focus();
                editBox.SelectionStart = editBox.TextLength;
            }
            catch { }
        }

        private void LayoutEditBox()
        {
            if (editBox == null) return;
            if (editingRow < 0 || editingRow >= rows.Count || editBoxRect.IsEmpty)
            {
                editBox.Visible = false;
                return;
            }
            editBox.Visible = true;
            editBox.Bounds = new Rectangle(editBoxRect.X + 8, editBoxRect.Y + 5,
                Math.Max(20, editBoxRect.Width - 16), Math.Max(16, editBoxRect.Height - 10));
        }

        private void CommitEdit()
        {
            if (editingRow < 0 || editingRow >= rows.Count || editBox == null) return;
            string txt = (editBox.Text ?? "").Trim();
            int i = editingRow;
            var row = rows[i];
            if (txt.Length == 0 || txt == (row.Text ?? "").Trim())
            {
                CancelEdit();
                return;
            }
            CancelEdit();
            if (EditSubmitted != null) EditSubmitted(row, txt);
        }

        private void CancelEdit()
        {
            editingRow = -1;
            editingId = "";
            editBoxRect = Rectangle.Empty;
            if (editBox != null) editBox.Visible = false;
            Invalidate();
        }
    }

    public class InputBar : Panel
    {
        public event EventHandler Submit;
        public event EventHandler Accelerated;
        public event EventHandler Stop;
        public event EventHandler<string> ReasonChanged;
        public bool Busy;
        public bool CanSteer;
        public string BusyEnter = "queue";
        private int _queueCount = 0;
        private string _placeholderApplied = "";
        private const string DefaultPlaceholder = "说点什么…（Enter 发送，Shift+Enter 换行）";
        private const string SteerQueuePlaceholder = "Ctrl+Enter 插话发送全部排队消息";
        private WebView2 web;
        private bool webReady = false;
        private string _reason = "high";
        private bool _reasonApplied = false;
        private string _text = "";
        private bool _focused = false;
        private Rectangle _sendRect;
        private bool _hover;
        private bool _hoverBox;
        // 发送按钮的纸飞机动效（参考 ui-moments 的 Paper Plane）：0 静止 / 1 飞出 / 2 飞入
        private int planeState = 0;
        private float planeT = 0f;
        private long planeTick = 0;
        private System.Windows.Forms.Timer planeTimer;
        // 点击涟漪（参考 ui-moments 的 Ripple Pad）
        private float ripT = -1f;
        private PointF ripPos = PointF.Empty;
        private long ripTick = 0;
        private System.Windows.Forms.Timer ripTimer;
        // 推理等级胶囊与下拉弹窗（参考 ui-moments 的 Plan Picker / 滑动指示）
        private Rectangle _reasonRect = Rectangle.Empty;
        // 输入栏只有一个主按钮（对齐 DSH）：空闲/繁忙有草稿 = 发送键（排队发送 / 插话发送），繁忙空草稿 = 红色停止键
        private System.Windows.Forms.Timer _tipTimer = null;
        private string _tipText = "";
        private bool _tipShown = false;
        private readonly Font tipFont = new Font("Microsoft YaHei UI", 8F);
        private bool _reasonHover = false;
        private bool _reasonOpen = false;
        private ReasonPopup reasonPopup = null;
        private long _reasonClosedAt = 0;
        private bool _reasonJustClosedByPill = false;
        private float chevT = 0f, chevTarget = 0f;
        private long chevTick = 0;
        private System.Windows.Forms.Timer chevTimer;
        private readonly Font reasonFont = new Font("Microsoft YaHei UI", 8.5F);
        private const int ColMax = 860;
        private const int FrameY = 8;
        private const int FrameBot = 16;
        // 卡片几何：文字区占满左侧竖向空间（10 上距 + 80 文本 + 10 底距 = 100），
        // 宽度停在推理胶囊左边 12px 处（与右下推理胶囊/发送按钮水平不相交），不再被按钮行挤成半高
        private const int FrameH = 100;
        private const int TextTop = 10;      // 文本区上边距（相对卡片顶）
        private const int TextH = 80;        // 文本区高度（FrameH - 10 顶 - 10 底，占卡高 80%）
        private const int SendSize = 34;     // 主按钮 34px 圆（DSH primary）
        private const int SendRightPad = 8;  // 主按钮距卡片右边 8
        private const int SendBottomPad = 8; // 主按钮距卡片底边 8
        private const int ReasonW = 66;
        private const int ReasonH = 28;
        private const int CtrlGap = 12;      // 推理等级与主按钮间距 12
        private const int CardRadius = 16;   // 输入卡片圆角
        // 待发送图片：拖入图片后在输入框上方显示缩略图条，发送时随消息一起提交
        public class PendingImage { public string Path; public byte[] Data; public string Mime; public Image Thumb; }
        private readonly List<PendingImage> _images = new List<PendingImage>();
        public List<PendingImage> Images { get { return _images; } }
        private List<Rectangle> _thumbRects = new List<Rectangle>();
        private List<Rectangle> _thumbCloseRects = new List<Rectangle>();
        private int _thumbHover = -1;
        private bool _dragOver = false;
        private const int StripH = 58;

        public new string Text
        {
            get { return _text ?? ""; }
            set
            {
                string v = value ?? "";
                SetTextState(v);
                if (webReady && web != null && web.CoreWebView2 != null)
                {
                    try { web.ExecuteScriptAsync("__setText(" + JsStr(v) + ")"); } catch { }
                }
                Invalidate();
            }
        }

        // 输入从空变为有字时，让纸飞机从按钮外滑回原位（发送后飞出，重新输入时飞回）
        private void SetTextState(string v)
        {
            bool had = (_text ?? "").Trim().Length > 0;
            _text = v ?? "";
            bool has = _text.Trim().Length > 0;
            if (has && !had && planeState == 0)
            {
                planeState = 2;
                planeT = 0f;
                planeTick = Ui.NowMs();
                if (planeTimer != null) planeTimer.Start();
            }
            else if (!has && planeState == 2)
            {
                planeState = 0;
                planeT = 0f;
                if (planeTimer != null) planeTimer.Stop();
            }
            if (Busy && CanSteer) PerformLayout();
            ApplyPlaceholderToWeb();
        }

        private bool HasDraft()
        {
            return _text.Trim().Length > 0 || _images.Count > 0;
        }

        // 纯文本草稿才可以插话发送
        private bool BusySteerNow()
        {
            return Busy && CanSteer && _text.Trim().Length > 0 && _images.Count == 0;
        }

        private string BusySendLabel()
        {
            return BusySteerNow() && BusyEnter == "steer" ? "插话发送" : "排队发送";
        }

        private string CurrentPlaceholder()
        {
            if (Busy && CanSteer && _queueCount > 0 && _text.Trim().Length == 0 && _images.Count == 0)
                return SteerQueuePlaceholder;
            return DefaultPlaceholder;
        }

        private void ApplyPlaceholderToWeb()
        {
            string ph = CurrentPlaceholder();
            if (ph == _placeholderApplied) return;
            _placeholderApplied = ph;
            if (webReady && web != null && web.CoreWebView2 != null)
            {
                try { web.ExecuteScriptAsync("__setPlaceholder(" + JsStr(ph) + ")"); } catch { }
            }
        }

        public void SetRuntimeState(bool busy, bool canSteer, string busyEnter, int queueCount)
        {
            string be = busyEnter == "steer" ? "steer" : "queue";
            if (Busy == busy && CanSteer == canSteer && BusyEnter == be && _queueCount == queueCount) return;
            Busy = busy;
            CanSteer = canSteer;
            BusyEnter = be;
            _queueCount = queueCount;
            ApplyPlaceholderToWeb();
            PerformLayout();
            if (_hover) { _tipText = ""; UpdateTip(); }
            Invalidate();
        }

        private void StepPlaneAnim()
        {
            if (planeState == 0) { planeTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - planeTick) / 1000f;
            planeTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            float dur = planeState == 1 ? 0.56f : 0.48f;
            planeT += dt / dur;
            if (planeT >= 1f)
            {
                planeT = 1f;
                planeState = 0;
                planeTimer.Stop();
            }
            Invalidate();
        }

        // 点击按钮时从落点扩散的两圈涟漪
        private void StartRipple(Point p)
        {
            ripPos = new PointF(p.X, p.Y);
            ripT = 0f;
            ripTick = Ui.NowMs();
            if (ripTimer != null) ripTimer.Start();
        }

        private void StepRipple()
        {
            if (ripT < 0f) { ripTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - ripTick) / 1000f;
            ripTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            ripT += dt / 0.55f;
            if (ripT >= 1f) { ripT = -1f; ripTimer.Stop(); }
            Invalidate();
        }

        private void DrawSendRipple(Graphics g, Rectangle clipRect)
        {
            if (ripT < 0f || ripT >= 1f) return;
            var state = g.Save();
            try
            {
                using (var clip = Ui.RoundRect(clipRect, clipRect.Width / 2)) g.SetClip(clip, CombineMode.Intersect);
                float maxR = (float)Math.Sqrt(clipRect.Width * clipRect.Width + clipRect.Height * clipRect.Height) * 0.62f;
                for (int k = 0; k < 2; k++)
                {
                    float p = ripT - k * 0.16f;
                    if (p <= 0f || p >= 1f) continue;
                    float r = 3f + maxR * Ui.EaseOutCubic(p);
                    int a = (int)(130f * (1f - p) * (1f - p));
                    if (a <= 2) continue;
                    using (var pen = new Pen(Color.FromArgb(a, Theme.OnAccent), 1.6f))
                        g.DrawEllipse(pen, ripPos.X - r, ripPos.Y - r, r * 2f, r * 2f);
                }
            }
            finally { g.Restore(state); }
        }

        private static string JsStr(string s)
        {
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c < ' ') sb.Append("\\u" + ((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }

        public void FocusBox()
        {
            try { if (web != null) web.Focus(); } catch { }
            if (webReady && web != null && web.CoreWebView2 != null)
            {
                try { web.ExecuteScriptAsync("__focus()"); } catch { }
            }
        }

        // 推理等级显示值。每 4 秒会同步一次配置，值没变就不要动下拉框，免得把展开的菜单关掉。
        public string Reason { get { return _reason ?? "high"; } }

        public void SetReason(string v)
        {
            v = string.IsNullOrEmpty(v) ? "high" : v;
            if (_reasonApplied && _reason == v) return;
            _reason = v;
            _reasonApplied = true;
            ApplyReasonToWeb();
        }

        public void ForceReason(string v)
        {
            _reason = string.IsNullOrEmpty(v) ? "high" : v;
            _reasonApplied = true;
            ApplyReasonToWeb();
        }

        private void ApplyReasonToWeb()
        {
            Invalidate();
        }

        private static string ReasonLabel(string v)
        {
            if (v == "off") return "Off";
            if (v == "low") return "Low";
            if (v == "max") return "Max";
            return "High";
        }

        // 箭头随菜单开合旋转（180ms）
        private void StepChev()
        {
            if (chevTimer == null) return;
            long now = Ui.NowMs();
            float dt = (now - chevTick) / 1000f;
            chevTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            float step = dt / 0.18f;
            if (chevT < chevTarget) chevT = Math.Min(chevTarget, chevT + step);
            else if (chevT > chevTarget) chevT = Math.Max(chevTarget, chevT - step);
            if (Math.Abs(chevT - chevTarget) < 0.001f) { chevT = chevTarget; chevTimer.Stop(); }
            Invalidate();
        }

        private void OpenReason()
        {
            if (reasonPopup != null && !reasonPopup.IsDisposed)
            {
                try { reasonPopup.Close(); } catch { }
                return;
            }
            long now = Ui.NowMs();
            _reasonOpen = true;
            chevTarget = 1f;
            chevTick = now;
            chevTimer.Start();
            Invalidate();
            try
            {
                var p = new ReasonPopup(_reason, delegate(string v)
                {
                    if (ReasonChanged != null) ReasonChanged(this, v);
                });
                p.FormClosed += delegate
                {
                    _reasonOpen = false;
                    _reasonClosedAt = Ui.NowMs();
                    // 只有“因为失焦而关闭、且鼠标正停在胶囊上”才算点胶囊收起菜单；Esc/回车/选完/Alt-Tab 都不算
                    try { _reasonJustClosedByPill = p.ClosedByDeactivate && _reasonRect.Contains(PointToClient(Cursor.Position)); }
                    catch { _reasonJustClosedByPill = false; }
                    bool back = p.ReturnFocus;
                    chevTarget = 0f;
                    chevTick = Ui.NowMs();
                    chevTimer.Start();
                    reasonPopup = null;
                    Invalidate();
                    if (back) FocusBox();
                };
                reasonPopup = p;
                var sr = new Rectangle(PointToScreen(_reasonRect.Location), _reasonRect.Size);
                p.ShowAt(sr, FindForm());
            }
            catch
            {
                _reasonOpen = false;
                _reasonJustClosedByPill = false;
                chevTarget = 0f;
                Invalidate();
            }
        }

        public InputBar()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            Height = FrameY + FrameH + FrameBot;
            AllowDrop = true;

            planeTimer = new System.Windows.Forms.Timer();
            planeTimer.Interval = 15;
            planeTimer.Tick += delegate { StepPlaneAnim(); };
            ripTimer = new System.Windows.Forms.Timer();
            ripTimer.Interval = 15;
            ripTimer.Tick += delegate { StepRipple(); };
            chevTimer = new System.Windows.Forms.Timer();
            chevTimer.Interval = 15;
            chevTimer.Tick += delegate { StepChev(); };

            // 悬停提示：卡片内自绘强调色气泡，悬停 350ms 后在主按钮上方出现；只写动作名，不带快捷键指引
            _tipTimer = new System.Windows.Forms.Timer();
            _tipTimer.Interval = 350;
            _tipTimer.Tick += delegate { _tipTimer.Stop(); _tipShown = _tipText.Length > 0 && _hover; Invalidate(); };

            web = new WebView2();
            try { web.DefaultBackgroundColor = WellColor(); } catch { }
            web.CoreWebView2InitializationCompleted += delegate(object s, CoreWebView2InitializationCompletedEventArgs e)
            {
                if (!e.IsSuccess) return;
                try
                {
                    var st = web.CoreWebView2.Settings;
                    st.AreDefaultContextMenusEnabled = false;
                    st.AreDevToolsEnabled = false;
                    st.IsStatusBarEnabled = false;
                    st.IsZoomControlEnabled = false;
                    st.IsSwipeNavigationEnabled = false;
                    web.CoreWebView2.Profile.PreferredColorScheme = Theme.IsLight ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark;
                }
                catch { }
                web.CoreWebView2.WebMessageReceived += OnWebMessage;
                webReady = true;
                try { web.CoreWebView2.NavigateToString(InputHtml()); } catch { }
            };
            web.NavigationCompleted += delegate
            {
                ApplyReasonToWeb();
                try
                {
                    if (webReady && web != null && web.CoreWebView2 != null)
                    {
                        web.CoreWebView2.ExecuteScriptAsync("__setText(" + JsStr(_text) + ")");
                        _placeholderApplied = "";
                        ApplyPlaceholderToWeb();
                        if (_focused) web.CoreWebView2.ExecuteScriptAsync("__focus()");
                    }
                }
                catch { }
            };
            Controls.Add(web);
            try { web.EnsureCoreWebView2Async(null); } catch { }
        }

        public void ApplyTheme()
        {
            HideTip();
            _tipText = "";
            BackColor = Theme.WinBg;
            try { if (web != null) web.DefaultBackgroundColor = WellColor(); } catch { }
            Invalidate();
            if (webReady && web != null && web.CoreWebView2 != null)
            {
                try
                {
                    web.CoreWebView2.Profile.PreferredColorScheme = Theme.IsLight ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark;
                    _placeholderApplied = "";
                    web.CoreWebView2.NavigateToString(InputHtml());
                }
                catch { }
            }
        }

        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string m;
            try { m = e.TryGetWebMessageAsString(); } catch { return; }
            if (string.IsNullOrEmpty(m)) return;
            char k = m[0];
            if (k == 'T') { SetTextState(m.Substring(1)); Invalidate(); }
            else if (k == 'F') { _focused = true; Invalidate(); }
            else if (k == 'B') { _focused = false; Invalidate(); }
            else if (k == 'S') { Fire(false); }
            else if (k == 'A') { Fire(true); }
            else if (k == 'E') { if (ReasonChanged != null) ReasonChanged(this, m.Substring(1)); }
            else if (k == 'G') { SetDragOver(true); }
            else if (k == 'H') { SetDragOver(false); }
            else if (k == 'I')
            {
                try
                {
                    var arr = new JavaScriptSerializer().Deserialize<object[]>(m.Substring(1));
                    if (arr != null)
                    {
                        var items = new List<string[]>();
                        foreach (var o in arr)
                        {
                            var d = o as Dictionary<string, object>;
                            if (d == null) continue;
                            string n = d.ContainsKey("n") ? Convert.ToString(d["n"]) : "";
                            string b64 = d.ContainsKey("b") ? Convert.ToString(d["b"]) : "";
                            items.Add(new string[] { n, b64 });
                        }
                        AddImageData(items);
                    }
                }
                catch { }
                SetDragOver(false);
            }
        }

        private static string InputHtml()
        {
            string bg = Theme.Hex(WellColor());
            string fg = Theme.Hex(Theme.TextPri);
            string ter = Theme.Hex(Theme.TextTer);
            string heat = Theme.IsLight ? "#923b0f" : "#ff8549";
            string thumb = Theme.Hex(Theme.Thumb);
            string thumbHover = Theme.Hex(Theme.ThumbHover);
            string dropBg = Theme.Hex(Theme.PillHover);
            string dropLine = Theme.Hex(Theme.AccentLine);
            string dropInk = Theme.Hex(Theme.AccentInk);
            return "<!doctype html><html><head><meta charset='utf-8'><style>"
                + "html,body{margin:0;padding:0;height:100%;background:" + bg + ";overflow:hidden;}"
                + "#t{display:block;width:100%;height:100%;box-sizing:border-box;border:0;outline:0;resize:none;background:transparent;"
                + "color:" + fg + ";font-family:'Microsoft YaHei UI','Microsoft YaHei',sans-serif;font-size:14px;line-height:22px;"
                + "padding:10px 2px 0 2px;margin:0;caret-color:" + fg + ";overflow-y:auto;white-space:pre-wrap;}"
                + "#t::placeholder{color:" + ter + ";}"
                + "#t::-webkit-scrollbar{width:8px;}"
                + "#t::-webkit-scrollbar-thumb{background:" + thumb + ";border-radius:4px;}"
                + "#t::-webkit-scrollbar-thumb:hover{background:" + thumbHover + ";}"
                + "#t::-webkit-scrollbar-track{background:transparent;margin:6px 0;}"
                + "#drop{display:none;position:fixed;left:0;top:0;right:0;bottom:0;box-sizing:border-box;align-items:center;justify-content:center;"
                + "background:" + dropBg + ";border:1.5px dashed " + dropLine + ";border-radius:8px;color:" + dropInk + ";"
                + "font-family:'Microsoft YaHei UI',sans-serif;font-size:13px;pointer-events:none;user-select:none;z-index:2;}"
                + "body.drag #drop{display:flex;}"
                + "body.drag #t::placeholder{color:transparent;}"
                + FxCss(fg, heat, !Theme.IsLight)
                + "</style></head><body" + (Theme.IsLight ? "" : " class='dark'") + "><textarea id='t' placeholder='说点什么…（Enter 发送，Shift+Enter 换行）' spellcheck='false'></textarea>"
                + "<div id='drop'>松开以添加图片</div>"
                + "<div id='fx'></div><div id='mir'></div>"
                + "<script>var t=document.getElementById('t');"
                + "function post(s){try{chrome.webview.postMessage(s);}catch(e){}}"
                + FxJs()
                + "t.addEventListener('input',function(ev){fxInput(ev);post('T'+t.value);});"
                + "t.addEventListener('focus',function(){post('F');});"
                + "t.addEventListener('blur',function(){post('B');});"
                + "t.addEventListener('keydown',function(ev){if(ev.key==='Enter'&&!ev.shiftKey&&!ev.isComposing&&ev.keyCode!==229){ev.preventDefault();if(ev.ctrlKey||ev.metaKey){post('A');}else{post('S');}}});"
                + "var dragDepth=0;"
                + "document.addEventListener('dragenter',function(ev){ev.preventDefault();dragDepth++;document.body.classList.add('drag');post('G');});"
                + "document.addEventListener('dragover',function(ev){ev.preventDefault();if(ev.dataTransfer)ev.dataTransfer.dropEffect='copy';});"
                + "document.addEventListener('dragleave',function(ev){ev.preventDefault();dragDepth=Math.max(0,dragDepth-1);if(dragDepth===0){document.body.classList.remove('drag');post('H');}});"
                + "document.addEventListener('drop',function(ev){ev.preventDefault();dragDepth=0;document.body.classList.remove('drag');var fs=ev.dataTransfer&&ev.dataTransfer.files;if(!fs||!fs.length){post('H');return;}"
                + "var left=fs.length,got=[];function done(){if(--left===0){if(got.length)post('I'+JSON.stringify(got));else post('H');}}"
                + "for(var i=0;i<fs.length;i++){(function(f){var rd=new FileReader();rd.onload=function(){var s=String(rd.result||''),c=s.indexOf(',');got.push({n:f.name||'',b:c>=0?s.slice(c+1):''});done();};rd.onerror=done;rd.readAsDataURL(f);})(fs[i]);}});"
                + "window.__setText=function(v){t.value=v;lastVal=v||'';fxClear();};"
                + "window.__setPlaceholder=function(v){t.placeholder=v;};"
                + "window.__focus=function(){t.focus();};"
                + "t.focus();"
                + "</script></body></html>";
        }


        // ===== xQc 彩蛋（swarm it / zerg it / megacook）：触发规则、动画参数与 zergling 雪碧图移植自 Codex 桌面端 =====
        private const string FxZerglingB64 = "AAAAIGZ0eXBhdmlmAAAAAGF2aWZtaWYxbWlhZk1BMUEAAAGobWV0YQAAAAAAAAAvaGRscgAAAAAAAAAAcGljdAAAAAAAAAAAAAAAAFBpY3R1cmVIYW5kbGVyAAAAAA5waXRtAAAAAAABAAAALGlsb2MAAAAARAAAAgABAAAAAQAAAdAAAApGAAIAAAABAAAMFgAACY8AAABCaWluZgAAAAAAAgAAABppbmZlAgAAAAABAABhdjAxQ29sb3IAAAAAGmluZmUCAAAAAAIAAGF2MDFBbHBoYQAAAAAaaXJlZgAAAAAAAAAOYXV4bAACAAEAAQAAANdpcHJwAAAAsWlwY28AAAAUaXNwZQAAAAAAAAEAAAAAIAAAABBwaXhpAAAAAAMICAgAAAAMYXYxQ4EgAAAAAAATY29scm5jbHgAAgACAAGAAAAAFGlzcGUAAAAAAAABAAAAACAAAAAOcGl4aQAAAAABCAAAAAxhdjFDgQAcAAAAADhhdXhDAAAAAHVybjptcGVnOm1wZWdCOmNpY3A6c3lzdGVtczphdXhpbGlhcnk6YWxwaGEAAAAAHmlwbWEAAAAAAAAAAgABBAECgwQAAgQFBocIAAAT3W1kYXQKCTgdP/7SBAQDIDK4FBLAA444YlCCuCjxNm/CT8zemKom1RCatbm/0ZxbmcCGZZzBF0f8FyORUbx0aq6myIARthMXqIyiU6ImWa3McRLOuSQu42OnzjDZh96TFoLhmm7Qk+76G8hDak3d28wIb9eCqkmArd6rBJarmIz4KyeW3Y/YXy7KA/4sbJsBTR0FA2M3JNDlfxiIe9h6S2JDum7PCX37Mq55pDQUth2SSCPAVRuURX+p0TF3U+ywP0aEYQBIaJpglW8IIdDDWD6nwiEgPYBr/rn5RHYFmNVEJWDdbvbtwM0pdFDqcbqPG0RdETEUsYjzdP0FA0P9NJIDorlwIWeqbtEubptXTqvEU/O/+ZPPDaKdj9cb9GOyCIJV5q5at0pdX9G83ASG4bMDmxdrUvQBaNYiXDlohZ2p/eeoSN/44ZWUaBDShzha9d93lHTZPXzWDEAiteGnDlw2dKOF14bHaXGnkWZBFCqU6modgH+nNbVc9MzgvPFBUSRXDPFH/bjWUFEfImN7MUFwl9KbKUY7HyunoSYjCuMOGcTm+dOqalYU2D+ARjCWMWvHOvcHK8Ml5VV6rkpijjZEKFyQrcSu52izh0j6h4U+8DHrtIkayiwBWanFcUsy9cUgeyHH3cEyKos3Jvg9pJaYZLkxBasMrVTHxHe21SE0ZW3DKi5HCXcLoALgs5opBG7Vl9+Gg48EKY5GCgPL7xhwvQVfKLtWPPbCuGAQfczlqgcUV+5vTOunh21LUcJCjJ6pdCBdV6vdoflm/fjUDQTTRRuwrMlI5aLLlZbUTBCktZJvkEKv5xbdhs+Ryi3GlvrxxEQT5IA8oRnWk9YsZhMgNfdlvdtFZQdH1edfbcQbdog1xTe9SHOoYDX7K9cuzMHMxagZcJsrqRy4fcb0VU6KNiDjTuOtsOZwIz+OfbWd6no81tj8oT87O8RmRhtjm6Rm5AK6xPNlgIvDmsRA7DCmzcHUquMvCxa4pkB8lGl/HvXpp+MTYSspmx9fHR4LCTKoQuuJUStct1ocZ9jvOlnWUZMCGGJtHjcnVCn/ts9tnIpn+Iabx3oSnERREeDsLI25GqxYszvjvbcu6NG3BBHuG0UAGcsLVx+Xvk30dVyXK0XGV5u02ACRYhgQHh/0ExveaxS/b1IBWkdW2yQf73Msv6QJt7nKu4AH9k0SfaD+d79+ZqJAPFciCFN59Ts9Wd5LhUuMgN/D1GJ3166JSd9o0G5THdjptHp8zNcUtXSK1zOQRvQcsvHQeRGpMfs3vijJmSf4cThnycayofJxLWzVrpdc5vmZTHfjIgPRxeGDUAB61O+jTjwAXioOaGUQ1Or03LFE1o2+Qu6M6sRXztmiOxcqxtKvTSACBZiK/Q0/BXncsHRv5kA3ZoFk8DIto0KDtDNgZwvY27e5VbQ9UYwuq6i9oSC60CioJkoupjC+ErCWgT9iEl/+ms029uLdXrI972UdQe45SjrZZ01ag2lHtwM0E9TF2rBFzRgCy2PJiyrpOY89D3ktFZs1Xsy/iOVZTLUpG6YI9c+8M4KslCYkRlqpv5o+R/ukeJhDnH3ZAfsiBjXjdJgfLeNb0c8hY3AFxzlVFKyqe0v0UYusl+ufeQ02EuTHbx4xMVicH4wd9JE5ttfZTAy7V1OjUunR2cU3wABjaM0qvxytUnLLa4WyGipaCWMd8TTiLylxjIO4u4MyA4dihZqdmsMbneglJ5wIAmPC9aBeF70fub3C7yDTYRaocpo5rbfsof3enyIrnoLaVdJHx0d0NFqTScFm6l2nZPZcGhqw+btqLiw46kHtlAnJvAfGEJ3RKMaRyfpHvFyUstWlcbtlfynLu+nvf8G/v5oP3rnwwLuX8y0xc3RrHdXbiIGXTQRjgr2vUtVxDXn5nQdbJK1r6z3ZvxY8sU6BuHizVP40EWgU7Iz5/w4vNK6xVS4kjSUUpL9er585udKIkeLJVVI0Nf2DYZWPuhANuu4P8XjeudOw3qhA7G1/NdHnQWPP9X81oRh3PkWfEwscknsRBgFamlmGizKE/LookYObhugFmOZpHk87X4gtzWYtBQt4bumk6ue44EIWQeRXBjBUVLAL455NOUytN0oYcHtIQ8+scApWiHnwdrIReUOaOWHWRlQpbHN9GJBmSkip5H4pqkOhsijsssyNk/TdHrs8Lgkgq89il3qBVDTMAbnOGl5NkKMSHk2IuGXrT70sRoOfsMt4n+wHgtyVT7LBbsQP1cKTE+0pG25o437Cwlbbseye/z18kzn3IH1HFAfqarxE69S9eOIWDq6gR3oPYGhU/SCWWYS4yN+RpPOgBhRO5pbVnF9TWm4NZuBeWuCSadC1pPd4spvbWqczXmoGTDY2IwskL9loIRPOPhb8ogHj6h7IqIU+0dwcEUfEDzBeOEFej85kxwx36bNTW28nD+UF+TP2FHLinXIDHMRUCuqFAgTa08jDFa7A3NbU4dAmb+x5ESC7KhQWRBKIdaMtOiRJXhzshs1lHmqn1ZqUj6dFC66kla3JPkFgaZ7w3belrtbRmcvAGK71mb2KFihEVC8wgFRAJd25RWRd7No4l8QTe/Iux7fQ43iVOlfSFc5NTAbAtljFK5q35vTvgFWb2sYj/dQJBIQzbdZtquldzLTBTaja3/WUDzVO6hBzKTpsDCu2LSxuE8Ur4O1q2amU/V8tm8+W7f63XGE2qCNE68VzM+T+gY1U8Uw94PYDGtP0oQr1/qtwaD3c8Oj4wunymNFk1KiAttwU9TECtuThFvagnpTJVAkBE5gJYRVyhiPe8AoODx97+ENNIDR2120FD7sQ/j9sWsIkfY9IE7rlGEOths23hlAdWBcbS6Voz99yhj4Dox1WgmzkgH9iziWBTVxgYb3cgL5wXeaTvayE4XpZhYcej5c9McrU4I6gDFPU7ZhEM7ggP439UDmwZD83qmE1eUbAzt11JqmQMCGudFN+3iSyYfto8Qcc6aJg5OIf4nhLbAIPxK4z9CXKO8NkdN/tYjv+9Bj//HFJ+nk9Zd3+VR5EdcIMPShmIjXDbDLpJfAmE36/mCggPqHMsoryzb89nM3xKjGSArH86V9+KZog22kmk4nG0BvbqNg6RvvBEJiszm2Bhee+Q2ABdZi2hyNWRY/ctLN6C5hEcjVwQt3dl2K8wxFGh6ruxo8hN0cBLJcMOLyMmvWFGcFZ9h/776eAjUYWgbj7vhVzLwPoAS/qf14KlaJ/wJrdiyRtVxm5BlfPRgMV4Mb7CPhg4OhA11oeul6pExCjCAYxdyvUXEduPakdJb25u1Ymh5DIZEYT/YDdvO6CpAeCtQlUwn9EcFtL+X18SE+eL729OvMgyzqO8x+ws95SFRYw/IoABeooyJQnIK7BBR1Q8anhIY2mweNl1Oy6K9qG5IH6tW1S7CVROR8tLKN9VVaA6rPjLu0eQIatBkKJPJ/Rh87EKQkYtJJK+w2IXJ5VKKNWBOHacL5ntW0JDTCrRinx8mV7mDDBzDxyUKAmiAoJGB0//tMCAgCgMoETEgAMMJLo8TLfInCvbj3arvEAuruTtRD0nglrBsRCMIZvJBMwE5JfARDCGscFlLygqmz1TPQyLfWhzDeurf6KY+lB70K5QKL+yvIVEzx75GgyXINH6/aExtGb2tdB43+qgEZVRL5qP+HUGfjSq3mPKAUj/R3nnneKZtYvDRVHhwjFjx/XD58jyfhCuhrmnWqLK4FJ4xL7e8fKT4oiY3J2ZOA5KtxPcxSt7u3RfSo8lbiodk4HragyEjwxLvo5DjwDP9Izeu0hYr5SfSB0U6FFnoz5L9nu+chViAnYmBPLrpAgwSsYo83IGlP10ExZSYQyLd3YJFR01ReKhgT5uJf2tVUguUCl80MzfhH/uMC4Lb9ta8KnTgeerw3/2Nh5Y86iB42DDu8PIvQODacV+EjTIG5z4MyTAhEXSKZbbcyDOYWlol0uubBsb8+ieqQuDwx25lCYtsAZTgXotSbXMF/IK3s1evx+5uFbIcmh7ZkOJ6uPtWcJaW1Nd/UY5qG9QFU1AQzwiW7Wmhhr1fOdhm7UCZ8K7QsNYkcYa2V78Y5bjhEk2xZFmwD7LrDQRAZd9y80Q3SHP+Qaj86YJLEBzIzZ69x7qm42Ll1HbZK9Z+r6EDsZp4OZqZQyvdC5Y0cqbl6zsuw+N06GX5554EJ+WmtDYBeDRMXdjoP2SRtFSaExIlfPLoaxu0vvWHFGS5Ac9fvS+KtEM/cQJjzQo4j7EmZIVBsWblRkRnimscDT3BHQ10Ipg3tKMNJgtt0u0tAgJbKtydhQsOxvwQkzn01T9TFYne8JzQ2c4S0rYKTOqRL2AwZvliXUX42TgzpgxhO3nRmgHk1yhoxEz201LDr2Wj8Ir7O2+QyVUJ+YhCeOrOeet43HJadOlStQhzJaXVoJCaT8i1S9EnEMU4n2vJFCDzgK+qf/fXX0WtqDqKaXg+HguIrbw8y0numYMp+lngZ0oXCtEAW3MS5cvzUyTk9sve+FYY+9DBECPhzMK6zwHlk/g/WywPPjAFqkdjE67Nmjt3INrCoS6VtIjXoqpeksqerdnRBZXC6VAZsNSpSmVeKXrw+VElMofG03uz1Dm4YGh1g4Je8Gxpu5sDmPOoY513ZxmRH7l3MQnhRdKtZmY6S8ds/je1W3QVIPg9msQct7duYrX8WbdX3ACt1CRA2DtBjVGSsjxn9EVV5R+s9YWuPE6avlEDWkFZjKflQRp47DC4WuSGBQJTJ6/1UtBdrknpJPboONhzwZXcFf5aCssqwNoY1s1qgTzzRyiHNrJpx1gUAxkE2lVd8E1Prt4c6NKybwESqWwCNZSeVWCbz5/E3luDKLH/7BzH/+WYGu2TXtgj4VLD8I2BDi/6msivFh/aXdn57IzsPNb4NViNH8m5ivPXB7FMhGuLIAdrJkKcCdMXy818qDl9EiKXNXjeXYjExrnazR8Pc8Xwi9QUQvPx9KlRwuJmjO3LJpCTKVRm4ch4A0oVZNABIe5WLB+WNm7soZEdAfRUQGtwh1ASU6kesPGz590IxxV9oWMGjSWQyHC8V5QTqLgab5Jubq8t5ZIaeh3c6zRlNAmj6AhhGtPuvbcAjsgsIRxcZb86D1cMfTat7ef/3+U2Rx8IibbLafiVe78tLEAZY3irdiMmjqkK1h6zMK/4OkehJU8VTHuExpAPebdeAx3v4qW09eleX/BIDPn+KU4G66TFX9Ndc+zatRCee9z3a406k1MZ1kA+0gp9n1QBAc2cPuxUGjlIQOTu15tE6BvTlmQ/jTk0XUycbJ+tHOZECMJlJLfQkj1JA5osZQhHcQkp7T/DfcbUy6xpOUVRzAZ83shVfKJjA894oZm4kvBPJIkiw1+ohguD+f6eKE8pily+2b68lDqQ5blMaSQrd1hgzitm4gkeZLtQobtQwUhB+eczhZTXNow0N/amqaFQ1+QJTecbevsakyh22p+pr2Ud858JU1zOD3HUVcAS/YqRO9ZcYnbnhbZWcqv/jdBImu1+wIswZeLYcy/ryiTpYtYUzfjHLTaxTLMWIIEoXQRlmV2I/I7QYXxG+KSA1MgmwaLgtsgCxtag/EeC0Etkph2JEepF93y1T5awhbkOSzNy+V/4Vsfybd2sGE9Atozrrydy2ze0K2uVwb+qVSGKVbGtYjGGZYNzTk3jb41ScFbcdTaHb2G53P8fbpgmy/DtBtzlKQGQ1ND4t+o/VrMwymaEnAzeI0iOhGOo3A9cPSS2cO1W5mLrQTJjdgtxJmtAy8ujkbBMS7ExyfVMKO+qxpDvZfnJ1C+g/ISQIn5J+l930SyIuPkjCV0aDvgfMG4TMItFQoWVcQK306Ubjn8oWDta9PgwFLaCfyQPvD/4jdHpnohMBaXfMwEUKyT2JJkjJ1x6b9qJUB05FwuTU/BlIlXRMuxoJG+OEWHLLuiKE21n7A4+hc62lZc8thsqfY9VotZTnPQCwOtkZMlmZHFWTRyfpLPd5UkizpoO8ssVJhZEXiTVgOR0ynEAFPqDYyqgj7WFtCQmt3Jh/hibl9LaLOH1THzTWdpfQ7fMDUdT4hnbsOeeHY8kA5F3JeFtfxEAiMKriKJDm5xRmuYAd0fhuioGaCJ2kV4IhbZ8cVVml4aKDd6y2WAo7fGr5ttJPfyEL/suRo7wHQPOHk4ghKfPjOv6i/p3oymU/hfwgvlcG8uU7M2oN3iUXCR34rd/WwuLcXKi8TSKEqVcPFtM+0kMNTkDfe2A5IH1ehECPqh/XzaRHh3YhYiXo2O+ppzpnytenf1rsCiM+ab0MyoQyFjQO8FScdbTnSSfvli1uK5cXrgPvybm+HOEOIVEyL7IbwGtML8heJiwNjityBmRVm2nJffh3vcBj+7d/lgIcB8b4Nynb+Ql/uTwan4hl5lI6RE6rhAy0LuHvypxRiNCL3fkTqAlOsPc+b75yi+jr8SdUD8hpFKV485dsEZ5rp+6F8r+dCPvo2+qOtE0sMIMe3+4Y7mFe+h2Zr2L4Wp60qbOvotx5NJoFPKFzYOT6Yi88ZpJXlySq86BZXPfFYS7DR515I3W/4ZNUaNDKGmdiaQtuzUyHrCx/19qeqgw5V8rzKuEM0ydULJtnnaKgM2Bs2DR3/E8NFQaGPLT48Nwr2h+8n5uypxyHoIr5/H94ptMSNX1/15Qf//wGNUUujKtrQEa9okX6Y9ud74L8EDW6pluAtOET2z9I26bnojW03PDyusprrp7i74bsMxrZzeHfDjpdE4dHh4eEFX6LUnZ9NeqbA";

        private static string FxCss(string fg, string heat, bool dark)
        {
            return ""
                + "body.fx-hide #t{-webkit-text-fill-color:transparent}"
                + "#fx{position:fixed;left:0;top:0;right:0;bottom:0;pointer-events:none;z-index:20;overflow:hidden;font-size:14px;color:" + fg + ";}"
                + "#mir{position:fixed;left:0;top:0;visibility:hidden;pointer-events:none;}"
                + "#fx .art{position:absolute;left:0;top:0;width:0;height:0;pointer-events:none;user-select:none;z-index:20;font-size:14px;color:" + fg + ";}"
                + "#fx .txt{width:auto;height:auto;white-space:pre-wrap;overflow-wrap:break-word;word-break:normal;box-sizing:border-box;padding:10px 2px 0 2px;font-family:'Microsoft YaHei UI','Microsoft YaHei',sans-serif;font-size:14px;line-height:22px;letter-spacing:normal;word-spacing:normal;text-align:left;text-indent:0;text-transform:none;tab-size:8;font-weight:400;font-style:normal;}"
                + ":root{--mdur:800ms;--heat:" + heat + ";}"
                + ".sizzle{animation:sear calc(var(--mdur) * .5) linear;animation-delay:calc((7 - var(--midx)) * var(--mdur) * .05)}"
                + "@keyframes sear{0%,to{text-shadow:0 0 0 transparent}10%,68%{color:var(--heat);text-shadow:0 0 8px var(--heat);animation-timing-function:ease-out}}"
                + ".steam{position:absolute}"
                + ".steam>span{background:var(--heat);opacity:.8;width:10px;height:13px;display:block;transform:translate(-50%,-1.05em);mask:url(data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCA3IDkiIGZpbGw9Im5vbmUiPgogIDxwYXRoIGQ9Ik0zIDhDNyA1IDAgNCA0IDEiIHN0cm9rZT0iYmxhY2siIHN0cm9rZS13aWR0aD0iMS4yNSIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIi8+Cjwvc3ZnPgo=) 50%/contain no-repeat;animation:steam var(--mdur) linear both}"
                + "@keyframes steam{0%{opacity:0;transform:translate(-50%,-.65em) scaleY(.3)}38%{opacity:.9;transform:translate(-50%,-1.1em)}to{opacity:0;transform:translate(calc(1px - 50%),-1.6em)}}"
                + ".pointer{position:absolute;--touch:9px;--press:-3px;--aim:0deg;height:0}"
                + ".pointer:nth-child(2n){--touch:-8px;--press:3px;--aim:-180deg}"
                + ".pointer:first-child{--arc:-10px 13px}.pointer:nth-child(2){--arc:-7px 1px}.pointer:nth-child(3){--arc:-6px 4px}.pointer:nth-child(4){--arc:8px 0px}.pointer:nth-child(5){--arc:0 19px}.pointer:nth-child(6){--arc:-10px 2px}.pointer:nth-child(7){--arc:13px 8px}"
                + ".pointer>span{display:block;translate:0 var(--touch);animation:deploy var(--mdur) linear both}"
                + ".pointer>span:before,.pointer>span:after{content:'';background:" + fg + ";transform-origin:0 0;rotate:var(--aim);position:absolute;top:0;left:0}"
                + ".pointer>span:before{width:10px;height:13px;mask:url(data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI3IiBoZWlnaHQ9IjkiIHZpZXdCb3g9IjAgMCA3IDkiPgogIDxwYXRoIGQ9Ik0wIDAgNyA1SDMuOEw1LjQgOC4yIDMuOCA5IDIuMiA2IDAgOFoiLz4KPC9zdmc+Cg==) 0 0/100% 100% no-repeat;animation:aim var(--mdur) ease-in-out both}"
                + ".pointer>span:after{opacity:0;width:6px;height:8px;transform:translate(-100%);mask:url(data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI0IiBoZWlnaHQ9IjUiIHZpZXdCb3g9IjAgMCA0IDUiPgogIDxwYXRoIGQ9Ik0wIDFoMnYxSDBaIE0wLjY1IDMuNjVsMS41IC0xLjUgLjcgLjcgLTEuNSAxLjVaIi8+Cjwvc3ZnPgo=) 0 0/100% 100% no-repeat;animation:click var(--mdur) ease-out both}"
                + "@keyframes deploy{0%,7%{animation-timing-function:cubic-bezier(.25,.6,.55,1);translate:100% .44em}50%,73%,to{translate:0 var(--touch)}57%,63%{translate:0 calc(var(--touch) + var(--press))}}"
                + "@keyframes aim{0%,to{opacity:0}7%,86%{opacity:1}0%{scale:.65}0%,7%{translate:0;rotate:0deg}7%{scale:1}29%{translate:var(--arc);rotate:calc(.8 * var(--aim))}50%,to{translate:0;rotate:var(--aim)}}"
                + "@keyframes click{0%,54%{opacity:0;scale:.5}60%{opacity:.8;scale:.85}76%,to{opacity:0;scale:1.25}}"
                + ".ling{position:absolute;--edge:-1;--run:1.9em;--lag:0;--scuttle-time:calc(var(--mdur) * (1 - var(--lag)));--delay:calc(var(--mdur) * var(--lag));width:22px;height:22px;translate:-50% -50%}"
                + ".ling:nth-child(odd){scale:-1 1}"
                + ".ling:nth-child(2){--edge:1;--lag:.21}.ling:nth-child(3){--edge:1;--run:.8em;--lag:.06}.ling:nth-child(4){--run:.55em;--lag:.14}"
                + ".ling>span{contain:paint;height:100%;translate:calc(var(--run) * .32) calc(var(--edge) * .75em);display:block;animation:scuttle var(--scuttle-time) var(--delay) linear both}"
                + ".ling>span:before{content:'';background:url(data:image/avif;base64," + FxZerglingB64 + ") 0/100% 100% no-repeat;width:800%;height:100%;display:block;animation:stride var(--scuttle-time) var(--delay) steps(4) both}"
                + "@keyframes scuttle{0%{translate:0 calc(var(--edge) * .14em);rotate:calc(var(--edge) * 42deg);opacity:0}14%,79%{opacity:1}30%,45%{translate:calc(var(--run) * .32) calc(var(--edge) * .75em);rotate:calc(var(--edge) * 8deg)}69%{translate:calc(var(--run) * .78) calc(var(--edge) * .82em);rotate:calc(var(--edge) * -10deg)}to{translate:var(--run) 0;rotate:calc(var(--edge) * -52deg);opacity:0}}"
                + "@keyframes stride{0%{translate:0}30%,45%{animation-timing-function:steps(3,end);translate:-50%}86%,to{translate:-87.5%}}"
                + (dark ? "body.dark .ling{filter:brightness(1.35)}" : "")
                + "@media (prefers-reduced-motion:reduce){.sizzle{animation:none;color:var(--heat)}.steam>span,.pointer>span,.pointer>span:before,.pointer>span:after,.ling>span,.ling>span:before{animation:none}}";
        }

        private static string FxJs()
        {
            return ""
                + "var fx=document.getElementById('fx'),mir=document.getElementById('mir');"
                + "var lastVal='',composing=false,fxTimer=null,fxSnap=null,fxBox=null;"
                + "function fxClear(){if(fxTimer){clearTimeout(fxTimer);fxTimer=null;}fx.innerHTML='';fxSnap=null;fxBox=null;document.body.classList.remove('fx-hide');}"
                + "function fxMirror(text,start,phrase){"
                + "var cs=getComputedStyle(t),st=mir.style,tr=t.getBoundingClientRect();"
                + "st.position='fixed';st.left=tr.left+'px';st.top=tr.top+'px';st.width=t.clientWidth+'px';st.height='auto';"
                + "st.visibility='hidden';st.pointerEvents='none';st.boxSizing='border-box';st.border='0';st.margin='0';"
                + "st.padding=cs.paddingTop+' '+cs.paddingRight+' '+cs.paddingBottom+' '+cs.paddingLeft;"
                + "st.fontFamily=cs.fontFamily;st.fontSize=cs.fontSize;st.fontWeight=cs.fontWeight;st.lineHeight=cs.lineHeight;"
                + "st.letterSpacing=cs.letterSpacing;st.tabSize=cs.tabSize;st.whiteSpace='pre-wrap';st.overflowWrap='break-word';st.wordBreak='normal';"
                + "mir.textContent='';"
                + "mir.appendChild(document.createTextNode(text.slice(0,start)));"
                + "var spans=[];"
                + "for(var i=0;i<phrase.length;i++){var sp=document.createElement('span');sp.textContent=phrase[i];mir.appendChild(sp);spans.push(sp);}"
                + "mir.appendChild(document.createTextNode(text.slice(start+phrase.length)));"
                + "var mr=mir.getBoundingClientRect(),ox=tr.left-t.scrollLeft,oy=tr.top-t.scrollTop,out=[];"
                + "for(var i=0;i<phrase.length;i++){var r=spans[i].getBoundingClientRect();out.push({ch:phrase[i],left:r.left-mr.left+ox,top:r.top-mr.top+oy,right:r.right-mr.left+ox,cy:(r.top+r.bottom)/2-mr.top+oy});}"
                + "return out;}"
                + "t.addEventListener('scroll',function(){if(fxBox){var tr=t.getBoundingClientRect();fxBox.style.top=Math.round(tr.top-t.scrollTop)+'px';}});"
                + "function fxPlay(phrase,endPos){"
                + "fxClear();"
                + "var text=t.value,start=endPos-phrase.length;"
                + "if(start<0||endPos>text.length||text.slice(start,endPos)!==phrase)return;"
                + "var low=phrase.toLowerCase();"
                + "var effect=low==='megacook'?'sizzle':(low.indexOf('zerg')===0?'zerg':'swarm');"
                + "var L=fxMirror(text,start,phrase),letters=[];"
                + "for(var i=0;i<L.length;i++)if(/\\S/.test(L[i].ch))letters.push(L[i]);"
                + "var dur=800,r=phrase.search(/\\s/)-1,tr=t.getBoundingClientRect();"
                + "if(effect==='sizzle'){"
                + "var box=document.createElement('div');box.className='art txt';"
                + "box.style.left=Math.round(tr.left)+'px';box.style.top=Math.round(tr.top-t.scrollTop)+'px';box.style.width=t.clientWidth+'px';"
                + "box.appendChild(document.createTextNode(text.slice(0,start)));"
                + "var li=0;"
                + "for(var i=0;i<phrase.length;i++){var ch=phrase[i];if(!/\\S/.test(ch)){box.appendChild(document.createTextNode(ch));continue;}"
                + "var sp=document.createElement('span');sp.className='sizzle';sp.textContent=ch;sp.style.setProperty('--midx',String(li));sp.style.setProperty('--mdur',dur+'ms');box.appendChild(sp);li++;}"
                + "var suf=document.createTextNode(text.slice(endPos));box.appendChild(suf);"
                + "fx.appendChild(box);document.body.classList.add('fx-hide');"
                + "fxBox=box;fxSnap={start:start,end:start+phrase.length,phrase:phrase,node:suf};"
                + "var oi=-1;for(var k=0;k<letters.length;k++)if(letters[k].ch.toLowerCase()==='o')oi=k;"
                + "if(oi>=0){var o=letters[oi],s=document.createElement('div');s.className='art steam';s.style.left=Math.round(o.left)+'px';s.style.top=Math.round(o.cy)+'px';s.appendChild(document.createElement('span'));fx.appendChild(s);}"
                + "}else if(effect==='zerg'){"
                + "var idxs=[r,0,letters.length-1,r+1],art=document.createElement('div');art.className='art';"
                + "for(var k=0;k<idxs.length;k++){var lt=letters[idxs[k]];if(!lt)continue;var ling=document.createElement('div');ling.className='ling';ling.style.left=Math.round(lt.left)+'px';ling.style.top=Math.round(lt.cy)+'px';ling.appendChild(document.createElement('span'));art.appendChild(ling);}"
                + "fx.appendChild(art);"
                + "}else{"
                + "var m=letters[r],tt=letters[letters.length-1],multi=(tt.top-m.cy)>0,art=document.createElement('div');art.className='art';"
                + "for(var k=0;k<letters.length;k++){var lt=letters[k],rightX=(multi&&k<=r)?m.right:tt.right,w=Math.max(1,rightX-(lt.left+lt.right)/2);var p=document.createElement('div');p.className='pointer';p.style.left=Math.round((lt.left+lt.right)/2)+'px';p.style.top=Math.round(lt.cy)+'px';p.style.width=Math.round(w)+'px';p.appendChild(document.createElement('span'));art.appendChild(p);}"
                + "fx.appendChild(art);}"
                + "fxTimer=setTimeout(fxClear,dur+40);}"
                + "function fxCheck(ins,insStart){"
                + "var m=/[kt]([^\\p{L}\\p{M}\\p{N}\\p{Cf}_]?)$/iu.exec(ins);if(!m)return;"
                + "var trail=m[1]||'';"
                + "var pre=t.value.slice(Math.max(0,insStart-10),insStart)+ins.slice(0,ins.length-trail.length);"
                + "var h=/(?:^|[^\\p{L}\\p{M}\\p{N}\\p{Cf}_])(megacook|(?:swarm|zerg)[ \\u00a0]it)$/iu.exec(pre);if(!h)return;"
                + "var caret=insStart+ins.length-trail.length,next=t.value.slice(caret,caret+1);"
                + "if(next&&/^[\\p{L}\\p{M}\\p{N}\\p{Cf}_]/u.test(next))return;"
                + "fxPlay(h[1],caret);}"
                + "function fxInput(ev){"
                + "if(composing||(ev&&ev.isComposing))return;"
                + "var v=t.value,ins='',insStart=t.selectionEnd;"
                + "if(fxSnap){if(v.slice(fxSnap.start,fxSnap.end)===fxSnap.phrase){fxSnap.node.nodeValue=v.slice(fxSnap.end);}else fxClear();}"
                + "if(v.length>lastVal.length){var p=0;while(p<lastVal.length&&v[p]===lastVal[p])p++;var s=0;while(s<lastVal.length-p&&v[v.length-1-s]===lastVal[lastVal.length-1-s])s++;ins=v.slice(p,v.length-s);insStart=p;}"
                + "lastVal=v;"
                + "if(ins)fxCheck(ins,insStart);}"
                + "t.addEventListener('compositionstart',function(){composing=true;});"
                + "t.addEventListener('compositionend',function(){composing=false;fxInput();});";
        }
        private void Fire(bool accelerated)
        {
            if (!Busy && !accelerated && (_text.Trim().Length > 0 || _images.Count > 0) && planeState != 1)
            {
                planeState = 1;
                planeT = 0f;
                planeTick = Ui.NowMs();
                planeTimer.Start();
            }
            if (accelerated)
            {
                if (Accelerated != null) Accelerated(this, EventArgs.Empty);
                return;
            }
            if (Submit != null) Submit(this, EventArgs.Empty);
        }

        // 输入栏基础高度（不含待发送图片条），供 ChatPage 停靠时使用，避免写死像素
        public int BaseHeight { get { return FrameY + FrameH + FrameBot; } }

        private int FrameX()
        {
            int w = Width - 64;
            if (w > ColMax) return (Width - ColMax) / 2;
            return 32;
        }

        private Rectangle FrameRect()
        {
            int fx = FrameX();
            int fw = Math.Max(160, Width - fx * 2);
            int fy = FrameY + (_images.Count > 0 ? StripH : 0);
            return new Rectangle(fx, fy, fw, FrameH);
        }

        private void SyncHeight()
        {
            int want = FrameY + FrameH + FrameBot + (_images.Count > 0 ? StripH : 0);
            if (Height != want) Height = want;
            PerformLayout();
            ApplyPlaceholderToWeb();
            Invalidate();
        }

        // 来自 WebView2 拖放的文件（base64）；与 AddImageFiles 共用同一套校验与缩略图逻辑
        public void AddImageData(List<string[]> items)
        {
            if (items == null) return;
            long total = 0;
            for (int i = 0; i < _images.Count; i++) total += _images[i].Data.Length;
            foreach (var it in items)
            {
                if (_images.Count >= 16) break;
                try
                {
                    string name = it[0];
                    string b64 = it[1];
                    if (string.IsNullOrEmpty(b64)) continue;
                    int comma = b64.IndexOf(',');
                    if (comma >= 0 && b64.StartsWith("data:")) b64 = b64.Substring(comma + 1);
                    var bytes = Convert.FromBase64String(b64);
                    if (bytes.Length == 0 || bytes.Length > 4 * 1024 * 1024 || total + bytes.Length > 16 * 1024 * 1024) continue;
                    string mime = DetectImageMime(name, bytes);
                    if (mime == null) continue;
                    Image thumb;
                    using (var ms = new MemoryStream(bytes))
                    using (var src = Image.FromStream(ms))
                        thumb = new Bitmap(src);
                    _images.Add(new PendingImage { Path = name, Data = bytes, Mime = mime, Thumb = thumb });
                    total += bytes.Length;
                }
                catch { }
            }
            SyncHeight();
        }

        public void AddImageFiles(string[] paths)
        {
            if (paths == null) return;
            var files = new List<string>();
            foreach (var p in paths)
            {
                if (string.IsNullOrEmpty(p)) continue;
                try
                {
                    if (Directory.Exists(p))
                    {
                        foreach (var f in Directory.GetFiles(p))
                            files.Add(f);
                    }
                    else if (File.Exists(p)) files.Add(p);
                }
                catch { }
            }
            long total = 0;
            for (int i = 0; i < _images.Count; i++) total += _images[i].Data.Length;
            foreach (var p in files)
            {
                if (_images.Count >= 16) break;
                try
                {
                    var bytes = File.ReadAllBytes(p);
                    if (bytes.Length == 0 || bytes.Length > 4 * 1024 * 1024 || total + bytes.Length > 16 * 1024 * 1024) continue;
                    string mime = DetectImageMime(p, bytes);
                    if (mime == null) continue;
                    Image thumb;
                    using (var ms = new MemoryStream(bytes))
                    using (var src = Image.FromStream(ms))
                        thumb = new Bitmap(src);
                    _images.Add(new PendingImage { Path = p, Data = bytes, Mime = mime, Thumb = thumb });
                    total += bytes.Length;
                }
                catch { }
            }
            SyncHeight();
        }

        private static string DetectImageMime(string path, byte[] b)
        {
            if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
            if (b.Length >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return "image/webp";
            string ext = (Path.GetExtension(path) ?? "").ToLowerInvariant();
            if (ext == ".png") return "image/png";
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".webp") return "image/webp";
            return null;
        }

        public void ClearImages()
        {
            for (int i = 0; i < _images.Count; i++) { try { _images[i].Thumb.Dispose(); } catch { } }
            _images.Clear();
            _thumbHover = -1;
            SyncHeight();
        }

        public void RemoveImageAt(int i)
        {
            if (i < 0 || i >= _images.Count) return;
            try { _images[i].Thumb.Dispose(); } catch { }
            _images.RemoveAt(i);
            _thumbHover = -1;
            SyncHeight();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (web == null) return;
            var fr = FrameRect();
            // 文本区占左侧全部竖向空间（宽仍止于推理胶囊左 12px）；右下角保留推理等级胶囊与主按钮（距右/底各 8，间距 12）
            _sendRect = new Rectangle(fr.Right - SendRightPad - SendSize, fr.Bottom - SendBottomPad - SendSize, SendSize, SendSize);
            int pillRight = _sendRect.X - CtrlGap;
            _reasonRect = new Rectangle(pillRight - ReasonW, _sendRect.Y + (SendSize - ReasonH) / 2, ReasonW, ReasonH);
            int bx = fr.X + 14;
            int by = fr.Y + TextTop;
            int bw = _reasonRect.X - 12 - bx;
            int bh = TextH;
            if (bw < 60) bw = 60;
            if (bh < 24) bh = 24;
            web.SetBounds(bx, by, bw, bh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.WinBg)) g.FillRectangle(b, 0, 0, Width, Height);

            var fr = FrameRect();
            bool focusRing = _focused || _dragOver;
            if (focusRing)
            {
                // 聚焦/拖入时的外圈柔光：先铺一圈强调色半透明底，再盖凹槽本体，露出 3px 光环
                using (var gp = Ui.RoundRect(Rectangle.Inflate(fr, 3, 3), CardRadius + 3))
                using (var gb = new SolidBrush(Color.FromArgb(Theme.IsLight ? 38 : 30, Theme.Accent)))
                    g.FillPath(gb, gp);
            }
            DrawInputWell(g, fr);
            if (focusRing)
            {
                using (var p = Ui.RoundRect(fr, CardRadius))
                using (var pen = new Pen(Theme.AccentLine, 1.5f))
                    g.DrawPath(pen, p);
            }
            else if (_hoverBox)
            {
                using (var p = Ui.RoundRect(fr, CardRadius))
                using (var pen = new Pen(Color.FromArgb(Theme.IsLight ? 150 : 115, Theme.AccentLine), 1f))
                    g.DrawPath(pen, p);
            }

            DrawReasonPill(g);
            DrawPendingImages(g, fr);

            bool has = HasDraft();
            int cx = _sendRect.X + _sendRect.Width / 2;
            int cy = _sendRect.Y + _sendRect.Height / 2;
            if (Busy && !has)
            {
                // 运行中且草稿为空：同一个主按钮是红色停止键（对齐 DSH：空草稿停止、有草稿发送）
                Color stopCol = _hover ? Theme.DangerHover : Theme.Danger;
                using (var p = Ui.RoundRect(_sendRect, SendSize / 2))
                using (var b = new SolidBrush(stopCol))
                    g.FillPath(b, p);
                using (var p2 = Ui.RoundRect(new Rectangle(cx - 5, cy - 5, 10, 10), 2))
                using (var b2 = new SolidBrush(Theme.OnAccent))
                    g.FillPath(b2, p2);
                DrawSendRipple(g, _sendRect);
                DrawTip(g);
                return;
            }
            // 空闲 / 繁忙有草稿：同一个主按钮是发送键，繁忙时 ToolTip 标为「排队发送 / 插话发送」
            bool lit = has || planeState == 1; // 纸飞机飞出期间按钮保持高亮，落定后再回到禁用态
            Color btnCol = lit ? (_hover ? Theme.AccentHover : Theme.Accent) : Theme.BtnDisabledBg;
            using (var p = Ui.RoundRect(_sendRect, SendSize / 2))
            using (var b = new SolidBrush(btnCol))
                g.FillPath(b, p);
            DrawSendRipple(g, _sendRect);
            Color arrowCol = lit ? Theme.OnAccent : Theme.BtnDisabledFg;
            DrawSendPlane(g, cx, cy, arrowCol, _sendRect);
            DrawTip(g);
        }

        // 悬停气泡：卡片内、主按钮正上方，底部带小尾巴指向主按钮中心；
        // 强调色染色面 + 同系细描边 + 深强调色文字 + 柔和投影（随主题/强调色实时变化）
        private void DrawTip(Graphics g)
        {
            if (!_tipShown || string.IsNullOrEmpty(_tipText)) return;
            // 比推理等级胶囊（66×28）更小一号：高 24、圆角 8、8F 字、左右内边距 6（按无内边距实测字宽 → 约 63×24）
            int tw = TextRenderer.MeasureText(_tipText, tipFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width;
            int w = tw + 12;
            int h = 24;
            int x = _sendRect.Right - w;
            var fr = FrameRect();
            if (x < fr.X + 8) x = fr.X + 8;
            int y = _sendRect.Y - 11 - h;
            var r = new Rectangle(x, y, w, h);
            float tx = _sendRect.X + _sendRect.Width / 2f; // 尾巴对准主按钮中心
            float by = y + h - 1f;
            var tailIn = new PointF[] { new PointF(tx - 4.4f, by - 1.5f), new PointF(tx + 4.4f, by - 1.5f), new PointF(tx, by + 4.4f) };
            // 柔和投影：三层低透明度圆角轮廓叠出景深（尾巴同样带一点影子）
            for (int i = 2; i >= 0; i--)
            {
                var sr = new Rectangle(r.X - i, r.Y - i + 1, r.Width + i * 2, r.Height + i * 2);
                int a = i == 2 ? 9 : (i == 1 ? 12 : 15);
                using (var p = Ui.RoundRect(sr, 8 + i))
                using (var b = new SolidBrush(Color.FromArgb(a, 0, 0, 0)))
                    g.FillPath(b, p);
            }
            using (var b = new SolidBrush(Color.FromArgb(12, 0, 0, 0)))
                g.FillPolygon(b, new PointF[] { new PointF(tx - 5f, by + 1f), new PointF(tx + 5f, by + 1f), new PointF(tx, by + 6f) });
            // 气泡主体
            using (var p = Ui.RoundRect(r, 8))
            using (var b = new SolidBrush(Theme.SideSel))
                g.FillPath(b, p);
            using (var p = Ui.RoundRect(r, 8))
            using (var pen = new Pen(Theme.SideSelLine, 1f))
                g.DrawPath(pen, p);
            // 小尾巴：填充盖住底边描边，再补两条斜边
            using (var b = new SolidBrush(Theme.SideSel))
                g.FillPolygon(b, tailIn);
            using (var pen = new Pen(Theme.SideSelLine, 1f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[] { new PointF(tx - 5f, by), new PointF(tx, by + 5f), new PointF(tx + 5f, by) });
            }
            TextRenderer.DrawText(g, _tipText, tipFont, r, Theme.AccentInk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        // 凹槽底色：比页面底色再深一档（浅色主题为浅灰），与内阴影一起构成输入框的「凹槽」区分
        private static Color WellColor()
        {
            return Theme.IsLight ? Ui.Mix(Theme.WinBg, Color.Black, 0.045f) : Ui.Mix(Theme.WinBg, Color.Black, 0.40f);
        }

        // 手动逐行/逐列绘制透明渐隐：GDI+ LinearGradientBrush 在宽而矮的矩形上末行会出现回绕暗线，这里直接按像素行叠画
        private static void FillFadeRect(Graphics g, Rectangle r, Color col, bool vertical, bool fromStart)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            int n = vertical ? r.Height : r.Width;
            for (int i = 0; i < n; i++)
            {
                float t = n <= 1 ? 1f : (float)i / (n - 1);
                float k = fromStart ? (1f - t) : t;
                int a = (int)Math.Round(col.A * k);
                if (a <= 0) continue;
                using (var b = new SolidBrush(Color.FromArgb(a, col.R, col.G, col.B)))
                {
                    if (vertical) g.FillRectangle(b, r.X, r.Y + i, r.Width, 1);
                    else g.FillRectangle(b, r.X + i, r.Y, 1, r.Height);
                }
            }
        }

        // 自绘凹槽：底色 + 上/左/右内阴影 + 下沿内高光；阴影在文字区（WebView）边界处渐隐到 0，与网页底色无缝衔接
        private void DrawInputWell(Graphics g, Rectangle fr)
        {
            bool light = Theme.IsLight;
            using (var p = Ui.RoundRect(fr, CardRadius))
            using (var b = new SolidBrush(WellColor()))
                g.FillPath(b, p);
            var st = g.Save();
            try
            {
                using (var clip = Ui.RoundRect(fr, CardRadius)) g.SetClip(clip, CombineMode.Intersect);
                // 浅色主题底色本身已是浅灰，内阴影只做很轻的一层（太深会显得脏），深色主题保持原强度
                FillFadeRect(g, new Rectangle(fr.X, fr.Y, fr.Width, TextTop), Color.FromArgb(light ? 16 : 118, 0, 0, 0), true, true);
                FillFadeRect(g, new Rectangle(fr.X, fr.Y, 14, fr.Height), Color.FromArgb(light ? 9 : 66, 0, 0, 0), false, true);
                FillFadeRect(g, new Rectangle(fr.Right - 14, fr.Y, 14, fr.Height), Color.FromArgb(light ? 7 : 54, 0, 0, 0), false, false);
                // 下沿受光：沿圆角底边画一条 1px 内高光（只取底边一段）
                var st2 = g.Save();
                try
                {
                    g.SetClip(new Rectangle(fr.X, fr.Bottom - 3, fr.Width, 3), CombineMode.Intersect);
                    using (var hp = Ui.RoundRect(new Rectangle(fr.X, fr.Y - 1, fr.Width, fr.Height), CardRadius))
                    using (var pen = new Pen(Color.FromArgb(light ? 235 : 26, 255, 255, 255), 1f))
                        g.DrawPath(pen, hp);
                }
                finally { g.Restore(st2); }
            }
            finally { g.Restore(st); }
        }

        // 推理等级胶囊：自绘（替代原生 select），箭头随弹窗开合旋转
        private void DrawReasonPill(Graphics g)
        {
            if (_reasonRect.IsEmpty) return;
            bool act = _reasonHover || _reasonOpen;
            using (var p = Ui.RoundRect(_reasonRect, 9))
            using (var b = new SolidBrush(act ? Theme.PillHover : Theme.PillBg))
                g.FillPath(b, p);
            using (var p = Ui.RoundRect(_reasonRect, 9))
            using (var pen = new Pen(act ? Theme.Accent : Theme.PillBorder, 1f))
                g.DrawPath(pen, p);
            string lbl = ReasonLabel(_reason);
            var tr = new Rectangle(_reasonRect.X + 9, _reasonRect.Y, _reasonRect.Width - 20, _reasonRect.Height);
            TextRenderer.DrawText(g, lbl, reasonFont, tr, Theme.AccentInk,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            float ax = _reasonRect.Right - 11f;
            float ay = _reasonRect.Y + _reasonRect.Height / 2f + 0.5f;
            var st = g.Save();
            try
            {
                g.TranslateTransform(ax, ay);
                if (chevT > 0.001f) g.RotateTransform(chevT * 180f);
                using (var pen = new Pen(Theme.AccentInk, 1.5f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new PointF[] { new PointF(-4f, -1.6f), new PointF(0f, 2.4f), new PointF(4f, -1.6f) });
                }
            }
            finally { g.Restore(st); }
        }

        // 待发送图片预览条（位于输入框上方）
        private void DrawPendingImages(Graphics g, Rectangle fr)
        {
            _thumbRects.Clear();
            _thumbCloseRects.Clear();
            if (_images.Count == 0) return;
            int size = 46, gap = 8;
            int x = fr.X + 6;
            int y = FrameY + (StripH - size) / 2 + 2;
            for (int i = 0; i < _images.Count; i++)
            {
                var r = new Rectangle(x, y, size, size);
                _thumbRects.Add(r);
                using (var path = Ui.RoundRect(r, 10))
                {
                    var st = g.Save();
                    try
                    {
                        g.SetClip(path, CombineMode.Intersect);
                        using (var bg = new SolidBrush(Theme.InputDeep)) g.FillRectangle(bg, r);
                        var im = _images[i].Thumb;
                        if (im != null)
                        {
                            float sc = Math.Min((float)size / im.Width, (float)size / im.Height);
                            int dw = Math.Max(1, (int)(im.Width * sc)), dh = Math.Max(1, (int)(im.Height * sc));
                            g.DrawImage(im, r.X + (size - dw) / 2, r.Y + (size - dh) / 2, dw, dh);
                        }
                    }
                    finally { g.Restore(st); }
                }
                using (var path = Ui.RoundRect(r, 10))
                using (var pen = new Pen(_thumbHover == i ? Theme.AccentLine : Theme.InputLine, 1.1f))
                    g.DrawPath(pen, path);
                var cr = new Rectangle(r.Right - 15, r.Y - 3, 18, 18);
                _thumbCloseRects.Add(cr);
                using (var cb = new SolidBrush(_thumbHover == i ? Theme.Danger : Theme.BotBubble))
                    g.FillEllipse(cb, cr);
                using (var cpen = new Pen(_thumbHover == i ? Theme.OnAccent : Theme.TextSec, 1.4f))
                {
                    cpen.StartCap = LineCap.Round; cpen.EndCap = LineCap.Round;
                    int mx = cr.X + cr.Width / 2, my = cr.Y + cr.Height / 2;
                    g.DrawLine(cpen, mx - 3.5f, my - 3.5f, mx + 3.5f, my + 3.5f);
                    g.DrawLine(cpen, mx + 3.5f, my - 3.5f, mx - 3.5f, my + 3.5f);
                }
                x += size + gap;
            }
        }

        // 纸飞机图标：静止时居中；发送时向右上飞出并淡出，重新输入时从左侧滑回
        private void DrawSendPlane(Graphics g, int cx, int cy, Color col, Rectangle clipRect)
        {
            if (planeState == 1 && planeT >= 1f) return;
            float dx = 0f, dy = 0f, rot = 0f, sc = 1f, alpha = 1f;
            if (planeState == 1)
            {
                float p = Ui.Clamp01(planeT);
                if (p < 0.2f)
                {
                    float k = p / 0.2f;
                    dx = -3f * k; dy = 2f * k; rot = 7f * k;
                }
                else
                {
                    float k = (p - 0.2f) / 0.8f;
                    float e = k * k * (1.35f - 0.35f * k); // 先慢后快，像被甩出去
                    dx = -3f + 40f * e;
                    dy = 2f - 30f * e;
                    rot = 7f - 24f * e;
                    sc = 1f - 0.35f * e;
                    alpha = 1f - Ui.Clamp01(k * 1.25f);
                }
            }
            else if (planeState == 2)
            {
                float p = Ui.Clamp01(planeT);
                float e = Ui.EaseOutBack(p, 1.15f);
                dx = -34f * (1f - e);
                dy = 10f * (1f - e);
                rot = 10f * (1f - e);
                sc = 0.55f + 0.45f * e;
                alpha = Ui.Clamp01(p * 2.6f);
            }
            if (alpha <= 0.01f) return;
            var state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // 裁在按钮圆内：白底主题下飞机滑出圆外时不会因为白底白图而“消失”，出入都从圆边出现/离开
                using (var clipPath = Ui.RoundRect(clipRect, clipRect.Width / 2)) g.SetClip(clipPath, CombineMode.Intersect);
                g.TranslateTransform(cx + dx, cy + dy);
                if (Math.Abs(rot) > 0.01f) g.RotateTransform(rot);
                if (Math.Abs(sc - 1f) > 0.001f) g.ScaleTransform(sc, sc);
                float s = 1.04f;
                Func<float, float, PointF> P = delegate(float x, float y)
                {
                    return new PointF((x - 10f) * s, (y - 10f) * s + 0.4f);
                };
                Color c = Color.FromArgb((int)Math.Round(alpha * col.A), col.R, col.G, col.B);
                using (var pen = new Pen(c, 1.9f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    // 折痕：机头到中心
                    g.DrawLine(pen, P(17.5f, 2.5f), P(9f, 11f));
                    // 机身：机头 → 机尾 → 中心折点 → 左翼 → 机头
                    g.DrawLines(pen, new PointF[] {
                        P(17.5f, 2.5f), P(12.5f, 17.5f), P(9f, 11f), P(2.5f, 7.5f), P(17.5f, 2.5f) });
                }
            }
            finally { g.Restore(state); }
        }

        // 悬停提示文案：只写动作名（停止生成 / 排队发送 / 插话发送 / 发送消息），不带快捷键指引
        private void UpdateTip()
        {
            string txt = "";
            if (_hover) txt = Busy ? (HasDraft() ? BusySendLabel() : "停止生成") : "发送消息";
            if (txt == _tipText) return;
            _tipText = txt;
            if (_tipTimer != null) _tipTimer.Stop();
            if (_tipShown) { _tipShown = false; Invalidate(); }
            if (txt.Length > 0 && _tipTimer != null) _tipTimer.Start();
        }

        private void HideTip()
        {
            if (_tipTimer != null) _tipTimer.Stop();
            if (_tipShown) { _tipShown = false; Invalidate(); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_tipTimer != null) { try { _tipTimer.Stop(); _tipTimer.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = _sendRect.Contains(e.Location);
            bool hr = !_reasonRect.IsEmpty && _reasonRect.Contains(e.Location);
            int ht = -1;
            for (int i = 0; i < _thumbRects.Count; i++)
                if (_thumbRects[i].Contains(e.Location) || _thumbCloseRects[i].Contains(e.Location)) { ht = i; break; }
            if (h != _hover || hr != _reasonHover || ht != _thumbHover)
            {
                _hover = h;
                _reasonHover = hr;
                _thumbHover = ht;
                Cursor = (h || hr || ht >= 0) ? Cursors.Hand : Cursors.Default;
                UpdateTip();
                Invalidate();
            }
            bool hbox = FrameRect().Contains(e.Location);
            if (hbox != _hoverBox) { _hoverBox = hbox; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover || _hoverBox || _reasonHover || _thumbHover >= 0)
            {
                _hover = false; _hoverBox = false; _reasonHover = false; _thumbHover = -1;
                Cursor = Cursors.Default; Invalidate();
            }
            HideTip();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            bool onPill = !_reasonRect.IsEmpty && _reasonRect.Contains(e.Location);
            if (!onPill)
            {
                _reasonJustClosedByPill = false;
                FocusBox();
                return;
            }
            // 胶囊在鼠标按下时就开合：连点/双击时每次按下都能响应，不会被 DoubleClick 吞掉 Click
            if (e.Button != MouseButtons.Left) return;
            if (_reasonJustClosedByPill)
            {
                _reasonJustClosedByPill = false;
                if (Ui.NowMs() - _reasonClosedAt < 500) return;
            }
            OpenReason();
        }

        public void SetDragOver(bool on)
        {
            if (_dragOver == on) return;
            _dragOver = on;
            Invalidate();
        }

        private static string[] FilePathsFromDrag(DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return null;
            object o = e.Data.GetData(DataFormats.FileDrop);
            return o as string[];
        }

        public void HandleDragEnter(DragEventArgs e)
        {
            var paths = FilePathsFromDrag(e);
            if (paths != null && paths.Length > 0)
            {
                e.Effect = DragDropEffects.Copy;
                SetDragOver(true);
            }
        }

        public void HandleDragOver(DragEventArgs e)
        {
            var paths = FilePathsFromDrag(e);
            if (paths != null && paths.Length > 0)
            {
                e.Effect = DragDropEffects.Copy;
                if (!_dragOver) SetDragOver(true);
            }
        }

        public void HandleDragDrop(DragEventArgs e)
        {
            SetDragOver(false);
            var paths = FilePathsFromDrag(e);
            if (paths != null && paths.Length > 0) AddImageFiles(paths);
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            HandleDragEnter(e);
        }

        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            HandleDragOver(e);
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            SetDragOver(false);
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            HandleDragDrop(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            HideTip();
            for (int i = 0; i < _thumbCloseRects.Count; i++)
            {
                if (_thumbCloseRects[i].Contains(e.Location)) { RemoveImageAt(i); return; }
            }
            if (!_reasonRect.IsEmpty && _reasonRect.Contains(e.Location)) return;
            if (!_sendRect.Contains(e.Location)) return;
            if (Busy && !HasDraft())
            {
                StartRipple(e.Location);
                if (Stop != null) Stop(this, EventArgs.Empty);
            }
            else
            {
                if (HasDraft()) StartRipple(e.Location);
                Fire(false);
            }
        }
    }

    // 聊天模式分段：规则来自插件 data/settings.json（/api/seg 也读同一份；桌面端 设置 → 对话模式 → 聊天模式 里改），
    // 这里的默认值只是兜底；不依赖 QQ 插件
    static class QqSeg
    {
        private static Regex rx = new Regex(@".*?[—。？！~…\uFF5E\u301C]+|.+$", RegexOptions.Singleline | RegexOptions.Multiline);
        private static Regex cleanRx = new Regex(@"[—。？]");
        private static int maxSegLen = 500;
        private static bool enabled = true;
        private const int ChunkLen = 1500;
        private static string curPattern = @".*?[—。？！~…\uFF5E\u301C]+|.+$";
        private static string curCleanup = @"[—。？]";

        // 返回配置是否发生变化
        public static bool Configure(int maxLen, string pattern, string cleanup, bool on)
        {
            bool changed = false;
            try
            {
                if (on != enabled) { enabled = on; changed = true; }
                if (maxLen > 0 && maxLen != maxSegLen) { maxSegLen = Math.Min(maxLen, 500); changed = true; }
                if (!string.IsNullOrEmpty(pattern) && pattern != curPattern)
                {
                    var nrx = new Regex(pattern, RegexOptions.Singleline | RegexOptions.Multiline);
                    rx = nrx; curPattern = pattern; changed = true;
                }
                string cp = cleanup ?? "";
                if (cp != curCleanup)
                {
                    cleanRx = cp.Length == 0 ? null : new Regex(cp);
                    curCleanup = cp; changed = true;
                }
            }
            catch { /* 正则无效就继续用上一份可用的 */ }
            return changed;
        }

        public static List<string> Segments(string text)
        {
            var outp = new List<string>();
            if (text == null) return outp;
            var parts = new List<string>();
            if (enabled && text.Length <= maxSegLen)
            {
                foreach (Match m in rx.Matches(text))
                {
                    if (m.Length == 0) continue;
                    string s = cleanRx != null ? cleanRx.Replace(m.Value, "") : m.Value;
                    s = s.Trim();
                    if (s.Length > 0) parts.Add(s);
                }
            }
            else parts.Add(text);
            if (parts.Count == 0) parts.Add(text);
            foreach (string p in parts)
            {
                if (p.Length <= ChunkLen) { outp.Add(p); continue; }
                for (int i = 0; i < p.Length; i += ChunkLen)
                {
                    int len = Math.Min(ChunkLen, p.Length - i);
                    outp.Add(p.Substring(i, len));
                }
            }
            if (outp.Count == 0) outp.Add(text);
            return outp;
        }
    }

    // 滚轮增量换算：标准滚轮一格 = 120；远程控制软件（AweSun 等）的虚拟轮盘与触控板会发送 120 以下的小增量，
    // 按 delta/120 整数除法会得到 0 导致完全滚不动；这里按比例换算并累计小数余量，小增量连续发也能平滑滚动。
    static class WheelUtil
    {
        public static int Px(int delta, int stepPx, ref double carry)
        {
            if (delta == 0) return 0;
            double acc = carry + delta * stepPx / 120.0;
            int px = (int)Math.Truncate(acc);
            carry = acc - px;
            if (Math.Abs(carry) > 120.0) carry = 0;
            return px;
        }
    }

    // 可由 WheelRouter 按鼠标位置直接投递滚轮事件的控件（不必等它拿到键盘焦点）
    interface IWheelTarget
    {
        bool WheelAt(Point clientPoint, int delta);
    }

    public class ScrollPanel : Panel, IWheelTarget
    {
        protected int scrollY = 0;
        protected int contentHeight = 0;
        protected bool thumbHover = false;
        protected bool thumbDrag = false;
        private int dragStartY = 0;
        private int dragStartScroll = 0;

        public ScrollPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        protected int MaxScroll { get { int m = contentHeight - ClientSize.Height; return m < 0 ? 0 : m; } }

        public virtual void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            Invalidate();
        }

        protected void SetContentHeight(int h) { contentHeight = h; ClampScroll(); }
        protected void ClampScroll()
        {
            if (scrollY < 0) scrollY = 0;
            if (scrollY > MaxScroll) scrollY = MaxScroll;
        }

        public void ScrollBy(int dy) { scrollY += dy; ClampScroll(); Invalidate(); }
        public void ScrollToBottom() { scrollY = MaxScroll; Invalidate(); }
        public bool AtBottom() { return scrollY >= MaxScroll - 6; }

        protected Rectangle TrackRect()
        {
            return new Rectangle(ClientSize.Width - 12, 4, 6, Math.Max(10, ClientSize.Height - 8));
        }

        protected Rectangle ThumbRect()
        {
            if (contentHeight <= ClientSize.Height + 1 || ClientSize.Height <= 0) return Rectangle.Empty;
            var tr = TrackRect();
            int th = (int)((long)tr.Height * ClientSize.Height / contentHeight);
            if (th < 28) th = 28;
            if (th > tr.Height) th = tr.Height;
            int ms = MaxScroll;
            int ty = ms <= 0 ? 0 : (int)((long)(tr.Height - th) * scrollY / ms);
            return new Rectangle(tr.X, tr.Y + ty, tr.Width, th);
        }

        protected void DrawScroll(Graphics g)
        {
            if (contentHeight <= ClientSize.Height + 1) return;
            var tr = TrackRect();
            using (var p = Ui.RoundRect(tr, 3))
            using (var b = new SolidBrush(Theme.Track)) g.FillPath(b, p);
            var th = ThumbRect();
            if (th.Height > 0)
            {
                using (var p = Ui.RoundRect(th, 3))
                using (var b = new SolidBrush((thumbHover || thumbDrag) ? Theme.ThumbHover : Theme.Thumb))
                    g.FillPath(b, p);
            }
        }

        private double wheelCarry = 0;

        protected virtual bool HandleWheel(Point clientPoint, int delta)
        {
            int px = WheelUtil.Px(delta, 72, ref wheelCarry);
            if (px != 0) ScrollBy(-px);
            return true;
        }

        public bool WheelAt(Point clientPoint, int delta) { return HandleWheel(clientPoint, delta); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandleWheel(e.Location, e.Delta);
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (thumbDrag)
            {
                var tr = TrackRect();
                var th = ThumbRect();
                int range = tr.Height - th.Height;
                if (range > 0)
                {
                    int dy = e.Y - dragStartY;
                    int ns = dragStartScroll + (int)((long)dy * MaxScroll / range);
                    if (ns < 0) ns = 0;
                    if (ns > MaxScroll) ns = MaxScroll;
                    scrollY = ns;
                    Invalidate();
                }
            }
            else
            {
                bool hv = ThumbRect().Contains(e.Location);
                if (hv != thumbHover)
                {
                    thumbHover = hv;
                    Cursor = hv ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                var th = ThumbRect();
                if (th.Contains(e.Location))
                {
                    thumbDrag = true;
                    dragStartY = e.Y;
                    dragStartScroll = scrollY;
                }
                else if (TrackRect().Contains(e.Location) && contentHeight > ClientSize.Height)
                {
                    if (e.Y < th.Y) ScrollBy(-(int)(ClientSize.Height * 0.9));
                    else ScrollBy((int)(ClientSize.Height * 0.9));
                }
                Focus();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            thumbDrag = false;
            thumbHover = ThumbRect().Contains(e.Location);
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (thumbHover && !thumbDrag) { thumbHover = false; Invalidate(); }
            base.OnMouseLeave(e);
        }
    }

    public class TextLine
    {
        public int Start, Len, DispLen, X, Y, W, H;
    }

    // 文字排版：按词/字换行并记录每行位置，供自绘文本做字符级选中、高亮与复制
    static class TextLayouter
    {
        private static readonly Dictionary<string, int> widths = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> heights = new Dictionary<string, int>();
        private const TextFormatFlags MF = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        public static int LineHeight(Graphics g, Font f)
        {
            string k = f.Name + "|" + f.SizeInPoints.ToString("0.##") + "|" + f.Style;
            int h;
            if (heights.TryGetValue(k, out h)) return h;
            h = MeasureSize(g, "国Ag", f).Height;
            heights[k] = h;
            return h;
        }

        // 必须用带设备上下文（Graphics）的 MeasureText：不带 g 的重载每次调用都会多算一截内边距，
        // 逐字测量时误差累积，会导致气泡过宽、正文提前换行
        private static Size MeasureSize(Graphics g, string s, Font f)
        {
            if (g != null) return TextRenderer.MeasureText(g, s, f, new Size(100000, 100), MF);
            return TextRenderer.MeasureText(s, f, new Size(100000, 100), MF);
        }

        public static int Measure(Graphics g, string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            string k = f.Name + "|" + f.SizeInPoints.ToString("0.##") + "|" + f.Style + "|" + s;
            int w;
            if (widths.TryGetValue(k, out w)) return w;
            w = MeasureSize(g, s, f).Width;
            if (widths.Count > 30000) widths.Clear();
            widths[k] = w;
            return w;
        }

        private static bool IsCjk(char c)
        {
            return (c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFF00 && c <= 0xFFEF) || (c >= 0x3000 && c <= 0x303F);
        }

        private static int TokenLen(string s, int i)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) return 1;
            if (IsCjk(c)) return 1;
            int j = i + 1;
            while (j < s.Length)
            {
                char d = s[j];
                if (char.IsWhiteSpace(d) || d == '\r' || d == '\n' || IsCjk(d)) break;
                j++;
            }
            return j - i;
        }

        public static List<TextLine> Layout(Graphics g, string text, Font font, int maxWidth, int lineHeight)
        {
            if (text == null) text = "";
            if (maxWidth < 20) maxWidth = 20;
            var lines = new List<TextLine>();
            int n = text.Length;
            int i = 0, lineNo = 0;
            while (true)
            {
                if (i >= n)
                {
                    lines.Add(new TextLine { Start = n, Len = 0, DispLen = 0, Y = lineNo * lineHeight, W = 0, H = lineHeight });
                    break;
                }
                int lineStart = i;
                int curW = 0;
                while (i < n)
                {
                    char ch = text[i];
                    if (ch == '\n') break;
                    if (ch == '\r') { i++; continue; }
                    int tokLen = TokenLen(text, i);
                    string tok = text.Substring(i, tokLen);
                    int tw = Measure(g, tok, font);
                    if (curW + tw <= maxWidth) { curW += tw; i += tokLen; continue; }
                    if (i > lineStart) break;
                    // 单个超长词：按字符硬切
                    int k = 0;
                    while (k < tokLen)
                    {
                        int cw = Measure(g, text.Substring(i + k, 1), font);
                        if (k > 0 && curW + cw > maxWidth) break;
                        curW += cw; k++;
                    }
                    i += Math.Max(1, k);
                    break;
                }
                int len = i - lineStart;
                int disp = len;
                while (disp > 0 && text[lineStart + disp - 1] == '\r') disp--;
                lines.Add(new TextLine { Start = lineStart, Len = len, DispLen = disp, Y = lineNo * lineHeight, W = curW, H = lineHeight });
                lineNo++;
                if (i < n && text[i] == '\n') { i++; continue; }
                if (i >= n) break;
            }
            return lines;
        }
    }

    public class ChatView : ScrollPanel
    {
        private Font msgFont = new Font("Microsoft YaHei UI", 10F);
        private float msgFontSize = 10F;
        private string msgFontFamily = "Microsoft YaHei UI";
        // 对话字体是否覆盖工作模式的 AI 消息正文；默认关闭，关闭时工作模式 AI 使用默认字体家族，但字号仍跟随对话字号
        private bool overrideDshAiFont = false;
        private Font dshAiFont = new Font("Microsoft YaHei UI", 10F);
        private readonly Font labelFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        private readonly Font labelTimeFont = new Font("Microsoft YaHei UI", 7.5F);
        private readonly Font emptyTitle = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        private readonly Font emptySub = new Font("Microsoft YaHei UI", 9.5F);
        private List<Evt> events = new List<Evt>();
        private List<Evt> rawEvents = new List<Evt>();
        // 当前这轮运行的起点（unix ms，由 ChatPage 在观察到新一轮开始时记下；0 表示未知，回退到回合里用户消息的时间）
        // 新一轮刚开始、用户消息还没落进消息列表时，实时状态行会先挂在上一轮上，靠它避免显示上一轮累计的用时
        public long RunStartMs = 0;
        private string liveFull = "";
        private int liveShown = 0;
        private List<Block> blocks = new List<Block>();
        private readonly Font thinkFont = new Font("Microsoft YaHei UI", 9F);
        private readonly Font thinkLabelFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font thinkBodyFont = new Font("Microsoft YaHei UI", 9F);
        private readonly Font codeFont = new Font("Consolas", 9F);
        private readonly Dictionary<string, bool> thinkOpen = new Dictionary<string, bool>();
        private string thinkHoverKey = null;
        // 复制按钮与实时状态动画（参考 ui-moments 的 Copy Button 与加载动效）
        private System.Windows.Forms.Timer animTimer;
        private string copyHoverKey = null;   // 当前悬停的消息
        private long copyHoverAt = 0;         // 悬停开始时刻（淡入起点）
        private string copyFadeKey = null;    // 移开后正在淡出的消息
        private long copyFadeAt = 0;          // 移开时刻
        private string copyAnimKey = null;
        private long copyAnimAt = 0;
        private const int CopyDoneMs = 1600;
        private const int CopyHoverDelayMs = 180;  // 悬停多久后开始淡入
        private const int CopyLeaveDelayMs = 420;  // 移开多久后开始淡出（比淡入延迟长）
        private const int CopyAnimMs = 80;         // 淡入/淡出动画时长保持一致（最早淡入 130ms、淡出 200ms）
        // 新消息淡入
        private const int FadeMs = 260;
        private readonly Dictionary<string, long> fadeAt = new Dictionary<string, long>();
        private HashSet<string> lastSigs = new HashSet<string>();
        private System.Windows.Forms.Timer fadeTimer;
        private static long NowMs() { return DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond; }
        private Graphics layG = null;
        private int msgLineH;
        private int dshAiLineH;
        private readonly int thinkLineH;
        // 对话内关键词搜索：命中块下标、当前命中序号、用于重排后保持焦点的锚点
        private string searchQuery = "";
        private List<int> searchHits = new List<int>();
        private int searchIndex = -1;
        private string searchAnchor = "";
        public event Action SearchUpdated;
        public event Action Clicked;
        public int SearchHitCount { get { return searchHits.Count; } }
        public int SearchHitIndex { get { return searchIndex; } }
        // 文字选定/复制：锚点与焦点（块的 SelId + 块内字符偏移）
        private string selAId = null;
        private string selBId = null;
        private int selAOff = 0;
        private int selBOff = 0;
        private bool selDragging = false;
        // 拖拽选择自动滚动：记录最后指针位置，拖到可视区上/下边缘（或拖出可视区外）时逐帧滚动并限速
        private Point selDragPoint = Point.Empty;
        private string selAutoKey = null;
        private double selAutoCarry = 0;
        private long selAutoLastAt = 0;
        private const int SelScrollEdge = 26;         // 边缘感应带宽度（px）
        private const int SelScrollRampPx = 96;       // 越过边缘后速度从最慢升到最快的距离
        private const double SelScrollMinSpeed = 70;  // 最慢速度（px/s）
        private const double SelScrollMaxSpeed = 460; // 最快速度（px/s），速度上限
        private const int SelScrollMaxStep = 18;      // 单帧位移上限（px），限制速度
        private ContextMenuStrip selMenu;
        private const int PadX = 28;
        private const int ColMax = 860;
        private const int PadTop = 22;
        private const int Gap = 20;
        private const int SegGap = 10;
        private const int TimeH = 20;
        private const int LabelH = 20; // 气泡模式 AI 名字/绿点标签行高度
        private const TextFormatFlags TF = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

        // 消息显示方式：bubble = 气泡样式（QQ 分段）; dsh = 无气泡直排
        public bool DshMode = false;

        // 工作模式（dsh）展示策略，对应设置悬浮窗里的三项
        private string transcriptView = "standard"; // compact | standard | detailed | verbose
        private string collapseTiming = "completion"; // completion | next-input
        private string foldedReplies = "all"; // all | final
        private readonly Dictionary<string, bool> turnOpen = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> groupOpen = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> stepOpen = new Dictionary<string, bool>();

        // ===== DSH 展示策略（对齐 dsh-client-ui-chat/presentation-policy.ts） =====
        // 简洁：无实时详情、无已结算思考预览；标准：实时详情 + 预览；详细：同标准，但运行中隐藏组头直接显示正文；
        // 完全展开：不折叠整轮、无组头、全部平铺（实时详情关闭）。
        private bool P_FoldCompletedTurns { get { return transcriptView != "verbose"; } }
        private bool P_LiveProcessDetail { get { return transcriptView == "standard" || transcriptView == "detailed"; } }
        // 流式聚焦增强：标准/详细/完全展开都启用运行中逐字揭示与工具行自动展开（简洁模式保持极简不展开）
        private bool P_LiveAutoDetail { get { return transcriptView == "standard" || transcriptView == "detailed" || transcriptView == "verbose"; } }
        private bool P_SettledReasoningPreview { get { return transcriptView != "compact"; } }

        // 限高组正文（DSH: max-height min(400px, 50vh)，内部滚动 + 上下 24px 渐隐）
        private class GroupClip
        {
            public string Key;
            public int Y;          // 组正文顶部（内容坐标）
            public int H;          // 可见高度（限高）
            public int ContentH;   // 正文自然高度
            public int Scroll;     // 组内滚动偏移
            public bool Follow;    // 是否跟随底部增长（运行中的组）
            public bool Live;
        }
        private readonly List<GroupClip> groupClips = new List<GroupClip>();
        private readonly Dictionary<string, int> groupScroll = new Dictionary<string, int>();
        private readonly Dictionary<string, bool> groupFollow = new Dictionary<string, bool>();
        // 思考正文（Kind==3）自己的可视区滚动：限高后鼠标在正文上滚轮只滚正文，不带动限高组/外层
        private readonly Dictionary<string, int> reasonBodyScroll = new Dictionary<string, int>();
        private readonly Dictionary<string, int> reasonBodyMax = new Dictionary<string, int>();
        private readonly Dictionary<string, bool> reasonBodyFollow = new Dictionary<string, bool>();
        private double reasonBodyWheelCarry = 0;
        // 运行中组头标题最短保留 150ms（对齐 DSH PROCESS_TITLE_MINIMUM_MS）
        private readonly Dictionary<string, string> liveTitleShown = new Dictionary<string, string>();
        private readonly Dictionary<string, long> liveTitleShownAt = new Dictionary<string, long>();
        private const int GroupCapMax = 400;
        private const int GroupCapFade = 24;

        // ===== 流式聚焦增强（增量，借鉴 dsh-stream-focus 思路的 GDI+ 实现） =====
        // 思考正文逐字揭示：按经过时间归一化推进，单帧间隔过大视为丢帧并退回完整文本
        private const int RevealRateReasoning = 85;      // 思考正文揭示速度（字/秒）
        private const int RevealRateText = 70;           // 正文打字机基础速度（字/秒）
        private const double RevealDropGapMs = 120;      // 单帧间隔超过此值按丢帧处理
        private readonly Dictionary<string, int> revealShown = new Dictionary<string, int>();
        private readonly Dictionary<string, long> revealLastAt = new Dictionary<string, long>();
        private readonly Dictionary<string, double> revealCarry = new Dictionary<string, double>();
        // 运行中「已揭示高度」的高水位：流式块间隔不均时 revealShown 会暂时落后于变长后的正文，
        // 让高度/滚动回缩就会表现为思考过程反复上下跳动，这里保证运行中只上不下
        private readonly Dictionary<string, int> reasonRevealPeak = new Dictionary<string, int>();
        private readonly HashSet<string> liveReasonKeys = new HashSet<string>();
        private long liveRevealLastAt = 0;
        private double liveRevealCarry = 0;
        private int liveBuiltShown = 0;
        private long liveBuiltAt = 0;
        // 运行中组窗口：峰值高度（只增不减）+ 180ms 高度过渡
        private const int GroupAnimMs = 180;
        private readonly Dictionary<string, int> groupPeakH = new Dictionary<string, int>();
        private readonly Dictionary<string, int> groupAnimFrom = new Dictionary<string, int>();
        private readonly Dictionary<string, int> groupAnimTo = new Dictionary<string, int>();
        private readonly Dictionary<string, int> groupAnimCur = new Dictionary<string, int>();
        private readonly Dictionary<string, long> groupAnimStart = new Dictionary<string, long>();
        private bool groupAnimPending = false;
        // 行级展开/收起动画：自动开合 180ms 高度 + 透明度；手动点击即时切换（不进动画）
        private const int RowAnimMs = 180;
        private class RowAnimState { public int FromH; public int ToH; public int CurH; public long StartAt; }
        private readonly Dictionary<string, RowAnimState> rowAnim = new Dictionary<string, RowAnimState>();
        private readonly HashSet<string> rowAnimSeen = new HashSet<string>();
        private readonly Dictionary<string, StepRowLayout> stepDetailCache = new Dictionary<string, StepRowLayout>();
        private readonly HashSet<string> stepCacheSeen = new HashSet<string>();
        private bool rowAnimPending = false;
        // 增量重排缓存：流式输出时只重排最后一轮，前面已排好的轮次直接复用（避免每帧重排整段对话）
        private bool incValid = false;
        private int incTailBlockStart = -1;   // 上一帧最后一轮在 blocks 中的起始下标
        private int incTailClipStart = -1;    // 上一帧最后一轮开始前 groupClips 的数量
        private int incTailY = -1;            // 上一帧最后一轮开始时的 y
        private string incPrefixSig = "";     // 上一帧「最后一轮之前」的签名（事件 + 影响布局的视图状态）
        private int lastClientH = 0;          // 上次布局时的聊天区高度：OnResize 用它判断高度变化前是否在底部

        public void SetPresentation(string view, string timing, string folded)
        {
            if (view != "compact" && view != "standard" && view != "detailed" && view != "verbose") view = "standard";
            if (timing != "next-input") timing = "completion";
            if (folded != "final") folded = "all";
            if (view == transcriptView && timing == collapseTiming && folded == foldedReplies) return;
            var anchor = CaptureAnchor();
            transcriptView = view;
            collapseTiming = timing;
            foldedReplies = folded;
            // DSH：切换展示模式只改可见性与默认折叠策略，保留用户手动展开的组/思考/工具选择
            // （未手动操作过的项没有字典记录，会自然落到新策略的默认值）
            groupScroll.Clear();
            groupFollow.Clear();
            reasonBodyScroll.Clear();
            reasonBodyMax.Clear();
            reasonBodyFollow.Clear();
            reasonRevealPeak.Clear();
            rowAnim.Clear();
            stepDetailCache.Clear();
            rowAnimPending = false;
            RecalcAll();
            ApplyAnchor(anchor);
            Invalidate();
        }

        // 切换聊天模式 / 工作模式（或工作模式展示档位）时保留滚动位置：
        // 以视口顶部所在（或之后最近）的「事件块」为锚点，记录块内偏移，重排后按同一事件滚回去
        private struct ScrollAnchor
        {
            public string Id;     // 事件前缀（ThinkKey(ev)），跨模式一致
            public int Offset;    // 视口顶部相对锚点块顶部的偏移（可为负：锚点块在视口下方）
            public int AbsY;      // 切换前的绝对滚动位置（找不到锚点时的兜底）
            public bool Bottom;   // 切换前就在底部：切完保持底部
        }

        private static string AnchorId(Block b)
        {
            string s = b.SelId;
            if (string.IsNullOrEmpty(s)) return null;
            int p = s.LastIndexOf('|');
            if (p <= 0) return null;
            string pre = s.Substring(0, p);
            // 思考正文 R: / 步骤 ST: / 完全展开 VR:、VS: 只在工作模式存在，气泡模式没有对应块，不参与跨模式锚定
            if (pre.StartsWith("R:") || pre.StartsWith("ST:") || pre.StartsWith("VR:") || pre.StartsWith("VS:")) return null;
            return pre;
        }

        private ScrollAnchor CaptureAnchor()
        {
            var a = new ScrollAnchor { Id = null, Offset = 0, AbsY = scrollY, Bottom = AtBottom() };
            if (blocks.Count == 0) return a;
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (b.Y + b.H <= scrollY + 1) continue;
                string id = AnchorId(b);
                if (id == null) continue;
                a.Id = id;
                a.Offset = scrollY - b.Y;
                return a;
            }
            // 视口内没有事件块（例如停在很长过程组的中间）：往前找最近的事件块
            for (int i = blocks.Count - 1; i >= 0; i--)
            {
                var b = blocks[i];
                if (b.Y > scrollY) continue;
                string id = AnchorId(b);
                if (id == null) continue;
                a.Id = id;
                a.Offset = scrollY - b.Y;
                return a;
            }
            return a;
        }

        private void ApplyAnchor(ScrollAnchor a)
        {
            if (a.Bottom) { ScrollToBottom(); return; }
            if (!string.IsNullOrEmpty(a.Id))
            {
                for (int i = 0; i < blocks.Count; i++)
                {
                    if (AnchorId(blocks[i]) == a.Id)
                    {
                        scrollY = blocks[i].Y + a.Offset;
                        ClampScroll();
                        return;
                    }
                }
            }
            scrollY = a.AbsY;
            ClampScroll();
        }

        private class Block
        {
            public bool User;
            public string Text;
            public string Time;
            public int X, Y, W, H;
            public bool ShowTime;
            public int Kind;      // 0 正文/气泡, 1 深度思考标题, 2 行动列表（工具步骤）, 3 思考正文, 4 表格, 5 正文续块（无头像标签）
            public string Key;
            public bool Open;
            public bool HasBody;
            public bool Live;
            public long ThinkMs;
            public int StepCount;
            public List<TraceStep> Steps;
            public List<StepRowLayout> StepRows;
            public string Preview;            // 思考行折叠时标题后的首行预览（DSH settled/running reasoning preview）
            public string IconKind;           // 过程组/工具行左侧活动类别图标（read/commands/thinking…）
            public int ClipId = -1;           // 所属限高组正文（groupClips 下标），-1 表示不限高
            public long StartMs;              // 运行状态行：本轮开始时间（unix ms）
            public string StatusHead;         // 运行状态行前缀：等待响应中 / 深度求索中
            public int RevealChars = -1;      // 流式思考正文：当前已揭示字符数（-1 表示完整显示）
            public int ClipH = -1;            // 行级动画：只绘制块内前 ClipH 像素（-1 表示不裁剪）
            public int FullH = -1;            // 思考正文：完整内容高度（> H 时正文自己可滚，H 为可视区高度）
            public float AnimAlpha = 1f;      // 行级动画：透明度（1 为不透明）
            public bool Foldable;             // 整轮控件行是否可收起（无过程内容 / 运行中 / 插话轮次不可收起）
            public string SelId;
            public List<TextLine> Lines;
            public Font Font;
            public int LineH;
            public int TextX, TextY;
            public long FadeAt = -1;          // 新块淡入：出现的时刻（毫秒），-1 表示不淡入
            public bool ShowLabel;            // 工作模式下是否在块上方画人格名、使用状态圆点与时间
            public string PersonaId, PersonaName; // 这条回复由哪个人格生成
            // 表格块（Kind=4）：列边界 / 行边界（相对块内容原点）
            public int[] ColX, ColW, RowY, RowH;
            public int TableW, TableH;
            // 用户消息附带的图片（本地回显）：缩略图列表与布局矩形（相对图片区左上角）
            public List<Image> Images;
            public List<Rectangle> ImgRects;
            public int ImgH;
        }

        public ChatView()
        {
            BackColor = Theme.WinBg;
            msgLineH = TextLayouter.LineHeight(null, msgFont);
            dshAiLineH = TextLayouter.LineHeight(null, dshAiFont);
            thinkLineH = TextLayouter.LineHeight(null, thinkBodyFont);
            selMenu = new ContextMenuStrip();
            selMenu.Items.Add("复制", null, delegate { CopySelection(); });
            selMenu.Items.Add("全选", null, delegate { SelectAllText(); });
            selMenu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs ce)
            {
                selMenu.Items[0].Enabled = SelectedText().Length > 0;
            };
            ContextMenuStrip = selMenu;
            fadeTimer = new System.Windows.Forms.Timer();
            fadeTimer.Interval = 30;
            fadeTimer.Tick += delegate { if (!StepFade()) fadeTimer.Stop(); };
            animTimer = new System.Windows.Forms.Timer();
            animTimer.Interval = 33;
            animTimer.Tick += delegate
            {
                long now = NowMs();
                StepSelAutoScroll(now);
                if (copyAnimKey != null && now - copyAnimAt > CopyDoneMs) { copyAnimKey = null; copyAnimAt = 0; }
                if (copyFadeKey != null && now - copyFadeAt > CopyLeaveDelayMs + CopyAnimMs + 20) { copyFadeKey = null; copyFadeAt = 0; }
                bool hoverFading = copyHoverKey != null && now - copyHoverAt < CopyHoverDelayMs + CopyAnimMs + 20;
                // 流式聚焦增强：思考正文逐字揭示（直接改块字段，不触发重排）；正文打字机按节流重排
                StepReveal(now);
                if (liveShown != liveBuiltShown && now - liveBuiltAt >= 45)
                {
                    bool stickLive = AtBottom();
                    BuildShown();
                    if (stickLive) ScrollToBottom();
                }
                // 组窗口 / 行级高度过渡：动画期间逐帧重排（保持底部跟随）
                if (groupAnimPending || rowAnimPending)
                {
                    bool stickAnim = AtBottom();
                    RecalcAll();
                    if (stickAnim) ScrollToBottom();
                }
                if (!AnyLive() && copyAnimKey == null && copyFadeKey == null && !hoverFading && !groupAnimPending && !rowAnimPending && liveShown >= liveFull.Length && !selDragging) animTimer.Stop();
                Invalidate();
            };
        }

        private bool AnyLive()
        {
            for (int i = 0; i < blocks.Count; i++) if (blocks[i].Live) return true;
            return false;
        }

        private void SyncAnimTimer()
        {
            if (animTimer == null) return;
            long now = NowMs();
            bool hoverFading = copyHoverKey != null && now - copyHoverAt < CopyHoverDelayMs + CopyAnimMs + 20;
            bool need = AnyLive() || copyAnimKey != null || copyFadeKey != null || hoverFading
                || groupAnimPending || rowAnimPending || liveShown < liveFull.Length || selDragging;
            if (need) { if (!animTimer.Enabled) animTimer.Start(); }
            else if (animTimer.Enabled) animTimer.Stop();
        }

        public void SetDsh(bool dsh)
        {
            if (DshMode == dsh) return;
            var anchor = CaptureAnchor();
            DshMode = dsh;
            RecalcAll();
            ApplyAnchor(anchor);
            Invalidate();
        }

        // 消息正文（含分段气泡/工作模式正文）字体与字号：改完重排并重绘，选中状态保留
        // 字号始终作用于所有消息；工作模式 AI 的字体家族受 overrideDshAiFont 控制
        private void ApplyMsgFont()
        {
            var old = msgFont;
            var oldDsh = dshAiFont;
            try { msgFont = new Font(msgFontFamily, msgFontSize); }
            catch { msgFont = new Font("Microsoft YaHei UI", msgFontSize); }
            string dshFamily = overrideDshAiFont ? msgFontFamily : "Microsoft YaHei UI";
            try { dshAiFont = new Font(dshFamily, msgFontSize); }
            catch { dshAiFont = new Font("Microsoft YaHei UI", msgFontSize); }
            msgLineH = TextLayouter.LineHeight(null, msgFont);
            dshAiLineH = TextLayouter.LineHeight(null, dshAiFont);
            if (old != null) { try { old.Dispose(); } catch { } }
            if (oldDsh != null) { try { oldDsh.Dispose(); } catch { } }
            RecalcAll();
            Invalidate();
        }

        public void SetFontSize(float pt)
        {
            if (pt < 8.5f) pt = 8.5f;
            if (pt > 16f) pt = 16f;
            if (Math.Abs(pt - msgFontSize) < 0.01f) return;
            msgFontSize = pt;
            ApplyMsgFont();
        }

        public void SetMessageFont(string family)
        {
            if (string.IsNullOrEmpty(family)) family = "Microsoft YaHei UI";
            if (family == msgFontFamily && msgFont != null) return;
            msgFontFamily = family;
            ApplyMsgFont();
        }

        // 工作模式 AI 消息正文实际使用的字体/行高：字体家族受开关控制，字号始终跟随对话字号
        private Font DshAiFont { get { return dshAiFont; } }
        private int DshAiLineH { get { return dshAiLineH; } }

        public void SetOverrideDshAiFont(bool on)
        {
            if (overrideDshAiFont == on) return;
            overrideDshAiFont = on;
            ApplyMsgFont();
        }

        // ===== 关键词搜索 =====
        private static string BlockId(Block b)
        {
            if (b == null) return "";
            if (!string.IsNullOrEmpty(b.SelId)) return "S:" + b.SelId;
            if (!string.IsNullOrEmpty(b.Key)) return "K:" + b.Key;
            return "T:" + b.Kind + ":" + (b.Text ?? "");
        }

        private static bool IsSearchableBlock(Block b)
        {
            if (b == null || string.IsNullOrEmpty(b.Text)) return false;
            return b.Kind == 0 || b.Kind == 3 || b.Kind == 4 || b.Kind == 5;
        }

        private void RecomputeSearchHits()
        {
            searchHits.Clear();
            if (string.IsNullOrEmpty(searchQuery)) { searchIndex = -1; searchAnchor = ""; return; }
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (!IsSearchableBlock(b)) continue;
                if (b.Text.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0) searchHits.Add(i);
            }
            searchIndex = -1;
            if (searchHits.Count == 0) { searchAnchor = ""; return; }
            if (!string.IsNullOrEmpty(searchAnchor))
            {
                for (int k = 0; k < searchHits.Count; k++)
                    if (BlockId(blocks[searchHits[k]]) == searchAnchor) { searchIndex = k; break; }
            }
            if (searchIndex < 0) searchIndex = 0;
            searchAnchor = BlockId(blocks[searchHits[searchIndex]]);
        }

        public void SetSearch(string q)
        {
            q = q ?? "";
            if (q == searchQuery) return;
            searchQuery = q;
            searchAnchor = "";
            RecomputeSearchHits();
            ScrollToSearchHit();
            Invalidate();
            if (SearchUpdated != null) SearchUpdated();
        }

        public void StepSearch(bool forward)
        {
            if (searchHits.Count == 0) return;
            int n = searchHits.Count;
            searchIndex = forward ? (searchIndex + 1) % n : (searchIndex - 1 + n) % n;
            searchAnchor = BlockId(blocks[searchHits[searchIndex]]);
            ScrollToSearchHit();
            Invalidate();
            if (SearchUpdated != null) SearchUpdated();
        }

        private void ScrollToSearchHit()
        {
            if (searchIndex < 0 || searchIndex >= searchHits.Count) return;
            int bi = searchHits[searchIndex];
            if (bi < 0 || bi >= blocks.Count) return;
            var b = blocks[bi];
            int target = b.Y - Math.Max(48, (ClientSize.Height - b.H) / 2);
            if (target < 0) target = 0;
            if (target > MaxScroll) target = MaxScroll;
            scrollY = target;
            ClampScroll();
        }

        // 当前聊天人格：AI 消息上方的名称取消息自带的人格名（旧消息/实时消息回退到当前人格名），
        // 圆点按「这条回复的人格是否就是当前正在使用的人格」显示绿点/灰点
        public string ActivePersonaId = "";
        public string ActivePersonaName = "";
        public void SetPersona(string id, string name)
        {
            id = id ?? "";
            name = name ?? "";
            if (ActivePersonaId == id && ActivePersonaName == name) return;
            ActivePersonaId = id;
            ActivePersonaName = name;
            RecalcAll();
            Invalidate();
        }

        // 排版测量用的 Graphics：和 OnPaint 的 e.Graphics 同一窗口 DC，测量宽度才与绘制一致
        private Graphics LayoutG
        {
            get
            {
                if (layG == null)
                {
                    try { layG = Graphics.FromHwnd(Handle); } catch { layG = null; }
                }
                return layG;
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (layG != null) { try { layG.Dispose(); } catch { } layG = null; }
            base.OnHandleDestroyed(e);
        }

        private int ColLeft()
        {
            int w = ClientSize.Width - PadX * 2;
            if (w > ColMax) return PadX + (w - ColMax) / 2;
            return PadX;
        }

        private int ColWidth()
        {
            int w = ClientSize.Width - PadX * 2;
            return Math.Max(220, Math.Min(w, ColMax));
        }

        private int BubbleMaxWidth()
        {
            return (int)(ColWidth() * 0.72);
        }

        public void SetEvents(List<Evt> list)
        {
            bool stick = AtBottom();
            bool wasEmpty = events.Count == 0 && list.Count > 0;
            rawEvents = list;
            // 半截回复逐字放出来：live 文本一次来一截，这里攒着按 tick 慢慢追
            string live = "";
            if (list.Count > 0 && IsLiveEv(list[list.Count - 1])) live = list[list.Count - 1].text ?? "";
            if (live.Length < liveShown) { liveShown = 0; liveRevealLastAt = 0; liveRevealCarry = 0; }      // 新一轮，重头打
            liveFull = live;
            if (liveShown > liveFull.Length) liveShown = liveFull.Length;
            BuildShown();
            if (stick || wasEmpty) ScrollToBottom();
            Invalidate();
        }

        private void BuildShown()
        {
            var shown = new List<Evt>(rawEvents);
            if (shown.Count > 0 && IsLiveEv(shown[shown.Count - 1]))
            {
                var ev = shown[shown.Count - 1];
                string full = ev.text ?? "";
                int k = Math.Min(liveShown, full.Length);
                shown[shown.Count - 1] = new Evt
                {
                    role = ev.role, ts = ev.ts, id = ev.id, replyTs = ev.replyTs,
                    thinkMs = ev.thinkMs, steps = ev.steps, reasoning = ev.reasoning, reasonParts = ev.reasonParts,
                    interimParts = ev.interimParts,
                    personaId = ev.personaId, personaName = ev.personaName, liveStatus = ev.liveStatus,
                    text = k < full.Length ? full.Substring(0, k) + "▍" : full.Substring(0, k)
                };
            }
            events = shown;
            Recalc();
            liveBuiltShown = liveShown;
            liveBuiltAt = NowMs();
            SyncAnimTimer();
        }

        // 每 250ms 由 ChatPage 调一次；还在往外放字就返回 true
        public bool TickLive()
        {
            long now = NowMs();
            StepReveal(now);
            if (liveShown != liveBuiltShown)
            {
                bool stick = AtBottom();
                BuildShown();
                if (stick) ScrollToBottom();
                Invalidate();
            }
            return liveShown < liveFull.Length;
        }

        // ===== 流式聚焦增强：时间归一化揭示（思考正文 + 正文打字机） =====
        // 帧率无关：每帧按经过时间推进应揭示的字符数；单帧间隔过大（连续丢帧）直接落到完整文本。
        private void StepReveal(long now)
        {
            // 正文打字机（liveShown / liveFull）
            if (liveShown < liveFull.Length)
            {
                if (liveRevealLastAt <= 0) { liveRevealLastAt = now; liveRevealCarry = 0; }
                double dt = (now - liveRevealLastAt) / 1000.0;
                liveRevealLastAt = now;
                if (dt > RevealDropGapMs / 1000.0)
                {
                    liveShown = liveFull.Length;
                    liveRevealCarry = 0;
                }
                else if (dt > 0)
                {
                    int backlog = liveFull.Length - liveShown;
                    double rate = RevealRateText + Math.Min(260, backlog * 2.0);
                    liveRevealCarry += dt * rate;
                    int n = (int)liveRevealCarry;
                    if (n > 0)
                    {
                        liveRevealCarry -= n;
                        liveShown = Math.Min(liveFull.Length, liveShown + n);
                    }
                }
            }
            else
            {
                liveRevealLastAt = 0;
                liveRevealCarry = 0;
            }

            // 思考正文逐字揭示：只改块的 RevealChars 字段，由 DrawSelectable 按前缀绘制，不触发重排
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (b.Kind != 3 || !b.Live || string.IsNullOrEmpty(b.Key)) continue;
                string txt = b.Text ?? "";
                int full = txt.Length;
                if (full == 0) continue;
                int shown;
                if (!revealShown.TryGetValue(b.Key, out shown))
                {
                    shown = 0;
                    revealShown[b.Key] = 0;
                    revealLastAt[b.Key] = now;
                    revealCarry[b.Key] = 0;
                }
                long last;
                if (!revealLastAt.TryGetValue(b.Key, out last)) { last = now; revealLastAt[b.Key] = now; }
                double carry;
                if (!revealCarry.TryGetValue(b.Key, out carry)) carry = 0;
                double dtR = (now - last) / 1000.0;
                revealLastAt[b.Key] = now;
                if (dtR > RevealDropGapMs / 1000.0)
                {
                    shown = full;
                    carry = 0;
                }
                else
                {
                    if (shown > full) shown = full;
                    int backlog = full - shown;
                    if (backlog > 0 && dtR > 0)
                    {
                        double rate = RevealRateReasoning + Math.Min(800, backlog * 4.0);
                        carry += dtR * rate;
                        int n = (int)carry;
                        if (n > 0)
                        {
                            carry -= n;
                            shown = Math.Min(full, shown + n);
                        }
                    }
                }
                revealShown[b.Key] = shown;
                revealCarry[b.Key] = carry;
                b.RevealChars = shown < full ? shown : -1;
                // 运行中跟随底部时，正文滚动跟着「已揭示文字」的底部走：
                // 新字渐出多少，视口才往下走多少，不会按全文高度提前滚走、把刚出现的字顶出可视区
                if (b.FullH > b.H && b.SelId != null)
                {
                    bool follow;
                    if (reasonBodyFollow.TryGetValue(b.SelId, out follow) && follow)
                    {
                    int maxSc = Math.Max(0, b.FullH - b.H);
                    int cur;
                    if (!reasonBodyScroll.TryGetValue(b.SelId, out cur)) cur = 0;
                    int ns = Math.Max(cur, Math.Min(maxSc, RevealedBodyHeightOf(b) - b.H));
                    if (cur != ns)
                    {
                        reasonBodyScroll[b.SelId] = ns;
                        reasonBodyMax[b.SelId] = maxSc;
                    }
                    }
                }
            }
        }

        private void PruneRevealState()
        {
            if (revealShown.Count == 0) return;
            var dead = new List<string>();
            foreach (var k in revealShown.Keys) if (!liveReasonKeys.Contains(k)) dead.Add(k);
            foreach (var k in dead)
            {
                revealShown.Remove(k);
                revealLastAt.Remove(k);
                revealCarry.Remove(k);
                reasonRevealPeak.Remove(k + "|r");
            }
        }

        // 组窗口高度过渡：目标变化时从当前显示高度缓出到新目标（180ms），并标记动画期间继续重排
        private int StepGroupHeight(string key, int targetH)
        {
            int to, from, cur;
            long st;
            if (!groupAnimTo.TryGetValue(key, out to) || to != targetH)
            {
                if (!groupAnimCur.TryGetValue(key, out cur)) cur = targetH;
                if (targetH > cur && cur > 0)
                {
                    // 已展开的组内容继续变高（流式追加）：直接跟随，不做逐帧过渡，避免流式期间每帧整段重排
                    groupAnimFrom[key] = targetH;
                    groupAnimTo[key] = targetH;
                    groupAnimCur[key] = targetH;
                    groupAnimStart[key] = 0;
                    return targetH;
                }
                groupAnimFrom[key] = cur;
                groupAnimTo[key] = targetH;
                groupAnimCur[key] = cur;
                groupAnimStart[key] = NowMs();
                if (cur != targetH) groupAnimPending = true;
                return cur;
            }
            if (!groupAnimFrom.TryGetValue(key, out from)) from = targetH;
            if (!groupAnimStart.TryGetValue(key, out st)) st = 0;
            if (!groupAnimCur.TryGetValue(key, out cur)) cur = from;
            float t = st <= 0 ? 1f : (NowMs() - st) / (float)GroupAnimMs;
            if (t >= 1f)
            {
                groupAnimCur[key] = targetH;
                return targetH;
            }
            if (t < 0f) t = 0f;
            float e = 1f - (1f - t) * (1f - t);
            int h = (int)Math.Round(from + (targetH - from) * e);
            if (h < 1) h = 1;
            groupAnimCur[key] = h;
            groupAnimPending = true;
            return h;
        }

        private void ClearGroupAnim(string key)
        {
            groupAnimFrom.Remove(key);
            groupAnimTo.Remove(key);
            groupAnimCur.Remove(key);
            groupAnimStart.Remove(key);
        }

        // 行级高度动画：返回当前应占的高度，alpha 为同步透明度。
        // 只在「关闭 ↔ 展开」之间做 180ms 过渡；已经展开后内容继续变高（流式追加行）直接跟随，不重复动画。
        private int StepRowAnim(string key, int targetH, bool animate, out float alpha)
        {
            alpha = 1f;
            if (!animate)
            {
                rowAnim.Remove(key);
                rowAnimSeen.Add(key);
                return targetH;
            }
            rowAnimSeen.Add(key);
            RowAnimState st;
            if (!rowAnim.TryGetValue(key, out st))
            {
                if (targetH <= 0) return 0;
                st = new RowAnimState { FromH = 0, ToH = targetH, CurH = 0, StartAt = NowMs() };
                rowAnim[key] = st;
                rowAnimPending = true;
                alpha = 0f;
                return 0;
            }
            if (st.ToH != targetH)
            {
                if (st.ToH > 0 && targetH > 0)
                {
                    // 已展开、只是内容变高/变矮：直接跟随
                    st.FromH = targetH; st.ToH = targetH; st.CurH = targetH; st.StartAt = 0;
                    return targetH;
                }
                st.FromH = st.CurH;
                st.ToH = targetH;
                st.StartAt = NowMs();
            }
            if (st.StartAt <= 0)
            {
                alpha = 1f;
                return st.CurH;
            }
            float t = (NowMs() - st.StartAt) / (float)RowAnimMs;
            if (t >= 1f)
            {
                st.CurH = targetH;
                if (targetH <= 0) { rowAnim.Remove(key); return 0; }
                alpha = 1f;
                return targetH;
            }
            if (t < 0f) t = 0f;
            float e = 1f - (1f - t) * (1f - t);
            int cur = (int)Math.Round(st.FromH + (targetH - st.FromH) * e);
            if (cur < 0) cur = 0;
            st.CurH = cur;
            int full = Math.Max(1, Math.Max(st.FromH, st.ToH));
            alpha = Math.Min(1f, cur / (float)full);
            rowAnimPending = true;
            return cur;
        }

        private void PruneRowAnim()
        {
            if (rowAnim.Count > 0)
            {
                var dead = new List<string>();
                foreach (var k in rowAnim.Keys) if (!rowAnimSeen.Contains(k)) dead.Add(k);
                foreach (var k in dead) rowAnim.Remove(k);
            }
            if (stepDetailCache.Count > 0)
            {
                var deadC = new List<string>();
                foreach (var k in stepDetailCache.Keys) if (!stepCacheSeen.Contains(k)) deadC.Add(k);
                foreach (var k in deadC) stepDetailCache.Remove(k);
            }
        }

        private static bool KeyInTurns(string k, List<TurnInfo> turns)
        {
            for (int i = 0; i < turns.Count; i++)
                if (k.StartsWith(turns[i].Key + "|", StringComparison.Ordinal)) return true;
            return false;
        }

        private void PruneGroupCaches(List<TurnInfo> turns)
        {
            if (groupPeakH.Count > 0)
            {
                var deadPeak = new List<string>();
                foreach (var k in groupPeakH.Keys) if (!KeyInTurns(k, turns)) deadPeak.Add(k);
                foreach (var k in deadPeak) groupPeakH.Remove(k);
            }
            if (groupAnimTo.Count > 0)
            {
                var deadAnim = new List<string>();
                foreach (var k in groupAnimTo.Keys) if (!KeyInTurns(k, turns)) deadAnim.Add(k);
                foreach (var k in deadAnim) ClearGroupAnim(k);
            }
        }

        private static bool IsLiveEv(Evt ev)
        {
            return ev != null && ev.id != null && ev.id.StartsWith("__live");
        }

        private static string ThinkKey(Evt ev)
        {
            return string.IsNullOrEmpty(ev.id) ? ("ts:" + (ev.ts ?? "")) : ev.id;
        }

        private string HitThink(Point p)
        {
            if (!DshMode) return null;
            int wyRaw = p.Y + scrollY;
            foreach (var b in blocks)
            {
                GroupClip clip = (b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && (wyRaw < clip.Y || wyRaw >= clip.Y + clip.H)) continue;
                int wy = wyRaw + (clip != null ? clip.Scroll : 0);
                if (b.Kind == 1 && b.HasBody && p.X >= b.X - 4 && p.X <= b.X + b.W && wy >= b.Y - 2 && wy <= b.Y + b.H) return b.Key;
                if (b.Kind == 6 && b.Foldable && p.X >= b.X - 4 && p.X <= b.X + b.W && wy >= b.Y - 2 && wy <= b.Y + b.H) return b.Key;
                if (b.Kind == 7 && p.X >= b.X - 4 && p.X <= b.X + b.W && wy >= b.Y - 2 && wy <= b.Y + b.H) return b.Key;
                if (b.Kind == 2 && b.StepRows != null && p.X >= b.X - 6 && p.X <= b.X + b.W + 4)
                {
                    foreach (var rl in b.StepRows)
                    {
                        if (!rl.Expandable) continue;
                        int ry = b.Y + rl.RowY;
                        if (wy >= ry - 2 && wy <= ry + rl.RowH) return rl.Key;
                    }
                }
            }
            return null;
        }

        private Block FindBlockByKey(string key)
        {
            foreach (var b in blocks) if (b.Key == key) return b;
            return null;
        }

        // ===== 消息复制按钮（悬停显示，点击后图标从“剪贴板”变成“对勾”） =====
        private string BlockPersonaName(Block b)
        {
            string pname = string.IsNullOrEmpty(b.PersonaName) ? ActivePersonaName : b.PersonaName;
            if (pname.Length == 0) pname = "伴侣";
            return pname;
        }

        // 内容坐标系（未减滚动偏移）下复制按钮的矩形：
        // 有标签行的气泡（AI 第一段 / 用户气泡）在标签行时间旁并与时间对齐；
        // 气泡模式分段后续没有时间的气泡放在气泡右侧，竖向对齐单行气泡的居中高度；工作模式续块不重复放按钮
        private Rectangle CopyRect(Block b)
        {
            if (b == null || b.SelId == null || string.IsNullOrEmpty(b.Text) || b.Text.Trim().Length == 0) return Rectangle.Empty;
            if (b.Kind == 2 || b.Kind == 3 || b.Kind == 4 || b.Kind == 6 || b.Kind == 7 || b.Kind == 8) return Rectangle.Empty;
            if (b.ShowLabel && DshMode && !b.User)
            {
                // 工作模式 AI：复制按钮在标签行时间右侧，与时间同一行对齐
                string t = FmtTime(b.Time);
                int tw = t.Length > 0 ? TextRenderer.MeasureText(t, labelTimeFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width : 0;
                string pname = BlockPersonaName(b);
                int nw = TextRenderer.MeasureText(pname, labelFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                return new Rectangle(b.X + nw + 20 + tw + 10, b.Y, 20, 20);
            }
            if (b.User)
            {
                if (!b.ShowTime) return Rectangle.Empty;
                // 用户气泡：复制按钮在气泡左侧，竖向高度与 AI 气泡一致（单行气泡的居中高度）
                int ucy = b.Y + (msgLineH + 24) / 2;
                return new Rectangle(b.X - 28, ucy - 10, 20, 20);
            }
            if (DshMode) return Rectangle.Empty;
            // 气泡模式 AI 气泡（含首段与后续分段）：复制按钮统一在气泡右侧，竖向对齐单行气泡的居中高度
            int cy = b.Y + (msgLineH + 24) / 2;
            return new Rectangle(b.X + b.W + 8, cy - 10, 20, 20);
        }

        private GroupClip ClipAt(Point p)
        {
            if (!DshMode || groupClips.Count == 0) return null;
            int wy = p.Y + scrollY;
            for (int i = 0; i < groupClips.Count; i++)
            {
                var c = groupClips[i];
                if (wy >= c.Y && wy < c.Y + c.H) return c;
            }
            return null;
        }

        private string HitCopy(Point p)
        {
            if (ClipAt(p) != null) return null;
            int wy = p.Y + scrollY;
            foreach (var b in blocks)
            {
                var r = CopyRect(b);
                if (r.IsEmpty) continue;
                if (p.X >= r.X && p.X <= r.Right && wy >= r.Y && wy <= r.Bottom) return b.SelId;
            }
            return null;
        }

        // 悬停在整条消息（气泡 + 标签行 + 下方按钮行）上就算悬停，不需要精确瞄准按钮
        private string HitMsg(Point p)
        {
            if (ClipAt(p) != null) return null;
            int wy = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.SelId == null || string.IsNullOrEmpty(b.Text) || b.Text.Trim().Length == 0) continue;
                if (b.Kind == 2 || b.Kind == 3 || b.Kind == 4 || b.Kind == 6 || b.Kind == 7 || b.Kind == 8) continue;
                var cr = CopyRect(b);
                if (cr.IsEmpty) continue;
                if (p.X >= cr.X - 3 && p.X <= cr.Right + 3 && wy >= cr.Y - 3 && wy <= cr.Bottom + 3) return b.SelId;
                bool labelAbove = b.ShowLabel && !(DshMode && !b.User);
                int top = b.Y - (labelAbove ? LabelH : 0) - 2;
                int bot = b.Y + b.H + 2;
                if (p.X >= b.X - 6 && p.X <= b.X + b.W + 6 && wy >= top && wy <= bot) return b.SelId;
            }
            return null;
        }

        private void CopyBlock(Block b)
        {
            if (b == null || string.IsNullOrEmpty(b.Text)) return;
            try { Clipboard.SetText(b.Text); } catch { }
            copyAnimKey = b.SelId;
            copyAnimAt = NowMs();
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
            Invalidate();
        }

        private void DrawCopyButton(Graphics g, Block b, int sy)
        {
            var r = CopyRect(b);
            if (r.IsEmpty) return;
            r.Y += sy;
            if (r.Bottom < -4 || r.Y > ClientSize.Height + 4) return;
            string key = b.SelId;
            long now = NowMs();
            bool hov = copyHoverKey == key;
            bool anim = copyAnimKey == key;
            long dt = anim ? now - copyAnimAt : 99999;
            bool showCheck = anim && dt < CopyDoneMs;
            float ha;
            if (showCheck) ha = 1f;
            else if (hov) ha = Ui.Clamp01((now - copyHoverAt - CopyHoverDelayMs) / (float)CopyAnimMs);
            else if (copyFadeKey == key) ha = 1f - Ui.Clamp01((now - copyFadeAt - CopyLeaveDelayMs) / (float)CopyAnimMs);
            else return; // 常态不显示：悬停消息才出现，移开延迟淡出
            if (ha <= 0f) return;
            float p = showCheck ? Ui.Clamp01(dt / 360f) : 1f;
            Color baseCol = showCheck && p >= 1f ? Theme.Ok : (hov ? Theme.TextSec : Theme.TextTer);
            Color col = Color.FromArgb((int)(255f * ha), baseCol);
            float s = r.Width / 20f;
            Func<float, float, PointF> P = delegate(float x, float y) { return new PointF(r.X + x * s, r.Y + y * s); };
            // 剪贴板图标：出现阶段淡出
            if (!showCheck || p < 0.35f)
            {
                int a = showCheck ? (int)(255f * (1f - p / 0.35f)) : 255;
                if (a > 2)
                {
                    using (var pen = new Pen(Color.FromArgb((int)(a * ha), baseCol), 1.5f * s))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                        // 后面的那张纸（左上露出的边）
                        g.DrawLines(pen, new PointF[] {
                            P(13.5f, 6.5f), P(13.5f, 4.5f), P(12f, 3.5f), P(5f, 3.5f), P(3.5f, 5f),
                            P(3.5f, 12f), P(5f, 13.5f), P(6.5f, 13.5f) });
                        // 前面那张纸
                        using (var rp = Ui.RoundRectF(new RectangleF(r.X + 6.5f * s, r.Y + 6.5f * s, 10f * s, 10f * s), 2.5f * s))
                            g.DrawPath(pen, rp);
                    }
                }
            }
            // 对勾：出现阶段逐段画出
            if (showCheck && p > 0.15f)
            {
                float q = Ui.Clamp01((p - 0.15f) / 0.85f);
                PointF a = P(4.5f, 10.5f), m = P(8f, 14f), e2 = P(15.5f, 6.5f);
                using (var pen = new Pen(col, 1.9f * s))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    float q1 = Ui.Clamp01(q * 2f);
                    if (q1 > 0f)
                    {
                        var e1 = new PointF(a.X + (m.X - a.X) * q1, a.Y + (m.Y - a.Y) * q1);
                        g.DrawLine(pen, a, e1);
                    }
                    float q2 = Ui.Clamp01(q * 2f - 1f);
                    if (q2 > 0f)
                    {
                        var e3 = new PointF(m.X + (e2.X - m.X) * q2, m.Y + (e2.Y - m.Y) * q2);
                        g.DrawLine(pen, m, e3);
                    }
                }
            }
        }

        // 实时状态前的三点波动：宽度约 19px，垂直居中于 cy
        private static void DrawLiveDots(Graphics g, float x, float cy, long nowMs, Color col)
        {
            double t = (nowMs % 1100) / 1100.0;
            for (int i = 0; i < 3; i++)
            {
                double ph = t - i * 0.16;
                double bob = Math.Sin(ph * Math.PI * 2.0);
                if (bob < 0) bob = 0;
                float dy = (float)(-2.6 * bob);
                float a = (float)(0.42 + 0.58 * bob);
                float rr = 2.2f;
                using (var b = new SolidBrush(Color.FromArgb((int)(a * 255f), col)))
                    g.FillEllipse(b, x + i * 7f, cy + dy - rr, rr * 2f, rr * 2f);
            }
        }

        private static string FmtElapsed(long ms)
        {
            if (ms <= 0) return "";
            if (ms < 1000) return ms + " 毫秒";
            return (ms / 1000.0).ToString("0.0") + " 秒";
        }

        // ===== 文字选定 / 复制 =====
        private int SelBlockIndex(string id)
        {
            if (id == null) return -1;
            for (int i = 0; i < blocks.Count; i++) if (blocks[i].SelId == id) return i;
            return -1;
        }

        private bool GetSelRange(out string sId, out int sOff, out string eId, out int eOff)
        {
            sId = eId = null; sOff = eOff = 0;
            if (selAId == null || selBId == null) return false;
            int ia = SelBlockIndex(selAId), ib = SelBlockIndex(selBId);
            if (ia < 0 || ib < 0) return false;
            if (ia < ib || (ia == ib && selAOff <= selBOff)) { sId = selAId; sOff = selAOff; eId = selBId; eOff = selBOff; }
            else { sId = selBId; sOff = selBOff; eId = selAId; eOff = selAOff; }
            return true;
        }

        private bool BlockSelRange(Block b, out int from, out int to)
        {
            from = to = -1;
            if (b.SelId == null || b.Text == null) return false;
            string sId, eId; int sOff, eOff;
            if (!GetSelRange(out sId, out sOff, out eId, out eOff)) return false;
            if (sId == eId)
            {
                if (b.SelId != sId || eOff <= sOff) return false;
                from = Math.Max(0, Math.Min(sOff, b.Text.Length));
                to = Math.Max(0, Math.Min(eOff, b.Text.Length));
                return to > from;
            }
            if (b.SelId == sId) { from = Math.Max(0, Math.Min(sOff, b.Text.Length)); to = b.Text.Length; return to > from; }
            if (b.SelId == eId) { from = 0; to = Math.Max(0, Math.Min(eOff, b.Text.Length)); return to > from; }
            int i = SelBlockIndex(sId), j = SelBlockIndex(eId), k = SelBlockIndex(b.SelId);
            if (i >= 0 && j >= 0 && k > i && k < j) { from = 0; to = b.Text.Length; return to > from; }
            return false;
        }

        private string SelectedText()
        {
            string sId, eId; int sOff, eOff;
            if (!GetSelRange(out sId, out sOff, out eId, out eOff)) return "";
            if (sId == eId)
            {
                foreach (var b in blocks) if (b.SelId == sId && b.Text != null)
                {
                    int a = Math.Max(0, Math.Min(sOff, b.Text.Length));
                    int e = Math.Max(a, Math.Min(eOff, b.Text.Length));
                    return e > a ? b.Text.Substring(a, e - a) : "";
                }
                return "";
            }
            var sb = new StringBuilder();
            bool started = false;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Text == null) continue;
                if (b.SelId == sId)
                {
                    int a = Math.Max(0, Math.Min(sOff, b.Text.Length));
                    sb.Append(b.Text.Substring(a));
                    started = true;
                    continue;
                }
                if (b.SelId == eId)
                {
                    int e = Math.Max(0, Math.Min(eOff, b.Text.Length));
                    if (started) sb.Append("\n");
                    sb.Append(b.Text.Substring(0, e));
                    break;
                }
                if (started) { sb.Append("\n"); sb.Append(b.Text); }
            }
            return sb.ToString();
        }

        private int OffsetAt(Block b, int px, int wy)
        {
            if (b.Lines == null || b.Lines.Count == 0) return 0;
            int lx = px - (b.X + b.TextX);
            int ly = wy - (b.Y + b.TextY) + ReasonBodyScrollOf(b);
            TextLine ln = null;
            if (b.Kind == 4)
            {
                // 表格：每行每列位置不固定，按距离找最近的单元格行
                int best = int.MaxValue;
                foreach (var t in b.Lines)
                {
                    if (t.DispLen <= 0) continue;
                    int dy = ly < t.Y ? t.Y - ly : (ly > t.Y + t.H ? ly - (t.Y + t.H) : 0);
                    int dx = lx < t.X ? t.X - lx : (lx > t.X + t.W + 8 ? lx - (t.X + t.W + 8) : 0);
                    int d = dy * 1000 + dx;
                    if (d < best) { best = d; ln = t; }
                }
            }
            else
            {
                int li = ly < 0 ? 0 : ly / Math.Max(1, b.LineH);
                if (li >= b.Lines.Count) li = b.Lines.Count - 1;
                ln = b.Lines[li];
            }
            if (ln == null) return 0;
            string s = (b.Text ?? "").Substring(ln.Start, ln.DispLen);
            int target = lx - ln.X;
            if (target <= 0) return ln.Start;
            int bestK = 0, bestD = int.MaxValue;
            for (int k = 0; k <= s.Length; k++)
            {
                int w = TextLayouter.Measure(LayoutG, s.Substring(0, k), b.Font);
                int d = Math.Abs(w - target);
                if (d < bestD) { bestD = d; bestK = k; }
                if (w > target + 12) break;
            }
            return ln.Start + bestK;
        }

        private bool HitText(Point p, out string id, out int off)
        {
            id = null; off = 0;
            int wyRaw = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Lines == null) continue;
                GroupClip clip = (DshMode && b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && (wyRaw < clip.Y || wyRaw >= clip.Y + clip.H)) continue;
                int wy = wyRaw + (clip != null ? clip.Scroll : 0);
                if (p.X >= b.X && p.X <= b.X + b.W && wy >= b.Y && wy <= b.Y + b.H) { id = b.SelId; off = OffsetAt(b, p.X, wy); return true; }
            }
            Block near = null; int bestD = int.MaxValue; int nearWy = 0;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Lines == null) continue;
                GroupClip clip = (DshMode && b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && (wyRaw < clip.Y || wyRaw >= clip.Y + clip.H)) continue;
                int wy = wyRaw + (clip != null ? clip.Scroll : 0);
                int d = wy < b.Y ? b.Y - wy : (wy > b.Y + b.H ? wy - (b.Y + b.H) : 0);
                if (d < bestD) { bestD = d; near = b; nearWy = wy; }
            }
            if (near != null) { id = near.SelId; off = nearWy < near.Y ? 0 : (near.Text ?? "").Length; return true; }
            return false;
        }

        private void CopySelection()
        {
            string t = SelectedText();
            if (string.IsNullOrEmpty(t)) return;
            try { Clipboard.SetText(t); } catch { }
        }

        private void SelectAllText()
        {
            Block first = null, last = null;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Lines == null || string.IsNullOrEmpty(b.Text)) continue;
                if (first == null) first = b;
                last = b;
            }
            if (first == null) return;
            selAId = first.SelId; selAOff = 0;
            selBId = last.SelId; selBOff = (last.Text ?? "").Length;
            Invalidate();
        }

        private void DrawSelectable(Graphics g, Block b, int by, Font font, Color color)
        {
            int sx = b.X + b.TextX;
            int sy = by + b.TextY;
            if (b.Lines == null)
            {
                TDraw(g, b.Text ?? "", font, new Rectangle(sx, sy, Math.Max(10, b.W - b.TextX * 2), Math.Max(10, b.H - b.TextY * 2)), color, TF);
                return;
            }
            string text = b.Text ?? "";
            int lh = b.LineH > 0 ? b.LineH : msgLineH;
            int from, to;
            bool hasSel = BlockSelRange(b, out from, out to);
            int reveal = b.RevealChars;   // 流式思考正文逐字揭示：只绘制前 RevealChars 个字符（-1 为完整）
            for (int i = 0; i < b.Lines.Count; i++)
            {
                var ln = b.Lines[i];
                if (ln.DispLen <= 0) continue;
                int take = ln.DispLen;
                if (reveal >= 0)
                {
                    if (ln.Start >= reveal) break;
                    if (ln.Start + take > reveal) take = reveal - ln.Start;
                    if (take <= 0) continue;
                }
                string s = text.Substring(ln.Start, take);
                if (hasSel)
                {
                    int a = Math.Max(from, ln.Start);
                    int e = Math.Min(to, ln.Start + take);
                    if (e > a)
                    {
                        int x1 = sx + ln.X + TextLayouter.Measure(g, s.Substring(0, a - ln.Start), font);
                        int x2 = sx + ln.X + TextLayouter.Measure(g, s.Substring(0, e - ln.Start), font);
                        using (var hb = new SolidBrush(Theme.AccentSoft))
                            g.FillRectangle(hb, x1, sy + ln.Y + 2, Math.Max(1, x2 - x1), Math.Max(2, lh - 3));
                    }
                }
                TDrawP(g, s, font, new Point(sx + ln.X, sy + ln.Y), color, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }

        // 思考行标题绘制（展开/收起的「深度思考了 N 秒」标题行）
        private void DrawReasonHeader(Graphics g, Block b, int by)
        {
            bool hov = thinkHoverKey == b.Key;
            Color cc = hov ? Theme.TextSec : Theme.TextTer;
            if (b.HasBody)
            {
                DrawChevron(g, b.X + 4, by + 11, b.Open, cc, 1.4f);
            }
            string label;
            if (b.Live)
            {
                int sec = (int)(b.ThinkMs / 1000);
                label = sec > 0 ? ("深度思考中 · " + sec + " 秒") : "深度思考中…";
                if (b.StepCount > 0) label += " · 已行动 " + b.StepCount + " 步";
            }
            else
            {
                int sec = (int)Math.Round(b.ThinkMs / 1000.0);
                if (b.ThinkMs > 0 && sec < 1) sec = 1;
                label = sec > 0 ? ("深度思考了 " + sec + " 秒") : "深度思考";
                if (b.StepCount > 0) label += " · " + b.StepCount + " 个行动";
            }
            int lx = b.HasBody ? b.X + 14 : b.X + 2;
            if (b.Live) DrawLiveDots(g, lx, by + b.H / 2f, NowMs(), Theme.AccentInk);
            if (b.Live) lx += 25;
            var lsz = TextRenderer.MeasureText(label, thinkLabelFont, new Size(10000, 100), TextFormatFlags.NoPadding);
            TDraw(g, label, thinkLabelFont, new Rectangle(lx, by, Math.Min(lsz.Width + 2, Math.Max(10, b.W - (lx - b.X))), b.H), hov ? Theme.TextPri : (b.Live ? Theme.TextSec : Theme.TextTer),
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            // 折叠预览（DSH：标题后分隔点 + 首行摘要）
            if (!string.IsNullOrEmpty(b.Preview))
            {
                int px = lx + lsz.Width + 12;
                int pw = b.X + b.W - px;
                if (pw > 30)
                {
                    using (var db = new SolidBrush(Theme.TextTer)) g.FillEllipse(db, px - 7, by + 11, 2, 2);
                    TDraw(g, b.Preview, thinkLabelFont, new Rectangle(px, by, pw, b.H), Theme.ThinkText,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
            }
        }

        // 流式聚焦增强：运行中正文的行级底部渐隐 + 末行尾部字符淡入（GDI+ 用背景渐变近似 CSS Highlight 淡入）
        private void DrawLiveTextTail(Graphics g, Block b, int by)
        {
            if (!b.Live || b.Lines == null || b.Lines.Count == 0) return;
            int lh = b.LineH > 0 ? b.LineH : dshAiLineH;
            TextLine last = null;
            for (int i = b.Lines.Count - 1; i >= 0; i--)
                if (b.Lines[i].DispLen > 0) { last = b.Lines[i]; break; }
            if (last != null && last.W > 0)
            {
                int tail = Math.Min(42, last.W);
                int x1 = b.X + b.TextX + last.X + last.W - tail;
                int x2 = b.X + b.TextX + last.X + last.W + 2;
                int y1 = by + b.TextY + last.Y;
                var rr = new Rectangle(x1, y1, Math.Max(4, x2 - x1), lh);
                using (var lg = new LinearGradientBrush(new Rectangle(rr.X - 1, rr.Y, rr.Width + 2, rr.Height), Color.FromArgb(0, Theme.WinBg), Theme.WinBg, LinearGradientMode.Horizontal))
                    g.FillRectangle(lg, rr);
            }
            int bh = Math.Min(14, b.H);
            if (bh > 2)
            {
                var br = new Rectangle(b.X, by + b.H - bh, Math.Max(10, b.W), bh);
                using (var lg = new LinearGradientBrush(new Rectangle(br.X, br.Y - 1, br.Width, br.Height + 2), Color.FromArgb(0, Theme.WinBg), Theme.WinBg, LinearGradientMode.Vertical))
                    g.FillRectangle(lg, br);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.C) || keyData == (Keys.Control | Keys.Insert))
            {
                CopySelection();
                return true;
            }
            if (keyData == (Keys.Control | Keys.A))
            {
                SelectAllText();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ===== 工作模式：Markdown 表格排版 =====
        private static bool IsPipeLine(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length < 3 || s[0] != '|') return false;
            for (int i = 1; i < s.Length; i++) if (s[i] == '|') return true;
            return false;
        }

        private static bool IsTableSep(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length < 3 || s[0] != '|') return false;
            var cells = SplitTableRow(s);
            if (cells.Count == 0) return false;
            bool anyDash = false;
            foreach (var c in cells)
            {
                if (c.Length == 0) return false;
                foreach (char ch in c) if (ch != '-' && ch != ':' && ch != ' ') return false;
                if (c.IndexOf('-') >= 0) anyDash = true;
            }
            return anyDash;
        }

        private static List<string> SplitTableRow(string line)
        {
            string s = (line ?? "").Trim();
            if (s.StartsWith("|")) s = s.Substring(1);
            if (s.EndsWith("|")) s = s.Substring(0, s.Length - 1);
            var outp = new List<string>();
            foreach (var p in s.Split('|')) outp.Add(p.Trim());
            return outp;
        }

        private class AiSeg { public bool Table; public string Text; public List<List<string>> Rows; }

        // 把一条 AI 回复拆成「普通文字 / 表格」交替的片段，表格单独按行列排版
        private static List<AiSeg> SplitAiSegments(string text)
        {
            var outp = new List<AiSeg>();
            if (string.IsNullOrEmpty(text)) return outp;
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var plain = new StringBuilder();
            int i = 0;
            while (i < lines.Length)
            {
                if (IsPipeLine(lines[i]))
                {
                    int j = i;
                    var rows = new List<List<string>>();
                    while (j < lines.Length && IsPipeLine(lines[j]))
                    {
                        if (!IsTableSep(lines[j])) rows.Add(SplitTableRow(lines[j]));
                        j++;
                    }
                    if (rows.Count >= 1 && j - i >= 2)
                    {
                        string pt0 = plain.ToString().Trim('\n');
                        plain.Length = 0;
                        if (pt0.Trim().Length > 0) outp.Add(new AiSeg { Table = false, Text = pt0 });
                        outp.Add(new AiSeg { Table = true, Rows = rows });
                        i = j;
                        continue;
                    }
                }
                plain.Append(lines[i]);
                if (i < lines.Length - 1) plain.Append('\n');
                i++;
            }
            string pt = plain.ToString().Trim('\n');
            if (pt.Trim().Length > 0) outp.Add(new AiSeg { Table = false, Text = pt });
            return outp;
        }

        private void AddTableBlock(Evt ev, List<List<string>> rows, int baseX, int colW, ref int y, bool showLabel, int idx)
        {
            if (rows == null || rows.Count == 0) return;
            int avail = Math.Max(160, colW - 4);
            int cols = 0;
            foreach (var r in rows) if (r.Count > cols) cols = r.Count;
            if (cols == 0) return;
            const int padX = 10, padY = 6;
            int[] cw = new int[cols];
            for (int c = 0; c < cols; c++)
            {
                int mw = 0;
                foreach (var r in rows)
                {
                    if (c >= r.Count) continue;
                    int w = TextLayouter.Measure(LayoutG, r[c], DshAiFont);
                    if (w > mw) mw = w;
                }
                cw[c] = Math.Max(56, mw + padX * 2);
            }
            int total = 0;
            for (int c = 0; c < cols; c++) total += cw[c];
            if (total > avail)
            {
                // 太宽：按比例压缩，超出部分从最宽的列往下削
                double k = (double)avail / total;
                total = 0;
                for (int c = 0; c < cols; c++) { cw[c] = Math.Max(64, (int)(cw[c] * k)); total += cw[c]; }
                while (total > avail)
                {
                    int mi = 0;
                    for (int c = 1; c < cols; c++) if (cw[c] > cw[mi]) mi = c;
                    if (cw[mi] <= 64) break;
                    cw[mi]--; total--;
                }
            }
            int[] colX = new int[cols];
            int acc = 0;
            for (int c = 0; c < cols; c++) { colX[c] = acc; acc += cw[c]; }
            int tableW = acc;

            // 每个单元格按列宽换行，行高取该行最高的单元格
            var cellLines = new List<List<List<TextLine>>>();
            int[] rh = new int[rows.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                var rowList = new List<List<TextLine>>();
                int maxH = DshAiLineH + padY * 2;
                for (int c = 0; c < cols; c++)
                {
                    string cell = c < rows[r].Count ? rows[r][c] : "";
                    var ls = TextLayouter.Layout(LayoutG, cell, DshAiFont, Math.Max(20, cw[c] - padX * 2), DshAiLineH);
                    rowList.Add(ls);
                    int h = ls.Count * DshAiLineH + padY * 2;
                    if (h > maxH) maxH = h;
                }
                cellLines.Add(rowList);
                rh[r] = maxH;
            }
            int[] rowY = new int[rows.Count];
            int tableH = 0;
            for (int r = 0; r < rows.Count; r++) { rowY[r] = tableH; tableH += rh[r]; }

            // 文本用制表符/换行拼成一份 TSV，选区复制出来就是表格文本
            var sb = new StringBuilder();
            var lines = new List<TextLine>();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (c > 0) sb.Append('\t');
                    int startOff = sb.Length;
                    string cell = c < rows[r].Count ? rows[r][c] : "";
                    sb.Append(cell);
                    var ls = cellLines[r][c];
                    for (int li = 0; li < ls.Count; li++)
                    {
                        var l = ls[li];
                        if (l.DispLen <= 0) continue;
                        lines.Add(new TextLine
                        {
                            Start = startOff + l.Start, Len = l.Len, DispLen = l.DispLen,
                            X = colX[c] + padX + l.X, Y = rowY[r] + padY + l.Y, W = l.W, H = l.H
                        });
                    }
                }
                if (r < rows.Count - 1) sb.Append('\n');
            }

            int top = showLabel ? 20 : 0;
            var b = new Block();
            b.User = false;
            b.Kind = 4;
            b.ShowLabel = showLabel;
            b.PersonaId = ev.personaId;
            b.PersonaName = ev.personaName;
            b.Text = sb.ToString();
            b.Time = ev.ts;
            b.X = baseX;
            b.Y = y;
            b.W = tableW + 1;
            b.H = top + tableH + 1;
            b.SelId = ThinkKey(ev) + "|t" + idx;
            b.Lines = lines;
            b.Font = DshAiFont;
            b.LineH = DshAiLineH;
            b.TextX = 0;
            b.TextY = top;
            b.ColX = colX;
            b.ColW = cw;
            b.RowY = rowY;
            b.RowH = rh;
            b.TableW = tableW;
            b.TableH = tableH;
            blocks.Add(b);
            y += b.H + Gap;
        }

        private void DrawTable(Graphics g, Block b, int by)
        {
            if (b.ColX == null || b.RowY == null) return;
            int ox = b.X, oy = by + b.TextY;
            int cols = b.ColX.Length, rows = b.RowY.Length;
            using (var hb = new SolidBrush(Theme.TableHeadBg))
                g.FillRectangle(hb, ox, oy + b.RowY[0], b.TableW, b.RowH[0]);
            using (var pen = new Pen(Theme.TableLine, 1f))
            {
                for (int r = 0; r <= rows; r++)
                {
                    int ly = oy + (r == rows ? b.TableH : b.RowY[r]);
                    g.DrawLine(pen, ox, ly, ox + b.TableW, ly);
                }
                for (int c = 0; c <= cols; c++)
                {
                    int lx = ox + (c == cols ? b.TableW : b.ColX[c]);
                    g.DrawLine(pen, lx, oy, lx, oy + b.TableH);
                }
            }
            DrawSelectable(g, b, by, b.Font ?? msgFont, Theme.MsgText);
        }

        // ===== 工作模式：过程组引擎 =====
        private class ProcItem
        {
            public int Type; // 0 思考正文, 1 工具步骤
            public Evt Ev;
            public List<TraceStep> Steps; // Type == 1 时为本块包含的步骤（可被插话气泡切分）
            public string text;           // Type == 0 且来自分段思考时为本段文本（null 表示用 Ev.reasoning）
            public long StartMs;          // 分段思考：本段开始（毫秒时间戳；0 表示没有分段计时，回退整条事件耗时）
            public long EndMs;            // 分段思考：本段结束（毫秒时间戳；0 表示无法判断）
            public bool Running;          // 分段思考：本段是否为当前仍在流式输出的那一段（对齐 DSH：仅尾部 running）
        }

        private class ProcGroup
        {
            public bool IsReply;
            public bool IsSteer;        // 插话补充气泡：归入当前轮次，按时间位置混排在过程/回复流中
            public bool IsInterim;      // 工具前过程正文段：独立正文块（不合并进最终回复、不进折叠过程组）
            public Evt InterimEv;
            public Evt SteerEv;
            public Evt ReplyEv;
            public bool IsFinalReply;
            public List<ProcItem> Items = new List<ProcItem>();
            public string Key;
            public int StepCount;
            public bool HasReason;
            public bool Live;           // 组未结束（运行中）
            public bool Closed;         // 组已结束（被回复/插话/边界截断，或整轮已结束）
            public string Summary;
            public LiveStatus Status;   // 实时阶段：有值时组标题用 DSH 式动态文案
            public List<GroupCat> Cats; // 类别计数（次数降序，同数按首次出现）
        }

        private class GroupCat
        {
            public string Kind;
            public int Count;
        }

        // 工具步骤行布局：记住每行位置、展开状态与展开后的详情卡（参数/输出）排版
        private class StepRowLayout
        {
            public int Index;
            public int RowY;
            public int RowH = 24;
            public bool Open;
            public bool Expandable;   // 有输入或输出才可展开（DSH: preparing 不可展开）
            public string Key;
            public int DetailY;
            public int DetailH;
            public string DetailText;
            public List<TextLine> Lines;
            // DSH ioCard：左右两栏（标签 gutter + 内容），每段独立限高 150px 内部滚动
            public string InText, OutText;
            public List<TextLine> InLines, OutLines;
            public int LabelW;
            public int InSecH, InViewTop, InViewH, InContentH;
            public int OutSecTop, OutSecH, OutViewTop, OutViewH, OutContentH;
            public bool HasIn, HasOut, HasDivider;
            // DSH 命令终端卡：$ 命令行 + 输出体，限高内部滚动
            public bool TermCard;
            public string TermCmd;
            public List<TextLine> TermLines;
            public int TermContentH, TermViewH, TermOutTop;
            public int LineH = 17;
            public int PromptW;
            public int AnimH = -1;            // 行级动画：详情卡可见高度（-1 表示完整 DetailH）
            public float AnimAlpha = 1f;
            public StepRowLayout Clone() { return (StepRowLayout)MemberwiseClone(); }
        }

        private class TurnInfo
        {
            public int Start, End;
            public string Key;
            public bool Live;
            public bool HasProcess;
            public long Ms;
            public int StepCount;
            public long StartMs;    // 本轮第一条用户输入的时间（unix ms，0 表示未知）
            public long MaxMs;      // 本轮所有事件/步骤里最晚的时间（unix ms）
            public bool HasSteer;   // 首个过程证据之后还有插话输入（DSH：不能整轮折叠）
            public bool Interrupted;   // 轮次被中断（停止生成/出错）：整轮控件行显示「已中断」，进度保留可折叠
            public string InterruptReason;
            public List<Evt> Assistants = new List<Evt>();
            public long DurMs
            {
                get
                {
                    if (StartMs <= 0 || MaxMs <= StartMs) return 0;
                    return Math.Max(1000, MaxMs - StartMs);
                }
            }
        }

        private bool SettledPreview { get { return transcriptView != "compact"; } }

        private List<TurnInfo> BuildTurns()
        {
            var turns = new List<TurnInfo>();
            TurnInfo cur = null;
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                // 插话不是新一轮提问（对齐 DSH SteeringMessageNode：归入当前轮次）
                bool user = ev.role == "user" && !ev.steered;
                if (user || cur == null)
                {
                    cur = new TurnInfo();
                    cur.Start = i;
                    cur.Key = "t" + turns.Count + ":" + ThinkKey(ev);
                    turns.Add(cur);
                }
                cur.End = i + 1;
                long ems;
                if (TryUnixMs(ev.ts, out ems) && ems > cur.MaxMs) cur.MaxMs = ems;
                if (ev.role == "user" && !ev.steered)
                {
                    if (cur.StartMs <= 0 && TryUnixMs(ev.ts, out ems)) cur.StartMs = ems;
                    continue;
                }
                if (ev.role == "user" && ev.steered) cur.HasSteer = true;
                if (ev.role != "assistant") continue;
                cur.Assistants.Add(ev);
                bool hasSteps = ev.steps != null && ev.steps.Count > 0;
                bool hasReason = !string.IsNullOrEmpty(ev.reasoning) || (ev.reasonParts != null && ev.reasonParts.Count > 0);
                if (hasSteps || hasReason || (IsLiveEv(ev) && ev.liveStatus != null) || ev.interrupted) cur.HasProcess = true;
                if (ev.interrupted) { cur.Interrupted = true; if (!string.IsNullOrEmpty(ev.interruptReason)) cur.InterruptReason = ev.interruptReason; }
                if (hasSteps)
                {
                    cur.StepCount += ev.steps.Count;
                    for (int si = 0; si < ev.steps.Count; si++)
                    {
                        long sts;
                        if (ev.steps[si] != null && TryUnixMs(ev.steps[si].ts, out sts) && sts > cur.MaxMs) cur.MaxMs = sts;
                    }
                }
                if (IsLiveEv(ev))
                {
                    cur.Live = true;
                    if (ev.thinkMs > cur.Ms) cur.Ms = ev.thinkMs;
                }
                else if (ev.thinkMs > 0)
                {
                    cur.Ms += ev.thinkMs;
                }
            }
            return turns;
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string t = s.Replace("\r", "").Trim();
            int nl = t.IndexOf('\n');
            if (nl >= 0) t = t.Substring(0, nl).Trim();
            while (t.StartsWith("#")) t = t.Substring(1).Trim();
            if (t.Length > 90) t = t.Substring(0, 90) + "…";
            return t;
        }

        private static string InferCategory(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (Regex.IsMatch(n, "shell|exec|cmd|bash|terminal|pwsh")) return "commands";
            if (Regex.IsMatch(n, "run_code")) return "code";
            if (Regex.IsMatch(n, "read_image|vision|image|photo|picture")) return "readImage";
            if (Regex.IsMatch(n, "web_search|surf_search")) return "webSearch";
            if (Regex.IsMatch(n, "web_fetch|surf_read|browse|bilibili")) return "webFetch";
            if (Regex.IsMatch(n, "subagent")) return "subagents";
            if (Regex.IsMatch(n, "plan|goal|todo")) return "plan";
            if (Regex.IsMatch(n, "ask|question")) return "questions";
            if (Regex.IsMatch(n, "write|save|create|append")) return "write";
            if (Regex.IsMatch(n, "edit|patch")) return "edit";
            if (Regex.IsMatch(n, "search|query|find|grep|scholar|_inspect")) return "search";
            if (Regex.IsMatch(n, "read|cat|open|list|view|get_file")) return "read";
            return "tools";
        }

        // 组元信息（对齐 DSH process-activity.ts）：按 callId 去重统计各工具类别次数，按次数降序、同数保持首次出现顺序
        private void FillGroupMeta(ProcGroup g, bool closed)
        {
            g.Closed = closed;
            g.Live = !closed;
            g.StepCount = 0;
            g.HasReason = false;
            var cats = new List<GroupCat>();
            var seenIds = new HashSet<string>();
            foreach (var it in g.Items)
            {
                if (it.Type == 0) g.HasReason = true;
                if (it.Type != 1) continue;
                var sl = it.Steps ?? it.Ev.steps;
                if (sl == null) continue;
                foreach (var st in sl)
                {
                    string id = !string.IsNullOrEmpty(st.Id) ? st.Id : ((st.Name ?? "") + "|" + (st.ts ?? ""));
                    if (!seenIds.Add(id)) continue;
                    string c = string.IsNullOrEmpty(st.Category) ? InferCategory(st.Name) : st.Category;
                    GroupCat found = null;
                    for (int ci = 0; ci < cats.Count; ci++) if (cats[ci].Kind == c) { found = cats[ci]; break; }
                    if (found != null) found.Count++;
                    else cats.Add(new GroupCat { Kind = c, Count = 1 });
                }
            }
            // 次数降序（稳定：同数保持首次出现顺序）
            var ranked = new List<GroupCat>();
            var rest = new List<GroupCat>(cats);
            while (rest.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < rest.Count; i++) if (rest[i].Count > rest[best].Count) best = i;
                ranked.Add(rest[best]);
                rest.RemoveAt(best);
            }
            g.Cats = ranked;
            for (int i = 0; i < ranked.Count; i++) g.StepCount += ranked[i].Count;
            g.Summary = closed ? ClosedTitle(g) : "";
        }

        private class TlAtom
        {
            public int Kind; // 0 工具步骤, 1 思考正文, 2 回复, 3 插话气泡, 4 工具前过程正文段
            public Evt Ev;
            public TraceStep Step;
            public string Text; // Kind == 1 分段思考时的本段文本
            public long SortMs;
            public int Seq;
            public long StartMs;  // Kind == 1 分段思考：本段开始
            public long EndMs;    // Kind == 1 分段思考：本段结束
            public bool Running;  // Kind == 1 分段思考：本段是否为流式尾部
        }

        private static bool TryUnixMs(string ts, out long ms)
        {
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(ts, out dto)) { ms = dto.ToUnixTimeMilliseconds(); return true; }
            ms = 0;
            return false;
        }

        // 把本轮的工具步骤、分段思考、回复与插话气泡拆成原子项并按发生时间稳定排序
        private List<TlAtom> BuildTurnAtoms(TurnInfo turn)
        {
            var atoms = new List<TlAtom>();
            long lastMs = 0;
            for (int ei = turn.Start; ei < turn.End; ei++)
            {
                var ev = events[ei];
                long ms;
                long sortMs = TryUnixMs(ev.ts, out ms) ? ms : lastMs;
                if (sortMs > lastMs) lastMs = sortMs;
                if (ev.role == "user" && ev.steered)
                {
                    atoms.Add(new TlAtom { Kind = 3, Ev = ev, SortMs = sortMs, Seq = atoms.Count });
                }
                else if (ev.role == "assistant")
                {
                    long maxProcMs = 0;
                    if (ev.steps != null)
                    {
                        for (int si = 0; si < ev.steps.Count; si++)
                        {
                            var st = ev.steps[si];
                            long sms;
                            long sMs = TryUnixMs(st.ts, out sms) ? sms : lastMs;
                            if (sMs > lastMs) lastMs = sMs;
                            if (sMs > maxProcMs) maxProcMs = sMs;
                            atoms.Add(new TlAtom { Kind = 0, Ev = ev, Step = st, SortMs = sMs, Seq = atoms.Count });
                        }
                    }
                    long ams;
                    long aMs = TryUnixMs(ev.ts, out ams) ? ams : lastMs;
                    if (aMs > lastMs) lastMs = aMs;
                    // 回复原子的排序键 = 正文开始流出的时间（reply_ts）。实时态里 ev.ts 为空、旧的 aMs 只跟到最后一个工具步骤，
                    // 导致最后一段思考（ts 更晚）掉到回复下面；落盘后 ev.ts 又变成结束时间，思考整段跳到回复上面。
                    // 两处都改用同一个 reply_ts，回复位置从流式开始到落盘后都固定不动，新思考只会在它上方延续。
                    long rts0 = 0;
                    bool hasReplySort = !string.IsNullOrEmpty(ev.replyTs) && TryUnixMs(ev.replyTs, out rts0);
                    long replySortMs = hasReplySort ? rts0 : aMs;
                    if (ev.reasonParts != null && ev.reasonParts.Count > 0)
                    {
                        // 分段思考：每段独立计时（从本段开始到下一段开始 / 下一个工具步骤 / 回复时间），
                        // 只有仍在流式输出的最后一段算「思考中」（对齐 DSH ReasoningRow：streaming && i === last）
                        var partStarts = new List<long>();
                        int nonEmptyParts = 0;
                        for (int pi = 0; pi < ev.reasonParts.Count; pi++)
                        {
                            var rp0 = ev.reasonParts[pi];
                            long t0 = 0;
                            bool ok0 = rp0 != null && TryUnixMs(rp0.ts, out t0);
                            partStarts.Add(ok0 ? t0 : -1);
                            if (rp0 != null && !string.IsNullOrWhiteSpace(rp0.text)) nonEmptyParts++;
                        }
                        var stepTs = new List<long>();
                        if (ev.steps != null)
                        {
                            for (int si = 0; si < ev.steps.Count; si++)
                            {
                                long t1;
                                if (ev.steps[si] != null && TryUnixMs(ev.steps[si].ts, out t1)) stepTs.Add(t1);
                            }
                        }
                        bool evLive = IsLiveEv(ev);
                        bool evTextEmpty = string.IsNullOrEmpty(ev.text);
                        string livePhase = ev.liveStatus != null ? (ev.liveStatus.Phase ?? "") : "";
                        long replyMs = 0;
                        bool hasReplyMs = TryUnixMs(ev.replyTs, out replyMs) || (!evLive && TryUnixMs(ev.ts, out replyMs));
                        // reply_ts 被中间轮那段被丢弃的正文记早时，思考计时只算到本事件最后一个步骤为止
                        if (hasReplyMs && maxProcMs > replyMs) replyMs = maxProcMs;
                        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        int seenParts = 0;
                        for (int pi = 0; pi < ev.reasonParts.Count; pi++)
                        {
                            var rp = ev.reasonParts[pi];
                            if (rp == null || string.IsNullOrWhiteSpace(rp.text)) continue;
                            seenParts++;
                            long rMs = partStarts[pi] >= 0 ? partStarts[pi] : lastMs;
                            if (rMs > lastMs) lastMs = rMs;
                            if (rMs > maxProcMs) maxProcMs = rMs;
                            long pEnd = long.MaxValue;
                            for (int pj = pi + 1; pj < partStarts.Count; pj++)
                                if (partStarts[pj] > rMs) { pEnd = Math.Min(pEnd, partStarts[pj]); break; }
                            for (int sj = 0; sj < stepTs.Count; sj++)
                                if (stepTs[sj] > rMs) { pEnd = Math.Min(pEnd, stepTs[sj]); break; }
                            if (hasReplyMs && replyMs > rMs) pEnd = Math.Min(pEnd, replyMs);
                            bool lastPart = seenParts == nonEmptyParts;
                            // 尾部这一段仍在思考：没有后续步骤/正文，且阶段仍是思考（或拿不到阶段时按未结束处理）
                            bool running = evLive && lastPart && pEnd == long.MaxValue && evTextEmpty
                                && (livePhase == "" || livePhase == "reasoning" || livePhase == "waiting_model");
                            long pEndVal = pEnd == long.MaxValue ? (running ? nowMs : rMs) : pEnd;
                            atoms.Add(new TlAtom { Kind = 1, Ev = ev, Text = rp.text, SortMs = rMs, Seq = atoms.Count,
                                StartMs = rMs, EndMs = pEndVal, Running = running });
                        }
                    }
                    else if (!string.IsNullOrEmpty(ev.reasoning))
                    {
                        atoms.Add(new TlAtom { Kind = 1, Ev = ev, SortMs = aMs, Seq = atoms.Count });
                    }
                    if (ev.interimParts != null)
                    {
                        for (int ii = 0; ii < ev.interimParts.Count; ii++)
                        {
                            var ip = ev.interimParts[ii];
                            if (ip == null || string.IsNullOrWhiteSpace(ip.text)) continue;
                            long ims;
                            long iMs = TryUnixMs(ip.ts, out ims) ? ims : lastMs;
                            atoms.Add(new TlAtom { Kind = 4, Ev = ev, Text = ip.text, SortMs = iMs, Seq = atoms.Count });
                        }
                    }
                    if (!string.IsNullOrEmpty(ev.text))
                    {
                        // DSH 语义：同一轮里过程（工具步骤/思考）始终排在最终回答之前。reply_ts 若早于本事件最后一个
                        // 步骤/思考（如带 tool_calls 的中间轮先流过一段被主干丢弃的正文，把 firstChunkAt 记早了），
                        // 这里按过程最晚时间兜底，避免工具步骤掉到回复下面。
                        if (maxProcMs > replySortMs) replySortMs = maxProcMs;
                        if (replySortMs > lastMs) lastMs = replySortMs;
                        atoms.Add(new TlAtom { Kind = 2, Ev = ev, SortMs = replySortMs, Seq = atoms.Count });
                    }
                }
            }
            atoms.Sort(delegate(TlAtom a, TlAtom b)
            {
                int c = a.SortMs.CompareTo(b.SortMs);
                return c != 0 ? c : a.Seq.CompareTo(b.Seq);
            });
            return atoms;
        }

        private static Evt MakeInterimEvt(string turnKey, string text, long sortMs)
        {
            string tsIso = sortMs > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(sortMs).LocalDateTime.ToString("yyyy-MM-ddTHH:mm:ss") : "";
            return new Evt { id = "interim|" + turnKey + "|" + sortMs, ts = tsIso, text = text };
        }

        private List<ProcGroup> BuildTurnGroups(TurnInfo turn)
        {
            var res = new List<ProcGroup>();
            Evt lastReplyEv = null;
            for (int i = 0; i < turn.Assistants.Count; i++)
                if (!string.IsNullOrEmpty(turn.Assistants[i].text)) lastReplyEv = turn.Assistants[i];
            var atoms = BuildTurnAtoms(turn);

            ProcGroup cur = null;
            ProcItem lastStepItem = null;
            foreach (var atom in atoms)
            {
                if (atom.Kind == 0)
                {
                    if (cur == null)
                    {
                        cur = new ProcGroup { Key = turn.Key + "|g" + res.Count };
                        res.Add(cur);
                        lastStepItem = null;
                    }
                    if (lastStepItem == null)
                    {
                        lastStepItem = new ProcItem { Type = 1, Ev = atom.Ev, Steps = new List<TraceStep>() };
                        cur.Items.Add(lastStepItem);
                    }
                    lastStepItem.Steps.Add(atom.Step);
                }
                else if (atom.Kind == 1)
                {
                    lastStepItem = null;
                    if (cur == null)
                    {
                        cur = new ProcGroup { Key = turn.Key + "|g" + res.Count };
                        res.Add(cur);
                    }
                    cur.Items.Add(new ProcItem { Type = 0, Ev = atom.Ev, text = atom.Text,
                        StartMs = atom.StartMs, EndMs = atom.EndMs, Running = atom.Running });
                }
                else if (atom.Kind == 3)
                {
                    cur = null; lastStepItem = null;
                    res.Add(new ProcGroup { IsSteer = true, SteerEv = atom.Ev, Key = turn.Key + "|s" + res.Count });
                }
                else if (atom.Kind == 4)
                {
                    cur = null; lastStepItem = null;
                    res.Add(new ProcGroup { IsInterim = true, InterimEv = MakeInterimEvt(turn.Key, atom.Text, atom.SortMs), Key = turn.Key + "|m" + res.Count });
                }
                else
                {
                    cur = null; lastStepItem = null;
                    res.Add(new ProcGroup { IsReply = true, ReplyEv = atom.Ev, IsFinalReply = atom.Ev == lastReplyEv, Key = turn.Key + "|r" + res.Count });
                }
            }
            // 组是否已结束（对齐 DSH：被回复/插话/边界截断，或整轮已结束）——结束的组显示类别摘要，未结束的组显示实时活动
            for (int i = 0; i < res.Count; i++)
            {
                if (res[i].IsReply || res[i].IsSteer || res[i].IsInterim) continue;
                bool closed = !turn.Live || i < res.Count - 1;
                FillGroupMeta(res[i], closed);
            }
            // 实时状态：只挂在最后一个尚未结束的过程组上（没有过程项且轮次仍在运行就补一个空组）
            Evt liveEv = null;
            for (int i = 0; i < turn.Assistants.Count; i++)
                if (IsLiveEv(turn.Assistants[i]) && turn.Assistants[i].liveStatus != null) liveEv = turn.Assistants[i];
            if (liveEv != null)
            {
                ProcGroup target = null;
                for (int i = res.Count - 1; i >= 0; i--)
                    if (!res[i].IsReply && !res[i].IsSteer && !res[i].IsInterim) { target = res[i]; break; }
                if (target != null && !target.Closed)
                {
                    target.Status = liveEv.liveStatus;
                }
                else if (target == null && turn.Live)
                {
                    target = new ProcGroup { Key = turn.Key + "|glive", Closed = false, Live = true, Status = liveEv.liveStatus };
                    int at = res.Count;
                    for (int i = 0; i < res.Count; i++)
                        if (res[i].IsReply || res[i].IsSteer || res[i].IsInterim) { at = i; break; }
                    res.Insert(at, target);
                }
            }
            return res;
        }

        // 整轮折叠资格（对齐 DSH：运行中、停止/失败、中途有插话输入、没有过程内容都不可整轮收起）
        private bool TurnFoldable(TurnInfo turn)
        {
            // 只有存在过程内容（工具或思考）的已结束轮次才画「已完成」折叠条，
            // 避免纯聊天轮次出现「点开里面什么也没有」的空折叠；含插话的轮次仍可折叠
            if (!P_FoldCompletedTurns) return false;
            if (turn.Live) return false;
            if (!turn.HasProcess) return false;
            return true;
        }

        private bool DefaultTurnExpanded(TurnInfo turn, int index, int count)
        {
            if (turn.Live) return true;
            if (!P_FoldCompletedTurns) return true;
            if (!TurnFoldable(turn)) return true;
            if (collapseTiming == "next-input" && index == count - 1) return true;
            return false;
        }

        private bool TurnExpanded(TurnInfo turn, int index, int count)
        {
            bool v;
            string k = "T:" + turn.Key;
            if (turnOpen.TryGetValue(k, out v)) return v;
            return DefaultTurnExpanded(turn, index, count);
        }

        // 组默认开合：保留 DSH 历史组收起的同时，适配 Halcyon 运行期默认展开（否则「深度思考中」的实时正文会被组默认收起挡住）
        // 详细模式历史组展开、标准模式运行中的组展开；简洁模式与已结束组初始收起；手动点击优先
        private bool GroupExpanded(ProcGroup g, TurnInfo turn)
        {
            bool v;
            string k = "G:" + g.Key;
            if (groupOpen.TryGetValue(k, out v)) return v;
            if (transcriptView == "detailed") return true;
            if (transcriptView == "standard") return turn.Live;
            return false;
        }

        private bool IsThinkOpenKey(string key, bool def)
        {
            bool v;
            if (thinkOpen.TryGetValue(key, out v)) return v;
            return def;
        }

        // DSH 运行时长格式：不补前导零；满 60 秒出分钟，满 60 分钟出小时
        private static string FmtRunDuration(long ms)
        {
            long total = Math.Max(0, ms / 1000);
            long h = total / 3600, m = (total / 60) % 60, s = total % 60;
            var sb = new StringBuilder();
            if (h > 0) sb.Append(h).Append("小时");
            if (total >= 60) sb.Append(m).Append("分");
            sb.Append(s).Append("秒");
            return sb.ToString();
        }

        // 整轮控件文案（对齐 DSH TurnProcessNodeView）：已完成，用时 X / 已完成
        private static string FoldLabel(TurnInfo turn)
        {
            if (turn.Interrupted)
            {
                string reason = turn.InterruptReason ?? "";
                if (reason.Length > 0 && reason != "aborted")
                {
                    string r = FirstLine(reason);
                    if (r.Length > 0) return "已中断 · " + r;
                }
                return "已中断";
            }
            long dur = turn.DurMs;
            return dur > 0 ? "已完成，用时 " + FmtRunDuration(dur) : "已完成";
        }

        // DSH 已结束组的类别摘要文案（message.stepProcess.done.*）
        private static string DoneLabel(string cat)
        {
            switch (cat)
            {
                case "read": return "已读取文件";
                case "readImage": return "已读取图片";
                case "search": return "已搜索代码";
                case "write": return "已写入文件";
                case "edit": return "修改了文件";
                case "commands": return "执行了命令";
                case "code": return "运行了代码";
                case "webSearch": return "已搜索网页";
                case "webFetch": return "已访问网页";
                case "subagents": return "已协调子代理";
                case "plan": return "更新了计划";
                case "questions": return "向用户提出了问题";
                case "context": return "已注入上下文";
                default: return "已调用工具";
            }
        }

        private static string LiveLabel(string cat)
        {
            switch (cat)
            {
                case "read": return "正在读取文件";
                case "readImage": return "正在读取图片";
                case "search": return "正在搜索代码";
                case "write": return "正在写入文件";
                case "edit": return "正在编辑文件";
                case "commands": return "正在运行命令";
                case "code": return "正在运行代码";
                case "webSearch": return "正在搜索网页";
                case "webFetch": return "正在访问网页";
                case "subagents": return "正在协调子代理";
                case "plan": return "正在更新计划";
                case "questions": return "等待你的操作";
                case "context": return "正在分析请求";
                default: return "正在调用工具";
            }
        }

        // 已结束组标题（对齐 DSH processTitle）：类别按次数降序取前三，用已结束文案组合（并 / ，/ 等），不带次数与耗时
        private static string ClosedTitle(ProcGroup g)
        {
            if (g.Cats == null || g.Cats.Count == 0) return "已完成分析";
            var labels = new List<string>();
            for (int i = 0; i < g.Cats.Count && i < 3; i++) labels.Add(DoneLabel(g.Cats[i].Kind));
            string first = labels[0];
            if (labels.Count == 1) return first;
            if (labels.Count == 2)
            {
                string second = labels[1];
                if (first.StartsWith("已") && second.StartsWith("已")) second = second.Substring(1);
                return first + "并" + second;
            }
            string title = string.Join("，", labels.ToArray());
            if (g.Cats.Count > 3) title += "等";
            return title;
        }

        // 运行中组标题（对齐 DSH ProcessGroupHeader）：实时类别文案，标准/详细模式追加实时详情，简洁模式不追加
        private string LiveGroupTitle(ProcGroup g)
        {
            if (g.Status != null)
            {
                string t = g.Status.Label ?? "正在分析请求";
                string d = g.Status.Detail ?? "";
                if (P_LiveProcessDetail && d.Length > 0 && d != t && t.IndexOf(d, StringComparison.Ordinal) < 0)
                    t += " · " + d;
                return t;
            }
            if (g.Cats != null && g.Cats.Count > 0) return LiveLabel(g.Cats[0].Kind);
            return "正在分析请求";
        }

        // 组头/工具行左侧活动类别（决定图标；DSH 用类别图标，悬停/展开时换成箭头）
        private static string GroupActivity(ProcGroup g)
        {
            if (g.Closed)
            {
                if (g.Cats != null && g.Cats.Count > 0) return g.Cats[0].Kind;
                return g.HasReason ? "thinking" : "thinking";
            }
            foreach (var it in g.Items)
            {
                if (it.Type != 1) continue;
                var sl = it.Steps ?? it.Ev.steps;
                if (sl == null) continue;
                foreach (var st in sl)
                    if (st.Status == "running")
                        return string.IsNullOrEmpty(st.Category) ? InferCategory(st.Name) : st.Category;
            }
            if (g.Status != null)
            {
                string l = g.Status.Label ?? "";
                if (l.Contains("读取任务输出")) return "read";
                if (l.Contains("命令")) return "commands";
                if (l.Contains("图片")) return "readImage";
                if (l.Contains("文件")) return "read";
                if (l.Contains("代码")) return "code";
                if (l.Contains("网页")) return "webFetch";
                if (l.Contains("计划")) return "plan";
                if (l.Contains("智能体")) return "subagents";
                if (l.Contains("操作")) return "questions";
                if (l.Contains("分析") || l.Contains("思考") || l.Contains("等待模型") || l.Contains("生成回复")) return "thinking";
            }
            if (g.HasReason) return "thinking";
            if (g.Cats != null && g.Cats.Count > 0) return g.Cats[0].Kind;
            return "tools";
        }

        // 图片行布局：按最大可用宽度等比缩放（单张可大一点，多张统一高度）
        private void LayoutImages(List<Image> imgs, int maxW, out int rowW, out int rowH, out List<Rectangle> rects)
        {
            rects = new List<Rectangle>();
            rowW = 0; rowH = 0;
            if (imgs == null || imgs.Count == 0) return;
            int gap = 8;
            int h = imgs.Count == 1 ? 150 : 92;
            int total = 0;
            var ws = new List<int>();
            for (int pass = 0; pass < 2; pass++)
            {
                total = 0; ws.Clear();
                for (int i = 0; i < imgs.Count; i++)
                {
                    var im = imgs[i];
                    float sc = (float)h / Math.Max(1, im.Height);
                    int w = Math.Max(16, (int)(im.Width * sc));
                    ws.Add(w); total += w;
                }
                total += gap * (imgs.Count - 1);
                if (pass == 0 && maxW > 0 && total > maxW)
                {
                    float k = (float)maxW / total;
                    h = Math.Max(40, (int)(h * k));
                }
                else break;
            }
            int x = 0;
            for (int i = 0; i < imgs.Count; i++)
            {
                rects.Add(new Rectangle(x, 0, ws[i], h));
                x += ws[i] + gap;
            }
            rowW = Math.Max(0, x - gap);
            rowH = h;
        }

        private void DrawBlockImages(Graphics g, Block b, int by)
        {
            if (b.Images == null || b.Images.Count == 0 || b.ImgRects == null) return;
            int x0 = b.X + 16, y0 = by + 12;
            for (int i = 0; i < b.Images.Count && i < b.ImgRects.Count; i++)
            {
                var rr = b.ImgRects[i];
                var r = new Rectangle(x0 + rr.X, y0, rr.Width, rr.Height);
                var st = g.Save();
                try
                {
                    using (var path = Ui.RoundRect(r, 10))
                    {
                        g.SetClip(path, CombineMode.Intersect);
                        using (var bg = new SolidBrush(Theme.InputDeep)) g.FillRectangle(bg, r);
                        g.DrawImage(b.Images[i], r);
                    }
                }
                finally { g.Restore(st); }
                using (var path = Ui.RoundRect(r, 10))
                using (var pen = new Pen(Theme.BotBubbleLine, 1f))
                    g.DrawPath(pen, path);
            }
        }

        private void AddUserBubble(Evt ev, int dmax, int colX, int colW, ref int y)
        {
            string text = ev.text ?? "";
            int imgH = 0, imgW = 0;
            List<Rectangle> imgRects = null;
            if (ev.images != null && ev.images.Count > 0)
            {
                if (text.Trim() == ("[图片 " + ev.images.Count + " 张]")) text = "";
                LayoutImages(ev.images, Math.Max(60, dmax - 32), out imgW, out imgH, out imgRects);
                imgH += 8;
            }
            var lines0 = text.Length > 0 ? TextLayouter.Layout(LayoutG, text, msgFont, dmax, msgLineH) : new List<TextLine>();
            int maxW0 = 0;
            for (int li = 0; li < lines0.Count; li++) if (lines0[li].W > maxW0) maxW0 = lines0[li].W;
            int w0 = Math.Max(Math.Min(maxW0, dmax) + 32, imgW + 32);
            if (w0 < 64) w0 = 64;
            if (w0 > dmax + 32) w0 = dmax + 32;
            int h0 = imgH + lines0.Count * msgLineH + 24;
            var b0 = new Block();
            b0.User = true;
            b0.Text = text;
            b0.Time = ev.ts;
            b0.X = colX + colW - w0;
            b0.Y = y + LabelH;
            b0.W = w0;
            b0.H = h0;
            b0.ShowLabel = true; // 用户气泡的时间也放在气泡上方
            b0.ShowTime = true;
            b0.SelId = ThinkKey(ev) + "|u";
            b0.Lines = lines0;
            b0.Font = msgFont;
            b0.LineH = msgLineH;
            b0.TextX = 16;
            b0.TextY = 12 + imgH;
            b0.Images = ev.images;
            b0.ImgRects = imgRects;
            b0.ImgH = imgH;
            blocks.Add(b0);
            y += LabelH + h0 + Gap - 2;
        }

        // 整轮控件行（对齐 DSH TurnProcessNodeView）：仅已结束轮次显示；运行中由底部运行状态行承担
        private void AddFoldRow(TurnInfo turn, bool expanded, bool foldable, ref int y, int colX, int colW)
        {
            var b = new Block();
            b.User = false;
            b.Kind = 6;
            b.Key = "T:" + turn.Key;
            b.Open = expanded;
            b.Live = false;
            b.Foldable = foldable;
            b.Text = FoldLabel(turn);
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = 24;
            blocks.Add(b);
            y += 24;
        }

        // 过程组头（对齐 DSH ProcessGroupHeader）：类别图标（悬停/展开换成箭头）+ 标题；实时标题最短保留 150ms
        private void AddGroupHeader(ProcGroup g, bool expanded, ref int y, int colX, int colW)
        {
            string key = "G:" + g.Key;
            string text;
            if (g.Closed) text = g.Summary ?? ClosedTitle(g);
            else
            {
                string desired = LiveGroupTitle(g);
                string shown;
                long at;
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (liveTitleShown.TryGetValue(key, out shown) && shown != desired && liveTitleShownAt.TryGetValue(key, out at) && now - at < 150)
                    text = shown;
                else
                {
                    if (!liveTitleShown.TryGetValue(key, out shown) || shown != desired)
                    {
                        liveTitleShown[key] = desired;
                        liveTitleShownAt[key] = now;
                    }
                    text = desired;
                }
            }
            var b = new Block();
            b.User = false;
            b.Kind = 7;
            b.Key = key;
            b.Open = expanded;
            b.Live = !g.Closed;
            b.IconKind = GroupActivity(g);
            b.Text = text;
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = expanded ? 32 : 24;   // 展开时组头底部留 8px（DSH padding-bottom: 8px）
            blocks.Add(b);
            y += b.H;
        }

        // 运行中状态行（对齐 DSH RunningStatus）：鲸鱼尾 + 「深度求索中，用时 N 秒 ···」，每秒跳动
        private void AddRunningStatus(TurnInfo turn, ref int y, int colX, int colW)
        {
            var b = new Block();
            b.User = false;
            b.Kind = 10;
            b.Key = "RUN:" + turn.Key;
            b.Live = true;
            b.StartMs = turn.StartMs;
            // 模型还没吐出任何思考或正文（也没进工具）时显示「等待响应中」，首块到达后转为「深度求索中」
            b.StatusHead = "等待响应中";
            for (int i = 0; i < turn.Assistants.Count; i++)
            {
                var ev = turn.Assistants[i];
                if (!IsLiveEv(ev)) continue;
                bool started = !string.IsNullOrEmpty(ev.text) || !string.IsNullOrEmpty(ev.reasoning)
                    || (ev.reasonParts != null && ev.reasonParts.Count > 0)
                    || (ev.steps != null && ev.steps.Count > 0)
                    || (ev.liveStatus != null && ev.liveStatus.Phase != "waiting_model");
                if (started) { b.StatusHead = "深度求索中"; break; }
            }
            b.X = colX;
            b.Y = y + 6;
            b.W = colW - 4;
            b.H = 24;
            blocks.Add(b);
            y += 24 + 10;
        }

        // 已中断轮次的收尾标记：仅详细模式（无整轮控件行）时使用；标准/简洁模式的整轮控件行已显示「已中断」，不重复画
        private void AddInterruptedNote(TurnInfo turn, ref int y, int colX, int colW)
        {
            string reason = turn.InterruptReason ?? "";
            string text = "已中断";
            if (reason.Length > 0 && reason != "aborted")
            {
                string r = FirstLine(reason);
                if (r.Length > 0) text += " · " + r;
            }
            var b = new Block();
            b.User = false;
            b.Kind = 11;
            b.Key = "INT:" + turn.Key;
            b.Text = text;
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = 24;
            blocks.Add(b);
            y += 24 + 4;
        }



        // 工具步骤展开后的详情文本（对齐 DSH ToolRow 通用 IO 卡）：输入 / 输出 两段；没有内容则不可展开
        private static string StepDetailText(TraceStep st)
        {
            if (st == null) return "";
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(st.Args)) sb.Append("输入\n").Append(st.Args);
            if (!string.IsNullOrEmpty(st.Output))
            {
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("输出\n").Append(st.Output);
            }
            return sb.ToString();
        }

        // 终端卡命令行：优先取参数里的 command 字段，去掉插件前缀「command: 」
        private static string CleanCommandText(TraceStep st)
        {
            string a = st.Args ?? "";
            if (a.StartsWith("command:", StringComparison.OrdinalIgnoreCase))
            {
                string c = a.Substring(8).Trim();
                if (c.Length > 0) return c;
            }
            if (!string.IsNullOrEmpty(st.Detail)) return st.Detail.Trim();
            return a.Trim();
        }

        // 插件 stdout 格式为「exit: N\nstdout:\n…\nstderr:\n…」，终端卡正文去掉这些外壳行，直接呈现输出文本
        private static string CleanTermOutput(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var lines = raw.Replace("\r", "").Split('\n');
            var keep = new List<string>();
            bool firstNonEmpty = true;
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].TrimEnd();
                string tt = t.Trim();
                if (firstNonEmpty && tt.Length > 0)
                {
                    firstNonEmpty = false;
                    if (tt.StartsWith("exit:", StringComparison.OrdinalIgnoreCase)) continue;
                }
                if (tt.Equals("stdout:", StringComparison.OrdinalIgnoreCase) || tt.Equals("stderr:", StringComparison.OrdinalIgnoreCase)) continue;
                keep.Add(t);
            }
            return string.Join("\n", keep.ToArray()).Trim('\n');
        }

        // 按预排版行绘制文本（不参与选中，用于展开详情/阶段说明）
        private static bool ReasonLive(ProcItem it)
        {
            if (it == null) return false;
            return it.StartMs > 0 ? it.Running : IsLiveEv(it.Ev);
        }

        // 思考行折叠预览（对齐 DSH ReasoningRow）：
        // 运行中取「最近一个首行以换行结束的段落」的首行（未完成的单行没有预览）；结算后取全文首行；去掉 ** 标记
        private static string ReasoningPreview(string text, bool running)
        {
            string t = (text ?? "").Replace("\r", "").Replace("**", "");
            if (t.Trim().Length == 0) return "";
            if (!running)
            {
                string f = FirstLine(t);
                return f;
            }
            string summary = "";
            var sep = new Regex(@"\n[\t ]*\n+");
            int paraStart = 0;
            while (true)
            {
                var m = sep.Match(t, paraStart);
                int paraEnd = m.Success ? m.Index : t.Length;
                int nl = t.IndexOf('\n', paraStart);
                if (nl != -1 && nl <= paraEnd)
                {
                    string cand = t.Substring(paraStart, nl - paraStart).Trim();
                    if (cand.Length > 0) summary = cand;
                }
                if (!m.Success) break;
                paraStart = m.Index + m.Length;
            }
            if (summary.Length > 90) summary = summary.Substring(0, 90) + "…";
            return summary;
        }

        private void AddReasonRow(ProcItem it, string key, bool defaultOpen, ref int y, int colX, int colW, string segText = null)
        {
            var ev = it.Ev;
            string rt = (segText ?? ev.reasoning ?? "").Trim();
            bool open = IsThinkOpenKey(key, defaultOpen);
            bool live = ReasonLive(it);
            bool manual = thinkOpen.ContainsKey(key);
            // 行级展开/收起动画：手动点击即时切换；自动开合（运行中自动展开 → 思考结束自动收起）走 180ms 过渡
            int rw = colW - 24;
            List<TextLine> rlines = null;
            int rhFull = 0;
            if (rt.Length > 0)
            {
                rlines = TextLayouter.Layout(LayoutG, rt, thinkBodyFont, Math.Max(80, rw - 12), thinkLineH);
                rhFull = rlines.Count * thinkLineH + 12;
            }
            float rowAlpha;
            bool animateRow = !manual && P_LiveProcessDetail && (live || rowAnim.ContainsKey(key));
            // 流式聚焦增强：展开的思考正文限高成自己的可视区（鼠标在正文上滚轮只滚正文，见 TryScrollReasonBody），
            // 可视区上限与限高组窗口同一套并留出标题行，单条展开时正好占满组窗口
            int groupMaxH = Math.Min(GroupCapMax, Math.Max(120, ClientSize.Height / 2));
            int rhCap = rhFull > 0 ? Math.Min(rhFull, Math.Max(48, groupMaxH - 24)) : 0;
            int animTotal = StepRowAnim(key, (open && rt.Length > 0) ? rhCap + 8 : 0, animateRow, out rowAlpha);
            bool bodyVisible = animTotal > 8 && rhFull > 0;
            var hb = new Block();
            hb.User = false;
            hb.Kind = 1;
            hb.Key = key;
            hb.Open = open || bodyVisible;
            hb.HasBody = true;   // 始终保留箭头，避免首个思考 token 到达时标题横向跳动
            hb.Live = live;
            // 分段思考用本段自己的耗时（对齐 DSH：每段独立）；没有分段计时时回退整条事件的耗时
            hb.ThinkMs = it.StartMs > 0 ? Math.Max(0, (it.Running ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : it.EndMs) - it.StartMs) : ev.thinkMs;
            hb.StepCount = 0;
            hb.Preview = (!open && !bodyVisible && P_SettledReasoningPreview) ? ReasoningPreview(rt, live) : "";
            hb.X = colX + 12;
            hb.Y = y;
            hb.W = colW - 20;
            hb.H = 24;
            blocks.Add(hb);
            y += 24;
            if (bodyVisible)
            {
                int rhShow = Math.Min(rhCap, Math.Max(1, animTotal - 8));
                var rb = new Block();
                rb.User = false;
                rb.Kind = 3;
                rb.Live = live && P_LiveAutoDetail;   // 仅标准/详细/完全展开启用实时详情时，流式正文竖线用 Accent 色
                rb.Key = key;
                rb.Text = rt;
                // 流式聚焦增强：运行中的思考正文逐字揭示（已揭示字符数由 StepReveal 按经过时间推进）
                if (live && P_LiveAutoDetail)
                {
                    int rv;
                    if (!revealShown.TryGetValue(key, out rv)) rv = 0;
                    rb.RevealChars = rv < rt.Length ? rv : -1;
                    liveReasonKeys.Add(key);
                }
                rb.X = colX + 12;
                rb.Y = y;
                rb.W = rw;
                rb.H = rhShow;
                rb.FullH = rhFull;
                rb.ClipH = rhShow < rhCap ? rhShow : -1;
                rb.AnimAlpha = rowAlpha;
                rb.SelId = key + "|r";
                rb.Lines = rlines;
                rb.Font = thinkBodyFont;
                rb.LineH = thinkLineH;
                rb.TextX = 12;
                rb.TextY = 4;
                blocks.Add(rb);
                // 正文内部滚动状态（键同 SelId）：运行中自动跟随底部；用户手动滚离底部后保持当前位置
                string bk = key + "|r";
                int bodyMax = Math.Max(0, rhFull - rhCap);
                bool bodyLive = live && P_LiveAutoDetail;
                if (bodyMax > 0)
                {
                    int prevSc;
                    bool had = reasonBodyScroll.TryGetValue(bk, out prevSc);
                    bool prevFollow, hadFollow = reasonBodyFollow.TryGetValue(bk, out prevFollow);
                    // 运行中默认跟随底部（用户手动滚离后保持）；结算后原来跟随底部的继续到底，手动滚离的保留位置
                    bool follow = bodyLive ? (hadFollow ? prevFollow : true) : (hadFollow && prevFollow);
                    int revH = bodyLive ? RevealedBodyHeightOf(rb) : rhFull;
                    int followMax = bodyLive ? Math.Max(0, revH - rhShow) : bodyMax;
                    int followFloor = follow && had ? prevSc : 0;
                    int sc = follow ? Math.Min(bodyMax, Math.Max(followFloor, followMax)) : Math.Max(0, Math.Min(bodyMax, had ? prevSc : 0));
                    reasonBodyScroll[bk] = sc;
                    reasonBodyMax[bk] = bodyMax;
                    reasonBodyFollow[bk] = follow;
                }
                else
                {
                    reasonBodyScroll.Remove(bk);
                    reasonBodyMax.Remove(bk);
                    reasonBodyFollow.Remove(bk);
                }
                y += animTotal;
            }
            else
            {
                string bk = key + "|r";
                reasonBodyScroll.Remove(bk);
                reasonBodyMax.Remove(bk);
                reasonBodyFollow.Remove(bk);
            }
        }

        private void AddStepsList(List<TraceStep> steps, string key, ref int y, int colX, int colW, bool liveAuto = false)
        {
            if (steps == null || steps.Count == 0) return;
            var rows = new List<StepRowLayout>();
            int cy = 0;
            int maxTextW = Math.Max(80, colW - 20 - 30);
            bool anyRunning = false;
            for (int i = 0; i < steps.Count; i++)
            {
                var st = steps[i];
                if (st.Status == "running") anyRunning = true;
                string id = string.IsNullOrEmpty(st.Id) ? ((st.Name ?? "") + "|" + (st.ts ?? "")) : st.Id;
                string skey = "ST:" + key + "|" + i + "|" + id;
                bool expandable = !string.IsNullOrEmpty(st.Args) || !string.IsNullOrEmpty(st.Output);
                bool open = false;
                bool manual = stepOpen.ContainsKey(skey);
                if (expandable)
                {
                    bool userOpen;
                    if (stepOpen.TryGetValue(skey, out userOpen)) open = userOpen;
                    else open = liveAuto && st.Status == "running";   // 流式聚焦增强：运行中的工具行自动展开，手动开合优先
                }
                int rowTop = cy;
                bool logicalOpen = open && expandable;
                var rl = new StepRowLayout { Index = i, RowY = cy, RowH = 24, Open = logicalOpen, Expandable = expandable, Key = skey };
                cy += 24;
                if (logicalOpen)
                {
                    rl.DetailText = StepDetailText(st);
                    string cat = string.IsNullOrEmpty(st.Category) ? InferCategory(st.Name) : st.Category;
                    int cardW = (colW - 20) + 4;
                    rl.LabelW = Math.Max(
                        TextRenderer.MeasureText("输入", thinkBodyFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width,
                        TextRenderer.MeasureText("输出", thinkBodyFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width);
                    int lineH = Math.Max(thinkLineH, TextLayouter.LineHeight(LayoutG, codeFont));
                    rl.LineH = lineH;
                    rl.PromptW = TextRenderer.MeasureText("$ ", codeFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width;
                    int payloadW = Math.Max(80, cardW - 46 - rl.LabelW);
                    const int maxSecH = 150;   // DSH .ioSection max-height: 150px
                    const int padY = 12;

                    if (cat == "commands")
                    {
                        // 命令类：终端卡（$ 命令 + 输出正文），等宽字体呈现，不再重复包一层「输入/输出」文本
                        rl.TermCard = true;
                        rl.TermCmd = CleanCommandText(st);
                        string outBody = CleanTermOutput(st.Output);
                        var cmdLines = TextLayouter.Layout(LayoutG, rl.TermCmd ?? "", codeFont, Math.Max(80, cardW - 32 - rl.PromptW), lineH);
                        int cmdContentH = cmdLines.Count * lineH;
                        int cmdSecH = Math.Min(80, cmdContentH + 16);
                        rl.TermLines = cmdLines;
                        rl.OutText = outBody;
                        rl.OutLines = outBody.Length > 0 ? TextLayouter.Layout(LayoutG, outBody, codeFont, Math.Max(80, cardW - 32), lineH) : new List<TextLine>();
                        rl.TermContentH = rl.OutLines.Count * lineH;
                        rl.TermViewH = rl.TermContentH > 0 ? Math.Min(rl.TermContentH, Math.Max(48, 220 - cmdSecH)) : 0;
                        rl.TermOutTop = cmdSecH + (rl.TermContentH > 0 ? (1 + 8) : 0);
                        rl.DetailY = cy + 2;
                        rl.DetailH = cmdSecH + (rl.TermContentH > 0 ? (1 + 8 + rl.TermViewH + 10) : 0);
                    }
                    else
                    {
                        rl.HasIn = !string.IsNullOrEmpty(st.Args);
                        rl.HasOut = !string.IsNullOrEmpty(st.Output);
                        rl.HasDivider = rl.HasIn && rl.HasOut;
                        rl.InText = st.Args ?? "";
                        rl.OutText = st.Output ?? "";
                        rl.InLines = rl.HasIn ? TextLayouter.Layout(LayoutG, rl.InText, codeFont, payloadW, lineH) : new List<TextLine>();
                        rl.OutLines = rl.HasOut ? TextLayouter.Layout(LayoutG, rl.OutText, codeFont, payloadW, lineH) : new List<TextLine>();
                        rl.InContentH = rl.InLines.Count * lineH;
                        rl.OutContentH = rl.OutLines.Count * lineH;
                        rl.InViewH = Math.Max(0, Math.Min(rl.InContentH, maxSecH - 2 * padY));
                        rl.OutViewH = Math.Max(0, Math.Min(rl.OutContentH, maxSecH - 2 * padY));
                        rl.InSecH = rl.HasIn ? Math.Min(maxSecH, rl.InContentH + 2 * padY) : 0;
                        rl.OutSecTop = rl.InSecH + (rl.HasDivider ? 1 : 0);
                        rl.OutSecH = rl.HasOut ? Math.Min(maxSecH, rl.OutContentH + 2 * padY) : 0;
                        rl.InViewTop = padY;
                        rl.OutViewTop = rl.OutSecTop + padY;
                        rl.DetailY = cy + 2;
                        rl.DetailH = rl.InSecH + (rl.HasDivider ? 1 : 0) + rl.OutSecH;
                        rl.Lines = rl.InLines.Count >= rl.OutLines.Count ? rl.InLines : rl.OutLines;
                    }
                    stepDetailCache[skey] = rl;
                    stepCacheSeen.Add(skey);
                }
                // 行级展开/收起动画：自动开合 180ms；手动点过的行即时切换
                bool animateRow = !manual && liveAuto;
                float rowAlpha;
                if (animateRow)
                {
                    int fullTotal = logicalOpen ? (2 + rl.DetailH + 8) : 0;
                    int animTotal = StepRowAnim(skey, fullTotal, true, out rowAlpha);
                    if (logicalOpen)
                    {
                        rl.AnimH = Math.Min(rl.DetailH, Math.Max(0, animTotal - 2));
                        rl.AnimAlpha = rowAlpha;
                        cy = (rowTop + 24) + animTotal;
                    }
                    else if (animTotal > 2 && stepDetailCache.ContainsKey(skey))
                    {
                        // 自动收起：用上一帧缓存的完整详情卡布局，按动画高度裁剪显示
                        var disp = stepDetailCache[skey].Clone();
                        disp.RowY = rowTop;
                        disp.DetailY = rowTop + 24 + 2;
                        disp.Open = true;
                        disp.AnimH = Math.Min(disp.DetailH, animTotal - 2);
                        disp.AnimAlpha = rowAlpha;
                        stepCacheSeen.Add(skey);
                        cy = (rowTop + 24) + animTotal;
                        rl = disp;
                    }
                }
                else
                {
                    StepRowAnim(skey, logicalOpen ? (2 + rl.DetailH + 8) : 0, false, out rowAlpha);
                    if (logicalOpen) cy = rl.DetailY + rl.DetailH + 8;
                }
                rows.Add(rl);
            }
            int bh = cy + 4;
            var tb = new Block();
            tb.User = false;
            tb.Kind = 2;
            tb.Key = key;
            tb.Live = anyRunning;
            tb.Steps = steps;
            tb.StepRows = rows;
            tb.X = colX + 12;
            tb.Y = y;
            tb.W = colW - 20;
            tb.H = bh;
            blocks.Add(tb);
            y += bh + 4;
        }

        private void AddReplyBlocks(Evt ev, int colX, int colW, ref int y, bool showLabel)
        {
            string text = ev.text ?? "";
            var segs = SplitAiSegments(text);
            if (segs.Count == 0) segs.Add(new AiSeg { Table = false, Text = text });
            int bi = 0;
            foreach (var seg in segs)
            {
                if (seg.Table)
                {
                    AddTableBlock(ev, seg.Rows, colX, colW, ref y, showLabel && bi == 0, bi);
                    bi++;
                    continue;
                }
                string st = seg.Text ?? "";
                if (st.Length == 0) continue;
                var blines = TextLayouter.Layout(LayoutG, st, DshAiFont, colW - 4, DshAiLineH);
                var b = new Block();
                b.User = false;
                // showLabel=false 的过程段也走 Kind=5：工作模式绘制分支会对 Kind==0 强制画名字/状态点，
                // 若过程段用 Kind=0 且 TextY=0，名字状态点会压在正文第一行上。
                b.Kind = (showLabel && bi == 0) ? 0 : 5;
                b.ShowLabel = showLabel && bi == 0;
                b.PersonaId = ev.personaId;
                b.PersonaName = ev.personaName;
                b.Text = st;
                b.Time = ev.ts;
                b.X = colX;
                b.Y = y;
                b.W = colW - 4;
                b.TextY = (showLabel && bi == 0) ? 20 : 0;
                b.H = b.TextY + blines.Count * DshAiLineH;
                b.SelId = ThinkKey(ev) + "|a" + bi;
                b.Lines = blines;
                b.Font = DshAiFont;
                b.LineH = DshAiLineH;
                b.Live = IsLiveEv(ev);   // 流式聚焦增强：运行中的正文用尾部字符淡入 + 行级渐隐
                b.TextX = 0;
                blocks.Add(b);
                y += b.H + Gap;
                bi++;
            }
            if (bi == 0) y += 10 + Gap;
        }

        // 完全展开：不折叠整轮、不分组，思考正文与行动列表全部直接排出来
        // 完全展开：不折叠整轮、没有组头，思考行与工具行按时间顺序全部平铺（单个正文仍需手动展开）
        private void RenderVerboseTurn(TurnInfo turn, int colX, int colW, ref int y)
        {
            int dmaxV = (int)(colW * 0.68) - 32;
            if (dmaxV < 60) dmaxV = 60;
            var atoms = BuildTurnAtoms(turn);
            int seq = 0;
            for (int i = 0; i < atoms.Count; i++)
            {
                var a = atoms[i];
                if (a.Kind == 3) { AddUserBubble(a.Ev, dmaxV, colX, colW, ref y); continue; }
                if (a.Kind == 2) { AddReplyBlocks(a.Ev, colX, colW, ref y, true); continue; }
                if (a.Kind == 4) { AddReplyBlocks(MakeInterimEvt(turn.Key, a.Text, a.SortMs), colX, colW, ref y, false); continue; }
                if (a.Kind == 1)
                {
                    string tx = (a.Text ?? a.Ev.reasoning ?? "").Trim();
                    if (tx.Length == 0) continue;
                    var it = new ProcItem { Type = 0, Ev = a.Ev, text = a.Text, StartMs = a.StartMs, EndMs = a.EndMs, Running = a.Running };
                    string key = "VR:" + ThinkKey(a.Ev) + "|" + (seq++);
                    AddReasonRow(it, key, true, ref y, colX, colW, a.Text);
                    continue;
                }
                if (a.Step != null)
                {
                    var one = new List<TraceStep>();
                    one.Add(a.Step);
                    string sk = "VS:" + ThinkKey(a.Ev) + "|" + (seq++);
                    AddStepsList(one, sk, ref y, colX, colW, turn.Live && P_LiveAutoDetail);
                }
            }
        }

        // 渲染一个过程组（对齐 DSH ChatGroupSeat）：组头（详细模式运行中隐藏）+ 可收起正文（限高、组内滚动）
        private void RenderProcGroup(ProcGroup g, TurnInfo turn, int colX, int colW, ref int y)
        {
            bool detailedRunning = transcriptView == "detailed" && turn.Live;
            bool open = detailedRunning || GroupExpanded(g, turn);
            if (!detailedRunning) AddGroupHeader(g, open, ref y, colX, colW);
            if (!open)
            {
                // 未渲染的组不保留窗口峰值与过渡状态，下次打开重新开始
                groupPeakH.Remove(g.Key);
                ClearGroupAnim(g.Key);
                y += 4;
                return;
            }
            int bodyStart = blocks.Count;
            int bodyY0 = y;
            if (detailedRunning) ClearGroupAnim(g.Key);
            // 对齐 DSH：运行中不再输出「当前阶段：… / 第 N 轮模型调用 · 已持续 X / 模型尚未返回内容…」三行说明。
            // 标准模式下阶段信息由组头（LiveGroupTitle：正在分析请求 · <detail>）承担，详细模式运行中不画组头，
            // 底部由 AddRunningStatus（深度求索中，用时 N 秒 ···）承担；没有内容时这里保持空白，不再自造说明块。
            bool liveAutoTool = !g.Closed && P_LiveProcessDetail;
            for (int ii = 0; ii < g.Items.Count; ii++)
            {
                var it = g.Items[ii];
                if (it.Type == 0)
                    AddReasonRow(it, "R:" + g.Key + "|" + ii, P_LiveProcessDetail && ReasonLive(it), ref y, colX, colW, it.text);
                else
                    AddStepsList(it.Steps ?? it.Ev.steps, "S:" + g.Key + "|" + ii, ref y, colX, colW, liveAutoTool);
            }
            int bodyY1 = y;
            // 组正文限高：分组模式（简洁/标准/详细历史）展开的组正文 min(400px, 50vh)，内部滚动 + 上下 24px 渐隐；
            // 详细模式运行中不限高（DSH：detailed 运行中不设组级限高）
            if (!detailedRunning && bodyY1 > bodyY0)
            {
                int maxH = Math.Min(GroupCapMax, Math.Max(120, ClientSize.Height / 2));
                // 流式聚焦增强：整组正文一起参与限高滚动；展开的思考正文另有自己的可视区滚动（见 AddReasonRow / TryScrollReasonBody），
                // 这里不把组开头标题排除出滚动区，也不做标题吸顶，避免后面的兄弟折叠项看起来像它的子项
                int contentTop = bodyY0;
                int contentH = bodyY1 - contentTop;
                int avail = maxH;
                // 流式聚焦增强：运行中的组窗口只增不减（保持出现过的最大高度），切换思考/工具时外层不因窗口变矮回滚
                int targetH;
                if (!g.Closed)
                {
                    int curH = Math.Min(contentH, avail);
                    int peak;
                    groupPeakH.TryGetValue(g.Key, out peak);
                    if (curH > peak) { peak = curH; groupPeakH[g.Key] = peak; }
                    if (peak > avail) peak = avail;
                    targetH = peak;
                }
                else
                {
                    groupPeakH.Remove(g.Key);
                    targetH = Math.Min(contentH, avail);
                }
                int dispH = StepGroupHeight(g.Key, targetH);
                if (contentH > avail || dispH > contentH)
                {
                    int maxScroll = Math.Max(0, contentH - dispH);
                    int sc;
                    bool follow;
                    bool hasSaved = groupScroll.TryGetValue(g.Key, out sc);
                    if (!groupFollow.TryGetValue(g.Key, out follow)) follow = !g.Closed;
                    if (!hasSaved) sc = follow ? maxScroll : 0;
                    if (follow) sc = maxScroll;
                    if (sc > maxScroll) sc = maxScroll;
                    if (sc < 0) sc = 0;
                    var clip = new GroupClip { Key = g.Key, Y = contentTop, H = dispH, ContentH = contentH, Scroll = sc, Follow = follow, Live = !g.Closed };
                    int cid = groupClips.Count;
                    groupClips.Add(clip);
                    for (int bi = bodyStart; bi < blocks.Count; bi++) blocks[bi].ClipId = cid;
                    groupScroll[g.Key] = sc;
                    groupFollow[g.Key] = follow;
                    y = contentTop + dispH;
                }
                else y = bodyY1;
            }
            y += 4;
        }

        // 整段重排（视图状态变化 / 点击展开收起 / 窗口缩放 / 动画帧用）；流式追加走 Recalc() 的增量路径
        private void RecalcAll()
        {
            incValid = false;
            Recalc();
        }

        private static int SigHash(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            unchecked
            {
                uint h = 2166136261;
                for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
                return (int)h;
            }
        }

        // 增量重排的前缀签名：最后一轮之前的所有事件 + 影响排版结果的视图状态
        private string PrefixSig(List<TurnInfo> turns, int lastTi, int colX, int colW)
        {
            int end = lastTi > 0 ? turns[lastTi].Start : 0;
            var sb = new StringBuilder(96 + end * 48);
            sb.Append(colX).Append('|').Append(colW).Append('|').Append(transcriptView).Append('|').Append(collapseTiming).Append('|').Append(foldedReplies).Append('|')
              .Append(P_FoldCompletedTurns ? 1 : 0).Append(P_LiveAutoDetail ? 1 : 0).Append(P_LiveProcessDetail ? 1 : 0).Append('|')
              .Append(ActivePersonaId).Append('|').Append(ActivePersonaName).Append('\n');
            for (int i = 0; i < end; i++)
            {
                var ev = events[i];
                if (ev == null) { sb.Append("-\n"); continue; }
                sb.Append(ev.role).Append(',').Append(ev.steered ? 1 : 0).Append(',').Append(ev.interrupted ? 1 : 0).Append(',').Append(ev.id).Append(',').Append(ev.ts).Append(',').Append(ev.replyTs).Append(',')
                  .Append(ev.thinkMs).Append(',').Append(ev.personaId).Append(',').Append(ev.personaName).Append(',')
                  .Append(ev.images != null ? ev.images.Count : 0).Append(',')
                  .Append(ev.text != null ? ev.text.Length : -1).Append(':').Append(SigHash(ev.text)).Append(',')
                  .Append(ev.reasoning != null ? ev.reasoning.Length : -1).Append(':').Append(SigHash(ev.reasoning)).Append(',');
                if (ev.liveStatus != null)
                    sb.Append(ev.liveStatus.Phase).Append('/').Append(ev.liveStatus.Label).Append('/').Append(ev.liveStatus.Detail).Append('/').Append(ev.liveStatus.Round).Append('/').Append(ev.liveStatus.ElapsedMs);
                sb.Append(',');
                if (ev.steps != null)
                {
                    for (int k = 0; k < ev.steps.Count; k++)
                    {
                        var st = ev.steps[k];
                        if (st == null) { sb.Append("n;"); continue; }
                        sb.Append(st.Name).Append('/').Append(st.Category).Append('/').Append(st.Status).Append('/').Append(st.Ok ? 1 : 0).Append('/').Append(st.Ms).Append('/').Append(st.ts).Append('/').Append(st.Id).Append('/')
                          .Append(SigHash(st.Detail)).Append('/').Append(SigHash(st.Args)).Append('/').Append(SigHash(st.Output)).Append(';');
                    }
                }
                sb.Append(',');
                if (ev.reasonParts != null)
                    for (int k = 0; k < ev.reasonParts.Count; k++)
                    {
                        var p = ev.reasonParts[k];
                        if (p == null) continue;
                        sb.Append('R').Append(p.ts).Append(':').Append(p.text != null ? p.text.Length : -1).Append(':').Append(SigHash(p.text)).Append(';');
                    }
                sb.Append(',');
                if (ev.interimParts != null)
                    for (int k = 0; k < ev.interimParts.Count; k++)
                    {
                        var p = ev.interimParts[k];
                        if (p == null) continue;
                        sb.Append('I').Append(p.ts).Append(':').Append(p.text != null ? p.text.Length : -1).Append(':').Append(SigHash(p.text)).Append(';');
                    }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        private void Recalc()
        {
            if (events.Count == 0)
            {
                blocks.Clear();
                incValid = false;
                incTailBlockStart = -1;
                SetContentHeight(0);
                lastSigs.Clear();
                fadeAt.Clear();
                if (searchQuery.Length > 0)
                {
                    RecomputeSearchHits();
                    if (SearchUpdated != null) SearchUpdated();
                }
                return;
            }
            int colX = ColLeft();
            int colW = ColWidth();
            int y = PadTop;
            if (DshMode)
            {
                bool wasAnim = groupAnimPending || rowAnimPending;
                int dmax = (int)(colW * 0.68) - 32;
                if (dmax < 60) dmax = 60;
                var turns = BuildTurns();
                int lastTi = turns.Count - 1;
                string psig = (incValid && !wasAnim) ? PrefixSig(turns, lastTi, colX, colW) : null;
                bool inc = incValid && !wasAnim && psig == incPrefixSig && incTailBlockStart >= 0 && incTailBlockStart <= blocks.Count
                    && incTailClipStart >= 0 && incTailClipStart <= groupClips.Count;
                if (inc)
                {
                    // 只重排最后一轮：前缀块与组窗口原样保留
                    blocks.RemoveRange(incTailBlockStart, blocks.Count - incTailBlockStart);
                    if (groupClips.Count > incTailClipStart) groupClips.RemoveRange(incTailClipStart, groupClips.Count - incTailClipStart);
                    y = incTailY;
                }
                else
                {
                    blocks.Clear();
                    groupClips.Clear();
                    rowAnimSeen.Clear();
                    stepCacheSeen.Clear();
                    y = PadTop;
                }
                liveReasonKeys.Clear();
                groupAnimPending = false;
                rowAnimPending = false;
                for (int ti = inc ? lastTi : 0; ti < turns.Count; ti++)
                {
                    if (ti == lastTi)
                    {
                        incTailBlockStart = blocks.Count;
                        incTailClipStart = groupClips.Count;
                        incTailY = y;
                    }
                    var turn = turns[ti];
                    for (int ei = turn.Start; ei < turn.End; ei++)
                    {
                        var uev = events[ei];
                        if (uev.role == "user" && !uev.steered) AddUserBubble(uev, dmax, colX, colW, ref y);
                    }
                    if (turn.Assistants.Count == 0)
                    {
                        for (int ei = turn.Start; ei < turn.End; ei++)
                            if (events[ei].steered) AddUserBubble(events[ei], dmax, colX, colW, ref y);
                        continue;
                    }
                    bool verbose = transcriptView == "verbose";
                    bool foldable = TurnFoldable(turn);
                    bool expanded = TurnExpanded(turn, ti, turns.Count);
                    // 整轮控件行：仅已结束轮次显示（运行中由底部运行状态行承担）；没有过程内容时只有标题、不可收起
                    if (!turn.Live && !verbose && turn.HasProcess) AddFoldRow(turn, expanded, foldable, ref y, colX, colW);
                    var groups = BuildTurnGroups(turn);
                    if (verbose)
                    {
                        // 完全展开：无组头、不折叠，思考行与工具行按时间顺序平铺
                        RenderVerboseTurn(turn, colX, colW, ref y);
                        if (turn.Live) AddRunningStatus(turn, ref y, colX, colW);
                        if (turn.Interrupted) AddInterruptedNote(turn, ref y, colX, colW);
                        y += 4;
                        continue;
                    }
                    if (!expanded)
                    {
                        // 整轮收起：过程组头、过程正文（含工具前过程段）全部隐藏；插话气泡保留；回复按设置保留（全部回复 / 仅最终回答）
                        foreach (var g in groups)
                        {
                            if (g.IsSteer) { AddUserBubble(g.SteerEv, dmax, colX, colW, ref y); continue; }
                            if (!g.IsReply) continue;
                            if (foldedReplies == "all" || g.IsFinalReply) AddReplyBlocks(g.ReplyEv, colX, colW, ref y, true);
                        }
                        y += 6;
                        continue;
                    }
                    foreach (var g in groups)
                    {
                        if (g.IsSteer) { AddUserBubble(g.SteerEv, dmax, colX, colW, ref y); continue; }
                        if (g.IsInterim) { AddReplyBlocks(g.InterimEv, colX, colW, ref y, false); continue; }
                        if (g.IsReply) { AddReplyBlocks(g.ReplyEv, colX, colW, ref y, true); continue; }
                        RenderProcGroup(g, turn, colX, colW, ref y);
                    }
                    if (turn.Live) AddRunningStatus(turn, ref y, colX, colW);
                    y += 4;
                }
                incPrefixSig = PrefixSig(turns, lastTi, colX, colW);
                incValid = true;
                PruneRevealState();
                PruneGroupCaches(turns);
                PruneRowAnim();
                SetContentHeight(y + 10);
                // 恢复 Halcyon 原版的过渡动画与动态省略点驱动：新块 260ms 淡入 + 动画定时器同步（此前 DSH 分支提前 return 漏掉了）
                TrackFade();
                SyncAnimTimer();
                // 工作模式重排（展开/收起折叠项、新消息等）后同步刷新搜索命中，避免旧下标框到“已完成”折叠行
                if (searchQuery.Length > 0)
                {
                    RecomputeSearchHits();
                    if (SearchUpdated != null) SearchUpdated();
                }
                return;
            }

            blocks.Clear();
            incValid = false;
            y = PadTop;
            int bm = BubbleMaxWidth();
            int maxText = bm - 32;
            if (maxText < 60) maxText = 60;
            foreach (var ev in events)
            {
                bool user = ev.role == "user";
                string text = ev.text ?? "";
                bool hasImgs = user && ev.images != null && ev.images.Count > 0;
                int imgH = 0, imgW = 0;
                List<Rectangle> imgRects = null;
                if (hasImgs)
                {
                    if (text.Trim() == ("[图片 " + ev.images.Count + " 张]")) text = "";
                    LayoutImages(ev.images, maxText, out imgW, out imgH, out imgRects);
                    imgH += 8;
                }
                List<string> parts;
                if (user) { parts = new List<string>(); parts.Add(text); }
                else parts = QqSeg.Segments(text);
                if (parts.Count == 0) parts.Add(text);
                // 已中断且没有半截正文：不画空气泡，只留下方「已中断」标记
                if (!user && ev.interrupted && text.Trim().Length == 0) parts.Clear();
                for (int i = 0; i < parts.Count; i++)
                {
                    string part = parts[i];
                    // 气泡里不留空行：分段时自带的段落空行压成一个换行，免得气泡中间空一大截
                    if (!user) part = Regex.Replace(part, @"\n[ \t]*\n+", "\n").Trim();
                    if (user && hasImgs && part.Trim() == ("[图片 " + ev.images.Count + " 张]")) part = "";
                    var plines = (user && part.Length == 0) ? new List<TextLine>() : TextLayouter.Layout(LayoutG, part, msgFont, maxText, msgLineH);
                    int maxPW = 0;
                    for (int li = 0; li < plines.Count; li++) if (plines[li].W > maxPW) maxPW = plines[li].W;
                    int w = Math.Max(Math.Min(maxPW, maxText), i == 0 ? imgW : 0) + 32;
                    if (w < 64) w = 64;
                    if (w > maxText + 32) w = maxText + 32;
                    int h = (i == 0 ? imgH : 0) + plines.Count * msgLineH + 24;
                    int x = user ? colX + colW - w : colX;
                    bool firstAi = !user && i == 0;
                    bool hasLabel = user || firstAi; // 用户气泡时间放在气泡上方；AI 仅分段第一段有标签行
                    int labelH = hasLabel ? LabelH : 0;
                    var b = new Block();
                    b.User = user;
                    b.Text = part;
                    b.Time = ev.ts;
                    b.ShowLabel = hasLabel;
                    b.PersonaId = ev.personaId;
                    b.PersonaName = ev.personaName;
                    b.X = x;
                    b.Y = y + labelH;
                    b.W = w;
                    b.H = h;
                    b.ShowTime = hasLabel;
                    b.SelId = ThinkKey(ev) + "|b" + i;
                    b.Lines = plines;
                    b.Font = msgFont;
                    b.LineH = msgLineH;
                    b.TextX = 16;
                    b.TextY = 12 + (i == 0 ? imgH : 0);
                    if (hasImgs && i == 0) { b.Images = ev.images; b.ImgRects = imgRects; b.ImgH = imgH; }
                    blocks.Add(b);
                    y += labelH + h;
                    if (i < parts.Count - 1) y += SegGap;
                    else y += Gap - 6;
                }
                if (!user && ev.interrupted)
                {
                    string reason = ev.interruptReason ?? "";
                    string note = "已中断";
                    if (reason.Length > 0 && reason != "aborted") { string r = FirstLine(reason); if (r.Length > 0) note += " · " + r; }
                    var nb = new Block();
                    nb.User = false;
                    nb.Kind = 11;
                    nb.Key = "INT:" + ThinkKey(ev);
                    nb.Text = note;
                    nb.X = colX;
                    nb.Y = y;
                    nb.W = colW - 4;
                    nb.H = 24;
                    blocks.Add(nb);
                    y += 24 + 4;
                }
            }
            SetContentHeight(y + 10);
            TrackFade();
            if (searchQuery.Length > 0)
            {
                RecomputeSearchHits();
                if (SearchUpdated != null) SearchUpdated();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // 聊天区高度变化（队列条出现/消失、图片条、窗口缩放）时，原本贴着底部就继续保持贴底，
            // 不能因为 MaxScroll 变大/变小就让 AtBottom() 变 false 把流式跟随弄断；用户已翻上去则不动
            bool wasBottom = lastClientH <= 0 || scrollY >= Math.Max(0, contentHeight - lastClientH) - 6;
            lastClientH = ClientSize.Height;
            RecalcAll();
            if (wasBottom) ScrollToBottom();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Clicked != null) Clicked();
            if (e.Button != MouseButtons.Left) return;
            if (ThumbRect().Contains(e.Location) || TrackRect().Contains(e.Location)) return;
            if (HitCopy(e.Location) != null) return; // 点在复制按钮上：不触发文字选择
            string id; int off;
            if (HitText(e.Location, out id, out off))
            {
                selAId = selBId = id;
                selAOff = selBOff = off;
                selDragging = true;
                selDragPoint = e.Location;
                selAutoKey = null; selAutoCarry = 0; selAutoLastAt = 0;
                Capture = true;
                SyncAnimTimer();
                Invalidate();
            }
            else if (selAId != null)
            {
                selAId = selBId = null;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (selDragging)
            {
                selDragPoint = e.Location;
                // 展开的思考正文：指针拖出正文可视区且正文还能朝该方向滚时，焦点先钉在可视区边缘行，
                // 由帧循环 StepSelAutoScroll 滚正文并推进选区
                Block db = DragBodyFor(e.Location);
                if (db != null)
                {
                    GroupClip dclip = ClipOf(db);
                    var dvp = BodyViewport(db, dclip);
                    if (e.Location.Y < dvp.Top || e.Location.Y >= dvp.Bottom)
                    {
                        int dd = e.Location.Y < dvp.Top ? -1 : 1;
                        string dbk = db.SelId ?? db.Key;
                        int dcur = ReasonBodyScrollOf(db);
                        int dmax = db.Live ? ReasonBodyRevealMax(db) : Math.Max(0, db.FullH - db.H);
                        if ((dd < 0 && dcur > 0) || (dd > 0 && dcur < dmax))
                        {
                            int cy = dd < 0 ? dvp.Top : dvp.Bottom - 1;
                            FocusBodyAt(db, dclip, e.Location.X, cy);
                            Invalidate();
                            return;
                        }
                    }
                }
                string sid; int soff;
                if (HitText(e.Location, out sid, out soff))
                {
                    if (sid != selBId || soff != selBOff) { selBId = sid; selBOff = soff; Invalidate(); }
                }
                return;
            }
            base.OnMouseMove(e);
            if (ThumbRect().Contains(e.Location)) return;
            string k = HitThink(e.Location);
            string ck = k == null ? HitMsg(e.Location) : null;
            if (k != thinkHoverKey || ck != copyHoverKey)
            {
                thinkHoverKey = k;
                if (ck != copyHoverKey) SetCopyHover(ck);
                SyncAnimTimer();
                Invalidate();
            }
            bool overCopy = HitCopy(e.Location) != null;
            if (k != null || overCopy) Cursor = Cursors.Hand;
            else
            {
                string id; int off;
                Cursor = HitText(e.Location, out id, out off) ? Cursors.IBeam : Cursors.Default;
            }
        }

        // 悬停切换到另一条消息：新消息淡入，旧消息延迟淡出（除非正在显示复制成功的对勾）
        private void SetCopyHover(string ck)
        {
            string old = copyHoverKey;
            copyHoverKey = ck;
            if (ck != null)
            {
                copyHoverAt = NowMs();
                if (copyFadeKey == ck) { copyFadeKey = null; copyFadeAt = 0; }
            }
            else if (old != null && copyAnimKey != old)
            {
                copyFadeKey = old;
                copyFadeAt = NowMs();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (thinkHoverKey != null || copyHoverKey != null)
            {
                thinkHoverKey = null;
                if (copyHoverKey != null) SetCopyHover(null);
                SyncAnimTimer();
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (selDragging)
            {
                selDragging = false;
                selDragPoint = Point.Empty;
                selAutoKey = null; selAutoCarry = 0; selAutoLastAt = 0;
                Capture = false;
                if (selAId == selBId && selAOff == selBOff) { selAId = selBId = null; }
                SyncAnimTimer();
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            string ckey = HitCopy(e.Location);
            if (ckey != null)
            {
                foreach (var cb in blocks) if (cb.SelId == ckey) { CopyBlock(cb); break; }
                return;
            }
            string k = HitThink(e.Location);
            if (k == null) return;
            if (k.StartsWith("ST:"))
            {
                bool curS;
                if (!stepOpen.TryGetValue(k, out curS))
                {
                    // 首次点击按该行当前显示的开合状态翻转（自动展开的运行中工具行首次点击即收起）
                    curS = false;
                    foreach (var b in blocks)
                    {
                        if (b.Kind != 2 || b.StepRows == null) continue;
                        foreach (var rl in b.StepRows) if (rl.Key == k) { curS = rl.Open; break; }
                    }
                }
                stepOpen[k] = !curS;
            }
            else if (k.StartsWith("T:"))
            {
                var tb = FindBlockByKey(k);
                bool curT = tb != null && tb.Open;
                bool next = !curT;
                turnOpen[k] = next;
                string tk = k.Substring(2);
                if (!next)
                {
                    // 整轮收起会重置内部组/思考/工具的展开状态（对齐 DSH）
                    ResetInnerOpenStates(tk);
                }
            }
            else if (k.StartsWith("G:"))
            {
                var gb = FindBlockByKey(k);
                bool curG = gb != null && gb.Open;
                bool nextG = !curG;
                groupOpen[k] = nextG;
                string gk = k.Substring(2);
                if (nextG)
                {
                    // 打开运行中的组：定位到底部并跟随增长；打开已结束的组：从顶部开始
                    bool live = gb != null && gb.Live;
                    groupFollow[gk] = live;
                    if (!live) groupScroll[gk] = 0;
                }
            }
            else
            {
                bool cur;
                if (!thinkOpen.TryGetValue(k, out cur))
                {
                    // 首次点击必须按该行当前（默认）开合状态翻转：流式段默认展开时首次点击应收起
                    cur = false;
                    foreach (var b in blocks) if (b.Kind == 1 && b.Key == k) { cur = b.Open; break; }
                }
                thinkOpen[k] = !cur;
            }
            bool stick = AtBottom();
            RecalcAll();
            // 点开「已完成」时同步展开该轮的过程组：一次点击直接看到过程内容，之后仍可单独收起某个组
            if (k.StartsWith("T:") && turnOpen.ContainsKey(k) && turnOpen[k])
            {
                string tk = k.Substring(2);
                bool changed = false;
                foreach (var b in blocks)
                    if (b.Kind == 7 && b.Key != null && b.Key.Contains(tk) && !groupOpen.ContainsKey(b.Key))
                    { groupOpen[b.Key] = true; changed = true; }
                if (changed) RecalcAll();
            }
            if (stick) ScrollToBottom();
            Invalidate();
        }

        private void ResetInnerOpenStates(string turnKey)
        {
            var dead = new List<string>();
            foreach (var kv in groupOpen) if (kv.Key.Contains(turnKey)) dead.Add(kv.Key);
            foreach (var d in dead) { groupOpen.Remove(d); groupScroll.Remove(d.Substring(2)); groupFollow.Remove(d.Substring(2)); }
            dead.Clear();
            foreach (var kv in thinkOpen) if (kv.Key.Contains(turnKey)) dead.Add(kv.Key);
            foreach (var d in dead) thinkOpen.Remove(d);
            dead.Clear();
            foreach (var kv in stepOpen) if (kv.Key.Contains(turnKey)) dead.Add(kv.Key);
            foreach (var d in dead) stepOpen.Remove(d);
            dead.Clear();
            foreach (var kv in reasonBodyScroll) if (kv.Key.Contains(turnKey)) dead.Add(kv.Key);
            foreach (var d in dead) { reasonBodyScroll.Remove(d); reasonBodyMax.Remove(d); reasonBodyFollow.Remove(d); reasonRevealPeak.Remove(d); }
        }

        // 限高组内部滚动（DSH：滚轮在组正文上时滚动组内，到达边缘后交给外层）
        // 鼠标悬停在展开步骤卡的输入/输出/终端分区内时，优先滚动该分区（到边界后交还外层滚动，与浏览器一致）
        private double stepWheelCarry = 0;
        private double groupWheelCarry = 0;

        private bool TryScrollStepDetail(Point p, int delta)
        {
            if (!DshMode) return false;
            int wyRaw = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.Kind != 2 || b.StepRows == null) continue;
                GroupClip clip = (b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && (wyRaw < clip.Y || wyRaw >= clip.Y + clip.H)) continue;
                int wy = wyRaw + (clip != null ? clip.Scroll : 0);
                if (wy < b.Y || wy > b.Y + b.H || p.X < b.X - 2 || p.X > b.X + b.W + 2) continue;
                foreach (var rl in b.StepRows)
                {
                    if (!rl.Open) continue;
                    int cardTop = b.Y + rl.DetailY;
                    if (wy < cardTop || wy > cardTop + rl.DetailH) continue;
                    string suffix = null;
                    int contentH = 0, viewH = 0;
                    if (rl.TermCard)
                    {
                        int cmdSecH = rl.TermContentH > 0 ? rl.TermOutTop - 9 : rl.DetailH;
                        if (wy - cardTop >= 8 && wy - cardTop <= cmdSecH - 8)
                        {
                            suffix = "|tcmd"; contentH = (rl.TermLines != null ? rl.TermLines.Count : 0) * (rl.LineH > 0 ? rl.LineH : thinkLineH); viewH = cmdSecH - 16;
                        }
                        else if (rl.TermContentH > 0 && wy >= cardTop + rl.TermOutTop && wy <= cardTop + rl.TermOutTop + rl.TermViewH)
                        {
                            suffix = "|tout"; contentH = rl.TermContentH; viewH = rl.TermViewH;
                        }
                    }
                    else
                    {
                        if (rl.HasIn && wy >= cardTop + rl.InViewTop && wy <= cardTop + rl.InViewTop + rl.InViewH)
                        {
                            suffix = "|in"; contentH = rl.InContentH; viewH = rl.InViewH;
                        }
                        else if (rl.HasOut && wy >= cardTop + rl.OutViewTop && wy <= cardTop + rl.OutViewTop + rl.OutViewH)
                        {
                            suffix = "|out"; contentH = rl.OutContentH; viewH = rl.OutViewH;
                        }
                    }
                    if (suffix == null) return false;
                    int stepPx = WheelUtil.Px(delta, 36, ref stepWheelCarry);
                    if (stepPx == 0) return true;   // 小增量累计中，先吞掉，避免落到外层滚动
                    int maxSc = Math.Max(0, contentH - viewH);
                    int cur = GetStepIoScroll(rl.Key + suffix);
                    int ns = Math.Max(0, Math.Min(maxSc, cur - stepPx));
                    if (ns == cur) return false;   // 已到顶/底，交给外层限高组或会话列表滚动
                    stepIoScroll[rl.Key + suffix] = ns;
                    Invalidate();
                    return true;
                }
            }
            return false;
        }

        // 按已揭示字符数算文字高度（完整行数 + 当前行已揭示比例 × 行高，再加正文上下留白 12px）
        // 行内比例按「满行容量」算，不按当前行自己的字符数算：流式追加时最后一行还没写满，
        // 它的字符数会随新文本到达变长，若拿它当分母，同一已揭示位置算出的高度会反而变小，正文滚动就会回跳
        private static int RevealedTextHeight(List<TextLine> lines, int lineH, int reveal, int fullH)
        {
            if (reveal < 0 || lines == null || lines.Count == 0) return fullH;
            int cap = 0;
            for (int i = 0; i < lines.Count - 1; i++)
                if (lines[i].DispLen > cap) cap = lines[i].DispLen;
            if (cap <= 0) cap = lines[0].DispLen;
            if (cap <= 0) return fullH;
            double linePos = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var ln = lines[i];
                if (ln.DispLen <= 0) continue;
                if (reveal <= ln.Start) break;
                int inLine = reveal - ln.Start;
                if (inLine >= ln.DispLen) linePos += 1;
                else { linePos += Math.Min(1.0, (double)inLine / cap); break; }
            }
            int h = (int)Math.Round(linePos * lineH) + 12;
            if (h < 0) h = 0;
            if (h > fullH) h = fullH;
            return h;
        }

        private int RevealedBodyHeight(Block b)
        {
            if (b == null) return 0;
            int lh = b.LineH > 0 ? b.LineH : thinkLineH;
            int fullH = b.FullH > 0 ? b.FullH : b.H;
            return RevealedTextHeight(b.Lines, lh, b.RevealChars, fullH);
        }

        // 运行中已揭示高度取高水位：文本按突发块到达时 revealShown 会一帧落后于新长度，
        // 直接按当帧算会让高度回缩、正文与紫条一起往下跳，然后下一帧又追上去，表现为反复上下跳动
        private int RevealedBodyHeightOf(Block b)
        {
            if (b == null) return 0;
            int fullH = b.FullH > 0 ? b.FullH : b.H;
            if (!b.Live) return b.RevealChars < 0 ? fullH : RevealedBodyHeight(b);
            string bk = b.SelId ?? b.Key;
            int raw = RevealedBodyHeight(b);
            if (bk == null) return raw;
            int peak;
            reasonRevealPeak.TryGetValue(bk, out peak);
            if (raw > peak) { peak = raw; reasonRevealPeak[bk] = peak; }
            return peak > fullH ? fullH : peak;
        }

        // 运行中的思考正文只能滚到已揭示文字的底部，避免把还没渐出的空白区滚进可视区
        private int ReasonBodyRevealMax(Block b)
        {
            if (b == null || b.Kind != 3) return 0;
            int fullMax = Math.Max(0, b.FullH - b.H);
            if (!b.Live) return fullMax;
            int rm = Math.Max(0, RevealedBodyHeightOf(b) - b.H);
            return rm < fullMax ? rm : fullMax;
        }

        // 流式思考正文已揭示文字对应的竖条高度：按行内已揭示比例平滑增长，
        // 文字还没冒出来时紫条不会先按整个可视区高度伸到底
        private int ReasonBodyRevealBarH(Block b)
        {
            int fullH = b.FullH > 0 ? b.FullH : b.H;
            int fullBar = Math.Max(4, Math.Min(fullH, b.H) - 8);
            int h = RevealedBodyHeightOf(b) - 8;
            if (h < 4) h = 4;
            if (h > fullBar) h = fullBar;
            return h;
        }

        // 思考正文内部滚动偏移（已按当前可视区高度夹紧）
        private int ReasonBodyScrollOf(Block b)
        {
            if (b == null || b.Kind != 3 || b.FullH <= b.H) return 0;
            int sc;
            string bk = b.SelId ?? b.Key;
            if (bk == null || !reasonBodyScroll.TryGetValue(bk, out sc)) return 0;
            int maxSc = Math.Max(0, b.FullH - b.H);
            if (sc < 0) sc = 0;
            if (sc > maxSc) sc = maxSc;
            return sc;
        }

        // 指针下可内部滚动的思考正文块（在组窗口内且落在正文可视区内）
        private Block ReasonBodyAt(Point p)
        {
            int wyRaw = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.Kind != 3 || b.FullH <= b.H) continue;
                GroupClip clip = (b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && (wyRaw < clip.Y || wyRaw >= clip.Y + clip.H)) continue;
                int wy = wyRaw + (clip != null ? clip.Scroll : 0);
                if (wy < b.Y || wy > b.Y + b.H || p.X < b.X - 4 || p.X > b.X + b.W + 4) continue;
                return b;
            }
            return null;
        }

        // 这条思考正文所属的折叠项标题块（Kind==1，同 Key、同限高组）
        private Block ReasonHeaderOf(Block body)
        {
            if (body == null) return null;
            for (int i = 0; i < blocks.Count; i++)
            {
                var h = blocks[i];
                if (h.Kind == 1 && h.ClipId == body.ClipId && h.Key == body.Key) return h;
            }
            return null;
        }

        // 鼠标在展开的思考正文上滚轮时，先滚正文自己的可视区；到顶/底或指针在正文之外时交还给限高组/外层。
        // 向上滚（反向）时如果这条正文所属的折叠项标题已经被限高组滚出窗口（组滚动位置大于标题在组内偏移，
        // 比如组跟随底部、或之前滚到底把组带走），先把限高组滚回让标题露出来，再滚正文；
        // 不用把正文一路滚回顶才轮到组滚动、标题才出现。
        private bool TryScrollReasonBody(Point p, int delta)
        {
            if (!DshMode) return false;
            var b = ReasonBodyAt(p);
            if (b == null) return false;
            GroupClip clip = (b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
            string bk = b.SelId ?? b.Key;
            int maxSc = Math.Max(0, b.FullH - b.H);
            int cur = ReasonBodyScrollOf(b);
            if (clip != null && delta > 0)
            {
                var hb = ReasonHeaderOf(b);
                if (hb != null)
                {
                    int anchor = Math.Max(0, hb.Y - clip.Y);   // 标题完整露出时组最多能滚到这里
                    if (clip.Scroll > anchor)
                    {
                        int gpx = WheelUtil.Px(delta, 72, ref groupWheelCarry);
                        if (gpx == 0) return true;
                        int maxG = Math.Max(0, clip.ContentH - clip.H);
                        int gns = Math.Max(anchor, clip.Scroll - gpx);
                        if (gns > maxG) gns = maxG;
                        if (gns != clip.Scroll)
                        {
                            clip.Scroll = gns;
                            clip.Follow = gns >= maxG - 6;
                            groupScroll[clip.Key] = gns;
                            groupFollow[clip.Key] = clip.Follow;
                            Invalidate();
                        }
                        return true;
                    }
                }
            }
            int bodyPx = WheelUtil.Px(delta, 48, ref reasonBodyWheelCarry);
            if (bodyPx == 0) return true;   // 小增量累计中，先吞掉，避免落到外层滚动
            int lim = b.Live ? ReasonBodyRevealMax(b) : maxSc;
            int ns = Math.Max(0, Math.Min(lim, cur - bodyPx));
            if (ns == cur) return false;   // 已到顶/底，交给限高组或会话列表滚动
            reasonBodyScroll[bk] = ns;
            reasonBodyMax[bk] = maxSc;
            reasonBodyFollow[bk] = b.Live && ns >= lim - 6;
            Invalidate();
            return true;
        }

        // ===== 拖拽选择自动滚动 =====
        // 拖拽选择时指针进入滚动容器的上/下边缘带（或拖出容器外）就逐帧滚动，速度随深入程度递增并封顶。
        // 优先滚展开的思考正文自己的可视区，其次限高组窗口，最后整个会话列表。
        private Block FindSelBlock(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < blocks.Count; i++) if (blocks[i].SelId == id) return blocks[i];
            return null;
        }

        private GroupClip ClipOf(Block b)
        {
            if (!DshMode || b == null || b.ClipId < 0 || b.ClipId >= groupClips.Count) return null;
            return groupClips[b.ClipId];
        }

        // 思考正文可视区的屏幕矩形（与所属限高组窗口取交集）
        private Rectangle BodyViewport(Block b, GroupClip clip)
        {
            int by = b.Y - scrollY - (clip != null ? clip.Scroll : 0);
            var r = new Rectangle(0, by, Math.Max(1, ClientSize.Width), Math.Max(0, b.H));
            if (clip != null)
            {
                var cr = new Rectangle(0, clip.Y - scrollY, Math.Max(1, ClientSize.Width), Math.Max(0, clip.H));
                r = Rectangle.Intersect(r, cr);
            }
            return r;
        }

        // 拖拽中可自动滚动的思考正文块：锚点或焦点是正文，且指针在它可视区外或落在可视区上下边缘带内
        private Block DragBodyFor(Point p)
        {
            if (!DshMode) return null;
            Block ab = FindSelBlock(selAId);
            if (ab != null && ab.Kind == 3 && ab.FullH > ab.H)
            {
                var vp = BodyViewport(ab, ClipOf(ab));
                if (vp.Height > 0 && (p.Y < vp.Top || p.Y >= vp.Bottom || SelEdgeDir(p.Y, vp.Top, vp.Bottom) != 0)) return ab;
            }
            Block fb = FindSelBlock(selBId);
            if (fb != null && fb.Kind == 3 && fb.FullH > fb.H)
            {
                var vp = BodyViewport(fb, ClipOf(fb));
                if (vp.Height > 0 && (p.Y < vp.Top || p.Y >= vp.Bottom || SelEdgeDir(p.Y, vp.Top, vp.Bottom) != 0)) return fb;
            }
            return null;
        }

        // 指针在边缘带内返回方向：-1 向上滚，+1 向下滚，0 不滚
        private static int SelEdgeDir(int y, int top, int bot)
        {
            if (y < top + SelScrollEdge) return -1;
            if (y >= bot - SelScrollEdge) return 1;
            return 0;
        }

        private static double SelEdgeSpeed(int y, int boundary, int dir)
        {
            double depth = dir > 0 ? (y - (boundary - SelScrollEdge)) : ((boundary + SelScrollEdge) - y);
            if (depth < 0) depth = 0;
            if (depth > SelScrollRampPx) depth = SelScrollRampPx;
            return SelScrollMinSpeed + (SelScrollMaxSpeed - SelScrollMinSpeed) * (depth / SelScrollRampPx);
        }

        // 按帧间隔累计位移（px/s → px），单帧位移封顶；切换滚动目标时清零
        private int SelTakeStep(string key, double speed, double dtMs)
        {
            if (key != selAutoKey) { selAutoKey = key; selAutoCarry = 0; }
            selAutoCarry += speed * dtMs / 1000.0;
            int step = (int)selAutoCarry;
            if (step <= 0) return 0;
            if (step > SelScrollMaxStep) step = SelScrollMaxStep;
            selAutoCarry -= step;
            if (selAutoCarry > 2) selAutoCarry = 2;
            return step;
        }

        // 拖拽滚动后指针下的文字位置变了：把焦点钉在正文可视区内的指定行
        private void FocusBodyAt(Block b, GroupClip clip, int x, int screenY)
        {
            if (b == null || b.SelId == null) return;
            int gsc = clip != null ? clip.Scroll : 0;
            int wy = screenY + scrollY + gsc;
            int cx = Math.Max(b.X, Math.Min(b.X + b.W, x));
            int off = OffsetAt(b, cx, wy);
            if (selBId != b.SelId || selBOff != off) { selBId = b.SelId; selBOff = off; }
        }

        private void RefreshSelFocusAt(Point p)
        {
            string sid; int soff;
            if (HitText(p, out sid, out soff))
            {
                if (sid != selBId || soff != selBOff) { selBId = sid; selBOff = soff; }
            }
        }

        private void StepSelAutoScroll(long now)
        {
            if (!selDragging || blocks.Count == 0)
            {
                selAutoKey = null; selAutoCarry = 0; selAutoLastAt = 0;
                return;
            }
            double dt = selAutoLastAt > 0 ? (now - selAutoLastAt) : 33.0;
            if (dt < 4) dt = 4;
            if (dt > 80) dt = 33;   // 卡顿/休眠后不按大间隔猛跳
            selAutoLastAt = now;
            Point p = selDragPoint;

            // 1) 展开的思考正文自己的可视区
            Block db = DragBodyFor(p);
            if (db != null)
            {
                GroupClip clip = ClipOf(db);
                var vp = BodyViewport(db, clip);
                int d = SelEdgeDir(p.Y, vp.Top, vp.Bottom);
                if (d != 0)
                {
                    string bk = db.SelId ?? db.Key;
                    int cur = ReasonBodyScrollOf(db);
                    int maxSc = Math.Max(0, db.FullH - db.H);
                    int lim = db.Live ? ReasonBodyRevealMax(db) : maxSc;
                    if ((d < 0 && cur > 0) || (d > 0 && cur < lim))
                    {
                        double sp = SelEdgeSpeed(p.Y, d > 0 ? vp.Bottom : vp.Top, d);
                        int step = SelTakeStep("b:" + bk, sp, dt);
                        if (step <= 0) return;   // 本帧累计不足 1px，等下一帧，别落到外层
                        int ns = Math.Max(0, Math.Min(lim, cur + d * step));
                        if (ns != cur)
                        {
                            reasonBodyScroll[bk] = ns;
                            reasonBodyMax[bk] = maxSc;
                            reasonBodyFollow[bk] = db.Live && ns >= lim - 6;
                            int cy = p.Y < vp.Top ? vp.Top : (p.Y >= vp.Bottom ? vp.Bottom - 1 : p.Y);
                            FocusBodyAt(db, clip, p.X, cy);
                            Invalidate();
                        }
                        return;
                    }
                    // 正文已滚到这一侧的尽头：继续看外层能不能滚
                }
            }

            // 2) 限高组窗口
            Block fb = FindSelBlock(selBId) ?? FindSelBlock(selAId);
            if (fb == null) return;
            GroupClip gc = ClipOf(fb);
            if (gc != null)
            {
                int top = gc.Y - scrollY, bot = top + gc.H;
                int d = SelEdgeDir(p.Y, top, bot);
                if (d != 0)
                {
                    int maxSc = Math.Max(0, gc.ContentH - gc.H);
                    if ((d < 0 && gc.Scroll > 0) || (d > 0 && gc.Scroll < maxSc))
                    {
                        double sp = SelEdgeSpeed(p.Y, d > 0 ? bot : top, d);
                        int step = SelTakeStep("g:" + gc.Key, sp, dt);
                        if (step <= 0) return;
                        int ns = Math.Max(0, Math.Min(maxSc, gc.Scroll + d * step));
                        if (ns != gc.Scroll)
                        {
                            gc.Scroll = ns;
                            gc.Follow = ns >= maxSc - 6;
                            groupScroll[gc.Key] = ns;
                            groupFollow[gc.Key] = gc.Follow;
                            int cy = p.Y < top ? top + 1 : (p.Y >= bot ? bot - 1 : p.Y);
                            RefreshSelFocusAt(new Point(p.X, cy));
                            Invalidate();
                        }
                        return;
                    }
                }
            }

            // 3) 整个会话列表
            int od = SelEdgeDir(p.Y, 0, ClientSize.Height);
            if (od != 0)
            {
                bool can = od < 0 ? scrollY > 0 : scrollY < MaxScroll;
                if (can)
                {
                    double sp = SelEdgeSpeed(p.Y, od > 0 ? ClientSize.Height : 0, od);
                    int step = SelTakeStep("o", sp, dt);
                    if (step <= 0) return;
                    int ns = Math.Max(0, Math.Min(MaxScroll, scrollY + od * step));
                    if (ns != scrollY)
                    {
                        scrollY = ns;
                        int cy = p.Y < 0 ? 1 : (p.Y >= ClientSize.Height ? ClientSize.Height - 1 : p.Y);
                        RefreshSelFocusAt(new Point(p.X, cy));
                        Invalidate();
                    }
                    return;
                }
            }
            selAutoKey = null;
            selAutoCarry = 0;
        }

        protected override bool HandleWheel(Point p, int delta)
        {
            if (TryScrollStepDetail(p, delta)) return true;
            if (TryScrollReasonBody(p, delta)) return true;
            if (DshMode && groupClips.Count > 0)
            {
                // 滚轮触发范围锁在思考窗（红框）内：横向落在对话列内、纵向落在组窗口内才滚思考窗；
                // 红框外（左侧空白、下方回复区等）滚动对话页本身；两个区域互不串扰，窗内滚到边界也不带动对话页
                int wy = p.Y + scrollY;
                int gx0 = ColLeft() - 4, gx1 = ColLeft() + ColWidth() + 4;
                if (p.X >= gx0 && p.X <= gx1)
                for (int i = 0; i < groupClips.Count; i++)
                {
                    var c = groupClips[i];
                    if (wy < c.Y || wy >= c.Y + c.H) continue;
                    int maxScroll = Math.Max(0, c.ContentH - c.H);
                    if (maxScroll <= 0) break;
                    int ns = c.Scroll - WheelUtil.Px(delta, 72, ref groupWheelCarry);
                    if (ns < 0) ns = 0;
                    if (ns > maxScroll) ns = maxScroll;
                    if (ns != c.Scroll)
                    {
                        c.Scroll = ns;
                        c.Follow = ns >= maxScroll - 6;
                        groupScroll[c.Key] = ns;
                        groupFollow[c.Key] = c.Follow;
                        Invalidate();
                    }
                    return true;
                }
            }
            return base.HandleWheel(p, delta);
        }

        private void DrawEmpty(Graphics g)
        {
            int cx = ClientSize.Width / 2;
            int cy = Math.Max(50, ClientSize.Height / 2 - 72);
            var mark = new Rectangle(cx - 22, cy, 44, 44);
            if (!Brand.Draw(g, mark))
            {
                using (var p = Ui.RoundRect(mark, 14))
                using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, p);
                using (var p = Ui.RoundRect(mark, 14))
                using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, p);
                using (var p = Ui.Sparkle(new RectangleF(cx - 11, cy + 11, 22, 22)))
                using (var b = new SolidBrush(Theme.AccentInk)) g.FillPath(b, p);
            }
            string h1 = "Halcyon";
            var s1 = TextRenderer.MeasureText(h1, emptyTitle);
            TextRenderer.DrawText(g, h1, emptyTitle, new Point(cx - s1.Width / 2, cy + 58), Theme.TextPri, TextFormatFlags.NoPadding);
            string h2 = "这儿还空着，说点什么吧";
            var s2 = TextRenderer.MeasureText(h2, emptySub);
            TextRenderer.DrawText(g, h2, emptySub, new Point(cx - s2.Width / 2, cy + 58 + s1.Height + 6), Theme.TextTer, TextFormatFlags.NoPadding);
        }

        // 找限高组顶部第一条完整可见行（被顶边裁断的半行跳过），返回行顶/行底屏幕坐标
        private bool GroupTopLineBounds(int cid, GroupClip clip, int sy, out int lineTop, out int lineBottom)
        {
            lineTop = lineBottom = 0;
            int clipTop = clip.Y + sy;
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                if (b.ClipId != cid) continue;
                int by = b.Y + sy - clip.Scroll;
                if (by + b.H <= clipTop) continue;
                if (b.Lines != null && b.Lines.Count > 0)
                {
                    int lh = b.LineH > 0 ? b.LineH : msgLineH;
                    int bsc = ReasonBodyScrollOf(b);   // 正文内部滚动：行位置要减掉正文自己的滚动偏移
                    int vpBot = by + b.H;
                    for (int li = 0; li < b.Lines.Count; li++)
                    {
                        var ln = b.Lines[li];
                        if (ln.DispLen <= 0) continue;
                        int ly = by + b.TextY + ln.Y - bsc;
                        if (ly < clipTop) continue;   // 行顶在顶边之上（含被裁断的半行）一律跳过
                        if (ly >= vpBot) continue;    // 正文可视区之外被裁掉的行不算
                        lineTop = ly;
                        lineBottom = ly + lh;
                        return true;
                    }
                    continue;
                }
                if (by >= clipTop - 1)
                {
                    lineTop = by;
                    lineBottom = by + Math.Min(b.H, 24);
                    return true;
                }
                return false;
            }
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (events.Count == 0)
            {
                DrawEmpty(g);
                DrawScroll(g);
                return;
            }

            int sy = -scrollY;
            int curClip = -1;
            paintClip = Rectangle.Empty;
            for (int bi = 0; bi < blocks.Count; bi++)
            {
                var b = blocks[bi];
                GroupClip clip = (DshMode && b.ClipId >= 0 && b.ClipId < groupClips.Count) ? groupClips[b.ClipId] : null;
                if (clip != null && curClip != b.ClipId)
                {
                    if (curClip >= 0) g.ResetClip();
                    var clipRect = new Rectangle(0, clip.Y + sy, ClientSize.Width, clip.H);
                    g.SetClip(clipRect);
                    paintClip = clipRect;
                    curClip = b.ClipId;
                }
                else if (clip == null && curClip >= 0)
                {
                    g.ResetClip();
                    paintClip = Rectangle.Empty;
                    curClip = -1;
                }
                int by = b.Y + sy - (clip != null ? clip.Scroll : 0);
                if (clip != null)
                {
                    if (by + b.H < clip.Y + sy - 2 || by > clip.Y + sy + clip.H + 2) continue;
                }
                else if (by + b.H + TimeH < -20 || by > ClientSize.Height + 20) continue;
                // 行级动画裁剪：只绘制块内前 ClipH 像素（与限高组裁剪取交集）
                Rectangle baseClip = clip != null ? new Rectangle(0, clip.Y + sy, ClientSize.Width, clip.H) : Rectangle.Empty;
                bool blockClipped = b.ClipH >= 0 && b.ClipH < b.H;
                if (blockClipped)
                {
                    var bc = new Rectangle(0, by, ClientSize.Width, Math.Max(1, b.ClipH));
                    if (!baseClip.IsEmpty) bc = Rectangle.Intersect(bc, baseClip);
                    if (bc.Width <= 0 || bc.Height <= 0) continue;
                    g.SetClip(bc);
                    paintClip = bc;
                }
                if (!b.User && b.Kind == 11)
                {
                    // 已中断标记：静态灰字，工作模式与气泡模式共用
                    TDraw(g, b.Text ?? "已中断", thinkLabelFont, new Rectangle(b.X, by, Math.Max(10, b.W), 24), Theme.TextTer,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else if (DshMode && !b.User && (b.Kind == 6 || b.Kind == 7))
                {
                    bool hov = thinkHoverKey == b.Key;
                    Color cc = hov ? Theme.TextSec : Theme.TextTer;
                    bool showChevron = b.Kind == 7 || b.Foldable;
                    bool chevronInsteadOfIcon = b.Kind == 7 && (hov || b.Open);
                    if (b.Kind == 7 && !chevronInsteadOfIcon)
                    {
                        // 类别图标（DSH：悬停/展开时换成箭头）；运行中组用 Halcyon 主题强调色
                        DrawActivityIcon(g, b.IconKind, new Rectangle(b.X, by + 4, 16, 16), b.Live ? Theme.Accent : Theme.TextTer);
                    }
                    else if (showChevron)
                    {
                        DrawChevron(g, b.X + 8, by + 11, b.Open, cc, 1.4f);
                    }
                    int lx6 = b.Kind == 7 ? (b.X + 22) : (b.Foldable ? b.X + 22 : b.X + 2);
                    var hrect = new Rectangle(lx6, by, Math.Max(10, b.X + b.W - lx6), 24);
                    Color hcol = b.Kind == 7 && b.Live ? (hov ? Theme.TextPri : Theme.TextSec) : (hov ? Theme.TextSec : Theme.TextTer);
                    if (b.Kind == 7 && b.Live)
                    {
                        // DSH ProcessGroupHeader 的 TextShimmer（运行中组头文字带流光）
                        TDrawShimmer(g, b.Text ?? "", thinkLabelFont, hrect, hcol, ShimmerHi(), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis, true);
                    }
                    else
                        TDraw(g, b.Text ?? "", thinkLabelFont, hrect, hcol,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else if (DshMode && !b.User && b.Kind == 1)
                {
                    DrawReasonHeader(g, b, by);
                }
                else if (DshMode && !b.User && b.Kind == 3)
                {
                    // 思考正文：左侧竖线 + 低对比度文字；正在流式输出时用 Halcyon 主题色加粗竖线呼应「深度思考中」
                    // 正文超过可视区高度时自己有内部滚动：滚轮在正文上只滚正文（见 TryScrollReasonBody）
                    int bodySc = ReasonBodyScrollOf(b);
                    bool bodyScroll = b.FullH > b.H;
                    Rectangle prevClip = paintClip;
                    Rectangle bodyVp = Rectangle.Empty;
                    if (bodyScroll)
                    {
                        bodyVp = new Rectangle(0, by, ClientSize.Width, b.H);
                        if (!prevClip.IsEmpty) bodyVp = Rectangle.Intersect(bodyVp, prevClip);
                        if (bodyVp.Width <= 0 || bodyVp.Height <= 0) continue;
                        g.SetClip(bodyVp);
                        paintClip = bodyVp;
                    }
                    int barH = b.H - 8;
                    if (b.Live) barH = Math.Min(barH, ReasonBodyRevealBarH(b));
                    using (var lb = new SolidBrush(b.Live ? Theme.Accent : Theme.ThinkBodyLine))
                    {
                        if (b.Live) g.FillRectangle(lb, b.X + 2, by + 4, 2, Math.Max(4, barH));
                        else g.FillRectangle(lb, b.X + 2, by + 6, 1, Math.Max(4, b.H - 12));
                    }
                    DrawSelectable(g, b, by - bodySc, thinkBodyFont, b.Live ? Theme.TextSec : Theme.ThinkBodyText);
                    if (bodyScroll)
                    {
                        // 正文可视区上下 24px 渐隐（与限高组同一套），别让滚动边界把字硬切
                        int maxSc = Math.Max(0, b.FullH - b.H);
                        var oldSm3 = g.SmoothingMode;
                        g.SmoothingMode = SmoothingMode.None;
                        if (bodySc > 0)
                        {
                            int th = Math.Min(GroupCapFade, bodyVp.Height);
                            var tr = new Rectangle(0, bodyVp.Y, ClientSize.Width, th);
                            using (var lg = new LinearGradientBrush(new Rectangle(tr.X, tr.Y - 1, tr.Width, tr.Height + 2), Theme.WinBg, Color.FromArgb(0, Theme.WinBg), LinearGradientMode.Vertical))
                                g.FillRectangle(lg, tr);
                        }
                        if (bodySc < maxSc)
                        {
                            int bh = Math.Min(GroupCapFade, bodyVp.Height);
                            var br = new Rectangle(0, bodyVp.Bottom - bh, ClientSize.Width, bh);
                            using (var lg = new LinearGradientBrush(new Rectangle(br.X, br.Y - 1, br.Width, br.Height + 2), Color.FromArgb(0, Theme.WinBg), Theme.WinBg, LinearGradientMode.Vertical))
                                g.FillRectangle(lg, br);
                        }
                        g.SmoothingMode = oldSm3;
                        if (prevClip.IsEmpty) g.ResetClip(); else g.SetClip(prevClip);
                        paintClip = prevClip;
                    }
                }
                else if (DshMode && !b.User && b.Kind == 2)
                {
                    if (b.Steps != null && b.Steps.Count > 0)
                    {
                        var rows = b.StepRows;
                        // Halcyon 行动轨迹：步骤行之间用细竖线串联（展开卡绘制在后，自然盖住穿卡部分）
                        using (var tbLine = new SolidBrush(Theme.ThinkBodyLine))
                        {
                            for (int i = 0; i < b.Steps.Count - 1; i++)
                            {
                                var r0 = (rows != null && i < rows.Count) ? rows[i] : null;
                                var r1 = (rows != null && i + 1 < rows.Count) ? rows[i + 1] : null;
                                int y0 = by + (r0 != null ? r0.RowY : i * 24) + 21;
                                int y1 = by + (r1 != null ? r1.RowY : (i + 1) * 24) + 3;
                                if (y1 > y0) g.FillRectangle(tbLine, b.X + 7, y0, 1, y1 - y0);
                            }
                        }
                        for (int i = 0; i < b.Steps.Count; i++)
                        {
                            var st = b.Steps[i];
                            var rl = (rows != null && i < rows.Count) ? rows[i] : null;
                            int ry = by + (rl != null ? rl.RowY : i * 24);
                            int fullRowH = (rl != null && rl.Open) ? (rl.RowH + rl.DetailH + 8) : 24;
                            if (clip != null)
                            {
                                int clipTopScreen = clip.Y + sy;
                                if (ry + fullRowH <= clipTopScreen || ry >= clipTopScreen + clip.H) continue;
                            }
                            else if (ry + fullRowH < -20 || ry > ClientSize.Height + 20) continue;
                            bool running = st.Status == "running";
                            bool stopped = st.Status == "cancelled";
                            bool failed = st.Status == "fail" || (!running && !stopped && !st.Ok);
                            bool hov = rl != null && thinkHoverKey == rl.Key;
                            bool open = rl != null && rl.Open;
                            bool expandable = rl == null || rl.Expandable;
                            string cat = string.IsNullOrEmpty(st.Category) ? InferCategory(st.Name) : st.Category;
                            if (hov)
                            {
                                var hr = new Rectangle(b.X - 6, ry, b.W + 12, 24);
                                using (var hp = Ui.RoundRect(hr, 6))
                                using (var hb = new SolidBrush(Theme.SideHover)) g.FillPath(hb, hp);
                            }
                            // 左侧：类别图标；悬停或展开时换成箭头（不可展开的行保持图标）
                            if (expandable && (hov || open))
                            {
                                DrawChevron(g, b.X + 8, ry + 11, open, (hov || open) ? Theme.TextSec : Theme.TextTer, 1.3f);
                            }
                            else
                            {
                                DrawActivityIcon(g, cat, new Rectangle(b.X, ry + 4, 16, 16), running ? Theme.Accent : (failed ? Theme.Danger : Theme.TextTer));
                            }
                            // 右侧小耗时（Halcyon 原版步骤耗时，非运行中且有时长时显示；预留宽度避免与摘要重叠）
                            string elText = (!running && st.Ms > 0) ? FmtElapsed(st.Ms) : "";
                            int elW = 0;
                            if (elText.Length > 0)
                            {
                                elW = TextRenderer.MeasureText(elText, thinkLabelFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width + 2;
                                TDraw(g, elText, thinkLabelFont, new Rectangle(b.X + b.W - elW - 2, ry, elW + 2, 24), Theme.TextTer,
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            }
                            string nm = string.IsNullOrEmpty(st.Label) ? (st.Name ?? "") : st.Label;
                            var nsz = TextRenderer.MeasureText(nm, thinkFont, new Size(10000, 100), TextFormatFlags.NoPadding);
                            int nx = b.X + 22;
                            int maxTitle = 170;
                            int used = Math.Min(nsz.Width, maxTitle);
                            TDraw(g, nm, thinkFont, new Rectangle(nx, ry, used, 24),
                                Theme.StepText, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                            // 退出码徽标（DSH terminalExitLabel）：只在命令失败（非 0 退出码/异常终止）时出现；正常退出码 0 不显示徽标
                            string exitText = null;
                            if (cat == "commands" && !running && !stopped)
                            {
                                int code;
                                if (TryExitCode(st.Output, out code) && code != 0) exitText = "退出码 " + code;
                                else if (failed && !TryExitCode(st.Output, out code)) exitText = "未正常退出";
                            }
                            int badgeW = 0;
                            int bszW = 0;
                            if (exitText != null)
                            {
                                var bsz = TextRenderer.MeasureText(exitText, thinkLabelFont, new Size(10000, 100), TextFormatFlags.NoPadding);
                                bszW = bsz.Width;
                                badgeW = bszW + 22;
                            }
                            string detail = st.Detail ?? "";
                            if (detail == nm) detail = "";
                            bool noArgsHint = false;
                            if (detail.Length == 0 && failed && exitText == null) detail = FirstLine(st.Output ?? "");
                            // 主干把含临时工具（如「读取任务输出」inspect_execution）的回合标为 transient 后，
                            // 后续工具的参数与结果都不落盘（tool_start 里 arguments 只剩「临时参数不保存」），
                            // 这些行只剩「运行命令 + 耗时」，看起来像挤成一堆的空行——给一句灰字说明它们为什么没有摘要
                            if (detail.Length == 0 && !running && !failed && string.IsNullOrEmpty(st.Args) && string.IsNullOrEmpty(st.Output))
                            {
                                detail = "参数未保存";
                                noArgsHint = true;
                            }
                            bool showSep = detail.Length > 0;
                            int dx = nx + used;
                            if (showSep)
                            {
                                // 2x2 分隔点（DSH .sep，左右各 8px 间距）
                                using (var sb2 = new SolidBrush(Theme.TextTer)) g.FillEllipse(sb2, dx + 8, ry + 11, 2, 2);
                                dx += 18;
                            }
                            if (detail.Length > 0)
                            {
                                int availW = b.X + b.W - elW - (elW > 0 ? 8 : 0) - (exitText != null ? badgeW + 8 : 0) - dx;
                                int dw = Math.Max(20, availW);
                                if (availW > 24)
                                {
                                    Color dc = noArgsHint ? Theme.TextTer : (failed && exitText == null ? Theme.Danger : (stopped ? Theme.TextTer : (running ? Theme.TextSec : Theme.ThinkText)));
                                    TDrawShimmer(g, detail, thinkLabelFont, new Rectangle(dx, ry, dw, 24), dc, ShimmerHi(), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis, running);
                                }
                                // 徽标紧跟摘要文本之后（DSH .badge margin-left: 8px），不再右对齐到整行末尾
                                var msz = TextRenderer.MeasureText(detail, thinkLabelFont, new Size(Math.Max(20, availW), 24), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                                dx += msz.Width;
                            }
                            if (exitText != null)
                            {
                                int bx = detail.Length > 0 ? dx + 8 : dx;
                                var br = new Rectangle(bx, ry + 3, badgeW, 18);
                                using (var bp = Ui.RoundRect(br, 9))
                                using (var bb2 = new SolidBrush(Theme.PillBg)) g.FillPath(bb2, bp);
                                using (var bp = Ui.RoundRect(br, 9))
                                using (var bpen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(bpen, bp);
                                using (var db2 = new SolidBrush(Theme.Danger)) g.FillEllipse(db2, bx + 8, ry + 10, 4, 4);
                                TDraw(g, exitText, thinkLabelFont, new Rectangle(bx + 15, ry + 3, bszW + 2, 18), Theme.TextSec,
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            }
                            if (rl != null && rl.Open)
                            {
                                if (rl.AnimH == 0)
                                {
                                    // 行级动画刚起步/收尾，详情卡还没露出来
                                }
                                else if (rl.AnimH >= 0 && rl.AnimH < rl.DetailH)
                                {
                                    var cc = new Rectangle(0, by + rl.DetailY, ClientSize.Width, Math.Max(1, rl.AnimH));
                                    if (!baseClip.IsEmpty) cc = Rectangle.Intersect(cc, baseClip);
                                    if (cc.Width > 0 && cc.Height > 0)
                                    {
                                        g.SetClip(cc);
                                        paintClip = cc;
                                        DrawStepDetailCard(g, b, rl, by, failed);
                                        if (rl.AnimAlpha < 1f)
                                        {
                                            int va = (int)(255 * (1f - Math.Max(0f, Math.Min(1f, rl.AnimAlpha))));
                                            if (va > 0)
                                            {
                                                using (var veil = new SolidBrush(Color.FromArgb(va, Theme.WinBg)))
                                                    g.FillRectangle(veil, new Rectangle(b.X - 2, by + rl.DetailY, b.W + 4, Math.Min(rl.AnimH, rl.DetailH)));
                                            }
                                        }
                                        if (baseClip.IsEmpty) { g.ResetClip(); paintClip = Rectangle.Empty; }
                                        else { g.SetClip(baseClip); paintClip = baseClip; }
                                    }
                                }
                                else DrawStepDetailCard(g, b, rl, by, failed);
                            }
                        }
                    }
                }
                else if (DshMode && !b.User && b.Kind == 10)
                {
                    // 运行中状态行（对齐 DSH RunningStatus）：鲸鱼尾 + 「等待响应中 / 深度求索中，用时 N 秒 ···」
                    string head = string.IsNullOrEmpty(b.StatusHead) ? "深度求索中" : b.StatusHead;
                    string label;
                    // 运行起点取「回合里用户消息的时间」与「本轮开始时刻」中较晚的那个：
                    // 新一轮用户消息还没落进列表时回合起点是上一轮的（旧），取本轮开始时刻立即从 0 计时；
                    // 队列接续/外部发起的轮次则取本回合用户消息时间，不会沿用上一轮的累计
                    long runStart = RunStartMs > b.StartMs ? RunStartMs : b.StartMs;
                    if (runStart > 0)
                    {
                        long elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - runStart;
                        label = head + "，用时 " + FmtRunDuration(Math.Max(1000, elapsed)) + " ···";
                    }
                    else label = head;
                    // DSH .runningDivider：上一项不是用户/插话输入时，状态行上方有细分隔线
                    using (var divb = new SolidBrush(Theme.ThinkBodyLine)) g.FillRectangle(divb, b.X, by + 2, Math.Max(10, b.W), 1);
                    DrawWhaleTail(g, new Rectangle(b.X, by + 4, 16, 16), Theme.Accent);
                    Color deepHi = Theme.IsLight ? Color.FromArgb(20, 50, 190) : Color.FromArgb(180, 220, 255);
                    TDrawShimmer(g, label, thinkLabelFont, new Rectangle(b.X + 22, by, b.W - 22, 24), Theme.Accent, deepHi,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis, true);
                }
                else if (DshMode && !b.User)
                {
                    if (b.ShowLabel || b.Kind == 0)
                    {
                        string pname = string.IsNullOrEmpty(b.PersonaName) ? ActivePersonaName : b.PersonaName;
                        if (pname.Length == 0) pname = "伴侣";
                        int nw = TextRenderer.MeasureText(g, pname, labelFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                        // 标签行高 20：名字、圆点、时间、复制按钮都按这一行竖向居中，保证互相对齐
                        TextRenderer.DrawText(g, pname, labelFont, new Rectangle(b.X, by, nw + 2, 20), Theme.TextSec,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        // 圆点放在名字后面：这条回复的人格就是当前正在使用的人格 → 绿点；否则灰点
                        bool inUse = string.IsNullOrEmpty(b.PersonaId) || string.IsNullOrEmpty(ActivePersonaId) || b.PersonaId == ActivePersonaId;
                        using (var dot = new SolidBrush(inUse ? Theme.Ok : Theme.TextTer))
                            g.FillEllipse(dot, b.X + nw + 7, by + 7, 6, 6);
                        string t = FmtTime(b.Time);
                        if (t.Length > 0)
                        {
                            int tw2 = TextRenderer.MeasureText(t, labelTimeFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                            TextRenderer.DrawText(g, t, labelTimeFont, new Rectangle(b.X + nw + 20, by, tw2 + 2, 20), Theme.TextTer,
                                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        }
                    }
                    if (b.Kind == 4) DrawTable(g, b, by);
                    else DrawSelectable(g, b, by, b.Font ?? msgFont, Theme.MsgText);
                    DrawLiveTextTail(g, b, by);
                }
                else
                {
                    if (b.ShowLabel)
                    {
                        int ly = by - LabelH;
                        if (b.User)
                        {
                            // 用户气泡：时间放在气泡上方，靠右对齐气泡右边缘
                            string ut = FmtTime(b.Time);
                            if (ut.Length > 0)
                            {
                                int uw = TextRenderer.MeasureText(ut, labelTimeFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                                TextRenderer.DrawText(g, ut, labelTimeFont, new Rectangle(b.X + b.W - uw, ly, uw + 2, LabelH), Theme.TextTer,
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            }
                        }
                        else
                        {
                            // 气泡模式 AI 消息（仅分段第一段）：气泡上方画人格名 + 状态圆点（当前人格绿点）+ 时间，与工作模式一致
                            string pname = BlockPersonaName(b);
                            int nw = TextRenderer.MeasureText(g, pname, labelFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                            TextRenderer.DrawText(g, pname, labelFont, new Rectangle(b.X, ly, nw + 2, LabelH), Theme.TextSec,
                                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            bool inUse = string.IsNullOrEmpty(b.PersonaId) || string.IsNullOrEmpty(ActivePersonaId) || b.PersonaId == ActivePersonaId;
                            using (var dotB = new SolidBrush(inUse ? Theme.Ok : Theme.TextTer))
                                g.FillEllipse(dotB, b.X + nw + 7, ly + LabelH / 2 - 3, 6, 6);
                            string lt = FmtTime(b.Time);
                            if (b.ShowTime && lt.Length > 0)
                            {
                                int ltw = TextRenderer.MeasureText(lt, labelTimeFont, new Size(10000, 100), TextFormatFlags.NoPadding).Width;
                                TextRenderer.DrawText(g, lt, labelTimeFont, new Rectangle(b.X + nw + 20, ly, ltw + 2, LabelH), Theme.TextTer,
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            }
                        }
                    }
                    var rect = new Rectangle(b.X, by, b.W, b.H);
                    using (var path = Ui.BubbleRect(rect, 16, b.User))
                    using (var br = new SolidBrush(b.User ? Theme.UserBubble : Theme.BotBubble))
                        g.FillPath(br, path);
                    using (var path = Ui.BubbleRect(rect, 16, b.User))
                    using (var pen = new Pen(b.User ? Theme.UserBubbleLine : Theme.BotBubbleLine, 1f))
                        g.DrawPath(pen, path);
                    if (b.Images != null && b.Images.Count > 0) DrawBlockImages(g, b, by);
                    DrawSelectable(g, b, by, msgFont, b.User ? Theme.UserText : Theme.MsgText);
                }
                if (blockClipped)
                {
                    // 行级动画透明度：用背景色覆盖近似淡入/淡出
                    if (b.AnimAlpha < 1f)
                    {
                        int vh = Math.Max(1, Math.Min(b.H, b.ClipH));
                        int va = (int)(255 * (1f - Math.Max(0f, Math.Min(1f, b.AnimAlpha))));
                        if (va > 0)
                        {
                            using (var veil = new SolidBrush(Color.FromArgb(va, Theme.WinBg)))
                                g.FillRectangle(veil, new Rectangle(b.X - 8, by, b.W + 16, vh));
                        }
                    }
                    if (baseClip.IsEmpty) { g.ResetClip(); paintClip = Rectangle.Empty; }
                    else { g.SetClip(baseClip); paintClip = baseClip; }
                }
                else if (b.AnimAlpha < 1f)
                {
                    int va = (int)(255 * (1f - Math.Max(0f, Math.Min(1f, b.AnimAlpha))));
                    if (va > 0)
                    {
                        using (var veil = new SolidBrush(Color.FromArgb(va, Theme.WinBg)))
                            g.FillRectangle(veil, new Rectangle(b.X - 8, by, b.W + 16, Math.Max(1, b.H)));
                    }
                }
                if (searchHits.Count > 0 && IsSearchableBlock(b))
                {
                    int hp = searchHits.IndexOf(bi);
                    if (hp >= 0)
                    {
                        bool cur = hp == searchIndex;
                        bool dshBlock = DshMode;
                        if (b.User || !dshBlock)
                        {
                            // 气泡消息：高亮直接作用在气泡自身上（内染色 + 描边），不再套一层分离的外框
                            var br0 = new Rectangle(b.X, by, b.W, b.H);
                            using (var path = Ui.BubbleRect(br0, 16, b.User))
                            using (var wash = new SolidBrush(Color.FromArgb(cur ? 24 : 10, Theme.Accent)))
                                g.FillPath(wash, path);
                            using (var path = Ui.BubbleRect(br0, 16, b.User))
                            using (var pen = cur
                                ? new Pen(Theme.Accent, 1.8f)
                                : new Pen(Color.FromArgb(170, Theme.AccentLine), 1.3f))
                                g.DrawPath(pen, path);
                            // 竖向指示条：用户消息在气泡右侧（避开左侧复制按钮），助手气泡在左侧
                            int bh = Math.Max(16, b.H - 16);
                            int bw = cur ? 4 : 3;
                            int bx = b.User ? br0.Right + 6 : br0.X - 7;
                            var bar = new Rectangle(bx, br0.Y + (br0.Height - bh) / 2, bw, bh);
                            using (var path = Ui.RoundRect(bar, 2))
                            using (var bb = new SolidBrush(cur ? Theme.Accent : Color.FromArgb(150, Theme.AccentLine)))
                                g.FillPath(bb, path);
                        }
                        else
                        {
                            // 工作模式正文：首块顶部是人格名/时间标签行，高亮从正文开始，不再向上外扩压到“已完成”折叠行；
                            // 思考正文紧贴思考标题行，同样收窄上下外扩
                            int topY = by - 8, botPad = 8;
                            if (b.ShowLabel && b.TextY >= 20) topY = by + b.TextY;
                            else if (b.Kind == 3) { topY = by + 2; botPad = 2; }
                            var hr = new Rectangle(b.X - 8, topY, b.W + 16, (by + b.H + botPad) - topY);
                            const int rad = 12;
                            // 柔和的强调色底色：当前命中略明显，其余只做淡淡提示
                            using (var path = Ui.RoundRect(hr, rad))
                            using (var wash = new SolidBrush(Color.FromArgb(cur ? 26 : 10, Theme.Accent)))
                                g.FillPath(wash, path);
                            if (cur)
                            {
                                using (var path = Ui.RoundRect(hr, rad))
                                using (var pen = new Pen(Color.FromArgb(100, Theme.Accent), 1.3f))
                                    g.DrawPath(pen, path);
                            }
                            int bh = Math.Max(16, hr.Height - 14);
                            int bw = cur ? 4 : 3;
                            var bar = new Rectangle(hr.X - 8, hr.Y + (hr.Height - bh) / 2, bw, bh);
                            using (var path = Ui.RoundRect(bar, 2))
                            using (var bb = new SolidBrush(cur ? Theme.Accent : Color.FromArgb(150, Theme.AccentLine)))
                                g.FillPath(bb, path);
                        }
                    }
                }
                DrawCopyButton(g, b, sy);
                if (b.FadeAt >= 0)
                {
                    double p = (NowMs() - b.FadeAt) / (double)FadeMs;
                    if (p < 0) p = 0;
                    if (p < 1)
                    {
                        double q = 1 - p;
                        int a = (int)(255 * q * q);
                        if (a > 255) a = 255;
                        int extra = (b.ShowLabel && !(DshMode && !b.User)) ? LabelH : 0;
                        int vy = by - extra - (b.User ? 4 : 2);
                        int vh = b.H + extra + (b.User ? 8 : 4);
                        using (var veil = new SolidBrush(Color.FromArgb(a, Theme.WinBg)))
                            g.FillRectangle(veil, new Rectangle(b.X - 8, vy, b.W + 16, vh));
                    }
                }
            }
            if (curClip >= 0) { g.ResetClip(); paintClip = Rectangle.Empty; }
            // 限高组上下 24px 渐隐（DSH fadeTop / fadeBottom）
            if (DshMode && groupClips.Count > 0)
            {
                for (int ci = 0; ci < groupClips.Count; ci++)
                {
                    var c = groupClips[ci];
                    int cy = c.Y + sy;
                    if (cy > ClientSize.Height + 4 || cy + c.H < -4) continue;
                    int maxScroll = Math.Max(0, c.ContentH - c.H);
                    if (maxScroll <= 0) continue;
                    int effTop = cy;
                    if (c.Scroll > 0)
                    {
                        // 顶部渐隐沿用尾部同一套 24px 线性渐变，透明端对齐第一条完整行行底；
                        // 顶边到该行行首之间先用背景色盖住被裁断的半行，让第一行整行从暗到亮淡入。
                        // 注意：这里必须关掉抗锯齿再画实色/渐变矩形，否则整数矩形边缘会各吃半像素，
                        // 顶边那半行会被漏出 1px 残影（看起来像顶部一条横线截断）。
                        int lineTop, lineBottom;
                        int gradTop = effTop, gradBot = effTop + GroupCapFade;
                        bool hasLine = GroupTopLineBounds(ci, c, sy, out lineTop, out lineBottom);
                        if (hasLine)
                        {
                            gradTop = Math.Max(effTop, lineBottom - GroupCapFade);
                            gradBot = lineBottom;
                        }
                        var oldSm = g.SmoothingMode;
                        g.SmoothingMode = SmoothingMode.None;
                        if (hasLine)
                        {
                            int coverBot = Math.Max(effTop, Math.Min(lineTop, gradBot));
                            if (coverBot > effTop)
                            {
                                using (var sb = new SolidBrush(Theme.WinBg))
                                    g.FillRectangle(sb, new Rectangle(0, effTop, ClientSize.Width, coverBot - effTop));
                            }
                        }
                        var r = new Rectangle(0, gradTop, ClientSize.Width, Math.Max(1, gradBot - gradTop));
                        using (var lg = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), Theme.WinBg, Color.FromArgb(0, Theme.WinBg), LinearGradientMode.Vertical))
                            g.FillRectangle(lg, r);
                        g.SmoothingMode = oldSm;
                    }
                    if (c.Scroll < maxScroll)
                    {
                        var r = new Rectangle(0, cy + c.H - GroupCapFade, ClientSize.Width, GroupCapFade);
                        using (var lg = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), Color.FromArgb(0, Theme.WinBg), Theme.WinBg, LinearGradientMode.Vertical))
                            g.FillRectangle(lg, r);
                    }
                }
            }
            // 流式聚焦增强：运行中限高窗口右侧 3px 进度线（随组内滚动与内容增长平滑变化，不挤占外层滚动条）
            if (DshMode && groupClips.Count > 0)
            {
                int px = ColLeft() + ColWidth() - 2;
                for (int ci = 0; ci < groupClips.Count; ci++)
                {
                    var c = groupClips[ci];
                    if (!c.Live || c.ContentH <= c.H) continue;
                    int cy2 = c.Y + sy;
                    if (cy2 > ClientSize.Height + 4 || cy2 + c.H < -4) continue;
                    int maxScroll2 = Math.Max(0, c.ContentH - c.H);
                    int trackY = cy2 + 6, trackH = Math.Max(8, c.H - 12);
                    int barH = (int)((long)trackH * c.H / c.ContentH);
                    if (barH < 14) barH = 14;
                    if (barH > trackH) barH = trackH;
                    int barY = trackY + (maxScroll2 <= 0 ? 0 : (int)((long)(trackH - barH) * c.Scroll / maxScroll2));
                    using (var pb = new SolidBrush(Color.FromArgb(Theme.IsLight ? 90 : 120, Theme.Accent)))
                    using (var pp = Ui.RoundRect(new Rectangle(px, barY, 3, barH), 2))
                        g.FillPath(pb, pp);
                }
            }
            DrawScroll(g);
        }

        // ===== DSH 对齐：活动类别图标（Segoe MDL2 Assets）、鲸鱼尾、退出码解析 =====
        // TextRenderer.DrawText 走 GDI，会忽略 Graphics.SetClip；限高组内滚动时用 GDI 裁剪区兜住
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
        [DllImport("gdi32.dll")] private static extern IntPtr CreatePolygonRgn(Point[] lppt, int cPoints, int fnPolyFillMode);
        [DllImport("gdi32.dll")] private static extern int CombineRgn(IntPtr hrgnDest, IntPtr hrgnSrc1, IntPtr hrgnSrc2, int fnCombineMode);
        [DllImport("gdi32.dll")] private static extern int SelectClipRgn(IntPtr hdc, IntPtr hrgn);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr h);
        private Rectangle paintClip = Rectangle.Empty;
        private readonly Dictionary<string, int> stepIoScroll = new Dictionary<string, int>();

        private class ClippedDc : IDeviceContext
        {
            private readonly Graphics g;
            private readonly Rectangle rect;
            private readonly Point[] poly;
            private readonly Rectangle bound;
            private readonly bool usePoly;
            private IntPtr hdc;
            private IntPtr rgn;
            public ClippedDc(Graphics g, Rectangle clip) { this.g = g; rect = clip; bound = Rectangle.Empty; usePoly = false; }
            public ClippedDc(Graphics g, Point[] polygon, Rectangle boundRect) { this.g = g; poly = polygon; bound = boundRect; usePoly = true; }
            public IntPtr GetHdc()
            {
                if (hdc != IntPtr.Zero) return hdc;
                hdc = g.GetHdc();
                if (usePoly)
                {
                    IntPtr p1 = CreatePolygonRgn(poly, poly.Length, 2 /*ALTERNATE*/);
                    IntPtr r1 = CreateRectRgn(bound.Left, bound.Top, bound.Right, bound.Bottom);
                    rgn = CreateRectRgn(0, 0, 0, 0);
                    CombineRgn(rgn, p1, r1, 1 /*RGN_AND*/);
                    DeleteObject(p1);
                    DeleteObject(r1);
                }
                else rgn = CreateRectRgn(rect.Left, rect.Top, rect.Right, rect.Bottom);
                SelectClipRgn(hdc, rgn);
                return hdc;
            }
            public void ReleaseHdc() { ReleaseHdc(IntPtr.Zero); }
            public void ReleaseHdc(IntPtr ignored)
            {
                // 关键：先把 HDC 上的裁剪 Region 清空（NULL），再 ReleaseHdc 与 DeleteObject。
                // 否则被删除句柄的 Region 仍残留在 DC 上，会导致后续未包装裁剪的 GDI 文本全部被裁掉。
                if (hdc != IntPtr.Zero) { SelectClipRgn(hdc, IntPtr.Zero); g.ReleaseHdc(hdc); hdc = IntPtr.Zero; }
                if (rgn != IntPtr.Zero) { DeleteObject(rgn); rgn = IntPtr.Zero; }
            }
            public void Dispose() { ReleaseHdc(); }
        }

        // 折叠箭头（对齐 DSH：收起向下、展开向上）
        private static void DrawChevron(Graphics g, float cx, float cy, bool open, Color c, float width)
        {
            using (var pen = new Pen(c, width))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (open)
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 3.5f, cy + 2f), new PointF(cx, cy - 2f), new PointF(cx + 3.5f, cy + 2f) });
                else
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 3.5f, cy - 1.5f), new PointF(cx, cy + 2.5f), new PointF(cx + 3.5f, cy - 1.5f) });
            }
        }

        private void TDraw(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags fl)
        {
            if (paintClip.IsEmpty) { TextRenderer.DrawText(g, s, f, r, c, fl); return; }
            using (var dc = new ClippedDc(g, paintClip)) TextRenderer.DrawText(dc, s, f, r, c, fl);
        }

        private void TDrawP(Graphics g, string s, Font f, Point p, Color c, TextFormatFlags fl)
        {
            if (paintClip.IsEmpty) { TextRenderer.DrawText(g, s, f, p, c, fl); return; }
            using (var dc = new ClippedDc(g, paintClip)) TextRenderer.DrawText(dc, s, f, p, c, fl);
        }

        // 在指定窗口矩形内绘制单行文本（同时叠加组限高裁剪区），用于 IO 卡分段的独立视口滚动
        private void TDrawClipped(Graphics g, string s, Font f, Point p, Color c, Rectangle clipRect)
        {
            Rectangle vis = paintClip.IsEmpty ? clipRect : Rectangle.Intersect(clipRect, paintClip);
            if (vis.Width <= 0 || vis.Height <= 0) return;
            using (var dc = new ClippedDc(g, vis)) TextRenderer.DrawText(dc, s, f, p, c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private static Color ShimmerHi() { return Theme.IsLight ? Color.FromArgb(32, 38, 54) : Color.FromArgb(236, 242, 255); }

        // DSH TextShimmer：基础色全文 + 斜向高亮带内同坐标重绘（30fps，由 AnyLive 动画定时器驱动）
        private void TDrawShimmer(Graphics g, string s, Font f, Rectangle r, Color baseColor, Color hiColor, TextFormatFlags fl, bool active)
        {
            TDraw(g, s, f, r, baseColor, fl);
            if (!active || string.IsNullOrEmpty(s) || r.Width <= 4 || r.Height <= 2) return;
            long now = NowMs();
            double t = (now % 1700L) / 1700.0;
            float bw = Math.Min(80f, Math.Max(32f, r.Width * 0.28f));
            float cx = (float)(r.Left - 40 + t * (r.Width + 80));
            float skew = 8f;
            Point[] poly = new Point[]
            {
                new Point((int)(cx - bw * 0.5f + skew), r.Top - 4),
                new Point((int)(cx + bw * 0.5f + skew), r.Top - 4),
                new Point((int)(cx + bw * 0.5f - skew), r.Bottom + 4),
                new Point((int)(cx - bw * 0.5f - skew), r.Bottom + 4)
            };
            Rectangle vis = paintClip.IsEmpty ? r : Rectangle.Intersect(r, paintClip);
            if (vis.Width <= 0 || vis.Height <= 0) return;
            using (var dc = new ClippedDc(g, poly, vis)) TextRenderer.DrawText(dc, s, f, r, hiColor, fl);
        }

        private int GetStepIoScroll(string key)
        {
            int v;
            return stepIoScroll.TryGetValue(key, out v) ? v : 0;
        }

        private void DrawLinesClipped(Graphics g, string text, List<TextLine> lines, Font font, Color color, int x, int yOffset, Rectangle viewRect, int lineH, bool diffTint)
        {
            if (lines == null || string.IsNullOrEmpty(text)) return;
            if (lineH <= 0) lineH = thinkLineH;
            for (int i = 0; i < lines.Count; i++)
            {
                var ln = lines[i];
                int ly = viewRect.Y + yOffset + ln.Y;
                if (ln.DispLen <= 0) continue;
                if (ly + lineH < viewRect.Y || ly > viewRect.Bottom) continue;
                if (ln.Start < 0 || ln.Start + ln.DispLen > text.Length) continue;
                string s = text.Substring(ln.Start, ln.DispLen);
                Color c = color;
                if (diffTint)
                {
                    bool add = s.StartsWith("+") && !s.StartsWith("+++");
                    bool del = s.StartsWith("-") && !s.StartsWith("---");
                    if (add || del)
                    {
                        Color baseC = add ? Theme.Ok : Theme.Danger;
                        var rr = Rectangle.Intersect(new Rectangle(viewRect.X - 2, ly - 1, viewRect.Width + 4, lineH), viewRect);
                        if (paintClip.Width > 0) rr = Rectangle.Intersect(rr, paintClip);
                        if (rr.Width > 0 && rr.Height > 0)
                            using (var wb = new SolidBrush(Color.FromArgb(Theme.IsLight ? 24 : 36, baseC))) g.FillRectangle(wb, rr);
                        if (add) c = Theme.IsLight ? Color.FromArgb(22, 120, 72) : Color.FromArgb(130, 220, 160);
                        else c = Theme.Danger;
                    }
                }
                TDrawClipped(g, s, font, new Point(x + ln.X, ly), c, viewRect);
            }
        }

        // 展开的工具详情卡（DSH ToolRow 展开体）：命令为终端卡，其余为左右两栏 ioCard
        private void DrawStepDetailCard(Graphics g, Block b, StepRowLayout rl, int by, bool failed)
        {
            var dr = new Rectangle(b.X - 2, by + rl.DetailY, b.W + 4, rl.DetailH);
            using (var dp = Ui.RoundRect(dr, 8))
            using (var dbg = new SolidBrush(Theme.InputDeep)) g.FillPath(dbg, dp);
            using (var dp = Ui.RoundRect(dr, 8))
            using (var dpen = new Pen(Theme.ThinkBodyLine, 1f)) g.DrawPath(dpen, dp);

            int lineH = rl.LineH > 0 ? rl.LineH : thinkLineH;
            if (rl.TermCard)
            {
                // 终端卡：$ 提示符（Accent 色）+ 等宽命令 + 细分隔线 + 等宽输出，各自独立滚动
                int cmdSecH = rl.TermContentH > 0 ? rl.TermOutTop - 9 : rl.DetailH;
                var inView = new Rectangle(dr.X + 14, dr.Y + 8, dr.Width - 28, Math.Max(1, cmdSecH - 16));
                int cmdScroll = Math.Min(GetStepIoScroll(rl.Key + "|tcmd"), Math.Max(0, (rl.TermLines.Count * lineH) - inView.Height));
                TDrawClipped(g, "$", codeFont, new Point(inView.X, inView.Y - cmdScroll), Theme.Accent, inView);
                DrawLinesClipped(g, rl.TermCmd ?? "", rl.TermLines, codeFont, Theme.StepText, inView.X + rl.PromptW, -cmdScroll, inView, lineH, false);
                if (rl.TermContentH > 0)
                {
                    int divY = dr.Y + cmdSecH;
                    using (var lb = new SolidBrush(Theme.ThinkBodyLine)) g.FillRectangle(lb, dr.X, divY, dr.Width, 1);
                    var outView = new Rectangle(dr.X + 14, dr.Y + rl.TermOutTop, dr.Width - 28, rl.TermViewH);
                    int sc = Math.Min(GetStepIoScroll(rl.Key + "|tout"), Math.Max(0, rl.TermContentH - outView.Height));
                    DrawLinesClipped(g, rl.OutText ?? "", rl.OutLines, codeFont, failed ? Theme.Danger : Theme.TextSec, outView.X, -sc, outView, lineH, true);
                }
                return;
            }

            // 通用 IO 卡（DSH .ioCard 双栏结构 + Halcyon Accent 标签与等宽内容）
            int textX = dr.X + 16 + rl.LabelW + 14;
            if (rl.HasIn)
            {
                var view = new Rectangle(textX, dr.Y + rl.InViewTop, Math.Max(20, dr.Right - 16 - textX), rl.InViewH);
                TDraw(g, "输入", thinkLabelFont, new Rectangle(dr.X + 16, view.Y, rl.LabelW + 6, view.Height), Theme.Accent, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                int sc = Math.Min(GetStepIoScroll(rl.Key + "|in"), Math.Max(0, rl.InContentH - view.Height));
                DrawLinesClipped(g, rl.InText, rl.InLines, codeFont, Theme.TextSec, view.X, -sc, view, lineH, true);
            }
            if (rl.HasDivider)
            {
                using (var lb = new SolidBrush(Theme.ThinkBodyLine)) g.FillRectangle(lb, dr.X, dr.Y + rl.OutSecTop - 1, dr.Width, 1);
            }
            if (rl.HasOut)
            {
                var view = new Rectangle(textX, dr.Y + rl.OutViewTop, Math.Max(20, dr.Right - 16 - textX), rl.OutViewH);
                TDraw(g, "输出", thinkLabelFont, new Rectangle(dr.X + 16, view.Y, rl.LabelW + 6, view.Height), Theme.Accent, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                int sc = Math.Min(GetStepIoScroll(rl.Key + "|out"), Math.Max(0, rl.OutContentH - view.Height));
                DrawLinesClipped(g, rl.OutText, rl.OutLines, codeFont, failed ? Theme.Danger : Theme.TextSec, view.X, -sc, view, lineH, true);
            }
        }

        // Halcyon 风格矢量线性图标（GDI+ 圆头描边，16x16 画布，替代小尺寸发虚的字体图标）
        private void DrawActivityIcon(Graphics g, string kind, Rectangle box, Color col)
        {
            if (box.Width <= 2 || box.Height <= 2) return;
            var st = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(box.X, box.Y);
                g.ScaleTransform(box.Width / 16f, box.Height / 16f);
                using (var pen = new Pen(col, 1.3f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    switch (kind)
                    {
                        case "thinking":
                            g.DrawEllipse(pen, 3.8f, 2f, 8.4f, 8.4f);
                            g.DrawLine(pen, 6f, 10.2f, 6f, 12.3f);
                            g.DrawLine(pen, 10f, 10.2f, 10f, 12.3f);
                            g.DrawLine(pen, 5.6f, 13.4f, 10.4f, 13.4f);
                            break;
                        case "read":
                            g.DrawRectangle(pen, 3.5f, 2f, 9f, 12f);
                            g.DrawLine(pen, 6f, 5.5f, 10f, 5.5f);
                            g.DrawLine(pen, 6f, 8f, 10f, 8f);
                            g.DrawLine(pen, 6f, 10.5f, 8.5f, 10.5f);
                            break;
                        case "readImage":
                            g.DrawRectangle(pen, 2.5f, 3f, 11f, 10f);
                            g.DrawEllipse(pen, 4.6f, 5.2f, 1.8f, 1.8f);
                            g.DrawLines(pen, new PointF[] { new PointF(3.5f, 12f), new PointF(7f, 8.5f), new PointF(9.8f, 11.3f), new PointF(11.5f, 9.6f), new PointF(13f, 11f) });
                            break;
                        case "search":
                            g.DrawEllipse(pen, 2.5f, 2.5f, 8.5f, 8.5f);
                            g.DrawLine(pen, 9.6f, 9.6f, 13.5f, 13.5f);
                            break;
                        case "write":
                        case "edit":
                            g.DrawPolygon(pen, new PointF[] { new PointF(2.8f, 10.4f), new PointF(10.8f, 2.4f), new PointF(13.6f, 5.2f), new PointF(5.6f, 13.2f), new PointF(2.8f, 13.2f) });
                            g.DrawLine(pen, 9.2f, 4f, 11.8f, 6.6f);
                            break;
                        case "commands":
                            g.DrawRectangle(pen, 2f, 3f, 12f, 10f);
                            g.DrawLines(pen, new PointF[] { new PointF(4.5f, 6.3f), new PointF(6.7f, 8.5f), new PointF(4.5f, 10.7f) });
                            g.DrawLine(pen, 8f, 10.7f, 11.5f, 10.7f);
                            break;
                        case "code":
                            g.DrawLines(pen, new PointF[] { new PointF(5.5f, 4.5f), new PointF(2.5f, 8f), new PointF(5.5f, 11.5f) });
                            g.DrawLines(pen, new PointF[] { new PointF(10.5f, 4.5f), new PointF(13.5f, 8f), new PointF(10.5f, 11.5f) });
                            g.DrawLine(pen, 9f, 3.5f, 7f, 12.5f);
                            break;
                        case "webFetch":
                            g.TranslateTransform(8f, 8f);
                            g.RotateTransform(-45f);
                            g.DrawEllipse(pen, -5f, -2.8f, 7f, 5.6f);
                            g.DrawEllipse(pen, -2f, -2.8f, 7f, 5.6f);
                            break;
                        case "webSearch":
                            g.DrawEllipse(pen, 2.5f, 2.5f, 11f, 11f);
                            g.DrawEllipse(pen, 5.6f, 2.5f, 4.8f, 11f);
                            g.DrawLine(pen, 2.5f, 8f, 13.5f, 8f);
                            break;
                        case "subagents":
                            g.DrawEllipse(pen, 3.5f, 2.5f, 4.5f, 4.5f);
                            g.DrawArc(pen, 1.5f, 8f, 8.5f, 6f, 180f, 180f);
                            g.DrawEllipse(pen, 10f, 3.5f, 3.5f, 3.5f);
                            g.DrawLine(pen, 10.5f, 10f, 13.5f, 10f);
                            break;
                        case "plan":
                            for (int i = 0; i < 3; i++)
                            {
                                float yy = 4f + i * 4f;
                                g.DrawLines(pen, new PointF[] { new PointF(2.2f, yy), new PointF(3.3f, yy + 1.1f), new PointF(5.2f, yy - 1f) });
                                g.DrawLine(pen, 7f, yy, 13.5f, yy);
                            }
                            break;
                        case "questions":
                            g.DrawRectangle(pen, 2.5f, 2.5f, 11f, 9f);
                            g.DrawLines(pen, new PointF[] { new PointF(5f, 11.5f), new PointF(4.5f, 14f), new PointF(8f, 11.5f) });
                            using (var bb = new SolidBrush(col))
                            {
                                g.FillEllipse(bb, 5f, 6.2f, 1.6f, 1.6f);
                                g.FillEllipse(bb, 7.4f, 6.2f, 1.6f, 1.6f);
                                g.FillEllipse(bb, 9.8f, 6.2f, 1.6f, 1.6f);
                            }
                            break;
                        default:
                        {
                            float[] ys = { 4.5f, 8f, 11.5f };
                            float[] kx = { 5.5f, 10.5f, 7f };
                            for (int i = 0; i < 3; i++)
                            {
                                g.DrawLine(pen, 2.5f, ys[i], kx[i] - 2.2f, ys[i]);
                                g.DrawLine(pen, kx[i] + 2.2f, ys[i], 13.5f, ys[i]);
                                g.DrawEllipse(pen, kx[i] - 2f, ys[i] - 2f, 4f, 4f);
                            }
                            break;
                        }
                    }
                }
            }
            catch { }
            finally
            {
                g.Restore(st);
            }
        }

        // 运行中状态行的鲸鱼尾（DSH RunningWhaleTail 的 16x16 描边路径）
        private static string WhalePathD = "M8.844 13.742C8.967 12.328 8.45 10.4 8.45 9.65C8.45 8.94 8.88 8.43 9.6 8.43C11.285 8.43 12.106 8.281 12.685 8.104C13.71 7.791 14.585 6.768 15.055 5.945C15.137 5.803 14.99 5.641 14.829 5.671C13.829 5.86 12.828 5.376 11.827 4.978C10.659 4.514 9.491 4.707 8.935 4.876C8.805 4.915 8.658 4.819 8.636 4.686C8.468 3.643 7.405 2.615 5.498 2.238C4.54 2.048 3.748 1.574 3.347 1.202C3.252 1.113 3.088 1.125 3.03 1.242C2.628 2.059 2.168 3.82 5.248 6.115C5.82 6.494 6.31 6.785 6.574 7.637C6.72 8.104 6.157 9.168 6.061 9.368C5.157 11.27 5.089 12.19 4.926 13.742";
        private static System.Drawing.Drawing2D.GraphicsPath whalePathCache = null;

        private static System.Drawing.Drawing2D.GraphicsPath BuildWhalePath(Rectangle box)
        {
            // 解析 SVG 路径（仅 M/L/C/Z 绝对命令），缩放平移到目标方框
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            var tokens = Regex.Matches(WhalePathD, @"[MLCZ]|-?\d+(?:\.\d+)?");
            int i = 0;
            PointF cur = new PointF(0, 0), start = new PointF(0, 0);
            float sx = box.Width / 16f, syy = box.Height / 16f;
            Func<float, float> TX = delegate(float x) { return box.X + x * sx; };
            Func<float, float> TY = delegate(float y) { return box.Y + y * syy; };
            while (i < tokens.Count)
            {
                string cmd = tokens[i].Value;
                i++;
                if (cmd == "M" || cmd == "L")
                {
                    float x = float.Parse(tokens[i].Value, System.Globalization.CultureInfo.InvariantCulture), y = float.Parse(tokens[i + 1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    i += 2;
                    cur = new PointF(x, y);
                    if (cmd == "M") { start = cur; path.StartFigure(); }
                    else path.AddLine(TX(cur.X), TY(cur.Y), TX(cur.X), TY(cur.Y));
                }
                else if (cmd == "C")
                {
                    float x1 = float.Parse(tokens[i].Value, System.Globalization.CultureInfo.InvariantCulture), y1 = float.Parse(tokens[i + 1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    float x2 = float.Parse(tokens[i + 2].Value, System.Globalization.CultureInfo.InvariantCulture), y2 = float.Parse(tokens[i + 3].Value, System.Globalization.CultureInfo.InvariantCulture);
                    float x = float.Parse(tokens[i + 4].Value, System.Globalization.CultureInfo.InvariantCulture), y = float.Parse(tokens[i + 5].Value, System.Globalization.CultureInfo.InvariantCulture);
                    i += 6;
                    path.AddBezier(TX(cur.X), TY(cur.Y), TX(x1), TY(y1), TX(x2), TY(y2), TX(x), TY(y));
                    cur = new PointF(x, y);
                }
                else if (cmd == "Z")
                {
                    path.CloseFigure();
                    cur = start;
                }
            }
            return path;
        }

        private void DrawWhaleTail(Graphics g, Rectangle box, Color col)
        {
            try
            {
                if (whalePathCache == null) whalePathCache = BuildWhalePath(new Rectangle(0, 0, 16, 16));
                var st = g.Save();
                g.TranslateTransform(box.X, box.Y);
                float sc = box.Width / 16f;
                using (var m = new System.Drawing.Drawing2D.Matrix(sc, 0, 0, sc, 0, 0))
                {
                    var path = (System.Drawing.Drawing2D.GraphicsPath)whalePathCache.Clone();
                    path.Transform(m);
                    using (var pen = new Pen(col, 1f)) g.DrawPath(pen, path);
                    path.Dispose();
                }
                g.Restore(st);
            }
            catch { }
        }

        private static bool TryExitCode(string output, out int code)
        {
            code = 0;
            if (string.IsNullOrEmpty(output)) return false;
            var m = Regex.Match(output, @"(?:^|\n)\s*exit[:\s]+(-?\d+)");
            if (!m.Success) return false;
            return int.TryParse(m.Groups[1].Value, out code);
        }

        // 新出现的块记下出现时刻，之后按 FadeMs 淡入；整页换掉（首次载入、切会话）不做淡入
        private void TrackFade()
        {
            var cur = new HashSet<string>();
            var sigs = new string[blocks.Count];
            int fresh = 0;
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                string sig = !string.IsNullOrEmpty(b.SelId) ? ("S:" + b.SelId)
                           : (!string.IsNullOrEmpty(b.Key) ? ("K:" + b.Key) : ("I:" + i + ":" + (b.Text ?? "")));
                sigs[i] = sig;
                cur.Add(sig);
                if (!lastSigs.Contains(sig)) fresh++;
            }
            if (lastSigs.Count == 0 || (fresh > 0 && fresh * 2 > blocks.Count))
            {
                lastSigs = cur;
                fadeAt.Clear();
                for (int i = 0; i < blocks.Count; i++) blocks[i].FadeAt = -1;
                return;
            }
            long now = NowMs();
            for (int i = 0; i < blocks.Count; i++)
                if (!lastSigs.Contains(sigs[i])) fadeAt[sigs[i]] = now;
            var stale = new List<string>();
            foreach (var k in fadeAt.Keys) if (!cur.Contains(k)) stale.Add(k);
            foreach (var k in stale) fadeAt.Remove(k);
            for (int i = 0; i < blocks.Count; i++)
            {
                long at;
                if (fadeAt.TryGetValue(sigs[i], out at)) blocks[i].FadeAt = at;
            }
            lastSigs = cur;
            if (fadeAt.Count > 0 && fadeTimer != null && !fadeTimer.Enabled) fadeTimer.Start();
        }

        // 每 30ms 推进一次淡入；没有还在淡的块了返回 false 让定时器停下
        private bool StepFade()
        {
            long now = NowMs();
            bool any = false;
            var dead = new List<string>();
            foreach (var kv in fadeAt) if (now - kv.Value >= FadeMs) dead.Add(kv.Key);
            foreach (var k in dead) fadeAt.Remove(k);
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].FadeAt >= 0)
                {
                    if (now - blocks[i].FadeAt >= FadeMs) blocks[i].FadeAt = -1;
                    else any = true;
                }
            }
            Invalidate();
            return any;
        }

        private static string FmtTime(string ts)
        {
            if (string.IsNullOrEmpty(ts)) return "";
            DateTime d;
            if (DateTime.TryParse(ts, null, System.Globalization.DateTimeStyles.RoundtripKind, out d))
                return d.ToLocalTime().ToString("HH:mm");
            return "";
        }
    }

    public class NavBar : Control
    {
        private List<string> keys = new List<string>();
        private List<string> texts = new List<string>();
        private int selected = 0;
        private int hover = -1;
        // 选中背景滑动（参考 ui-moments 的 Leaf Tabs）：切换页面时选中胶囊从旧项滑到新项
        private int selPrev = -1;
        private float selAnimT = 1f;
        private long selTick = 0;
        private System.Windows.Forms.Timer selTimer;
        private readonly Font f = new Font("Microsoft YaHei UI", 9.5F);
        private readonly Font fb = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font capFont = new Font("Microsoft YaHei UI", 8F);
        public event Action<string> SelectedChanged;

        public NavBar()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.SideBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            selTimer = new System.Windows.Forms.Timer();
            selTimer.Interval = 15;
            selTimer.Tick += delegate
            {
                long now = Ui.NowMs();
                float dt = (now - selTick) / 1000f;
                selTick = now;
                if (dt <= 0f || dt > 0.08f) dt = 0.016f;
                selAnimT += dt / 0.28f;
                if (selAnimT >= 1f) { selAnimT = 1f; selPrev = -1; selTimer.Stop(); }
                Invalidate();
            };
        }

        private void BeginSelAnim(int oldIdx, int newIdx)
        {
            if (oldIdx == newIdx || oldIdx < 0 || newIdx < 0 || oldIdx >= keys.Count || newIdx >= keys.Count)
            {
                selAnimT = 1f;
                selPrev = -1;
                return;
            }
            selPrev = oldIdx;
            selAnimT = 0f;
            selTick = Ui.NowMs();
            if (selTimer != null) selTimer.Start();
        }

        public void SetItems(string[] k, string[] t)
        {
            keys.Clear(); texts.Clear();
            keys.AddRange(k); texts.AddRange(t);
            selPrev = -1;
            selAnimT = 1f;
            Invalidate();
        }

        public void Select(string key)
        {
            Select(key, true);
        }

        // animate=false：初始选中直接落位，不从第一项滑过来（避免启动瞬间选中框停错位置）
        public void Select(string key, bool animate)
        {
            int i = keys.IndexOf(key);
            if (i >= 0 && i != selected)
            {
                int old = selected;
                selected = i;
                if (animate)
                {
                    BeginSelAnim(old, i);
                }
                else
                {
                    selPrev = -1;
                    selAnimT = 1f;
                    if (selTimer != null) selTimer.Stop();
                }
                Invalidate();
            }
        }

        public int SelectedIndex { get { return selected; } }

        private bool IsPinned(int i) { return i == keys.Count - 1 && keys.Count > 1; }

        private Rectangle ItemRect(int i)
        {
            if (IsPinned(i))
                return new Rectangle(10, Height - 48, Width - 20, 36);
            return new Rectangle(10, 40 + i * 42, Width - 20, 36);
        }

        private int Hit(Point p)
        {
            for (int i = 0; i < keys.Count; i++) if (ItemRect(i).Contains(p)) return i;
            return -1;
        }

        private static GraphicsPath RoundRectF(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void DrawIcon(Graphics g, string key, Rectangle r, Color col)
        {
            float cx = r.X + 18f, cy = r.Y + r.Height / 2f;
            using (var pen = new Pen(col, 1.5f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (key == "bindings")
                {
                    float[] ys = { cy - 4.5f, cy, cy + 4.5f };
                    float[] ks = { cx + 2.5f, cx - 3.5f, cx + 4.5f };
                    for (int i = 0; i < 3; i++)
                    {
                        g.DrawLine(pen, cx - 7f, ys[i], ks[i] - 2.5f, ys[i]);
                        g.DrawLine(pen, ks[i] + 2.5f, ys[i], cx + 7f, ys[i]);
                        using (var b = new SolidBrush(col)) g.FillEllipse(b, ks[i] - 2.3f, ys[i] - 2.3f, 4.6f, 4.6f);
                    }
                }
                else if (key == "models")
                {
                    var top = new PointF[] { new PointF(cx, cy - 7f), new PointF(cx + 7.5f, cy - 3f), new PointF(cx, cy + 1f), new PointF(cx - 7.5f, cy - 3f) };
                    g.DrawPolygon(pen, top);
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 7.5f, cy + 2.2f), new PointF(cx, cy + 6.2f), new PointF(cx + 7.5f, cy + 2.2f) });
                }
                else if (key == "logs")
                {
                    // 运行日志：终端窗口 + 提示符
                    using (var p = RoundRectF(new RectangleF(cx - 7.6f, cy - 6.6f, 15.2f, 13.2f), 3.4f))
                        g.DrawPath(pen, p);
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 4.2f, cy - 2.4f), new PointF(cx - 1.6f, cy + 0.2f), new PointF(cx - 4.2f, cy + 2.8f) });
                    g.DrawLine(pen, cx + 0.4f, cy + 2.8f, cx + 4.4f, cy + 2.8f);
                }
                else if (key == "plugins")
                {
                    float sz = 5.6f, gp = 1.6f;
                    var rects = new RectangleF[] {
                        new RectangleF(cx - sz - gp / 2, cy - sz - gp / 2, sz, sz),
                        new RectangleF(cx + gp / 2, cy - sz - gp / 2, sz, sz),
                        new RectangleF(cx - sz - gp / 2, cy + gp / 2, sz, sz),
                        new RectangleF(cx + gp / 2, cy + gp / 2, sz, sz) };
                    for (int i = 0; i < 4; i++)
                    {
                        using (var p = RoundRectF(rects[i], 1.6f))
                        {
                            if (i == 0) { using (var b = new SolidBrush(col)) g.FillPath(b, p); }
                            else g.DrawPath(pen, p);
                        }
                    }
                }
                else if (key == "persona")
                {
                    using (var p = Ui.Sparkle(new RectangleF(cx - 7.5f, cy - 7.5f, 11.5f, 11.5f)))
                    using (var b = new SolidBrush(col)) g.FillPath(b, p);
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, cx + 3.2f, cy - 5.6f, 3.4f, 3.4f);
                }
                else if (key == "chat")
                {
                    var bubble = new RectangleF(cx - 7.5f, cy - 6.5f, 15f, 10.5f);
                    using (var p = RoundRectF(bubble, 3.6f)) g.DrawPath(pen, p);
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 3.2f, cy + 4f), new PointF(cx - 4.8f, cy + 6.8f), new PointF(cx + 0.4f, cy + 4f) });
                }
                else if (key == "settings")
                {
                    g.DrawEllipse(pen, cx - 3.2f, cy - 3.2f, 6.4f, 6.4f);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        float x1 = cx + (float)Math.Cos(a) * 5.6f, y1 = cy + (float)Math.Sin(a) * 5.6f;
                        float x2 = cx + (float)Math.Cos(a) * 7.4f, y2 = cy + (float)Math.Sin(a) * 7.4f;
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.SideBg)) g.FillRectangle(b, ClientRectangle);

            TextRenderer.DrawText(g, "控制台", capFont, new Point(22, 17), Theme.TextTer, TextFormatFlags.NoPadding);

            Rectangle selRect = ItemRect(selected);
            if (selAnimT < 1f && selPrev >= 0 && selPrev < keys.Count)
            {
                float k = Ui.EaseOutCubic(selAnimT);
                // 每次绘制按当前布局取起止位置，窗口尺寸/布局在动画期间变化也不会错位
                float fromY = ItemRect(selPrev).Y;
                float toY = ItemRect(selected).Y;
                float y = fromY + (toY - fromY) * k;
                var tr = ItemRect(selected);
                selRect = new Rectangle(tr.X, (int)Math.Round(y), tr.Width, tr.Height);
            }
            for (int i = 0; i < keys.Count; i++)
            {
                var r = ItemRect(i);
                bool sel = i == selected;
                bool hov = i == hover;
                if (sel)
                {
                    using (var p = Ui.RoundRect(selRect, 10))
                    using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, p);
                    using (var p = Ui.RoundRect(selRect, 10))
                    using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, p);
                    using (var p = Ui.RoundRect(new Rectangle(selRect.X - 8, selRect.Y + 9, 3, selRect.Height - 18), 1))
                    using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
                }
                else if (hov)
                {
                    using (var p = Ui.RoundRect(r, 10))
                    using (var b = new SolidBrush(Theme.SideHover)) g.FillPath(b, p);
                }
                Color fc = (sel || hov) ? Theme.TextPri : Theme.TextSec;
                Color ic = sel ? Theme.AccentInk : (hov ? Theme.TextSec : Theme.TextTer);
                DrawIcon(g, keys[i], r, ic);
                var tr = new Rectangle(r.X + 36, r.Y, r.Width - 44, r.Height);
                TextRenderer.DrawText(g, texts[i], sel ? fb : f, tr, fc,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }

            if (keys.Count > 1)
            {
                using (var pen = new Pen(Theme.Divider2, 1f))
                    g.DrawLine(pen, 20, Height - 72, Width - 20, Height - 72);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hover)
            {
                hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h >= 0 && h != selected)
            {
                int old = selected;
                selected = h;
                BeginSelAnim(old, h);
                Invalidate();
                if (SelectedChanged != null) SelectedChanged(keys[h]);
            }
            base.OnMouseClick(e);
        }
    }

    public class TabBar : Control
    {
        private List<string> tabs = new List<string>();
        private List<Rectangle> rects = new List<Rectangle>();
        private int selected = 0;
        private int hover = -1;
        private readonly Font f = new Font("Microsoft YaHei UI", 9F);
        private const int X0 = 20, Y0 = 10, TH = 28, TG = 8, PadH = 12;
        public event Action<int> SelectedChanged;

        public TabBar()
        {
            BackColor = Theme.WinBg;
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int SelectedIndex { get { return selected; } }

        public void SetTabs(List<string> list)
        {
            tabs = list ?? new List<string>();
            selected = 0;
            hover = -1;
            Measure();
            Invalidate();
        }

        public void Select(int i)
        {
            if (i < 0 || i >= tabs.Count) return;
            selected = i;
            Invalidate();
        }

        private void Measure()
        {
            rects.Clear();
            int x = X0, y = Y0;
            int maxX = Math.Max(200, ClientSize.Width - 16);
            foreach (string t in tabs)
            {
                int w = TextRenderer.MeasureText(t, f).Width + PadH * 2;
                if (x + w > maxX && x > X0) { x = X0; y += TH + TG; }
                rects.Add(new Rectangle(x, y, w, TH));
                x += w + TG;
            }
            int hh = y + TH + Y0;
            if (Height != hh) Height = hh;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Measure();
        }

        private int Hit(Point p)
        {
            for (int i = 0; i < rects.Count; i++) if (rects[i].Contains(p)) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.WinBg)) g.FillRectangle(b, ClientRectangle);
            for (int i = 0; i < rects.Count && i < tabs.Count; i++)
            {
                var r = rects[i];
                bool sel = i == selected;
                bool hov = i == hover;
                if (sel || hov)
                {
                    using (var p = Ui.RoundRect(r, 14))
                    using (var b = new SolidBrush(sel ? Theme.SideSel : Theme.SideHover))
                        g.FillPath(b, p);
                }
                Color fc = sel ? Theme.TextPri : (hov ? Theme.TextPri : Theme.TextSec);
                TextRenderer.DrawText(g, tabs[i], f, r, fc,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hover)
            {
                hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h >= 0 && h != selected)
            {
                selected = h;
                Invalidate();
                if (SelectedChanged != null) SelectedChanged(h);
            }
            base.OnMouseClick(e);
        }
    }

    public class DocRow
    {
        public int Kind;       // 0 标题 1 字段 2 段落 3 间隔 4 条目
        public string Label;
        public string Text;
        public string Note;

        public static DocRow H(string t) { var r = new DocRow(); r.Kind = 0; r.Text = t; return r; }
        public static DocRow P(string t) { var r = new DocRow(); r.Kind = 2; r.Text = t; return r; }
        public static DocRow Gap(int n) { var r = new DocRow(); r.Kind = 3; r.Text = n.ToString(); return r; }
    }

    public class DocView : ScrollPanel
    {
        private List<DocRow> rows = new List<DocRow>();
        private List<Rectangle> rowRects = new List<Rectangle>();
        private readonly Font hFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        private readonly Font kFont = new Font("Microsoft YaHei UI", 9.5F);
        private readonly Font vFont = new Font("Microsoft YaHei UI", 10F);
        private readonly Font nFont = new Font("Microsoft YaHei UI", 8.5F);
        private const int PadX = 28;
        private const int PadTop = 12;
        private const int LabelW = 150;
        private const int ScrollReserve = 18;
        private const TextFormatFlags TF = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

        public void SetRows(List<DocRow> list)
        {
            rows = list ?? new List<DocRow>();
            Recalc();
            Invalidate();
        }

        private void Recalc()
        {
            rowRects.Clear();
            int w = ClientSize.Width - PadX * 2 - ScrollReserve;
            if (w < 200) w = 200;
            int y = PadTop;
            foreach (var r in rows)
            {
                int h = 0;
                if (r.Kind == 0) h = 40;
                else if (r.Kind == 3)
                {
                    int n;
                    h = int.TryParse(r.Text, out n) ? n : 10;
                }
                else if (r.Kind == 1)
                {
                    var sz = TextRenderer.MeasureText(r.Text ?? "", vFont, new Size(w - LabelW, 100000), TF);
                    h = Math.Max(22, sz.Height) + 8;
                    if (!string.IsNullOrEmpty(r.Note))
                    {
                        var nz = TextRenderer.MeasureText(r.Note, nFont, new Size(w - LabelW, 100000), TF);
                        h += nz.Height + 2;
                    }
                    h += 6;
                }
                else if (r.Kind == 4)
                {
                    var sz = TextRenderer.MeasureText(r.Text ?? "", vFont, new Size(w, 100000), TF);
                    h = sz.Height + 4;
                    if (!string.IsNullOrEmpty(r.Note))
                    {
                        var nz = TextRenderer.MeasureText(r.Note, nFont, new Size(w, 100000), TF);
                        h += nz.Height + 2;
                    }
                    h += 12;
                }
                else
                {
                    var sz = TextRenderer.MeasureText(r.Text ?? "", kFont, new Size(w, 100000), TF);
                    h = sz.Height + 8;
                }
                rowRects.Add(new Rectangle(PadX, y, w, h));
                y += h;
            }
            SetContentHeight(y + 18);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Recalc();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(0, -scrollY);
            for (int i = 0; i < rows.Count && i < rowRects.Count; i++)
            {
                var r = rows[i];
                var rc = rowRects[i];
                if (r.Kind == 0)
                {
                    using (var p = Ui.RoundRect(new Rectangle(rc.X, rc.Y + 12, 4, 16), 2))
                    using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
                    TextRenderer.DrawText(g, r.Text, hFont, new Point(rc.X + 14, rc.Y + 10), Theme.TextPri, TextFormatFlags.NoPadding);
                }
                else if (r.Kind == 1)
                {
                    TextRenderer.DrawText(g, r.Label, kFont, new Rectangle(rc.X, rc.Y + 2, LabelW - 12, 20), Theme.TextSec,
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    var sz = TextRenderer.MeasureText(r.Text ?? "", vFont, new Size(rc.Width - LabelW, 100000), TF);
                    TextRenderer.DrawText(g, r.Text ?? "", vFont, new Rectangle(rc.X + LabelW, rc.Y + 1, rc.Width - LabelW, sz.Height), Theme.TextPri, TF);
                    if (!string.IsNullOrEmpty(r.Note))
                    {
                        int ny = rc.Y + 1 + sz.Height + 2;
                        TextRenderer.DrawText(g, r.Note, nFont, new Rectangle(rc.X + LabelW, ny, rc.Width - LabelW, nFont.Height + 2), Theme.TextTer, TF);
                    }
                }
                else if (r.Kind == 4)
                {
                    var sz = TextRenderer.MeasureText(r.Text ?? "", vFont, new Size(rc.Width, 100000), TF);
                    TextRenderer.DrawText(g, r.Text ?? "", vFont, new Rectangle(rc.X, rc.Y, rc.Width, sz.Height), Theme.TextPri, TF);
                    if (!string.IsNullOrEmpty(r.Note))
                    {
                        int ny = rc.Y + sz.Height + 2;
                        TextRenderer.DrawText(g, r.Note, nFont, new Rectangle(rc.X, ny, rc.Width, nFont.Height + 2), Theme.TextTer, TF);
                    }
                }
                else if (r.Kind == 2)
                {
                    TextRenderer.DrawText(g, r.Text ?? "", kFont, new Rectangle(rc.X, rc.Y, rc.Width, rc.Height), Theme.TextSec, TF);
                }
            }
            g.ResetTransform();
            DrawScroll(g);
        }
    }

    public class PluginsPage : Panel
    {
        private TabBar tabs;
        private DocView doc;
        private Panel webHost;
        private WebView2 web;
        private bool webReady = false;
        private string pendingUrl = null;
        private List<Dictionary<string, object>> pages = new List<Dictionary<string, object>>();
        private int current = 0;
        private bool loaded = false;

        public PluginsPage()
        {
            BackColor = Theme.WinBg;
            webHost = new Panel();
            webHost.Dock = DockStyle.Fill;
            webHost.Visible = false;
            webHost.BackColor = Theme.WinBg;
            doc = new DocView();
            doc.Dock = DockStyle.Fill;
            tabs = new TabBar();
            tabs.Dock = DockStyle.Top;
            tabs.SelectedChanged += delegate(int i) { Switch(i); };
            Controls.Add(webHost);
            Controls.Add(doc);
            Controls.Add(tabs);
        }

        public void Activate()
        {
            if (!loaded) { loaded = true; LoadState(); }
        }

        private void LoadState()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var st = Api.CoreObj("/api/status");
                    var all = J.ListOf(st, "pluginPages");
                    var list = new List<Dictionary<string, object>>();
                    var titles = new List<string>();
                    foreach (var pg in all)
                    {
                        string owner = J.S(pg, "owner");
                        if (owner == "whalelife-console" || owner == "webui") continue;
                        list.Add(pg);
                        titles.Add(J.S(pg, "title"));
                    }
                    if (titles.Count == 0) titles.Add("插件设置");
                    Ui.Invoke(this, delegate
                    {
                        pages = list;
                        tabs.SetTabs(titles);
                        tabs.Select(0);
                        Switch(0);
                    });
                }
                catch (Exception ex)
                {
                    Ui.Invoke(this, delegate
                    {
                        var rows = new List<DocRow>();
                        rows.Add(DocRow.P("读取插件列表失败：" + ex.Message));
                        doc.SetRows(rows);
                    });
                }
            });
        }

        private void Switch(int i)
        {
            current = i;
            if (pages.Count == 0 || i < 0 || i >= pages.Count)
            {
                doc.Visible = true;
                webHost.Visible = false;
                var rows = new List<DocRow>();
                rows.Add(DocRow.P("还没有可显示的插件设置页面。"));
                doc.SetRows(rows);
                return;
            }
            doc.Visible = false;
            webHost.Visible = true;
            NavigateCurrent();
        }

        private void EnsureWeb()
        {
            if (web != null) return;
            web = new WebView2();
            web.Dock = DockStyle.Fill;
            webHost.Controls.Add(web);
            web.CoreWebView2InitializationCompleted += delegate(object s, CoreWebView2InitializationCompletedEventArgs e)
            {
                if (!e.IsSuccess) return;
                webReady = true;
                ApplyCookie();
                if (pendingUrl != null) web.CoreWebView2.Navigate(pendingUrl);
            };
            try { web.EnsureCoreWebView2Async(null); } catch { }
        }

        private void ApplyCookie()
        {
            if (web == null || web.CoreWebView2 == null) return;
            string ck = Api.CookieHeader();
            if (ck == null || !ck.StartsWith("whale=")) return;
            string val = ck.Substring("whale=".Length);
            var cm = web.CoreWebView2.CookieManager;
            var c = cm.CreateCookie("whale", val, "127.0.0.1", "/");
            cm.AddOrUpdateCookie(c);
        }

        private void NavigateCurrent()
        {
            if (current < 0 || current >= pages.Count) return;
            EnsureWeb();
            string url = Api.Base + J.S(pages[current], "path");
            pendingUrl = url;
            if (webReady) { ApplyCookie(); web.CoreWebView2.Navigate(url); }
        }
    }

    // 设置悬浮窗：DSH 风格居中面板 + 左侧分类导航。对话模式是第一个子页面。
    public class SettingsPage : Panel, IWheelTarget
    {
        public string Mode = "bubble"; // bubble 聊天模式（默认） | dsh 工作模式
        public string TranscriptView = "standard"; // compact | standard | detailed | verbose
        public string CollapseTiming = "completion"; // completion | next-input
        public string FoldedReplies = "all"; // all | final
        public string BusyEnter = "queue"; // 繁忙时的发送行为：queue 排队发送 | steer 插话发送
        public bool SegEnabled = true;
        public int SegMaxLength = 500;
        public string SegRegex = DefaultSegRegex;
        public string SegCleanup = DefaultSegCleanup;
        public event Action<string> ModeChanged;
        public event Action PresentationChanged;
        public event Action SegChanged;
        public event Action FontSizeChanged;
        public event Action<string> MessageFontChanged;
        public event Action<bool> OverrideDshAiFontChanged;
        public event Action<string> BusyEnterChanged;
        public event Action Closed;
        // 关于页「前往插件商店」等跳转：由 MainForm 接收后关掉浮层并切到对应页面
        public event Action<string> NavigateRequested;

        // 通用：启动默认页面 / 开机自启 / 启动时带起 WhaleLife；个性化：对话字体 / 对话字号
        public float FontSize = 10f;
        public string MessageFont = "Microsoft YaHei UI";
        public string StartPage = "chat"; // bindings | models | plugins | persona | chat
        private bool autoStart = false;
        private float autoInkT = 0f, autoInkTarget = 0f, autoSplashT = -1f;
        private bool launchTrunk = true;
        private float launchInkT = 1f, launchInkTarget = 1f, launchSplashT = -1f;
        private bool endTrunkOnExit = false;
        private float endTrunkInkT = 0f, endTrunkInkTarget = 0f, endTrunkSplashT = -1f;
        private bool overrideDshAiFont = false;
        private float overrideDshInkT = 0f, overrideDshInkTarget = 0f, overrideDshSplashT = -1f;
        private int hoverFontStep = -1;   // 0 减小 1 增大
        private bool hoverFontSelect = false;
        private bool openFontMenu = false;
        private int hoverFontMenu = -1;
        private bool hoverStartSelect = false;
        private bool openStartPage = false;
        private int hoverStartMenu = -1;
        private bool hoverAutoStart = false;
        private bool hoverLaunchTrunk = false;
        private bool hoverEndTrunk = false;
        private bool hoverOverrideDsh = false;
        private string closeAction = "exit"; // exit | tray
        private int hoverCloseOpt = -1;      // 0 退出程序 1 最小化到托盘
        private int hoverBusyOpt = -1;       // 0 排队发送 1 插话发送
        private int generalScroll = 0;
        private readonly string[] startPageValues = { "bindings", "models", "plugins", "persona", "chat" };
        private readonly string[] startPageLabels = { "使用配置", "模型服务", "插件管理", "人格记忆", "对话" };
        private readonly string[] messageFontValues = {
            "Microsoft YaHei UI", "DengXian", "SimSun", "SimHei", "KaiTi", "FangSong", "Consolas", "Microsoft JhengHei UI"
        };
        private readonly string[] messageFontLabels = {
            "微软雅黑", "等线", "宋体", "黑体", "楷体", "仿宋", "Consolas", "微软正黑体"
        };
        private const float FontMin = 8.5f, FontMax = 16f, FontStep = 0.5f, FontDefault = 10f;
        private readonly Font stepFont = new Font("Microsoft YaHei UI", 9.5F);
        private readonly Font stepValueFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font aboutNameFont = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
        private readonly Font aboutSubFont = new Font("Microsoft YaHei UI", 9.5F);
        private readonly Font aboutSmallFont = new Font("Microsoft YaHei UI", 7F);
        private readonly Font aboutBtnFont = new Font("Microsoft YaHei UI", 8.5F);
        private Font previewFont = null;

        private const string SegRxPrefix = @".*?[";
        private const string SegRxSuffix = @"]+|.+$";
        private const string DefaultSegInner = @"—。？！~…\uFF5E\u301C";
        private const string DefaultSegCleanupInner = "—。？";
        private const string DefaultSegRegex = SegRxPrefix + DefaultSegInner + SegRxSuffix;
        private const string DefaultSegCleanup = "[" + DefaultSegCleanupInner + "]";
        private const int DefaultSegMaxLength = 500;
        private const int ChatRowH = 54;
        private readonly Font segBoxFont = new Font("Consolas", 9.5F);

        private TextBox segMaxBox, segRegexBox, segCleanupBox;
        private bool segSyncing = false;
        private string segStatus = "";
        private int segStatusKind = 0; // 0 普通/未保存, 1 成功, 2 错误
        private bool hoverSegToggle = false, hoverSegSave = false, hoverSegReset = false;
        // 关于 · 检查更新：只做检查 + 提示 + 跳转，不自动下载/安装，不写 settings.json
        private bool aboutCheckBusy = false;
        private string aboutCheckMsg = "";   // 状态行文字（发现新版本 / 已是最新 / 失败）
        private int aboutCheckKind = 0;      // 0 无 1 本次运行刚发现新版（按键行显示前往商店/查看说明） 2 已是最新 3 失败
        private string aboutCheckUrl = "";   // 本次发现新版的发行说明链接（只接受 http/https）
        private string aboutKnownLatest = ""; // 已知的新版本号（写进 ui-settings.json，重启后状态行仍显示「发现新版本」）
        private int aboutCheckSeq = 0;       // 切页/关窗后让在途结果作废
        private bool hoverAboutCheck = false, hoverAboutStore = false, hoverAboutNotes = false;
        private int aboutPress = 0;          // 0 无 1 检查更新 2 前往商店 3 查看说明
        private System.Windows.Forms.Timer aboutSpinTimer;
        // “启用分段”开关的墨滴动效（参考 ui-moments 的 Ink Switch）：segInkT 0=关 1=开
        private float segInkT = 1f;
        private float segInkTarget = 1f;
        private float segSplashT = -1f;
        private long segAnimTick = 0;
        private System.Windows.Forms.Timer segAnimTimer;
        // 校验失败时输入框左右抖动（参考 ui-moments 的 Code Shake）
        private int shakeRow = -1;
        private float shakeT = -1f;
        private long shakeTick = 0;

        private readonly string[] sectionIds = new string[] { "general", "personalize", "chat", "about" };
        private readonly string[] sectionLabels = new string[] { "通用", "个性化", "对话模式", "关于" };
        private readonly string[] appearanceValues = { "light", "dark", "default", "system" };
        private readonly string[] appearanceLabels = { "浅色", "深色", "灰色", "跟随系统" };
        private readonly string[] accentValues = { "blue", "cyan", "pink", "gpt", "claude", "gemini", "deepseek" };
        private readonly string[] accentLabels = { "蓝色", "青色", "粉色", "雾紫", "暖橙", "鸢紫", "藏蓝" };
        private string appearance = "light";
        private string accent = "blue";
        private int hoverAccent = -1;
        // 强调色轮盘：选中位固定在中间，点两侧选项/滚轮只滚动选项（accentWheelPos 为以项索引为单位的浮点位置）
        private const int AccentWheelNone = int.MinValue;
        private int accentWheelTarget = AccentWheelNone;
        private float accentWheelPos = 0f;
        private long accentWheelTick = 0;
        private System.Windows.Forms.Timer accentWheelTimer;
        private int active = 0;
        private int hoverNav = -1;
        private int hoverApp = -1;
        private int hoverRow = -1;
        private int hoverSetting = -1;
        private int openSetting = -1;
        private int hoverMenu = -1;
        private int kbdFocus = -1; // 键盘聚焦的下拉序号：-1 无；active==0 时 0=启动默认页面；active==2&&dsh 时 0..2=工作模式设置
        private bool hoverClose = false;
        private Image backdrop = null;

        private const int PanelMaxW = 800;
        private const int PanelMaxH = 800;
        private const int PanelGap = 24;
        private const int NavW = 188;
        private const int HeaderH = 54;
        private const int NavCellH = 40;
        private const int RowH = 78;
        private const int SettingRowH = 62;

        private readonly string[] settingTitles = { "工作步骤展示", "工作步骤收起时机", "收起后显示的回复" };
        private readonly string[] settingDescs = {
            "选择希望看到多少工具调用细节",
            "选择何时自动收起工作步骤",
            "工作步骤收起后，保留哪些助手回复"
        };
        private readonly string[][] settingValues = {
            new string[] { "compact", "standard", "detailed", "verbose" },
            new string[] { "completion", "next-input" },
            new string[] { "all", "final" }
        };
        private readonly string[][] settingLabels = {
            new string[] { "简洁", "标准", "详细", "完全展开" },
            new string[] { "回答结束后", "下次有新消息时" },
            new string[] { "全部回复", "仅最终回答" }
        };

        private readonly Font navTitleFont = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
        private readonly Font navFont = new Font("Microsoft YaHei UI", 10F);
        private readonly Font pageTitleFont = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold);
        private readonly Font rowTitleFont = new Font("Microsoft YaHei UI", 10F);
        private readonly Font rowDescFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font pillFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font segBtnFont = new Font("Microsoft YaHei UI", 8F);
        private readonly Font accentWheelFont0 = new Font("Microsoft YaHei UI", 10F);
        private readonly Font accentWheelFont1 = new Font("Microsoft YaHei UI", 9F);
        private readonly Font accentWheelFont2 = new Font("Microsoft YaHei UI", 8F);

        private static string SettingsPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui-settings.json");
        }

        private static Dictionary<string, object> ReadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath())) return new Dictionary<string, object>();
                var js = new JavaScriptSerializer();
                var d = js.DeserializeObject(File.ReadAllText(SettingsPath(), Encoding.UTF8)) as Dictionary<string, object>;
                return d ?? new Dictionary<string, object>();
            }
            catch { return new Dictionary<string, object>(); }
        }

        private static void WriteSettings(Dictionary<string, object> d)
        {
            try { File.WriteAllText(SettingsPath(), new JavaScriptSerializer().Serialize(d), Encoding.UTF8); }
            catch { }
        }

        public static string LoadMode()
        {
            string m = J.S(ReadSettings(), "messageStyle");
            return m == "dsh" ? "dsh" : "bubble";
        }

        public static void SaveMode(string m)
        {
            var d = ReadSettings();
            d["messageStyle"] = m;
            WriteSettings(d);
        }

        public static bool LoadSidebar()
        {
            return J.S(ReadSettings(), "sidebar") != "closed";
        }

        public static void SaveSidebar(bool open)
        {
            var d = ReadSettings();
            d["sidebar"] = open ? "open" : "closed";
            WriteSettings(d);
        }

        private static string NormalizeView(string v)
        {
            if (v == "compact" || v == "standard" || v == "detailed" || v == "verbose") return v;
            if (v == "normal" || v == "expanded") return "detailed";
            return "standard";
        }

        public static string LoadTranscriptView()
        {
            return NormalizeView(J.S(ReadSettings(), "transcriptView"));
        }

        public static void SaveTranscriptView(string v)
        {
            var d = ReadSettings();
            d["transcriptView"] = NormalizeView(v);
            WriteSettings(d);
        }

        public static string LoadCollapseTiming()
        {
            string v = J.S(ReadSettings(), "collapseTiming");
            return v == "next-input" ? "next-input" : "completion";
        }

        public static void SaveCollapseTiming(string v)
        {
            var d = ReadSettings();
            d["collapseTiming"] = v == "next-input" ? "next-input" : "completion";
            WriteSettings(d);
        }

        public static string LoadFoldedReplies()
        {
            string v = J.S(ReadSettings(), "foldedReplies");
            return v == "final" ? "final" : "all";
        }

        public static void SaveFoldedReplies(string v)
        {
            var d = ReadSettings();
            d["foldedReplies"] = v == "final" ? "final" : "all";
            WriteSettings(d);
        }

        // ===== 关于页：已知的新版本（重启后状态行仍显示「发现新版本」，按键行重置为「检查更新」）=====
        private static void SaveAboutKnown(string latest)
        {
            try
            {
                var d = ReadSettings();
                if (string.IsNullOrEmpty(latest)) d.Remove("aboutLatest");
                else d["aboutLatest"] = latest;
                WriteSettings(d);
            }
            catch { }
        }

        // ===== 通用：消息字号 / 启动默认页面 / 开机自启 =====
        private static float NormalizeFontSize(float v)
        {
            if (v < FontMin) v = FontMin;
            if (v > FontMax) v = FontMax;
            return (float)(Math.Round(v / FontStep) * FontStep);
        }

        public static float LoadFontSize()
        {
            try
            {
                var d = ReadSettings();
                if (!d.ContainsKey("fontSize") || d["fontSize"] == null) return FontDefault;
                double v = Convert.ToDouble(d["fontSize"], System.Globalization.CultureInfo.InvariantCulture);
                if (v <= 0) return FontDefault;
                return NormalizeFontSize((float)v);
            }
            catch { return FontDefault; }
        }

        public static void SaveFontSize(float v)
        {
            var d = ReadSettings();
            d["fontSize"] = NormalizeFontSize(v);
            WriteSettings(d);
        }

        private static bool IsValidMessageFont(string v)
        {
            if (string.IsNullOrEmpty(v)) return false;
            string[] vals = { "Microsoft YaHei UI", "DengXian", "SimSun", "SimHei", "KaiTi", "FangSong", "Consolas", "Microsoft JhengHei UI" };
            return Array.IndexOf(vals, v) >= 0;
        }

        public static string LoadMessageFont()
        {
            string v = J.S(ReadSettings(), "messageFont");
            return IsValidMessageFont(v) ? v : "Microsoft YaHei UI";
        }

        public static void SaveMessageFont(string v)
        {
            if (!IsValidMessageFont(v)) v = "Microsoft YaHei UI";
            var d = ReadSettings();
            d["messageFont"] = v;
            WriteSettings(d);
        }

        // 对话字体是否覆盖工作模式的 AI 消息：默认关闭，只有明确写成 true/1/on/yes 才开启
        public static bool LoadOverrideDshAiFont()
        {
            try
            {
                var d = ReadSettings();
                if (!d.ContainsKey("overrideDshAiFont") || d["overrideDshAiFont"] == null) return false;
                object o = d["overrideDshAiFont"];
                if (o is bool) return (bool)o;
                string s = Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
                if (s == "true" || s == "1" || s == "on" || s == "yes") return true;
                return false;
            }
            catch { return false; }
        }

        public static void SaveOverrideDshAiFont(bool on)
        {
            var d = ReadSettings();
            d["overrideDshAiFont"] = on;
            WriteSettings(d);
        }

        private static bool IsValidStartPage(string v)
        {
            return v == "bindings" || v == "models" || v == "plugins" || v == "persona" || v == "chat";
        }

        public static string LoadStartPage()
        {
            string v = J.S(ReadSettings(), "startPage");
            return IsValidStartPage(v) ? v : "chat";
        }

        public static void SaveStartPage(string page)
        {
            var d = ReadSettings();
            d["startPage"] = IsValidStartPage(page) ? page : "chat";
            WriteSettings(d);
        }

        // 启动时带起 WhaleLife：默认开启，只有明确写成 false/0/off 才关闭
        public static bool LoadLaunchTrunk()
        {
            try
            {
                var d = ReadSettings();
                if (!d.ContainsKey("launchTrunk") || d["launchTrunk"] == null) return true;
                object o = d["launchTrunk"];
                if (o is bool) return (bool)o;
                string s = Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
                if (s == "false" || s == "0" || s == "off" || s == "no") return false;
                return true;
            }
            catch { return true; }
        }

        public static void SaveLaunchTrunk(bool on)
        {
            var d = ReadSettings();
            d["launchTrunk"] = on;
            WriteSettings(d);
        }

        // 退出时结束 WhaleLife：默认关闭，只有明确写成 true/1/on 才开启
        public static bool LoadEndTrunkOnExit()
        {
            try
            {
                var d = ReadSettings();
                if (!d.ContainsKey("endTrunkOnExit") || d["endTrunkOnExit"] == null) return false;
                object o = d["endTrunkOnExit"];
                if (o is bool) return (bool)o;
                string s = Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
                return s == "true" || s == "1" || s == "on" || s == "yes";
            }
            catch { return false; }
        }

        public static void SaveEndTrunkOnExit(bool on)
        {
            var d = ReadSettings();
            d["endTrunkOnExit"] = on;
            WriteSettings(d);
        }

        // 关闭窗口时的行为：exit 退出程序（默认）/ tray 最小化到系统托盘
        public static string LoadCloseAction()
        {
            try
            {
                string v = J.S(ReadSettings(), "closeAction");
                return v == "tray" ? "tray" : "exit";
            }
            catch { return "exit"; }
        }

        public static void SaveCloseAction(string v)
        {
            var d = ReadSettings();
            d["closeAction"] = v == "tray" ? "tray" : "exit";
            WriteSettings(d);
        }

        // 繁忙时的发送行为：queue 排队发送（默认）/ steer 插话发送
        public static string LoadBusyEnter()
        {
            try
            {
                string v = J.S(ReadSettings(), "busyEnter");
                return v == "steer" ? "steer" : "queue";
            }
            catch { return "queue"; }
        }

        public static void SaveBusyEnter(string v)
        {
            var d = ReadSettings();
            d["busyEnter"] = v == "steer" ? "steer" : "queue";
            WriteSettings(d);
        }

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "Halcyon";

        public static bool GetAutoStart()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKeyPath))
                {
                    if (k == null) return false;
                    string v = k.GetValue(RunValueName) as string;
                    return !string.IsNullOrEmpty(v);
                }
            }
            catch { return false; }
        }

        public static bool SetAutoStart(bool on)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (k == null) return false;
                    if (on) k.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RunValueName, false);
                }
                return true;
            }
            catch { return false; }
        }

        private static string cachedAppVersion = null;
        public static string AppVersion()
        {
            if (cachedAppVersion != null) return cachedAppVersion;
            string v = "0.1.0";
            try
            {
                string path = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "plugin.yaml"));
                if (File.Exists(path))
                {
                    foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                    {
                        string t = line.Trim();
                        if (t.StartsWith("version:"))
                        {
                            string s = t.Substring(8).Trim().Trim('"', '\'');
                            if (s.Length > 0) { v = s; break; }
                        }
                    }
                }
            }
            catch { }
            cachedAppVersion = v;
            return v;
        }

        // ===== 聊天模式 · 消息分段（读写插件自己的 data/settings.json，与插件 /api/seg 同一份） =====
        private static string SegPath()
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "data", "settings.json"));
        }

        private void LoadSegFromDisk()
        {
            SegEnabled = true;
            SegMaxLength = DefaultSegMaxLength;
            SegRegex = DefaultSegRegex;
            SegCleanup = DefaultSegCleanup;
            try
            {
                if (!File.Exists(SegPath())) return;
                var js = new JavaScriptSerializer();
                var root = js.DeserializeObject(File.ReadAllText(SegPath(), Encoding.UTF8)) as Dictionary<string, object>;
                var seg = root != null && root.ContainsKey("seg") ? root["seg"] as Dictionary<string, object> : null;
                if (seg == null) return;
                if (seg.ContainsKey("enabled") && seg["enabled"] != null)
                {
                    try { SegEnabled = Convert.ToBoolean(seg["enabled"]); } catch { }
                }
                if (seg.ContainsKey("maxLength") && seg["maxLength"] != null)
                {
                    try { SegMaxLength = Math.Max(1, Math.Min(500, Convert.ToInt32(seg["maxLength"]))); } catch { }
                }
                string rx = seg.ContainsKey("regex") ? Convert.ToString(seg["regex"]) : "";
                if (!string.IsNullOrEmpty(rx) && rx.Trim().Length > 0) SegRegex = rx;
                if (seg.ContainsKey("cleanupRegex")) SegCleanup = Convert.ToString(seg["cleanupRegex"]) ?? "";
            }
            catch { }
        }

        // 分段规则只编辑核心字符：[] 与之外固定的部分由程序拼好写进文件，界面不显示
        private static string InnerOfSeg(string full)
        {
            string t = (full ?? "").Trim();
            if (t.StartsWith(SegRxPrefix) && t.EndsWith(SegRxSuffix) && t.Length >= SegRxPrefix.Length + SegRxSuffix.Length)
                return t.Substring(SegRxPrefix.Length, t.Length - SegRxPrefix.Length - SegRxSuffix.Length);
            return DefaultSegInner;
        }

        private static string InnerOfCleanup(string full)
        {
            string t = (full ?? "").Trim();
            if (t.Length >= 2 && t[0] == '[' && t[t.Length - 1] == ']') return t.Substring(1, t.Length - 2);
            return t;
        }

        private TextBox MakeSegBox(bool numeric)
        {
            var tb = new TextBox();
            tb.BorderStyle = BorderStyle.None;
            tb.BackColor = Theme.InputDeep;
            tb.ForeColor = Theme.TextPri;
            tb.Font = segBoxFont;
            tb.MaxLength = numeric ? 3 : 400;
            tb.TextAlign = numeric ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            tb.Visible = false;
            tb.TextChanged += delegate
            {
                if (segSyncing) return;
                if (segStatusKind != 2)
                {
                    segStatus = "有未保存的更改";
                    segStatusKind = 0;
                }
                Invalidate();
            };
            tb.GotFocus += delegate { Invalidate(); };
            tb.LostFocus += delegate { Invalidate(); };
            tb.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    ke.SuppressKeyPress = true;
                    SaveSeg();
                }
            };
            return tb;
        }

        private void SyncSegBoxes()
        {
            segSyncing = true;
            try
            {
                if (segMaxBox != null) segMaxBox.Text = SegMaxLength.ToString();
                if (segRegexBox != null) segRegexBox.Text = InnerOfSeg(SegRegex);
                if (segCleanupBox != null) segCleanupBox.Text = InnerOfCleanup(SegCleanup);
            }
            finally { segSyncing = false; }
        }

        private bool SegFail(string msg, int row)
        {
            segStatus = msg;
            segStatusKind = 2;
            StartShake(row);
            return false;
        }

        private void StartShake(int row)
        {
            shakeRow = row;
            shakeT = 0f;
            shakeTick = Ui.NowMs();
            segAnimTick = shakeTick;
            if (segAnimTimer != null) segAnimTimer.Start();
            Invalidate();
        }

        // 抖动位移：正弦衰减，约 0.42 秒
        private float ShakeOffset()
        {
            if (shakeT < 0f || shakeT >= 1f) return 0f;
            return (float)(Math.Sin(shakeT * Math.PI * 5.0) * 6.0 * (1.0 - shakeT));
        }

        private bool SaveSeg()
        {
            if (segMaxBox == null) return false;
            int ml;
            if (!int.TryParse(segMaxBox.Text.Trim(), out ml) || ml < 1 || ml > 500)
                return SegFail("分段长度需为 1–500 的整数", 1);
            // 方框里只填核心字符，[] 及外面固定的部分由程序拼接后写进文件
            string rxInner = (segRegexBox.Text ?? "").Trim();
            if (rxInner.Length == 0)
                return SegFail("分段字符不能为空", 2);
            if (rxInner.IndexOf(']') >= 0)
                return SegFail("分段字符里不能包含 ]", 2);
            string clInner = (segCleanupBox.Text ?? "").Trim();
            if (clInner.IndexOf(']') >= 0)
                return SegFail("清理字符里不能包含 ]", 3);
            string rx = SegRxPrefix + rxInner + SegRxSuffix;
            string cl = clInner.Length == 0 ? "" : "[" + clInner + "]";
            try { new Regex(rx, RegexOptions.Singleline | RegexOptions.Multiline); }
            catch { return SegFail("分段字符组合无效，请检查", 2); }
            if (cl.Length > 0)
            {
                try { new Regex(cl); }
                catch { return SegFail("清理字符组合无效，请检查", 3); }
            }
            try
            {
                var seg = new Dictionary<string, object>();
                seg["maxLength"] = ml;
                seg["regex"] = rx;
                seg["cleanupRegex"] = cl;
                seg["enabled"] = SegEnabled;
                string path = SegPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var js = new JavaScriptSerializer();
                // 合并写入：settings.json 里还有插件自己的设置（如 desktopStartup），只替换 seg，其余原样保留
                var root = new Dictionary<string, object>();
                try
                {
                    if (File.Exists(path))
                    {
                        var cur = js.DeserializeObject(File.ReadAllText(path, Encoding.UTF8)) as Dictionary<string, object>;
                        if (cur != null) foreach (var kv in cur) root[kv.Key] = kv.Value;
                    }
                }
                catch { root.Clear(); }
                root["seg"] = seg;
                File.WriteAllText(path, js.Serialize(root), new UTF8Encoding(false));
                SegMaxLength = ml;
                SegRegex = rx;
                SegCleanup = cl;
                segSyncing = true;
                segMaxBox.Text = ml.ToString();
                segRegexBox.Text = rxInner;
                segCleanupBox.Text = clInner;
                segSyncing = false;
                segStatus = "已保存，立即生效";
                segStatusKind = 1;
                LayoutSegControls();
                if (SegChanged != null) SegChanged();
                Invalidate();
                return true;
            }
            catch (Exception ex)
            {
                segStatus = "保存失败：" + ex.Message;
                segStatusKind = 2;
                Invalidate();
                return false;
            }
        }

        private void ResetSeg()
        {
            SegEnabled = true;
            SegMaxLength = DefaultSegMaxLength;
            SegRegex = DefaultSegRegex;
            SegCleanup = DefaultSegCleanup;
            SyncSegBoxes();
            SaveSeg();
            segInkT = segInkTarget = 1f;
            segSplashT = -1f;
            if (segAnimTimer != null) segAnimTimer.Stop();
            Invalidate();
        }

        private Rectangle ChatSettingsRect()
        {
            var r0 = RowRect(0);
            int rows = SegEnabled ? 4 : 2;
            return new Rectangle(r0.X + 14, r0.Bottom + 6, r0.Width - 14, rows * ChatRowH);
        }

        private Rectangle ChatRowRect(int i)
        {
            var w = ChatSettingsRect();
            int pos = i;
            // 关闭分段时，只折叠“分段长度 / 分段字符”，“清理字符”仍保留并上移一行
            if (!SegEnabled && i == 3) pos = 1;
            return new Rectangle(w.X, w.Y + pos * ChatRowH, w.Width, ChatRowH);
        }

        private Rectangle SegToggleRect()
        {
            var r = ChatRowRect(0);
            return new Rectangle(r.Right - 46, r.Y + (ChatRowH - 24) / 2, 42, 24);
        }

        private Rectangle SegInputRect(int i)
        {
            var r = ChatRowRect(i);
            int w = i == 1 ? 96 : 330;
            return new Rectangle(r.Right - w, r.Y + (ChatRowH - 32) / 2, w, 32);
        }

        private Rectangle SegInnerRect(Rectangle r, int i)
        {
            return new Rectangle(r.X + 10, r.Y + 7, r.Width - 20, 18);
        }

        private Rectangle SegActionsRect()
        {
            var w = ChatSettingsRect();
            return new Rectangle(w.X, w.Bottom + 8, w.Width, 28);
        }

        private Rectangle SegSaveRect()
        {
            var a = SegActionsRect();
            return new Rectangle(a.X, a.Y, 78, 28);
        }

        private Rectangle SegResetRect()
        {
            var a = SegActionsRect();
            return new Rectangle(a.X + 90, a.Y, 62, 28);
        }

        private void LayoutSegControls()
        {
            bool show = Visible && Mode == "bubble" && active == 2 && segMaxBox != null;
            if (segMaxBox != null) segMaxBox.Visible = show && SegEnabled;
            if (segRegexBox != null) segRegexBox.Visible = show && SegEnabled;
            if (segCleanupBox != null) segCleanupBox.Visible = show;
            if (!show) return;
            int off = (int)Math.Round(ShakeOffset());
            var r1 = SegInnerRect(SegInputRect(1), 1);
            var r2 = SegInnerRect(SegInputRect(2), 2);
            var r3 = SegInnerRect(SegInputRect(3), 3);
            if (shakeRow == 1) r1.X += off;
            else if (shakeRow == 2) r2.X += off;
            else if (shakeRow == 3) r3.X += off;
            segMaxBox.Bounds = r1;
            segRegexBox.Bounds = r2;
            segCleanupBox.Bounds = r3;
        }

        private void DrawSegToggle(Graphics g, Rectangle r, bool on, bool hov)
        {
            DrawInkSwitch(g, r, segInkT, segInkTarget, segSplashT, hov);
        }

        private void DrawInkSwitch(Graphics g, Rectangle r, float tIn, float target, float splashT, bool hov)
        {
            float w = r.Width, h = r.Height;
            float t = Ui.Clamp01(tIn);
            float cy = r.Y + h / 2f;
            float d = h - 6f;
            float x0 = r.X + 3f;
            float x1 = r.Right - 3f - d;

            // 轨道底色
            Color trackOff = hov ? Theme.ToggleOffHover : Theme.ToggleOff;
            using (var path = Ui.RoundRect(r, r.Height / 2))
            using (var b = new SolidBrush(trackOff)) g.FillPath(b, path);

            // 滑块位置（带一点回弹）
            float kx = x0 + (x1 - x0) * Ui.EaseOutBack(t, 1.2f);
            float kcx = kx + d / 2f;

            // 墨滴填充：开启时从关位圆心扩散铺满轨道，关闭时向开位圆心收缩
            float fillCx = (target >= 0.5f) ? (x0 + d / 2f) : (x1 + d / 2f);
            float fillR = w * 1.02f * Ui.EaseOutCubic(t);
            if (fillR > 0.5f)
            {
                var clipState = g.Save();
                try
                {
                    using (var path = Ui.RoundRect(r, r.Height / 2)) g.SetClip(path, CombineMode.Intersect);
                    Color acc = (hov && t >= 0.999f) ? Theme.AccentHover : Theme.Accent;
                    using (var b = new SolidBrush(acc)) g.FillEllipse(b, fillCx - fillR, cy - fillR, fillR * 2f, fillR * 2f);
                }
                finally { g.Restore(clipState); }
            }

            // 悬停光晕（比 AccentSoft 更淡，避免看起来像描边）
            if (hov)
            {
                int ha = Math.Max(18, (int)Math.Round(Theme.AccentSoft.A * 0.42f));
                using (var b = new SolidBrush(Color.FromArgb(ha, Theme.Accent)))
                    g.FillEllipse(b, kcx - d / 2f - 3f, cy - d / 2f - 3f, d + 6f, d + 6f);
            }

            // 滑块：位移途中按 1.3×0.84 → 0.94×1.06 → 1×1 挤压回弹
            float scx = 1f, scy = 1f;
            if (t < 0.32f) { float k = t / 0.32f; scx = 1f + 0.30f * k; scy = 1f - 0.16f * k; }
            else if (t < 0.68f) { float k = (t - 0.32f) / 0.36f; scx = 1.30f - 0.36f * k; scy = 0.84f + 0.22f * k; }
            else { float k = (t - 0.68f) / 0.32f; scx = 0.94f + 0.06f * k; scy = 1.06f - 0.06f * k; }
            float kw = d * scx, kh = d * scy;
            Color knobCol = Ui.Mix(Theme.ToggleKnobOff, Theme.OnAccent, t);
            using (var p = Ui.RoundRectF(new RectangleF(kcx - kw / 2f, cy - kh / 2f, kw, kh), kh / 2f))
            using (var b = new SolidBrush(knobCol)) g.FillPath(b, p);

            // 关闭状态下滑块里的墨点，开启时先缩掉
            float dotA = 1f - Ui.Clamp01(t / 0.42f);
            if (dotA > 0.02f)
            {
                float dr = (d / 6f) * dotA;
                using (var b = new SolidBrush(Theme.Accent))
                    g.FillEllipse(b, kcx - dr, cy - dr, dr * 2f, dr * 2f);
            }

            // 开启瞬间从关位向上溅出的三滴墨点（画在最上层，会越过开关上沿落到背景上）
            if (splashT >= 0f && splashT < 1f)
            {
                float sx = x0 + d / 2f;
                float[] ang = { -115f, -75f, -35f };
                for (int i = 0; i < 3; i++)
                {
                    float p = (splashT * 0.56f - (0.03f + i * 0.03f)) / 0.5f;
                    if (p <= 0f || p >= 1f) continue;
                    float e = p < 0.55f ? p / 0.55f : 1f + (p - 0.55f) / 0.45f * 0.22f;
                    float a = ang[i] * (float)Math.PI / 180f;
                    float dist = 26f + i * 2f;
                    float bx = (float)Math.Cos(a) * dist * e;
                    float by = (float)Math.Sin(a) * dist * 0.95f * e;
                    float sc = p < 0.55f ? 1f - 0.15f * (p / 0.55f) : 0.85f * (1f - (p - 0.55f) / 0.45f);
                    float al = p < 0.55f ? 1f : 1f - (p - 0.55f) / 0.45f;
                    float rr = 2.4f * sc;
                    if (rr <= 0.05f) continue;
                    using (var b = new SolidBrush(Color.FromArgb((int)Math.Round(al * 255f), Theme.Accent)))
                        g.FillEllipse(b, sx + bx - rr, cy + by - rr, rr * 2f, rr * 2f);
                }
            }
        }

        private void DrawChatSettings(Graphics g)
        {
            if (Mode != "bubble") return;
            var w = ChatSettingsRect();
            var row0 = RowRect(0);
            using (var pen = new Pen(Theme.IndentLine, 1f))
                g.DrawLine(pen, row0.X + 4, row0.Bottom + 1, row0.X + 4, w.Bottom - 4);
            string[] titles = { "启用分段", "分段长度", "分段字符", "清理字符" };
            string[] descs = {
                "关闭后，一条回复显示为一个气泡",
                "超过这个字数的回复不再拆分（1–500）",
                "填在这里的字符会作为断句点",
                "切段后从每段里删掉的字符（可留空）"
            };
            int[] segRows = SegEnabled ? new int[] { 0, 1, 2, 3 } : new int[] { 0, 3 };
            for (int k = 0; k < segRows.Length; k++)
            {
                int i = segRows[k];
                var r = ChatRowRect(i);
                if (i == 0)
                {
                    var tg = SegToggleRect();
                    int tw = Math.Max(80, tg.Left - r.X - 12);
                    TextRenderer.DrawText(g, titles[i], rowTitleFont,
                        new Rectangle(r.X, r.Y + 8, tw, 22), Theme.TextPri,
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, descs[i], rowDescFont,
                        new Rectangle(r.X, r.Y + 29, tw, 18), hoverSegToggle ? Theme.TextSec : Theme.TextTer,
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    DrawSegToggle(g, tg, SegEnabled, hoverSegToggle);
                }
                else
                {
                    var ir = SegInputRect(i);
                    int tw = Math.Max(80, ir.Left - r.X - 12);
                    bool focused = (i == 1 && segMaxBox != null && segMaxBox.Focused) ||
                                   (i == 2 && segRegexBox != null && segRegexBox.Focused) ||
                                   (i == 3 && segCleanupBox != null && segCleanupBox.Focused);
                    if (shakeRow == i)
                    {
                        int off = (int)Math.Round(ShakeOffset());
                        ir.X += off;
                    }
                    TextRenderer.DrawText(g, titles[i], rowTitleFont,
                        new Rectangle(r.X, r.Y + 8, tw, 22), Theme.TextPri,
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, descs[i], rowDescFont,
                        new Rectangle(r.X, r.Y + 29, tw, 18), focused ? Theme.TextSec : Theme.TextTer,
                        TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    using (var path = Ui.RoundRect(ir, 8))
                    using (var b = new SolidBrush(Theme.InputDeep)) g.FillPath(b, path);
                    using (var path = Ui.RoundRect(ir, 8))
                    using (var pen = new Pen(shakeRow == i ? Theme.Danger : (focused ? Theme.AccentInk : Theme.PillBorder), shakeRow == i ? 1.3f : 1f)) g.DrawPath(pen, path);
                }
                if (k < segRows.Length - 1)
                {
                    using (var pen = new Pen(Theme.Divider, 1f))
                        g.DrawLine(pen, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);
                }
            }
            var row1 = RowRect(1);
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, row1.X, row1.Y - 8, row1.Right, row1.Y - 8);
            var save = SegSaveRect();
            var reset = SegResetRect();
            using (var path = Ui.RoundRect(save, 8))
            using (var b = new SolidBrush(hoverSegSave ? Theme.PillHover : Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(save, 8))
            using (var pen = new Pen(hoverSegSave ? Theme.PillHoverBorder : Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            TextRenderer.DrawText(g, "保存设置", segBtnFont, save, Theme.AccentInk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "恢复默认", segBtnFont, reset, hoverSegReset ? Theme.TextPri : Theme.TextSec,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (!string.IsNullOrEmpty(segStatus))
            {
                Color sc = segStatusKind == 1 ? Theme.Ok : (segStatusKind == 2 ? Theme.Danger : Theme.TextTer);
                TextRenderer.DrawText(g, segStatus, rowDescFont,
                    new Rectangle(reset.Right + 12, save.Y, Math.Max(40, w.Right - reset.Right - 12), save.Height), sc,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }

        public SettingsPage()
        {
            BackColor = Theme.WinBg;
            DoubleBuffered = true;
            ResizeRedraw = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            TabStop = true;
            Mode = LoadMode();
            appearance = Theme.Preference;
            accent = Theme.AccentPreference;
            TranscriptView = LoadTranscriptView();
            CollapseTiming = LoadCollapseTiming();
            FoldedReplies = LoadFoldedReplies();
            FontSize = LoadFontSize();
            MessageFont = LoadMessageFont();
            StartPage = LoadStartPage();
            autoStart = GetAutoStart();
            autoInkT = autoInkTarget = autoStart ? 1f : 0f;
            launchTrunk = LoadLaunchTrunk();
            launchInkT = launchInkTarget = launchTrunk ? 1f : 0f;
            endTrunkOnExit = LoadEndTrunkOnExit();
            endTrunkInkT = endTrunkInkTarget = endTrunkOnExit ? 1f : 0f;
            overrideDshAiFont = LoadOverrideDshAiFont();
            overrideDshInkT = overrideDshInkTarget = overrideDshAiFont ? 1f : 0f;
            overrideDshSplashT = -1f;
            closeAction = LoadCloseAction();
            BusyEnter = LoadBusyEnter();
            hoverBusyOpt = -1;
            generalScroll = 0;
            hoverCloseOpt = -1;
            segMaxBox = MakeSegBox(true);
            segRegexBox = MakeSegBox(false);
            segCleanupBox = MakeSegBox(false);
            Controls.Add(segMaxBox);
            Controls.Add(segRegexBox);
            Controls.Add(segCleanupBox);
            LoadSegFromDisk();
            SyncSegBoxes();
            segInkT = segInkTarget = SegEnabled ? 1f : 0f;
            segAnimTimer = new System.Windows.Forms.Timer();
            segAnimTimer.Interval = 15;
            segAnimTimer.Tick += delegate { StepSegAnim(); };
            accentWheelTimer = new System.Windows.Forms.Timer();
            accentWheelTimer.Interval = 15;
            accentWheelTimer.Tick += delegate { StepAccentWheel(); };
            SyncAccentWheel();
            LoadAboutKnown();
            // 检查中时转小圈：只在请求进行时跑，结果回来或切页/关窗即停
            aboutSpinTimer = new System.Windows.Forms.Timer();
            aboutSpinTimer.Interval = 16;
            aboutSpinTimer.Tick += delegate
            {
                if (!aboutCheckBusy) { aboutSpinTimer.Stop(); return; }
                Invalidate();
            };
        }

        private void StepSegAnim()
        {
            long now = Ui.NowMs();
            float dt = (now - segAnimTick) / 1000f;
            segAnimTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            bool busy = false;
            if (segInkT != segInkTarget)
            {
                float step = dt / 0.52f;
                if (segInkT < segInkTarget) segInkT = Math.Min(segInkTarget, segInkT + step);
                else segInkT = Math.Max(segInkTarget, segInkT - step);
                busy = true;
            }
            if (segSplashT >= 0f)
            {
                segSplashT += dt / 0.56f;
                if (segSplashT >= 1f) segSplashT = -1f;
                else busy = true;
            }
            if (autoInkT != autoInkTarget)
            {
                float step = dt / 0.52f;
                if (autoInkT < autoInkTarget) autoInkT = Math.Min(autoInkTarget, autoInkT + step);
                else autoInkT = Math.Max(autoInkTarget, autoInkT - step);
                busy = true;
            }
            if (autoSplashT >= 0f)
            {
                autoSplashT += dt / 0.56f;
                if (autoSplashT >= 1f) autoSplashT = -1f;
                else busy = true;
            }
            if (launchInkT != launchInkTarget)
            {
                float step = dt / 0.52f;
                if (launchInkT < launchInkTarget) launchInkT = Math.Min(launchInkTarget, launchInkT + step);
                else launchInkT = Math.Max(launchInkTarget, launchInkT - step);
                busy = true;
            }
            if (launchSplashT >= 0f)
            {
                launchSplashT += dt / 0.56f;
                if (launchSplashT >= 1f) launchSplashT = -1f;
                else busy = true;
            }
            if (endTrunkInkT != endTrunkInkTarget)
            {
                float step = dt / 0.52f;
                if (endTrunkInkT < endTrunkInkTarget) endTrunkInkT = Math.Min(endTrunkInkTarget, endTrunkInkT + step);
                else endTrunkInkT = Math.Max(endTrunkInkTarget, endTrunkInkT - step);
                busy = true;
            }
            if (endTrunkSplashT >= 0f)
            {
                endTrunkSplashT += dt / 0.56f;
                if (endTrunkSplashT >= 1f) endTrunkSplashT = -1f;
                else busy = true;
            }
            if (overrideDshInkT != overrideDshInkTarget)
            {
                float step = dt / 0.52f;
                if (overrideDshInkT < overrideDshInkTarget) overrideDshInkT = Math.Min(overrideDshInkTarget, overrideDshInkT + step);
                else overrideDshInkT = Math.Max(overrideDshInkTarget, overrideDshInkT - step);
                busy = true;
            }
            if (overrideDshSplashT >= 0f)
            {
                overrideDshSplashT += dt / 0.56f;
                if (overrideDshSplashT >= 1f) overrideDshSplashT = -1f;
                else busy = true;
            }
            if (shakeT >= 0f)
            {
                shakeT += dt / 0.42f;
                if (shakeT >= 1f) { shakeT = -1f; shakeRow = -1; }
                LayoutSegControls();
                busy = true;
            }
            Invalidate();
            if (!busy) segAnimTimer.Stop();
        }

        private void StartSegAnim()
        {
            segAnimTick = Ui.NowMs();
            if (segAnimTimer != null) segAnimTimer.Start();
        }

        private void SyncAccentWheel()
        {
            accentWheelTarget = AccentWheelIndex(accent);
            accentWheelPos = accentWheelTarget;
            if (accentWheelTimer != null) accentWheelTimer.Stop();
        }

        // 把轮盘滚到指定位置并选中居中项：选中槽固定在中间不动，滚动的是选项本身
        // 位置可越界，居中项按项数取模回绕（选项首尾相接成环）
        private void ScrollAccentWheelTo(int target)
        {
            accentWheelTarget = target;
            accentWheelTick = Ui.NowMs();
            if (Math.Abs(accentWheelPos - target) > 0.001f && accentWheelTimer != null) accentWheelTimer.Start();
            else accentWheelPos = target;
            hoverAccent = -1;
            SetAccent(accentValues[AccentWheelWrap(target)]);
            Invalidate();
        }

        private void StepAccentWheel(int dir)
        {
            int cur = accentWheelTarget == AccentWheelNone ? AccentWheelIndex(accent) : accentWheelTarget;
            ScrollAccentWheelTo(cur + dir);
        }

        private void StepAccentWheel()
        {
            if (accentWheelTarget == AccentWheelNone) { if (accentWheelTimer != null) accentWheelTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - accentWheelTick) / 1000f;
            accentWheelTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            float diff = accentWheelTarget - accentWheelPos;
            float adiff = Math.Abs(diff);
            if (adiff <= 0.001f)
            {
                SettleAccentWheel();
                return;
            }
            float step = adiff * (1f - (float)Math.Exp(-dt * 16f));
            float minStep = dt * 2.2f;
            if (step < minStep) step = minStep;
            if (step >= adiff) accentWheelPos = accentWheelTarget;
            else accentWheelPos += Math.Sign(diff) * step;
            if (Math.Abs(accentWheelTarget - accentWheelPos) <= 0.001f) SettleAccentWheel();
            else Invalidate();
        }

        // 停下时把位置折回 0..n-1，画面不变，位置数值不会越滚越大
        private void SettleAccentWheel()
        {
            int n = accentValues.Length;
            int shift = (int)Math.Floor(accentWheelTarget / (double)n) * n;
            accentWheelTarget -= shift;
            accentWheelPos = accentWheelTarget;
            if (accentWheelTimer != null) accentWheelTimer.Stop();
            Invalidate();
        }

        public void Open(Image image)
        {
            if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            backdrop = image;
            // 同一次运行中保留上次关闭时所在的分页与滚动位置；程序重启后 SettingsPage 重新构造，active/generalScroll 恢复为 0
            hoverNav = -1;
            hoverApp = -1;
            hoverRow = -1;
            hoverSetting = -1;
            openSetting = -1;
            hoverMenu = -1;
            hoverClose = false;
            hoverSegToggle = false;
            hoverSegSave = false;
            hoverSegReset = false;
            hoverFontStep = -1;
            hoverFontSelect = false;
            openFontMenu = false;
            hoverFontMenu = -1;
            hoverStartSelect = false;
            openStartPage = false;
            hoverStartMenu = -1;
            hoverAutoStart = false;
            hoverLaunchTrunk = false;
            hoverEndTrunk = false;
            hoverOverrideDsh = false;
            hoverCloseOpt = -1;
            hoverBusyOpt = -1;
            hoverAccent = -1;
            kbdFocus = -1;
            appearance = Theme.Preference;
            accent = Theme.AccentPreference;
            FontSize = LoadFontSize();
            MessageFont = LoadMessageFont();
            StartPage = LoadStartPage();
            autoStart = GetAutoStart();
            autoInkT = autoInkTarget = autoStart ? 1f : 0f;
            autoSplashT = -1f;
            launchTrunk = LoadLaunchTrunk();
            launchInkT = launchInkTarget = launchTrunk ? 1f : 0f;
            launchSplashT = -1f;
            endTrunkOnExit = LoadEndTrunkOnExit();
            endTrunkInkT = endTrunkInkTarget = endTrunkOnExit ? 1f : 0f;
            endTrunkSplashT = -1f;
            overrideDshAiFont = LoadOverrideDshAiFont();
            overrideDshInkT = overrideDshInkTarget = overrideDshAiFont ? 1f : 0f;
            overrideDshSplashT = -1f;
            closeAction = LoadCloseAction();
            BusyEnter = LoadBusyEnter();
            LoadSegFromDisk();
            SyncSegBoxes();
            segInkT = segInkTarget = SegEnabled ? 1f : 0f;
            segSplashT = -1f;
            shakeT = -1f;
            shakeRow = -1;
            if (segAnimTimer != null) segAnimTimer.Stop();
            SyncAccentWheel();
            segStatus = "";
            segStatusKind = 0;
            ResetAboutCheck();
            Visible = true;
            LayoutSegControls();
            BringToFront();
            Focus();
            Invalidate();
        }

        public void CloseOverlay()
        {
            if (!Visible) return;
            Visible = false;
            LayoutSegControls();
            ResetAboutCheck();
            if (accentWheelTimer != null) accentWheelTimer.Stop();
            if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            if (Closed != null) Closed();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (accentWheelTimer != null) { accentWheelTimer.Stop(); accentWheelTimer.Dispose(); accentWheelTimer = null; }
                if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            }
            base.Dispose(disposing);
        }

        private Rectangle PanelRect()
        {
            int availW = Math.Max(200, ClientSize.Width - PanelGap * 2);
            int availH = Math.Max(200, ClientSize.Height - PanelGap * 2);
            int w = Math.Min(PanelMaxW, availW);
            int h = Math.Min(PanelMaxH, availH);
            return new Rectangle((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        }

        private Rectangle NavRect(int i)
        {
            var p = PanelRect();
            return new Rectangle(p.X + 12, p.Y + HeaderH + 10 + i * (NavCellH + 4), NavW - 24, NavCellH);
        }

        private Rectangle CloseRect()
        {
            var p = PanelRect();
            return new Rectangle(p.Right - 14 - 28, p.Y + 14, 28, 28);
        }

        private Rectangle ContentRect()
        {
            var p = PanelRect();
            return new Rectangle(p.X + NavW, p.Y + HeaderH, p.Width - NavW, p.Height - HeaderH);
        }

        private Rectangle RowRect(int i)
        {
            var c = ContentRect();
            int y = c.Y + 38;
            if (i > 0)
            {
                y += RowH;
                // 聊天模式下，分段设置直接挂在“聊天模式”下面，“工作模式”整行顺延到设置块之后
                if (Mode == "bubble") y += 6 + (SegEnabled ? 4 : 2) * ChatRowH + 8 + 28 + 16;
            }
            return new Rectangle(c.X + 24, y, c.Width - 48, RowH);
        }

        private Rectangle SelectRect(int i)
        {
            var r = RowRect(i);
            return new Rectangle(r.Right - 82, r.Y + (r.Height - 32) / 2, 78, 32);
        }

        private Rectangle WorkSettingsRect()
        {
            var c = ContentRect();
            var r = RowRect(1);
            return new Rectangle(c.X + 24, r.Bottom + 6, c.Width - 48, 3 * SettingRowH);
        }

        private Rectangle SettingRowRect(int i)
        {
            var w = WorkSettingsRect();
            return new Rectangle(w.X + 14, w.Y + i * SettingRowH, w.Width - 14, SettingRowH);
        }

        private string SettingCurrent(int i)
        {
            if (i == 0) return TranscriptView;
            if (i == 1) return CollapseTiming;
            return FoldedReplies;
        }

        private string SettingLabel(int i, string value)
        {
            var vals = settingValues[i];
            var labs = settingLabels[i];
            for (int j = 0; j < vals.Length; j++) if (vals[j] == value) return labs[j];
            return labs[0];
        }

        private Rectangle SettingSelectRect(int i)
        {
            var r = SettingRowRect(i);
            string label = SettingLabel(i, SettingCurrent(i));
            int sw = Math.Max(108, Math.Min(168, TextRenderer.MeasureText(label, pillFont).Width + 44));
            return new Rectangle(r.Right - sw, r.Y + (SettingRowH - 34) / 2, sw, 34);
        }

        private Rectangle SettingMenuRect(int i)
        {
            var sr = SettingSelectRect(i);
            var vals = settingValues[i];
            var labs = settingLabels[i];
            int w = Math.Max(sr.Width, 120);
            for (int j = 0; j < labs.Length; j++)
                w = Math.Max(w, TextRenderer.MeasureText(labs[j], rowTitleFont).Width + 44);
            int h = vals.Length * 34 + 8;
            int x = sr.Right - w;
            int y = sr.Bottom + 4;
            var p = PanelRect();
            if (y + h > p.Bottom - 12) y = sr.Y - h - 4;
            return new Rectangle(x, y, w, h);
        }

        private Rectangle SettingMenuOptionRect(int i, int j)
        {
            var m = SettingMenuRect(i);
            return new Rectangle(m.X + 4, m.Y + 4 + j * 34, m.Width - 8, 32);
        }

        private void FirePresentationChanged()
        {
            if (PresentationChanged != null) PresentationChanged();
        }

        private void SetSettingValue(int i, string value)
        {
            if (i == 0)
            {
                if (value == TranscriptView) return;
                TranscriptView = value;
                SaveTranscriptView(value);
            }
            else if (i == 1)
            {
                if (value == CollapseTiming) return;
                CollapseTiming = value;
                SaveCollapseTiming(value);
            }
            else
            {
                if (value == FoldedReplies) return;
                FoldedReplies = value;
                SaveFoldedReplies(value);
            }
            FirePresentationChanged();
        }

        private void DrawShadow(Graphics g, Rectangle p)
        {
            int max = Theme.IsLight ? 5 : 10;
            int dy = Theme.IsLight ? 2 : 4;
            for (int i = max; i >= 1; i--)
            {
                var r = new Rectangle(p.X - i, p.Y - i + dy, p.Width + i * 2, p.Height + i * 2);
                using (var path = Ui.RoundRect(r, 18 + i))
                using (var b = new SolidBrush(Theme.Shadow)) g.FillPath(b, path);
            }
        }

        private void DrawChatIcon(Graphics g, Rectangle cell, bool sel, string key)
        {
            Color c = sel ? Theme.TextPri : Theme.TextSec;
            // 四个导航图标统一 16×16 框、同一中心，并与文字垂直居中对齐
            int ix = cell.X + 12, iy = cell.Y + (cell.Height - 16) / 2;
            using (var pen = new Pen(c, 1.35f))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (key == "general")
                {
                    // 通用：三条滑杆
                    for (int i = 0; i < 3; i++)
                    {
                        int ly = iy + 3 + i * 5;
                        g.DrawLine(pen, ix, ly, ix + 16, ly);
                        int kx = ix + (i == 0 ? 11 : (i == 1 ? 5 : 13));
                        using (var b = new SolidBrush(sel ? Theme.NavSelBg : Theme.SideBg)) g.FillEllipse(b, kx - 3, ly - 3, 6, 6);
                        g.DrawEllipse(pen, kx - 3, ly - 3, 6, 6);
                    }
                }
                else if (key == "personalize")
                {
                    // 个性化：描边四角星 + 中心小点
                    using (var p = Ui.Sparkle(new RectangleF(ix, iy, 16, 16)))
                        g.DrawPath(pen, p);
                    using (var b = new SolidBrush(c)) g.FillEllipse(b, ix + 6.7f, iy + 6.7f, 2.6f, 2.6f);
                }
                else if (key == "chat")
                {
                    // 对话模式：气泡
                    using (var path = Ui.RoundRect(new Rectangle(ix, iy, 16, 12), 4)) g.DrawPath(pen, path);
                    g.DrawLine(pen, ix + 4, iy + 12, ix + 4, iy + 16);
                    g.DrawLine(pen, ix + 4, iy + 16, ix + 9, iy + 12);
                    g.DrawLine(pen, ix + 5, iy + 6, ix + 11, iy + 6);
                }
                else
                {
                    // 关于：圆圈里的 i
                    int cx2 = ix + 8, cy2 = iy + 8;
                    g.DrawEllipse(pen, ix, iy, 16, 16);
                    using (var b = new SolidBrush(c)) g.FillEllipse(b, cx2 - 1.3f, cy2 - 4.8f, 2.6f, 2.6f);
                    g.DrawLine(pen, cx2, cy2 - 1f, cx2, cy2 + 4.6f);
                }
            }
        }

        private Rectangle AppearanceCardRect(int i)
        {
            var c = ContentRect();
            int total = c.Width - 48;
            int gap = 10;
            int w = (total - gap * 3) / 4;
            int x = c.X + 24 + i * (w + gap);
            return new Rectangle(x, PersonalizeBaseY() + 90, w, 88);
        }

        private int PersonalizeBaseY()
        {
            return ContentRect().Y;
        }

        private void DrawAppearanceIcon(Graphics g, Rectangle icon, int i, Color col, Color cardFill)
        {
            int cx = icon.X + icon.Width / 2, cy = icon.Y + icon.Height / 2;
            using (var pen = new Pen(col, 1.5f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (i == 0)
                {
                    // 浅色：太阳
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - 4, cy - 4, 8, 8);
                    for (int k = 0; k < 8; k++)
                    {
                        double a = k * Math.PI / 4.0;
                        float x1 = cx + (float)Math.Cos(a) * 6.5f, y1 = cy + (float)Math.Sin(a) * 6.5f;
                        float x2 = cx + (float)Math.Cos(a) * 9f, y2 = cy + (float)Math.Sin(a) * 9f;
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                }
                else if (i == 1)
                {
                    // 深色：月亮
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - 8, cy - 8, 16, 16);
                    using (var b = new SolidBrush(cardFill)) g.FillEllipse(b, cx - 2, cy - 10, 14, 14);
                }
                else if (i == 2)
                {
                    // 灰色（默认）：Halcyon 四角星
                    using (var p = Ui.Sparkle(new RectangleF(cx - 8, cy - 8, 16, 16)))
                    using (var b = new SolidBrush(col)) g.FillPath(b, p);
                }
                else
                {
                    // 跟随系统：显示器
                    using (var p = Ui.RoundRect(new Rectangle(cx - 9, cy - 8, 18, 12), 3)) g.DrawPath(pen, p);
                    g.DrawLine(pen, cx, cy + 4, cx, cy + 8);
                    g.DrawLine(pen, cx - 5, cy + 8, cx + 5, cy + 8);
                }
            }
        }

        // 通用页可滚动：所有行按 generalScroll 上移，命中测试复用同一批 Rect 方法
        private int GeneralBaseY()
        {
            return ContentRect().Y - generalScroll;
        }

        private Rectangle GeneralClipRect()
        {
            var c = ContentRect();
            return new Rectangle(c.X, c.Y + 28, c.Width, Math.Max(0, c.Height - 28));
        }

        private int GeneralMaxScroll()
        {
            var c = ContentRect();
            int bottom = BusyEnterRowRect().Bottom + generalScroll + 16;
            int visibleBottom = c.Bottom - 6;
            return Math.Max(0, bottom - visibleBottom);
        }

        private void DrawGeneralScrollbar(Graphics g)
        {
            int max = GeneralMaxScroll();
            if (max <= 0) return;
            var c = ContentRect();
            int top = c.Y + 34, bottom = c.Bottom - 10;
            int trackH = Math.Max(10, bottom - top);
            int total = trackH + max;
            int thumbH = Math.Max(36, (int)(trackH * (double)trackH / total));
            int y = top + (int)((trackH - thumbH) * (generalScroll / (double)max));
            using (var p = Ui.RoundRect(new Rectangle(c.Right - 11, y, 5, thumbH), 2))
            using (var b = new SolidBrush(Theme.PillHover)) g.FillPath(b, p);
        }

        private void DrawGeneral(Graphics g)
        {
            DrawGeneralExtras(g);
        }

        private void DrawPersonalize(Graphics g)
        {
            var c = ContentRect();
            TextRenderer.DrawText(g, "外观", rowTitleFont, new Point(c.X + 24, PersonalizeBaseY() + 34), Theme.TextPri,
                TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "选择界面的颜色方案，改完立刻生效，下次启动也会记住。", rowDescFont,
                new Rectangle(c.X + 24, PersonalizeBaseY() + 60, c.Width - 48, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            for (int i = 0; i < appearanceValues.Length; i++)
            {
                var r = AppearanceCardRect(i);
                bool sel = appearance == appearanceValues[i];
                bool hov = hoverApp == i;
                Color fill = sel ? Theme.SideSel : (hov ? Theme.PillBg : Theme.PanelBg);
                using (var path = Ui.RoundRect(r, 12))
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var path = Ui.RoundRect(r, 12))
                using (var pen = new Pen(sel ? Theme.SideSelLine : (hov ? Theme.PillHoverBorder : Theme.PillBorder), sel ? 1.3f : 1f))
                    g.DrawPath(pen, path);
                Color ic = sel ? Theme.AccentInk : (hov ? Theme.TextPri : Theme.TextSec);
                DrawAppearanceIcon(g, new Rectangle(r.X, r.Y + 16, r.Width, 24), i, ic, fill);
                TextRenderer.DrawText(g, appearanceLabels[i], rowTitleFont,
                    new Rectangle(r.X, r.Y + 48, r.Width, 24), sel ? Theme.TextPri : (hov ? Theme.TextPri : Theme.TextSec),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            var last = AppearanceCardRect(appearanceValues.Length - 1);
            string hint = appearance == "system"
                ? ("当前跟随系统：" + (Theme.SystemPrefersLight() ? "浅色" : "深色"))
                : "跟随系统：Windows 使用浅色时显示浅色，否则显示深色";
            TextRenderer.DrawText(g, hint, rowDescFont,
                new Rectangle(c.X + 24, last.Bottom + 14, c.Width - 48, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawAccentPicker(g);
            DrawFontSection(g);
            if (openFontMenu) DrawFontFamilyMenu(g);
        }

        private Rectangle AccentRowRect()
        {
            var c = ContentRect();
            var last = AppearanceCardRect(appearanceValues.Length - 1);
            return new Rectangle(c.X + 24, last.Bottom + 46, c.Width - 48, 128);
        }

        // 强调色轮盘：选中位固定在中间（一个 92×46 的槽），选项首尾相接成环，以 accentWheelPos 为中心向两侧排开、越远越小越淡
        private const float AccentWheelStep = 92f;
        private const int AccentWheelSlotW = 92;
        private const int AccentWheelSlotH = 46;

        private int AccentWheelIndex(string id)
        {
            for (int i = 0; i < accentValues.Length; i++) if (accentValues[i] == id) return i;
            return 0;
        }

        private int AccentWheelWrap(int pos)
        {
            int n = accentValues.Length;
            int m = pos % n;
            return m < 0 ? m + n : m;
        }

        // 第 i 项相对轮盘位置 pos 的环形偏移，落在 [-n/2, n/2) 内
        private float AccentWheelOffset(int i, float pos)
        {
            int n = accentValues.Length;
            float half = n / 2f;
            float d = (i - pos) % n;
            if (d >= half) d -= n;
            if (d < -half) d += n;
            return d;
        }

        // 内容区够宽时两侧各露 2 个（共 5 个），窄时各露 1 个（共 3 个）
        private int AccentWheelRadius()
        {
            var r = AccentRowRect();
            return r.Width >= 420 ? 2 : 1;
        }

        private int AccentWheelCenterY()
        {
            return AccentRowRect().Y + 52 + 38;
        }

        private Rectangle AccentWheelSlotRect()
        {
            var r = AccentRowRect();
            int cy = AccentWheelCenterY();
            return new Rectangle(r.X + r.Width / 2 - AccentWheelSlotW / 2, cy - AccentWheelSlotH / 2, AccentWheelSlotW, AccentWheelSlotH);
        }

        private static float AccentWheelScale(float ad)
        {
            return Math.Max(0.3f, 1f - 0.20f * ad);
        }

        private float AccentWheelAlpha(float ad)
        {
            int radius = AccentWheelRadius();
            if (ad <= radius) return 1f;
            if (ad >= radius + 1f) return 0f;
            return radius + 1f - ad;
        }

        // 第 i 项在当前轮盘位置下的矩形；超出可见范围返回 Empty
        private Rectangle AccentWheelItemRect(int i)
        {
            var r = AccentRowRect();
            float d = AccentWheelOffset(i, accentWheelPos);
            float ad = Math.Abs(d);
            if (ad >= AccentWheelRadius() + 1f) return Rectangle.Empty;
            float scale = AccentWheelScale(ad);
            int w = (int)Math.Round(AccentWheelSlotW * scale);
            int h = (int)Math.Round(AccentWheelSlotH * scale);
            float cx = r.X + r.Width / 2f + d * AccentWheelStep;
            int cy = AccentWheelCenterY();
            return new Rectangle((int)Math.Round(cx - w / 2f), cy - h / 2, w, h);
        }

        private static Color AccentFade(Color c, float k)
        {
            int al = (int)Math.Round(c.A * Math.Max(0f, Math.Min(1f, k)));
            return Color.FromArgb(al, c.R, c.G, c.B);
        }

        private void DrawAccentPicker(Graphics g)
        {
            var r = AccentRowRect();
            TextRenderer.DrawText(g, "强调色", rowTitleFont, new Rectangle(r.X, r.Y + 6, r.Width, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "只改变选中态、按钮、链接等强调色，不影响明暗", rowDescFont,
                new Rectangle(r.X, r.Y + 29, r.Width, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            // 中间固定一个选中槽做底托；选中项的胶囊跟着选项滑进槽里，槽本身不动
            var slot = AccentWheelSlotRect();
            using (var path = Ui.RoundRect(slot, 14))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(slot, 14))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);

            int radius = AccentWheelRadius();
            var order = new List<int>();
            for (int i = 0; i < accentValues.Length; i++)
                if (Math.Abs(AccentWheelOffset(i, accentWheelPos)) < radius + 1f) order.Add(i);
            order.Sort(delegate(int a, int b)
            {
                return Math.Abs(AccentWheelOffset(b, accentWheelPos)).CompareTo(Math.Abs(AccentWheelOffset(a, accentWheelPos)));
            });

            var oldHint = g.TextRenderingHint;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            try
            {
                foreach (int i in order)
                {
                    float ad = Math.Abs(AccentWheelOffset(i, accentWheelPos));
                    float alpha = AccentWheelAlpha(ad);
                    if (alpha <= 0.02f) continue;
                    var cr = AccentWheelItemRect(i);
                    if (cr.IsEmpty) continue;
                    bool sel = accent == accentValues[i];
                    bool hov = hoverAccent == i;
                    float scale = AccentWheelScale(ad);
                    if (sel || (hov && ad >= 0.5f))
                    {
                        int rad = Math.Max(6, (int)Math.Round(14 * scale));
                        Color pfill = sel ? Theme.SideSel : Theme.PillHover;
                        Color pbd = sel ? Theme.AccentLine : Theme.PillHoverBorder;
                        using (var path = Ui.RoundRect(cr, rad))
                        using (var b = new SolidBrush(AccentFade(pfill, alpha))) g.FillPath(b, path);
                        using (var path = Ui.RoundRect(cr, rad))
                        using (var pen = new Pen(AccentFade(pbd, alpha), sel ? 1.4f : 1f)) g.DrawPath(pen, path);
                    }
                    Color sw = Theme.AccentSwatch(accentValues[i]);
                    int dsz = Math.Max(9, (int)Math.Round(14 * scale));
                    int gap = Math.Max(4, (int)Math.Round(7 * scale));
                    Font lf = ad < 0.5f ? accentWheelFont0 : (ad < 1.5f ? accentWheelFont1 : accentWheelFont2);
                    string label = accentLabels[i];
                    SizeF ts = g.MeasureString(label, lf);
                    float total = dsz + gap + ts.Width;
                    float x0 = cr.X + (cr.Width - total) / 2f;
                    int dotX = (int)Math.Round(x0);
                    int dotY = cr.Y + (cr.Height - dsz) / 2;
                    using (var b = new SolidBrush(AccentFade(sw, alpha))) g.FillEllipse(b, dotX, dotY, dsz, dsz);
                    if (sel)
                    {
                        using (var pen = new Pen(AccentFade(Theme.AccentInk, alpha), 1.4f))
                            g.DrawEllipse(pen, dotX - 3f, dotY - 3f, dsz + 6f, dsz + 6f);
                    }
                    Color lc = sel ? Theme.TextPri : (hov ? Theme.TextPri : Theme.TextSec);
                    using (var b = new SolidBrush(AccentFade(lc, alpha)))
                    using (var sf = new StringFormat(StringFormatFlags.NoWrap))
                    {
                        sf.Alignment = StringAlignment.Near;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(label, lf, b, new RectangleF(x0 + dsz + gap, cr.Y, ts.Width + 2f, cr.Height), sf);
                    }
                }
            }
            finally { g.TextRenderingHint = oldHint; }
        }

        private Rectangle FontFamilyRowRect()
        {
            var c = ContentRect();
            var ar = AccentRowRect();
            return new Rectangle(c.X + 24, ar.Bottom + 14, c.Width - 48, 62);
        }

        private Rectangle FontFamilySelectRect()
        {
            var r = FontFamilyRowRect();
            return new Rectangle(r.Right - 176, r.Y + (r.Height - 34) / 2, 176, 34);
        }

        private Rectangle FontFamilyMenuRect()
        {
            var s = FontFamilySelectRect();
            int w = Math.Max(s.Width, 176);
            int h = messageFontValues.Length * 34 + 8;
            int x = s.Right - w;
            int y = s.Bottom + 4;
            var p = PanelRect();
            if (y + h > p.Bottom - 12) y = s.Y - h - 4;
            return new Rectangle(x, y, w, h);
        }

        private Rectangle FontFamilyMenuOptionRect(int j)
        {
            var m = FontFamilyMenuRect();
            return new Rectangle(m.X + 4, m.Y + 4 + j * 34, m.Width - 8, 32);
        }

        private string MessageFontLabel()
        {
            for (int i = 0; i < messageFontValues.Length; i++)
                if (messageFontValues[i] == MessageFont) return messageFontLabels[i];
            return messageFontLabels[0];
        }

        private Rectangle FontRowRect()
        {
            var ov = OverrideDshRowRect();
            return new Rectangle(ov.X - 22, ov.Bottom + 8, ov.Width + 22, 62);
        }

        private Rectangle FontPreviewRect()
        {
            var r = FontRowRect();
            return new Rectangle(r.X, r.Bottom + 4, r.Width, 52);
        }

        // 对话字体的子选项：是否覆盖工作模式的 AI 消息（紧接在“对话字体”下方）
        private Rectangle OverrideDshRowRect()
        {
            var ff = FontFamilyRowRect();
            return new Rectangle(ff.X + 22, ff.Bottom + 2, ff.Width - 22, 52);
        }

        private Rectangle OverrideDshToggleRect()
        {
            var r = OverrideDshRowRect();
            return new Rectangle(r.Right - 42, r.Y + (r.Height - 24) / 2, 42, 24);
        }

        private Rectangle FontStepperRect()
        {
            var r = FontRowRect();
            return new Rectangle(r.Right - 150, r.Y + (r.Height - 34) / 2, 150, 34);
        }

        private Rectangle FontMinusRect()
        {
            var s = FontStepperRect();
            return new Rectangle(s.X, s.Y, 44, s.Height);
        }

        private Rectangle FontPlusRect()
        {
            var s = FontStepperRect();
            return new Rectangle(s.Right - 44, s.Y, 44, s.Height);
        }

        private Rectangle StartRowRect()
        {
            var c = ContentRect();
            return new Rectangle(c.X + 24, GeneralBaseY() + 38, c.Width - 48, 62);
        }

        private Rectangle StartSelectRect()
        {
            var r = StartRowRect();
            return new Rectangle(r.Right - 176, r.Y + (r.Height - 34) / 2, 176, 34);
        }

        private Rectangle StartMenuRect()
        {
            var s = StartSelectRect();
            int w = Math.Max(s.Width, 160);
            int h = startPageValues.Length * 34 + 8;
            int x = s.Right - w;
            int y = s.Bottom + 4;
            var p = PanelRect();
            if (y + h > p.Bottom - 12) y = s.Y - h - 4;
            return new Rectangle(x, y, w, h);
        }

        private Rectangle StartMenuOptionRect(int j)
        {
            var m = StartMenuRect();
            return new Rectangle(m.X + 4, m.Y + 4 + j * 34, m.Width - 8, 32);
        }

        private string StartPageLabel()
        {
            for (int i = 0; i < startPageValues.Length; i++)
                if (startPageValues[i] == StartPage) return startPageLabels[i];
            return startPageLabels[startPageLabels.Length - 1];
        }

        private Rectangle AutoStartRowRect()
        {
            var r = StartRowRect();
            return new Rectangle(r.X, r.Bottom, r.Width, 62);
        }

        private Rectangle AutoStartToggleRect()
        {
            var r = AutoStartRowRect();
            return new Rectangle(r.Right - 42, r.Y + (r.Height - 24) / 2, 42, 24);
        }

        private Rectangle LaunchRowRect()
        {
            var r = AutoStartRowRect();
            return new Rectangle(r.X, r.Bottom, r.Width, 62);
        }

        private Rectangle LaunchToggleRect()
        {
            var r = LaunchRowRect();
            return new Rectangle(r.Right - 42, r.Y + (r.Height - 24) / 2, 42, 24);
        }

        private Rectangle EndTrunkRowRect()
        {
            var r = LaunchRowRect();
            return new Rectangle(r.X, r.Bottom, r.Width, 62);
        }

        private Rectangle EndTrunkToggleRect()
        {
            var r = EndTrunkRowRect();
            return new Rectangle(r.Right - 42, r.Y + (r.Height - 24) / 2, 42, 24);
        }

        private Rectangle CloseRowRect()
        {
            var r = EndTrunkRowRect();
            return new Rectangle(r.X, r.Bottom, r.Width, 62);
        }

        private Rectangle CloseSegRect()
        {
            var r = CloseRowRect();
            return new Rectangle(r.Right - 216, r.Y + (r.Height - 34) / 2, 216, 34);
        }

        private Rectangle CloseSegOptionRect(int i)
        {
            var s = CloseSegRect();
            int w = (s.Width - 6) / 2;
            return new Rectangle(s.X + 3 + i * w, s.Y + 3, w, s.Height - 6);
        }

        private Rectangle BusyEnterRowRect()
        {
            var r = CloseRowRect();
            return new Rectangle(r.X, r.Bottom, r.Width, 62);
        }

        private Rectangle BusyEnterSegRect()
        {
            var r = BusyEnterRowRect();
            return new Rectangle(r.Right - 216, r.Y + (r.Height - 34) / 2, 216, 34);
        }

        private Rectangle BusyEnterOptRect(int i)
        {
            var s = BusyEnterSegRect();
            int w = (s.Width - 6) / 2;
            return new Rectangle(s.X + 3 + i * w, s.Y + 3, w, s.Height - 6);
        }

        private int AccentFocusIndex()
        {
            return appearanceValues.Length;
        }

        private int FontFamilyFocusIndex()
        {
            return appearanceValues.Length + 1;
        }

        private int FocusCount()
        {
            if (active == 0) return 7;                           // 启动默认页面下拉+三个开关+关闭窗口两项+繁忙时的发送行为
            if (active == 1) return 4 + 1 + 4;                   // 外观4+强调色轮盘+对话字体下拉+字号±+覆盖工作模式AI
            if (active == 2) return 5;                            // 两种模式均 5 项
            if (active == 3) return aboutCheckKind == 1 ? (AboutHasNotes() ? 2 : 1) : 1; // 按键行：检查更新 / 前往商店+查看说明
            return 0;
        }

        // 对话模式页「聊天模式 / 工作模式」两行的焦点框：只框住文字与按钮所在的内容区，
        // 不再按整行 RowH 外扩压到行底的分割线；左右各多留 8px，别紧贴文字和按钮
        private Rectangle RowFocusRect(int i)
        {
            var r = RowRect(i);
            return new Rectangle(r.X - 8, r.Y + 6, r.Width + 16, 58);
        }

        private Rectangle FocusRect(int i)
        {
            if (active == 0)
            {
                if (i == 0) return StartSelectRect();
                if (i == 1) return AutoStartToggleRect();
                if (i == 2) return LaunchToggleRect();
                if (i == 3) return EndTrunkToggleRect();
                if (i == 4) return CloseSegOptionRect(0);
                if (i == 5) return CloseSegOptionRect(1);
                if (i == 6) return BusyEnterSegRect();
            }
            else if (active == 1)
            {
                if (i < appearanceValues.Length) return AppearanceCardRect(i);
                int a = i - appearanceValues.Length;
                if (a == 0) return AccentWheelSlotRect();
                int f = a - 1;
                if (f == 0) return FontFamilySelectRect();
                if (f == 1) return FontMinusRect();
                if (f == 2) return FontPlusRect();
                if (f == 3) return OverrideDshToggleRect();
            }
            else if (active == 2)
            {
                if (i == 0) return RowFocusRect(0);
                if (i == 1) return RowFocusRect(1);
                if (Mode == "dsh")
                {
                    if (i >= 2 && i <= 4) return SettingSelectRect(i - 2);
                }
                else
                {
                    if (i == 2) return SegToggleRect();
                    if (i == 3) return SegSaveRect();
                    if (i == 4) return SegResetRect();
                }
            }
            else if (active == 3)
            {
                if (aboutCheckKind == 1)
                {
                    if (i == 0) return AboutStoreRect();
                    if (i == 1 && AboutHasNotes()) return AboutNotesRect();
                }
                else if (i == 0) return AboutCheckRect();
            }
            return Rectangle.Empty;
        }

        private bool FocusIsDropdown(int i)
        {
            if (active == 0) return i == 0;
            if (active == 1) return i == FontFamilyFocusIndex();
            if (active == 2 && Mode == "dsh") return i >= 2 && i <= 4;
            return false;
        }

        private void ActivateFocus(int i)
        {
            if (active == 0)
            {
                if (i == 0) { OpenDropdownByKeyboard(i); return; }
                if (i == 1) { ToggleAutoStart(); return; }
                if (i == 2) { ToggleLaunchTrunk(); return; }
                if (i == 3) { ToggleEndTrunk(); return; }
                if (i == 4) { SetCloseAction("exit"); return; }
                if (i == 5) { SetCloseAction("tray"); return; }
                if (i == 6) { SetBusyEnter(BusyEnter == "steer" ? "queue" : "steer"); return; }
            }
            else if (active == 1)
            {
                if (i < appearanceValues.Length) { SetAppearance(appearanceValues[i]); return; }
                int a = i - appearanceValues.Length;
                if (a == 0) { StepAccentWheel(1); return; }
                int f = a - 1;
                if (f == 0) { OpenDropdownByKeyboard(i); return; }
                if (f == 1) { ChangeFontSize(-FontStep); return; }
                if (f == 2) { ChangeFontSize(FontStep); return; }
                if (f == 3) { ToggleOverrideDshAi(); return; }
            }
            else if (active == 2)
            {
                if (i == 0) { SetMode("bubble"); return; }
                if (i == 1) { SetMode("dsh"); return; }
                if (Mode == "dsh")
                {
                    if (i >= 2 && i <= 4) OpenDropdownByKeyboard(i);
                }
                else
                {
                    if (i == 2)
                    {
                        SegEnabled = !SegEnabled;
                        segInkTarget = SegEnabled ? 1f : 0f;
                        if (SegEnabled) segSplashT = 0f;
                        StartSegAnim();
                        if (segStatusKind != 2) { segStatus = "有未保存的更改"; segStatusKind = 0; }
                        LayoutSegControls();
                        Invalidate();
                    }
                    else if (i == 3) SaveSeg();
                    else if (i == 4) ResetSeg();
                }
            }
            else if (active == 3)
            {
                if (aboutCheckKind == 1)
                {
                    if (i == 0) OpenPluginStore();
                    else if (i == 1 && AboutHasNotes()) OpenReleaseNotes();
                }
                else if (i == 0) StartAboutCheck();
            }
        }

        private void DrawFocusRing(Graphics g, Rectangle r)
        {
            if (r.IsEmpty) return;
            using (var path = Ui.RoundRect(Rectangle.Inflate(r, 2, 2), 11))
            using (var pen = new Pen(Theme.AccentLine, 1.6f))
                g.DrawPath(pen, path);
        }

        private string FontSizeLabel()
        {
            string num = Math.Abs(FontSize - Math.Round(FontSize)) < 0.01
                ? ((int)Math.Round(FontSize)).ToString()
                : FontSize.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return num + " pt";
        }

        private void DrawFontSection(Graphics g)
        {
            // 对话字体：仅作用于对话消息正文
            var ff = FontFamilyRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, ff.X, ff.Y - 12, ff.Right, ff.Y - 12);
            TextRenderer.DrawText(g, "对话字体", rowTitleFont, new Rectangle(ff.X, ff.Y + 10, ff.Width - 196, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "选择对话中消息正文使用的字体", rowDescFont,
                new Rectangle(ff.X, ff.Y + 33, ff.Width - 196, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var fs = FontFamilySelectRect();
            bool fontFocused = active == 1 && kbdFocus == FontFamilyFocusIndex() && !openFontMenu;
            using (var path = Ui.RoundRect(fs, 10))
            using (var b = new SolidBrush(openFontMenu || hoverFontSelect || fontFocused ? Theme.PillHover : Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(fs, 10))
            using (var pen = new Pen(openFontMenu ? Theme.AccentLine : (hoverFontSelect ? Theme.PillHoverBorder : Theme.PillBorder), openFontMenu ? 1.3f : 1f))
                g.DrawPath(pen, path);
            TextRenderer.DrawText(g, MessageFontLabel(), pillFont,
                new Rectangle(fs.X + 12, fs.Y, fs.Width - 36, fs.Height), Theme.TextPri,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            using (var pen = new Pen(openFontMenu ? Theme.AccentInk : Theme.TextSec, 1.3f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                int cx2 = fs.Right - 16, cy2 = fs.Y + fs.Height / 2;
                if (openFontMenu)
                    g.DrawLines(pen, new Point[] { new Point(cx2 - 3, cy2 + 2), new Point(cx2, cy2 - 1), new Point(cx2 + 3, cy2 + 2) });
                else
                    g.DrawLines(pen, new Point[] { new Point(cx2 - 3, cy2 - 2), new Point(cx2, cy2 + 1), new Point(cx2 + 3, cy2 - 2) });
            }

            // 对话字体的子选项：是否覆盖工作模式的 AI 消息（紧接在“对话字体”下方）
            var dr = OverrideDshRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(pen, dr.X + 8, dr.Y - 6, dr.X + 8, dr.Y + 6);
                g.DrawLine(pen, dr.X + 8, dr.Y + 6, dr.X + 18, dr.Y + 6);
            }
            TextRenderer.DrawText(g, "覆盖工作模式的 AI 消息", rowTitleFont, new Rectangle(dr.X, dr.Y + 4, dr.Width - 58, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "开启后工作模式的AI回复正文也使用上方对话字体", rowDescFont,
                new Rectangle(dr.X, dr.Y + 28, dr.Width - 58, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawInkSwitch(g, OverrideDshToggleRect(), overrideDshInkT, overrideDshInkTarget, overrideDshSplashT, hoverOverrideDsh);

            // 对话字号
            var fr = FontRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, fr.X, fr.Y, fr.Right, fr.Y);
            TextRenderer.DrawText(g, "对话字号", rowTitleFont, new Rectangle(fr.X, fr.Y + 10, fr.Width - 170, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "调整对话中消息正文的显示大小", rowDescFont,
                new Rectangle(fr.X, fr.Y + 33, fr.Width - 170, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var st = FontStepperRect();
            using (var path = Ui.RoundRect(st, 10))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(st, 10))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            var minus = FontMinusRect();
            var plus = FontPlusRect();
            bool canMinus = FontSize > FontMin + 0.001f;
            bool canPlus = FontSize < FontMax - 0.001f;
            if (hoverFontStep == 0 && canMinus)
            {
                using (var path = Ui.RoundRect(Rectangle.Inflate(minus, -3, -3), 8))
                using (var b = new SolidBrush(Theme.PillHover)) g.FillPath(b, path);
            }
            if (hoverFontStep == 1 && canPlus)
            {
                using (var path = Ui.RoundRect(Rectangle.Inflate(plus, -3, -3), 8))
                using (var b = new SolidBrush(Theme.PillHover)) g.FillPath(b, path);
            }
            using (var pen = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(pen, minus.Right, st.Y + 7, minus.Right, st.Bottom - 7);
                g.DrawLine(pen, plus.X, st.Y + 7, plus.X, st.Bottom - 7);
            }
            TextRenderer.DrawText(g, "A−", stepFont, minus,
                (hoverFontStep == 0 && canMinus) ? Theme.TextPri : (canMinus ? Theme.TextSec : Theme.TextTer),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "A+", stepFont, plus,
                (hoverFontStep == 1 && canPlus) ? Theme.TextPri : (canPlus ? Theme.TextSec : Theme.TextTer),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            var vr = new Rectangle(minus.Right, st.Y, plus.X - minus.Right, st.Height);
            TextRenderer.DrawText(g, FontSizeLabel(), stepValueFont, vr, Theme.TextPri,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var pr = FontPreviewRect();
            using (var path = Ui.RoundRect(pr, 12))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(pr, 12))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            if (previewFont == null || Math.Abs(previewFont.Size - FontSize) > 0.01f || previewFont.Name != MessageFont)
            {
                if (previewFont != null) { try { previewFont.Dispose(); } catch { } }
                try { previewFont = new Font(MessageFont, FontSize); }
                catch { previewFont = new Font("Microsoft YaHei UI", FontSize); }
            }
            TextRenderer.DrawText(g, "预览：Halcyon 会按这个字体和字号显示对话内容 Aa", previewFont,
                new Rectangle(pr.X + 16, pr.Y, pr.Width - 32, pr.Height), Theme.MsgText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        private void DrawFontFamilyMenu(Graphics g)
        {
            var m = FontFamilyMenuRect();
            using (var path = Ui.RoundRect(new Rectangle(m.X + 2, m.Y + 4, m.Width, m.Height), 12))
            using (var sh = new SolidBrush(Theme.MenuShadow)) g.FillPath(sh, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var b = new SolidBrush(Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var pen = new Pen(Theme.MenuBorder, 1f)) g.DrawPath(pen, path);
            for (int j = 0; j < messageFontValues.Length; j++)
            {
                var r = FontFamilyMenuOptionRect(j);
                bool sel = MessageFont == messageFontValues[j];
                bool hov = hoverFontMenu == j;
                if (hov || sel)
                {
                    using (var path = Ui.RoundRect(r, 8))
                    using (var b = new SolidBrush(hov ? Theme.MenuSelBg : Theme.MenuHoverBg)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, messageFontLabels[j], rowTitleFont,
                    new Rectangle(r.X + 12, r.Y, r.Width - 32, r.Height),
                    (hov || sel) ? Theme.AccentInk : Theme.TextPri,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (sel)
                {
                    using (var b = new SolidBrush(Theme.AccentInk))
                        g.FillEllipse(b, r.Right - 16, r.Y + r.Height / 2 - 3, 6, 6);
                }
            }
        }

        private void DrawGeneralExtras(Graphics g)
        {
            var c = ContentRect();
            var sr = StartRowRect();
            TextRenderer.DrawText(g, "启动默认页面", rowTitleFont, new Rectangle(sr.X, sr.Y + 10, sr.Width - 196, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "打开 Halcyon 时首先显示的页面", rowDescFont,
                new Rectangle(sr.X, sr.Y + 33, sr.Width - 196, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var sg = StartSelectRect();
            bool startFocused = active == 0 && kbdFocus == 0 && !openStartPage;
            using (var path = Ui.RoundRect(sg, 10))
            using (var b = new SolidBrush(openStartPage || hoverStartSelect || startFocused ? Theme.PillHover : Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(sg, 10))
            using (var pen = new Pen(openStartPage ? Theme.AccentLine : (hoverStartSelect ? Theme.PillHoverBorder : Theme.PillBorder), openStartPage ? 1.3f : 1f))
                g.DrawPath(pen, path);
            TextRenderer.DrawText(g, StartPageLabel(), pillFont,
                new Rectangle(sg.X + 12, sg.Y, sg.Width - 36, sg.Height), Theme.TextPri,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            using (var pen = new Pen(openStartPage ? Theme.AccentInk : Theme.TextSec, 1.3f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                int cx2 = sg.Right - 16, cy2 = sg.Y + sg.Height / 2;
                if (openStartPage)
                    g.DrawLines(pen, new Point[] { new Point(cx2 - 3, cy2 + 2), new Point(cx2, cy2 - 1), new Point(cx2 + 3, cy2 + 2) });
                else
                    g.DrawLines(pen, new Point[] { new Point(cx2 - 3, cy2 - 2), new Point(cx2, cy2 + 1), new Point(cx2 + 3, cy2 - 2) });
            }

            var ar = AutoStartRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, c.X + 24, ar.Y, c.Right - 24, ar.Y);
            TextRenderer.DrawText(g, "开机自启", rowTitleFont, new Rectangle(ar.X, ar.Y + 10, ar.Width - 60, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "登录 Windows 后自动启动 Halcyon", rowDescFont,
                new Rectangle(ar.X, ar.Y + 33, ar.Width - 60, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawInkSwitch(g, AutoStartToggleRect(), autoInkT, autoInkTarget, autoSplashT, hoverAutoStart);

            var lr = LaunchRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, c.X + 24, lr.Y, c.Right - 24, lr.Y);
            TextRenderer.DrawText(g, "启动时带起WhaleLife", rowTitleFont, new Rectangle(lr.X, lr.Y + 10, lr.Width - 60, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "打开 Halcyon 时自动启动 WhaleLife", rowDescFont,
                new Rectangle(lr.X, lr.Y + 33, lr.Width - 60, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawInkSwitch(g, LaunchToggleRect(), launchInkT, launchInkTarget, launchSplashT, hoverLaunchTrunk);

            var er = EndTrunkRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, c.X + 24, er.Y, c.Right - 24, er.Y);
            TextRenderer.DrawText(g, "退出时结束WhaleLife", rowTitleFont, new Rectangle(er.X, er.Y + 10, er.Width - 60, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "退出 Halcyon 时同时结束正在运行的 WhaleLife", rowDescFont,
                new Rectangle(er.X, er.Y + 33, er.Width - 60, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            DrawInkSwitch(g, EndTrunkToggleRect(), endTrunkInkT, endTrunkInkTarget, endTrunkSplashT, hoverEndTrunk);

            var cr = CloseRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, c.X + 24, cr.Y, c.Right - 24, cr.Y);
            TextRenderer.DrawText(g, "关闭窗口时", rowTitleFont, new Rectangle(cr.X, cr.Y + 10, cr.Width - 240, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "点击窗口右上角关闭按钮时的行为", rowDescFont,
                new Rectangle(cr.X, cr.Y + 33, cr.Width - 240, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var cg = CloseSegRect();
            using (var path = Ui.RoundRect(cg, 10))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(cg, 10))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            string[] closeLabels = { "退出程序", "最小化到托盘" };
            for (int i = 0; i < 2; i++)
            {
                var o = CloseSegOptionRect(i);
                bool sel = (i == 0 && closeAction != "tray") || (i == 1 && closeAction == "tray");
                bool hov = hoverCloseOpt == i;
                if (sel || hov)
                {
                    using (var path = Ui.RoundRect(o, 7))
                    using (var b = new SolidBrush(sel ? Theme.SideSel : Theme.PillHover)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, closeLabels[i], pillFont, o,
                    sel ? Theme.AccentInk : (hov ? Theme.TextPri : Theme.TextSec),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }

            var br = BusyEnterRowRect();
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, c.X + 24, br.Y, c.Right - 24, br.Y);
            TextRenderer.DrawText(g, "繁忙时的发送行为", rowTitleFont, new Rectangle(br.X, br.Y + 10, br.Width - 240, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "运行中 Enter 与发送按钮的行为；Ctrl+Enter 反向", rowDescFont,
                new Rectangle(br.X, br.Y + 33, br.Width - 240, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            var bg = BusyEnterSegRect();
            using (var path = Ui.RoundRect(bg, 10))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(bg, 10))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            string[] busyLabels = { "排队发送", "插话发送" };
            for (int i = 0; i < 2; i++)
            {
                var o = BusyEnterOptRect(i);
                bool sel = (i == 0 && BusyEnter != "steer") || (i == 1 && BusyEnter == "steer");
                bool hov = hoverBusyOpt == i;
                if (sel || hov)
                {
                    using (var path = Ui.RoundRect(o, 7))
                    using (var b = new SolidBrush(sel ? Theme.SideSel : Theme.PillHover)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, busyLabels[i], pillFont, o,
                    sel ? Theme.AccentInk : (hov ? Theme.TextPri : Theme.TextSec),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }

            if (openStartPage) DrawStartPageMenu(g);
        }

        private void DrawStartPageMenu(Graphics g)
        {
            var m = StartMenuRect();
            using (var path = Ui.RoundRect(new Rectangle(m.X + 2, m.Y + 4, m.Width, m.Height), 12))
            using (var sh = new SolidBrush(Theme.MenuShadow)) g.FillPath(sh, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var b = new SolidBrush(Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var pen = new Pen(Theme.MenuBorder, 1f)) g.DrawPath(pen, path);
            for (int j = 0; j < startPageValues.Length; j++)
            {
                var r = StartMenuOptionRect(j);
                bool sel = StartPage == startPageValues[j];
                bool hov = hoverStartMenu == j;
                // 高亮优先于选中值显示：↑↓ 移动时高亮条清晰跟随
                if (hov || sel)
                {
                    using (var path = Ui.RoundRect(r, 8))
                    using (var b = new SolidBrush(hov ? Theme.MenuSelBg : Theme.MenuHoverBg)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, startPageLabels[j], rowTitleFont,
                    new Rectangle(r.X + 12, r.Y, r.Width - 32, r.Height),
                    (hov || sel) ? Theme.AccentInk : Theme.TextPri,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (sel)
                {
                    using (var b = new SolidBrush(Theme.AccentInk))
                        g.FillEllipse(b, r.Right - 16, r.Y + r.Height / 2 - 3, 6, 6);
                }
            }
        }

        private void DrawAbout(Graphics g)
        {
            var c = ContentRect();
            int cx = c.X + c.Width / 2;
            int top = c.Y + 92;
            var mark = new Rectangle(cx - 34, top, 68, 68);
            if (!Brand.Draw(g, mark))
            {
                using (var p = Ui.RoundRect(mark, 18))
                using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, p);
                using (var p = Ui.RoundRect(mark, 18))
                using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, p);
                using (var p = Ui.Sparkle(new RectangleF(cx - 17, top + 17, 34f, 34f)))
                using (var b = new SolidBrush(Theme.AccentInk)) g.FillPath(b, p);
            }
            string name = "Halcyon";
            var nsz = TextRenderer.MeasureText(name, aboutNameFont, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, name, aboutNameFont,
                new Rectangle(c.X, top + 86, c.Width, nsz.Height), Theme.TextPri,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            // 副标题在名称正下方，按键行与状态行在副标题下面
            var subR = AboutSubRect();
            TextRenderer.DrawText(g, "WL桌面控制台", aboutSubFont, subR, Theme.TextTer,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            var card = AboutCardRect();
            using (var path = Ui.RoundRect(card, 14))
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(card, 14))
            using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            string[] labs = { "应用名称", "当前版本", "运行平台" };
            string[] vals = { "Halcyon", AppVersion(), "Windows · .NET Framework" };
            for (int i = 0; i < 3; i++)
            {
                var rr = new Rectangle(card.X + 18, card.Y + 6 + i * 44, card.Width - 36, 44);
                TextRenderer.DrawText(g, labs[i], rowDescFont, new Rectangle(rr.X, rr.Y, rr.Width / 2, rr.Height), Theme.TextTer,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, vals[i], rowTitleFont, new Rectangle(rr.X + rr.Width / 2, rr.Y, rr.Width / 2, rr.Height), Theme.TextPri,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (i < 2)
                {
                    using (var pen = new Pen(Theme.Divider, 1f))
                        g.DrawLine(pen, rr.X, rr.Bottom, rr.Right, rr.Bottom);
                }
            }
            DrawAboutUpdate(g);
        }

        // 副标题「WL桌面控制台」的位置：名称正下方
        private Rectangle AboutSubRect()
        {
            var c = ContentRect();
            int top = c.Y + 92;
            var nsz = TextRenderer.MeasureText("Halcyon", aboutNameFont, Size.Empty, TextFormatFlags.NoPadding);
            var ssz = TextRenderer.MeasureText("WL桌面控制台", aboutSubFont, Size.Empty, TextFormatFlags.NoPadding);
            return new Rectangle(c.X, top + 86 + nsz.Height + 14, c.Width, ssz.Height);
        }

        // 小按键：三个按钮都是四个字，统一固定尺寸 67×22（字号加大后按钮尺寸保持不变）
        private const int AboutRowH = 22, AboutBtnW = 67, AboutBtnGap = 8;

        // 按键行：「检查更新」；发现新版后这一行换成「前往商店」+「查看说明」（横向居中）
        private Rectangle AboutCheckRect()
        {
            var c = ContentRect();
            int cx = c.X + c.Width / 2;
            var sub = AboutSubRect();
            return new Rectangle(cx - AboutBtnW / 2, sub.Bottom + 16, AboutBtnW, AboutRowH);
        }

        // 信息卡：固定在按键行/状态行下方，结果出现与否卡片都不跳动
        private Rectangle AboutCardRect()
        {
            var c = ContentRect();
            int cx = c.X + c.Width / 2;
            int cardW = Math.Min(c.Width - 96, 420);
            var st = AboutStatusRect();
            return new Rectangle(cx - cardW / 2, st.Bottom + 22, cardW, 3 * 44 + 12);
        }

        // 状态行：发现新版本 / 已是最新 / 检查失败（和原来「已是最新版本」同一位置、同一字号）
        private Rectangle AboutStatusRect()
        {
            var c = ContentRect();
            var b = AboutCheckRect();
            return new Rectangle(c.X + 24, b.Bottom + 10, c.Width - 48, 16);
        }

        private bool AboutHasNotes()
        {
            string u = aboutCheckUrl ?? "";
            return u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        private Rectangle AboutStoreRect()
        {
            var c = ContentRect();
            var b = AboutCheckRect();
            int w = AboutBtnW;
            int total = AboutHasNotes() ? w * 2 + AboutBtnGap : w;
            return new Rectangle(c.X + (c.Width - total) / 2, b.Y, w, AboutRowH);
        }

        private Rectangle AboutNotesRect()
        {
            var s = AboutStoreRect();
            return new Rectangle(s.Right + AboutBtnGap, s.Y, AboutBtnW, AboutRowH);
        }

        private void DrawAboutUpdate(Graphics g)
        {
            if (aboutCheckKind == 1)
            {
                // 按键行：前往商店 + 查看说明
                var s = AboutStoreRect();
                bool sh = hoverAboutStore;
                Color sf = aboutPress == 2 ? Theme.AccentDown : (sh ? Theme.AccentHover : Theme.Accent);
                using (var path = Ui.RoundRect(s, 11))
                using (var fill = new SolidBrush(sf)) g.FillPath(fill, path);
                TextRenderer.DrawText(g, "前往商店", aboutBtnFont, s, Theme.OnAccent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (AboutHasNotes())
                {
                    var n = AboutNotesRect();
                    bool nh = hoverAboutNotes;
                    using (var path = Ui.RoundRect(n, 11))
                    using (var fill = new SolidBrush(nh || aboutPress == 3 ? Theme.PillHover : Theme.PillBg)) g.FillPath(fill, path);
                    using (var path = Ui.RoundRect(n, 11))
                    using (var pen = new Pen(nh ? Theme.PillHoverBorder : Theme.PillBorder, 1f)) g.DrawPath(pen, path);
                    TextRenderer.DrawText(g, "查看说明", aboutBtnFont, n, nh ? Theme.TextPri : Theme.TextSec,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
            else
            {
                // 按键行：检查更新（胶囊底色/边框跟强调色走，悬停/按下时边框加深）
                var b = AboutCheckRect();
                bool hov = hoverAboutCheck && !aboutCheckBusy;
                Color bg = Theme.SideSel;
                Color bd = (!aboutCheckBusy && (aboutPress == 1 || hov)) ? Theme.AccentLine : Theme.SideSelLine;
                using (var path = Ui.RoundRect(b, 11))
                using (var fill = new SolidBrush(bg)) g.FillPath(fill, path);
                using (var path = Ui.RoundRect(b, 11))
                using (var pen = new Pen(bd, 1f)) g.DrawPath(pen, path);
                if (aboutCheckBusy)
                {
                    // 「检查中」+ 右侧转圈；文字起点固定为「检查更新」的位置（前三个字原地不动），
                    // 转圈在「文字右缘」与「胶囊右边框」之间的空当里横向居中
                    string busyText = "检查中";
                    var tsz = TextRenderer.MeasureText(busyText, aboutBtnFont, Size.Empty, TextFormatFlags.NoPadding);
                    int sp = 9;
                    // MeasureText 宽度含字形两侧留白，按实际字形宽度排版
                    int inkW = tsz.Width - 6;
                    int x0 = b.X + 7;
                    TextRenderer.DrawText(g, busyText, aboutBtnFont,
                        new Rectangle(x0 + 1, b.Y, tsz.Width + 1, b.Height), Theme.TextSec,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    // 转圈（宽 sp）在「文字墨迹右缘」与「胶囊右边框内缘」之间横向居中
                    int textRight = x0 + inkW;
                    int innerRight = b.Right - 1;
                    int spinX = textRight + (innerRight - textRight - sp) / 2;
                    var sr = new Rectangle(spinX, b.Y + (b.Height - sp) / 2, sp, sp);
                    float ang = SystemInformation.UIEffectsEnabled ? (float)((Ui.NowMs() % 900) / 900.0 * 360.0) : -90f;
                    using (var pen = new Pen(Theme.AccentInk, 1.4f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawArc(pen, sr.X + 1, sr.Y + 1, sr.Width - 2, sr.Height - 2, ang, 250f);
                    }
                }
                else
                {
                    TextRenderer.DrawText(g, "检查更新", aboutBtnFont, b, Theme.AccentInk,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }

            // 状态行：发现新版本 / 已是最新 / 失败（与「已是最新版本」同一位置、同一字号，发现新版本同样用绿色）
            string msg;
            Color sc;
            if (aboutCheckKind == 1 || aboutCheckKind == 2)
            {
                msg = aboutCheckMsg;
                sc = Theme.Ok;
            }
            else if (aboutCheckKind == 3)
            {
                msg = aboutCheckMsg;
                sc = Theme.Danger;
            }
            else if (!string.IsNullOrEmpty(aboutKnownLatest))
            {
                msg = "发现新版本 v" + aboutKnownLatest;
                sc = Theme.Ok;
            }
            else return;
            if (string.IsNullOrEmpty(msg)) return;
            var st = AboutStatusRect();
            TextRenderer.DrawText(g, msg, aboutSmallFont, st, sc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        // 启动时读回上次已知的新版本：状态行显示「发现新版本」，按键行仍是「检查更新」
        private void LoadAboutKnown()
        {
            aboutKnownLatest = "";
            try
            {
                var d = ReadSettings();
                string lv = J.S(d, "aboutLatest").Trim();
                if (lv.Length > 0 && VersionNewer(lv, AppVersion())) aboutKnownLatest = lv;
            }
            catch { }
        }

        // 切页/关窗时只作废在途请求和交互态，不清结果（本次运行内的状态保留，重启才重置按键行）
        private void ResetAboutCheck()
        {
            aboutCheckSeq++;
            aboutCheckBusy = false;
            hoverAboutCheck = false;
            hoverAboutStore = false;
            hoverAboutNotes = false;
            aboutPress = 0;
            if (aboutSpinTimer != null) aboutSpinTimer.Stop();
        }

        private void StartAboutCheck()
        {
            if (aboutCheckBusy) return;
            aboutCheckBusy = true;
            aboutCheckMsg = "";
            aboutCheckKind = 0;
            aboutCheckUrl = "";
            aboutPress = 0;
            int seq = ++aboutCheckSeq;
            if (aboutSpinTimer != null) aboutSpinTimer.Start();
            Invalidate();
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string err = null;
                string latest = "";
                string url = "";
                bool hasNew = false;
                try
                {
                    string text = AboutCheckPost();
                    var js = new JavaScriptSerializer();
                    js.MaxJsonLength = int.MaxValue;
                    var d = js.DeserializeObject(text) as Dictionary<string, object>;
                    if (d == null) throw new Exception("返回内容无法解析");
                    if (d.ContainsKey("error") && d["error"] != null) throw new Exception(Convert.ToString(d["error"]));
                    object[] updates = d.ContainsKey("updates") ? d["updates"] as object[] : null;
                    if (updates != null)
                    {
                        foreach (var u in updates)
                        {
                            var row = u as Dictionary<string, object>;
                            if (row == null || J.S(row, "id") != "whalelife-console") continue;
                            string lv = J.S(row, "latestVersion").Trim();
                            string lu = J.S(row, "url").Trim();
                            if (lv.Length > 0 && VersionNewer(lv, AppVersion()))
                            {
                                hasNew = true;
                                latest = lv;
                                url = lu;
                            }
                            break;
                        }
                    }
                }
                catch (Exception ex) { err = AboutErrorText(ex); }
                Ui.Invoke(this, delegate
                {
                    if (seq != aboutCheckSeq) return; // 切页/关窗后丢弃在途结果
                    aboutCheckBusy = false;
                    aboutPress = 0;
                    if (aboutSpinTimer != null) aboutSpinTimer.Stop();
                    if (err != null)
                    {
                        aboutCheckKind = 3;
                        aboutCheckMsg = "检查更新失败：" + err;
                    }
                    else if (hasNew)
                    {
                        aboutCheckKind = 1;
                        aboutCheckMsg = "发现新版本 v" + latest;
                        aboutCheckUrl = url;
                        aboutKnownLatest = latest;
                        SaveAboutKnown(latest);
                    }
                    else
                    {
                        aboutCheckKind = 2;
                        aboutCheckMsg = "已是最新版本 v" + AppVersion();
                        aboutKnownLatest = "";
                        SaveAboutKnown("");
                    }
                    Invalidate();
                });
            });
        }

        private void OpenPluginStore()
        {
            if (NavigateRequested != null) NavigateRequested("plugins");
        }

        private void OpenReleaseNotes()
        {
            string u = aboutCheckUrl ?? "";
            if (!u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u) { UseShellExecute = true }); }
            catch { }
        }

        // 检查更新接口要去 GitHub 拉审核记录，慢时十几秒：单独用短超时的请求，不走 Api.Post 的 1800 秒
        private class AboutShortWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var r = base.GetWebRequest(address);
                var h = r as HttpWebRequest;
                if (h != null) { h.Timeout = 15000; h.ReadWriteTimeout = 15000; }
                return r;
            }
        }

        private static string AboutCheckPost()
        {
            string url = Api.Base + "/api/plugin-updates/check";
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using (var wc = new AboutShortWebClient())
                {
                    wc.Encoding = Encoding.UTF8;
                    wc.Proxy = null;
                    string ck = Api.CookieHeader();
                    if (!string.IsNullOrEmpty(ck)) wc.Headers[HttpRequestHeader.Cookie] = ck;
                    wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    try { return wc.UploadString(url, "POST", "{}"); }
                    catch (WebException ex)
                    {
                        var r = ex.Response as HttpWebResponse;
                        if (r != null && (int)r.StatusCode == 401 && attempt == 0)
                        {
                            string ck2 = null;
                            try { ck2 = Api.Login(); } catch { ck2 = null; }
                            if (!string.IsNullOrEmpty(ck2)) continue;
                            throw new Exception("登录已失效，请重新打开设置后再试");
                        }
                        string body = null;
                        try
                        {
                            if (ex.Response != null)
                                using (var sr = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd();
                        }
                        catch { }
                        string msg = AboutServerError(body);
                        if (!string.IsNullOrEmpty(msg)) throw new Exception(msg);
                        throw;
                    }
                }
            }
            throw new Exception("登录已失效，请重新打开设置后再试");
        }

        private static string AboutServerError(string body)
        {
            if (string.IsNullOrEmpty(body)) return null;
            try
            {
                var d = new JavaScriptSerializer().DeserializeObject(body) as Dictionary<string, object>;
                if (d != null && d.ContainsKey("error") && d["error"] != null) return Convert.ToString(d["error"]);
            }
            catch { }
            return null;
        }

        private static string AboutErrorText(Exception ex)
        {
            var we = ex as WebException;
            if (we != null)
            {
                if (we.Status == WebExceptionStatus.Timeout) return "请求超时（15 秒），请检查网络后重试";
                if (we.Status == WebExceptionStatus.ConnectFailure) return "无法连接本机服务，请确认 WhaleLife 正在运行";
                if (we.Status == WebExceptionStatus.NameResolutionFailure || we.Status == WebExceptionStatus.TrustFailure || we.Status == WebExceptionStatus.SecureChannelFailure)
                    return "网络不可用，请检查网络后重试";
                var r = we.Response as HttpWebResponse;
                if (r != null) return "服务返回 HTTP " + (int)r.StatusCode;
                return string.IsNullOrEmpty(we.Message) ? "网络请求失败" : we.Message;
            }
            if (ex is System.Net.Sockets.SocketException) return "网络不可用，请检查网络后重试";
            return string.IsNullOrEmpty(ex.Message) ? "未知错误" : ex.Message;
        }

        private static int[] ParseVer(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            string s = v.Trim();
            if (s.StartsWith("v") || s.StartsWith("V")) s = s.Substring(1);
            int cut = s.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0) s = s.Substring(0, cut);
            if (s.Length == 0) return null;
            string[] parts = s.Split('.');
            var nums = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                if (!int.TryParse(parts[i], out n)) return null;
                nums[i] = n;
            }
            return nums;
        }

        // 只认 latest 比当前新；本地版本可能比商店收录的新，不能提示降级
        private static bool VersionNewer(string latest, string current)
        {
            int[] a = ParseVer(latest), b = ParseVer(current);
            if (a == null || b == null) return false;
            int len = Math.Max(a.Length, b.Length);
            for (int i = 0; i < len; i++)
            {
                int x = i < a.Length ? a[i] : 0;
                int y = i < b.Length ? b[i] : 0;
                if (x != y) return x > y;
            }
            return false;
        }

        private void DrawClose(Graphics g)
        {
            var r = CloseRect();
            if (hoverClose)
            {
                using (var path = Ui.RoundRect(r, 8))
                using (var b = new SolidBrush(Theme.CloseHoverBg)) g.FillPath(b, path);
            }
            Color c = hoverClose ? Theme.TextPri : Theme.TextSec;
            using (var pen = new Pen(c, 1.4f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
                g.DrawLine(pen, cx - 4, cy - 4, cx + 4, cy + 4);
                g.DrawLine(pen, cx + 4, cy - 4, cx - 4, cy + 4);
            }
        }

        private void DrawRows(Graphics g)
        {
            string[] titles = { "聊天模式", "工作模式" };
            string[] descs = {
                "按分段规则，一段回复拆成几个小气泡",
                "不分气泡、直接排在页面上，带深度思考与行动过程；表格按行列对齐"
            };
            string[] values = { "bubble", "dsh" };
            for (int i = 0; i < values.Length; i++)
            {
                var r = RowRect(i);
                bool sel = Mode == values[i];
                bool hov = hoverRow == i;
                int textW = r.Width - 82 - 20;
                TextRenderer.DrawText(g, titles[i], rowTitleFont,
                    new Rectangle(r.X, r.Y + 15, textW, 22), Theme.TextPri,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, descs[i], rowDescFont,
                    new Rectangle(r.X, r.Y + 40, textW, 18), hov ? Theme.TextSec : Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                var sr = SelectRect(i);
                if (sel)
                {
                    using (var path = Ui.RoundRect(sr, 9))
                    using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, path);
                    using (var path = Ui.RoundRect(sr, 9))
                    using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, path);
                }
                else
                {
                    using (var path = Ui.RoundRect(sr, 9))
                    using (var b = new SolidBrush(hov ? Theme.PillHover : Theme.PillBg)) g.FillPath(b, path);
                    using (var path = Ui.RoundRect(sr, 9))
                    using (var pen = new Pen(Theme.PillBorder, 1f)) g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, sel ? "使用中" : "选择", pillFont, sr,
                    sel ? Theme.AccentInk : (hov ? Theme.TextPri : Theme.TextSec),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (i < values.Length - 1 && !(i == 0 && Mode == "bubble"))
                {
                    using (var pen = new Pen(Theme.Divider, 1f))
                        g.DrawLine(pen, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);
                }
            }
        }

        private void DrawSettingSelector(Graphics g, Rectangle sr, string label, bool hov)
        {
            using (var path = Ui.RoundRect(sr, 10))
            using (var b = new SolidBrush(hov ? Theme.CloseHoverBg : Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(sr, 10))
            using (var pen = new Pen(hov ? Theme.PillHoverBorder : Theme.PillBorder, 1f)) g.DrawPath(pen, path);
            TextRenderer.DrawText(g, label, pillFont,
                new Rectangle(sr.X + 12, sr.Y, sr.Width - 34, sr.Height), Theme.TextPri,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            using (var pen = new Pen(Theme.TextSec, 1.3f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                int cx = sr.Right - 15, cy = sr.Y + sr.Height / 2;
                g.DrawLines(pen, new Point[] { new Point(cx - 3, cy - 2), new Point(cx, cy + 1), new Point(cx + 3, cy - 2) });
            }
        }

        private void DrawSettingMenu(Graphics g, int i)
        {
            var m = SettingMenuRect(i);
            using (var path = Ui.RoundRect(new Rectangle(m.X + 2, m.Y + 4, m.Width, m.Height), 12))
            using (var sh = new SolidBrush(Theme.MenuShadow)) g.FillPath(sh, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var b = new SolidBrush(Theme.PillBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(m, 12))
            using (var pen = new Pen(Theme.MenuBorder, 1f)) g.DrawPath(pen, path);
            var vals = settingValues[i];
            var labs = settingLabels[i];
            string cur = SettingCurrent(i);
            for (int j = 0; j < vals.Length; j++)
            {
                var r = SettingMenuOptionRect(i, j);
                bool sel = vals[j] == cur;
                bool hov = hoverMenu == j;
                // 高亮优先于选中值显示：↑↓ 移动时高亮条清晰跟随
                if (hov || sel)
                {
                    using (var path = Ui.RoundRect(r, 8))
                    using (var b = new SolidBrush(hov ? Theme.MenuSelBg : Theme.MenuHoverBg)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, labs[j], rowTitleFont,
                    new Rectangle(r.X + 12, r.Y, r.Width - 32, r.Height),
                    (hov || sel) ? Theme.AccentInk : Theme.TextPri,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                if (sel)
                {
                    using (var b = new SolidBrush(Theme.AccentInk))
                        g.FillEllipse(b, r.Right - 16, r.Y + r.Height / 2 - 3, 6, 6);
                }
            }
        }

        private void DrawWorkSettings(Graphics g)
        {
            if (Mode != "dsh") return;
            var c = ContentRect();
            var w = WorkSettingsRect();
            var row1 = RowRect(1);
            using (var pen = new Pen(Theme.IndentLine, 1f))
                g.DrawLine(pen, c.X + 24 + 4, row1.Bottom + 1, c.X + 24 + 4, w.Bottom - 4);
            for (int i = 0; i < 3; i++)
            {
                var r = SettingRowRect(i);
                var sr = SettingSelectRect(i);
                bool hov = hoverSetting == i || openSetting == i;
                int tw = Math.Max(80, sr.Left - r.X - 12);
                TextRenderer.DrawText(g, settingTitles[i], rowTitleFont,
                    new Rectangle(r.X, r.Y + 10, tw, 22), Theme.TextPri,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, settingDescs[i], rowDescFont,
                    new Rectangle(r.X, r.Y + 33, tw, 18), hov ? Theme.TextSec : Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawSettingSelector(g, sr, SettingLabel(i, SettingCurrent(i)), hov);
                if (i < 2)
                {
                    using (var pen = new Pen(Theme.Divider, 1f))
                        g.DrawLine(pen, r.X, r.Bottom - 1, r.Right, r.Bottom - 1);
                }
            }
            if (openSetting >= 0) DrawSettingMenu(g, openSetting);
        }

        private void DrawShell(Graphics g, Rectangle p)
        {
            TextRenderer.DrawText(g, "设置", navTitleFont, new Point(p.X + 24, p.Y + 22), Theme.TextPri, TextFormatFlags.NoPadding);
            for (int i = 0; i < sectionIds.Length; i++)
            {
                var cell = NavRect(i);
                bool sel = i == active;
                if (sel)
                {
                    using (var path = Ui.RoundRect(cell, 12))
                    using (var b = new SolidBrush(Theme.NavSelBg)) g.FillPath(b, path);
                }
                else if (hoverNav == i)
                {
                    using (var path = Ui.RoundRect(cell, 12))
                    using (var b = new SolidBrush(Theme.NavHoverBg)) g.FillPath(b, path);
                }
                DrawChatIcon(g, cell, sel, sectionIds[i]);
                TextRenderer.DrawText(g, sectionLabels[i], navFont,
                    new Rectangle(cell.X + 36, cell.Y, cell.Width - 40, cell.Height),
                    sel ? Theme.TextPri : Theme.TextSec,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }

            var c = ContentRect();
            if (active == 0)
            {
                var gs = g.Save();
                try
                {
                    g.SetClip(GeneralClipRect(), CombineMode.Intersect);
                    DrawGeneral(g);
                }
                finally { g.Restore(gs); }
                // TextRenderer 走 GDI，不受 GDI+ 裁剪约束：用面板底色盖住顶部标题带再重绘标题与副标题
                using (var band = new SolidBrush(Theme.PanelBg))
                    g.FillRectangle(band, new Rectangle(c.X, p.Y, c.Width, c.Y + 28 - p.Y));
                TextRenderer.DrawText(g, "通用", pageTitleFont, new Point(c.X + 24, p.Y + 22), Theme.TextPri, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "启动与关闭偏好。", rowDescFont,
                    new Rectangle(c.X + 24, c.Y + 6, c.Width - 48, 18), Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawGeneralScrollbar(g);
            }
            else if (active == 1)
            {
                TextRenderer.DrawText(g, "个性化", pageTitleFont, new Point(c.X + 24, p.Y + 22), Theme.TextPri, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "界面外观、强调色与对话字体、字号，改完立刻生效，下次启动也会记住。", rowDescFont,
                    new Rectangle(c.X + 24, c.Y + 6, c.Width - 48, 18), Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawPersonalize(g);
            }
            else if (active == 2)
            {
                TextRenderer.DrawText(g, "对话模式", pageTitleFont, new Point(c.X + 24, p.Y + 22), Theme.TextPri, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "选择对话页里消息的排版样式，改完立刻生效，下次启动也会记住。", rowDescFont,
                    new Rectangle(c.X + 24, c.Y + 6, c.Width - 48, 18), Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawRows(g);
                DrawChatSettings(g);
                DrawWorkSettings(g);
            }
            else
            {
                TextRenderer.DrawText(g, "关于", pageTitleFont, new Point(c.X + 24, p.Y + 22), Theme.TextPri, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "查看 Halcyon 的版本与运行信息。", rowDescFont,
                    new Rectangle(c.X + 24, c.Y + 6, c.Width - 48, 18), Theme.TextTer,
                    TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                DrawAbout(g);
            }
            // 键盘焦点环：仅在无下拉展开、且焦点项在可视区内时绘制
            if (kbdFocus >= 0 && kbdFocus < FocusCount() && !openStartPage && !openFontMenu && openSetting < 0)
            {
                if (active == 1 && kbdFocus == AccentFocusIndex())
                {
                    // 强调色轮盘：焦点直接描在中间选中胶囊上（同一圈加粗），不再往外套第二层框
                    var sr = AccentWheelSlotRect();
                    using (var path = Ui.RoundRect(sr, 14))
                    using (var pen = new Pen(Theme.AccentLine, 2.2f)) g.DrawPath(pen, path);
                }
                else
                {
                    var fr = FocusRect(kbdFocus);
                    bool visible = active == 0 ? GeneralClipRect().Contains(fr) : !fr.IsEmpty;
                    if (visible) DrawFocusRing(g, fr);
                }
            }
            DrawClose(g);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (backdrop != null)
            {
                g.DrawImage(backdrop, ClientRectangle);
            }
            else
            {
                using (var b = new SolidBrush(Theme.OverlayBase)) g.FillRectangle(b, ClientRectangle);
            }
            using (var mask = new SolidBrush(Theme.OverlayMask)) g.FillRectangle(mask, ClientRectangle);

            var p = PanelRect();
            DrawShadow(g, p);
            using (var path = Ui.RoundRect(p, 18))
            {
                using (var b = new SolidBrush(Theme.PanelBg)) g.FillPath(b, path);
                var oldClip = g.Clip;
                g.SetClip(path, CombineMode.Intersect);
                DrawShell(g, p);
                g.Clip = oldClip;
                using (var pen = new Pen(Theme.PanelBorder, 1f)) g.DrawPath(pen, path);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutSegControls();
            if (Visible) Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            // 键盘焦点框只在按 Tab 用键盘操作时显示：鼠标一操作就收起
            if (kbdFocus >= 0) { kbdFocus = -1; Invalidate(); }
            if (e.Button == MouseButtons.Left && active == 3)
            {
                int press = 0;
                if (aboutCheckKind == 1)
                {
                    if (AboutStoreRect().Contains(e.Location)) press = 2;
                    else if (AboutHasNotes() && AboutNotesRect().Contains(e.Location)) press = 3;
                }
                else if (!aboutCheckBusy && AboutCheckRect().Contains(e.Location)) press = 1;
                if (press != aboutPress) { aboutPress = press; Invalidate(); }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (aboutPress != 0) { aboutPress = 0; Invalidate(); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hn = -1, ha = -1, hr = -1, hs = -1, hm = -1;
            bool hc = false, hst = false, hss = false, hsr = false;
            int hfs = -1, hsm = -1, hac = -1, hco = -1, hfm = -1, hbe = -1;
            bool has = false, hssel = false, hlaunch = false, hend = false, hfsel = false, hcov = false;
            bool hck = false, hsb = false, hnb = false;
            var p = PanelRect();
            if (openStartPage)
            {
                var sm = StartMenuRect();
                if (sm.Contains(e.Location))
                {
                    for (int j = 0; j < startPageValues.Length; j++)
                        if (StartMenuOptionRect(j).Contains(e.Location)) { hsm = j; break; }
                }
                else if (StartSelectRect().Contains(e.Location))
                {
                    hssel = true;
                }
            }
            else if (openFontMenu)
            {
                var fm = FontFamilyMenuRect();
                if (fm.Contains(e.Location))
                {
                    for (int j = 0; j < messageFontValues.Length; j++)
                        if (FontFamilyMenuOptionRect(j).Contains(e.Location)) { hfm = j; break; }
                }
                else if (FontFamilySelectRect().Contains(e.Location))
                {
                    hfsel = true;
                }
            }
            else if (openSetting >= 0)
            {
                var m = SettingMenuRect(openSetting);
                if (m.Contains(e.Location))
                {
                    for (int j = 0; j < settingValues[openSetting].Length; j++)
                        if (SettingMenuOptionRect(openSetting, j).Contains(e.Location)) { hm = j; break; }
                }
                else if (SettingSelectRect(openSetting).Contains(e.Location))
                {
                    hs = openSetting;
                }
            }
            else if (CloseRect().Contains(e.Location))
            {
                hc = true;
            }
            else if (p.Contains(e.Location))
            {
                for (int i = 0; i < sectionIds.Length; i++)
                    if (NavRect(i).Contains(e.Location)) { hn = i; break; }
                if (hn < 0 && active == 0 && GeneralClipRect().Contains(e.Location))
                {
                    if (StartSelectRect().Contains(e.Location)) hssel = true;
                    if (AutoStartToggleRect().Contains(e.Location)) has = true;
                    if (LaunchToggleRect().Contains(e.Location)) hlaunch = true;
                    if (EndTrunkToggleRect().Contains(e.Location)) hend = true;
                    for (int i = 0; i < 2; i++)
                        if (CloseSegOptionRect(i).Contains(e.Location)) { hco = i; break; }
                    for (int i = 0; i < 2; i++)
                        if (BusyEnterOptRect(i).Contains(e.Location)) { hbe = i; break; }
                }
                if (hn < 0 && active == 1)
                {
                    for (int i = 0; i < appearanceValues.Length; i++)
                        if (AppearanceCardRect(i).Contains(e.Location)) { ha = i; break; }
                    if (ha < 0)
                    {
                        for (int i = 0; i < accentValues.Length; i++)
                            if (AccentWheelItemRect(i).Contains(e.Location)) { hac = i; break; }
                    }
                    if (ha < 0 && hac < 0)
                    {
                        if (FontFamilySelectRect().Contains(e.Location)) hfsel = true;
                        else if (FontMinusRect().Contains(e.Location)) hfs = 0;
                        else if (FontPlusRect().Contains(e.Location)) hfs = 1;
                        else if (OverrideDshToggleRect().Contains(e.Location)) hcov = true;
                    }
                }
                if (hn < 0 && active == 2 && ha < 0)
                {
                    for (int i = 0; i < 2; i++)
                        if (RowRect(i).Contains(e.Location)) { hr = i; break; }
                }
                if (hn < 0 && hr < 0 && ha < 0 && active == 2 && Mode == "bubble")
                {
                    if (SegToggleRect().Contains(e.Location)) hst = true;
                    else if (SegSaveRect().Contains(e.Location)) hss = true;
                    else if (SegResetRect().Contains(e.Location)) hsr = true;
                }
                if (hn < 0 && hr < 0 && ha < 0 && active == 2 && Mode == "dsh")
                {
                    for (int i = 0; i < 3; i++)
                        if (SettingRowRect(i).Contains(e.Location)) { hs = i; break; }
                }
                if (hn < 0 && active == 3)
                {
                    if (aboutCheckKind == 1)
                    {
                        if (AboutStoreRect().Contains(e.Location)) hsb = true;
                        else if (AboutHasNotes() && AboutNotesRect().Contains(e.Location)) hnb = true;
                    }
                    else if (!aboutCheckBusy && AboutCheckRect().Contains(e.Location)) hck = true;
                }
            }
            if (hn != hoverNav || ha != hoverApp || hr != hoverRow || hs != hoverSetting || hm != hoverMenu || hc != hoverClose ||
                hst != hoverSegToggle || hss != hoverSegSave || hsr != hoverSegReset ||
                hfs != hoverFontStep || hsm != hoverStartMenu || hssel != hoverStartSelect ||
                hfsel != hoverFontSelect || hfm != hoverFontMenu ||
                has != hoverAutoStart || hlaunch != hoverLaunchTrunk || hac != hoverAccent || hco != hoverCloseOpt || hend != hoverEndTrunk ||
                hcov != hoverOverrideDsh || hbe != hoverBusyOpt ||
                hck != hoverAboutCheck || hsb != hoverAboutStore || hnb != hoverAboutNotes)
            {
                hoverNav = hn;
                hoverApp = ha;
                hoverRow = hr;
                hoverSetting = hs;
                hoverMenu = hm;
                hoverClose = hc;
                hoverSegToggle = hst;
                hoverSegSave = hss;
                hoverSegReset = hsr;
                hoverFontStep = hfs;
                hoverStartMenu = hsm;
                hoverStartSelect = hssel;
                hoverFontSelect = hfsel;
                hoverFontMenu = hfm;
                hoverAutoStart = has;
                hoverLaunchTrunk = hlaunch;
                hoverEndTrunk = hend;
                hoverOverrideDsh = hcov;
                hoverAccent = hac;
                hoverCloseOpt = hco;
                hoverBusyOpt = hbe;
                hoverAboutCheck = hck;
                hoverAboutStore = hsb;
                hoverAboutNotes = hnb;
                Cursor = (hn >= 0 || ha >= 0 || hr >= 0 || hs >= 0 || hm >= 0 || hc || hst || hss || hsr ||
                          hfs >= 0 || hsm >= 0 || hssel || hfsel || hfm >= 0 || has || hlaunch || hend || hcov || hac >= 0 || hco >= 0 || hbe >= 0 ||
                          hck || hsb || hnb) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverNav != -1 || hoverApp != -1 || hoverRow != -1 || hoverSetting != -1 || hoverMenu != -1 || hoverClose ||
                hoverSegToggle || hoverSegSave || hoverSegReset ||
                hoverFontStep != -1 || hoverStartMenu != -1 || hoverStartSelect || hoverFontSelect || hoverFontMenu != -1 ||
                hoverAutoStart || hoverLaunchTrunk || hoverEndTrunk || hoverOverrideDsh || hoverAccent != -1 || hoverCloseOpt != -1 || hoverBusyOpt != -1 ||
                hoverAboutCheck || hoverAboutStore || hoverAboutNotes || aboutPress != 0)
            {
                hoverNav = -1;
                hoverApp = -1;
                hoverRow = -1;
                hoverSetting = -1;
                hoverMenu = -1;
                hoverClose = false;
                hoverSegToggle = false;
                hoverSegSave = false;
                hoverSegReset = false;
                hoverFontStep = -1;
                hoverStartMenu = -1;
                hoverStartSelect = false;
                hoverFontSelect = false;
                hoverFontMenu = -1;
                hoverAutoStart = false;
                hoverLaunchTrunk = false;
                hoverEndTrunk = false;
                hoverOverrideDsh = false;
                hoverAccent = -1;
                hoverCloseOpt = -1;
                hoverBusyOpt = -1;
                hoverAboutCheck = false;
                hoverAboutStore = false;
                hoverAboutNotes = false;
                aboutPress = 0;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            kbdFocus = -1;   // 鼠标操作不显示键盘焦点框，按 Tab 才显示
            if (openStartPage)
            {
                var sm = StartMenuRect();
                if (sm.Contains(e.Location))
                {
                    for (int j = 0; j < startPageValues.Length; j++)
                    {
                        if (StartMenuOptionRect(j).Contains(e.Location))
                        {
                            SetStartPage(startPageValues[j]);
                            openStartPage = false;
                            hoverStartMenu = -1;
                            Invalidate();
                            return;
                        }
                    }
                    return;
                }
                if (StartSelectRect().Contains(e.Location))
                {
                    openStartPage = false;
                    hoverStartMenu = -1;
                    Invalidate();
                    return;
                }
                openStartPage = false;
                hoverStartMenu = -1;
                Invalidate();
                return;
            }
            if (openFontMenu)
            {
                var fm = FontFamilyMenuRect();
                if (fm.Contains(e.Location))
                {
                    for (int j = 0; j < messageFontValues.Length; j++)
                    {
                        if (FontFamilyMenuOptionRect(j).Contains(e.Location))
                        {
                            SetMessageFont(messageFontValues[j]);
                            openFontMenu = false;
                            hoverFontMenu = -1;
                            Invalidate();
                            return;
                        }
                    }
                    return;
                }
                if (FontFamilySelectRect().Contains(e.Location))
                {
                    openFontMenu = false;
                    hoverFontMenu = -1;
                    Invalidate();
                    return;
                }
                openFontMenu = false;
                hoverFontMenu = -1;
                Invalidate();
                return;
            }
            if (openSetting >= 0)
            {
                var m = SettingMenuRect(openSetting);
                if (m.Contains(e.Location))
                {
                    for (int j = 0; j < settingValues[openSetting].Length; j++)
                    {
                        if (SettingMenuOptionRect(openSetting, j).Contains(e.Location))
                        {
                            SetSettingValue(openSetting, settingValues[openSetting][j]);
                            openSetting = -1;
                            hoverMenu = -1;
                            Invalidate();
                            return;
                        }
                    }
                    return;
                }
                if (SettingSelectRect(openSetting).Contains(e.Location))
                {
                    openSetting = -1;
                    hoverMenu = -1;
                    Invalidate();
                    return;
                }
                openSetting = -1;
                hoverMenu = -1;
                Invalidate();
                return;
            }
            if (CloseRect().Contains(e.Location))
            {
                CloseOverlay();
                return;
            }
            var p = PanelRect();
            if (!p.Contains(e.Location))
            {
                CloseOverlay();
                return;
            }
            for (int i = 0; i < sectionIds.Length; i++)
            {
                if (NavRect(i).Contains(e.Location))
                {
                    if (active != i)
                    {
                        active = i;
                        hoverApp = -1;
                        hoverRow = -1;
                        hoverSetting = -1;
                        openSetting = -1;
                        hoverMenu = -1;
                        hoverFontStep = -1;
                        openStartPage = false;
                        hoverStartMenu = -1;
                        hoverStartSelect = false;
                        hoverFontSelect = false;
                        openFontMenu = false;
                        hoverFontMenu = -1;
                        hoverAutoStart = false;
                        hoverLaunchTrunk = false;
                        hoverEndTrunk = false;
                        hoverOverrideDsh = false;
                        hoverAccent = -1;
                        hoverCloseOpt = -1;
                        hoverBusyOpt = -1;
                        kbdFocus = -1;
                        generalScroll = 0;
                        ResetAboutCheck();
                        LayoutSegControls();
                        Invalidate();
                    }
                    return;
                }
            }
            if (active == 3)
            {
                if (aboutCheckKind == 1)
                {
                    if (AboutStoreRect().Contains(e.Location)) { OpenPluginStore(); return; }
                    if (AboutHasNotes() && AboutNotesRect().Contains(e.Location)) { OpenReleaseNotes(); return; }
                    return;
                }
                if (AboutCheckRect().Contains(e.Location)) { StartAboutCheck(); return; }
                return;
            }
            if (active == 0)
            {
                if (!GeneralClipRect().Contains(e.Location)) return;
                if (StartSelectRect().Contains(e.Location))
                {
                    openStartPage = true;
                    hoverStartMenu = -1;
                    Invalidate();
                    return;
                }
                if (AutoStartToggleRect().Contains(e.Location)) { ToggleAutoStart(); return; }
                if (LaunchToggleRect().Contains(e.Location)) { ToggleLaunchTrunk(); return; }
                if (EndTrunkToggleRect().Contains(e.Location)) { ToggleEndTrunk(); return; }
                for (int i = 0; i < 2; i++)
                {
                    if (CloseSegOptionRect(i).Contains(e.Location))
                    {
                        SetCloseAction(i == 1 ? "tray" : "exit");
                        return;
                    }
                }
                for (int i = 0; i < 2; i++)
                {
                    if (BusyEnterOptRect(i).Contains(e.Location))
                    {
                        SetBusyEnter(i == 1 ? "steer" : "queue");
                        return;
                    }
                }
                return;
            }
            if (active == 1)
            {
                for (int i = 0; i < appearanceValues.Length; i++)
                {
                    if (AppearanceCardRect(i).Contains(e.Location))
                    {
                        SetAppearance(appearanceValues[i]);
                        return;
                    }
                }
                for (int i = 0; i < accentValues.Length; i++)
                {
                    if (AccentWheelItemRect(i).Contains(e.Location))
                    {
                        int t = accentWheelTarget == AccentWheelNone ? AccentWheelIndex(accent) : accentWheelTarget;
                        float d = AccentWheelOffset(i, t);
                        ScrollAccentWheelTo(t + (int)Math.Round(d));
                        return;
                    }
                }
                if (FontFamilySelectRect().Contains(e.Location))
                {
                    openFontMenu = true;
                    hoverFontMenu = -1;
                    Invalidate();
                    return;
                }
                if (FontMinusRect().Contains(e.Location)) { ChangeFontSize(-FontStep); return; }
                if (FontPlusRect().Contains(e.Location)) { ChangeFontSize(FontStep); return; }
                if (OverrideDshRowRect().Contains(e.Location)) { ToggleOverrideDshAi(); return; }
                return;
            }
            if (active != 2) return;
            string[] values = { "bubble", "dsh" };
            for (int i = 0; i < values.Length; i++)
            {
                if (RowRect(i).Contains(e.Location))
                {
                    SetMode(values[i]);
                    return;
                }
            }
            if (Mode == "dsh")
            {
                for (int i = 0; i < 3; i++)
                {
                    if (SettingRowRect(i).Contains(e.Location))
                    {
                        openSetting = i;
                        hoverMenu = -1;
                        Invalidate();
                        return;
                    }
                }
            }
            else if (Mode == "bubble")
            {
                if (SegToggleRect().Contains(e.Location))
                {
                    SegEnabled = !SegEnabled;
                    segInkTarget = SegEnabled ? 1f : 0f;
                    if (SegEnabled) segSplashT = 0f;
                    StartSegAnim();
                    if (segStatusKind != 2)
                    {
                        segStatus = "有未保存的更改";
                        segStatusKind = 0;
                    }
                    LayoutSegControls();
                    Invalidate();
                    return;
                }
                if (SegSaveRect().Contains(e.Location))
                {
                    SaveSeg();
                    return;
                }
                if (SegResetRect().Contains(e.Location))
                {
                    ResetSeg();
                    return;
                }
            }
        }

        private void SetAppearance(string pref)
        {
            if (appearance == pref && Theme.Preference == pref) return;
            appearance = pref;
            Theme.Apply(pref, true);
            Invalidate();
        }

        private void SetAccent(string id)
        {
            int n = accentValues.Length;
            int idx = AccentWheelIndex(id);
            int t = accentWheelTarget == AccentWheelNone ? idx : accentWheelTarget;
            int cur = AccentWheelWrap(t);
            if (cur != idx)
            {
                // 未经 ScrollAccentWheelTo 直接改强调色时，轮盘直接归位到该项
                int d = idx - cur;
                if (d > n / 2) d -= n;
                if (d < -(n / 2)) d += n;
                accentWheelTarget = t + d;
                accentWheelPos = accentWheelTarget;
                if (accentWheelTimer != null) accentWheelTimer.Stop();
            }
            if (accent == id && Theme.AccentPreference == id) return;
            accent = id;
            Theme.SetAccent(id, true);
            Invalidate();
        }

        private void ChangeFontSize(float delta)
        {
            float v = NormalizeFontSize(FontSize + delta);
            if (Math.Abs(v - FontSize) < 0.01f) return;
            FontSize = v;
            SaveFontSize(v);
            Invalidate();
            if (FontSizeChanged != null) FontSizeChanged();
        }

        private void SetMessageFont(string family)
        {
            if (!IsValidMessageFont(family)) return;
            if (family == MessageFont) return;
            MessageFont = family;
            SaveMessageFont(family);
            Invalidate();
            if (MessageFontChanged != null) MessageFontChanged(family);
        }

        private void SetStartPage(string page)
        {
            if (page == StartPage) return;
            StartPage = page;
            SaveStartPage(page);
            Invalidate();
        }

        private void ToggleAutoStart()
        {
            bool next = !autoStart;
            if (!SetAutoStart(next)) return;
            autoStart = next;
            autoInkTarget = next ? 1f : 0f;
            if (next) autoSplashT = 0f;
            StartSegAnim();
            Invalidate();
        }

        private void ToggleLaunchTrunk()
        {
            launchTrunk = !launchTrunk;
            SaveLaunchTrunk(launchTrunk);
            launchInkTarget = launchTrunk ? 1f : 0f;
            if (launchTrunk) launchSplashT = 0f;
            StartSegAnim();
            Invalidate();
        }

        private void ToggleEndTrunk()
        {
            endTrunkOnExit = !endTrunkOnExit;
            SaveEndTrunkOnExit(endTrunkOnExit);
            endTrunkInkTarget = endTrunkOnExit ? 1f : 0f;
            if (endTrunkOnExit) endTrunkSplashT = 0f;
            StartSegAnim();
            Invalidate();
        }

        private void ToggleOverrideDshAi()
        {
            overrideDshAiFont = !overrideDshAiFont;
            SaveOverrideDshAiFont(overrideDshAiFont);
            overrideDshInkTarget = overrideDshAiFont ? 1f : 0f;
            if (overrideDshAiFont) overrideDshSplashT = 0f;
            StartSegAnim();
            if (OverrideDshAiFontChanged != null) OverrideDshAiFontChanged(overrideDshAiFont);
            Invalidate();
        }

        private void SetCloseAction(string v)
        {
            if (v != "tray") v = "exit";
            if (closeAction == v) return;
            closeAction = v;
            SaveCloseAction(v);
            Invalidate();
        }

        private void SetBusyEnter(string v)
        {
            if (v != "steer") v = "queue";
            if (BusyEnter == v) return;
            BusyEnter = v;
            SaveBusyEnter(v);
            Invalidate();
            if (BusyEnterChanged != null) BusyEnterChanged(v);
        }

        private double wheelCarry = 0;

        public bool WheelAt(Point clientPoint, int delta)
        {
            if (active == 1 && AccentRowRect().Contains(clientPoint))
            {
                int wpx = WheelUtil.Px(delta, 56, ref wheelCarry);
                if (wpx == 0) return true;
                StepAccentWheel(wpx > 0 ? -1 : 1);
                return true;
            }
            if (active != 0) return false;
            int max = GeneralMaxScroll();
            if (max <= 0) return false;
            int px = WheelUtil.Px(delta, 56, ref wheelCarry);
            if (px == 0) return true;
            int ns = generalScroll - px;
            if (ns < 0) ns = 0;
            if (ns > max) ns = max;
            if (ns == generalScroll) return true;
            generalScroll = ns;
            Invalidate();
            return true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            WheelAt(e.Location, e.Delta);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            if (segMaxBox != null) { segMaxBox.BackColor = Theme.InputDeep; segMaxBox.ForeColor = Theme.TextPri; }
            if (segRegexBox != null) { segRegexBox.BackColor = Theme.InputDeep; segRegexBox.ForeColor = Theme.TextPri; }
            if (segCleanupBox != null) { segCleanupBox.BackColor = Theme.InputDeep; segCleanupBox.ForeColor = Theme.TextPri; }
            appearance = Theme.Preference;
            accent = Theme.AccentPreference;
            if (accentWheelTimer == null || !accentWheelTimer.Enabled) SyncAccentWheel();
            BusyEnter = LoadBusyEnter();
            LayoutSegControls();
            Invalidate();
        }

        private void SetMode(string m)
        {
            if (m == Mode) return;
            Mode = m;
            openSetting = -1;
            hoverMenu = -1;
            kbdFocus = -1;
            hoverSegToggle = false;
            hoverSegSave = false;
            hoverSegReset = false;
            SaveMode(m);
            LayoutSegControls();
            Invalidate();
            if (ModeChanged != null) ModeChanged(m);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.Escape || k == Keys.Up || k == Keys.Down || k == Keys.Enter ||
                k == Keys.Return || k == Keys.Space || k == Keys.Tab || k == Keys.F4) return true;
            return base.IsInputKey(keyData);
        }

        private void OpenDropdownByKeyboard(int f)
        {
            if (active == 0 && f == 0)
            {
                openStartPage = true;
                hoverStartMenu = Math.Max(0, Array.IndexOf(startPageValues, StartPage));
            }
            else if (active == 1 && f == FontFamilyFocusIndex())
            {
                openFontMenu = true;
                hoverFontMenu = Math.Max(0, Array.IndexOf(messageFontValues, MessageFont));
            }
            else if (active == 2 && Mode == "dsh" && f >= 2 && f <= 4)
            {
                int si = f - 2;
                openSetting = si;
                hoverMenu = Math.Max(0, Array.IndexOf(settingValues[si], SettingCurrent(si)));
            }
            else return;
            Invalidate();
        }

        private void CloseDropdownMenu()
        {
            openStartPage = false;
            openFontMenu = false;
            openSetting = -1;
            hoverStartMenu = -1;
            hoverFontMenu = -1;
            hoverMenu = -1;
        }

        // 由 MainForm.ProcessCmdKey 转发，保证设置浮层显示时键盘事件可靠到达
        public bool HandleSettingKey(Keys keyData)
        {
            bool inTextBox = (segMaxBox != null && segMaxBox.Focused) ||
                             (segRegexBox != null && segRegexBox.Focused) ||
                             (segCleanupBox != null && segCleanupBox.Focused);
            Keys k = keyData & Keys.KeyCode;
            bool shift = (keyData & Keys.Shift) != 0;
            int count = FocusCount();

            // 下拉已展开：↑↓ 移动高亮，Enter/Space 选中，Esc 仅收起菜单，Tab 切到下一个控件
            if (openStartPage || openFontMenu || openSetting >= 0)
            {
                bool isStart = openStartPage;
                bool isFont = openFontMenu;
                int setIdx = openSetting;
                string[] arr = isStart ? startPageValues : (isFont ? messageFontValues : settingValues[setIdx]);
                string cur = isStart ? StartPage : (isFont ? MessageFont : SettingCurrent(setIdx));
                int len = arr.Length;
                int hi = isStart ? hoverStartMenu : (isFont ? hoverFontMenu : hoverMenu);
                if (k == Keys.Down || k == Keys.Up)
                {
                    int delta = k == Keys.Down ? 1 : -1;
                    int next;
                    if (hi < 0)
                    {
                        int ci = Array.IndexOf(arr, cur);
                        if (ci < 0) ci = delta > 0 ? -1 : 0;
                        next = (ci + delta + len) % len;
                    }
                    else next = (hi + delta + len) % len;
                    if (isStart) hoverStartMenu = next;
                    else if (isFont) hoverFontMenu = next;
                    else hoverMenu = next;
                    Invalidate();
                    return true;
                }
                if (k == Keys.Enter || k == Keys.Return || k == Keys.Space)
                {
                    int pick = hi >= 0 ? hi : Math.Max(0, Array.IndexOf(arr, cur));
                    if (isStart) { SetStartPage(arr[pick]); kbdFocus = 0; }
                    else if (isFont) { SetMessageFont(arr[pick]); kbdFocus = FontFamilyFocusIndex(); }
                    else { SetSettingValue(setIdx, arr[pick]); kbdFocus = setIdx + 2; }
                    CloseDropdownMenu();
                    Invalidate();
                    return true;
                }
                if (k == Keys.Escape)
                {
                    CloseDropdownMenu();
                    Invalidate();
                    return true;
                }
                if (k == Keys.Tab && count > 0)
                {
                    CloseDropdownMenu();
                    int dir = shift ? -1 : 1;
                    kbdFocus = (kbdFocus + dir + count) % count;
                    Invalidate();
                    return true;
                }
                return false;
            }

            if (k == Keys.Escape)
            {
                CloseOverlay();
                return true;
            }

            // 输入框内除 Esc 外不拦截，保证 TextBox 正常编辑
            if (inTextBox) return false;

            // Tab / Shift+Tab 在本页所有主要控件之间循环
            if (k == Keys.Tab && count > 0)
            {
                int dir = shift ? -1 : 1;
                if (kbdFocus < 0 || kbdFocus >= count) kbdFocus = dir > 0 ? 0 : count - 1;
                else kbdFocus = (kbdFocus + dir + count) % count;
                Invalidate();
                return true;
            }

            // 聚焦项：↑↓ 展开下拉或移动字号，Enter/Space/F4 激活
            if (kbdFocus >= 0 && kbdFocus < count)
            {
                if (active == 0 && kbdFocus == 6 && (k == Keys.Left || k == Keys.Right))
                {
                    SetBusyEnter(k == Keys.Right ? "steer" : "queue");
                    return true;
                }
                if (active == 1 && kbdFocus == AccentFocusIndex() &&
                    (k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down))
                {
                    StepAccentWheel((k == Keys.Right || k == Keys.Down) ? 1 : -1);
                    return true;
                }
                if (FocusIsDropdown(kbdFocus))
                {
                    if (k == Keys.Down || k == Keys.Up || k == Keys.Enter || k == Keys.Return ||
                        k == Keys.Space || k == Keys.F4)
                    {
                        OpenDropdownByKeyboard(kbdFocus);
                        return true;
                    }
                }
                else
                {
                    if (k == Keys.Enter || k == Keys.Return || k == Keys.Space)
                    {
                        ActivateFocus(kbdFocus);
                        return true;
                    }
                }
            }
            return false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (HandleSettingKey(e.KeyData)) e.Handled = true;
            else base.OnKeyDown(e);
        }
    }

    public class ChatHeader : Control
    {
        private string session = "";
        private string status = "连接中…";
        private Color dot = Theme.Warn;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        private readonly Font statusFont = new Font("Microsoft YaHei UI", 8.5F);
        private List<SessionItem> items = new List<SessionItem>();
        private string activeId = "";
        private Rectangle statusRect = Rectangle.Empty;
        private bool statusActionable = false;
        private bool statusHover = false;
        private System.Windows.Forms.Timer dotTimer;
        public event EventHandler StatusClicked;
        // 搜索框（对话内关键词搜索）
        private TextBox searchBox;
        private Rectangle searchPill = Rectangle.Empty, searchPrevRect = Rectangle.Empty, searchNextRect = Rectangle.Empty, searchClearRect = Rectangle.Empty;
        private bool searchFocus = false;
        private bool searchHoverPrev = false, searchHoverNext = false, searchHoverClear = false;
        private string searchQuery = "";
        private int searchCount = 0, searchIndex = -1;
        private readonly Font searchCountFont = new Font("Microsoft YaHei UI", 8F);
        public event Action<string> SearchChanged;
        public event Action<bool> SearchNext;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public ChatHeader()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            Height = 56;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            dotTimer = new System.Windows.Forms.Timer();
            dotTimer.Interval = 33;
            dotTimer.Tick += delegate { Invalidate(); };
            if (dot != Theme.Ok) dotTimer.Start();

            searchBox = new TextBox();
            searchBox.BorderStyle = BorderStyle.None;
            searchBox.Font = new Font("Microsoft YaHei UI", 9F);
            searchBox.BackColor = Theme.InputBg;
            searchBox.ForeColor = Theme.TextPri;
            searchBox.TextChanged += delegate
            {
                string q = searchBox.Text ?? "";
                if (q == searchQuery) return;
                searchQuery = q;
                if (SearchChanged != null) SearchChanged(q);
                Invalidate();
            };
            searchBox.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    ke.SuppressKeyPress = true;
                    if (SearchNext != null && searchQuery.Length > 0) SearchNext(!ke.Shift);
                }
                else if (ke.KeyCode == Keys.Escape)
                {
                    ke.SuppressKeyPress = true;
                    if (searchBox.Text.Length > 0) searchBox.Text = "";
                    else if (FindForm() != null) FindForm().ActiveControl = null;
                }
            };
            searchBox.GotFocus += delegate { searchFocus = true; Invalidate(); };
            searchBox.LostFocus += delegate { searchFocus = false; Invalidate(); };
            Controls.Add(searchBox);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                if (searchBox != null)
                {
                    var h = searchBox.Handle;
                    SendMessage(h, 0x1501, (IntPtr)1, "搜索对话…");
                }
            }
            catch { }
        }

        public void SetSearchInfo(int count, int index)
        {
            if (searchCount == count && searchIndex == index) return;
            searchCount = count;
            searchIndex = index;
            Invalidate();
        }

        public void BlurSearch()
        {
            if (searchBox != null && searchBox.Focused)
            {
                var f = FindForm();
                if (f != null) f.ActiveControl = null;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (searchPill.IsEmpty || !searchPill.Contains(e.Location)) BlurSearch();
        }
        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            if (searchBox != null)
            {
                searchBox.BackColor = Theme.InputBg;
                searchBox.ForeColor = Theme.TextPri;
            }
            Invalidate();
        }

        public void SetSession(string name)
        {
            if (name == null) name = "";
            if (session == name) return;
            session = name;
            Invalidate();
        }

        public void SetSessions(List<SessionItem> list, string curId)
        {
            items = list ?? new List<SessionItem>();
            activeId = curId ?? "";
            for (int i = 0; i < items.Count; i++)
                if (items[i].Id == activeId) { session = DisplayTitle(items[i]); break; }
            Invalidate();
        }

        private static string DisplayTitle(SessionItem it)
        {
            if (it == null) return "";
            if (!string.IsNullOrEmpty(it.Title)) return it.Title;
            string n = it.Name ?? it.Id ?? "";
            if (n.StartsWith("web_")) return "控制台 · " + n.Substring(Math.Max(0, n.Length - 4));
            if (n.Length > 16) return n.Substring(0, 14) + "…";
            return n;
        }
        public void SetStatus(string text, Color c)
        {
            if (status == text && dot == c) return;
            status = text;
            dot = c;
            bool breathe = dot != Theme.Ok;
            if (breathe) { if (dotTimer != null && !dotTimer.Enabled) dotTimer.Start(); }
            else if (dotTimer != null && dotTimer.Enabled) dotTimer.Stop();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.WinBg)) g.FillRectangle(b, ClientRectangle);
            int cy = Height / 2;
            int colX = 28 + Math.Max(0, (Width - 56 - 860) / 2);
            TextRenderer.DrawText(g, "对话", titleFont, new Rectangle(colX, 0, 80, Height), Theme.TextPri,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            var ssz = TextRenderer.MeasureText(status, statusFont);
            int sx = Width - colX - ssz.Width;
            statusRect = new Rectangle(sx - 16, 0, ssz.Width + 22, Height);
            if (statusActionable && statusHover)
            {
                using (var p = Ui.RoundRect(statusRect, 8))
                using (var b = new SolidBrush(Theme.SideHover)) g.FillPath(b, p);
            }
            TextRenderer.DrawText(g, status, statusFont, new Rectangle(sx, 0, ssz.Width, Height),
                statusActionable ? (statusHover ? Theme.AccentInk : Theme.TextPri) : Theme.TextSec,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (dot != Theme.Ok) Ui.DrawBreathDot(g, sx - 10f, cy, dot, Ui.NowMs());
            else using (var b = new SolidBrush(dot)) g.FillEllipse(b, sx - 13, cy - 3, 6, 6);
            DrawSearch(g, colX + 48, sx, cy);
            using (var pen = new Pen(Theme.Divider2, 1f)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }

        private void DrawSearch(Graphics g, int leftX, int statusX, int cy)
        {
            bool hasQ = searchQuery.Length > 0;
            // 固定在标题栏左侧，空闲/聚焦保持同一尺寸，不随状态伸缩
            const int pillH = 32;
            int pillW = 288;
            int px = leftX;
            int maxW = statusX - 20 - px;
            if (maxW < 110)
            {
                searchPill = searchPrevRect = searchNextRect = searchClearRect = Rectangle.Empty;
                if (searchBox != null) searchBox.Visible = false;
                return;
            }
            if (pillW > maxW) pillW = maxW;
            if (searchBox != null && !searchBox.Visible) searchBox.Visible = true;
            var pill = new Rectangle(px, cy - pillH / 2, pillW, pillH);
            searchPill = pill;
            using (var path = Ui.RoundRect(pill, 16))
            using (var b = new SolidBrush(Theme.InputBg)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(pill, 16))
            using (var pen = new Pen(searchFocus ? Theme.AccentLine : Theme.InputLine, searchFocus ? 1.3f : 1f)) g.DrawPath(pen, path);
            Color mic = searchFocus ? Theme.TextSec : Theme.TextTer;
            using (var pen = new Pen(mic, 1.4f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                int mx = pill.X + 16, my = cy - 1;
                g.DrawEllipse(pen, mx - 4, my - 4, 8, 8);
                g.DrawLine(pen, mx + 3, my + 3, mx + 6, my + 6);
            }
            int textX = pill.X + 30;
            int textRight = pill.Right - 12;
            if (hasQ)
            {
                int btnY = pill.Y + (pill.Height - 24) / 2;
                // 三个操作按钮统一 24x24、同样圆角与间距，从右往左依次排开
                searchClearRect = new Rectangle(pill.Right - 8 - 24, btnY, 24, 24);
                searchNextRect = new Rectangle(searchClearRect.X - 2 - 24, btnY, 24, 24);
                searchPrevRect = new Rectangle(searchNextRect.X - 2 - 24, btnY, 24, 24);
                var countRect = new Rectangle(searchPrevRect.X - 6 - 34, pill.Y, 34, pill.Height);
                string cnt = searchCount == 0 ? "0/0" : ((searchIndex + 1) + "/" + searchCount);
                TextRenderer.DrawText(g, cnt, searchCountFont, countRect, searchCount == 0 ? Theme.Danger : Theme.TextTer,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                using (var pen = new Pen(Theme.Divider, 1f))
                    g.DrawLine(pen, countRect.X - 5, pill.Y + 9, countRect.X - 5, pill.Bottom - 9);
                DrawSearchChevron(g, searchPrevRect, true, searchHoverPrev, searchCount > 0);
                DrawSearchChevron(g, searchNextRect, false, searchHoverNext, searchCount > 0);
                DrawSearchClear(g, searchClearRect, searchHoverClear);
                textRight = countRect.X - 11;
            }
            else
            {
                searchClearRect = searchNextRect = searchPrevRect = Rectangle.Empty;
            }
            if (searchBox != null)
            {
                int tw = Math.Max(30, textRight - textX);
                int th = searchBox.Height;
                var loc = new Point(textX, pill.Y + (pill.Height - th) / 2);
                if (searchBox.Location != loc) searchBox.Location = loc;
                if (searchBox.Width != tw) searchBox.Width = tw;
            }
        }

        private void DrawSearchChevron(Graphics g, Rectangle r, bool up, bool hov, bool enabled)
        {
            if (hov && enabled)
            {
                using (var p = Ui.RoundRect(r, 8))
                using (var b = new SolidBrush(Theme.TitleBtnHover)) g.FillPath(b, p);
            }
            Color c = !enabled ? Theme.TextTer : (hov ? Theme.TextPri : Theme.TextSec);
            int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            using (var pen = new Pen(c, 1.4f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (up) g.DrawLines(pen, new Point[] { new Point(cx - 3, cy + 2), new Point(cx, cy - 1), new Point(cx + 3, cy + 2) });
                else g.DrawLines(pen, new Point[] { new Point(cx - 3, cy - 2), new Point(cx, cy + 1), new Point(cx + 3, cy - 2) });
            }
        }

        private void DrawSearchClear(Graphics g, Rectangle r, bool hov)
        {
            if (hov)
            {
                using (var p = Ui.RoundRect(r, 8))
                using (var b = new SolidBrush(Theme.TitleBtnHover)) g.FillPath(b, p);
            }
            Color c = hov ? Theme.TextPri : Theme.TextSec;
            int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            using (var pen = new Pen(c, 1.4f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - 3.5f, cy - 3.5f, cx + 3.5f, cy + 3.5f);
                g.DrawLine(pen, cx + 3.5f, cy - 3.5f, cx - 3.5f, cy + 3.5f);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hp = !searchPrevRect.IsEmpty && searchPrevRect.Contains(e.Location);
            bool hn = !searchNextRect.IsEmpty && searchNextRect.Contains(e.Location);
            bool hc = !searchClearRect.IsEmpty && searchClearRect.Contains(e.Location);
            if (hp != searchHoverPrev || hn != searchHoverNext || hc != searchHoverClear)
            {
                searchHoverPrev = hp;
                searchHoverNext = hn;
                searchHoverClear = hc;
                Invalidate();
            }
            bool hs = statusActionable && !statusRect.IsEmpty && statusRect.Contains(e.Location);
            if (hs != statusHover) { statusHover = hs; Invalidate(); }
            Cursor = (hp || hn || hc || hs) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (searchHoverPrev || searchHoverNext || searchHoverClear)
            {
                searchHoverPrev = searchHoverNext = searchHoverClear = false;
                Invalidate();
            }
            if (statusHover) { statusHover = false; Invalidate(); }
            Cursor = Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (statusActionable && !statusRect.IsEmpty && statusRect.Contains(e.Location))
            {
                if (StatusClicked != null) StatusClicked(this, EventArgs.Empty);
                return;
            }
            if (!searchClearRect.IsEmpty && searchClearRect.Contains(e.Location))
            {
                if (searchBox != null) searchBox.Text = "";
                return;
            }
            if (!searchPrevRect.IsEmpty && searchPrevRect.Contains(e.Location))
            {
                if (SearchNext != null && searchCount > 0) SearchNext(false);
                return;
            }
            if (!searchNextRect.IsEmpty && searchNextRect.Contains(e.Location))
            {
                if (SearchNext != null && searchCount > 0) SearchNext(true);
                return;
            }
            if (!searchPill.IsEmpty && searchPill.Contains(e.Location) && searchBox != null) searchBox.Focus();
        }
    }

    public class ChatPage : Panel
    {
        public ListBox sessionList;
        private ChatHeader header;
        public ChatView chat;
        public InputBar inputBar;
        public StatusLine statusLine;
        private List<SessionItem> sessions = new List<SessionItem>();
        private string activeId = null;
        private string lastSig = "";
        private int stateInflight = 0;
        private int segInflight = 0;
        private DateTime lastSegAt = DateTime.MinValue;
        private int msgInflight = 0;
        private DateTime lastStateAt = DateTime.MinValue;
        private int slowTicks = 0;
        private bool sending = false;
        private bool activeRunning = false;
        private bool canSteer = false;
        // 当前这轮运行的起点（unix ms，0 表示未知）：
        // 本地发送用按下发送的时刻；网页端/QQ 等外部发起的用首次观察到的时刻；打开窗口时已在跑的轮次不记（留 0）
        private long runStartAt = 0;
        private long pendingSendAt = 0;     // 刚按下发送、还没确认开跑的时刻（排队/插话不算新一轮）
        private bool runningSynced = false; // 首次拿到运行状态前不把「已在运行」当成新一轮开始
        private List<QueueDock.Row> queueItems = new List<QueueDock.Row>();
        private QueueDock queueDock;
        private string busyEnter = "queue"; // 繁忙时的发送行为：queue 排队发送 / steer 插话发送
        private bool pinned = false;
        private string curId = null;
        private int hoverSession = -1;
        private string activePersonaId = "";
        private string activePersonaName = "";
        // 本地回显：刚发出去的图片按消息文本/时间挂回对应用户气泡（旧版回退；新版由插件 /api/image 提供历史图片）
        private class SentEcho { public string Text; public string Key; public List<Image> Imgs; public DateTime At; public bool Used; }
        private readonly List<SentEcho> echoes = new List<SentEcho>();
        private readonly object echoLock = new object();
        // 插件存档的带图消息图片：/api/messages 的用户事件带 images 元数据，按 messageId#i 从 /api/image 取回并缓存
        private readonly Dictionary<string, Image> remoteImgCache = new Dictionary<string, Image>();
        private readonly object remoteImgLock = new object();

        private List<Image> LoadRemoteImages(string mid, object imgsObj)
        {
            var arr = imgsObj as object[];
            if (arr == null || arr.Length == 0 || string.IsNullOrEmpty(mid)) return null;
            var list = new List<Image>();
            for (int i = 0; i < arr.Length; i++)
            {
                var md = arr[i] as Dictionary<string, object>;
                int idx = i;
                if (md != null && md.ContainsKey("i")) { try { idx = Convert.ToInt32(md["i"]); } catch { idx = i; } }
                string key = mid + "#" + idx;
                Image img = null;
                lock (remoteImgLock) { remoteImgCache.TryGetValue(key, out img); }
                if (img == null)
                {
                    try
                    {
                        byte[] bytes = Api.GetBytes(Api.PluginBase + "/api/image?id=" + Uri.EscapeDataString(mid) + "&i=" + idx);
                        using (var ms = new MemoryStream(bytes))
                        using (var tmp = new Bitmap(ms))
                        {
                            img = new Bitmap(tmp);
                        }
                        lock (remoteImgLock)
                        {
                            if (remoteImgCache.Count < 200) remoteImgCache[key] = img;
                        }
                    }
                    catch { img = null; }
                }
                if (img != null) list.Add(img);
            }
            return list.Count > 0 ? list : null;
        }

        public ChatPage()
        {
            BackColor = Theme.WinBg;

            chat = new ChatView();
            chat.Dock = DockStyle.Fill;

            var left = new Panel();
            left.Dock = DockStyle.Left;
            left.Width = 196;
            left.BackColor = Theme.SideBg;

            var sideHeader = new Label();
            sideHeader.Text = "对话";
            sideHeader.Dock = DockStyle.Top;
            sideHeader.Height = 40;
            sideHeader.Padding = new Padding(20, 0, 0, 0);
            sideHeader.TextAlign = ContentAlignment.MiddleLeft;
            sideHeader.ForeColor = Theme.TextTer;
            sideHeader.Font = new Font("Microsoft YaHei UI", 8.5F);
            sideHeader.BackColor = Theme.SideBg;

            sessionList = new ListBox();
            sessionList.Dock = DockStyle.Fill;
            sessionList.BorderStyle = BorderStyle.None;
            sessionList.BackColor = Theme.SideBg;
            sessionList.ForeColor = Theme.TextPri;
            sessionList.Font = new Font("Microsoft YaHei UI", 9.5F);
            sessionList.ItemHeight = 40;
            sessionList.IntegralHeight = false;
            sessionList.DrawMode = DrawMode.OwnerDrawFixed;
            sessionList.DrawItem += SessionList_DrawItem;
            sessionList.SelectedIndexChanged += SessionList_SelectedIndexChanged;
            sessionList.MouseMove += delegate(object s, MouseEventArgs me)
            {
                int idx = sessionList.IndexFromPoint(me.Location);
                if (idx != hoverSession) { hoverSession = idx; sessionList.Invalidate(); }
            };
            sessionList.MouseLeave += delegate
            {
                if (hoverSession != -1) { hoverSession = -1; sessionList.Invalidate(); }
            };

            statusLine = new StatusLine();
            statusLine.Dock = DockStyle.Bottom;

            left.Controls.Add(sessionList);
            left.Controls.Add(sideHeader);
            left.Controls.Add(statusLine);

            inputBar = new InputBar();
            inputBar.Dock = DockStyle.Bottom;
            inputBar.Height = inputBar.BaseHeight;
            inputBar.Submit += delegate { OnSubmit(false); };
            inputBar.Accelerated += delegate { OnSubmit(true); };
            inputBar.Stop += delegate { DoStop(); };
            inputBar.ReasonChanged += delegate(object s, string v) { SaveReasonLevel(v); };

            queueDock = new QueueDock();
            queueDock.Dock = DockStyle.Bottom;
            queueDock.SteerClicked += delegate(QueueDock.Row row) { QueueAction("steer", row, null); };
            queueDock.EditSubmitted += delegate(QueueDock.Row row, string text) { QueueAction("edit", row, text); };
            queueDock.RemoveClicked += delegate(QueueDock.Row row) { QueueAction("remove", row, null); };

            AllowDrop = true;
            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    inputBar.SetDragOver(true);
                }
            };
            DragOver += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    inputBar.SetDragOver(true);
                }
            };
            DragLeave += delegate { inputBar.SetDragOver(false); };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                inputBar.SetDragOver(false);
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0) inputBar.AddImageFiles(files);
                }
            };

            header = new ChatHeader();
            header.Dock = DockStyle.Top;
            header.SearchChanged += delegate(string q)
            {
                chat.SetSearch(q);
                header.SetSearchInfo(chat.SearchHitCount, chat.SearchHitIndex);
            };
            header.SearchNext += delegate(bool fwd)
            {
                chat.StepSearch(fwd);
                header.SetSearchInfo(chat.SearchHitCount, chat.SearchHitIndex);
            };
            chat.SearchUpdated += delegate { header.SetSearchInfo(chat.SearchHitCount, chat.SearchHitIndex); };
            chat.Clicked += delegate { header.BlurSearch(); };

            Controls.Add(chat);
            Controls.Add(queueDock);
            Controls.Add(inputBar);
            Controls.Add(header);
        }

        public void Activate() { lastSegAt = DateTime.MinValue; RefreshSeg(); RefreshState(); try { inputBar.FocusBox(); } catch { } }

        public bool WantsFastTick()
        {
            return sending || activeRunning;
        }

        public void Tick()
        {
            chat.TickLive();
            RefreshSeg();
            if (WantsFastTick()) { slowTicks = 0; RefreshMessages(); }
            else if (++slowTicks >= 10) { slowTicks = 0; RefreshMessages(); }
            if ((DateTime.Now - lastStateAt).TotalSeconds >= 4)
            {
                lastStateAt = DateTime.Now;
                RefreshState();
            }
        }

        private void SessionList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= sessionList.Items.Count) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Theme.SideBg)) g.FillRectangle(bg, e.Bounds);

            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool hov = e.Index == hoverSession;

            var r = new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, e.Bounds.Width - 16, e.Bounds.Height - 8);
            if (sel || hov)
            {
                using (var p = Ui.RoundRect(r, 10))
                using (var b = new SolidBrush(sel ? Theme.SideSel : Theme.SideHover))
                    g.FillPath(b, p);
            }

            var item = sessionList.Items[e.Index] as SessionItem;
            string text = item == null ? "" : DisplayName(item);
            var tr = new Rectangle(r.X + 12, r.Y, r.Width - 24, r.Height);
            Color fc = sel ? Theme.TextPri : (hov ? Theme.TextPri : Theme.TextSec);
            TextRenderer.DrawText(g, text, sessionList.Font, tr, fc,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private static string DisplayName(SessionItem s)
        {
            if (s == null) return "";
            if (!string.IsNullOrEmpty(s.Title)) return s.Title;
            string n = s.Name ?? s.Id ?? "";
            if (n.StartsWith("web_")) return "控制台 · " + n.Substring(Math.Max(0, n.Length - 4));
            if (n.Length > 16) return n.Substring(0, 14) + "…";
            return n;
        }

        // 从会话下拉里选了一个会话：切过去看它的历史（其它前端产生的也能看）；选回当前会话则恢复自动跟随
        private void PickSession(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            pinned = !string.IsNullOrEmpty(curId) && id != curId;
            if (id == activeId) { header.SetSessions(sessions, activeId); return; }
            activeId = id;
            lastSig = "";
            header.SetSessions(sessions, activeId);
            RefreshMessages();
        }

        private void SessionList_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = sessionList.SelectedItem as SessionItem;
            if (item == null) return;
            PickSession(item.Id);
        }

        private string lastStatus = "连接中…";

        private void SetStatus(string s)
        {
            lastStatus = s;
            Color c = Theme.Ok;
            if (s == "连接中…" || s == "正在中断…") c = Theme.Warn;
            else if (s.StartsWith("已连接") || s.StartsWith("已排队") || s.StartsWith("已插话") || s.StartsWith("推理等级已保存")) c = Theme.Ok;
            else c = Theme.Danger; // 断开/失败类：红点呼吸
            statusLine.Set(s, c);
            if (header != null) header.SetStatus(s, c);
        }

        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            chat.BackColor = Theme.WinBg;
            chat.Invalidate();
            if (header != null) header.ApplyTheme();
            if (queueDock != null) queueDock.ApplyTheme();
            inputBar.ApplyTheme();
            statusLine.ApplyTheme();
            sessionList.BackColor = Theme.SideBg;
            sessionList.ForeColor = Theme.TextPri;
            sessionList.Invalidate();
            SetStatus(lastStatus);
        }

        // 桌面端设置里改了分段规则后立即应用（不必等 15 秒轮询）
        public void ApplySeg(int maxLen, string regex, string cleanup, bool enabled)
        {
            if (QqSeg.Configure(maxLen, regex, cleanup, enabled)) { lastSig = ""; RefreshMessages(); }
        }

        // 拉取本插件的聊天模式分段设置（插件管理 → Halcyon → 设置）：改了正则，桌面端 15 秒内自动跟上
        private void RefreshSeg()
        {
            if ((DateTime.Now - lastSegAt).TotalSeconds < 15) return;
            if (Interlocked.Exchange(ref segInflight, 1) == 1) return;
            lastSegAt = DateTime.Now;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var d = Api.ParseObj(Api.Get(Api.PluginBase + "/api/seg"));
                    int ml = (int)J.N(d, "maxLength");
                    string pattern = J.S(d, "regex");
                    string cleanup = J.S(d, "cleanupRegex");
                    bool on = !d.ContainsKey("enabled") || J.B(d, "enabled");
                    Ui.Invoke(this, delegate
                    {
                        if (QqSeg.Configure(ml, pattern, cleanup, on)) { lastSig = ""; RefreshMessages(); }
                    });
                }
                catch (Exception) { }
                finally { Interlocked.Exchange(ref segInflight, 0); }
            });
        }

        private void RefreshState()
        {
            if (Interlocked.Exchange(ref stateInflight, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var d = Api.ParseObj(Api.Get(Api.PluginBase + "/api/state"));
                    var list = new List<SessionItem>();
                    var arr = d.ContainsKey("sessions") ? d["sessions"] as object[] : null;
                    if (arr != null)
                    {
                        foreach (var o in arr)
                        {
                            var sd = o as Dictionary<string, object>;
                            if (sd == null) continue;
                            list.Add(new SessionItem
                            {
                                Id = sd.ContainsKey("id") ? sd["id"] as string : "",
                                Name = sd.ContainsKey("name") ? sd["name"] as string : "",
                                Title = sd.ContainsKey("title") ? sd["title"] as string : "",
                                Preview = sd.ContainsKey("preview") ? sd["preview"] as string : "",
                                UpdatedAt = sd.ContainsKey("updatedAt") ? sd["updatedAt"] as string : "",
                                Platform = sd.ContainsKey("platform") ? sd["platform"] as string : ""
                            });
                        }
                    }
                    string cur = d.ContainsKey("current") ? d["current"] as string : null;
                    // 当前聊天人格：AI 消息上方显示人格名，并据此判断圆点绿/灰
                    string pid = "", pname = "";
                    try
                    {
                        var st = Api.CoreObj("/api/status");
                        pid = J.S(st, "persona");
                        pname = J.S(st, "personaName");
                    }
                    catch (Exception) { }
                    // 推理等级：从当前对话模型的高级参数读取，聊天框右侧直接显示/切换
                    string effort = "high";
                    try { effort = ReadReasonLevel(Api.CoreObj("/api/model-config")); }
                    catch (Exception) { }
                    Ui.Invoke(this, delegate { ApplyState(list, cur, pid, pname, effort); });
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate { SetStatus("连不上服务"); });
                }
                finally
                {
                    Interlocked.Exchange(ref stateInflight, 0);
                }
            });
        }

        private void ApplyState(List<SessionItem> list, string cur, string personaId, string personaName, string effort)
        {
            sessions = list;
            curId = cur;
            if (activePersonaId != personaId || activePersonaName != personaName)
            {
                activePersonaId = personaId ?? "";
                activePersonaName = personaName ?? "";
                if (chat != null) chat.SetPersona(activePersonaId, activePersonaName);
            }
            if (inputBar != null) inputBar.SetReason(effort);
            header.SetSession("全部会话");
            RefreshMessages();
        }

        // ===== 推理等级：Off/Low/High/Max，走主干 /api/model-config 改当前对话模型参数 =====
        private static string ChatModelId(Dictionary<string, object> cfg)
        {
            string active = J.S(cfg, "activePersona");
            string mid = "";
            foreach (var p in J.ListOf(cfg, "personas"))
                if (J.S(p, "id") == active) { mid = J.S(p, "model"); break; }
            if (mid.Length == 0) mid = J.S(J.ObjF(cfg, "bindings"), "chat");
            return mid;
        }

        // 旧配置的 none/minimal 归 Off，medium 归 High，xhigh 归 Max，未设置按 DSH 默认 High
        private static string NormalizeReasonLevel(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            if (v == "none" || v == "minimal" || v == "off") return "off";
            if (v == "low") return "low";
            if (v == "medium" || v == "high") return "high";
            if (v == "xhigh" || v == "max") return "max";
            return "high";
        }

        private static string ReadReasonLevel(Dictionary<string, object> cfg)
        {
            string mid = ChatModelId(cfg);
            if (mid.Length == 0) return "high";
            foreach (var m in J.ListOf(cfg, "models"))
            {
                if (J.S(m, "id") != mid) continue;
                var ps = J.ObjF(m, "parameters");
                if (J.S(J.ObjF(ps, "thinking"), "type") == "disabled") return "off";
                string raw = J.S(ps, "reasoning_effort");
                return NormalizeReasonLevel(raw.Length == 0 ? "high" : raw);
            }
            return "high";
        }

        private static Dictionary<string, object> ReasonPayload(Dictionary<string, object> cfg, string value)
        {
            string mid = ChatModelId(cfg);
            var models = new List<Dictionary<string, object>>();
            foreach (var m in J.ListOf(cfg, "models"))
            {
                var copy = new Dictionary<string, object>(m);
                if (J.S(m, "id") == mid)
                {
                    var ps = new Dictionary<string, object>();
                    var old = J.ObjF(m, "parameters");
                    if (old != null) foreach (var kv in old) ps[kv.Key] = kv.Value;
                    var oldThinking = J.ObjF(ps, "thinking");
                    var thinking = new Dictionary<string, object>();
                    if (oldThinking != null) foreach (var kv in oldThinking) thinking[kv.Key] = kv.Value;
                    thinking["type"] = value == "off" ? "disabled" : "enabled";
                    ps["thinking"] = thinking;
                    if (value == "off") ps.Remove("reasoning_effort");
                    else ps["reasoning_effort"] = value;
                    copy["parameters"] = ps;
                }
                models.Add(copy);
            }
            var personaModels = new Dictionary<string, object>();
            foreach (var p in J.ListOf(cfg, "personas"))
                personaModels[J.S(p, "id")] = p.ContainsKey("model") ? p["model"] : null;
            return new Dictionary<string, object>
            {
                { "revision", J.S(cfg, "revision") },
                { "timezone", J.S(cfg, "timezone") },
                { "providers", cfg.ContainsKey("providers") ? cfg["providers"] : new object[0] },
                { "models", models.ToArray() },
                { "bindings", cfg.ContainsKey("bindings") ? cfg["bindings"] : new Dictionary<string, object>() },
                { "personaModels", personaModels }
            };
        }

        private void SaveReasonLevel(string value)
        {
            string old = NormalizeReasonLevel(inputBar.Reason);
            value = NormalizeReasonLevel(value);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var cfg = Api.CoreObj("/api/model-config");
                    if (ChatModelId(cfg).Length == 0) throw new Exception("没有可用的对话模型");
                    var js = new JavaScriptSerializer();
                    js.MaxJsonLength = int.MaxValue;
                    Api.CorePost("/api/model-config", js.Serialize(ReasonPayload(cfg, value)));
                    Ui.Invoke(this, delegate { inputBar.SetReason(value); SetStatus("推理等级已保存，下一轮生效"); });
                }
                catch (Exception ex)
                {
                    Ui.Invoke(this, delegate
                    {
                        inputBar.ForceReason(old);
                        SetStatus("推理等级保存失败：" + (ex.Message.Length > 40 ? ex.Message.Substring(0, 40) : ex.Message));
                    });
                }
            });
        }

        private static List<ReasonPart> ParseReasonParts(Dictionary<string, object> d) { return ParsePartList(d, "reasoning_parts"); }
        private static List<ReasonPart> ParseInterimParts(Dictionary<string, object> d) { return ParsePartList(d, "interim_parts"); }
        private static List<ReasonPart> ParsePartList(Dictionary<string, object> d, string key)
        {
            if (d == null || !d.ContainsKey(key) || !(d[key] is object[])) return null;
            var arr = (object[])d[key];
            var list = new List<ReasonPart>();
            foreach (var o in arr)
            {
                var pd = o as Dictionary<string, object>;
                if (pd == null) continue;
                string tx = J.S(pd, "text");
                if (string.IsNullOrWhiteSpace(tx)) continue;
                list.Add(new ReasonPart { text = tx, ts = J.S(pd, "ts") });
            }
            return list.Count > 0 ? list : null;
        }

        private static List<TraceStep> ParseSteps(Dictionary<string, object> tr)
        {
            var sarr = tr != null && tr.ContainsKey("steps") ? tr["steps"] as object[] : null;
            if (sarr == null || sarr.Length == 0) return null;
            var res = new List<TraceStep>();
            foreach (var so in sarr)
            {
                var sd = so as Dictionary<string, object>;
                if (sd == null) continue;
                res.Add(new TraceStep { Name = J.S(sd, "name"), Label = J.S(sd, "label"), Category = J.S(sd, "category"), Ok = J.B(sd, "ok"), Ms = J.N(sd, "ms"), Detail = J.S(sd, "detail"), Action = J.S(sd, "action"), ts = J.S(sd, "ts"),
                    Id = J.S(sd, "id"), Status = J.S(sd, "status"), Args = J.S(sd, "args"), Output = J.S(sd, "output") });
            }
            return res;
        }

        private static LiveStatus ParseLiveStatus(Dictionary<string, object> d)
        {
            var ld = J.ObjF(d, "liveStatus");
            if (ld == null) return null;
            string label = J.S(ld, "label");
            if (string.IsNullOrEmpty(label)) return null;
            return new LiveStatus { Phase = J.S(ld, "phase"), Label = label, Detail = J.S(ld, "detail"), Round = (int)J.N(ld, "round"), ElapsedMs = J.N(ld, "elapsedMs") };
        }

        private void RefreshMessages()
        {
            if (Interlocked.Exchange(ref msgInflight, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var d = Api.ParseObj(Api.Get(Api.PluginBase + "/api/messages?all=1&limit=200"));
                    var arr = d.ContainsKey("events") ? d["events"] as object[] : null;
                    var list = new List<Evt>();
                    var imgSig = new StringBuilder();
                    if (arr != null)
                    {
                        foreach (var o in arr)
                        {
                            var ed = o as Dictionary<string, object>;
                            if (ed == null) continue;
                            string role = ed.ContainsKey("role") ? ed["role"] as string : null;
                            if (role != "user" && role != "assistant") continue;
                            string text = ed.ContainsKey("text") ? ed["text"] as string : null;
                            if (text == null) continue;
                            var ev = new Evt
                            {
                                role = role,
                                text = text,
                                ts = ed.ContainsKey("ts") ? ed["ts"] as string : "",
                                id = ed.ContainsKey("id") ? ed["id"] as string : "",
                                personaId = ed.ContainsKey("persona_id") ? ed["persona_id"] as string : "",
                                personaName = ed.ContainsKey("persona_name") ? ed["persona_name"] as string : "",
                                replyTs = ed.ContainsKey("reply_ts") ? ed["reply_ts"] as string : ""
                            };
                            if (role == "user")
                            {
                                string mid = ed.ContainsKey("external_message_id") ? ed["external_message_id"] as string : "";
                                List<Image> imgs = null;
                                object imgsObj;
                                if (!string.IsNullOrEmpty(mid) && ed.TryGetValue("images", out imgsObj) && imgsObj is object[])
                                    imgs = LoadRemoteImages(mid, imgsObj);
                                if (imgs == null || imgs.Count == 0) imgs = ClaimEcho(text, ev.ts);
                                ev.images = imgs;
                                imgSig.Append(mid).Append('=').Append(imgs != null ? imgs.Count : 0).Append(';');
                            }
                            if (role == "user" && ed.ContainsKey("steered") && ed["steered"] is bool && (bool)ed["steered"]) ev.steered = true;
                            if (role == "assistant" && ed.ContainsKey("interrupted") && ed["interrupted"] is bool && (bool)ed["interrupted"])
                            {
                                ev.interrupted = true;
                                ev.interruptReason = ed.ContainsKey("interrupt_reason") && ed["interrupt_reason"] is string ? (string)ed["interrupt_reason"] : "";
                            }
                            var tr = J.ObjF(ed, "trace");
                            if (tr != null)
                            {
                                ev.thinkMs = J.N(tr, "ms");
                                ev.steps = ParseSteps(tr);
                            }
                            if (ed.ContainsKey("reasoning") && ed["reasoning"] is string)
                            {
                                string rsn = (string)ed["reasoning"];
                                if (rsn.Length > 0) ev.reasoning = rsn;
                            }
                            ev.reasonParts = ParseReasonParts(ed);
                            ev.interimParts = ParseInterimParts(ed);
                            list.Add(ev);
                        }
                    }
                    bool running = false;
                    if (d.ContainsKey("running")) { try { running = Convert.ToBoolean(d["running"]); } catch { } }
                    bool canSteerNow = false;
                    if (d.ContainsKey("canSteer")) { try { canSteerNow = Convert.ToBoolean(d["canSteer"]); } catch { } }
                    var qi = new List<QueueDock.Row>();
                    if (d.ContainsKey("queue") && d["queue"] is object[])
                    {
                        foreach (var qo in (object[])d["queue"])
                        {
                            var qd = qo as Dictionary<string, object>;
                            if (qd == null) continue;
                            string qid = qd.ContainsKey("id") ? Convert.ToString(qd["id"]) : "";
                            string qtxt = qd.ContainsKey("text") ? Convert.ToString(qd["text"]) : "";
                            bool qimg = qd.ContainsKey("images") && qd["images"] is object[] && ((object[])qd["images"]).Length > 0;
                            string qsid = qd.ContainsKey("session") ? Convert.ToString(qd["session"]) : "";
                            qi.Add(new QueueDock.Row { Id = qid, Text = qtxt, HasImages = qimg, Session = qsid });
                        }
                    }
                    int qn = qi.Count;
                    var qsig = new StringBuilder();
                    for (int i = 0; i < qi.Count; i++)
                        qsig.Append(qi[i].Id).Append(':').Append(qi[i].Text).Append('|');
                    int liveChars = 0, reasonChars = 0;
                    long liveMsMax = 0;
                    // 实时事件（__live）本身不带 persona_name，取本轮最近一条已落盘 AI 消息的人格名/ID 补上，
                    // 避免渲染时回退到「助手」；一条都没有时留空，交给渲染端回退到当前人格名（/api/status 的 personaName）
                    string livePname = "", livePid = "";
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        if (list[i].role != "assistant") continue;
                        if (string.IsNullOrEmpty(list[i].personaName)) continue;
                        livePname = list[i].personaName;
                        livePid = list[i].personaId ?? "";
                        break;
                    }
                    // 新会话第一条回复还在跑时没有历史 AI 消息可参照，退到当前人格名（/api/status 读到的 personaName）
                    if (livePname.Length == 0) { livePname = activePersonaName ?? ""; livePid = activePersonaId ?? ""; }
                    var lives = d.ContainsKey("lives") ? d["lives"] as object[] : null;
                    if (lives != null && lives.Length > 0)
                    {
                        foreach (var lo in lives)
                        {
                            var ld = lo as Dictionary<string, object>;
                            if (ld == null) continue;
                            string lid = J.S(ld, "session");
                            string ltxt = ld.ContainsKey("live") && ld["live"] is string ? (string)ld["live"] : "";
                            string lrsn = ld.ContainsKey("reasoning") && ld["reasoning"] is string ? (string)ld["reasoning"] : "";
                            var ltr = J.ObjF(ld, "trace");
                            long lms = ltr != null ? J.N(ltr, "ms") : 0;
                            var lsteps = ltr != null ? ParseSteps(ltr) : null;
                            liveChars += ltxt.Length; reasonChars += lrsn.Length;
                            if (lms > liveMsMax) liveMsMax = lms;
                            list.Add(new Evt { role = "assistant", text = ltxt, ts = "", id = "__live:" + lid, replyTs = ld.ContainsKey("reply_ts") ? ld["reply_ts"] as string : "", personaId = livePid, personaName = livePname, thinkMs = lms, steps = lsteps, reasoning = lrsn, reasonParts = ParseReasonParts(ld), interimParts = ParseInterimParts(ld), liveStatus = ParseLiveStatus(ld) });
                        }
                    }
                    else
                    {
                        string live = d.ContainsKey("live") && d["live"] is string ? (string)d["live"] : "";
                        string liveReason = d.ContainsKey("reasoning") && d["reasoning"] is string ? (string)d["reasoning"] : "";
                        if (running || live.Length > 0 || liveReason.Length > 0)
                        {
                            var ltr = J.ObjF(d, "trace");
                            long lms = ltr != null ? J.N(ltr, "ms") : 0;
                            var lsteps = ltr != null ? ParseSteps(ltr) : null;
                            liveChars = live.Length; reasonChars = liveReason.Length; liveMsMax = lms;
                            list.Add(new Evt { role = "assistant", text = live, ts = "", id = "__live", replyTs = d.ContainsKey("reply_ts") ? d["reply_ts"] as string : "", personaId = livePid, personaName = livePname, thinkMs = lms, steps = lsteps, reasoning = liveReason, reasonParts = ParseReasonParts(d), interimParts = ParseInterimParts(d), liveStatus = ParseLiveStatus(d) });
                        }
                    }
                    var last = list.Count > 0 ? list[list.Count - 1] : null;
                    int stepSum = 0;
                    for (int i = 0; i < list.Count; i++) if (list[i].steps != null) stepSum += list[i].steps.Count;
                    var liveSig = new StringBuilder();
                    for (int i = 0; i < list.Count; i++)
                    {
                        var le = list[i];
                        if (le.id == null || !le.id.StartsWith("__live")) continue;
                        if (le.liveStatus != null)
                        {
                            var ls = le.liveStatus;
                            liveSig.Append(ls.Phase).Append(',').Append(ls.Label).Append(',').Append(ls.Detail).Append(',').Append(ls.Round).Append(',').Append(ls.ElapsedMs / 1000).Append(';');
                        }
                        if (le.steps != null)
                        {
                            for (int k = 0; k < le.steps.Count; k++)
                            {
                                var st = le.steps[k];
                                if (st == null) continue;
                                liveSig.Append(st.Id).Append(',').Append(st.Status).Append(',').Append(st.Detail).Append(',').Append(st.Running ? st.Ms / 1000 : st.Ms).Append(',')
                                    .Append(st.Args != null ? st.Args.Length : 0).Append(',').Append(st.Output != null ? st.Output.Length : 0).Append(';');
                            }
                        }
                        liveSig.Append('#');
                    }
                    var interimSig = new StringBuilder();
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].interimParts != null)
                            for (int j = 0; j < list[i].interimParts.Count; j++)
                                interimSig.Append(list[i].interimParts[j].ts).Append(':').Append(list[i].interimParts[j].text.Length).Append(';');
                    string sig = list.Count + "|" + (last != null ? (last.id ?? last.ts ?? "") : "") + "|" + liveChars + "|" + stepSum + "|" + liveMsMax / 1000 + "|" + reasonChars + "|" + qn + "|" + (canSteerNow ? "1" : "0") + "|" + qsig.ToString() + "|" + liveSig.ToString() + "|" + imgSig.ToString() + "|" + interimSig.ToString();
                    if (sig == lastSig)
                    {
                        Ui.Invoke(this, delegate { SetQueueState(canSteerNow, qi); ApplyRunning(running); SetStatus(qn > 0 ? ("已排队 " + qn + " 条") : "已连接"); });
                        return;
                    }
                    lastSig = sig;
                    Ui.Invoke(this, delegate { SetQueueState(canSteerNow, qi); ApplyRunning(running); chat.SetEvents(list); SetStatus(qn > 0 ? ("已排队 " + qn + " 条") : "已连接"); });
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate { SetStatus("连接断开"); });
                }
                finally
                {
                    Interlocked.Exchange(ref msgInflight, 0);
                }
            });
        }

        private void ApplyRunning(bool running)
        {
            if (running && !activeRunning)
            {
                if (runningSynced)
                {
                    long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    runStartAt = pendingSendAt > 0 && now - pendingSendAt < 5000 ? pendingSendAt : now;
                    if (pendingSendAt > 0 && runStartAt == pendingSendAt) pendingSendAt = 0;
                }
            }
            else if (!running)
            {
                runStartAt = 0;
            }
            runningSynced = true;
            activeRunning = running;
            if (chat != null)
            {
                chat.RunStartMs = runStartAt;
                chat.Invalidate();
            }
            SyncBusy();
        }

        private void SyncBusy()
        {
            bool b = sending || activeRunning;
            inputBar.SetRuntimeState(b, canSteer, busyEnter, queueItems.Count);
            if (queueDock != null) queueDock.SetState(canSteer, activeRunning, queueItems);
        }

        public void SetBusyEnter(string v)
        {
            string be = v == "steer" ? "steer" : "queue";
            if (busyEnter == be) return;
            busyEnter = be;
            SyncBusy();
        }

        private List<Image> ClaimEcho(string text, string ts)
        {
            lock (echoLock)
            {
                for (int i = 0; i < echoes.Count; i++)
                {
                    var e = echoes[i];
                    if (e.Key != null && ts != null && e.Key == ts) return e.Imgs;
                }
                for (int i = 0; i < echoes.Count; i++)
                {
                    var e = echoes[i];
                    if (e.Used) continue;
                    if (e.Text != (text ?? "")) continue;
                    if ((DateTime.Now - e.At).TotalSeconds > 180) continue;
                    e.Used = true;
                    e.Key = ts;
                    return e.Imgs;
                }
            }
            return null;
        }

        private void SetQueueState(bool steer, List<QueueDock.Row> items)
        {
            canSteer = steer;
            queueItems = items ?? new List<QueueDock.Row>();
            SyncBusy();
        }

        // 发送（对齐 DSH）：运行中且主干支持插话时，按「繁忙时的发送行为」决定 Enter / 发送按钮的投递方式；
        // Ctrl+Enter 用另一种行为；空草稿 + Ctrl+Enter 把全部排队消息插话发送。
        // 带图片或空闲时走排队，不影响其它能力。
        private void OnSubmit(bool accelerated)
        {
            if (sending) return;
            string text = inputBar.Text.Trim();
            var pending = inputBar.Images;
            bool hasImg = pending != null && pending.Count > 0;
            if (text.Length == 0 && !hasImg)
            {
                if (accelerated && activeRunning && canSteer && queueItems.Count > 0) SteerAllQueue();
                return;
            }
            string mode = "queue";
            if (activeRunning && canSteer && text.Length > 0 && !hasImg)
            {
                string pref = busyEnter == "steer" ? "steer" : "queue";
                mode = accelerated ? (pref == "queue" ? "steer" : "queue") : pref;
            }
            DoSend(mode);
        }

        // 队列条单行操作：POST /api/queue（steer / edit / remove），按 queueId 定位
        private void QueueAction(string action, QueueDock.Row row, string text)
        {
            if (sending || row == null) return;
            sending = true;
            SyncBusy();
            var js = new JavaScriptSerializer();
            var sp = new Dictionary<string, object> { { "action", action } };
            if (!string.IsNullOrEmpty(row.Id)) sp["queueId"] = row.Id;
            if (!string.IsNullOrEmpty(row.Session)) sp["session"] = row.Session;
            if (text != null) sp["text"] = text;
            string json = js.Serialize(sp);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string r = Api.Post(Api.PluginBase + "/api/queue", json);
                    bool ok = false;
                    string err = "";
                    try
                    {
                        var rd = Api.ParseObj(r);
                        ok = rd.ContainsKey("ok") && Convert.ToBoolean(rd["ok"]);
                        if (rd.ContainsKey("error")) err = Convert.ToString(rd["error"]);
                    }
                    catch { }
                    Ui.Invoke(this, delegate
                    {
                        sending = false;
                        if (ok)
                        {
                            if (action == "steer") SetStatus("已插话发送");
                        }
                        else
                        {
                            string prefix = action == "steer" ? "插话失败：" : (action == "edit" ? "编辑失败：" : "删除失败：");
                            SetStatus(prefix + (err.Length > 24 ? err.Substring(0, 24) : (err.Length > 0 ? err : "请重试")));
                        }
                        SyncBusy();
                        if (action == "edit") { try { inputBar.FocusBox(); } catch { } }
                    });
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate
                    {
                        sending = false;
                        SetStatus(action == "steer" ? "插话失败" : (action == "edit" ? "编辑失败" : "删除失败"));
                        SyncBusy();
                        if (action == "edit") { try { inputBar.FocusBox(); } catch { } }
                    });
                }
                Thread.Sleep(150);
                RefreshMessages();
            });
        }

        // Ctrl+Enter（空草稿）：按 FIFO 把全部排队消息插话发送（对齐 DSH steerQueue）
        private void SteerAllQueue()
        {
            if (sending) return;
            string sid = null;
            for (int i = 0; i < queueItems.Count; i++)
                if (!string.IsNullOrEmpty(queueItems[i].Session)) { sid = queueItems[i].Session; break; }
            sending = true;
            SyncBusy();
            var js = new JavaScriptSerializer();
            var sp = new Dictionary<string, object> { { "action", "steerAll" } };
            if (!string.IsNullOrEmpty(sid)) sp["session"] = sid;
            string json = js.Serialize(sp);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string r = Api.Post(Api.PluginBase + "/api/queue", json);
                    bool ok = false;
                    string err = "";
                    int steered = 0;
                    try
                    {
                        var rd = Api.ParseObj(r);
                        ok = rd.ContainsKey("ok") && Convert.ToBoolean(rd["ok"]);
                        if (rd.ContainsKey("error")) err = Convert.ToString(rd["error"]);
                        if (rd.ContainsKey("steered")) { try { steered = Convert.ToInt32(rd["steered"]); } catch { } }
                    }
                    catch { }
                    Ui.Invoke(this, delegate
                    {
                        sending = false;
                        SyncBusy();
                        if (ok) SetStatus(steered > 0 ? "已插话发送" : "已连接");
                        else SetStatus("插话失败：" + (err.Length > 24 ? err.Substring(0, 24) : (err.Length > 0 ? err : "请重试")));
                    });
                    Thread.Sleep(150);
                    RefreshMessages();
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate { sending = false; SyncBusy(); SetStatus("插话失败"); });
                }
            });
        }

        private void DoSend(string mode)
        {
            if (sending) return;
            string text = inputBar.Text.Trim();
            var pending = inputBar.Images;
            if (text.Length == 0 && (pending == null || pending.Count == 0)) return;
            var imgPayload = new List<Dictionary<string, object>>();
            var echoImgs = new List<Image>();
            if (pending != null)
            {
                for (int i = 0; i < pending.Count; i++)
                {
                    var im = pending[i];
                    imgPayload.Add(new Dictionary<string, object> { { "mimeType", im.Mime }, { "data", Convert.ToBase64String(im.Data) } });
                    try { echoImgs.Add(new Bitmap(im.Thumb)); } catch { }
                }
            }
            sending = true;
            long sendAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            pendingSendAt = sendAt;
            SyncBusy();
            var js = new JavaScriptSerializer();
            var payload = new Dictionary<string, object> { { "text", text } };
            if (mode == "steer") payload["mode"] = "steer";
            if (imgPayload.Count > 0) payload["images"] = imgPayload;
            string json = js.Serialize(payload);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string r = Api.Post(Api.PluginBase + "/api/send", json);
                    bool wasQueued = false;
                    bool wasSteered = false;
                    try
                    {
                        var rd = Api.ParseObj(r);
                        if (rd.ContainsKey("queued")) wasQueued = Convert.ToBoolean(rd["queued"]);
                        if (rd.ContainsKey("steered")) wasSteered = Convert.ToBoolean(rd["steered"]);
                    }
                    catch { }
                    Ui.Invoke(this, delegate
                    {
                        sending = false;
                        if (inputBar.Text.Trim() == text)
                        {
                            inputBar.Text = "";
                            if (imgPayload.Count > 0) inputBar.ClearImages();
                        }
                        if (imgPayload.Count > 0)
                        {
                            string echoText = text.Length > 0 ? text : ("[图片 " + imgPayload.Count + " 张]");
                            lock (echoLock)
                            {
                                echoes.Add(new SentEcho { Text = echoText, Imgs = echoImgs, At = DateTime.Now });
                                while (echoes.Count > 20) echoes.RemoveAt(0);
                            }
                        }
                        if (!wasQueued)
                        {
                            // 正常开新一轮：本轮起点记成按下发送的时刻（排队/插话不算新一轮，不重置计时）
                            if (!wasSteered && (runStartAt <= 0 || Math.Abs(runStartAt - sendAt) > 3000)) runStartAt = sendAt;
                            activeRunning = true;
                        }
                        if (pendingSendAt == sendAt) pendingSendAt = 0;
                        if (chat != null)
                        {
                            chat.RunStartMs = runStartAt;
                            chat.Invalidate();
                        }
                        SyncBusy();
                        if (wasSteered) SetStatus("已插话发送");
                    });
                    Thread.Sleep(150);
                    RefreshMessages();
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate { sending = false; SyncBusy(); SetStatus("发送失败"); });
                }
            });
        }

        private void DoStop()
        {
            var js = new JavaScriptSerializer();
            string json = js.Serialize(new Dictionary<string, object>());
            SetStatus("正在中断…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool hit = false;
                    for (int i = 0; i < 4 && !hit; i++)
                    {
                        var r = Api.Post(Api.PluginBase + "/api/abort", json);
                        try { var d = Api.ParseObj(r); hit = d.ContainsKey("aborted") && Convert.ToBoolean(d["aborted"]); } catch { }
                        if (!hit) Thread.Sleep(400);
                    }
                    if (!hit) Ui.Invoke(this, delegate { SetStatus("已连接"); });
                    RefreshMessages();
                }
                catch (Exception)
                {
                    Ui.Invoke(this, delegate { SetStatus("中断失败"); });
                }
            });
        }
    }

    // 网页子页面断线/本体启动时的占位界面：替代 WebView2 自带的浏览器错误页与原始 JSON
    public class WebOfflineView : Control
    {
        public string Title = "正在连接本体…";
        public string Sub = "服务就绪后会自动进入，不用手动刷新";
        private System.Windows.Forms.Timer timer;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        private readonly Font subFont = new Font("Microsoft YaHei UI", 9.5F);

        public WebOfflineView()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 33;
            timer.Tick += delegate { Invalidate(); };
        }

        public void StartAnim() { if (timer != null && !timer.Enabled) timer.Start(); }
        public void StopAnim() { if (timer != null && timer.Enabled) timer.Stop(); }
        public void ApplyTheme() { BackColor = Theme.WinBg; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var b = new SolidBrush(Theme.WinBg)) g.FillRectangle(b, ClientRectangle);
            int cx = ClientSize.Width / 2, cy = ClientSize.Height / 2;
            var mark = new Rectangle(cx - 24, cy - 78, 48, 48);
            if (!Brand.Draw(g, mark))
            {
                using (var p = Ui.RoundRect(mark, 13))
                using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, p);
                using (var p = Ui.RoundRect(mark, 13))
                using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, p);
                using (var p = Ui.Sparkle(new RectangleF(cx - 11, cy - 65, 22, 22)))
                using (var b = new SolidBrush(Theme.AccentInk)) g.FillPath(b, p);
            }
            var ts = TextRenderer.MeasureText(Title, titleFont);
            TextRenderer.DrawText(g, Title, titleFont, new Point(cx - ts.Width / 2, cy - 16), Theme.TextPri, TextFormatFlags.NoPadding);
            // 三个依次浮动的小点
            long now = Ui.NowMs();
            for (int i = 0; i < 3; i++)
            {
                double ph = (now % 1100) / 1100.0 - i * 0.16;
                double bob = Math.Sin(ph * Math.PI * 2.0);
                if (bob < 0) bob = 0;
                float a = (float)(0.32 + 0.68 * bob);
                float r = 2.4f;
                using (var b = new SolidBrush(Color.FromArgb((int)(a * 255f), Theme.AccentInk)))
                    g.FillEllipse(b, cx - 12 + i * 9f, cy + 18 - (float)(3.0 * bob) - r, r * 2f, r * 2f);
            }
            var ss = TextRenderer.MeasureText(Sub, subFont);
            TextRenderer.DrawText(g, Sub, subFont, new Point(cx - ss.Width / 2, cy + 38), Theme.TextTer, TextFormatFlags.NoPadding);
        }
    }

    public class WebPanel : Panel
    {
        // 页面内 hash 跳转（如「切换使用的会话」→ #bindings）时通知宿主同步侧栏选中态
        public event Action<string> NavRouteChanged;
        private WebView2 web;
        private bool ready = false;
        private bool loaded = false;
        private string pendingHash = null;
        // 断线/本体启动中的自动重连：不让 WebView2 露出浏览器错误页或原始 JSON
        private System.Windows.Forms.Timer retryTimer;
        private WebOfflineView offline;
        private bool probing = false;
        private bool navigating = false;
        private long navStartAt = 0;
        private const int RetryMs = 1200;

        private class ShortWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                var r = base.GetWebRequest(address);
                if (r != null) r.Timeout = 2500;
                return r;
            }
        }

        public WebPanel()
        {
            BackColor = Theme.WinBg;
            web = new WebView2();
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = Theme.WinBg;
            Controls.Add(web);
            retryTimer = new System.Windows.Forms.Timer();
            retryTimer.Interval = RetryMs;
            retryTimer.Tick += delegate
            {
                retryTimer.Stop();
                if (!ready) { StartRetry(); return; }
                TryConnect(pendingHash);
            };
            offline = new WebOfflineView();
            offline.Dock = DockStyle.Fill;
            offline.Visible = false;
            Controls.Add(offline);
            web.CoreWebView2InitializationCompleted += delegate(object s, CoreWebView2InitializationCompletedEventArgs e)
            {
                if (!e.IsSuccess) return;
                ready = true;
                try
                {
                    var st = web.CoreWebView2.Settings;
                    st.AreDefaultContextMenusEnabled = false;
                    st.AreDevToolsEnabled = false;
                    st.IsStatusBarEnabled = false;
                    web.CoreWebView2.Profile.PreferredColorScheme = Theme.IsLight ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark;
                }
                catch { }
                ApplyCookie();
                if (pendingHash != null) TryConnect(pendingHash);
            };
            web.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
            {
                if (!e.IsSuccess) { OnNavFailed(); return; }
                string hash = pendingHash;
                try
                {
                    // 检查真正加载的是不是 Halcyon 页面（带 #app 的 desk SPA），而不是错误页或 {"error":...} JSON
                    web.CoreWebView2.ExecuteScriptAsync("(function(){try{return (document.getElementById('app')?'ok':'bad')+'|'+(document.contentType||'')+'|'+(document.body?document.body.innerText.slice(0,160):'');}catch(e){return 'bad|';}})()")
                        .ContinueWith(delegate(Task<string> t)
                        {
                            string raw = (t.Status == TaskStatus.RanToCompletion) ? (t.Result ?? "") : "";
                            string val = "";
                            try { val = new JavaScriptSerializer().Deserialize<string>(raw) ?? ""; } catch { val = raw; }
                            Ui.Invoke(this, delegate { OnNavContent(hash, val); });
                        });
                }
                catch { OnNavFailed(); }
            };
            // 页面里改了访问密码会让旧登录失效：收到 reauth 就用新密码重新登录并刷新当前页
            web.CoreWebView2InitializationCompleted += delegate(object s, CoreWebView2InitializationCompletedEventArgs e)
            {
                if (!e.IsSuccess) return;
                try
                {
                    web.CoreWebView2.WebMessageReceived += delegate(object s2, CoreWebView2WebMessageReceivedEventArgs ev2)
                    {
                        try
                        {
                            string msg = ev2.TryGetWebMessageAsString();
                            if (msg == "reauth")
                            {
                                Api.Login();
                                ApplyCookie();
                                TryConnect(pendingHash ?? "bindings");
                            }
                            else if (msg != null && msg.StartsWith("nav:") && NavRouteChanged != null)
                            {
                                string key = msg.Substring(4);
                                Ui.Invoke(this, delegate { NavRouteChanged(key); });
                            }
                        }
                        catch { }
                    };
                }
                catch { }
            };
            try { web.EnsureCoreWebView2Async(null); } catch { }
        }

        private void ApplyCookie()
        {
            try
            {
                string ck = Api.CookieHeader();
                if (ck == null || !ck.StartsWith("whale=")) return;
                string val = ck.Substring("whale=".Length);
                var cm = web.CoreWebView2.CookieManager;
                var c = cm.CreateCookie("whale", val, "127.0.0.1", "/");
                cm.AddOrUpdateCookie(c);
            }
            catch { }
        }

        // 探测本体是否已就绪：服务没起 / 本体还在启动时返回 false
        private static bool ProbeStatus(string ck)
        {
            using (var wc = new ShortWebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Proxy = null;
                if (!string.IsNullOrEmpty(ck)) wc.Headers[HttpRequestHeader.Cookie] = ck;
                string s = wc.DownloadString(Api.Base + "/api/status");
                if (string.IsNullOrEmpty(s)) return false;
                var d = Api.ParseObj(s);
                if (d == null) return false;
                if (d.ContainsKey("error")) return false; // 本体未就绪：{"error":"本体正在启动，请稍后重试。"}
                // 注意：就绪后的 /api/status 里插件项也会带 error 字段，必须只看顶层 error
                string core = d.ContainsKey("core") && d["core"] is string ? (string)d["core"] : "";
                return core == "running";
            }
        }

        private static bool ProbeReady()
        {
            try
            {
                if (!Api.RefreshConfirmed(false)) return false;
                string ck = Api.CookieHeader();
                try { return ProbeStatus(ck); }
                catch (WebException ex)
                {
                    var r = ex.Response as HttpWebResponse;
                    if (r == null || (int)r.StatusCode != 401) return false;
                }
                // 401：cookie 已过期（本体/服务重启过），重新登录再试一次
                ck = Api.Login();
                if (string.IsNullOrEmpty(ck)) return false;
                return ProbeStatus(ck);
            }
            catch { return false; }
        }

        private void TryConnect(string hash)
        {
            if (hash == null || !ready) return;
            if (probing) { StartRetry(); return; }
            if (navigating)
            {
                // 导航迟迟没有完成（WebView2 偶尔不触发 NavigationCompleted）：超时后重新探测并导航
                if (unchecked(Environment.TickCount - navStartAt) < 5000) { StartRetry(); return; }
                navigating = false;
            }
            probing = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = ProbeReady();
                Ui.Invoke(this, delegate
                {
                    probing = false;
                    string cur = pendingHash;
                    if (cur == null) return;
                    if (ok) { DoNavigate(cur); return; }
                    loaded = false;
                    ShowOffline();
                    StartRetry();
                });
            });
        }

        private void StartRetry()
        {
            if (retryTimer != null && !retryTimer.Enabled) retryTimer.Start();
        }

        private void DoNavigate(string hash)
        {
            if (!ready) return;
            try { ApplyCookie(); } catch { }
            try
            {
                loaded = false;
                navigating = true;
                navStartAt = Environment.TickCount;
                string baseUrl = Api.Base + "/plugins/whalelife-console/desk";
                string url = baseUrl + "#" + hash;
                string cur = "";
                try { cur = web.CoreWebView2.Source ?? ""; } catch { }
                // WebView2 对同文档只改 hash 的 Navigate 不会触发 NavigationStarting/NavigationCompleted，
                // 断线重连/离线恢复时需要真正重新加载页面，加一次性参数强制走完整导航
                if (cur.StartsWith(baseUrl, StringComparison.OrdinalIgnoreCase))
                    url = baseUrl + "?r=" + Environment.TickCount + "#" + hash;
                web.CoreWebView2.Navigate(url);
            }
            catch
            {
                navigating = false;
                ShowOffline();
                StartRetry();
            }
        }

        private void ShowOffline()
        {
            if (offline == null) return;
            if (!offline.Visible)
            {
                offline.Bounds = ClientRectangle;
                offline.Visible = true;
                offline.BringToFront();
            }
            offline.StartAnim();
        }

        private void HideOffline()
        {
            if (offline == null) return;
            offline.Visible = false;
            offline.StopAnim();
        }

        private void OnNavFailed()
        {
            loaded = false;
            navigating = false;
            ShowOffline();
            StartRetry();
        }

        private void OnNavContent(string hash, string val)
        {
            if (pendingHash != hash) return;
            navigating = false;
            if (val != null && val.StartsWith("ok|"))
            {
                loaded = true;
                if (retryTimer != null) retryTimer.Stop();
                HideOffline();
                ApplyPageTheme();
                return;
            }
            loaded = false;
            ShowOffline();
            StartRetry();
        }

        public void ShowRoute(string hash)
        {
            pendingHash = hash;
            if (!ready)
            {
                if (offline != null && !offline.Visible) ShowOffline();
                return;
            }
            if (!loaded)
            {
                if (offline != null && !offline.Visible) ShowOffline();
                TryConnect(hash);
                return;
            }
            // 已加载过：先探测服务是否还在，避免页内跳到断线状态（与重连共用 probing，避免并发探测结果打架）
            if (probing) { StartRetry(); return; }
            probing = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = ProbeReady();
                Ui.Invoke(this, delegate
                {
                    probing = false;
                    if (pendingHash != hash) return;
                    if (!ok)
                    {
                        loaded = false;
                        ShowOffline();
                        StartRetry();
                        return;
                    }
                    // 探测期间页面可能已被并发的失败流程切到离线状态：走完整的探测+导航恢复
                    if (!loaded) { TryConnect(pendingHash); return; }
                    // ProbeReady 可能刚刚因 401 重新登录过，必须把新 cookie 同步进 WebView2
                    try { ApplyCookie(); } catch { }
                    try
                    {
                        string js = "(function(){var h='" + hash + "'; if(location.hash!=='#'+h){location.hash=h;} else if(window.__refresh){window.__refresh();}})()";
                        web.CoreWebView2.ExecuteScriptAsync(js);
                        ApplyPageTheme();
                    }
                    catch
                    {
                        loaded = false;
                        ShowOffline();
                        StartRetry();
                    }
                });
            });
        }

        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            try { web.DefaultBackgroundColor = Theme.WinBg; } catch { }
            if (offline != null) offline.ApplyTheme();
            if (!ready) return;
            try { web.CoreWebView2.Profile.PreferredColorScheme = Theme.IsLight ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Dark; } catch { }
            ApplyPageTheme();
        }

        // 给 Halcyon 控制台页面注入主题色（页面用 CSS 变量控制配色）
        private void ApplyPageTheme()
        {
            if (!ready || !loaded) return;
            try
            {
                bool light = Theme.IsLight;
                Color a = Theme.Accent, a2 = Theme.AccentHover, ink = Theme.AccentInk;
                // 一律用原值加透明度，深浅两套主题各一组透明度，不再另算变体色
                Color soft = light ? Theme.WithAlphaPub(a, 0.12f) : Theme.WithAlphaPub(a, 0.18f);
                Color softLine = light ? Theme.WithAlphaPub(a, 0.32f) : Theme.WithAlphaPub(a, 0.40f);
                Color softHover = light ? Theme.WithAlphaPub(a, 0.20f) : Theme.WithAlphaPub(a, 0.30f);
                Color softText = ink;
                string hs = Theme.Hex(a), hs2 = Theme.Rgba(a2), hink = Theme.Hex(ink);
                string hsoft = Theme.Rgba(soft), hsoftLine = Theme.Rgba(softLine), hsoftHover = Theme.Rgba(softHover), hsoftText = Theme.Hex(softText);
                string f1 = "rgba(" + a.R + "," + a.G + "," + a.B + ",.16)";
                string f2 = "rgba(" + a.R + "," + a.G + "," + a.B + ",.25)";
                string ink14 = "rgba(" + ink.R + "," + ink.G + "," + ink.B + ",.14)";
                string exKs = "'--well','--well2','--elev','--elev-hover','--elev2','--inset','--stream','--pre','--logo-fg','--text-soft','--time-fg','--log-fg','--line-hover','--thumb','--thumb-hover'";
                string js;
                if (light)
                {
                    js = "(function(){var r=document.documentElement,s=r.style;"
                        + "var ex=[" + exKs + "]; for(var i=0;i<ex.length;i++){s.removeProperty(ex[i]);}"
                        + "var v={'--bg':'#f6f6f7','--side':'#f1f1f3','--card':'#ffffff','--card2':'#f4f4f5',"
                        + "'--line':'#e8e8ea','--line2':'#f0f0f2','--text':'#1f1f23','--muted':'#66666d','--dim':'#94949b',"
                        + "'--accent':'" + hs + "','--accent2':'" + hs2 + "','--accent-ink':'" + hink + "','--soft':'" + hsoft + "','--soft-line':'" + hsoftLine + "',"
                        + "'--input':'#ffffff','--inputline':'#dedee1','--green':'#2ea064','--green-bg':'#e8f6ee','--green-line':'#bfe3cf',"
                        + "'--red':'#d65050','--red-bg':'#fdecec','--red-line':'#f3c4c4','--amber':'#c48a1e','--amber-bg':'#fbf3e2','--amber-line':'#ead6a8'};"
                        + "for(var k in v){s.setProperty(k,v[k]);} r.setAttribute('data-theme','light'); r.setAttribute('data-skin','light');"
                        + "var st=document.getElementById('halcyon-theme'); if(!st){st=document.createElement('style');st.id='halcyon-theme';document.head.appendChild(st);}"
                        + "st.textContent='html{color-scheme:light}"
                        + "::-webkit-scrollbar-thumb{background:#cbcbd0!important;border-color:#fff!important}"
                        + "::-webkit-scrollbar-thumb:hover{background:#a6a6ac!important}"
                        + ".seg{background:#eeeef0!important}.seg button:hover{background:#e2e2e5!important}"
                        + ".btn{background:#f4f4f5!important;border-color:#dedee1!important}"
                        + ".btn:hover{background:#ececee!important;border-color:#cfcfd3!important}"
                        + ".btn.primary{background:" + hs + "!important;border-color:" + hs + "!important;color:" + Theme.Hex(Theme.OnAccent) + "!important}"
                        + ".btn.primary:hover{background:" + hs2 + "!important;border-color:" + hs2 + "!important}"
                        + ".btn.tonal{background:" + hsoft + "!important;border-color:transparent!important;color:" + hink + "!important}"
                        + ".btn.tonal:hover{background:" + hsoftHover + "!important}"
                        + ".btn.danger:hover{background:#f9dede!important}"
                        + ".btn.link{background:transparent!important;border-color:transparent!important;color:" + hink + "!important}"
                        + ".btn.link:hover{color:" + hink + "!important}"
                        + ".plugin-acts .btn{background:transparent!important;border-color:#dedee1!important;color:#66666d!important}"
                        + ".plugin-acts .btn:hover{background:#ececee!important;border-color:#cfcfd3!important;color:#1f1f23!important}"
                        + ".plugin-acts .btn.on{background:transparent!important;border-color:" + hs + "!important;color:" + hink + "!important}"
                        + ".plugin-acts .btn.on:hover{background:" + hsoft + "!important;border-color:" + hs2 + "!important}"
                        + ".plugin-acts .btn.off,.plugin-acts .btn.tonal{background:" + hsoft + "!important;border-color:transparent!important;color:" + hink + "!important}"
                        + ".plugin-acts .btn.off:hover,.plugin-acts .btn.tonal:hover{background:" + hsoftHover + "!important}"
                        + ".plugin-acts .btn.danger{background:transparent!important;border-color:#d65050!important;color:#d65050!important}"
                        + ".plugin-acts .btn.danger:hover{background:#f9dede!important;border-color:#d65050!important;color:#d65050!important;filter:none!important}"
                        + ".badge{background:#eeeef0!important;color:#66666d!important;border-color:transparent!important}"
                        + ".badge.green{background:#e8f6ee!important;color:#2e9e63!important;border-color:transparent!important}"
                        + ".badge.amber{background:#fbf3e2!important;color:#c48a1e!important;border-color:transparent!important}"
                        + ".badge.red{background:#fdecec!important;color:#d65050!important;border-color:transparent!important}"
                        + "select option{background:#ffffff!important}"
                        + "input[type=checkbox]{border-color:#cfcfd3!important}"
                        + "input:focus,select:focus,textarea:focus{border-color:" + hs + "!important;box-shadow:0 0 0 3px " + f1 + "!important}"
                        + "input[type=checkbox]:focus-visible{box-shadow:0 0 0 3px " + f2 + "!important}"
                        + ".seg button.on .cnt{color:" + hink + "!important;background:" + ink14 + "!important}"
                        + ".pitem.on,.mconn-item.on{background:" + hsoft + "!important;border-color:" + hsoftLine + "!important}"
                        + ".pitem.on small,.mconn-item.on small{color:" + hink + "!important}"
                        + ".pitem.on .pdot{background:" + hs + "!important}"
                        + ".mmodel-item.on{border-color:" + hsoftLine + "!important;background:" + hsoft + "!important}"
                        + ".mtpl-item:hover{border-color:" + hsoftLine + "!important;background:" + hsoft + "!important}"
                        + ".hs-icon.hot{color:" + hink + "!important;background:" + hsoft + "!important;border-color:" + hsoftLine + "!important}"
                        + ".toast{background:#ffffff!important;border-color:#dedee1!important;color:#1f1f23!important;box-shadow:0 10px 30px rgba(0,0,0,.12)!important}"
                        + ".mconn-logo,.pc-logo{background:#f4f4f5!important;color:#66666d!important}"
                        + ".mconn-item.on .mconn-logo{background:" + hsoft + "!important;border-color:" + hsoftLine + "!important;color:" + hink + "!important}"
                        + ".pitem:hover,.mconn-item:hover{background:#f0f0f2!important}"
                        + ".mmnote,.mmodel-item,.mtpl-item{background:#f7f7f8!important}"
                        + ".plugin-card.child{background:#f7f7f8!important}"
                        + ".pg-id{background:#f4f4f5!important}';"
                        + "if(window.__wlApplyTheme){try{window.__wlApplyTheme();}catch(e){}}"
                        + "})()";
                }
                else
                {
                    // 默认外观沿用页面 :root 的原有蓝灰；深色外观注入去色偏的中性炭黑整套变量
                    bool isDark = Theme.Current == "dark";
                    string baseVars = isDark
                        ? "'--bg':'#151516','--side':'#1a1a1c','--card':'#1d1d1f','--card2':'#242426','--line':'rgba(255,255,255,.06)','--line2':'rgba(255,255,255,.045)','--text':'#f1f1f2','--muted':'#a0a0a6','--dim':'#6f6f76','--input':'#18181a','--inputline':'rgba(255,255,255,.09)',"
                            + "'--well':'#18181a','--well2':'#18181a','--elev':'#242426','--elev-hover':'#2c2c2e','--elev2':'#242426','--inset':'#19191b','--stream':'#18181a','--pre':'#151516','--logo-fg':'#a6a6ad','--text-soft':'#c9c9ce','--time-fg':'#8b8b91','--log-fg':'#e2e2e5','--line-hover':'rgba(255,255,255,.14)','--thumb':'#3a3a3d','--thumb-hover':'#5a5a60'"
                        : "";
                    js = "(function(){var r=document.documentElement,s=r.style;"
                        + "var ks=['--bg','--side','--card','--card2','--line','--line2','--text','--muted','--dim','--accent','--accent2','--accent-ink','--soft','--soft-line','--input','--inputline','--green','--green-bg','--green-line','--red','--red-bg','--red-line','--amber','--amber-bg','--amber-line'," + exKs + "];"
                        + "for(var i=0;i<ks.length;i++){s.removeProperty(ks[i]);} r.removeAttribute('data-theme'); r.setAttribute('data-skin'," + (isDark ? "'dark'" : "'default'") + ");"
                        + "var v={" + (baseVars.Length > 0 ? baseVars + "," : "") + "'--accent':'" + hs + "','--accent2':'" + hs2 + "','--accent-ink':'" + hink + "','--soft':'" + hsoft + "','--soft-line':'" + hsoftLine + "'};"
                        + "for(var k in v){s.setProperty(k,v[k]);}"
                        + "var st=document.getElementById('halcyon-theme'); if(!st){st=document.createElement('style');st.id='halcyon-theme';document.head.appendChild(st);}"
                        + "st.textContent='html{color-scheme:dark}"
                        + ".seg button.on .cnt{color:" + hink + "!important;background:" + ink14 + "!important}"
                        + ".btn.tonal:hover{background:" + hsoftHover + "!important}"
                        + ".btn.link:hover{color:" + hsoftText + "!important}"
                        + ".pitem.on small,.mconn-item.on small{color:" + hsoftText + "!important}"
                        + ".mconn-item.on .mconn-logo{background:" + hsoft + "!important;border-color:" + hsoftLine + "!important;color:" + hink + "!important}"
                        + ".pitem.on .pdot{background:" + hs + "!important}"
                        + "input:focus,select:focus,textarea:focus{border-color:" + hs + "!important;box-shadow:0 0 0 3px " + f1 + "!important}"
                        + "input[type=checkbox]:focus-visible{box-shadow:0 0 0 3px " + f2 + "!important}';"
                        + "if(window.__wlApplyTheme){try{window.__wlApplyTheme();}catch(e){}}"
                        + "})()";
                }
                web.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }
    }

    // 启动锁屏：网页端设置了访问密码时，桌面端启动先上锁，输入同一个密码解锁；没有密码就不出现
    public class LockPanel : Panel
    {
        public event EventHandler Unlocked;
        private readonly TextBox box;
        private bool busy = false;
        private string err = "";
        private Rectangle cardRect, inputRect, btnRect;
        private bool btnHover = false, btnDown = false, boxFocus = false;
        // 解锁按钮的点击涟漪（参考 ui-moments 的 Ripple Pad）
        private float ripT = -1f;
        private PointF ripPos = PointF.Empty;
        private long ripTick = 0;
        private System.Windows.Forms.Timer ripTimer;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
        private readonly Font subFont = new Font("Microsoft YaHei UI", 9.5F);
        private readonly Font btnFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        private readonly Font errFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font inputFont = new Font("Microsoft YaHei UI", 11F);

        public LockPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.WinBg;
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.InputBg;
            box.ForeColor = Theme.TextPri;
            box.Font = inputFont;
            box.UseSystemPasswordChar = true;
            box.ShortcutsEnabled = true;
            box.GotFocus += delegate { boxFocus = true; Invalidate(); };
            box.LostFocus += delegate { boxFocus = false; Invalidate(); };
            box.TextChanged += delegate { if (err.Length > 0) { err = ""; Invalidate(); } };
            box.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; TryUnlock(); }
            };
            Controls.Add(box);
            ripTimer = new System.Windows.Forms.Timer();
            ripTimer.Interval = 15;
            ripTimer.Tick += delegate { StepRipple(); };
        }

        private void StartRipple(Point p)
        {
            ripPos = new PointF(p.X, p.Y);
            ripT = 0f;
            ripTick = Ui.NowMs();
            if (ripTimer != null) ripTimer.Start();
        }

        private void StepRipple()
        {
            if (ripT < 0f) { ripTimer.Stop(); return; }
            long now = Ui.NowMs();
            float dt = (now - ripTick) / 1000f;
            ripTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            ripT += dt / 0.55f;
            if (ripT >= 1f) { ripT = -1f; ripTimer.Stop(); }
            Invalidate();
        }

        private void DrawBtnRipple(Graphics g)
        {
            if (ripT < 0f || ripT >= 1f) return;
            var state = g.Save();
            try
            {
                using (var clip = Ui.RoundRect(btnRect, 10)) g.SetClip(clip, CombineMode.Intersect);
                float maxR = (float)Math.Sqrt(btnRect.Width * btnRect.Width + btnRect.Height * btnRect.Height) * 0.62f;
                for (int k = 0; k < 2; k++)
                {
                    float p = ripT - k * 0.16f;
                    if (p <= 0f || p >= 1f) continue;
                    float r = 3f + maxR * Ui.EaseOutCubic(p);
                    int a = (int)(120f * (1f - p) * (1f - p));
                    if (a <= 2) continue;
                    using (var pen = new Pen(Color.FromArgb(a, Theme.OnAccent), 1.6f))
                        g.DrawEllipse(pen, ripPos.X - r, ripPos.Y - r, r * 2f, r * 2f);
                }
            }
            finally { g.Restore(state); }
        }

        public void Reset() { box.Text = ""; err = ""; busy = false; btnDown = false; btnHover = false; Invalidate(); }

        public void ApplyTheme()
        {
            BackColor = Theme.WinBg;
            box.BackColor = Theme.InputBg;
            box.ForeColor = Theme.TextPri;
            Invalidate();
        }

        public void FocusInput()
        {
            try { box.Focus(); box.SelectAll(); } catch { }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int cw = 400, ch = 300;
            int cx = Math.Max(0, (Width - cw) / 2), cy = Math.Max(0, (Height - ch) / 2 - 16);
            cardRect = new Rectangle(cx, cy, cw, ch);
            inputRect = new Rectangle(cardRect.X + 40, cardRect.Y + 152, cw - 80, 42);
            btnRect = new Rectangle(cardRect.X + 40, cardRect.Y + 208, cw - 80, 40);
            int bh = box.PreferredHeight;
            box.Bounds = new Rectangle(inputRect.X + 14, inputRect.Y + Math.Max(0, (inputRect.Height - bh) / 2), inputRect.Width - 28, bh);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Theme.WinBg)) g.FillRectangle(bg, ClientRectangle);

            using (var p = Ui.RoundRect(cardRect, 18))
            using (var b = new SolidBrush(Theme.CardBg)) g.FillPath(b, p);
            using (var p = Ui.RoundRect(cardRect, 18))
            using (var pen = new Pen(Theme.CardBorder, 1f)) g.DrawPath(pen, p);

            // 锁图标
            int ix = cardRect.X + cardRect.Width / 2, iy = cardRect.Y + 46;
            using (var pen = new Pen(Theme.AccentInk, 1.8f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawArc(pen, ix - 9, iy - 18, 18, 22, 180, 180);
                g.DrawLine(pen, ix - 9, iy - 7, ix - 9, iy + 1);
                g.DrawLine(pen, ix + 9, iy - 7, ix + 9, iy + 1);
            }
            using (var p = Ui.RoundRect(new Rectangle(ix - 13, iy, 26, 19), 5))
            using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            using (var b = new SolidBrush(Theme.OnAccent)) g.FillEllipse(b, ix - 2, iy + 5, 4, 4);

            TextRenderer.DrawText(g, "Halcyon 已锁定", titleFont, new Rectangle(cardRect.X, cardRect.Y + 76, cardRect.Width, 30), Theme.TextPri,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "请输入访问密码解锁", subFont, new Rectangle(cardRect.X, cardRect.Y + 110, cardRect.Width, 22), Theme.TextSec,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            using (var p = Ui.RoundRect(inputRect, 10))
            using (var b = new SolidBrush(Theme.InputBg)) g.FillPath(b, p);
            using (var p = Ui.RoundRect(inputRect, 10))
            using (var pen = new Pen(boxFocus ? Theme.Accent : Theme.InputLine, boxFocus ? 1.4f : 1f)) g.DrawPath(pen, p);

            Color bc = busy ? Theme.BtnBusyBg : (btnDown ? Theme.AccentDown : (btnHover ? Theme.AccentHover : Theme.Accent));
            using (var p = Ui.RoundRect(btnRect, 10))
            using (var b = new SolidBrush(bc)) g.FillPath(b, p);
            DrawBtnRipple(g);
            TextRenderer.DrawText(g, busy ? "验证中…" : "解锁", btnFont, btnRect, Theme.OnAccent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (err.Length > 0)
                TextRenderer.DrawText(g, err, errFont, new Rectangle(cardRect.X, btnRect.Bottom + 8, cardRect.Width, 20), Theme.ErrorText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void TryUnlock()
        {
            if (busy) return;
            string pw = box.Text ?? "";
            if (pw.Length == 0)
            {
                err = "请输入访问密码";
                Invalidate();
                try { box.Focus(); } catch { }
                return;
            }
            busy = true; err = ""; btnDown = false;
            Invalidate();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false; string fail = "";
                try { ok = Api.TryLogin(pw); }
                catch { fail = "连接 WhaleLife 服务失败，请稍后重试"; }
                Ui.Invoke(this, delegate
                {
                    busy = false;
                    if (ok)
                    {
                        box.Text = "";
                        if (Unlocked != null) Unlocked(this, EventArgs.Empty);
                    }
                    else
                    {
                        err = fail.Length > 0 ? fail : "密码不正确，请重试";
                        box.SelectAll();
                        try { box.Focus(); } catch { }
                        Invalidate();
                    }
                });
            });
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = !busy && btnRect.Contains(e.Location);
            if (h != btnHover) { btnHover = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (btnHover || btnDown) { btnHover = false; btnDown = false; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (!busy && btnRect.Contains(e.Location)) { btnDown = true; StartRipple(e.Location); Invalidate(); }
            else FocusInput();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (btnDown)
            {
                btnDown = false;
                Invalidate();
                if (btnRect.Contains(e.Location)) TryUnlock();
            }
        }
    }

    // 无边框窗口的缩放热区：用与相邻区域同色的小条盖在窗口边缘（看上去和背景融为一体），
    // 按下后把消息交给系统原生缩放（WM_NCLBUTTONDOWN），左/右/底边和底部两角都能拖动改大小
    public class ResizeEdge : Control
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public int HitCode;
        public ResizeEdge(Cursor cursor, int hit)
        {
            HitCode = hit;
            Cursor = cursor;
            TabStop = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            using (var b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Form f = FindForm();
            if (f == null || f.WindowState != FormWindowState.Normal) return;
            ReleaseCapture();
            SendMessage(f.Handle, WM_NCLBUTTONDOWN, (IntPtr)HitCode, IntPtr.Zero);
        }
    }

    public class MainForm : Form
    {
        private const int TitleH = 46;
        private const int SideW = 208;

        private const int WM_NCHITTEST = 0x0084;
        private const int WM_GETMINMAXINFO = 0x0024;
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly Font logoFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
        private readonly Font subLogoFont = new Font("Microsoft YaHei UI", 8F);

        private Panel sidebar;
        private NavBar nav;
        private Panel contentHost;
        private ChatPage chatPage;
        private WebPanel webPage;
        private PluginsPage pluginsPage;
        private SettingsPage settingsPage;
        private LockPanel lockPanel;
        private bool locked = false;
        private string currentKey = "chat";
        private System.Windows.Forms.Timer timer;

        private int hoverBtn = -1;
        private Rectangle btnMin, btnMax, btnClose;
        private Rectangle btnToggle;
        // 标题栏 WhaleLife 启停按钮：未运行时“启动WhaleLife”，运行时变“停止WhaleLife”
        private Rectangle btnTrunk;
        private bool hoverTrunk = false;
        private string trunkFeedback = null;
        private bool trunkFeedbackOk = true;
        private long trunkFeedbackAt = 0;
        private readonly Font trunkFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        private float trunkHoverT = 0f, trunkHoverTarget = 0f, trunkPressT = 0f;
        private long trunkTick = 0;
        private System.Windows.Forms.Timer trunkAnimTimer;
        private System.Windows.Forms.Timer trunkPollTimer;
        private bool trunkRunning = false;
        private bool trunkStarting = false;
        private long trunkStartAt = 0;
        private bool trunkStopping = false;
        private bool trunkForceKilled = false;
        private long trunkStopAt = 0;
        private bool trunkStateProbing = false;
        private bool hoverToggle = false;
        private bool sidebarOpen = true;
        // 侧边栏开合按钮动效：图标旋转/填充淡出、悬停底色淡入、按压回弹
        private float toggleAnim = 0f, toggleTarget = 0f;
        private float toggleHoverT = 0f, toggleHoverTarget = 0f;
        private float togglePressT = 0f;
        private bool toggleHoverSuppress = false;
        private long toggleTick = 0;
        private System.Windows.Forms.Timer toggleTimer;
        private ResizeEdge rzLeft, rzRight, rzBottom, rzBL, rzBR;
        private NotifyIcon trayIcon;
        private TrayMenuForm trayMenu;
        private bool reallyExit = false;

        public MainForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            Text = "Halcyon";
            try
            {
                // 任务栏按钮与悬浮预览的图标来自窗口 ICON，默认是 WinForms 小方块，这里换成品牌图标
                string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "brand", "halcyon-exe.ico");
                if (File.Exists(ico)) Icon = new Icon(ico);
                else Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }
            Font = new Font("Microsoft YaHei UI", 9.5F);
            BackColor = Theme.WinBg;
            ForeColor = Theme.TextPri;
            ClientSize = new Size(1180, 760);
            MinimumSize = new Size(900, 580);
            StartPosition = FormStartPosition.CenterScreen;
            Padding = new Padding(0, TitleH, 0, 0);
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = SideW;
            sidebar.BackColor = Theme.SideBg;

            nav = new NavBar();
            nav.Dock = DockStyle.Fill;
            nav.SetItems(new string[] { "bindings", "models", "logs", "plugins", "persona", "chat", "settings" },
                         new string[] { "使用配置", "模型服务", "运行日志", "插件管理", "人格记忆", "对话", "设置" });
            currentKey = SettingsPage.LoadStartPage();
            nav.Select(currentKey, false);
            nav.SelectedChanged += delegate(string key) { ShowPage(key); };
            sidebar.Controls.Add(nav);

            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.WinBg;

            chatPage = new ChatPage();
            chatPage.Dock = DockStyle.Fill;

            webPage = new WebPanel();
            webPage.Dock = DockStyle.Fill;
            webPage.Visible = false;
            // 页面内跳转（如「切换使用的会话」→ 使用配置）只同步侧栏选中态，不重复 ShowRoute
            webPage.NavRouteChanged += delegate(string key)
            {
                if (key != "bindings" && key != "models" && key != "logs" && key != "plugins" && key != "persona") return;
                currentKey = key;
                if (nav != null) nav.Select(key, false);
            };

            pluginsPage = new PluginsPage();
            pluginsPage.Dock = DockStyle.Fill;
            pluginsPage.Visible = false;

            settingsPage = new SettingsPage();
            settingsPage.Visible = false;
            settingsPage.ModeChanged += delegate(string m) { chatPage.chat.SetDsh(m == "dsh"); };
            settingsPage.PresentationChanged += delegate { ApplyPresentation(); };
            settingsPage.SegChanged += delegate { chatPage.ApplySeg(settingsPage.SegMaxLength, settingsPage.SegRegex, settingsPage.SegCleanup, settingsPage.SegEnabled); };
            settingsPage.FontSizeChanged += delegate { chatPage.chat.SetFontSize(settingsPage.FontSize); };
            settingsPage.MessageFontChanged += delegate(string fam) { chatPage.chat.SetMessageFont(fam); };
            settingsPage.OverrideDshAiFontChanged += delegate(bool on) { chatPage.chat.SetOverrideDshAiFont(on); };
            settingsPage.BusyEnterChanged += delegate(string v) { chatPage.SetBusyEnter(v); };
            // 关于页「前往插件商店」：先关设置浮层，再切到插件管理页并同步侧栏选中态
            settingsPage.NavigateRequested += delegate(string key)
            {
                if (key != "plugins" && key != "bindings" && key != "models" && key != "logs" && key != "persona" && key != "chat") return;
                settingsPage.CloseOverlay();
                if (nav != null) nav.Select(key, false);
                ShowPage(key);
            };

            contentHost.Controls.Add(chatPage);
            contentHost.Controls.Add(webPage);
            contentHost.Controls.Add(pluginsPage);

            chatPage.chat.SetPresentation(settingsPage.TranscriptView, settingsPage.CollapseTiming, settingsPage.FoldedReplies);
            chatPage.chat.SetMessageFont(settingsPage.MessageFont);
            chatPage.chat.SetFontSize(settingsPage.FontSize);
            chatPage.chat.SetOverrideDshAiFont(SettingsPage.LoadOverrideDshAiFont());
            chatPage.chat.SetDsh(SettingsPage.LoadMode() == "dsh");
            chatPage.SetBusyEnter(settingsPage.BusyEnter);
            chatPage.ApplySeg(settingsPage.SegMaxLength, settingsPage.SegRegex, settingsPage.SegCleanup, settingsPage.SegEnabled);
            chatPage.Visible = currentKey == "chat";
            webPage.Visible = IsWebKey(currentKey);

            Controls.Add(contentHost);
            Controls.Add(sidebar);

            lockPanel = new LockPanel();
            lockPanel.Visible = false;
            lockPanel.Unlocked += delegate { UnlockApp(); };
            Controls.Add(lockPanel);

            // 缩放热区：放在最上层，盖住内容边缘也能拖动窗口边框
            rzLeft = new ResizeEdge(Cursors.SizeWE, HTLEFT);
            rzRight = new ResizeEdge(Cursors.SizeWE, HTRIGHT);
            rzBottom = new ResizeEdge(Cursors.SizeNS, HTBOTTOM);
            rzBL = new ResizeEdge(Cursors.SizeNWSE, HTBOTTOMLEFT);
            rzBR = new ResizeEdge(Cursors.SizeNESW, HTBOTTOMRIGHT);
            Controls.Add(rzLeft);
            Controls.Add(rzRight);
            Controls.Add(rzBottom);
            Controls.Add(rzBL);
            Controls.Add(rzBR);
            // 设置是悬浮窗，盖在整个主界面（含侧边栏）上方，不占用主内容页。
            Controls.Add(settingsPage);

            sidebarOpen = SettingsPage.LoadSidebar();
            sidebar.Visible = sidebarOpen;
            sidebar.Width = sidebarOpen ? SideW : 0;
            toggleAnim = toggleTarget = sidebarOpen ? 0f : 1f;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 250;
            timer.Tick += delegate
            {
                if (chatPage.Visible) chatPage.Tick();
                // 用光标实际位置校准悬停态，避免鼠标移出后按钮底色残留成“阴影”；只负责熄灭，不主动点亮
                try
                {
                    bool raw = Form.ActiveForm == this && btnToggle.Contains(PointToClient(Cursor.Position));
                    if (!raw) toggleHoverSuppress = false;
                    bool ht = raw && !toggleHoverSuppress;
                    if (!ht && hoverToggle)
                    {
                        hoverToggle = false;
                        toggleHoverTarget = 0f;
                        toggleTick = Ui.NowMs();
                        toggleTimer.Start();
                    }
                }
                catch { }
            };
            toggleTimer = new System.Windows.Forms.Timer();
            toggleTimer.Interval = 15;
            toggleTimer.Tick += delegate { StepToggleAnim(); };
            trunkAnimTimer = new System.Windows.Forms.Timer();
            trunkAnimTimer.Interval = 15;
            trunkAnimTimer.Tick += delegate { StepTrunkAnim(); };
            trunkPollTimer = new System.Windows.Forms.Timer();
            trunkPollTimer.Interval = 900;
            trunkPollTimer.Tick += delegate { StepTrunkPoll(); };

            LayoutButtons();
            LayoutResizeZones();
            Theme.Changed += delegate { ApplyThemeAll(); };
            try
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanged += delegate(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e)
                {
                    if (Theme.Preference != "system") return;
                    Ui.Invoke(this, delegate { Theme.Apply("system", false); });
                };
            }
            catch { }
            // 网页端设置了访问密码时，桌面端启动默认上锁（确认连的就是本实例才上锁）
            if (Api.HasWebPassword() && Api.RefreshConfirmed(true)) LockApp();
        }

        private void ApplyThemeAll()
        {
            BackColor = Theme.WinBg;
            ForeColor = Theme.TextPri;
            if (sidebar != null) sidebar.BackColor = Theme.SideBg;
            if (nav != null) { nav.BackColor = Theme.SideBg; nav.Invalidate(); }
            if (contentHost != null) contentHost.BackColor = Theme.WinBg;
            if (chatPage != null) chatPage.ApplyTheme();
            if (webPage != null) webPage.ApplyTheme();
            if (lockPanel != null) lockPanel.ApplyTheme();
            if (settingsPage != null) settingsPage.ApplyTheme();
            LayoutResizeZones();
            Invalidate(true);
        }

        // 把左/右/底边和底部两角的缩放热区贴到窗口边缘（最大化时隐藏，恢复普通窗口时显示）
        private void LayoutResizeZones()
        {
            if (rzLeft == null) return;
            bool normal = WindowState == FormWindowState.Normal;
            rzLeft.Visible = normal;
            rzRight.Visible = normal;
            rzBottom.Visible = normal;
            rzBL.Visible = normal;
            rzBR.Visible = normal;
            if (!normal) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 80 || h < 80) return;
            const int e = 5;   // 边热区厚度
            const int c = 9;   // 底部圆角热区边长
            // 热区颜色和它盖住的区域一致，看不出来：左侧是侧边栏（锁定/收起时为窗口底色），其余是窗口底色
            Color leftBg = (sidebarOpen && sidebar != null && sidebar.Visible && !locked) ? Theme.SideBg : Theme.WinBg;
            rzLeft.BackColor = leftBg;
            rzBL.BackColor = leftBg;
            rzRight.BackColor = Theme.WinBg;
            rzBottom.BackColor = Theme.WinBg;
            rzBR.BackColor = Theme.WinBg;
            rzLeft.Bounds = new Rectangle(0, e, e, Math.Max(0, h - e - c));
            rzRight.Bounds = new Rectangle(w - e, e, e, Math.Max(0, h - e - c));
            rzBottom.Bounds = new Rectangle(c, h - e, Math.Max(0, w - c * 2), e);
            rzBL.Bounds = new Rectangle(0, h - c, c, c);
            rzBR.Bounds = new Rectangle(w - c, h - c, c, c);
            rzLeft.BringToFront();
            rzRight.BringToFront();
            rzBottom.BringToFront();
            rzBL.BringToFront();
            rzBR.BringToFront();
            if (settingsPage != null && settingsPage.Visible) settingsPage.BringToFront();
        }

        private void LockApp()
        {
            locked = true;
            if (settingsPage != null && settingsPage.Visible) settingsPage.CloseOverlay();
            lockPanel.Bounds = new Rectangle(0, TitleH, ClientSize.Width, Math.Max(0, ClientSize.Height - TitleH));
            lockPanel.Reset();
            lockPanel.Visible = true;
            lockPanel.BringToFront();
            LayoutResizeZones();
            lockPanel.FocusInput();
        }

        private void UnlockApp()
        {
            locked = false;
            lockPanel.Visible = false;
            ShowPage(currentKey);
            LayoutResizeZones();
            Invalidate();
        }

        private static bool IsWebKey(string key)
        {
            return key == "bindings" || key == "models" || key == "logs" || key == "plugins" || key == "persona";
        }

        private void ShowPage(string key)
        {
            if (key == "settings")
            {
                // 设置不再切换主页面，而是打开悬浮窗；侧边栏保持原来的页面选中状态。
                if (nav != null) nav.Select(currentKey);
                OpenSettings();
                return;
            }
            currentKey = key;
            chatPage.Visible = key == "chat";
            webPage.Visible = IsWebKey(key);
            pluginsPage.Visible = false;
            if (key == "chat") chatPage.Activate();
            else if (key == "bindings") webPage.ShowRoute("bindings");
            else if (key == "models") webPage.ShowRoute("models");
            else if (key == "logs") webPage.ShowRoute("logs");
            else if (key == "persona") webPage.ShowRoute("personas");
            else if (key == "plugins") webPage.ShowRoute("plugins");
        }

        private void ApplyPresentation()
        {
            if (settingsPage == null || chatPage == null || chatPage.chat == null) return;
            chatPage.chat.SetPresentation(settingsPage.TranscriptView, settingsPage.CollapseTiming, settingsPage.FoldedReplies);
        }

        private void OpenSettings()
        {
            if (locked || settingsPage == null) return;
            if (settingsPage.Visible)
            {
                settingsPage.BringToFront();
                settingsPage.Focus();
                return;
            }
            int w = ClientSize.Width;
            int h = Math.Max(0, ClientSize.Height - TitleH);
            settingsPage.Bounds = new Rectangle(0, TitleH, w, h);
            Bitmap shot = null;
            try
            {
                if (w > 0 && h > 0)
                {
                    shot = new Bitmap(w, h);
                    using (var g = Graphics.FromImage(shot))
                    {
                        g.CopyFromScreen(PointToScreen(new Point(0, TitleH)), new Point(0, 0), new Size(w, h));
                    }
                }
            }
            catch
            {
                if (shot != null) { shot.Dispose(); shot = null; }
            }
            settingsPage.Open(shot);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (settingsPage != null && settingsPage.Visible)
            {
                if (settingsPage.HandleSettingKey(keyData)) return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int pref = 2;
                DwmSetWindowAttribute(Handle, 33, ref pref, 4);
            }
            catch { }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
            LayoutResizeZones();
            if (settingsPage != null)
                settingsPage.Bounds = new Rectangle(0, TitleH, ClientSize.Width, Math.Max(0, ClientSize.Height - TitleH));
            if (lockPanel != null && lockPanel.Visible)
                lockPanel.Bounds = new Rectangle(0, TitleH, ClientSize.Width, Math.Max(0, ClientSize.Height - TitleH));
            Invalidate();
        }

        private void LayoutButtons()
        {
            int bw = 42, bh = 30;
            int ry = (TitleH - bh) / 2;
            int rt = ClientSize.Width - 6;
            btnClose = new Rectangle(rt - bw, ry, bw, bh);
            btnMax = new Rectangle(btnClose.X - bw - 2, ry, bw, bh);
            btnMin = new Rectangle(btnMax.X - bw - 2, ry, bw, bh);
            // 品牌宽度仍按原「Halcyon 控制台」占位计算，保证切换按钮位置不变
            int brandW = TextRenderer.MeasureText("Halcyon", logoFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width + 3
                + TextRenderer.MeasureText("控制台", subLogoFont, new Size(1000, 100), TextFormatFlags.NoPadding).Width;
            btnToggle = new Rectangle(48 + brandW + 10, (TitleH - 28) / 2, 28, 28);
            btnTrunk = new Rectangle(btnMin.X - 12 - 120, (TitleH - 30) / 2, 120, 30);
        }

        private static bool PortListening(int port)
        {
            try
            {
                using (var c = new System.Net.Sockets.TcpClient())
                {
                    var ar = c.BeginConnect("127.0.0.1", port, null, null);
                    bool ok = ar.AsyncWaitHandle.WaitOne(120);
                    if (ok && c.Connected) { c.EndConnect(ar); return true; }
                    return false;
                }
            }
            catch { return false; }
        }

        private void KickTrunkAnim()
        {
            trunkTick = Ui.NowMs();
            if (trunkAnimTimer != null && !trunkAnimTimer.Enabled) trunkAnimTimer.Start();
        }

        private void StepTrunkAnim()
        {
            if (trunkAnimTimer == null) return;
            long now = Ui.NowMs();
            float dt = (now - trunkTick) / 1000f;
            trunkTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            float step = dt / 0.16f;
            if (trunkHoverT < trunkHoverTarget) trunkHoverT = Math.Min(trunkHoverTarget, trunkHoverT + step);
            else if (trunkHoverT > trunkHoverTarget) trunkHoverT = Math.Max(trunkHoverTarget, trunkHoverT - step);
            if (trunkPressT > 0f) trunkPressT = Math.Max(0f, trunkPressT - dt / 0.28f);
            bool hDone = Math.Abs(trunkHoverT - trunkHoverTarget) < 0.001f;
            if (hDone) trunkHoverT = trunkHoverTarget;
            if (trunkFeedback != null && now - trunkFeedbackAt >= 2400) trunkFeedback = null;
            bool keep = !hDone || trunkPressT > 0f || trunkFeedback != null;
            InvalidateTitle();
            if (!keep) trunkAnimTimer.Stop();
        }

        // 运行状态轮询：WhaleLife 起来/退出后按钮自动切换文案与图标
        private void StepTrunkPoll()
        {
            if (trunkStateProbing) return;
            trunkStateProbing = true;
            bool stopping = trunkStopping;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool run = PortListening(Api.Port);
                if (run) Api.RefreshConfirmed(false);
                else Api.Confirmed = false;
                bool forceKill = false;
                Ui.Invoke(this, delegate
                {
                    trunkStateProbing = false;
                    long tnow = Ui.NowMs();
                    bool changed = false;
                    if (stopping || trunkStopping)
                    {
                        if (!run)
                        {
                            trunkStopping = false;
                            trunkRunning = false;
                            trunkFeedback = "已停止";
                            trunkFeedbackOk = true;
                            trunkFeedbackAt = tnow;
                            changed = true;
                            KickTrunkAnim();
                        }
                        else if (tnow - trunkStopAt >= 12000 && trunkForceKilled)
                        {
                            trunkStopping = false;
                            trunkForceKilled = false;
                            trunkFeedback = "停止超时";
                            trunkFeedbackOk = false;
                            trunkFeedbackAt = tnow;
                            changed = true;
                            KickTrunkAnim();
                        }
                        else if (tnow - trunkStopAt >= 8000 && !trunkForceKilled)
                        {
                            // 优雅关闭超时：强制结束本体工作进程，再给 4 秒退出
                            trunkForceKilled = true;
                            forceKill = true;
                            trunkStopAt = tnow - 4000;
                        }
                    }
                    else if (run)
                    {
                        if (trunkStarting)
                        {
                            trunkStarting = false;
                            trunkFeedback = "已启动";
                            trunkFeedbackOk = true;
                            trunkFeedbackAt = tnow;
                            changed = true;
                            KickTrunkAnim();
                        }
                        if (!trunkRunning) { trunkRunning = true; changed = true; }
                    }
                    else
                    {
                        if (trunkRunning) { trunkRunning = false; changed = true; }
                        if (trunkStarting && tnow - trunkStartAt >= 30000)
                        {
                            trunkStarting = false;
                            trunkFeedback = "启动超时";
                            trunkFeedbackOk = false;
                            trunkFeedbackAt = tnow;
                            changed = true;
                            KickTrunkAnim();
                        }
                    }
                    if (changed) InvalidateTitle();
                    if (forceKill)
                    {
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            try
                            {
                                int hp = FindListeningPid(Api.Port);
                                if (hp > 0 && Api.RefreshConfirmed(true)) { try { using (var p = System.Diagnostics.Process.GetProcessById(hp)) { p.Kill(); } } catch { } }
                            }
                            catch { }
                        });
                    }
                });
            });
        }

        private void ShowTrunkFeedback(string text, bool ok)
        {
            trunkFeedback = text;
            trunkFeedbackOk = ok;
            trunkFeedbackAt = Ui.NowMs();
            KickTrunkAnim();
            InvalidateTitle();
        }

        // 启动 WhaleLife 主干：标题栏按钮和“启动时带起WhaleLife”共用同一套逻辑
        private void LaunchTrunk(bool userAction)
        {
            if (trunkStarting) { if (userAction) ShowTrunkFeedback("正在启动…", true); return; }
            if (PortListening(Api.Port))
            {
                if (!Api.RefreshConfirmed(true))
                {
                    if (userAction) ShowTrunkFeedback("端口被占用", false);
                    InvalidateTitle();
                    return;
                }
                trunkRunning = true;
                if (userAction) ShowTrunkFeedback("已在运行", true);
                InvalidateTitle();
                return;
            }
            try
            {
                string root = Api.ResolveRoot();
                if (string.IsNullOrEmpty(root)) { if (userAction) ShowTrunkFeedback("未找到本体", false); return; }
                string bat = Path.Combine(root, "start.bat");
                if (!File.Exists(bat)) { if (userAction) ShowTrunkFeedback("未找到脚本", false); return; }
                var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c \"\"" + bat + "\"\"");
                psi.WorkingDirectory = root;
                // 从 Halcyon 侧隐藏终端：不经过 ShellExecute，直接以 CREATE_NO_WINDOW 启动
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                // 关闭 stdin，避免脚本出错走到 pause 时在隐藏控制台里无限等待
                psi.RedirectStandardInput = true;
                var proc = System.Diagnostics.Process.Start(psi);
                try
                {
                    if (proc != null)
                    {
                        proc.StandardInput.Close();
                        proc.Dispose();
                    }
                }
                catch { }
                trunkStarting = true;
                trunkStartAt = Ui.NowMs();
                trunkFeedback = null;
                InvalidateTitle();
            }
            catch { if (userAction) ShowTrunkFeedback("启动失败", false); }
        }

        // 停止 WhaleLife：结束 supervisor，工作进程收到 IPC 断开后优雅收尾退出
        private void StopTrunk(bool userAction)
        {
            if (trunkStopping) return;
            if (!PortListening(Api.Port))
            {
                trunkRunning = false;
                if (userAction) ShowTrunkFeedback("未在运行", false);
                InvalidateTitle();
                return;
            }
            // 只有确认监听这个端口的确实属于本实例，才动手停；否则怕误杀别的实例或别的服务
            if (!Api.RefreshConfirmed(true))
            {
                trunkRunning = false;
                if (userAction) ShowTrunkFeedback("不是本实例", false);
                InvalidateTitle();
                return;
            }
            trunkStopping = true;
            trunkForceKilled = false;
            trunkStopAt = Ui.NowMs();
            trunkFeedback = null;
            InvalidateTitle();
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = KillWhaleLife();
                if (!ok)
                {
                    Ui.Invoke(this, delegate
                    {
                        trunkStopping = false;
                        if (userAction) ShowTrunkFeedback("停止失败", false);
                        InvalidateTitle();
                    });
                }
            });
        }

        internal static int FindListeningPid(int port)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("netstat.exe", "-ano");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(1500);
                    string suffix = ":" + port;
                    foreach (string raw in output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string line = raw.Trim();
                        string[] parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 4) continue;
                        if (!parts[1].EndsWith(suffix, StringComparison.Ordinal)) continue;
                        bool listen = line.IndexOf("LISTEN", StringComparison.OrdinalIgnoreCase) >= 0
                            || parts[2].EndsWith(":0", StringComparison.Ordinal);
                        if (!listen) continue;
                        int pid;
                        if (int.TryParse(parts[parts.Length - 1], out pid) && pid > 0) return pid;
                    }
                }
            }
            catch { }
            return 0;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private static bool FindProcessEntry(int pid, out int parentPid, out string exeName)
        {
            parentPid = 0;
            exeName = "";
            IntPtr snap = CreateToolhelp32Snapshot(2, 0);
            if (snap == IntPtr.Zero || snap == new IntPtr(-1)) return false;
            try
            {
                var pe = new PROCESSENTRY32W();
                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                if (Process32First(snap, ref pe))
                {
                    do
                    {
                        if ((int)pe.th32ProcessID == pid)
                        {
                            parentPid = (int)pe.th32ParentProcessID;
                            exeName = pe.szExeFile ?? "";
                            return true;
                        }
                    } while (Process32Next(snap, ref pe));
                }
            }
            catch { }
            finally { try { CloseHandle(snap); } catch { } }
            return false;
        }

        private static bool KillWhaleLife()
        {
            try
            {
                if (!Api.RefreshConfirmed(true)) return false;
                int hostPid = FindListeningPid(Api.Port);
                if (hostPid <= 0) return true;
                int supPid;
                string hostName;
                if (FindProcessEntry(hostPid, out supPid, out hostName) && supPid > 0)
                {
                    int grandPid;
                    string supName;
                    if (FindProcessEntry(supPid, out grandPid, out supName) &&
                        string.Equals(supName, "node.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        // 先结束 supervisor：工作进程会通过 IPC 断开收到关闭信号，优雅落盘退出
                        try
                        {
                            using (var sp = System.Diagnostics.Process.GetProcessById(supPid)) { sp.Kill(); }
                            return true;
                        }
                        catch { }
                    }
                }
                using (var hp = System.Diagnostics.Process.GetProcessById(hostPid)) { hp.Kill(); }
                return true;
            }
            catch { return false; }
        }

        private void ToggleSidebar()
        {
            sidebarOpen = !sidebarOpen;
            sidebar.Visible = sidebarOpen;
            sidebar.Width = sidebarOpen ? SideW : 0;
            SettingsPage.SaveSidebar(sidebarOpen);
            LayoutButtons();
            LayoutResizeZones();
            toggleTarget = sidebarOpen ? 0f : 1f;
            // 点击后收起悬停底色，光标不移开再移回来之前不再显示
            hoverToggle = false;
            toggleHoverTarget = 0f;
            toggleHoverSuppress = true;
            toggleTick = Ui.NowMs();
            if (toggleTimer != null) toggleTimer.Start();
            Invalidate();
        }

        private void StepToggleAnim()
        {
            if (toggleTimer == null) return;
            long now = Ui.NowMs();
            float dt = (now - toggleTick) / 1000f;
            toggleTick = now;
            if (dt <= 0f || dt > 0.08f) dt = 0.016f;
            float s1 = dt / 0.24f;
            if (toggleAnim < toggleTarget) toggleAnim = Math.Min(toggleTarget, toggleAnim + s1);
            else if (toggleAnim > toggleTarget) toggleAnim = Math.Max(toggleTarget, toggleAnim - s1);
            float s2 = dt / 0.13f;
            if (toggleHoverT < toggleHoverTarget) toggleHoverT = Math.Min(toggleHoverTarget, toggleHoverT + s2);
            else if (toggleHoverT > toggleHoverTarget) toggleHoverT = Math.Max(toggleHoverTarget, toggleHoverT - s2);
            if (togglePressT > 0f) togglePressT = Math.Max(0f, togglePressT - dt / 0.30f);
            bool aDone = Math.Abs(toggleAnim - toggleTarget) < 0.001f;
            bool hDone = Math.Abs(toggleHoverT - toggleHoverTarget) < 0.001f;
            if (aDone) toggleAnim = toggleTarget;
            if (hDone) toggleHoverT = toggleHoverTarget;
            if (aDone && hDone && togglePressT <= 0f) toggleTimer.Stop();
            InvalidateTitle();
        }

        private int HitWinButton(Point pt)
        {
            if (btnClose.Contains(pt)) return 2;
            if (btnMax.Contains(pt)) return 1;
            if (btnMin.Contains(pt)) return 0;
            return -1;
        }

        private void InvalidateTitle()
        {
            // 整条标题栏都重绘：之前只刷新右侧窗口按钮区域，侧边栏按钮的悬停底色会残留
            Invalidate(new Rectangle(0, 0, ClientSize.Width, TitleH));
        }

        private void ToggleMax()
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else WindowState = FormWindowState.Maximized;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int sideNow = sidebarOpen ? SideW : 0;
            using (var b = new SolidBrush(Theme.SideBg)) g.FillRectangle(b, 0, 0, sideNow, TitleH);
            using (var b = new SolidBrush(Theme.WinBg)) g.FillRectangle(b, sideNow, 0, ClientSize.Width - sideNow, TitleH);

            int logoX = 16;
            var mark = new Rectangle(logoX, (TitleH - 30) / 2, 30, 30);
            if (!Brand.Draw(g, mark))
            {
                using (var p = Ui.RoundRect(mark, 7))
                using (var b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
                using (var p = Ui.Sparkle(new RectangleF(mark.X + 5, mark.Y + 5, 14f, 14f)))
                using (var b = new SolidBrush(Theme.OnAccent)) g.FillPath(b, p);
            }

            int tx = logoX + 38;
            var tsz = TextRenderer.MeasureText("Halcyon", logoFont, new Size(1000, 100), TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "Halcyon", logoFont, new Rectangle(tx, 0, tsz.Width, TitleH), Theme.TextPri,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            using (var pen = new Pen(Theme.Divider2, 1f))
                g.DrawLine(pen, 0, TitleH - 1, ClientSize.Width, TitleH - 1);

            DrawToggleBtn(g);
            DrawTrunkBtn(g);
            DrawWinBtn(g, btnMin, 0);
            DrawWinBtn(g, btnMax, 1);
            DrawWinBtn(g, btnClose, 2);
        }

        private void DrawTrunkBtn(Graphics g)
        {
            if (btnTrunk.IsEmpty) return;
            var r = btnTrunk;
            float hv = Ui.EaseOutCubic(Ui.Clamp01(trunkHoverT));
            bool fb = trunkFeedback != null;
            bool stopping = trunkStopping;
            bool starting = trunkStarting;
            float press = Ui.Clamp01(1f - trunkPressT);
            float sc = 1f - 0.06f * (float)Math.Sin(Math.PI * press);
            Color fill, border, fg, glow;
            if (fb)
            {
                Color baseC = trunkFeedbackOk ? Theme.Ok : Theme.Danger;
                fill = Color.FromArgb(36, baseC);
                border = Color.FromArgb(118, baseC);
                fg = baseC;
                glow = baseC;
            }
            else if (stopping || starting)
            {
                fill = Theme.TitleBtnBg;
                border = Theme.LineCol;
                fg = Theme.TextSec;
                glow = Theme.TextSec;
            }
            else if (trunkRunning)
            {
                // 运行中：悬停渐染危险色，提示点击会停止 WhaleLife
                fill = Ui.Mix(Theme.TitleBtnBg, Theme.Danger, 0.14f * hv);
                border = Ui.Mix(Theme.LineCol, Theme.Danger, hv);
                fg = Ui.Mix(Theme.TextPri, Theme.Danger, hv);
                glow = Theme.Danger;
            }
            else
            {
                // 常态用中性胶囊，避免在标题栏里过于抢眼；悬停时再渐染强调色作为反馈
                fill = Ui.Mix(Theme.TitleBtnBg, Theme.PillHover, hv);
                border = Ui.Mix(Theme.LineCol, Theme.AccentLine, hv);
                fg = Ui.Mix(Theme.TextSec, Theme.AccentInk, hv);
                glow = Theme.Accent;
            }
            var st = g.Save();
            try
            {
                g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
                if (Math.Abs(sc - 1f) > 0.001f) g.ScaleTransform(sc, sc);
                float hw = r.Width / 2f, hh = r.Height / 2f;
                // 悬停外发光
                if (hv > 0.01f && !fb)
                {
                    using (var gp = Ui.RoundRectF(new RectangleF(-hw - 2.5f, -hh - 2.5f, r.Width + 5f, r.Height + 5f), hh + 2.5f))
                    using (var gb = new SolidBrush(Color.FromArgb((int)Math.Round(36 * hv), glow)))
                        g.FillPath(gb, gp);
                }
                var rr = new RectangleF(-hw, -hh, r.Width, r.Height);
                using (var path = Ui.RoundRectF(rr, hh))
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var path = Ui.RoundRectF(rr, hh))
                using (var pen = new Pen(border, 1f)) g.DrawPath(pen, path);

                string label = fb ? trunkFeedback : (stopping ? "正在停止…" : (starting ? "启动中…" : (trunkRunning ? "停止WhaleLife" : "启动WhaleLife")));
                using (var sf = new StringFormat(StringFormat.GenericTypographic))
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                    // 用与绘制相同的字体/格式测量，保证左右留白严格对称
                    var tsz = g.MeasureString(label, trunkFont, 1000, sf);
                    float iconW = 8.4f, gap = 7f;
                    float totalW = iconW + gap + tsz.Width;
                    float startX = -totalW / 2f;
                    if (fb)
                    {
                        using (var pen = new Pen(fg, 1.6f))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                            if (trunkFeedbackOk)
                            {
                                g.DrawLines(pen, new PointF[] {
                                    new PointF(startX + 0.4f, 0.3f), new PointF(startX + 3.4f, 3.4f), new PointF(startX + 8.2f, -3.4f) });
                            }
                            else
                            {
                                float mx = startX + iconW / 2f;
                                g.DrawLine(pen, mx, -4.6f, mx, 0.8f);
                                using (var b = new SolidBrush(fg)) g.FillEllipse(b, mx - 1.2f, 2.6f, 2.4f, 2.4f);
                            }
                        }
                    }
                    else if (stopping || starting)
                    {
                        // 启停中：呼吸圆点，等待进程状态切换
                        double phase = (Ui.NowMs() % 900) / 900.0 * Math.PI * 2.0;
                        float a = 0.45f + 0.55f * (float)(0.5 + 0.5 * Math.Sin(phase - Math.PI / 2.0));
                        float dcx = startX + iconW / 2f, dcy = 0f;
                        using (var hb = new SolidBrush(Color.FromArgb((int)Math.Round(60 * a), fg)))
                            g.FillEllipse(hb, dcx - 5.2f, dcy - 5.2f, 10.4f, 10.4f);
                        using (var b = new SolidBrush(Color.FromArgb((int)Math.Round(255 * a), fg)))
                            g.FillEllipse(b, dcx - 2.6f, dcy - 2.6f, 5.2f, 5.2f);
                    }
                    else if (trunkRunning)
                    {
                        // 停止方块
                        using (var p = Ui.RoundRectF(new RectangleF(startX + 0.6f, -3.4f, 7.4f, 7.4f), 1.8f))
                        using (var b = new SolidBrush(fg)) g.FillPath(b, p);
                    }
                    else
                    {
                        // 播放三角：悬停时向右轻移
                        float ox = 1.2f * hv;
                        using (var path = new GraphicsPath())
                        {
                            path.AddPolygon(new PointF[] {
                                new PointF(startX + ox, -4.6f),
                                new PointF(startX + iconW + ox, 0f),
                                new PointF(startX + ox, 4.6f)
                            });
                            using (var b = new SolidBrush(fg)) g.FillPath(b, path);
                        }
                    }
                    using (var tb = new SolidBrush(fg))
                        g.DrawString(label, trunkFont, tb, new RectangleF(startX + iconW + gap, -hh, tsz.Width + 4f, r.Height), sf);
                }
            }
            finally { g.Restore(st); }
        }

        private void DrawToggleBtn(Graphics g)
        {
            var r = btnToggle;
            float hv = Ui.EaseOutCubic(Ui.Clamp01(toggleHoverT));
            if (hv > 0.01f)
            {
                using (var p = Ui.RoundRect(r, 8))
                using (var b = new SolidBrush(Color.FromArgb((int)Math.Round(255 * hv), Theme.TitleBtnHover)))
                    g.FillPath(b, p);
            }
            float t = Ui.EaseOutCubic(Ui.Clamp01(toggleAnim));
            float press = Ui.Clamp01(1f - togglePressT);
            float sc = 1f - 0.13f * (float)Math.Sin(Math.PI * press);
            Color ic = Ui.Mix(Theme.TextSec, Theme.TextPri, hv);
            var st = g.Save();
            try
            {
                g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
                if (Math.Abs(sc - 1f) > 0.001f) g.ScaleTransform(sc, sc);
                using (var pen = new Pen(ic, 1.3f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    using (var p = Ui.RoundRectF(new RectangleF(-8.5f, -7f, 17f, 14f), 3.5f))
                        g.DrawPath(pen, p);
                    // 左侧分隔线（只画线，不填充，避免看起来像阴影）
                    float dx = -2.5f + 0.6f * t;
                    g.DrawLine(pen, dx, -4.6f, dx, 4.6f);
                    // 箭头：展开时朝左（可收起），收起时旋转 180° 朝右（可展开）
                    var st2 = g.Save();
                    try
                    {
                        g.TranslateTransform(1.9f, 0f);
                        if (t > 0.001f) g.RotateTransform(180f * t);
                        g.DrawLines(pen, new PointF[] { new PointF(1.4f, -3.1f), new PointF(-1.5f, 0f), new PointF(1.4f, 3.1f) });
                    }
                    finally { g.Restore(st2); }
                }
            }
            finally { g.Restore(st); }
        }

        private void DrawWinBtn(Graphics g, Rectangle r, int which)
        {
            bool hov = hoverBtn == which;
            if (hov)
            {
                using (var p = Ui.RoundRect(r, 8))
                using (var b = new SolidBrush(which == 2 ? Theme.CloseHoverRed : Theme.TitleBtnHover))
                    g.FillPath(b, p);
            }
            Color ic = (hov && which == 2) ? Theme.OnAccent : Theme.TitleIcon;
            int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            using (var pen = new Pen(ic, 1.2f))
            {
                if (which == 0)
                {
                    g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
                }
                else if (which == 1)
                {
                    if (WindowState == FormWindowState.Maximized)
                    {
                        g.DrawRectangle(pen, cx - 5, cy - 3, 8, 8);
                        g.DrawRectangle(pen, cx - 3, cy - 5, 8, 8);
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - 5, cy - 5, 10, 10);
                    }
                }
                else
                {
                    g.DrawLine(pen, cx - 4, cy - 4, cx + 4, cy + 4);
                    g.DrawLine(pen, cx + 4, cy - 4, cx - 4, cy + 4);
                }
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (Program.ActivateMessage != 0 && m.Msg == Program.ActivateMessage)
            {
                RestoreFromTray();
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point pt = PointToClient(new Point(sx, sy));

                if (WindowState == FormWindowState.Normal)
                {
                    const int e = 6;
                    bool L = pt.X < e, R = pt.X >= ClientSize.Width - e, T = pt.Y < e, B = pt.Y >= ClientSize.Height - e;
                    if (L && T) { m.Result = (IntPtr)HTTOPLEFT; return; }
                    if (R && T) { m.Result = (IntPtr)HTTOPRIGHT; return; }
                    if (L && B) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
                    if (R && B) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
                    if (L) { m.Result = (IntPtr)HTLEFT; return; }
                    if (R) { m.Result = (IntPtr)HTRIGHT; return; }
                    if (T) { m.Result = (IntPtr)HTTOP; return; }
                    if (B) { m.Result = (IntPtr)HTBOTTOM; return; }
                }

                if (pt.Y >= 0 && pt.Y < TitleH && pt.X >= 0 && pt.X < ClientSize.Width)
                {
                    if (btnToggle.Contains(pt)) { m.Result = (IntPtr)HTCLIENT; return; }
                    if (btnTrunk.Contains(pt)) { m.Result = (IntPtr)HTCLIENT; return; }
                    if (HitWinButton(pt) < 0) { m.Result = (IntPtr)HTCAPTION; return; }
                    m.Result = (IntPtr)HTCLIENT;
                    return;
                }
                m.Result = (IntPtr)HTCLIENT;
                return;
            }
            if (m.Msg == WM_GETMINMAXINFO)
            {
                base.WndProc(ref m);
                var mm = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                var scr = Screen.FromHandle(Handle);
                var wa = scr.WorkingArea;
                var sb = scr.Bounds;
                mm.ptMaxPosition.X = wa.Left - sb.Left;
                mm.ptMaxPosition.Y = wa.Top - sb.Top;
                mm.ptMaxSize.X = wa.Width;
                mm.ptMaxSize.Y = wa.Height;
                mm.ptMinTrackSize.X = MinimumSize.Width;
                mm.ptMinTrackSize.Y = MinimumSize.Height;
                Marshal.StructureToPtr(mm, m.LParam, true);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool ht = btnToggle.Contains(e.Location);
            if (!ht) toggleHoverSuppress = false;
            if (toggleHoverSuppress) ht = false;
            if (ht != hoverToggle)
            {
                hoverToggle = ht;
                toggleHoverTarget = ht ? 1f : 0f;
                toggleTick = Ui.NowMs();
                if (toggleTimer != null) toggleTimer.Start();
            }
            int h = HitWinButton(e.Location);
            if (h != hoverBtn) { hoverBtn = h; InvalidateTitle(); }
            bool ht2 = btnTrunk.Contains(e.Location);
            if (ht2 != hoverTrunk)
            {
                hoverTrunk = ht2;
                trunkHoverTarget = ht2 ? 1f : 0f;
                KickTrunkAnim();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverTrunk)
            {
                hoverTrunk = false;
                trunkHoverTarget = 0f;
                KickTrunkAnim();
            }
            if (hoverBtn != -1 || hoverToggle)
            {
                hoverBtn = -1;
                hoverToggle = false;
                toggleHoverSuppress = false;
                toggleHoverTarget = 0f;
                toggleTick = Ui.NowMs();
                if (toggleTimer != null) toggleTimer.Start();
                InvalidateTitle();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!locked && e.Button == MouseButtons.Left && btnToggle.Contains(e.Location))
            {
                togglePressT = 1f;
                toggleTick = Ui.NowMs();
                if (toggleTimer != null) toggleTimer.Start();
                InvalidateTitle();
            }
            if (e.Button == MouseButtons.Left && btnTrunk.Contains(e.Location))
            {
                trunkPressT = 1f;
                KickTrunkAnim();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (btnToggle.Contains(e.Location)) { if (!locked) ToggleSidebar(); return; }
            if (btnTrunk.Contains(e.Location))
            {
                if (trunkStopping || trunkStarting) return;
                if (trunkRunning) StopTrunk(true);
                else LaunchTrunk(true);
                return;
            }
            int h = HitWinButton(e.Location);
            if (h == 0) WindowState = FormWindowState.Minimized;
            else if (h == 1) ToggleMax();
            else if (h == 2) Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            EnsureTrayIcon();
            if (locked) lockPanel.FocusInput();
            else if (currentKey == "chat") chatPage.Activate();
            else ShowPage(currentKey);
            timer.Start();
            if (trunkPollTimer != null) trunkPollTimer.Start();
            StepTrunkPoll();
            // 启动时带起 WhaleLife：复用“启动WhaleLife”按钮的逻辑，等窗口画完再执行，避免卡启动
            if (SettingsPage.LoadLaunchTrunk())
            {
                var autoLaunchTimer = new System.Windows.Forms.Timer();
                autoLaunchTimer.Interval = 450;
                autoLaunchTimer.Tick += delegate
                {
                    autoLaunchTimer.Stop();
                    autoLaunchTimer.Dispose();
                    LaunchTrunk(false);
                };
                autoLaunchTimer.Start();
            }
            try { File.AppendAllText(AppDomain.CurrentDomain.BaseDirectory + "halcyon-run.log", "shown\n"); } catch { }
        }

        // ===== 系统托盘：程序运行期间常驻图标，右键自绘菜单，左键恢复主窗口 =====
        private void EnsureTrayIcon()
        {
            if (trayIcon != null) return;
            trayIcon = new NotifyIcon();
            try { trayIcon.Icon = Icon != null ? Icon : SystemIcons.Application; }
            catch { trayIcon.Icon = SystemIcons.Application; }
            trayIcon.Text = "Halcyon";
            trayIcon.Visible = true;
            trayIcon.MouseClick += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) RestoreFromTray();
                else if (me.Button == MouseButtons.Right) ShowTrayMenu();
            };
        }

        private void ShowTrayMenu()
        {
            try
            {
                if (trayMenu != null) { trayMenu.Close(); trayMenu.Dispose(); trayMenu = null; }
                trayMenu = new TrayMenuForm();
                trayMenu.ShowMain += delegate { RestoreFromTray(); };
                trayMenu.ExitApp += delegate { ExitApplication(); };
                trayMenu.ShowAt(Cursor.Position);
            }
            catch { }
        }

        private void HideToTray()
        {
            if (settingsPage != null && settingsPage.Visible) settingsPage.CloseOverlay();
            Hide();
            try
            {
                EnsureTrayIcon();
                trayIcon.Visible = true;
            }
            catch { }
        }

        private void RestoreFromTray()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (!Visible) Show();
            Activate();
            BringToFront();
            Program.BringWindowToFront(Handle);
        }

        private void ExitApplication()
        {
            reallyExit = true;
            try { if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); trayIcon = null; } } catch { }
            try { if (trayMenu != null) { trayMenu.Close(); trayMenu.Dispose(); trayMenu = null; } } catch { }
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit && e.CloseReason == CloseReason.UserClosing && SettingsPage.LoadCloseAction() == "tray")
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            base.OnFormClosing(e);
            // 真正退出程序时，按设置结束正在运行的 WhaleLife（最小化到托盘不触发）
            if (!e.Cancel && SettingsPage.LoadEndTrunkOnExit())
            {
                try { KillWhaleLife(); } catch { }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); trayIcon = null; } } catch { }
            try { if (trayMenu != null) { trayMenu.Close(); trayMenu.Dispose(); trayMenu = null; } } catch { }
            base.OnFormClosed(e);
        }
    }

    // 系统托盘右键菜单：无边框圆角浮层（Win11 DWM 圆角），与设置页同一套主题色与文字渲染
    public class TrayMenuForm : Form
    {
        private const int MenuW = 192;
        private const int ItemH = 38;
        private const int PadY = 6;
        private const int SepH = 9;
        private const int MenuH = PadY * 2 + ItemH * 2 + SepH;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private int hover = -1;
        private readonly Font itemFont = new Font("Microsoft YaHei UI", 9.5F);
        public Action ShowMain;
        public Action ExitApp;
        private Rectangle rShow, rSep, rExit;

        public TrayMenuForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            ClientSize = new Size(MenuW, MenuH);
            BackColor = Theme.PanelBg;
            rShow = new Rectangle(0, PadY, MenuW, ItemH);
            rSep = new Rectangle(14, rShow.Bottom, MenuW - 28, SepH);
            rExit = new Rectangle(0, rSep.Bottom, MenuW, ItemH);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int pref = 2; // DWMWCP_ROUND：交给系统做平滑圆角，避免区域裁剪产生的剪切线
                DwmSetWindowAttribute(Handle, 33, ref pref, 4);
            }
            catch { }
        }

        public void ShowAt(Point pt)
        {
            var wa = Screen.FromPoint(pt).WorkingArea;
            int mx = pt.X - MenuW + 12;
            int my = pt.Y - MenuH - 6;
            if (mx < wa.Left + 4) mx = wa.Left + 4;
            if (mx + MenuW > wa.Right - 4) mx = wa.Right - MenuW - 4;
            if (my < wa.Top + 4) my = pt.Y + 8;
            if (my + MenuH > wa.Bottom - 4) my = wa.Bottom - MenuH - 4;
            Location = new Point(mx, my);
            Show();
            Activate();
            BringToFront();
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); return; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = -1;
            if (rShow.Contains(e.Location)) h = 0;
            else if (rExit.Contains(e.Location)) h = 1;
            if (h != hover)
            {
                hover = h;
                Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != -1) { hover = -1; Cursor = Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (rShow.Contains(e.Location))
            {
                Close();
                if (ShowMain != null) ShowMain();
            }
            else if (rExit.Contains(e.Location))
            {
                Close();
                if (ExitApp != null) ExitApp();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Theme.PanelBg)) g.FillRectangle(b, ClientRectangle);
            DrawItem(g, rShow, "显示主窗口", hover == 0, false, 0);
            using (var pen = new Pen(Theme.Divider, 1f))
                g.DrawLine(pen, rSep.X, rSep.Y + rSep.Height / 2, rSep.Right, rSep.Y + rSep.Height / 2);
            DrawItem(g, rExit, "退出程序", hover == 1, true, 1);
            using (var path = Ui.RoundRectF(new RectangleF(0.5f, 0.5f, MenuW - 1f, MenuH - 1f), 7.5f))
            using (var pen = new Pen(Theme.PanelBorder, 1f)) g.DrawPath(pen, path);
        }

        private void DrawItem(Graphics g, Rectangle r, string text, bool hov, bool danger, int kind)
        {
            var ir = new Rectangle(r.X + 4, r.Y + 2, r.Width - 8, r.Height - 4);
            if (hov)
            {
                Color fill = danger ? Color.FromArgb(40, Theme.Danger) : Theme.MenuHoverBg;
                using (var path = Ui.RoundRect(ir, 8))
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            }
            Color col = danger ? Theme.Danger : Theme.TextPri;
            int ix = ir.X + 12, cy = r.Y + r.Height / 2;
            using (var pen = new Pen(col, 1.35f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (kind == 0)
                {
                    using (var p = Ui.RoundRect(new Rectangle(ix, cy - 7, 16, 13), 3))
                        g.DrawPath(pen, p);
                    g.DrawLine(pen, ix + 1, cy - 2.5f, ix + 15, cy - 2.5f);
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, ix + 3, cy - 5.4f, 1.8f, 1.8f);
                }
                else
                {
                    g.DrawLines(pen, new Point[] {
                        new Point(ix + 7, cy - 6), new Point(ix + 2, cy - 6), new Point(ix + 2, cy + 6), new Point(ix + 7, cy + 6) });
                    g.DrawLine(pen, ix + 6, cy, ix + 15, cy);
                    g.DrawLines(pen, new Point[] {
                        new Point(ix + 12, cy - 3), new Point(ix + 15, cy), new Point(ix + 12, cy + 3) });
                }
            }
            TextRenderer.DrawText(g, text, itemFont,
                new Rectangle(ir.X + 38, r.Y, r.Width - 46, r.Height), col,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { try { itemFont.Dispose(); } catch { } }
            base.Dispose(disposing);
        }
    }

    public class WheelRouter : IMessageFilter
    {
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point pt);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_MOUSEWHEEL = 0x020A;
        private const int EM_LINESCROLL = 0x00B6;

        // 文本框的小增量累计（一格 120 = 3 行）
        private readonly Dictionary<IntPtr, double> tbCarry = new Dictionary<IntPtr, double>();

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            if (delta == 0) return false;
            // WM_MOUSEWHEEL 的 lParam 是屏幕坐标：优先用消息自带的坐标（远程控制软件会把滚轮投递到指定位置），
            // 坐标为 0 时再退回当前光标位置
            long lp = m.LParam.ToInt64();
            int sx = (short)(lp & 0xFFFF);
            int sy = (short)((lp >> 16) & 0xFFFF);
            Point pt = (sx != 0 || sy != 0) ? new Point(sx, sy) : Control.MousePosition;
            IntPtr h = WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            Control c = Control.FromHandle(h);
            if (c == null) return false;
            Control p = c;
            while (p != null)
            {
                TextBox tb = p as TextBox;
                if (tb != null)
                {
                    double acc;
                    if (!tbCarry.TryGetValue(tb.Handle, out acc)) acc = 0;
                    acc += delta * 3 / 120.0;
                    int lines = (int)Math.Truncate(acc);
                    tbCarry[tb.Handle] = acc - lines;
                    if (lines != 0) SendMessage(tb.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)(-lines));
                    return true;
                }
                IWheelTarget wt = p as IWheelTarget;
                if (wt != null)
                {
                    wt.WheelAt(p.PointToClient(pt), delta);
                    return true;
                }
                p = p.Parent;
            }
            return false;
        }
    }

    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr h, int classId, out ProcessBasicInfo info, int len, out int ret);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string name);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int cmd);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int pid);

        // 单实例激活消息：第二个进程通过它通知已有窗口还原并置前。
        public static readonly int ActivateMessage = RegisterWindowMessage("HalcyonActivateInstance");

        private const int SW_RESTORE = 9;
        // 每个实例（端口）各用一把单实例锁：A、B 两个实例的窗口可以同时开着，互不顶替
        private static string InstanceMutexName { get { return "Local\\HalcyonDesktop_SingleInstance_" + Api.Port; } }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int maxCount);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        // 找“同一个实例”已经开着的窗口：标题是 Halcyon，且那个进程能回溯到同一个实例根目录
        private static IntPtr FindExistingWindow()
        {
            IntPtr found = IntPtr.Zero;
            string mine = Api.NormalizeRoot();
            try
            {
                EnumWindows(delegate(IntPtr h, IntPtr l)
                {
                    int len = GetWindowTextLength(h);
                    if (len <= 0 || len > 64) return true;
                    var sb = new StringBuilder(len + 2);
                    GetWindowText(h, sb, sb.Capacity);
                    if (sb.ToString() != "Halcyon") return true;
                    uint wpid;
                    GetWindowThreadProcessId(h, out wpid);
                    if (wpid == 0) return true;
                    string theirs = Api.RootFromProcess((int)wpid);
                    if (!string.IsNullOrEmpty(mine) && mine == Api.NormPath(theirs)) { found = h; return false; }
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return found;
        }

        private static void SignalExistingInstance()
        {
            try
            {
                AllowSetForegroundWindow(-1);
                for (int i = 0; i < 20; i++)
                {
                    IntPtr h = FindExistingWindow();
                    if (h != IntPtr.Zero)
                    {
                        if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                        SetForegroundWindow(h);
                        if (ActivateMessage != 0) PostMessage(h, ActivateMessage, IntPtr.Zero, IntPtr.Zero);
                        return;
                    }
                    System.Threading.Thread.Sleep(100);
                }
            }
            catch { }
        }

        public static void BringWindowToFront(IntPtr h)
        {
            try
            {
                if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
                SetForegroundWindow(h);
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ProcessBasicInfo
        {
            public IntPtr Reserved1;
            public IntPtr PebBaseAddress;
            public IntPtr Reserved2A;
            public IntPtr Reserved2B;
            public IntPtr UniqueProcessId;
            public IntPtr InheritedFromUniqueProcessId;
        }

        private static string ParentName()
        {
            try
            {
                var info = new ProcessBasicInfo();
                int ret = 0;
                int st = NtQueryInformationProcess(new IntPtr(-1), 0, out info, Marshal.SizeOf(info), out ret);
                if (st != 0 || info.InheritedFromUniqueProcessId == IntPtr.Zero) return "";
                int pid = Convert.ToInt32(info.InheritedFromUniqueProcessId.ToInt64());
                return System.Diagnostics.Process.GetProcessById(pid).ProcessName.ToLowerInvariant();
            }
            catch { return ""; }
        }

        private static string MarkerPath()
        {
            return AppDomain.CurrentDomain.BaseDirectory + "shell-relaunch.flag";
        }

        private static bool ConsumeMarker()
        {
            try
            {
                string path = MarkerPath();
                if (!File.Exists(path)) return false;
                DateTime when = File.GetLastWriteTime(path);
                File.Delete(path);
                return (DateTime.Now - when).TotalSeconds < 30;
            }
            catch { return false; }
        }

        // 从 PowerShell/终端启动时，WebView2 子进程会进入坏状态；交给 Explorer 重新启动。
        private static bool ShellRelaunch()
        {
            if (ConsumeMarker()) return false;
            string parent = ParentName();
            try { File.AppendAllText(AppDomain.CurrentDomain.BaseDirectory + "halcyon-run.log", DateTime.Now.ToString("HH:mm:ss") + " parent=" + parent + "\n"); } catch { }
            if (parent != "powershell" && parent != "pwsh" && parent != "cmd" && parent != "conhost" &&
                parent != "windowsterminal" && parent != "code" && parent != "workbuddy") return false;
            try
            {
                File.WriteAllText(MarkerPath(), DateTime.Now.ToString("O"));
                // 重启时把命令行参数（--port 等）一并带过去，别把本实例的地址丢了
                string extra = "";
                string[] argv = Environment.GetCommandLineArgs();
                for (int i = 1; i < argv.Length; i++)
                {
                    string a = argv[i] ?? "";
                    if (a.IndexOf('"') >= 0 || a.IndexOf(' ') >= 0 || a.IndexOf('\t') >= 0) a = "\"" + a.Replace("\"", "") + "\"";
                    extra += " " + a;
                }
                var rpsi = new System.Diagnostics.ProcessStartInfo();
                rpsi.FileName = Application.ExecutablePath;
                rpsi.Arguments = extra.Trim();
                rpsi.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                rpsi.UseShellExecute = true;
                System.Diagnostics.Process.Start(rpsi);
            }
            catch
            {
                try { File.Delete(MarkerPath()); } catch { }
                return false;
            }
            return true;
        }

        [STAThread]
        static void Main()
        {
            try
            {
                // 先完成终端启动时的 Explorer 重启，再抢占单实例锁，避免交接窗口期误判。
                try { if (ShellRelaunch()) return; } catch { }
                // 定下本实例的端口（--port 参数，或本实例根目录 config），并确认监听者属于本实例
                Api.Init(Environment.GetCommandLineArgs());
                Mutex mutex = null;
                bool owned = false;
                try
                {
                    mutex = new Mutex(false, InstanceMutexName);
                    try { owned = mutex.WaitOne(0, false); }
                    catch (AbandonedMutexException) { owned = true; }
                    if (!owned)
                    {
                        // 已有实例在运行：激活它，自己直接退出。
                        SignalExistingInstance();
                        try { mutex.Dispose(); } catch { }
                        return;
                    }
                }
                catch { }
                try
                {
                    try { SetProcessDPIAware(); } catch { }
                    try { File.AppendAllText(AppDomain.CurrentDomain.BaseDirectory + "halcyon-run.log", DateTime.Now.ToString("HH:mm:ss") + " start\n"); } catch { }
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                    Application.ThreadException += delegate(object s2, ThreadExceptionEventArgs te) { try { File.AppendAllText(AppDomain.CurrentDomain.BaseDirectory + "halcyon-run.log", te.Exception.ToString() + "\n"); } catch { } };
                    AppDomain.CurrentDomain.UnhandledException += delegate(object s2, UnhandledExceptionEventArgs ue) { try { File.AppendAllText(AppDomain.CurrentDomain.BaseDirectory + "halcyon-run.log", Convert.ToString(ue.ExceptionObject) + "\n"); } catch { } };
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.AddMessageFilter(new WheelRouter());
                    Application.Run(new MainForm());
                }
                finally
                {
                    if (owned && mutex != null) { try { mutex.ReleaseMutex(); } catch { } }
                    if (mutex != null) { try { mutex.Dispose(); } catch { } }
                }
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(AppDomain.CurrentDomain.BaseDirectory + "hironagi-err.log", ex.ToString()); } catch { }
            }
        }
    }
}
