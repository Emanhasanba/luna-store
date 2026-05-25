using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    // تم تغيير الوراثة هنا من Window إلى Page
    public partial class Adjustments : Page
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private MySqlDataReader? dr;
        private DBConnection dbcon = new DBConnection();

        public Adjustments()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadRecords();
            GetReferenceNo();
        }

        // 1. تحميل المنتجات مع جلب اسم الماركة والفئة باستخدام JOIN
        public void LoadRecords()
        {
            int i = 0;
            dgvAdjustment.Items.Clear();
            try
            {
                if (cn.State != ConnectionState.Open) cn.Open();

                // ربط جدول المنتجات مع الجداول الفرعية لجلب الأسماء بدلاً من الأرقام
                string query = @"SELECT p.pcode, p.barcode, p.pdesc, b.Brand, c.Category, p.price, p.qty 
                                FROM tb_product AS p 
                                INNER JOIN tb_brands AS b ON p.bid = b.id 
                                INNER JOIN tb_category AS c ON p.pcid = c.id 
                                WHERE p.pdesc LIKE @search";

                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@search", "%" + (txtSearch.Text ?? "") + "%");

                dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dgvAdjustment.Items.Add(new
                    {
                        no = i,
                        pcode = dr["pcode"].ToString(),
                        barcode = dr["barcode"].ToString(),
                        pdesc = dr["pdesc"].ToString(),
                        brand = dr["Brand"].ToString(),
                        category = dr["Category"].ToString(),
                        price = dr["price"].ToString(),
                        qty = dr["qty"].ToString()
                    });
                }
                dr.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ يا لونا: " + ex.Message, "تنبيه", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally { cn.Close(); }
        }

        // 2. توليد رقم المرجع
        public void GetReferenceNo()
        {
            Random r = new Random();
            txtRefNo.Text = "ADJ" + DateTime.Now.ToString("yyyyMMdd") + r.Next(100, 999).ToString();
        }

        // 3. اعتماد التعديل وحفظه
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtQty.Text) || cbAction.SelectedIndex == -1 || string.IsNullOrEmpty(txtPcode.Text))
            {
                MessageBox.Show("لطفاً، تأكدي من اختيار الصنف وتحديد الكمية ونوع الإجراء 🌸", "نقص بيانات", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (MessageBox.Show("هل تريدين تأكيد تعديل المخزن؟", "تأكيد لونا", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    if (cn.State != ConnectionState.Open) cn.Open();

                    // تحديد هل العملية زيادة (+) أم نقص (-) بناءً على اختيارك من الواجهة
                    string op = (cbAction.Text.Contains("إضافة") || cbAction.Text.Contains("+")) ? "+" : "-";

                    // تحديث جدول tb_product
                    string updateQuery = $"UPDATE tb_product SET qty = qty {op} @qty WHERE pcode = @pcode";
                    using (MySqlCommand cmdUpdate = new MySqlCommand(updateQuery, cn))
                    {
                        cmdUpdate.Parameters.AddWithValue("@qty", int.Parse(txtQty.Text));
                        cmdUpdate.Parameters.AddWithValue("@pcode", txtPcode.Text);
                        cmdUpdate.ExecuteNonQuery();
                    }

                    cn.Close();
                    MessageBox.Show("تم تحديث المخزن بنجاح! ✨", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);

                    ClearFields();
                    LoadRecords();
                    GetReferenceNo();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("حدث خطأ: " + ex.Message);
            }
        }

        private void ClearFields()
        {
            txtPcode.Clear();
            txtDescription.Clear();
            txtQty.Clear();
            txtRemarks.Clear();
            cbAction.SelectedIndex = -1;
        }

        private void dgvAdjustment_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgvAdjustment.SelectedItem != null)
            {
                dynamic selectedItem = dgvAdjustment.SelectedItem;
                txtPcode.Text = selectedItem.pcode;
                txtDescription.Text = selectedItem.pdesc;
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadRecords();
    }
}