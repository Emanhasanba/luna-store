using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class Supplier : Page
    {
        MySqlConnection cn;
        MySqlCommand? cmd;
        MySqlDataReader? dr;
        DBConnection dbcon = new DBConnection();
        string stitle = "نظام مبيعات Kawaii 🌸";

        public Supplier()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadSupplier();
        }

        // دالة تحميل البيانات مع توحيد أسماء الخصائص لتطابق الـ Binding في XAML
        public void LoadSupplier()
        {
            try
            {
                int i = 0;
                dgSupplier.Items.Clear();

                cn.Open();
                // استعلام من جدول tb_supplier الذي رأيناه في ملف SQL
                cmd = new MySqlCommand("SELECT * FROM tb_supplier ORDER BY supplier_name", cn);
                dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    i++;
                    // الأسماء هنا (No, SupplierName, ContactPerson) يجب أن تطابق الـ Binding في ملف الـ XAML تماماً
                    dgSupplier.Items.Add(new
                    {
                        No = i,
                        ID = dr["id"].ToString(),
                        SupplierName = dr["supplier_name"].ToString(),
                        Address = dr["address"].ToString(),
                        ContactPerson = dr["contact_person"].ToString(),
                        Phone = dr["phone"].ToString(),
                        Email = dr["email"].ToString()
                    });
                }
                dr.Close();
                cn.Close();

                // تحديث العداد السفلي في الشريط الوردي
                txtStatusSupplier.Text = $"إجمالي الموردين: {i} 🌸";

                // إظهار أو إخفاء رسالة "لا يوجد موردين"
                stkEmptySupplier.Visibility = (i == 0) ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في تحميل الموردين: " + ex.Message, stitle, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnAddSupplier_Click(object sender, RoutedEventArgs e)
        {
            // تمرير 'this' ليتمكن الموديل من استدعاء LoadSupplier() بعد الحفظ
            SupplierModule module = new SupplierModule(this);
            module.btnSave.IsEnabled = true;
            module.btnUpdate.IsEnabled = false;
            module.ShowDialog();
            LoadSupplier();
        }

        private void btnEditSupplier_Click(object sender, RoutedEventArgs e)
        {
            var selectedRow = dgSupplier.SelectedItem;
            if (selectedRow != null)
            {
                SupplierModule module = new SupplierModule(this);
                dynamic row = selectedRow;

                // تعبئة البيانات في نافذة التعديل
                module.supplierId = row.ID.ToString();
                module.txtSupplierName.Text = row.SupplierName;
                module.txtAddress.Text = row.Address;
                module.txtContactPerson.Text = row.ContactPerson;
                module.txtPhone.Text = row.Phone;
                module.txtEmail.Text = row.Email;

                module.btnSave.IsEnabled = false;
                module.btnUpdate.IsEnabled = true;
                module.ShowDialog();
                LoadSupplier();
            }
            else
            {
                MessageBox.Show("لطفاً اختاري مورداً من الجدول أولاً ✨", stitle, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnDeleteSupplier_Click(object sender, RoutedEventArgs e)
        {
            var selectedRow = dgSupplier.SelectedItem;
            if (selectedRow != null)
            {
                dynamic row = selectedRow;
                if (MessageBox.Show("هل أنتِ متأكدة من حذف هذا المورد؟ ✖", "تأكيد الحذف", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        cn.Open();
                        cmd = new MySqlCommand("DELETE FROM tb_supplier WHERE id = @id", cn);
                        cmd.Parameters.AddWithValue("@id", row.ID);
                        cmd.ExecuteNonQuery();
                        cn.Close();
                        MessageBox.Show("تم حذف المورد بنجاح! 🌸", stitle);
                        LoadSupplier();
                    }
                    catch (Exception ex)
                    {
                        cn.Close();
                        MessageBox.Show(ex.Message, stitle);
                    }
                }
            }
        }

        private void txtSearchSupplier_TextChanged(object sender, TextChangedEventArgs e)
        {
            // كود البحث السريع
            try
            {
                int i = 0;
                dgSupplier.Items.Clear();
                cn.Open();
                cmd = new MySqlCommand("SELECT * FROM tb_supplier WHERE supplier_name LIKE @search", cn);
                cmd.Parameters.AddWithValue("@search", "%" + txtSearchSupplier.Text + "%");
                dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dgSupplier.Items.Add(new
                    {
                        No = i,
                        ID = dr["id"].ToString(),
                        SupplierName = dr["supplier_name"].ToString(),
                        Address = dr["address"].ToString(),
                        ContactPerson = dr["contact_person"].ToString(),
                        Phone = dr["phone"].ToString(),
                        Email = dr["email"].ToString()
                    });
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }
    }
}