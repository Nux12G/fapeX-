using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using FapeXPlus.Models;

namespace FapeXPlus.UI
{
    public static class ThemeManager
    {
        public static readonly string[] AccentNames = { "Blue", "Violet", "Emerald", "Sunset" };
        public static readonly string[] AccentLabels = { "星海蓝", "幻夜紫", "翡翠青", "日落橙" };

        public static void InitializeResources()
        {
            ResourceDictionary resources = Application.Current.Resources;

            resources["AppFont"] = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
            resources["IconFont"] = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            resources["MonoFont"] = new FontFamily("Cascadia Mono, Consolas");
            resources["FontSizeSmall"] = 12.5d;
            resources["FontSizeBody"] = 15d;
            resources["FontSizeBodyLarge"] = 16d;
            resources["FontSizeH3"] = 17d;
            resources["FontSizeH2"] = 21d;
            resources["FontSizeH1"] = 29d;
            resources["FontSizeDisplay"] = 44d;
        }

        public static void Apply(AppSettings settings)
        {
            bool light = string.Equals(settings.Theme, "Light", StringComparison.OrdinalIgnoreCase);
            ApplyPalette(light);
            ApplyAccent(settings.Accent);
            ApplyFontScale(settings.FontScale);
        }

        public static void ApplyFontScale(double scale)
        {
            if (scale < 0.9) scale = 0.9;
            if (scale > 1.35) scale = 1.35;
            ResourceDictionary resources = Application.Current.Resources;
            resources["FontSizeSmall"] = 12.5d * scale;
            resources["FontSizeBody"] = 15d * scale;
            resources["FontSizeBodyLarge"] = 16d * scale;
            resources["FontSizeH3"] = 17d * scale;
            resources["FontSizeH2"] = 21d * scale;
            resources["FontSizeH1"] = 29d * scale;
            resources["FontSizeDisplay"] = 44d * scale;
        }

        private static void SetBrush(string key, string hex)
        {
            Color color = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush brush = new SolidColorBrush(color);
            Application.Current.Resources[key] = brush;
        }

        private static void SetGradient(string key, string c1, string c2, string c3)
        {
            LinearGradientBrush brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(c1), 0));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(c2), 0.55));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(c3), 1));
            Application.Current.Resources[key] = brush;
        }

        private static void SetLinear(string key, Point start, Point end, params string[] stops)
        {
            LinearGradientBrush brush = new LinearGradientBrush();
            brush.StartPoint = start;
            brush.EndPoint = end;
            for (int i = 0; i < stops.Length; i++)
            {
                double offset = stops.Length == 1 ? 0 : (double)i / (stops.Length - 1);
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(stops[i]), offset));
            }

            Application.Current.Resources[key] = brush;
        }

        private static void ApplyPalette(bool light)
        {
            if (light)
            {
                SetBrush("WindowBgBrush", "#F2F5FA");
                SetBrush("WindowBgAltBrush", "#EAF0F8");
                SetBrush("TitleBarBrush", "#FFFFFF");
                SetBrush("SidebarBrush", "#F8FAFE");
                SetBrush("SurfaceBrush", "#FFFFFF");
                SetBrush("Surface2Brush", "#F1F5FB");
                SetBrush("Surface3Brush", "#E7EEF8");
                SetBrush("CardBrush", "#FFFFFF");
                SetBrush("CardHoverBrush", "#F6F9FF");
                SetBrush("BorderBrush", "#DCE5F1");
                SetBrush("BorderStrongBrush", "#C3D2E6");
                SetBrush("DividerBrush", "#E5EBF4");
                SetBrush("TextBrush", "#101828");
                SetBrush("TextSecondaryBrush", "#52627A");
                SetBrush("TextTertiaryBrush", "#7A8AA2");
                SetBrush("TextOnAccentBrush", "#FFFFFF");
                SetBrush("NavHoverBrush", "#0D1B2A4A");
                SetBrush("NavSelectedBrush", "#1C4F8CFF");
                SetBrush("ToggleOffBrush", "#C6D2E2");
                SetBrush("ScrollThumbBrush", "#B5C4D8");
                SetBrush("ScrollThumbHoverBrush", "#8EA3BF");
                SetBrush("InputBrush", "#F7FAFE");
                SetBrush("DialogOverlayBrush", "#B8E7EDF6");
                SetBrush("WindowButtonHoverBrush", "#120F172A");
                SetBrush("WhiteSoftBrush", "#0F0F172A");
                SetBrush("BlackSoftBrush", "#25000000");
                SetBrush("SelectionBrush", "#334F8CFF");
            }
            else
            {
                SetBrush("WindowBgBrush", "#070B16");
                SetBrush("WindowBgAltBrush", "#0A1020");
                SetBrush("TitleBarBrush", "#0C1324");
                SetBrush("SidebarBrush", "#0A1020");
                SetBrush("SurfaceBrush", "#0F1728");
                SetBrush("Surface2Brush", "#131E32");
                SetBrush("Surface3Brush", "#18253D");
                SetBrush("CardBrush", "#111B2D");
                SetBrush("CardHoverBrush", "#152238");
                SetBrush("BorderBrush", "#1F2D45");
                SetBrush("BorderStrongBrush", "#2C3E5C");
                SetBrush("DividerBrush", "#1A2740");
                SetBrush("TextBrush", "#F3F7FF");
                SetBrush("TextSecondaryBrush", "#A8B8D4");
                SetBrush("TextTertiaryBrush", "#7083A3");
                SetBrush("TextOnAccentBrush", "#FFFFFF");
                SetBrush("NavHoverBrush", "#0FFFFFFF");
                SetBrush("NavSelectedBrush", "#1A4F8CFF");
                SetBrush("ToggleOffBrush", "#31415E");
                SetBrush("ScrollThumbBrush", "#34455F");
                SetBrush("ScrollThumbHoverBrush", "#4E668A");
                SetBrush("InputBrush", "#0B1424");
                SetBrush("DialogOverlayBrush", "#C4040812");
                SetBrush("WindowButtonHoverBrush", "#18FFFFFF");
                SetBrush("WhiteSoftBrush", "#14FFFFFF");
                SetBrush("BlackSoftBrush", "#55000000");
                SetBrush("SelectionBrush", "#334F8CFF");
            }
        }

        private static void ApplyAccent(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                name = "Blue";
            }

            string accent;
            string accent2;
            string cyan;
            switch (name.ToLowerInvariant())
            {
                case "violet":
                    accent = "#A855F7";
                    accent2 = "#EC4899";
                    cyan = "#22D3EE";
                    break;
                case "emerald":
                    accent = "#22C55E";
                    accent2 = "#14B8A6";
                    cyan = "#A3E635";
                    break;
                case "sunset":
                    accent = "#FB923C";
                    accent2 = "#F43F5E";
                    cyan = "#FBBF24";
                    break;
                default:
                    name = "Blue";
                    accent = "#4F8CFF";
                    accent2 = "#8B5CFF";
                    cyan = "#38E1FF";
                    break;
            }

            SetBrush("AccentBrush", accent);
            SetBrush("Accent2Brush", accent2);
            SetBrush("CyanBrush", cyan);
            SetBrush("AccentSoftBrush", Alpha(accent, 0x20));
            SetBrush("AccentSoft2Brush", Alpha(accent2, 0x1C));
            SetBrush("CyanSoftBrush", Alpha(cyan, 0x1C));
            SetBrush("GreenBrush", "#3DDC97");
            SetBrush("AmberBrush", "#FFB454");
            SetBrush("RedBrush", "#FF5C7A");
            SetBrush("GreenSoftBrush", "#1A3DDC97");
            SetBrush("AmberSoftBrush", "#1AFFB454");
            SetBrush("RedSoftBrush", "#1AFF5C7A");

            SetGradient("AccentGradient", accent, accent2, cyan);
            SetGradient("ButtonGradient", accent, Blend(accent, accent2, 0.5), accent2);
            SetGradient("TitleGlowGradient", Alpha(accent, 0x00), Alpha(accent, 0x88), Alpha(accent2, 0x66));
            SetLinear("HeroGradient", new Point(0, 0), new Point(1, 1),
                Darken(accent, 0.58), "#15224A", "#0D1426");
            SetLinear("GameGradient", new Point(0, 0), new Point(1, 1),
                Darken(accent2, 0.52), "#1B2550", "#0D1830");
            SetLinear("CleanGradient", new Point(0, 0), new Point(1, 1),
                Darken(cyan, 0.56), "#102A3F", "#0B1828");

            RadialGradientBrush glow = new RadialGradientBrush();
            glow.Center = new Point(0.5, 0.5);
            glow.GradientOrigin = new Point(0.5, 0.5);
            glow.RadiusX = 0.5;
            glow.RadiusY = 0.5;
            glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(Alpha(accent, 0x3A)), 0));
            glow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#00000000"), 1));
            Application.Current.Resources["AmbientGlowBrush"] = glow;

            RadialGradientBrush glow2 = new RadialGradientBrush();
            glow2.Center = new Point(0.5, 0.5);
            glow2.GradientOrigin = new Point(0.5, 0.5);
            glow2.RadiusX = 0.5;
            glow2.RadiusY = 0.5;
            glow2.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(Alpha(accent2, 0x34)), 0));
            glow2.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#00000000"), 1));
            Application.Current.Resources["VioletGlowBrush"] = glow2;

            Application.Current.Resources["CurrentAccentName"] = name;
        }

        private static string Alpha(string hex, int alpha)
        {
            string clean = hex.TrimStart('#');
            if (clean.Length == 8)
            {
                clean = clean.Substring(2);
            }

            return string.Format("#{0:X2}{1}", alpha, clean);
        }

        private static string Darken(string hex, double amount)
        {
            Color color = (Color)ColorConverter.ConvertFromString(hex);
            byte r = (byte)Math.Max(0, Math.Min(255, color.R * amount));
            byte g = (byte)Math.Max(0, Math.Min(255, color.G * amount));
            byte b = (byte)Math.Max(0, Math.Min(255, color.B * amount));
            return string.Format("#{0:X2}{1:X2}{2:X2}", r, g, b);
        }

        private static string Blend(string a, string b, double ratio)
        {
            Color ca = (Color)ColorConverter.ConvertFromString(a);
            Color cb = (Color)ColorConverter.ConvertFromString(b);
            byte r = (byte)(ca.R * (1 - ratio) + cb.R * ratio);
            byte g = (byte)(ca.G * (1 - ratio) + cb.G * ratio);
            byte bl = (byte)(ca.B * (1 - ratio) + cb.B * ratio);
            return string.Format("#{0:X2}{1:X2}{2:X2}", r, g, bl);
        }

        public static Color AccentColor()
        {
            SolidColorBrush brush = Application.Current.Resources["AccentBrush"] as SolidColorBrush;
            return brush != null ? brush.Color : Color.FromRgb(79, 140, 255);
        }

        public static bool IsLight(AppSettings settings)
        {
            return string.Equals(settings.Theme, "Light", StringComparison.OrdinalIgnoreCase);
        }

        public static IList<string> ThemeOptions
        {
            get { return new List<string> { "Dark", "Light" }; }
        }
    }
}
