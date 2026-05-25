using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;

namespace KawaiiPOS
{
    public partial class ProductModule : Window
    {
        MySqlConnection cn;
        MySqlCommand? cmd;
        DBConnection dbcon = new DBConnection();
        string stitle = "نظام مبيعات Kawaii 🌸";
        Product _parent;

        public ProductModule(Product pd)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            _parent = pd;
            LoadBrand();
            LoadCategory();
            GeneratePCode();
        }

        public void GeneratePCode()
        {
            try
            {
                string year = DateTime.Now.ToString("yyyy"); // لجعل الكود مرتبطاً بالسنة
                string pcode = "";

                cn.Open();
                cmd = new MySqlCommand("SELECT pcode FROM tb_product WHERE pcode LIKE 'P" + year + "%' ORDER BY id DESC LIMIT 1", cn);
                MySqlDataReader dr = cmd.ExecuteReader();
                dr.Read();

                if (dr.HasRows)
                {
                    // إذا كان هناك منتجات، نأخذ آخر رقم ونزيد عليه 1
                    long lastCode = long.Parse(dr[0].ToString().Substring(1));
                    pcode = "P" + (lastCode + 1).ToString();
                }
                else
                {
                    // إذا كان الجدول فارغاً، نبدأ بأول رقم
                    pcode = "P" + year + "0001";
                }

                dr.Close();
                cn.Close();

                txtPCode.Text = pcode;
                txtPCode.IsEnabled = false; // نجعله للقراءة فقط لكي لا يعدله أحد بالخطأ
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }

        private void btnGenerateBarcode_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Random rd = new Random();
                // توليد باركود عشوائي يبدأ بـ 622 (مصر) مكون من 12 رقم
                string randomBarcode = "622" + rd.Next(100000, 999999).ToString() + rd.Next(100, 999).ToString();

                txtBarcode.Text = randomBarcode;

                // تأكدي من أن اسم الحقل التالي هو txtPDesc أو txtPName
                txtPDesc.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في توليد الباركود: " + ex.Message, stitle);
            }
        }
        public void LoadCategory()
        {
            try
            {
                DataTable dt = dbcon.GetTable("SELECT id, category FROM tb_category");
                cboCategory.ItemsSource = dt.DefaultView;
                cboCategory.DisplayMemberPath = "category";
                cboCategory.SelectedValuePath = "id";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, stitle); }
        }

        public void LoadBrand()
        {
            try
            {
                DataTable dt = dbcon.GetTable("SELECT id, brand FROM tb_brands");
                cboBrand.ItemsSource = dt.DefaultView;
                cboBrand.DisplayMemberPath = "brand";
                cboBrand.SelectedValuePath = "id";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, stitle); }
        }

        // دالة التراجع الذكية
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // التحقق إذا كان هناك أي مدخلات قبل إغلاق النافذة
            if (!string.IsNullOrEmpty(txtPDesc.Text) || !string.IsNullOrEmpty(txtPCode.Text))
            {
                if (MessageBox.Show("هل تودين التراجع عن الإضافة/التعديل؟ 🌸", "تأكيد التراجع", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    this.Close();
                }
            }
            else
            {
                this.Close();
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (cboBrand.SelectedValue == null || cboCategory.SelectedValue == null)
                {
                    MessageBox.Show("لطفاً اختاري الماركة والقسم 🎀", stitle); return;
                }

                cn.Open();
                // لاحظي وجود @qty في السطر التالي
                cmd = new MySqlCommand("INSERT INTO tb_product (pcode, barcode, pdesc, bid, pcid, price, qty, reorder) VALUES (@pcode, @barcode, @pdesc, @bid, @pcid, @price, @qty, @reorder)", cn);

                cmd.Parameters.AddWithValue("@pcode", txtPCode.Text);
                cmd.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                cmd.Parameters.AddWithValue("@pdesc", txtPDesc.Text);
                cmd.Parameters.AddWithValue("@bid", cboBrand.SelectedValue);
                cmd.Parameters.AddWithValue("@pcid", cboCategory.SelectedValue);
                cmd.Parameters.AddWithValue("@price", double.TryParse(txtPrice.Text, out double p) ? p : 0);

                // القيمة المفقودة التي سببت الخطأ أضفتها لكِ هنا:
                cmd.Parameters.AddWithValue("@qty", 0); // عند إضافة منتج جديد نبدأ بصفر أو نأخذها من TextBox لو موجود

                cmd.Parameters.AddWithValue("@reorder", int.TryParse(txtReorderDisplay.Text, out int r) ? r : 1);

                cmd.ExecuteNonQuery();
                cn.Close();

                MessageBox.Show("تم حفظ المنتج بنجاح ✨", stitle);
                _parent.LoadProduct();
                this.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("هل تريدين حفظ التعديلات؟ ✨", stitle, MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    string sql = "UPDATE tb_product SET barcode=@barcode, pdesc=@pdesc, bid=@bid, pcid=@pcid, price=@price, qty=@qty, reorder=@reorder WHERE pcode=@pcode";
                    cmd = new MySqlCommand(sql, cn);

                    cmd.Parameters.AddWithValue("@pcode", txtPCode.Text);
                    cmd.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                    cmd.Parameters.AddWithValue("@pdesc", txtPDesc.Text);
                    cmd.Parameters.AddWithValue("@bid", cboBrand.SelectedValue);
                    cmd.Parameters.AddWithValue("@pcid", cboCategory.SelectedValue);
                    cmd.Parameters.AddWithValue("@price", double.TryParse(txtPrice.Text, out double p) ? p : 0);

                    // إضافة الباراميتر المفقود هنا أيضاً
                    cmd.Parameters.AddWithValue("@qty", 0); // أو القيمة الحالية من قاعدة البيانات

                    cmd.Parameters.AddWithValue("@reorder", int.TryParse(txtReorderDisplay.Text, out int r) ? r : 1);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم التحديث بنجاح! 🎀", stitle);
                    _parent.LoadProduct();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message, stitle);
            }
        }

        private void btnPlus_Click(object sender, RoutedEventArgs e)
        {
            // تم تعديل الشرط هنا من 10 إلى 50
            if (int.TryParse(txtReorderDisplay.Text, out int val) && val < 50)
                txtReorderDisplay.Text = (val + 1).ToString();
        }

        private void btnMinus_Click(object sender, RoutedEventArgs e)
        {
            // الحد الأدنى سيبقى 1 لضمان عدم وجود قيم سالبة أو صفرية غير منطقية
            if (int.TryParse(txtReorderDisplay.Text, out int val) && val > 1)
                txtReorderDisplay.Text = (val - 1).ToString();
        }
    }
}