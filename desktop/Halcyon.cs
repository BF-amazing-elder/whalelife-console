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
        // 强调色偏好：blue 蓝（默认）/ purple 紫 / cyan 青 / pink 粉 / gray 灰
        // 只改“亮起来”的强调色及随强调色染色的表面，不改界面明暗底子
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
            return s == "blue" || s == "purple" || s == "cyan" || s == "pink" || s == "gray";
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

        // 设置面板里各档强调色的预览色点（与当前外观无关，取主色）
        public static Color AccentSwatch(string id)
        {
            switch (id)
            {
                case "purple": return C(146, 102, 255);
                case "cyan": return C(14, 143, 160);
                case "pink": return C(214, 86, 142);
                case "gray": return C(112, 120, 134);
                default: return C(77, 107, 254);
            }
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
        // 文字明暗、背景层级、边框灰阶全部沿用原外观。默认蓝直接沿用各外观原有配色。
        private static void ApplyAccentScheme(string id)
        {
            if (id == "blue" || !IsAccentId(id)) return;
            bool light = Current == "light";
            Color a, hover, down, ink, line;
            switch (id)
            {
                case "purple":
                    a = C(146, 102, 255);
                    hover = light ? C(124, 80, 232) : C(166, 128, 255);
                    down = light ? C(112, 70, 214) : C(120, 78, 226);
                    ink = light ? C(104, 66, 212) : C(206, 190, 255);
                    line = light ? C(164, 148, 245) : C(104, 80, 200);
                    break;
                case "cyan":
                    a = C(14, 143, 160);
                    hover = light ? C(8, 124, 140) : C(30, 164, 182);
                    down = light ? C(6, 110, 124) : C(10, 120, 136);
                    ink = light ? C(12, 114, 130) : C(146, 226, 234);
                    line = light ? C(118, 194, 208) : C(44, 124, 140);
                    break;
                case "pink":
                    a = C(214, 86, 142);
                    hover = light ? C(190, 66, 122) : C(234, 110, 166);
                    down = light ? C(170, 56, 106) : C(186, 64, 118);
                    ink = light ? C(172, 50, 106) : C(255, 174, 210);
                    line = light ? C(238, 156, 192) : C(152, 66, 104);
                    break;
                case "gray":
                    a = C(112, 120, 134);
                    hover = light ? C(94, 102, 116) : C(134, 142, 156);
                    down = light ? C(82, 90, 104) : C(92, 100, 114);
                    ink = light ? C(72, 80, 94) : C(190, 196, 208);
                    line = light ? C(172, 178, 190) : C(80, 86, 98);
                    break;
                default:
                    return;
            }
            Accent = a;
            AccentHover = hover;
            AccentDown = down;
            AccentInk = ink;
            AccentLine = line;
            AccentSoft = Color.FromArgb(light ? 70 : 92, a);
            OnAccent = Color.White;
            if (light)
            {
                Color w = Color.White;
                SideSel = Ui.Mix(w, a, 0.12f);
                SideSelLine = Ui.Mix(w, a, 0.32f);
                UserBubble = Ui.Mix(w, a, 0.12f);
                UserBubbleLine = Ui.Mix(w, a, 0.27f);
                MenuSelBg = Ui.Mix(w, a, 0.12f);
                BtnBusyBg = Ui.Mix(Ui.Mix(a, C(128, 128, 128), 0.30f), w, 0.18f);
            }
            else if (Current == "dark")
            {
                SideSel = Ui.Mix(SideBg, a, 0.15f);
                SideSelLine = Ui.Mix(SideBg, a, 0.38f);
                UserBubble = Ui.Mix(SideBg, a, 0.10f);
                UserBubbleLine = Ui.Mix(SideBg, a, 0.26f);
                MenuSelBg = Ui.Mix(SideBg, a, 0.17f);
                BtnBusyBg = Ui.Mix(WinBg, a, 0.68f);
            }
            else
            {
                SideSel = Ui.Mix(SideBg, a, 0.17f);
                SideSelLine = Ui.Mix(SideBg, a, 0.42f);
                UserBubble = Ui.Mix(SideBg, a, 0.21f);
                UserBubbleLine = Ui.Mix(SideBg, a, 0.40f);
                MenuSelBg = Ui.Mix(SideBg, a, 0.20f);
                BtnBusyBg = Ui.Mix(WinBg, a, 0.70f);
            }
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
            if (src == null && scheme != "blue")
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
            if (scheme == "purple") delta = 36f;
            else if (scheme == "cyan") delta = -34f;
            else if (scheme == "pink") delta = 108f;
            else if (scheme == "gray") satScale = 0.12f;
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

        public static bool IsOver(Control c, Point screenPt)
        {
            if (c == null || !c.Visible) return false;
            return c.RectangleToScreen(c.ClientRectangle).Contains(screenPt);
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1048576) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / 1048576.0).ToString("0.0") + " MB";
        }

        public static string FmtLocal(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return "";
            DateTime d;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out d))
                return d.ToLocalTime().ToString("MM-dd HH:mm");
            return "";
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
    }

    public class Evt
    {
        public string role;
        public string text;
        public string ts;
        public string id;
        public long thinkMs;
        public List<TraceStep> steps;
        public string reasoning;
        public string personaId;
        public string personaName;
        public List<Image> images;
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
        public static object[] Arr(object o) { return o as object[]; }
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

        public void SetActionable(bool on)
        {
            Cursor = on ? Cursors.Hand : Cursors.Default;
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

    public class ImeTextBox : TextBox
    {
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
    public class QueueDock : Control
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (rows.Count <= 1 || !expanded) return;
            int listH = ListHeight();
            int maxScroll = Math.Max(0, rows.Count * RowH - listH);
            if (maxScroll <= 0) return;
            int ns = scrollPx - (e.Delta / 120) * RowH;
            if (ns < 0) ns = 0;
            if (ns > maxScroll) ns = maxScroll;
            if (ns == scrollPx) return;
            scrollPx = ns;
            Invalidate();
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
        // 卡片几何对齐 DSH：8 卡顶 + 38 文本区 + 12 间距 + 2 + 34 控件行 + 6 底距 ≈ 100
        private const int FrameH = 100;
        private const int TextTop = 12;      // 文本区上边距（卡顶 8 + 文本上内边距 4）
        private const int TextH = 38;        // 文本区高度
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
            string bg = Theme.Hex(Theme.InputBg);
            string fg = Theme.Hex(Theme.TextPri);
            string ter = Theme.Hex(Theme.TextTer);
            string thumb = Theme.Hex(Theme.Thumb);
            string thumbHover = Theme.Hex(Theme.ThumbHover);
            string dropBg = Theme.Hex(Theme.PillHover);
            string dropLine = Theme.Hex(Theme.AccentLine);
            string dropInk = Theme.Hex(Theme.AccentInk);
            return "<!doctype html><html><head><meta charset='utf-8'><style>"
                + "html,body{margin:0;padding:0;height:100%;background:" + bg + ";overflow:hidden;}"
                + "#t{display:block;width:100%;height:100%;box-sizing:border-box;border:0;outline:0;resize:none;background:transparent;"
                + "color:" + fg + ";font-family:'Microsoft YaHei UI','Microsoft YaHei',sans-serif;font-size:14px;line-height:22px;"
                + "padding:0 2px;margin:0;caret-color:" + fg + ";overflow-y:auto;white-space:pre-wrap;}"
                + "#t::placeholder{color:" + ter + ";}"
                + "#t::-webkit-scrollbar{width:8px;}"
                + "#t::-webkit-scrollbar-thumb{background:" + thumb + ";border-radius:4px;}"
                + "#t::-webkit-scrollbar-thumb:hover{background:" + thumbHover + ";}"
                + "#t::-webkit-scrollbar-track{background:transparent;}"
                + "#drop{display:none;position:fixed;left:0;top:0;right:0;bottom:0;box-sizing:border-box;align-items:center;justify-content:center;"
                + "background:" + dropBg + ";border:1.5px dashed " + dropLine + ";border-radius:8px;color:" + dropInk + ";"
                + "font-family:'Microsoft YaHei UI',sans-serif;font-size:13px;pointer-events:none;user-select:none;z-index:2;}"
                + "body.drag #drop{display:flex;}"
                + "body.drag #t::placeholder{color:transparent;}"
                + "</style></head><body><textarea id='t' placeholder='说点什么…（Enter 发送，Shift+Enter 换行）' spellcheck='false'></textarea>"
                + "<div id='drop'>松开以添加图片</div>"
                + "<script>var t=document.getElementById('t');"
                + "function post(s){try{chrome.webview.postMessage(s);}catch(e){}}"
                + "t.addEventListener('input',function(){post('T'+t.value);});"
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
                + "window.__setText=function(v){t.value=v;};"
                + "window.__setPlaceholder=function(v){t.placeholder=v;};"
                + "window.__focus=function(){t.focus();};"
                + "t.focus();"
                + "</script></body></html>";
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
            // 对齐 DSH 卡片几何：文本区在上，控件行贴底；主按钮 34px 圆、距右/底各 8，推理等级 28px 高、与主按钮间距 12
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
            using (var p = Ui.RoundRect(fr, CardRadius))
            using (var b = new SolidBrush(Theme.InputBg))
                g.FillPath(b, p);
            bool hot = _focused || _hoverBox || _dragOver;
            using (var p = Ui.RoundRect(fr, CardRadius))
            using (var pen = new Pen(hot ? Theme.AccentLine : Theme.InputLine, hot ? 1.4f : 1.1f))
                g.DrawPath(pen, p);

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

    public class ScrollPanel : Panel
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollBy(-(e.Delta / 120) * 72);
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
        private readonly Font tsFont = new Font("Microsoft YaHei UI", 7.5F);
        private readonly Font labelFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        private readonly Font labelTimeFont = new Font("Microsoft YaHei UI", 7.5F);
        private readonly Font emptyTitle = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold);
        private readonly Font emptySub = new Font("Microsoft YaHei UI", 9.5F);
        private List<Evt> events = new List<Evt>();
        private List<Evt> rawEvents = new List<Evt>();
        private string liveFull = "";
        private int liveShown = 0;
        private List<Block> blocks = new List<Block>();
        private readonly Font thinkFont = new Font("Microsoft YaHei UI", 9F);
        private readonly Font thinkLabelFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font thinkBodyFont = new Font("Microsoft YaHei UI", 9F);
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
        private ContextMenuStrip selMenu;
        private const int PadX = 28;
        private const int ColMax = 860;
        private const int PadTop = 22;
        private const int Gap = 20;
        private const int SegGap = 10;
        private const int TimeH = 20;
        private const int LabelH = 20; // 气泡模式 AI 名字/绿点标签行高度
        private const int FooterH = 20; // 气泡模式 AI 气泡下方留给复制按钮的行高
        private const TextFormatFlags TF = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

        // 消息显示方式：bubble = 气泡样式（QQ 分段）; dsh = 无气泡直排
        public bool DshMode = false;

        // 工作模式（dsh）展示策略，对应设置悬浮窗里的三项
        private string transcriptView = "standard"; // compact | standard | detailed | verbose
        private string collapseTiming = "completion"; // completion | next-input
        private string foldedReplies = "all"; // all | final
        private readonly Dictionary<string, bool> turnOpen = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> groupOpen = new Dictionary<string, bool>();

        public void SetPresentation(string view, string timing, string folded)
        {
            if (view != "compact" && view != "standard" && view != "detailed" && view != "verbose") view = "standard";
            if (timing != "next-input") timing = "completion";
            if (folded != "final") folded = "all";
            if (view == transcriptView && timing == collapseTiming && folded == foldedReplies) return;
            transcriptView = view;
            collapseTiming = timing;
            foldedReplies = folded;
            // 切换展示策略后回到该策略的默认展开状态，避免旧的手动展开/收起状态串档
            turnOpen.Clear();
            groupOpen.Clear();
            thinkOpen.Clear();
            Recalc();
            Invalidate();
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
                if (copyAnimKey != null && now - copyAnimAt > CopyDoneMs) { copyAnimKey = null; copyAnimAt = 0; }
                if (copyFadeKey != null && now - copyFadeAt > CopyLeaveDelayMs + CopyAnimMs + 20) { copyFadeKey = null; copyFadeAt = 0; }
                bool hoverFading = copyHoverKey != null && now - copyHoverAt < CopyHoverDelayMs + CopyAnimMs + 20;
                if (!AnyLive() && copyAnimKey == null && copyFadeKey == null && !hoverFading) animTimer.Stop();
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
            bool need = AnyLive() || copyAnimKey != null || copyFadeKey != null || hoverFading;
            if (need) { if (!animTimer.Enabled) animTimer.Start(); }
            else if (animTimer.Enabled) animTimer.Stop();
        }

        public void SetDsh(bool dsh)
        {
            if (DshMode == dsh) return;
            DshMode = dsh;
            Recalc();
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
            Recalc();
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
            Recalc();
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
            if (live.Length < liveShown) liveShown = 0;      // 新一轮，重头打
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
                    role = ev.role, ts = ev.ts, id = ev.id,
                    thinkMs = ev.thinkMs, steps = ev.steps, reasoning = ev.reasoning,
                    personaId = ev.personaId, personaName = ev.personaName,
                    text = k < full.Length ? full.Substring(0, k) + "▍" : full.Substring(0, k)
                };
            }
            events = shown;
            Recalc();
            SyncAnimTimer();
        }

        // 每 250ms 由 ChatPage 调一次；还在往外放字就返回 true
        public bool TickLive()
        {
            if (liveShown >= liveFull.Length) return false;
            int diff = liveFull.Length - liveShown;
            int step = diff > 24 ? diff / 4 : Math.Max(1, diff / 3 + 1);
            liveShown = Math.Min(liveFull.Length, liveShown + Math.Max(1, step));
            bool stick = AtBottom();
            BuildShown();
            if (stick) ScrollToBottom();
            Invalidate();
            return true;
        }

        private static bool IsLiveEv(Evt ev)
        {
            return ev != null && ev.id != null && ev.id.StartsWith("__live");
        }

        private static string ThinkKey(Evt ev)
        {
            return string.IsNullOrEmpty(ev.id) ? ("ts:" + (ev.ts ?? "")) : ev.id;
        }

        private bool IsThinkOpen(Evt ev)
        {
            bool v;
            if (thinkOpen.TryGetValue(ThinkKey(ev), out v)) return v;
            return false;
        }

        private string HitThink(Point p)
        {
            if (!DshMode) return null;
            int wy = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.Kind == 1 && b.HasBody && p.X >= b.X - 4 && p.X <= b.X + b.W && wy >= b.Y - 2 && wy <= b.Y + b.H) return b.Key;
                if ((b.Kind == 6 || b.Kind == 7) && p.X >= b.X - 4 && p.X <= b.X + b.W && wy >= b.Y - 2 && wy <= b.Y + b.H) return b.Key;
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
            if (pname.Length == 0) pname = "助手";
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

        private string HitCopy(Point p)
        {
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
            int ly = wy - (b.Y + b.TextY);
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
            int wy = p.Y + scrollY;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Lines == null) continue;
                if (p.X >= b.X && p.X <= b.X + b.W && wy >= b.Y && wy <= b.Y + b.H) { id = b.SelId; off = OffsetAt(b, p.X, wy); return true; }
            }
            Block near = null; int bestD = int.MaxValue;
            foreach (var b in blocks)
            {
                if (b.SelId == null || b.Lines == null) continue;
                int d = wy < b.Y ? b.Y - wy : (wy > b.Y + b.H ? wy - (b.Y + b.H) : 0);
                if (d < bestD) { bestD = d; near = b; }
            }
            if (near != null) { id = near.SelId; off = wy < near.Y ? 0 : (near.Text ?? "").Length; return true; }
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
                TextRenderer.DrawText(g, b.Text ?? "", font, new Rectangle(sx, sy, Math.Max(10, b.W - b.TextX * 2), Math.Max(10, b.H - b.TextY * 2)), color, TF);
                return;
            }
            string text = b.Text ?? "";
            int lh = b.LineH > 0 ? b.LineH : msgLineH;
            int from, to;
            bool hasSel = BlockSelRange(b, out from, out to);
            for (int i = 0; i < b.Lines.Count; i++)
            {
                var ln = b.Lines[i];
                if (ln.DispLen <= 0) continue;
                string s = text.Substring(ln.Start, ln.DispLen);
                if (hasSel)
                {
                    int a = Math.Max(from, ln.Start);
                    int e = Math.Min(to, ln.Start + ln.DispLen);
                    if (e > a)
                    {
                        int x1 = sx + ln.X + TextLayouter.Measure(g, s.Substring(0, a - ln.Start), font);
                        int x2 = sx + ln.X + TextLayouter.Measure(g, s.Substring(0, e - ln.Start), font);
                        using (var hb = new SolidBrush(Theme.AccentSoft))
                            g.FillRectangle(hb, x1, sy + ln.Y + 2, Math.Max(1, x2 - x1), Math.Max(2, lh - 3));
                    }
                }
                TextRenderer.DrawText(g, s, font, new Point(sx + ln.X, sy + ln.Y), color, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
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
        }

        private class ProcGroup
        {
            public bool IsReply;
            public Evt ReplyEv;
            public bool IsFinalReply;
            public List<ProcItem> Items = new List<ProcItem>();
            public string Key;
            public int StepCount;
            public long Ms;
            public bool HasReason;
            public bool Live;
            public string Summary;
            public string Preview;
        }

        private class TurnInfo
        {
            public int Start, End;
            public string Key;
            public bool Live;
            public bool HasProcess;
            public long Ms;
            public int StepCount;
            public List<Evt> Assistants = new List<Evt>();
        }

        private bool SettledPreview { get { return transcriptView != "compact"; } }

        private List<TurnInfo> BuildTurns()
        {
            var turns = new List<TurnInfo>();
            TurnInfo cur = null;
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                bool user = ev.role == "user";
                if (user || cur == null)
                {
                    cur = new TurnInfo();
                    cur.Start = i;
                    cur.Key = "t" + turns.Count + ":" + ThinkKey(ev);
                    turns.Add(cur);
                }
                cur.End = i + 1;
                if (user) continue;
                if (ev.role != "assistant") continue;
                cur.Assistants.Add(ev);
                bool hasSteps = ev.steps != null && ev.steps.Count > 0;
                bool hasReason = !string.IsNullOrEmpty(ev.reasoning);
                if (hasSteps || hasReason) cur.HasProcess = true;
                if (hasSteps) cur.StepCount += ev.steps.Count;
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

        private static string CatPhrase(string cat)
        {
            switch (cat)
            {
                case "read": return "读取文件";
                case "readImage": return "查看图片";
                case "search": return "搜索内容";
                case "write": return "写入文件";
                case "edit": return "编辑文件";
                case "commands": return "执行命令";
                case "code": return "运行代码";
                case "webSearch": return "搜索网页";
                case "webFetch": return "读取网页";
                case "subagents": return "调用子代理";
                case "plan": return "更新计划";
                case "questions": return "询问问题";
                default: return "调用工具";
            }
        }

        private static string BuildGroupSummary(ProcGroup g, List<string> cats)
        {
            if (cats.Count == 0)
            {
                if (g.HasReason) return g.Live ? "正在深度思考" : "深度思考";
                return g.Live ? "正在处理" : "执行操作";
            }
            var parts = new List<string>();
            for (int i = 0; i < cats.Count; i++) parts.Add(CatPhrase(cats[i]));
            string joined;
            if (parts.Count == 1) joined = parts[0];
            else if (parts.Count == 2 && !g.HasReason) joined = parts[0] + "并" + parts[1];
            else joined = string.Join("、", parts.ToArray());
            if (g.Live) return "正在" + joined;
            return (g.HasReason ? "思考并" : "已") + joined;
        }

        private void FillGroupMeta(ProcGroup g)
        {
            var cats = new List<string>();
            var seen = new HashSet<Evt>();
            bool anyLive = false;
            foreach (var it in g.Items)
            {
                var ev = it.Ev;
                if (it.Type == 0) g.HasReason = true;
                if (IsLiveEv(ev)) anyLive = true;
                if (it.Type == 1)
                {
                    foreach (var st in ev.steps)
                    {
                        string c = string.IsNullOrEmpty(st.Category) ? InferCategory(st.Name) : st.Category;
                        if (!cats.Contains(c)) cats.Add(c);
                    }
                }
                if (seen.Add(ev))
                {
                    if (it.Type == 1) g.StepCount += ev.steps.Count;
                    if (IsLiveEv(ev))
                    {
                        if (ev.thinkMs > g.Ms) g.Ms = ev.thinkMs;
                    }
                    else if (ev.thinkMs > 0)
                    {
                        g.Ms += ev.thinkMs;
                    }
                }
                if (it.Type == 0 && g.Preview == null && !string.IsNullOrEmpty(ev.reasoning))
                {
                    string pv = FirstLine(ev.reasoning);
                    if (pv.Length > 0) g.Preview = pv;
                }
            }
            g.Live = anyLive;
            g.Summary = BuildGroupSummary(g, cats);
        }

        private List<ProcGroup> BuildTurnGroups(TurnInfo turn)
        {
            var res = new List<ProcGroup>();
            int finalIdx = -1;
            for (int i = 0; i < turn.Assistants.Count; i++)
                if (!string.IsNullOrEmpty(turn.Assistants[i].text)) finalIdx = i;
            ProcGroup cur = null;
            for (int i = 0; i < turn.Assistants.Count; i++)
            {
                var ev = turn.Assistants[i];
                bool hasSteps = ev.steps != null && ev.steps.Count > 0;
                bool hasReason = !string.IsNullOrEmpty(ev.reasoning);
                if (hasSteps || hasReason)
                {
                    if (cur == null)
                    {
                        cur = new ProcGroup();
                        cur.Key = turn.Key + "|g" + res.Count;
                        res.Add(cur);
                    }
                    // 工具步骤发生在上一条回复之后、本条回复的思考之前
                    if (hasSteps) cur.Items.Add(new ProcItem { Type = 1, Ev = ev });
                    if (hasReason) cur.Items.Add(new ProcItem { Type = 0, Ev = ev });
                }
                if (!string.IsNullOrEmpty(ev.text))
                {
                    cur = null;
                    var rg = new ProcGroup();
                    rg.IsReply = true;
                    rg.ReplyEv = ev;
                    rg.IsFinalReply = i == finalIdx;
                    res.Add(rg);
                }
            }
            for (int i = 0; i < res.Count; i++) if (!res[i].IsReply) FillGroupMeta(res[i]);
            return res;
        }

        private bool DefaultTurnExpanded(TurnInfo turn, int index, int count)
        {
            if (transcriptView == "verbose") return true;
            if (turn.Live) return transcriptView != "compact";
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

        private bool DefaultGroupExpanded(ProcGroup g, TurnInfo turn)
        {
            if (transcriptView == "detailed") return true;
            if (transcriptView == "standard") return turn.Live;
            return false;
        }

        private bool GroupExpanded(ProcGroup g, TurnInfo turn)
        {
            bool v;
            string k = "G:" + g.Key;
            if (groupOpen.TryGetValue(k, out v)) return v;
            return DefaultGroupExpanded(g, turn);
        }

        private bool IsThinkOpenKey(string key, bool def)
        {
            bool v;
            if (thinkOpen.TryGetValue(key, out v)) return v;
            return def;
        }

        private string FoldLabel(TurnInfo turn)
        {
            if (turn.Live)
            {
                string s = "正在处理中…";
                if (turn.StepCount > 0) s += " · 已行动 " + turn.StepCount + " 步";
                return s;
            }
            string r = "已完成";
            if (turn.Ms > 0) r += " · 用时 " + FmtElapsed(turn.Ms);
            if (turn.StepCount > 0) r += " · " + turn.StepCount + " 个行动";
            return r;
        }

        private static string GroupLabel(ProcGroup g)
        {
            string s = g.Summary ?? "";
            if (g.StepCount > 0) s += " · " + g.StepCount + " 步";
            if (g.Ms > 0) s += " · " + FmtElapsed(g.Ms);
            return s;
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

        private void AddFoldRow(TurnInfo turn, bool expanded, ref int y, int colX, int colW)
        {
            var b = new Block();
            b.User = false;
            b.Kind = 6;
            b.Key = "T:" + turn.Key;
            b.Open = expanded;
            b.Live = turn.Live;
            b.Text = FoldLabel(turn);
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = 28;
            blocks.Add(b);
            y += 28;
        }

        private void AddGroupHeader(ProcGroup g, bool expanded, ref int y, int colX, int colW)
        {
            var b = new Block();
            b.User = false;
            b.Kind = 7;
            b.Key = "G:" + g.Key;
            b.Open = expanded;
            b.Text = GroupLabel(g);
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = 24;
            blocks.Add(b);
            y += 24;
        }

        private void AddReasonPreview(ProcGroup g, ref int y, int colX, int colW)
        {
            var b = new Block();
            b.User = false;
            b.Kind = 8;
            b.Key = g.Key + "|pv";
            b.Text = g.Preview;
            b.X = colX;
            b.Y = y;
            b.W = colW - 4;
            b.H = 22;
            blocks.Add(b);
            y += 22;
        }

        private void AddReasonRow(Evt ev, string key, bool defaultOpen, ref int y, int colX, int colW)
        {
            bool open = IsThinkOpenKey(key, defaultOpen);
            bool live = IsLiveEv(ev);
            var hb = new Block();
            hb.User = false;
            hb.Kind = 1;
            hb.Key = key;
            hb.Open = open;
            hb.HasBody = true;
            hb.Live = live;
            hb.ThinkMs = ev.thinkMs;
            hb.StepCount = 0;
            hb.X = colX + 12;
            hb.Y = y;
            hb.W = colW - 20;
            hb.H = 24;
            blocks.Add(hb);
            y += 24;
            if (open)
            {
                string rt = (ev.reasoning ?? "").Trim();
                int rw = colW - 24;
                var rlines = TextLayouter.Layout(LayoutG, rt, thinkBodyFont, Math.Max(80, rw - 12), thinkLineH);
                int rh = rlines.Count * thinkLineH + 12;
                var rb = new Block();
                rb.User = false;
                rb.Kind = 3;
                rb.Key = key;
                rb.Text = rt;
                rb.X = colX + 12;
                rb.Y = y;
                rb.W = rw;
                rb.H = rh;
                rb.SelId = key + "|r";
                rb.Lines = rlines;
                rb.Font = thinkBodyFont;
                rb.LineH = thinkLineH;
                rb.TextX = 12;
                rb.TextY = 4;
                blocks.Add(rb);
                y += rh + 8;
            }
        }

        private void AddStepsList(List<TraceStep> steps, string key, ref int y, int colX, int colW)
        {
            if (steps == null || steps.Count == 0) return;
            int bh = steps.Count * 24 + 4;
            var tb = new Block();
            tb.User = false;
            tb.Kind = 2;
            tb.Key = key;
            tb.Steps = steps;
            tb.X = colX + 12;
            tb.Y = y;
            tb.W = colW - 20;
            tb.H = bh;
            blocks.Add(tb);
            y += bh + 8;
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
                b.Kind = bi == 0 ? 0 : 5;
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
                b.TextX = 0;
                blocks.Add(b);
                y += b.H + Gap;
                bi++;
            }
            if (bi == 0) y += 10 + Gap;
        }

        // 完全展开：不折叠整轮、不分组，思考正文与行动列表全部直接排出来
        private void RenderVerboseTurn(TurnInfo turn, int colX, int colW, ref int y)
        {
            foreach (var ev in turn.Assistants)
            {
                bool live = IsLiveEv(ev);
                bool hasReason = !string.IsNullOrEmpty(ev.reasoning);
                bool hasSteps = ev.steps != null && ev.steps.Count > 0;
                if (hasReason || hasSteps)
                {
                    var hb = new Block();
                    hb.User = false;
                    hb.Kind = 1;
                    hb.Key = "V:" + ThinkKey(ev);
                    hb.Open = false;
                    hb.HasBody = false;
                    hb.Live = live;
                    hb.ThinkMs = ev.thinkMs;
                    hb.StepCount = hasSteps ? ev.steps.Count : 0;
                    hb.X = colX;
                    hb.Y = y;
                    hb.W = colW - 4;
                    hb.H = 24;
                    blocks.Add(hb);
                    y += 24;
                    if (hasReason)
                    {
                        string rt = (ev.reasoning ?? "").Trim();
                        int rw = colW - 24;
                        var rlines = TextLayouter.Layout(LayoutG, rt, thinkBodyFont, Math.Max(80, rw - 12), thinkLineH);
                        int rh = rlines.Count * thinkLineH + 12;
                        var rb = new Block();
                        rb.User = false;
                        rb.Kind = 3;
                        rb.Key = hb.Key;
                        rb.Text = rt;
                        rb.X = colX + 12;
                        rb.Y = y;
                        rb.W = rw;
                        rb.H = rh;
                        rb.SelId = hb.Key + "|r";
                        rb.Lines = rlines;
                        rb.Font = thinkBodyFont;
                        rb.LineH = thinkLineH;
                        rb.TextX = 12;
                        rb.TextY = 4;
                        blocks.Add(rb);
                        y += rh + 8;
                    }
                    if (hasSteps)
                    {
                        int bh = ev.steps.Count * 24 + 4;
                        var tb = new Block();
                        tb.User = false;
                        tb.Kind = 2;
                        tb.Key = hb.Key;
                        tb.Steps = ev.steps;
                        tb.X = colX + 12;
                        tb.Y = y;
                        tb.W = colW - 20;
                        tb.H = bh;
                        blocks.Add(tb);
                        y += bh + 8;
                    }
                    y += 2;
                }
                if (!string.IsNullOrEmpty(ev.text)) AddReplyBlocks(ev, colX, colW, ref y, true);
            }
        }

        private void Recalc()
        {
            blocks.Clear();
            int y = PadTop;
            if (events.Count == 0)
            {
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
            if (DshMode)
            {
                int dmax = (int)(colW * 0.68) - 32;
                if (dmax < 60) dmax = 60;
                var turns = BuildTurns();
                for (int ti = 0; ti < turns.Count; ti++)
                {
                    var turn = turns[ti];
                    for (int ei = turn.Start; ei < turn.End; ei++)
                    {
                        var uev = events[ei];
                        if (uev.role == "user") AddUserBubble(uev, dmax, colX, colW, ref y);
                    }
                    if (turn.Assistants.Count == 0) continue;
                    if (!turn.HasProcess)
                    {
                        foreach (var a in turn.Assistants)
                            if (!string.IsNullOrEmpty(a.text)) AddReplyBlocks(a, colX, colW, ref y, true);
                        continue;
                    }
                    if (transcriptView == "verbose")
                    {
                        RenderVerboseTurn(turn, colX, colW, ref y);
                        continue;
                    }
                    bool expanded = TurnExpanded(turn, ti, turns.Count);
                    AddFoldRow(turn, expanded, ref y, colX, colW);
                    var groups = BuildTurnGroups(turn);
                    if (!expanded)
                    {
                        // 收起后按设置保留回复：全部回复 / 仅最终回答
                        foreach (var g in groups)
                        {
                            if (!g.IsReply) continue;
                            if (foldedReplies == "all" || g.IsFinalReply)
                                AddReplyBlocks(g.ReplyEv, colX, colW, ref y, true);
                        }
                        y += 6;
                        continue;
                    }
                    foreach (var g in groups)
                    {
                        if (g.IsReply)
                        {
                            AddReplyBlocks(g.ReplyEv, colX, colW, ref y, true);
                            continue;
                        }
                        bool gExp = GroupExpanded(g, turn);
                        AddGroupHeader(g, gExp, ref y, colX, colW);
                        if (gExp)
                        {
                            for (int ii = 0; ii < g.Items.Count; ii++)
                            {
                                var it = g.Items[ii];
                                if (it.Type == 0)
                                    AddReasonRow(it.Ev, "R:" + g.Key + "|" + ii, IsLiveEv(it.Ev), ref y, colX, colW);
                                else
                                    AddStepsList(it.Ev.steps, "S:" + g.Key + "|" + ii, ref y, colX, colW);
                            }
                        }
                        else if (SettledPreview && !g.Live && !string.IsNullOrEmpty(g.Preview))
                        {
                            AddReasonPreview(g, ref y, colX, colW);
                        }
                        y += 4;
                    }
                    y += 4;
                }
                SetContentHeight(y + 10);
                // 工作模式重排（展开/收起折叠项、新消息等）后同步刷新搜索命中，避免旧下标框到“已完成”折叠行
                if (searchQuery.Length > 0)
                {
                    RecomputeSearchHits();
                    if (SearchUpdated != null) SearchUpdated();
                }
                return;
            }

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
            Recalc();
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
                Capture = true;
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
                Capture = false;
                if (selAId == selBId && selAOff == selBOff) { selAId = selBId = null; }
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
            if (k.StartsWith("T:"))
            {
                var tb = FindBlockByKey(k);
                bool curT = tb != null && tb.Open;
                turnOpen[k] = !curT;
            }
            else if (k.StartsWith("G:"))
            {
                var gb = FindBlockByKey(k);
                bool curG = gb != null && gb.Open;
                groupOpen[k] = !curG;
            }
            else
            {
                bool cur;
                if (!thinkOpen.TryGetValue(k, out cur)) cur = IsThinkOpenKey(k, false);
                thinkOpen[k] = !cur;
            }
            bool stick = AtBottom();
            Recalc();
            if (stick) ScrollToBottom();
            Invalidate();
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
            for (int bi = 0; bi < blocks.Count; bi++)
            {
                var b = blocks[bi];
                int by = b.Y + sy;
                if (by + b.H + TimeH < -20 || by > ClientSize.Height + 20) continue;
                if (DshMode && !b.User && (b.Kind == 6 || b.Kind == 7))
                {
                    bool hov = thinkHoverKey == b.Key;
                    Color cc = hov ? Theme.TextSec : Theme.TextTer;
                    using (var pen = new Pen(cc, 1.4f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                        int cxm = b.X + 4, cym = by + (b.H / 2) - 1;
                        if (b.Open)
                            g.DrawLines(pen, new Point[] { new Point(cxm - 3, cym - 2), new Point(cxm, cym + 1), new Point(cxm + 3, cym - 2) });
                        else
                            g.DrawLines(pen, new Point[] { new Point(cxm - 2, cym - 3), new Point(cxm + 1, cym), new Point(cxm - 2, cym + 3) });
                    }
                    int lx6 = b.X + 14 + (b.Live ? 22 : 0);
                    TextRenderer.DrawText(g, b.Text ?? "", thinkLabelFont, new Rectangle(lx6, by, b.W - (lx6 - b.X), b.H), hov ? Theme.TextSec : Theme.TextTer,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                    if (b.Live) DrawLiveDots(g, b.X + 14f, by + b.H / 2f, NowMs(), Theme.AccentInk);
                }
                else if (DshMode && !b.User && b.Kind == 8)
                {
                    // 已结算思考的首行预览（收起时显示）
                    using (var lb = new SolidBrush(Theme.ThinkLine))
                        g.FillRectangle(lb, b.X + 16, by + 4, 1, Math.Max(4, b.H - 8));
                    TextRenderer.DrawText(g, b.Text ?? "", thinkLabelFont, new Rectangle(b.X + 26, by, b.W - 26, b.H), Theme.ThinkText,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else if (DshMode && !b.User && b.Kind == 1)
                {
                    bool hov = thinkHoverKey == b.Key;
                    Color cc = hov ? Theme.TextSec : Theme.TextTer;
                    if (b.HasBody)
                    {
                        using (var pen = new Pen(cc, 1.4f))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                            int cxm = b.X + 4, cym = by + 11;
                            if (b.Open)
                                g.DrawLines(pen, new Point[] { new Point(cxm - 3, cym - 2), new Point(cxm, cym + 1), new Point(cxm + 3, cym - 2) });
                            else
                                g.DrawLines(pen, new Point[] { new Point(cxm - 2, cym - 3), new Point(cxm + 1, cym), new Point(cxm - 2, cym + 3) });
                        }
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
                    if (b.Live) lx += 22;
                    TextRenderer.DrawText(g, label, thinkLabelFont, new Rectangle(lx, by, b.W - (lx - b.X), b.H), hov ? Theme.TextSec : Theme.TextTer,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else if (DshMode && !b.User && b.Kind == 3)
                {
                    // 思考正文：左侧细竖线 + 低对比度文字，和行动列表区分开
                    using (var lb = new SolidBrush(Theme.ThinkBodyLine))
                        g.FillRectangle(lb, b.X + 2, by + 6, 1, Math.Max(4, b.H - 12));
                    DrawSelectable(g, b, by, thinkBodyFont, Theme.ThinkBodyText);
                }
                else if (DshMode && !b.User && b.Kind == 2)
                {
                    if (b.Steps != null && b.Steps.Count > 0)
                    {
                        // 竖向连接线：把每一步串成一条行动轨迹
                        using (var lb = new SolidBrush(Theme.ThinkBodyLine))
                            g.FillRectangle(lb, b.X + 2, by + 8, 1, Math.Max(4, b.Steps.Count * 24 - 16));
                        for (int i = 0; i < b.Steps.Count; i++)
                        {
                            var st = b.Steps[i];
                            int ry = by + i * 24;
                            using (var db = new SolidBrush(st.Ok ? Theme.Ok : Theme.Danger))
                                g.FillEllipse(db, b.X, ry + 9, 5, 5);
                            string nm = string.IsNullOrEmpty(st.Label) ? (st.Name ?? "") : st.Label;
                            var nsz = TextRenderer.MeasureText(nm, thinkFont, new Size(10000, 100), TextFormatFlags.NoPadding);
                            int nx = b.X + 14;
                            TextRenderer.DrawText(g, nm, thinkFont, new Rectangle(nx, ry, Math.Min(nsz.Width, 180), 24),
                                Theme.StepText, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                            int used = Math.Min(nsz.Width, 180);
                            string el = FmtElapsed(st.Ms);
                            int ew = 0;
                            if (el.Length > 0)
                            {
                                var esz = TextRenderer.MeasureText(el, thinkLabelFont, new Size(10000, 100), TextFormatFlags.NoPadding);
                                ew = esz.Width;
                                TextRenderer.DrawText(g, el, thinkLabelFont, new Rectangle(b.X + b.W - ew, ry, ew, 24), Theme.TextTer,
                                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                            }
                            string detail = st.Detail ?? "";
                            if (detail.Length > 0)
                            {
                                int dx = nx + used + 10;
                                int dw = b.X + b.W - ew - 10 - dx;
                                if (dw > 24)
                                    TextRenderer.DrawText(g, detail, thinkLabelFont, new Rectangle(dx, ry, dw, 24), Theme.ThinkText,
                                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                            }
                        }
                    }
                }
                else if (DshMode && !b.User)
                {
                    if (b.ShowLabel || b.Kind == 0)
                    {
                        string pname = string.IsNullOrEmpty(b.PersonaName) ? ActivePersonaName : b.PersonaName;
                        if (pname.Length == 0) pname = "助手";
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
            DrawScroll(g);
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
        public static DocRow KV(string k, string v) { var r = new DocRow(); r.Kind = 1; r.Label = k; r.Text = v; return r; }
        public static DocRow KVN(string k, string v, string n) { var r = new DocRow(); r.Kind = 1; r.Label = k; r.Text = v; r.Note = n; return r; }
        public static DocRow P(string t) { var r = new DocRow(); r.Kind = 2; r.Text = t; return r; }
        public static DocRow Item(string t, string n) { var r = new DocRow(); r.Kind = 4; r.Text = t; r.Note = n; return r; }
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

    public class OverviewPage : Panel
    {
        private TabBar tabs;
        private DocView doc;
        private int current = 0;

        public OverviewPage()
        {
            BackColor = Theme.WinBg;
            doc = new DocView();
            doc.Dock = DockStyle.Fill;
            tabs = new TabBar();
            tabs.Dock = DockStyle.Top;
            tabs.SetTabs(new List<string> { "模型分工", "模型服务" });
            tabs.SelectedChanged += delegate(int i) { current = i; RefreshData(); };
            Controls.Add(doc);
            Controls.Add(tabs);
        }

        public void Activate() { RefreshData(); }

        private void RefreshData()
        {
            int tab = current;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<DocRow> rows;
                try { rows = tab == 0 ? BuildRouting() : BuildServices(); }
                catch (Exception ex)
                {
                    rows = new List<DocRow>();
                    rows.Add(DocRow.P("读取失败：" + ex.Message));
                }
                Ui.Invoke(doc, delegate { if (!doc.IsDisposed && current == tab) doc.SetRows(rows); });
            });
        }

        private static DocRow BindRow(string label, Dictionary<string, object> bindings,
            Dictionary<string, Dictionary<string, object>> modelsById,
            Dictionary<string, Dictionary<string, object>> providers, string key)
        {
            string id = "";
            if (bindings != null && bindings.ContainsKey(key) && bindings[key] != null)
                id = Convert.ToString(bindings[key]);
            if (string.IsNullOrEmpty(id)) return DocRow.KV(label, "未配置");
            Dictionary<string, object> m;
            if (!modelsById.TryGetValue(id, out m)) return DocRow.KV(label, id);
            Dictionary<string, object> pv;
            string pname = "";
            if (providers.TryGetValue(J.S(m, "provider"), out pv)) pname = J.S(pv, "name");
            return DocRow.KVN(label, J.S(m, "name") + " · " + J.S(m, "model"), pname);
        }

        private static List<DocRow> BuildRouting()
        {
            var mc = Api.CoreObj("/api/model-config");
            var st = Api.CoreObj("/api/status");
            var rows = new List<DocRow>();

            var providers = new Dictionary<string, Dictionary<string, object>>();
            foreach (var p in J.ListOf(mc, "providers")) providers[J.S(p, "id")] = p;
            var modelsById = new Dictionary<string, Dictionary<string, object>>();
            foreach (var m in J.ListOf(mc, "models")) modelsById[J.S(m, "id")] = m;
            var bindings = J.ObjF(mc, "bindings");

            rows.Add(DocRow.H("模型分工"));
            rows.Add(BindRow("对话模型", bindings, modelsById, providers, "chat"));
            rows.Add(BindRow("向量模型", bindings, modelsById, providers, "embedding"));
            rows.Add(BindRow("重排序模型", bindings, modelsById, providers, "rerank"));
            rows.Add(BindRow("图像生成模型", bindings, modelsById, providers, "image"));
            rows.Add(BindRow("语音识别模型", bindings, modelsById, providers, "stt"));
            rows.Add(BindRow("语音合成模型", bindings, modelsById, providers, "tts"));

            rows.Add(DocRow.Gap(6));
            rows.Add(DocRow.H("使用配置"));
            var clock = J.ObjF(st, "clock");
            string lt = J.S(clock, "local");
            if (lt.Length > 0) lt = lt + "  " + J.S(clock, "weekday");
            rows.Add(DocRow.KV("当前时间", lt.Length > 0 ? lt : "—"));
            rows.Add(DocRow.KV("当前人格", J.S(st, "personaName") + "（" + J.S(st, "persona") + "）"));
            string perm = J.S(st, "permission");
            string permText = perm == "full" ? "工具可直接执行（full）" : perm == "ask" ? "安全工具可直接执行（ask）" : perm == "off" ? "工具已关闭（off）" : perm;
            rows.Add(DocRow.KV("会话权限", permText));
            var mem = J.ObjF(st, "memory");
            rows.Add(DocRow.KV("记忆", J.S(mem, "files") + " 个文件 · " + Ui.FormatBytes(J.N(mem, "bytes"))));
            return rows;
        }

        private static List<DocRow> BuildServices()
        {
            var mc = Api.CoreObj("/api/model-config");
            var rows = new List<DocRow>();
            var provs = J.ListOf(mc, "providers");
            var pnames = new Dictionary<string, string>();
            rows.Add(DocRow.H("模型服务"));
            foreach (var p in provs)
            {
                string pid = J.S(p, "id");
                string nm = J.S(p, "name");
                pnames[pid] = nm;
                string head = nm + "  ·  " + J.S(p, "protocol");
                string note = J.S(p, "base_url") + "  ·  " + (J.B(p, "enabled") ? "已启用" : "已停用")
                    + (J.B(p, "has_key") ? "  ·  密钥已配置" : "  ·  未配置密钥");
                string px = J.S(p, "proxy_url");
                if (px.Length > 0) note += "  ·  代理 " + px;
                rows.Add(DocRow.Item(head, note));
            }
            rows.Add(DocRow.Gap(8));
            rows.Add(DocRow.H("模型"));
            foreach (var m in J.ListOf(mc, "models"))
            {
                string pname;
                if (!pnames.TryGetValue(J.S(m, "provider"), out pname)) pname = J.S(m, "provider");
                string head = J.S(m, "name") + "  →  " + J.S(m, "model");
                string note = J.S(m, "type") + "  ·  " + (J.B(m, "enabled") ? "已启用" : "未启用") + "  ·  " + pname;
                rows.Add(DocRow.Item(head, note));
            }
            return rows;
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

        private void RefreshList()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var st = Api.CoreObj("/api/status");
                    var rows = new List<DocRow>();
                    rows.Add(DocRow.H("插件管理"));
                    foreach (var p in J.ListOf(st, "plugins"))
                    {
                        if (J.B(p, "builtin")) continue;
                        string name = J.S(p, "name");
                        string id = J.S(p, "id");
                        string desc = J.S(p, "description");
                        string state = J.B(p, "enabled") ? "已启用" : "已停用";
                        string ver = J.S(p, "version");
                        string note = id + "  ·  v" + ver + "  ·  " + state;
                        if (desc.Length > 0) note += "  ·  " + desc;
                        rows.Add(DocRow.Item(name + "  ·  " + state, note));
                    }
                    Ui.Invoke(doc, delegate { if (current == 0) doc.SetRows(rows); });
                }
                catch (Exception ex)
                {
                    var rows = new List<DocRow>();
                    rows.Add(DocRow.P("读取插件列表失败：" + ex.Message));
                    Ui.Invoke(doc, delegate { if (current == 0) doc.SetRows(rows); });
                }
            });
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
    public class SettingsPage : Panel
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
        private bool segDirty = false;
        private string segStatus = "";
        private int segStatusKind = 0; // 0 普通/未保存, 1 成功, 2 错误
        private bool hoverSegToggle = false, hoverSegSave = false, hoverSegReset = false;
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
        private readonly string[] appearanceValues = { "light", "default", "dark", "system" };
        private readonly string[] appearanceLabels = { "浅色", "墨蓝", "深色", "跟随系统" };
        private readonly string[] accentValues = { "blue", "purple", "cyan", "pink", "gray" };
        private readonly string[] accentLabels = { "蓝", "紫", "青", "粉", "灰" };
        private string appearance = "light";
        private string accent = "blue";
        private int hoverAccent = -1;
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
                string path = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "plugin.yaml"));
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
                segDirty = true;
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
            segDirty = false;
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
                var root = new Dictionary<string, object>();
                root["seg"] = seg;
                string path = SegPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, new JavaScriptSerializer().Serialize(root), new UTF8Encoding(false));
                SegMaxLength = ml;
                SegRegex = rx;
                SegCleanup = cl;
                segSyncing = true;
                segMaxBox.Text = ml.ToString();
                segRegexBox.Text = rxInner;
                segCleanupBox.Text = clInner;
                segSyncing = false;
                segDirty = false;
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
            segStatus = "";
            segStatusKind = 0;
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
            if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            if (Closed != null) Closed();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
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
                    // 默认：Halcyon 四角星
                    using (var p = Ui.Sparkle(new RectangleF(cx - 8, cy - 8, 16, 16)))
                    using (var b = new SolidBrush(col)) g.FillPath(b, p);
                }
                else if (i == 2)
                {
                    // 深色：月亮
                    using (var b = new SolidBrush(col)) g.FillEllipse(b, cx - 8, cy - 8, 16, 16);
                    using (var b = new SolidBrush(cardFill)) g.FillEllipse(b, cx - 2, cy - 10, 14, 14);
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
            return new Rectangle(c.X + 24, last.Bottom + 46, c.Width - 48, 62);
        }

        private Rectangle AccentChipRect(int i)
        {
            var r = AccentRowRect();
            const int cw = 48, ch = 32, gap = 6;
            int total = accentValues.Length * cw + (accentValues.Length - 1) * gap;
            int x = r.Right - total + i * (cw + gap);
            return new Rectangle(x, r.Y + (r.Height - ch) / 2, cw, ch);
        }

        private void DrawAccentPicker(Graphics g)
        {
            var r = AccentRowRect();
            TextRenderer.DrawText(g, "强调色", rowTitleFont, new Rectangle(r.X, r.Y + 10, r.Width - 280, 22), Theme.TextPri,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "只改变选中态、按钮、链接等强调色，不影响明暗", rowDescFont,
                new Rectangle(r.X, r.Y + 33, r.Width - 280, 18), Theme.TextTer,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            for (int i = 0; i < accentValues.Length; i++)
            {
                var cr = AccentChipRect(i);
                bool sel = accent == accentValues[i];
                bool hov = hoverAccent == i;
                Color fill = sel ? Theme.SideSel : (hov ? Theme.PillHover : Theme.PanelBg);
                using (var path = Ui.RoundRect(cr, 10))
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var path = Ui.RoundRect(cr, 10))
                using (var pen = new Pen(sel ? Theme.AccentLine : (hov ? Theme.PillHoverBorder : Theme.PillBorder), sel ? 1.4f : 1f))
                    g.DrawPath(pen, path);
                Color sw = Theme.AccentSwatch(accentValues[i]);
                int dotX = cr.X + 9, dotY = cr.Y + (cr.Height - 12) / 2;
                using (var b = new SolidBrush(sw)) g.FillEllipse(b, dotX, dotY, 12, 12);
                if (sel)
                {
                    using (var pen = new Pen(Theme.AccentInk, 1.2f))
                        g.DrawEllipse(pen, dotX - 2.5f, dotY - 2.5f, 17, 17);
                }
                TextRenderer.DrawText(g, accentLabels[i], pillFont,
                    new Rectangle(dotX + 18, cr.Y, cr.Width - 30, cr.Height),
                    sel ? Theme.TextPri : (hov ? Theme.TextPri : Theme.TextSec),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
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

        private int FontFamilyFocusIndex()
        {
            return appearanceValues.Length + accentValues.Length;
        }

        private int FocusCount()
        {
            if (active == 0) return 7;                           // 启动默认页面下拉+三个开关+关闭窗口两项+繁忙时的发送行为
            if (active == 1) return 4 + accentValues.Length + 4; // 外观4+强调色N+对话字体下拉+字号±+覆盖工作模式AI
            if (active == 2) return 5;                            // 两种模式均 5 项
            return 0;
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
                if (a < accentValues.Length) return AccentChipRect(a);
                int f = a - accentValues.Length;
                if (f == 0) return FontFamilySelectRect();
                if (f == 1) return FontMinusRect();
                if (f == 2) return FontPlusRect();
                if (f == 3) return OverrideDshToggleRect();
            }
            else if (active == 2)
            {
                if (i == 0) return RowRect(0);
                if (i == 1) return RowRect(1);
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
                if (a < accentValues.Length) { SetAccent(accentValues[a]); return; }
                int f = a - accentValues.Length;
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
                        segDirty = true;
                        if (segStatusKind != 2) { segStatus = "有未保存的更改"; segStatusKind = 0; }
                        LayoutSegControls();
                        Invalidate();
                    }
                    else if (i == 3) SaveSeg();
                    else if (i == 4) ResetSeg();
                }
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
            string ver = "版本 " + AppVersion();
            var vsz = TextRenderer.MeasureText(ver, pillFont, Size.Empty, TextFormatFlags.NoPadding);
            int vw = vsz.Width + 28, vh = 28;
            var vr = new Rectangle(cx - vw / 2, top + 86 + nsz.Height + 14, vw, vh);
            using (var path = Ui.RoundRect(vr, 14))
            using (var b = new SolidBrush(Theme.SideSel)) g.FillPath(b, path);
            using (var path = Ui.RoundRect(vr, 14))
            using (var pen = new Pen(Theme.SideSelLine, 1f)) g.DrawPath(pen, path);
            TextRenderer.DrawText(g, ver, pillFont, vr, Theme.AccentInk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            string sub = "WL桌面控制台";
            var ssz = TextRenderer.MeasureText(sub, aboutSubFont, Size.Empty, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, sub, aboutSubFont,
                new Rectangle(c.X, vr.Bottom + 14, c.Width, ssz.Height), Theme.TextTer,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int cardW = Math.Min(c.Width - 96, 420);
            var card = new Rectangle(cx - cardW / 2, vr.Bottom + 56, cardW, 3 * 44 + 12);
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
                var fr = FocusRect(kbdFocus);
                bool visible = active == 0 ? GeneralClipRect().Contains(fr) : !fr.IsEmpty;
                if (visible) DrawFocusRing(g, fr);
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
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hn = -1, ha = -1, hr = -1, hs = -1, hm = -1;
            bool hc = false, hst = false, hss = false, hsr = false;
            int hfs = -1, hsm = -1, hac = -1, hco = -1, hfm = -1, hbe = -1;
            bool has = false, hssel = false, hlaunch = false, hend = false, hfsel = false, hcov = false;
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
                            if (AccentChipRect(i).Contains(e.Location)) { hac = i; break; }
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
            }
            if (hn != hoverNav || ha != hoverApp || hr != hoverRow || hs != hoverSetting || hm != hoverMenu || hc != hoverClose ||
                hst != hoverSegToggle || hss != hoverSegSave || hsr != hoverSegReset ||
                hfs != hoverFontStep || hsm != hoverStartMenu || hssel != hoverStartSelect ||
                hfsel != hoverFontSelect || hfm != hoverFontMenu ||
                has != hoverAutoStart || hlaunch != hoverLaunchTrunk || hac != hoverAccent || hco != hoverCloseOpt || hend != hoverEndTrunk ||
                hcov != hoverOverrideDsh || hbe != hoverBusyOpt)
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
                Cursor = (hn >= 0 || ha >= 0 || hr >= 0 || hs >= 0 || hm >= 0 || hc || hst || hss || hsr ||
                          hfs >= 0 || hsm >= 0 || hssel || hfsel || hfm >= 0 || has || hlaunch || hend || hcov || hac >= 0 || hco >= 0 || hbe >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverNav != -1 || hoverApp != -1 || hoverRow != -1 || hoverSetting != -1 || hoverMenu != -1 || hoverClose ||
                hoverSegToggle || hoverSegSave || hoverSegReset ||
                hoverFontStep != -1 || hoverStartMenu != -1 || hoverStartSelect || hoverFontSelect || hoverFontMenu != -1 ||
                hoverAutoStart || hoverLaunchTrunk || hoverEndTrunk || hoverOverrideDsh || hoverAccent != -1 || hoverCloseOpt != -1 || hoverBusyOpt != -1)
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
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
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
                        LayoutSegControls();
                        Invalidate();
                    }
                    return;
                }
            }
            if (active == 0)
            {
                if (!GeneralClipRect().Contains(e.Location)) return;
                if (StartSelectRect().Contains(e.Location))
                {
                    openStartPage = true;
                    hoverStartMenu = -1;
                    kbdFocus = 0;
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
                    if (AccentChipRect(i).Contains(e.Location))
                    {
                        SetAccent(accentValues[i]);
                        return;
                    }
                }
                if (FontFamilySelectRect().Contains(e.Location))
                {
                    openFontMenu = true;
                    hoverFontMenu = -1;
                    kbdFocus = FontFamilyFocusIndex();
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
                        kbdFocus = i;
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
                    segDirty = true;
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (active != 0) return;
            int max = GeneralMaxScroll();
            if (max <= 0) return;
            int ns = generalScroll - (e.Delta / 120) * 56;
            if (ns < 0) ns = 0;
            if (ns > max) ns = max;
            if (ns == generalScroll) return;
            generalScroll = ns;
            Invalidate();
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

    public class PersonaMemoryPage : Panel
    {
        private TabBar tabs;
        private Panel personaView;
        private Label head;
        private TextBox promptBox;
        private Label foot;
        private Button saveBtn;
        private DocView memView;
        private int current = 0;
        private string personaId = "";
        private string personaRevision = "";
        private bool loadingText = false;
        private bool saving = false;

        public PersonaMemoryPage()
        {
            BackColor = Theme.WinBg;

            tabs = new TabBar();
            tabs.Dock = DockStyle.Top;
            tabs.SetTabs(new List<string> { "人格配置", "记忆管理" });
            tabs.SelectedChanged += delegate(int i) { current = i; ShowTab(); };

            memView = new DocView();
            memView.Dock = DockStyle.Fill;
            memView.Visible = false;

            personaView = new Panel();
            personaView.Dock = DockStyle.Fill;
            personaView.BackColor = Theme.WinBg;

            var headHost = new Panel();
            headHost.Dock = DockStyle.Top;
            headHost.Height = 54;
            headHost.BackColor = Theme.WinBg;
            headHost.Padding = new Padding(26, 10, 22, 10);

            head = new Label();
            head.AutoSize = false;
            head.Dock = DockStyle.Fill;
            head.TextAlign = ContentAlignment.MiddleLeft;
            head.ForeColor = Theme.TextSec;
            head.Font = new Font("Microsoft YaHei UI", 9.5F);
            head.BackColor = Theme.WinBg;
            head.Text = "人格配置";

            saveBtn = new Button();
            saveBtn.Text = "保存";
            saveBtn.Width = 84;
            saveBtn.Height = 30;
            saveBtn.FlatStyle = FlatStyle.Flat;
            saveBtn.FlatAppearance.BorderSize = 0;
            saveBtn.BackColor = Theme.Accent;
            saveBtn.ForeColor = Theme.OnAccent;
            saveBtn.Font = new Font("Microsoft YaHei UI", 9F);
            saveBtn.Cursor = Cursors.Hand;
            saveBtn.Dock = DockStyle.Right;
            saveBtn.Click += delegate { SavePersona(); };

            headHost.Controls.Add(head);
            headHost.Controls.Add(saveBtn);

            var boxWrap = new Panel();
            boxWrap.Dock = DockStyle.Fill;
            boxWrap.BackColor = Theme.WinBg;
            boxWrap.Padding = new Padding(26, 4, 20, 8);

            promptBox = new TextBox();
            promptBox.Dock = DockStyle.Fill;
            promptBox.Multiline = true;
            promptBox.AcceptsReturn = true;
            promptBox.ScrollBars = ScrollBars.Vertical;
            promptBox.BorderStyle = BorderStyle.None;
            promptBox.BackColor = Theme.InputBg;
            promptBox.ForeColor = Theme.TextPri;
            promptBox.Font = new Font("Microsoft YaHei UI", 10F);
            promptBox.TextChanged += delegate
            {
                if (loadingText || saving) return;
                foot.Text = "有未保存的修改";
            };
            boxWrap.Controls.Add(promptBox);

            foot = new Label();
            foot.Dock = DockStyle.Bottom;
            foot.Height = 30;
            foot.Padding = new Padding(28, 0, 0, 0);
            foot.TextAlign = ContentAlignment.MiddleLeft;
            foot.ForeColor = Theme.TextTer;
            foot.Font = new Font("Microsoft YaHei UI", 8.5F);
            foot.BackColor = Theme.WinBg;
            foot.Text = "";

            personaView.Controls.Add(boxWrap);
            personaView.Controls.Add(headHost);
            personaView.Controls.Add(foot);

            Controls.Add(memView);
            Controls.Add(personaView);
            Controls.Add(tabs);
            memView.Visible = false;
        }

        public void Activate()
        {
            if (current == 0) LoadPersona();
            else LoadMemory();
        }

        private void ShowTab()
        {
            personaView.Visible = current == 0;
            memView.Visible = current == 1;
            if (current == 0) LoadPersona();
            else LoadMemory();
        }

        private void LoadPersona()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var mc = Api.CoreObj("/api/model-config");
                    var st = Api.CoreObj("/api/status");
                    string pid = J.S(mc, "activePersona");
                    if (pid.Length == 0) pid = J.S(st, "persona");
                    var pd = Api.CoreObj("/api/persona?id=" + Uri.EscapeDataString(pid));
                    string prompt = J.S(pd, "prompt");
                    string rev = J.S(pd, "revision");
                    string pname = J.S(st, "personaName");
                    Ui.Invoke(this, delegate
                    {
                        personaId = pid;
                        personaRevision = rev;
                        loadingText = true;
                        promptBox.Text = prompt;
                        loadingText = false;
                        head.Text = "人格 · " + pname + "（" + pid + "）";
                        foot.Text = "已保存";
                    });
                }
                catch (Exception ex)
                {
                    Ui.Invoke(this, delegate { foot.Text = "读取失败：" + ex.Message; });
                }
            });
        }

        private void SavePersona()
        {
            if (saving || personaId.Length == 0) return;
            string text = promptBox.Text;
            if (text.Trim().Length == 0) { foot.Text = "人格内容不能为空"; return; }
            saving = true;
            foot.Text = "保存中…";
            string pid = personaId;
            string rev = personaRevision;
            string prompt = text;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var body = new Dictionary<string, object>();
                    body["id"] = pid;
                    body["prompt"] = prompt;
                    body["revision"] = rev;
                    var js = new JavaScriptSerializer();
                    Api.CorePost("/api/persona", js.Serialize(body));
                    var pd = Api.CoreObj("/api/persona?id=" + Uri.EscapeDataString(pid));
                    string newRev = J.S(pd, "revision");
                    Ui.Invoke(this, delegate
                    {
                        saving = false;
                        personaRevision = newRev;
                        foot.Text = "已保存";
                    });
                }
                catch (Exception ex)
                {
                    Ui.Invoke(this, delegate { saving = false; foot.Text = "保存失败：" + ex.Message; });
                }
            });
        }

        private void LoadMemory()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var m = Api.CoreObj("/api/memory");
                    var rows = new List<DocRow>();
                    rows.Add(DocRow.H("记忆总览"));
                    rows.Add(DocRow.KV("根目录", J.S(m, "root")));
                    rows.Add(DocRow.KV("文件", J.S(m, "files") + " 个  ·  " + Ui.FormatBytes(J.N(m, "bytes"))));
                    var facts = J.ObjF(m, "facts");
                    rows.Add(DocRow.KV("独立事实", J.S(facts, "count") + " 条"));
                    var ss = J.ObjF(m, "sessions");
                    rows.Add(DocRow.KV("会话", J.S(ss, "count") + " 个"));
                    var su = J.ObjF(m, "summaries");
                    rows.Add(DocRow.KV("摘要", J.S(su, "count") + " 篇  ·  " + Ui.FormatBytes(J.N(su, "bytes"))));
                    rows.Add(DocRow.KV("状态", J.B(m, "busy") ? "忙碌中" : "空闲"));
                    rows.Add(DocRow.Gap(8));
                    rows.Add(DocRow.H("会话列表"));
                    foreach (var s in J.ListOf(ss, "items"))
                    {
                        string nm = J.S(s, "name");
                        if (nm.Length == 0) nm = J.S(s, "id");
                        string note = Ui.FormatBytes(J.N(s, "bytes")) + "  ·  更新于 " + Ui.FmtLocal(J.S(s, "updated_at"));
                        rows.Add(DocRow.Item(nm, note));
                    }
                    Ui.Invoke(memView, delegate { if (current == 1) memView.SetRows(rows); });
                }
                catch (Exception ex)
                {
                    var rows = new List<DocRow>();
                    rows.Add(DocRow.P("读取失败：" + ex.Message));
                    Ui.Invoke(memView, delegate { if (current == 1) memView.SetRows(rows); });
                }
            });
        }
    }

    // 会话切换下拉：列出全部会话（含网页端、QQ 等其它前端产生的历史），点一条就切过去看
    public class SessionPopup : Form
    {
        private readonly List<SessionItem> items;
        private readonly string activeId;
        private readonly Action<string> onPick;
        private readonly ListBox list;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font subFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font timeFont = new Font("Microsoft YaHei UI", 7.5F);
        private int hover = -1;

        public SessionPopup(List<SessionItem> items, string activeId, Action<string> onPick)
        {
            this.items = items ?? new List<SessionItem>();
            this.activeId = activeId ?? "";
            this.onPick = onPick;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.PopupBorder;
            Padding = new Padding(1);
            DoubleBuffered = true;
            Width = 330;
            int n = Math.Max(1, Math.Min(this.items.Count, 8));
            Height = n * 56 + 8;

            list = new ListBox();
            list.Dock = DockStyle.Fill;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Theme.PopupBg;
            list.ForeColor = Theme.TextPri;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = 54;
            list.IntegralHeight = false;
            list.DrawItem += DrawItem;
            list.MouseMove += delegate(object s, MouseEventArgs me)
            {
                int idx = list.IndexFromPoint(me.Location);
                if (idx != hover) { hover = idx; list.Invalidate(); }
            };
            list.MouseLeave += delegate { if (hover != -1) { hover = -1; list.Invalidate(); } };
            list.Click += delegate(object s, EventArgs me)
            {
                var mp = list.PointToClient(Cursor.Position);
                int idx = list.IndexFromPoint(mp);
                if (idx >= 0) Pick(idx);
            };
            foreach (var it in this.items) list.Items.Add(it);
            Controls.Add(list);
            Deactivate += delegate { Close(); };
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
        }

        private void Pick(int idx)
        {
            if (idx < 0 || idx >= items.Count) return;
            string id = items[idx].Id;
            Close();
            if (onPick != null) onPick(id);
        }

        private void DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= items.Count) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Theme.PopupBg)) g.FillRectangle(bg, e.Bounds);
            var it = items[e.Index];
            bool sel = it.Id == activeId;
            bool hov = e.Index == hover;
            var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 4, e.Bounds.Width - 12, 46);
            if (sel || hov)
            {
                using (var p = Ui.RoundRect(r, 10))
                using (var b = new SolidBrush(sel ? Theme.SideSel : Theme.SideHover))
                    g.FillPath(b, p);
            }
            string title = string.IsNullOrEmpty(it.Title) ? (it.Name ?? it.Id ?? "") : it.Title;
            string t = FmtLocal(it.UpdatedAt);
            int tw = 0;
            if (t.Length > 0)
            {
                var tsz = TextRenderer.MeasureText(t, timeFont);
                tw = tsz.Width + 10;
                TextRenderer.DrawText(g, t, timeFont, new Rectangle(r.Right - tsz.Width - 10, r.Y + 8, tsz.Width, 18), Theme.TextTer,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            TextRenderer.DrawText(g, title, titleFont, new Rectangle(r.X + 12, r.Y + 5, r.Width - 24 - tw, 20),
                sel ? Theme.TextPri : Theme.TextSec, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            string pv = it.Preview ?? "";
            if (pv.Length == 0) pv = it.Platform == "qq" ? "QQ 会话" : "暂无消息";
            TextRenderer.DrawText(g, pv, subFont, new Rectangle(r.X + 12, r.Y + 25, r.Width - 24, 18), Theme.TextTer,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        private static string FmtLocal(string iso)
        {
            if (string.IsNullOrEmpty(iso)) return "";
            DateTime d;
            if (DateTime.TryParse(iso, null, System.Globalization.DateTimeStyles.RoundtripKind, out d))
            {
                var lt = d.ToLocalTime();
                return lt.Date == DateTime.Today ? lt.ToString("HH:mm") : lt.ToString("MM-dd HH:mm");
            }
            return "";
        }

        public void ShowBelow(Point screenPt)
        {
            var wa = Screen.FromPoint(screenPt).WorkingArea;
            int x = Math.Max(wa.Left + 4, Math.Min(screenPt.X, wa.Right - Width - 4));
            int y = screenPt.Y;
            if (y + Height > wa.Bottom - 4) y = Math.Max(wa.Top + 4, screenPt.Y - Height - 40);
            Location = new Point(x, y);
            Show();
            Activate();
        }
    }

    public class ChatHeader : Control
    {
        private string session = "";
        private string status = "连接中…";
        private Color dot = Theme.Warn;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        private readonly Font chipFont = new Font("Microsoft YaHei UI", 8.5F);
        private readonly Font statusFont = new Font("Microsoft YaHei UI", 8.5F);
        private List<SessionItem> items = new List<SessionItem>();
        private string activeId = "";
        private Rectangle chipRect = Rectangle.Empty;
        private Rectangle statusRect = Rectangle.Empty;
        private bool statusActionable = false;
        private bool statusHover = false;
        private bool chipHover = false;
        private SessionPopup popup = null;
        private System.Windows.Forms.Timer dotTimer;
        public event Action<string> SessionPicked;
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

        public Rectangle StatusScreenRect()
        {
            if (statusRect.IsEmpty) return Rectangle.Empty;
            try { return RectangleToScreen(statusRect); } catch { return Rectangle.Empty; }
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

        public void SetStatusActionable(bool on)
        {
            statusActionable = on;
            if (!on && statusHover) { statusHover = false; Cursor = Cursors.Default; }
            Invalidate();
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
            chipRect = Rectangle.Empty;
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
        private List<QueueDock.Row> queueItems = new List<QueueDock.Row>();
        private QueueDock queueDock;
        private string busyEnter = "queue"; // 繁忙时的发送行为：queue 排队发送 / steer 插话发送
        private bool pinned = false;
        private string curId = null;
        private int hoverSession = -1;
        private string activePersonaId = "";
        private string activePersonaName = "";
        // 本地回显：刚发出去的图片按消息文本/时间挂回对应用户气泡（历史事件不存图片字节，重启后只留「[图片 N 张]」文字）
        private class SentEcho { public string Text; public string Key; public List<Image> Imgs; public DateTime At; public bool Used; }
        private readonly List<SentEcho> echoes = new List<SentEcho>();
        private readonly object echoLock = new object();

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

        private static List<TraceStep> ParseSteps(Dictionary<string, object> tr)
        {
            var sarr = tr != null && tr.ContainsKey("steps") ? tr["steps"] as object[] : null;
            if (sarr == null || sarr.Length == 0) return null;
            var res = new List<TraceStep>();
            foreach (var so in sarr)
            {
                var sd = so as Dictionary<string, object>;
                if (sd == null) continue;
                res.Add(new TraceStep { Name = J.S(sd, "name"), Label = J.S(sd, "label"), Category = J.S(sd, "category"), Ok = J.B(sd, "ok"), Ms = J.N(sd, "ms"), Detail = J.S(sd, "detail"), Action = J.S(sd, "action") });
            }
            return res;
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
                                personaName = ed.ContainsKey("persona_name") ? ed["persona_name"] as string : ""
                            };
                            if (role == "user") ev.images = ClaimEcho(text, ev.ts);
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
                            list.Add(new Evt { role = "assistant", text = ltxt, ts = "", id = "__live:" + lid, thinkMs = lms, steps = lsteps, reasoning = lrsn });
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
                            list.Add(new Evt { role = "assistant", text = live, ts = "", id = "__live", thinkMs = lms, steps = lsteps, reasoning = liveReason });
                        }
                    }
                    var last = list.Count > 0 ? list[list.Count - 1] : null;
                    int stepSum = 0;
                    for (int i = 0; i < list.Count; i++) if (list[i].steps != null) stepSum += list[i].steps.Count;
                    string sig = list.Count + "|" + (last != null ? (last.id ?? last.ts ?? "") : "") + "|" + liveChars + "|" + stepSum + "|" + liveMsMax / 1000 + "|" + reasonChars + "|" + qn + "|" + (canSteerNow ? "1" : "0") + "|" + qsig.ToString();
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
            activeRunning = running;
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
        // 无补丁（canSteer=false）、带图片或空闲时走排队，功能降级不影响其它能力。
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
                        if (!wasQueued) activeRunning = true;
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
                            if (ev2.TryGetWebMessageAsString() != "reauth") return;
                            Api.Login();
                            ApplyCookie();
                            TryConnect(pendingHash ?? "bindings");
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
                Color soft, softLine, softHover, softText;
                if (light)
                {
                    soft = Ui.Mix(Color.White, a, 0.12f);
                    softLine = Ui.Mix(Color.White, a, 0.32f);
                    softHover = Ui.Mix(Color.White, a, 0.20f);
                    softText = ink;
                }
                else
                {
                    soft = Ui.Mix(Theme.WinBg, a, 0.18f);
                    softLine = Ui.Mix(Theme.WinBg, a, 0.40f);
                    softHover = Ui.Mix(Theme.WinBg, a, 0.30f);
                    softText = Ui.Mix(ink, Color.White, 0.18f);
                }
                string hs = Theme.Hex(a), hs2 = Theme.Hex(a2), hink = Theme.Hex(ink);
                string hsoft = Theme.Hex(soft), hsoftLine = Theme.Hex(softLine), hsoftHover = Theme.Hex(softHover), hsoftText = Theme.Hex(softText);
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
                        + ".btn.primary{background:" + hs + "!important;border-color:" + hs + "!important;color:#fff!important}"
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

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            if (delta == 0) return false;
            Point pt = Control.MousePosition;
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
                    int lines = -(delta / 120) * 3;
                    SendMessage(tb.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)lines);
                    return true;
                }
                ScrollPanel sp = p as ScrollPanel;
                if (sp != null)
                {
                    sp.ScrollBy(-(delta / 120) * 72);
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
                parent != "windowsterminal" && parent != "code" && parent != "workbuddy" &&
                parent != "node" && parent != "bun") return false;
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
                System.Diagnostics.Process.Start("explorer.exe", "\"" + Application.ExecutablePath + "\"" + extra);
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
