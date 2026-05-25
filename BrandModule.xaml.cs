using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Input;

namespace KawaiiPOS
{
    public partial class BrandModule : Window
    {
        MySqlConnection cn;
        MySqlCommand cmd;
        DBConnection dbcon = new DBConnection();
        Brand brand; // مرجع لنافذة Brand الرئيسية لتحديث البيانات

        public BrandModule(Brand br)
        {
            brand = br;
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
        }

        private void pacClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // حفظ ماركة جديدة
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtBrandName.Text))
                {
                    MessageBox.Show("يرجى إدخال اسم العلامة التجارية.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show("هل أنتِ متأكدة من رغبتكِ في حفظ هذه العلامة التجارية؟", "تأكيد الحفظ", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    cmd = new MySqlCommand("INSERT INTO tb_brands (Brand) VALUES (@brand)", cn);
                    cmd.Parameters.AddWithValue("@brand", txtBrandName.Text);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم حفظ البيانات بنجاح! 🌸", "تم الحفظ", MessageBoxButton.OK, MessageBoxImage.Information);
                    clear();
                    brand.LoadBrand(); // تحديث الجدول في النافذة الرئيسية
                }
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message);
            }
        }

        // تحديث ماركة موجودة
        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("هل أنتِ متأكدة من رغبتكِ في تحديث هذه العلامة التجارية؟", "تحديث البيانات", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    // نستخدم Tag لجلب الـ ID الذي تم تمريره من نافذة Brand
                    cmd = new MySqlCommand("UPDATE tb_brands SET Brand = @brand WHERE id = @id", cn);
                    cmd.Parameters.AddWithValue("@brand", txtBrandName.Text);
                    cmd.Parameters.AddWithValue("@id", txtBrandName.Tag);

                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم تحديث العلامة التجارية بنجاح! ✨", "تم التحديث", MessageBoxButton.OK, MessageBoxImage.Information);
                    brand.LoadBrand(); // تحديث الجدول في النافذة الرئيسية
                    this.Close(); // إغلاق النافذة بعد التعديل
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
            txtBrandName.Clear();
            txtBrandName.Focus();
        }

        // هذا الكود هو المسؤول عن سحب النافذة وتحريكها
        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }
    }
}