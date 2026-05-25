using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace KawaiiPOS
{
    public partial class AlertWindow : Window
    {
        private Random random = new Random();
        private int lastIndex = -1;
        private DispatcherTimer timer1 = new DispatcherTimer();
        private enmAction action;
        private double x, y;

        public enum enmAction { wait, start, close }

        public AlertWindow()
        {
            InitializeComponent();
            timer1.Interval = TimeSpan.FromMilliseconds(1);
            timer1.Tick += timer1_Tick;
        }

        private void timer1_Tick(object? sender, EventArgs e)
        {
            switch (this.action)
            {
                case enmAction.wait:
                    timer1.Interval = TimeSpan.FromSeconds(3);
                    this.action = enmAction.close;
                    break;

                case enmAction.start:
                    timer1.Interval = TimeSpan.FromMilliseconds(1);
                    this.Opacity += 0.1;
                    if (this.Left < this.x) { this.Left += 3; }
                    if (this.Opacity >= 1.0 && this.Left >= this.x) { this.action = enmAction.wait; }
                    break;

                case enmAction.close:
                    timer1.Interval = TimeSpan.FromMilliseconds(1);
                    this.Opacity -= 0.1;
                    this.Left -= 3;
                    if (this.Opacity <= 0.0) { this.Close(); }
                    break;
            }
        }

        public void showAlert(string msg)
        {
            this.Opacity = 0.0;
            this.lblMessage.Text = msg;

            // استدعاء دالة التلوين العشوائي
            ApplyRandomTheme();

            for (int i = 1; i < 10; i++)
            {
                string fname = "alert" + i.ToString();
                bool isOccupied = false;
                foreach (Window win in Application.Current.Windows)
                {
                    if (win.Name == fname) isOccupied = true;
                }

                if (!isOccupied)
                {
                    this.Name = fname;
                    this.x = 5;
                    this.y = 5 + (this.Height * (i - 1)) + (5 * (i - 1));
                    this.Left = -this.Width;
                    this.Top = this.y;
                    break;
                }
            }

            this.Show();
            this.action = enmAction.start;
            this.timer1.Start();
        }

        private void ApplyRandomTheme()
        {
            try
            {
                // جلب لون عشوائي من الكلاس الخاص بكِ
                string colorHex = ThemeColor.GetRandomColor();
                var color = (Color)ColorConverter.ConvertFromString(colorHex);
                var brush = new SolidColorBrush(color);

                // تطبيق الألوان على عناصر الواجهة
                SideBorder.Background = brush;
                MainShadow.Color = color;
                lblTitle.Foreground = brush;
            }
            catch { /* في حال فشل اللون نستخدم الوردي الافتراضي */ }
        }

        private void btn_Close(object sender, RoutedEventArgs e)
        {
            this.action = enmAction.close;
        }
    }
}