using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class Category : Page
    {
        MySqlConnection? cn;
        MySqlCommand? cmd;
        MySqlDataReader? dr;
        DBConnection dbcon = new DBConnection();

        public Category()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadCategory();
        }

        public void LoadCategory()
        {
            try
            {
                if (cn == null) return;

                dgCategory.Items.Clear();
                cn.Open();

                // جلب البيانات من جدول الأصناف tb_category
                cmd = new MySqlCommand("SELECT id, Category FROM tb_category ORDER BY Category", cn);
                dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    dgCategory.Items.Add(new
                    {
                        Id = dr["id"].ToString(),
                        CategoryName = dr["Category"].ToString()
                    });
                }
                dr.Close();
                cn.Close();

                // تحديث حالة الواجهة (رسالة القائمة فارغة)
                stkEmpty.Visibility = (dgCategory.Items.Count > 0) ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception ex)
            {
                if (cn != null && cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في تحميل الأصناف: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // عند الضغط على زر إضافة (+)
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            CategoryModule moduleForm = new CategoryModule(this);
            moduleForm.btnUpdate.IsEnabled = false;
            moduleForm.btnSave.IsEnabled = true;
            moduleForm.ShowDialog();
        }

        // عند الضغط على زر التعديل (📝)
        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            var selectedCategory = btn.DataContext;
            if (selectedCategory == null) return;

            CategoryModule module = new CategoryModule(this);
            module.txtCategoryName.Text = (selectedCategory as dynamic).CategoryName;
            module.txtCategoryName.Tag = (selectedCategory as dynamic).Id;

            module.btnSave.IsEnabled = false;
            module.btnUpdate.IsEnabled = true;
            module.ShowDialog();
        }

        // عند الضغط على زر الحذف (✖)
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            var selectedCategory = btn.DataContext;
            if (selectedCategory == null) return;

            string catId = (selectedCategory as dynamic).Id;
            string catName = (selectedCategory as dynamic).CategoryName;

            if (MessageBox.Show($"هل أنتِ متأكدة من حذف '{catName}'؟ 🌸", "تأكيد الحذف",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    if (cn == null) return;
                    cn.Open();
                    cmd = new MySqlCommand("DELETE FROM tb_category WHERE id = @id", cn);
                    cmd.Parameters.AddWithValue("@id", catId);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم حذف الصنف بنجاح! 🌸", "تم الحذف", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadCategory();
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