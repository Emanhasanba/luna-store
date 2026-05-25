using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class StockIn : Page
    {
        private MySqlConnection cn;
        private MySqlCommand cmd;
        private DBConnection dbcon = new DBConnection();
        private string stitle = "نظام مبيعات Kawaii 🌸";

        public StockIn(string v)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());

            // تحميل البيانات عند فتح النافذة
            this.Loaded += (s, e) => {
                LoadSupplier();
                LoadCurrentActiveUser(); // ✨ استدعاء دالة جلب المستخدم هنا
                dtStockDate.SelectedDate = DateTime.Now;
                dtFrom.SelectedDate = DateTime.Now;
                dtTo.SelectedDate = DateTime.Now;
            };
        }

        public StockIn()
        {
        }

        // ✨ الدالة الجديدة لجلب اسم المستخدم الذي قام بتسجيل الدخول
        public void LoadCurrentActiveUser()
        {
            try
            {
                using (MySqlConnection cn = new MySqlConnection(new DBConnection().myConnection()))
                {
                    cn.Open();
                    // استعلام يجلب آخر مستخدم تم تحديث حالته لـ True
                    // ملاحظة: قمت بإزالة LIMIT 1 العشوائية وأضفت ترتيباً بسيطاً
                    string query = "SELECT name FROM tbluser WHERE isactive = 'True' ORDER BY username DESC";
                    MySqlCommand cmd = new MySqlCommand(query, cn);
                    object result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        txtStockInBy.Text = result.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ: " + ex.Message);
            }
        }

        // 1. تحميل قائمة الموردين
        public void LoadSupplier()
        {
            try
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();

                string query = "SELECT id, supplier_name FROM tb_supplier ORDER BY supplier_name";
                MySqlDataAdapter adapter = new MySqlDataAdapter(query, cn);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbSupplier.ItemsSource = dt.DefaultView;
                cmbSupplier.DisplayMemberPath = "supplier_name";
                cmbSupplier.SelectedValuePath = "id";
            }
            catch (Exception ex) { MessageBox.Show("خطأ موردين: " + ex.Message, stitle); }
            finally { cn.Close(); }
        }

        //public void ProductForSuoppiler(pcode)
        //{
        //    cn.Open();
        //    cmd=new MySqlCommand("SELECT *  From vmstockinlist where pcode LIke '"pc)

        //}
        // 2. عرض بيانات المورد المختار
        private void cmbSupplier_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbSupplier.SelectedValue == null) return;
            try
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();
                cmd = new MySqlCommand("SELECT phone, address FROM tb_supplier WHERE id = @id", cn);
                cmd.Parameters.AddWithValue("@id", cmbSupplier.SelectedValue);
                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        txtContact.Text = dr["phone"].ToString();
                        txtAddress.Text = dr["address"].ToString();
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, stitle); }
            finally { cn.Close(); }
        }

        // 3. توليد رقم مرجع جديد
        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            Random rnd = new Random();
            txtRefNo.Text = "STK" + DateTime.Now.ToString("yyyyMMdd") + rnd.Next(100, 999);
        }

        // 4. تحميل بيانات المخزن المضافة مؤقتاً
public void LoadStockIn()
{
    try
    {
        if (cn.State == ConnectionState.Open) cn.Close();
        cn.Open();

        // استخدام CAST لضمان تحويل القيمة لرقم صحيح يسهل قراءته
        string query = @"SELECT s.id, s.refno, s.pcode, p.pdesc AS Description, 
                         CAST(s.qty AS SIGNED) AS qty, 
                         DATE_FORMAT(s.sdate, '%d/%m/%Y %h:%i %p') AS SDate, 
                         s.stockinby AS `By`, sup.supplier_name AS Supplier 
                         FROM tbstockin s 
                         INNER JOIN tb_product p ON s.pcode = p.pcode 
                         INNER JOIN tb_supplier sup ON s.supplierid = sup.id
                         WHERE s.refno = @refno AND s.status = 'Pending'";

        cmd = new MySqlCommand(query, cn);
        cmd.Parameters.AddWithValue("@refno", txtRefNo.Text);

        DataTable dt = new DataTable();
        using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
        {
            adapter.Fill(dt);
        }

        dt.Columns.Add("No", typeof(int));
        for (int i = 0; i < dt.Rows.Count; i++) dt.Rows[i]["No"] = i + 1;

        dgvStockIn.ItemsSource = null; // تفريغ الجدول أولاً
        dgvStockIn.ItemsSource = dt.DefaultView;
    }
    catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message, stitle); }
    finally { cn.Close(); }
}
        // 5. فتح نافذة البحث عن منتجات
        private void lnkBrowse_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtRefNo.Text) || cmbSupplier.SelectedValue == null)
            {
                MessageBox.Show("لونا، يرجى توليد رقم المرجع واختيار المورد أولاً 🌸", stitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ProductStockIn frm = new ProductStockIn(this);
            frm.ShowDialog();
        }

        // 6. اعتماد الكميات وتحديث المخزون
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgvStockIn.ItemsSource == null) return;

                if (MessageBox.Show("هل أنتِ متأكدة من اعتماد هذه الكميات؟ ✨", stitle, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    foreach (DataRowView row in dgvStockIn.ItemsSource)
                    {
                        using (MySqlCommand c1 = new MySqlCommand("UPDATE tb_product SET qty = qty + @qty WHERE pcode = @pcode", cn))
                        {
                            c1.Parameters.AddWithValue("@qty", row["qty"]);
                            c1.Parameters.AddWithValue("@pcode", row["pcode"]);
                            c1.ExecuteNonQuery();
                        }

                        using (MySqlCommand c2 = new MySqlCommand("UPDATE tbstockin SET status = 'Done' WHERE id = @id", cn))
                        {
                            c2.Parameters.AddWithValue("@id", row["id"]);
                            c2.ExecuteNonQuery();
                        }
                    }
                    cn.Close();
                    MessageBox.Show("تم تحديث المخزن بنجاح! 🌸✨", stitle);

                    // إعادة ضبط الواجهة
                    txtRefNo.Clear();
                    txtContact.Clear();
                    txtAddress.Clear();
                    cmbSupplier.SelectedIndex = -1;
                    dgvStockIn.ItemsSource = null;
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ حفظ: " + ex.Message, stitle); }
            finally { if (cn.State == ConnectionState.Open) cn.Close(); }
        }

        // 7. عرض سجل العمليات السابقة
        private void btnLoadHistory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dtFrom.SelectedDate == null || dtTo.SelectedDate == null) return;

                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();

                string query = @"SELECT s.id, s.refno, s.pcode, p.pdesc as Description, 
                               s.qty, DATE_FORMAT(s.sdate, '%d/%m/%Y %h:%i %p') as SDate, 
                               s.stockinby as `By`, sup.supplier_name as Supplier 
                               FROM tbstockin s 
                               INNER JOIN tb_product p ON s.pcode = p.pcode 
                               INNER JOIN tb_supplier sup ON s.supplierid = sup.id
                               WHERE s.status = 'Done' 
                               AND s.sdate BETWEEN @from AND @to
                               ORDER BY s.sdate DESC";

                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@from", dtFrom.SelectedDate.Value.ToString("yyyy-MM-dd 00:00:00"));
                cmd.Parameters.AddWithValue("@to", dtTo.SelectedDate.Value.ToString("yyyy-MM-dd 23:59:59"));

                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                dt.Columns.Add("No", typeof(int));
                for (int i = 0; i < dt.Rows.Count; i++) dt.Rows[i]["No"] = i + 1;

                dgvHistory.ItemsSource = dt.DefaultView;
            }
            catch (Exception ex) { MessageBox.Show("خطأ السجل: " + ex.Message, stitle); }
            finally { cn.Close(); }
        }
    }
}