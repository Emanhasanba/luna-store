using System;
using System.Collections.Generic;
using System.Drawing; // ضروري للتعامل مع Color

namespace KawaiiPOS
{
    public static class ThemeColor
    {
        public static List<string> ColorList = new List<string>()
        {
            "#FFB6C1", "#FFC0CB", "#FF69B4", "#FF1493",
            "#DB7093", "#F06292", "#E91E63", "#F8BBD0"
        };

        // دالة تغيير سطوع اللون (تفتيحه أو تغميقه)
        public static Color ChangeColorBrightness(Color color, double correctionFactor)
        {
            double red = color.R;
            double green = color.G;
            double blue = color.B;

            // إذا كان عامل التصحيح أقل من 0 (تغميق اللون)
            if (correctionFactor < 0)
            {
                correctionFactor = 1 + correctionFactor;
                red *= correctionFactor;
                green *= correctionFactor;
                blue *= correctionFactor;
            }
            // إذا كان عامل التصحيح أكبر من 0 (تفتيح اللون)
            else
            {
                red = (255 - red) * correctionFactor + red;
                green = (255 - green) * correctionFactor + green;
                blue = (255 - blue) * correctionFactor + blue;
            }

            return Color.FromArgb(color.A, (byte)red, (byte)green, (byte)blue);
        }

        public static string GetRandomColor()
        {
            Random random = new Random();
            int index = random.Next(ColorList.Count);
            return ColorList[index];
        }
    }
}