using MySql.Data.MySqlClient;
using System;
using System.Windows;

namespace KawaiiPOS
{
    public partial class SupplierModule : Window
    {
        MySqlConnection cn;
        MySqlCommand? cmd;
        DBConnection dbcon = new DBConnection();
        string stitle = "نظام مبيعات Kawaii 🌸";
        Supplier supplierPage; // مرجع لتحديث الجدول في الصفحة الرئيسية

        public string supplierId = ""; // لتخزين المعرف عند التعديل

        public SupplierModule(Supplier sp)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            supplierPage = sp;
        }

        // زر التراجع الذكي
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // فحص إذا كانت الحقول تحتوي على نصوص لمنع ضياع البيانات بالخطأ
            if (!string.IsNullOrEmpty(txtSupplierName.Text) || !string.IsNullOrEmpty(txtPhone.Text))
            {
                if (MessageBox.Show("هل تودين التراجع؟ سيتم فقدان البيانات المكتوبة 🌸", "تأكيد التراجع", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    this.Close();
                }
            }
            else
            {
                this.Close(); // إغلاق مباشر إذا كانت الحقول فارغة
            }
        }

        // حفظ مورد جديد
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtSupplierName.Text))
                {
                    MessageBox.Show("لطفاً أدخلي اسم المورد 🎀", stitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show("حفظ بيانات المورد؟ ✨", "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    cmd = new MySqlCommand("INSERT INTO tb_supplier (supplier_name, address, contact_person, phone, email) VALUES (@name, @address, @contact, @phone, @email)", cn);
                    cmd.Parameters.AddWithValue("@name", txtSupplierName.Text);
                    cmd.Parameters.AddWithValue("@address", txtAddress.Text);
                    cmd.Parameters.AddWithValue("@contact", txtContactPerson.Text);
                    cmd.Parameters.AddWithValue("@phone", txtPhone.Text);
                    cmd.Parameters.AddWithValue("@email", txtEmail.Text);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم الحفظ بنجاح! 🌸", stitle);
                    supplierPage.LoadSupplier(); // تحديث الجدول
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }

        // تحديث مورد موجود
        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("تحديث بيانات المورد؟ ✨", "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    cmd = new MySqlCommand("UPDATE tb_supplier SET supplier_name=@name, address=@address, contact_person=@contact, phone=@phone, email=@email WHERE id=@id", cn);
                    cmd.Parameters.AddWithValue("@id", supplierId);
                    cmd.Parameters.AddWithValue("@name", txtSupplierName.Text);
                    cmd.Parameters.AddWithValue("@address", txtAddress.Text);
                    cmd.Parameters.AddWithValue("@contact", txtContactPerson.Text);
                    cmd.Parameters.AddWithValue("@phone", txtPhone.Text);
                    cmd.Parameters.AddWithValue("@email", txtEmail.Text);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم التحديث بنجاح! 🎀", stitle);
                    supplierPage.LoadSupplier(); // تحديث الجدول
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }
    }
}