using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    // تم التغيير من Window إلى Page ليتناسب مع الـ Frame
    public partial class Brand : Page
    {
        // استخدام ? لتجنب أخطاء التحذير من القيم الفارغة
        MySqlConnection? cn;
        MySqlCommand? cmd;
        MySqlDataReader? dr;
        DBConnection dbcon = new DBConnection();

        public Brand()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadBrand();
        }

        public void LoadBrand()
        {
            try
            {
                if (cn == null) return;

                dgBrands.Items.Clear();
                cn.Open();

                cmd = new MySqlCommand("SELECT id, Brand FROM tb_brands ORDER BY Brand", cn);
                dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    dgBrands.Items.Add(new
                    {
                        Id = dr["id"].ToString(),
                        Name = dr["Brand"].ToString()
                    });
                }
                dr.Close();
                cn.Close();

                // تحديث حالة الواجهة إذا كانت القائمة فارغة
                stkEmpty.Visibility = (dgBrands.Items.Count > 0) ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception ex)
            {
                if (cn != null && cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في تحميل البيانات: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // عند الضغط على زر إضافة (+)
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            BrandModule moduleForm = new BrandModule(this);
            moduleForm.btnUpdate.IsEnabled = false;
            moduleForm.btnSave.IsEnabled = true;
            moduleForm.ShowDialog(); // الـ Module يبقى Window ليظهر كنافذة منبثقة صغيرة
        }

        // عند الضغط على زر التعديل (📝)
        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            // حل مشكلة "Possibly null reference" باستخدام as Button
            var btn = sender as Button;
            if (btn == null) return;

            var selectedBrand = btn.DataContext;
            if (selectedBrand == null) return;

            BrandModule module = new BrandModule(this);
            // استخدام dynamic للوصول للبيانات داخل الـ Anonymous Object
            module.txtBrandName.Text = (selectedBrand as dynamic).Name;
            module.txtBrandName.Tag = (selectedBrand as dynamic).Id;

            module.btnSave.IsEnabled = false;
            module.btnUpdate.IsEnabled = true;
            module.ShowDialog();
        }

        // عند الضغط على زر الحذف (✖)
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            var selectedBrand = btn.DataContext;
            if (selectedBrand == null) return;

            string brandId = (selectedBrand as dynamic).Id;
            string brandName = (selectedBrand as dynamic).Name;

            if (MessageBox.Show($"هل أنتِ متأكدة من حذف '{brandName}'؟ 🌸", "تأكيد الحذف",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    if (cn == null) return;
                    cn.Open();
                    cmd = new MySqlCommand("DELETE FROM tb_brands WHERE id = @id", cn);
                    cmd.Parameters.AddWithValue("@id", brandId);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم حذف العلامة التجارية بنجاح! 🌸", "تم الحذف", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadBrand();
                }
                catch (Exception ex)
                {
                    if (cn != null && cn.State == System.Data.ConnectionState.Open) cn.Close();
                    MessageBox.Show("فشل الحذف: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}