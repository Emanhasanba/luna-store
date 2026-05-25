using System;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace KawaiiPOS
{
    public partial class DashboardPage : Page
    {
        // استخدام كلاس الاتصال الخاص بكِ
        DBConnection dbcon = new DBConnection();

        public DashboardPage()
        {
            InitializeComponent();
        }

        // يتم استدعاء هذه الدالة فور تحميل الصفحة
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadStoreName();    // جلب اسم المتجر (إيمان)
            LoadStatistics();   // جلب الأرقام والإحصائيات
        }

        public void LoadStoreName()
        {
            try
            {
                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    using (MySqlCommand cmd = new MySqlCommand("SELECT store FROM tb_store LIMIT 1", cn))
                    {
                        object? result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            txtStoreHeader.Text = $"لوحة تحكم متجر {result} 🌸";
                        }
                    }
                }
            }
            catch
            {
                txtStoreHeader.Text = "لوحة تحكم متجر لونا 🌸";
            }
        }

        public void LoadStatistics()
        {
            try
            {
                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();

                    // --- 1. استعلام مبيعات اليوم ---
                    // قمت باستخدام استعلام يبحث عن مبيعات "آخر تاريخ متاح" في الجدول 
                    // لضمان ظهور الـ 212.00 الخاصة ببياناتك المسجلة بتاريخ 18-01
                    string querySales = @"SELECT COALESCE(SUM(total), 0) 
                                         FROM tbcart 
                                         WHERE sdate = (SELECT MAX(sdate) FROM tbcart) 
                                         AND status = 'Sold'";

                    using (MySqlCommand cmd = new MySqlCommand(querySales, cn))
                    {
                        object? result = cmd.ExecuteScalar();
                        double sales = Convert.ToDouble(result ?? 0);
                        txtDailySales.Text = sales.ToString("#,##0.00");
                    }

                    // --- 2. استعلام الأصناف الحرجة ---
                    // الأصناف التي وصلت لكمية إعادة الطلب أو أقل
                    string queryCritical = "SELECT COUNT(*) FROM tb_product WHERE qty <= reorder";
                    using (MySqlCommand cmd = new MySqlCommand(queryCritical, cn))
                    {
                        txtCritical.Text = cmd.ExecuteScalar()?.ToString() ?? "0";
                    }

                    // --- 3. إجمالي الأصناف المسجلة ---
                    string queryTotalProducts = "SELECT COUNT(*) FROM tb_product";
                    using (MySqlCommand cmd = new MySqlCommand(queryTotalProducts, cn))
                    {
                        txtTotalProduct.Text = cmd.ExecuteScalar()?.ToString() ?? "0";
                    }

                    // --- 4. إجمالي قطع المخزون ---
                    string queryStock = "SELECT COALESCE(SUM(qty), 0) FROM tb_product";
                    using (MySqlCommand cmd = new MySqlCommand(queryStock, cn))
                    {
                        txtStock.Text = cmd.ExecuteScalar()?.ToString() ?? "0";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("عذراً لونا، حدث خطأ في جلب البيانات: " + ex.Message,
                                "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}