using System;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace KawaiiPOS
{
    public partial class StoreDetail : Page
    {
        DBConnection db = new DBConnection();
        MySqlConnection cn;
        MySqlCommand cmd;
        MySqlDataReader dr;

        public StoreDetail()
        {
            InitializeComponent();
            cn = new MySqlConnection(db.myConnection());

            // نستخدم هذا الحدث للتأكد من تحميل الصفحة قبل جلب البيانات
            this.Loaded += (s, e) => LoadStoreRecord();
        }

        public void LoadStoreRecord()
        {
            try
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();
                cmd = new MySqlCommand("SELECT * FROM tb_store LIMIT 1", cn); // جلب أول سجل موجود
                dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    txtStoreName.Text = dr["store"].ToString();
                    txtAddress.Text = dr["address"].ToString();
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في تحميل البيانات: " + ex.Message, "خطأ 🌸");
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtStoreName.Text))
                {
                    MessageBox.Show("لونا، يرجى كتابة اسم المتجر أولاً 🌸", "تنبيه");
                    return;
                }

                cn.Open();
                // التأكد من وجود سجل أو إنشاء واحد جديد
                cmd = new MySqlCommand("SELECT COUNT(*) FROM tb_store", cn);
                int count = Convert.ToInt32(cmd.ExecuteScalar());

                string sql;
                if (count > 0)
                    sql = "UPDATE tb_store SET store=@store, address=@address";
                else
                    sql = "INSERT INTO tb_store (store, address) VALUES (@store, @address)";

                cmd = new MySqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@store", txtStoreName.Text);
                cmd.Parameters.AddWithValue("@address", txtAddress.Text);
                cmd.ExecuteNonQuery();
                cn.Close();

                MessageBox.Show("تم حفظ بيانات المتجر بنجاح! ✨🌸", "نجاح");

                // في الـ Page نفضل الرجوع للخلف أو مسح المحتوى بدلاً من إغلاق النافذة
                if (NavigationService.CanGoBack)
                    NavigationService.GoBack();
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("حدث خطأ أثناء الحفظ: " + ex.Message);
            }
        }

        private void btnCancel_Click_1(object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
                NavigationService.GoBack();
        }
    }
}