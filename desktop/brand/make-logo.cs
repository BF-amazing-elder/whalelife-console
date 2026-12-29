using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Halcyon 标记生成器：圆角透明底 + 四角星 + 三道斜向水波
// 蓝主题：熄星（只留轮廓）、亮波（三道都点亮）
// 紫/青/粉/灰：亮星（随主题色，带立体感）、波纹只留很淡的轮廓
// GPT/Claude/Gemini/DeepSeek：空心描边星（随主题色）、淡蓝水线
// 底色纯透明，不画任何底
class MakeLogo
{
    // 水波统一用主题蓝（Accent("blue") 略提亮一档）
    const int WaveR = 110, WaveG = 134, WaveB = 255;
    static readonly string[] Schemes = { "blue", "purple", "cyan", "pink", "gray", "gpt", "claude", "gemini", "deepseek" };

    static Color Accent(string scheme)
    {
        switch (scheme)
        {
            case "gpt": return Color.FromArgb(211, 203, 226);
            case "claude": return Color.FromArgb(226, 135, 88);
            case "gemini": return Color.FromArgb(191, 158, 243);
            case "deepseek": return Color.FromArgb(68, 80, 130);
            case "purple": return Color.FromArgb(146, 102, 255);
            case "cyan": return Color.FromArgb(14, 143, 160);
            case "pink": return Color.FromArgb(214, 86, 142);
            case "gray": return Color.FromArgb(112, 120, 134);
            default: return Color.FromArgb(77, 107, 254);
        }
    }

    static Color Mix(Color a, Color b, float t)
    {
        t = t < 0f ? 0f : (t > 1f ? 1f : t);
        return Color.FromArgb(255,
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static GraphicsPath Star(float cx, float cy, float rx, float ry, float k)
    {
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

    // 一道水波：沿一条斜向的轴走一条完整的正弦起伏，圆头收笔
    static void Wave(Graphics g, float s, float yc, float x1, float x2, float amp, float th, int alpha, float phase, float slope)
    {
        int n = 64;
        var pts = new PointF[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            float x = x1 + (x2 - x1) * t;
            float y = yc + slope * (x - 0.5f) + amp * (float)Math.Sin((t + phase) * Math.PI * 2.0);
            pts[i] = new PointF(x * s, y * s);
        }
        using (var path = new GraphicsPath())
        {
            path.AddCurve(pts, 0.5f);
            float pw = Math.Max(1f, th * s);
            using (var pen = new Pen(Color.FromArgb(alpha, WaveR, WaveG, WaveB), pw))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawPath(pen, path);
            }
        }
    }

    // 亮着的星：暗影 + 左上亮到右下暗的渐变 + 斜向高光 + 边缘渐变描边
    static void StarLit(Graphics g, float s, float cx, float cy, float r, float k, Color acc, bool tiny)
    {
        // 影：往右下压一点
        for (int i = 2; i >= 0; i--)
        {
            float grow = 1f + 0.06f * (i + 1);
            using (var sp = Star((cx + 0.010f + 0.004f * i) * s, (cy + 0.018f + 0.006f * i) * s, r * grow * s, r * grow * s, k))
            using (var sb = new SolidBrush(Color.FromArgb(tiny ? 18 : 20 - i * 5, Mix(acc, Color.Black, 0.6f))))
                g.FillPath(sb, sp);
        }

        // 八个面：从中心切到各个尖角，左上迎光的面亮、右下背光的面暗
        var per = new PointF[8];
        per[0] = new PointF(0f, -1f);
        per[1] = new PointF(k, -k);
        per[2] = new PointF(1f, 0f);
        per[3] = new PointF(k, k);
        per[4] = new PointF(0f, 1f);
        per[5] = new PointF(-k, k);
        per[6] = new PointF(-1f, 0f);
        per[7] = new PointF(-k, -k);

        Color light = Mix(acc, Color.White, 0.42f);
        Color dark = Mix(acc, Color.Black, 0.50f);
        var c = new PointF(cx * s, cy * s);
        using (var whole = Star(c.X, c.Y, r * s, r * s, k))
        using (var baseBr = new SolidBrush(dark))
            g.FillPath(baseBr, whole);

        for (int i = 0; i < 8; i++)
        {
            var a = per[i];
            var b = per[(i + 1) % 8];
            float mx = a.X + b.X, my = a.Y + b.Y;
            float len = (float)Math.Sqrt(mx * mx + my * my);
            if (len < 0.0001f) continue;
            float dot = (mx / len) * -0.7071f + (my / len) * -0.7071f;
            float t = 0.5f + 0.5f * dot;
            if (tiny) t = 0.2f + 0.6f * t;
            Color fc = Mix(dark, light, t);
            var tri = new PointF[] { c, new PointF(c.X + a.X * r * s, c.Y + a.Y * r * s), new PointF(c.X + b.X * r * s, c.Y + b.Y * r * s) };
            using (var br = new SolidBrush(fc))
            using (var pn = new Pen(fc, Math.Max(1f, 0.006f * s)))
            {
                pn.LineJoin = LineJoin.Round;
                g.FillPolygon(br, tri);
                g.DrawPolygon(pn, tri);
            }
        }

        // 高光：左上靠里的那一点反光
        if (!tiny)
        {
            float hr = r * 0.16f * s;
            float hx = c.X - r * 0.20f * s, hy = c.Y - r * 0.28f * s;
            using (var hb = new SolidBrush(Color.FromArgb(100, Color.White)))
                g.FillEllipse(hb, hx - hr, hy - hr, hr * 2, hr * 2);
        }
    }

    // 小尺寸先按多倍画布画，再缩回来：直接在小画布上抗锯齿，星和水波会糊成一团
    static Bitmap Render(int S, string scheme)
    {
        int ss = S <= 40 ? 4 : (S <= 72 ? 2 : 1);
        int C = S * ss;
        Bitmap big = RenderAt(C, S, scheme);
        if (ss == 1) return big;
        var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(big, new Rectangle(0, 0, S, S), 0, 0, C, C, GraphicsUnit.Pixel);
        }
        big.Dispose();
        return bmp;
    }

    static Bitmap RenderAt(int C, int S, string scheme)
    {
        var bmp = new Bitmap(C, C, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float s = C;
            bool tiny = S <= 24;
            bool outline = scheme == "blue" || scheme == "gpt" || scheme == "claude" || scheme == "gemini" || scheme == "deepseek";
            bool brightWave = scheme == "blue";
            Color acc = Accent(scheme);

            float cx = 0.5f, cy = tiny ? 0.355f : 0.345f;
            float r = tiny ? 0.235f : 0.212f;
            float k = tiny ? 0.26f : 0.23f;
            float slope = -0.24f;

            using (var tile = RoundRect(0, 0, s, s, s * 0.235f))
            {
                g.SetClip(tile);

                if (outline)
                {
                    // 熄星：只留轮廓，里头一点薄光让剪影立得住
                    using (var sp = Star(cx * s, cy * s, r * s, r * s, k))
                    {
                        using (var fb = new SolidBrush(Color.FromArgb(tiny ? 18 : 26, acc)))
                            g.FillPath(fb, sp);
                        using (var pen = new Pen(Color.FromArgb(tiny ? 175 : 200, acc), Math.Max(1f, (tiny ? 0.042f : 0.030f) * s)))
                        {
                            pen.LineJoin = LineJoin.Round;
                            g.DrawPath(pen, sp);
                        }
                    }
                }
                else
                {
                    StarLit(g, s, cx, cy, r, k, acc, tiny);
                }

                // 水波：斜向三道
                int a1 = brightWave ? 255 : 92;
                int a2 = brightWave ? 240 : 72;
                int a3 = brightWave ? 215 : 56;
                if (tiny)
                {
                    Wave(g, s, 0.690f, 0.14f, 0.86f, 0.046f, 0.050f, a1, 0f, slope);
                    Wave(g, s, 0.785f, 0.18f, 0.82f, 0.036f, 0.040f, a2, 0.16f, slope);
                }
                else
                {
                    Wave(g, s, 0.648f, 0.13f, 0.87f, 0.036f, 0.036f, a1, 0f, slope);
                    Wave(g, s, 0.745f, 0.15f, 0.85f, 0.027f, 0.030f, a2, 0.14f, slope);
                    Wave(g, s, 0.840f, 0.20f, 0.80f, 0.021f, 0.025f, a3, 0.28f, slope);
                }
            }
            g.ResetClip();
        }
        return bmp;
    }

    static void WriteIco(string path, List<int> sizes, List<byte[]> pngs)
    {
        using (var fs = File.Create(path))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((short)0); bw.Write((short)1); bw.Write((short)sizes.Count);
            int offset = 6 + 16 * sizes.Count;
            for (int i = 0; i < sizes.Count; i++)
            {
                int sz = sizes[i];
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)(sz >= 256 ? 0 : sz));
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write(pngs[i].Length);
                bw.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (var d in pngs) bw.Write(d);
        }
    }

    static void Main(string[] args)
    {
        string dir = args.Length > 0 ? args[0] : ".";
        var sizes = new int[] { 16, 20, 24, 30, 32, 40, 48, 64, 72, 128, 256 };
        var pngs = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (var bmp = Render(s, "blue"))
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                var data = ms.ToArray();
                pngs.Add(data);
                File.WriteAllBytes(Path.Combine(dir, "halcyon-" + s + ".png"), data);
            }
        }
        WriteIco(Path.Combine(dir, "halcyon.ico"), new List<int>(sizes), pngs);
        using (var big = Render(512, "blue")) big.Save(Path.Combine(dir, "halcyon-512.png"), ImageFormat.Png);

        foreach (string sc in Schemes)
        {
            if (sc == "blue") continue;
            foreach (int s in sizes)
            {
                using (var bmp = Render(s, sc))
                    bmp.Save(Path.Combine(dir, "halcyon-" + sc + "-" + s + ".png"), ImageFormat.Png);
            }
            using (var big = Render(512, sc))
                big.Save(Path.Combine(dir, "halcyon-" + sc + "-512.png"), ImageFormat.Png);
        }
        Console.WriteLine("done");
    }
}
