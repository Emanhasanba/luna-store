using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class Product : Page
    {
        MySqlConnection cn;
        MySqlCommand? cmd;
        MySqlDataReader? dr;
        DBConnection dbcon = new DBConnection();

        public Product()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadProduct();
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtSearch != null) LoadProduct();
        }

        public void LoadProduct()
        {
            int i = 0;
            List<object> productList = new List<object>();
            try
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();

                // 1. إضافة ORDER BY p.pcode ASC لترتيب المنتجات تصاعدياً حسب الكود
                string query = "SELECT p.id, p.pcode, p.barcode, p.pdesc, b.brand, c.category, p.price, p.reorder " +
                               "FROM tb_product AS p " +
                               "INNER JOIN tb_brands AS b ON b.id = p.bid " +
                               "INNER JOIN tb_category AS c ON c.id = p.pcid " +
                               "WHERE p.pdesc LIKE @search OR p.pcode LIKE @search OR p.barcode LIKE @search OR b.brand LIKE @search " +
                               "ORDER BY p.pcode ASC";

                cmd = new MySqlCommand(query, cn);
                string searchVal = (txtSearch != null) ? txtSearch.Text : "";
                cmd.Parameters.AddWithValue("@search", "%" + searchVal + "%");

                dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    productList.Add(new
                    {
                        No = i,
                        Pcode = dr["pcode"]?.ToString() ?? "",
                        Barcode = dr["barcode"]?.ToString() ?? "",
                        Description = dr["pdesc"]?.ToString() ?? "",
                        Brand = dr["brand"]?.ToString() ?? "",
                        Category = dr["category"]?.ToString() ?? "",

                        // 2. تحويل السعر لـ double ليعمل التنسيق (StringFormat) في الـ XAML
                        Price = Convert.ToDouble(dr["price"] ?? 0),

                        ReOrder = dr["reorder"]?.ToString() ?? "0"
                    });
                }
                dr.Close();
                cn.Close();

                dgProduct.ItemsSource = productList;

                if (txtStatus != null) txtStatus.Text = $"عدد المنتجات: {i} 🌸";
                if (stkEmpty != null) stkEmpty.Visibility = (i == 0) ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message);
            }
        }

        private void btnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            ProductModule module = new ProductModule(this);
            module.btnUpdate.IsEnabled = false;
            module.btnSave.IsEnabled = true;
            module.ShowDialog();
            LoadProduct();
        }
        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            dynamic data = button.DataContext;
            ProductModule module = new ProductModule(this);

            // تعبئة الحقول النصية
            module.txtPCode.Text = data.Pcode;
            module.txtBarcode.Text = data.Barcode;
            module.txtPDesc.Text = data.Description;

            // تأكدي من تحويل السعر لنص لعرضه في الـ TextBox
            module.txtPrice.Text = data.Price.ToString();
            module.txtReorderDisplay.Text = data.ReOrder;

            // اختيار الماركة والقسم (استخدام Text قد يحتاج لأن يكون الـ ComboBox Editable)
            // الطريقة الأضمن هي تعيين النص المباشر إذا كان موجوداً في القائمة
            module.cboBrand.Text = data.Brand;
            module.cboCategory.Text = data.Category;

            // ضبط حالة الأزرار
            module.txtPCode.IsEnabled = false; // كود المنتج لا يعدل لأنه المفتاح الأساسي
            module.btnSave.IsEnabled = false;  // إخفاء زر الحفظ الجديد
            module.btnUpdate.IsEnabled = true; // إظهار زر التحديث

            // فتح النافذة كـ Dialog (توقف الكود هنا حتى تُغلق النافذة)
            module.ShowDialog();

            // السطر الأهم: تحديث الجدول فور إغلاق نافذة التعديل ✨
            LoadProduct();
        }
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            dynamic data = button.DataContext;
            if (MessageBox.Show("حذف المنتج؟ ✖", "تأكيد", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                cn.Open();
                cmd = new MySqlCommand("DELETE FROM tb_product WHERE pcode = @pcode", cn);
                cmd.Parameters.AddWithValue("@pcode", data.Pcode);
                cmd.ExecuteNonQuery();
                cn.Close();
                LoadProduct();
            }
        }
        private void dgProduct_SelectionChanged(object sender, SelectionChangedEventArgs e) { }
    }
}