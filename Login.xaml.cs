using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;

namespace KawaiiPOS
{
    public partial class Login : Window
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private MySqlDataReader? dr;
        private DBConnection dbcon = new DBConnection();

        public Login()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
        }
       
        private void btnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }


        private void btnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
                this.WindowState = WindowState.Normal;
            else
                this.WindowState = WindowState.Maximized;
        }

        private void btnExit_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("هل أنتِ متأكدة من إغلاق البرنامج؟ ✨", "تأكيد الخروج", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string _username = "", _name = "", _role = "";
            bool found = false;

            try
            {
                // ✨ 1. تشفير كلمة السر التي كتبتها إيمان في المربع الآن ✨
                // بدون هذه الخطوة، ستظل القاعدة تقول "غير مطابقة" لأنها ترى رموزاً لا نصوصاً
                string hashedPasswordInput = dbcon.HashPassword(txtPassword.Password);

                if (cn.State != ConnectionState.Open) cn.Open();

                // ✨ 2. الاستعلام: نبحث عن الاسم والرمز المشفر معاً ✨
                string query = "SELECT * FROM tbluser WHERE username = @username AND password = @password";
                cmd = new MySqlCommand(query, cn);

                cmd.Parameters.AddWithValue("@username", txtUsername.Text.Trim());
                cmd.Parameters.AddWithValue("@password", hashedPasswordInput); // نرسل الـ Hash هنا

                dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    found = true;
                    _username = dr["username"]?.ToString() ?? "";
                    _name = dr["name"]?.ToString() ?? "";
                    _role = dr["role"]?.ToString() ?? "";
                }
                dr.Close();
                cn.Close();

                if (found)
                {
                    // تحديث جلسة المستخدم النشط
                    dbcon.UpdateUserSession(_username);

                    MessageBox.Show($"أهلاً بكِ مجدداً يا {_name} ✨\nتم منح صلاحية الدخول كـ {_role}", "نجاح الدخول", MessageBoxButton.OK, MessageBoxImage.Information);

                    this.Hide();

                    if (_role == "كاشير" || _role == "Cashier")
                    {
                        Cashier cashier = new Cashier();
                        cashier.lblUsername.Text = _name + " | " + _role + " 🌸";
                        cashier.ShowDialog();
                    }
                    else
                    {
                        MainWindow main = new MainWindow();
                        main.lblUsername.Text = _username;
                        main.lblName.Text = _name;
                        main.ShowDialog();
                    }
                }
                else
                {
                    MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة! 🍡\n(تأكدي من حذف الحساب القديم وإنشائه مجدداً بالتشفير)", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("حدث خطأ في الدخول: " + ex.Message);
            }
        }
    }
}