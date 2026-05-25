using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using MySql.Data.MySqlClient;

namespace KawaiiPOS
{
    public partial class CategoryModule : Window
    {
        MySqlConnection cn;
        MySqlCommand cmd;
        DBConnection dbcon = new DBConnection();
        Category categoryPage; // مرجع لصفحة Category الرئيسية لتحديث البيانات

        public CategoryModule(Category cat)
        {
            categoryPage = cat;
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
        }

        private void pacClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // حفظ صنف جديد
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtCategoryName.Text))
                {
                    MessageBox.Show("يرجى إدخال اسم الصنف.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show("هل أنتِ متأكدة من رغبتك في حفظ هذا الصنف؟", "تأكيد الحفظ", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    // INSERT INTO tb_category
                    cmd = new MySqlCommand("INSERT INTO tb_category (Category) VALUES (@category)", cn);
                    cmd.Parameters.AddWithValue("@category", txtCategoryName.Text);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم حفظ البيانات بنجاح! 🌸", "تم الحفظ", MessageBoxButton.OK, MessageBoxImage.Information);
                    clear();
                    categoryPage.LoadCategory(); // استدعاء دالة التحديث في الصفحة الرئيسية
                }
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message);
            }
        }

        // تحديث صنف موجود
        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("هل أنتِ متأكدة من رغبتك في تحديث هذا الصنف؟", "تحديث البيانات", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    // UPDATE tb_category
                    cmd = new MySqlCommand("UPDATE tb_category SET Category = @category WHERE id = @id", cn);
                    cmd.Parameters.AddWithValue("@category", txtCategoryName.Text);
                    cmd.Parameters.AddWithValue("@id", txtCategoryName.Tag);

                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم تحديث الصنف بنجاح! ✨", "تم التحديث", MessageBoxButton.OK, MessageBoxImage.Information);
                    categoryPage.LoadCategory(); // تحديث الجدول
                    this.Close(); // إغلاق النافذة
                }
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("فشل التحديث: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            clear();
        }

        private void clear()
        {
            txtCategoryName.Clear();
            txtCategoryName.Focus();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // التأكد من أن الضغط تم بالزر الأيسر للماوس
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }
    }
}