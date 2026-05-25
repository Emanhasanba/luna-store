using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace KawaiiPOS
{
    public partial class Void : Window
    {
        MySqlConnection cn;
        DBConnection dbcon = new DBConnection();
        CancelOrder f;

        public Void(CancelOrder frm)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            f = frm;
            txtUsername.Focus();
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. تشفير كلمة السر المدخلة قبل إرسالها للاستعلام ✨
                string encryptedPass = dbcon.HashPassword(txtPassword.Password);

                cn.Open();
                // 2. مقارنة كلمة السر المشفرة بالموجودة في القاعدة
                string query = "SELECT * FROM tbluser WHERE username=@user AND password=@pass";
                MySqlCommand cm = new MySqlCommand(query, cn);
                cm.Parameters.AddWithValue("@user", txtUsername.Text);
                cm.Parameters.AddWithValue("@pass", encryptedPass); // نستخدم النص المشفر هنا

                MySqlDataReader dr = cm.ExecuteReader();

                if (dr.Read())
                {
                    string adminName = dr["username"].ToString() ?? "Admin";
                    dr.Close();
                    cn.Close();

                    // استدعاء دالة الإلغاء في الشاشة السابقة
                    f.ProcessCancellation(adminName);

                    this.Close();
                }
                else
                {
                    dr.Close();
                    cn.Close();
                    MessageBox.Show("بيانات المسؤول غير صحيحة أو ليس لديك صلاحية! 🌸");
                }
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في التحقق: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}