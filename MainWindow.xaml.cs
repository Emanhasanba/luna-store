using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Navigation;

namespace KawaiiPOS
{
    public partial class MainWindow : Window
    {
        MySqlConnection? cn;
        // بدلاً من SqlDateReader dr;
        MySqlDataReader? dr;
        DBConnection dbcon = new DBConnection();


        public MainWindow()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            Noti(); // سيتم تفعيل التنبيهات فوراً عند فتح التطبيق ✨
        }

        // --- الدالة التي كانت مفقودة وتسبب الخطأ ---
        // وظيفتها استقبال الصفحة ووضعها داخل الإطار (Frame) الرئيسي
        private void openChildFrom(object childPage)
        {
            if (MainFrame != null)
            {
                MainFrame.Content = childPage;
            }
        }

        private void ChangePageTitle(string title)
        {
            if (txtPageTitle != null)
                txtPageTitle.Text = "✨ " + title;

            if (DefaultPanel != null)
            {
                DefaultPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void btnOpenBrand_Click(object sender, RoutedEventArgs e)
        {
            ChangePageTitle("إدارة العلامات التجارية");
            openChildFrom(new Brand());
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            // 1. تغيير عنوان الصفحة العلوي بلمسة لطيفة
            ChangePageTitle("لوحة التحكم الإحصائية 🌸");

            // 2. إخفاء اللوحة الافتراضية (إذا كانت موجودة) لإفساح المجال للـ Frame
            if (DefaultPanel != null)
            {
                DefaultPanel.Visibility = Visibility.Collapsed;
            }

            // 3. تحميل صفحة الداشبورد الوردية داخل الإطار الرئيسي
            // نقوم بإنشاء نسخة جديدة من الصفحة لتحديث البيانات فوراً
            MainFrame.Navigate(new KawaiiPOS.DashboardPage());

            // 4. رسالة ترحيبية في الأعلى
            txtPageTitle.Text = "ملخص متجر لونا الجميل ✨";
        }
        private void Category_Click(object sender, RoutedEventArgs e)
        {
            ChangePageTitle("إدارة الأقسام");
            openChildFrom(new Category());
        }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("هل أنتِ متأكدة من تسجيل الخروج؟ 🌸", "تسجيل الخروج", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // 1. إنشاء نسخة جديدة من صفحة تسجيل الدخول
                Login loginWin = new Login();

                // 2. إظهار صفحة تسجيل الدخول
                loginWin.Show();

                // 3. إغلاق النافذة الحالية (لوحة الإدارة أو الكاشير)
                Window.GetWindow(this).Close();
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // الآن ستعمل هذه الدالة لأننا قمنا بتعريفها في الأعلى
            Product productPage = new Product();
            openChildFrom(productPage);

            ChangePageTitle("قائمة المنتجات ✨");
        }

        private void btnCategory_Click(object sender, RoutedEventArgs e)
        {
            ChangePageTitle("إدارة الأقسام");
            openChildFrom(new Category());
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            // فتح صفحة الموردين داخل الـ Frame المخصص لها
            openChildFrom(new Supplier());
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            ChangePageTitle("إدارة المستخدمين");

            openChildFrom(new UserAccount());

        }

        private void btnStore_Click(object sender, RoutedEventArgs e)
        {
            // 1. تغيير العنوان العلوي للبرنامج (إذا كانت الدالة موجودة لديكِ)
            ChangePageTitle("إعدادات وتفاصيل المتجر 🏪");

            // 2. إنشاء نسخة من الصفحة (Page)
            StoreDetail storePage = new StoreDetail();

            // 3. التنقل إلى الصفحة داخل الإطار الرئيسي (MainFrame)
            // هذا سيجعل الصفحة تظهر بداخل البرنامج نفسه بدلاً من نافذة مستقلة
            MainFrame.Navigate(storePage);

            // ملاحظة: بما أنها ستعرض داخل Frame، يفضل أن يكون زر "إلغاء" 
            // في صفحة StoreDetail يقوم بالعودة للخلف (NavigationService.GoBack()) 
            // بدلاً من إغلاق النافذة.
        }
        private void btnStockIn_Click(object sender, RoutedEventArgs e)
        {
            // 1. تغيير العنوان العلوي للبرنامج
            ChangePageTitle("إدخال مخزون جديد 📥");

            // 2. إنشاء نسخة من الصفحة (Page) وتمرير الرتبة "مدير النظام"
            StockIn stockPage = new StockIn("مدير النظام");

            // 3. التنقل إلى الصفحة داخل الإطار الرئيسي بدلاً من فتح نافذة مستقلة
            // افترضت أن اسم الإطار (Frame) في واجهتك هو MainFrame
            MainFrame.Navigate(stockPage);

            // ملاحظة: في نظام الصفحات، الكود لا يتوقف هنا مثل ShowDialog
            // التحديثات تتم عادةً داخل أحداث الصفحة نفسها.
        }

        private void BtnAdjustment_Click(object sender, RoutedEventArgs e)
        {
            ChangePageTitle(" 📥تسوية المخزون ");

            // 1. إنشاء نسخة من الصفحة بدلاً من النافذة
            Adjustments adjPage = new Adjustments();

            // 2. إرسال اسم المستخدم (لونا 🌸)
            adjPage.lblUserName.Text = "لونا 🌸";

            // 3. عرض الصفحة داخل الإطار الرئيسي بدلاً من ShowDialog
            // افترضت أن اسم الـ Frame في واجهتك هو MainFrame
            MainFrame.Navigate(adjPage);
        }

        private void btnDailySale_Click(object sender, RoutedEventArgs e)
        {
            // 1. استخدام الاسم الجديد DailySalePage بدلاً من DailySale
            ChangePageTitle("السجلات والتقارير");

            DailySalePage pg = new DailySalePage();

            // 2. جلب اسم المستخدم الحالي وتمريره مع معالجة الـ Null ?? ""
            DBConnection db = new DBConnection();
            pg.solduser = db.GetActiveUserName() ?? "Admin";

            // 3. تعبئة القائمة بالأسماء
            pg.LoadCashier();

            // 4. ضبط الصلاحيات (التأكد أن المكونات ليست Null قبل الوصول إليها)
            if (pg.cbocashier != null)
            {
                pg.cbocashier.IsEnabled = true;
                pg.cbocashier.Text = "جميع الموظفين";
            }

            // 5. تحميل البيانات
            pg.LoadSold();

            // 6. عرض الصفحة داخل الـ Frame (افترضنا أن اسم الفريم هو MainFrame)
            // إذا كنتِ ما زلتِ تريدينها كـ Window منفصلة، أخبريني لأعدل لكِ الكود
            MainFrame.Navigate(pg);
        }
        private void btnSalesHistory_Click(object sender, RoutedEventArgs e)
{
    try
    {
        // 1. تغيير العنوان في الهيدر العلوي الذي صغرناه
        ChangePageTitle("سجل مبيعات المتجر 🌸");

        // 2. إخفاء لوحة الترحيب الافتراضية لترك مساحة للسجلات
        if (DefaultPanel != null)
        {
            DefaultPanel.Visibility = Visibility.Collapsed;
        }

        // 3. التنقل لصفحة السجلات (Record)
        Record recordPage = new Record();
        MainFrame.Navigate(recordPage);
    }
    catch (Exception ex)
    {
        // رسالة تنبيه لطيفة في حال حدوث خطأ
        MessageBox.Show("عذراً لونا، تعذر فتح سجل المبيعات: " + ex.Message, 
                        "تنبيه 🌸", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}



        public void Noti()
        {
            try
            {
                // 1. إدارة الاتصال بقاعدة البيانات بشكل آمن
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();

                // 2. استعلام لجلب البيانات من جدول المنتجات الحرجة
                string query = "SELECT pdesc, qty FROM vmcriticalitems";
                MySqlCommand cmd = new MySqlCommand(query, cn);

                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    int i = 0;
                    while (dr.Read())
                    {
                        i++;

                        // 3. إنشاء نسخة جديدة من نافذة التنبيه الملونة
                        AlertWindow alert = new AlertWindow();

                        // 4. تنسيق الرسالة لتظهر بشكل مرتب وجميل
                        // \n تستخدم لبدء سطر جديد لتنسيق النص داخل lblMessage
                        string pName = dr["pdesc"].ToString();
                        string pQty = dr["qty"].ToString();

                        string message = $"🌸 منتج: {pName}\n⚠️ الكمية المتبقية: {pQty}";

                        // 5. إطلاق التنبيه (سيقوم كود showAlert داخلياً باختيار اللون العشوائي والتحريك)
                        alert.showAlert(message);

                        // اختياري: إذا كان عدد النواقص كبيراً جداً، نتوقف عند 6 تنبيهات لجمالية الشاشة
                        if (i >= 6) break;
                    }
                }

                cn.Close();
            }
            catch (Exception ex)
            {
                // عرض الخطأ بشكل بسيط أو كتابته في سجل الأخطاء
                System.Diagnostics.Debug.WriteLine("خطأ في جلب التنبيهات: " + ex.Message);
            }
        }
        private void btnBarcode_Click(object sender, RoutedEventArgs e)
        {
            ChangePageTitle("الباركود");

            MainFrame.Navigate(new Barcode());
        }
    }
}