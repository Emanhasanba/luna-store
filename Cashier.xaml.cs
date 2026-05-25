using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Globalization;

namespace KawaiiPOS
{
    public partial class Cashier : Window
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private MySqlDataReader? dr;
        private DBConnection dbcon = new DBConnection();

        public Cashier()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());

            if (lblUsername != null)
                lblUsername.Text = "لونا - مديرة النظام 🌸";

            StartClock();
            GetTransNo();
            txtBarcode.Focus();
        }

        // --- دالة فحص الكمية المتوفرة في المخزن (لونا 🌸) ---
        public int GetProductQuantity(string pcode)
        {
            int quantity = 0;
            try
            {
                if (cn.State != ConnectionState.Open) cn.Open();
                cmd = new MySqlCommand("SELECT qty FROM tb_product WHERE pcode = @pcode", cn);
                cmd.Parameters.AddWithValue("@pcode", pcode);
                object result = cmd.ExecuteScalar();
                if (result != null) quantity = Convert.ToInt32(result);
            }
            catch (Exception ex) { MessageBox.Show("خطأ في المخزن: " + ex.Message); }
            finally { cn.Close(); }
            return quantity;
        }

        // --- أزرار التحكم في الجدول ---

        // 1. زر زيادة الكمية (+) المعدل ليحمي المخزن ✨
        private void btnAddQty_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataRowView row = (DataRowView)((Button)e.Source).DataContext;
                string cartId = row["No"].ToString();
                string pcode = row["PCode"].ToString();
                int currentCartQty = Convert.ToInt32(row["Qty"]);

                // التأكد من الكمية المتاحة في جدول المنتجات
                int stockQty = GetProductQuantity(pcode);

                if (currentCartQty >= stockQty)
                {
                    MessageBox.Show($"عذراً لونا! 🌸 لا يمكنكِ إضافة المزيد.\nالمتوفر في المخزن {stockQty} قطع فقط.", "تنبيه المخزن", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (cn.State != ConnectionState.Open) cn.Open();

                string query = @"UPDATE tbcart SET 
                                 qty = qty + 1, 
                                 tax_amount = ((qty * price) - disc) * 0.14, 
                                 total = ((qty * price) - disc) + (((qty * price) - disc) * 0.14) 
                                 WHERE id = @id";

                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@id", cartId);
                cmd.ExecuteNonQuery();
                cn.Close();

                LoadCart();
            }
            catch (Exception ex) { MessageBox.Show("خطأ في الإضافة: " + ex.Message); if (cn.State == ConnectionState.Open) cn.Close(); }
        }

        // 2. زر إنقاص الكمية (-)
        private void btnReduceQty_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataRowView row = (DataRowView)((Button)e.Source).DataContext;
                int currentQty = Convert.ToInt32(row["Qty"]);
                string cartId = row["No"].ToString();

                if (currentQty > 1)
                {
                    if (cn.State != ConnectionState.Open) cn.Open();
                    string query = @"UPDATE tbcart SET 
                                     qty = qty - 1, 
                                     tax_amount = ((qty * price) - disc) * 0.14, 
                                     total = ((qty * price) - disc) + (((qty * price) - disc) * 0.14) 
                                     WHERE id = @id";

                    cmd = new MySqlCommand(query, cn);
                    cmd.Parameters.AddWithValue("@id", cartId);
                    cmd.ExecuteNonQuery();
                    cn.Close();
                }
                else
                {
                    btnDelete_Click(sender, e);
                    return;
                }

                LoadCart();
            }
            catch (Exception ex) { MessageBox.Show("خطأ في الإنقاص: " + ex.Message); if (cn.State == ConnectionState.Open) cn.Close(); }
        }

        // 3. زر الحذف النهائي (🗑️)
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("لونا، هل أنتِ متأكدة من حذف هذا الصنف؟ 🌸", "تأكيد الحذف", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    DataRowView row = (DataRowView)((Button)e.Source).DataContext;
                    string cartId = row["No"].ToString();

                    if (cn.State != ConnectionState.Open) cn.Open();
                    cmd = new MySqlCommand("DELETE FROM tbcart WHERE id = @id", cn);
                    cmd.Parameters.AddWithValue("@id", cartId);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    LoadCart();
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ في الحذف: " + ex.Message); if (cn.State == ConnectionState.Open) cn.Close(); }
        }

        // 4. زر تصفير السلة ✨
        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgSales.Items.Count == 0)
                {
                    MessageBox.Show("لونا، السلة فارغة بالفعل! 🌸", "تنبيه");
                    return;
                }

                if (MessageBox.Show("هل أنتِ متأكدة من رغبتك في تصفير السلة بالكامل؟ 🌸", "تأكيد المسح", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    if (cn.State != ConnectionState.Open) cn.Open();
                    cmd = new MySqlCommand("DELETE FROM tbcart WHERE transno = @transno AND status = 'Pending'", cn);
                    cmd.Parameters.AddWithValue("@transno", lblTranNo.Text);
                    cmd.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("تم تصفير السلة بنجاح! ✨", "تم العمل", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadCart();
                    txtBarcode.Focus();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("عذراً لونا، حدث خطأ: " + ex.Message);
            }
        }

        private void StartClock()
        {
            DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render);
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => {
                if (lblTimer != null) lblTimer.Text = DateTime.Now.ToString("hh:mm:ss tt");
            };
            timer.Start();
        }

        public void GetTransNo()
        {
            try
            {
                string sdate = DateTime.Now.ToString("yyyyMMdd");
                if (cn.State != ConnectionState.Open) cn.Open();
                cmd = new MySqlCommand("SELECT COUNT(*) FROM tbcart WHERE transno LIKE '" + sdate + "%'", cn);
                int count = Convert.ToInt32(cmd.ExecuteScalar());
                cn.Close();
                lblTranNo.Text = sdate + (count + 1).ToString("D4");
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show(ex.Message);
            }
        }

        public void LoadCart()
        {
            try
            {
                DataTable dt = new DataTable();
                if (cn.State != ConnectionState.Open) cn.Open();

                string query = @"SELECT c.id as No, c.pcode as PCode, p.pdesc as Description, 
                                 c.price as Price, c.qty as Qty, c.disc_percent as Discount, 
                                 c.disc, c.tax_amount as Tax, c.total as Total 
                                 FROM tbcart AS c INNER JOIN tb_product AS p ON c.pcode = p.pcode 
                                 WHERE c.transno = @transno AND c.status = 'Pending'";

                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@transno", lblTranNo.Text);
                MySqlDataAdapter da = new MySqlDataAdapter(cmd);
                da.Fill(dt);
                cn.Close();

                dgSales.ItemsSource = dt.DefaultView;
                CalculateTotals(dt);
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في جلب البيانات: " + ex.Message);
            }
        }

        void CalculateTotals(DataTable dt)
        {
            decimal subtotal = 0;
            decimal totalTax = 0;
            decimal grandTotal = 0;

            foreach (DataRow row in dt.Rows)
            {
                decimal price = Convert.ToDecimal(row["Price"]);
                decimal qty = Convert.ToDecimal(row["Qty"]);
                decimal discountVal = Convert.ToDecimal(row["disc"]);
                decimal taxAmount = Convert.ToDecimal(row["Tax"]);
                decimal rowTotal = Convert.ToDecimal(row["Total"]);

                subtotal += (price * qty);
                totalTax += taxAmount;
                grandTotal += rowTotal;
            }

            lblSubtotal.Text = subtotal.ToString("N0") + " ل.س";
            lblTax.Text = totalTax.ToString("N0") + " ل.س";
            lblGrandTotal.Text = grandTotal.ToString("F0");
            txtFinalTotal.Text = grandTotal.ToString("N0") + " ل.س";
        }

        private void btnDiscount_Click(object sender, RoutedEventArgs e)
        {
            if (dgSales.SelectedItem == null)
            {
                MessageBox.Show("لونا، اختاري صنفاً من القائمة أولاً لتطبيق الخصم! 🌸", "تنبيه");
                return;
            }
            try
            {
                DataRowView row = (DataRowView)dgSales.SelectedItem;
                Discount discountWindow = new Discount(this);
                discountWindow.txtId.Text = row["No"].ToString();
                decimal price = Convert.ToDecimal(row["Price"]);
                decimal qty = Convert.ToDecimal(row["Qty"]);
                discountWindow.txtTotalPrice.Text = (price * qty).ToString("F0");
                discountWindow.ShowDialog();
                LoadCart();
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void btnTax_Click(object sender, RoutedEventArgs e)
        {
            if (dgSales.Items.Count == 0)
            {
                MessageBox.Show("لونا، السلة فارغة! 🌸", "تنبيه");
                return;
            }

            if (dgSales.SelectedItem == null)
            {
                MessageBox.Show("حددي المنتج من القائمة أولاً لتطبيق الضريبة ✨", "تنبيه");
                return;
            }

            try
            {
                DataRowView row = (DataRowView)dgSales.SelectedItem;
                Tax taxWindow = new Tax(this);
                taxWindow.txtId.Text = row["No"].ToString();
                taxWindow.txtBeforeTax.Text = row["Total"].ToString();
                taxWindow.txtTransNo.Text = lblTranNo.Text;

                taxWindow.ShowDialog();
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في فتح النافذة: " + ex.Message, "خطأ 🌸");
            }
        }

        private void txtBarcode_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            // سيعمل الكود فقط عندما يرسل جهاز الباركود إشارة "Enter" (نهاية القراءة)
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                if (string.IsNullOrEmpty(txtBarcode.Text)) return;

                try
                {
                    if (cn.State != ConnectionState.Open) cn.Open();

                    // البحث عن المنتج باستخدام الباركود الآمن
                    string query = "SELECT * FROM tb_product WHERE barcode = @barcode OR pcode = @barcode";
                    cmd = new MySqlCommand(query, cn);
                    cmd.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                    dr = cmd.ExecuteReader();

                    if (dr.Read())
                    {
                        string pcode = dr["pcode"].ToString()!;
                        double price = Convert.ToDouble(dr["price"]);
                        dr.Close(); cn.Close();

                        // فتح نافذة الكمية (Qty) لإضافة المنتج للسلة
                        Qty qtyWindow = new Qty(this);
                        qtyWindow.ProductDetails(pcode, price, lblTranNo.Text);
                        qtyWindow.ShowDialog();

                        // تفريغ المربع والتركيز عليه للعملية التالية ✨
                        txtBarcode.Clear();
                        txtBarcode.Focus();
                        LoadCart(); // تحديث الجدول في الواجهة
                    }
                    else
                    {
                        dr.Close(); cn.Close();
                        MessageBox.Show("عذراً لونا! 🌸 هذا الباركود غير موجود في المخزن.", "تنبيه");
                        txtBarcode.Clear();
                    }
                }
                catch (Exception ex)
                {
                    if (cn.State == ConnectionState.Open) cn.Close();
                    MessageBox.Show("خطأ: " + ex.Message);
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            GetTransNo();
            LoadCart();
            txtBarcode.Focus();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            LookUpProduct lookUp = new LookUpProduct(this);

            // ✨ جعل النافذة تفتح بملء الشاشة فوراً ✨
            lookUp.WindowState = WindowState.Maximized;

            // عرض النافذة
            lookUp.ShowDialog();
        }
        private void btnSettle_Click(object sender, RoutedEventArgs e)
        {
            if (dgSales.Items.Count <= 0)
            {
                MessageBox.Show("لونا، السلة فارغة تماماً! أضيفي منتجات أولاً 🌸", "تنبيه");
                return;
            }

            Settle settle = new Settle(this);
            settle.txtSaleAmount.Text = lblGrandTotal.Text;
            settle.ShowDialog();
        }

        private void btnDailySale_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. التأكد من استخدام الاسم الصحيح DailySalePage
                DailySalePage dailySalePage = new DailySalePage();

                // 2. تعبئة المنسدلة
                dailySalePage.LoadCashier();

                // 3. تمرير الاسم النشط مع الحماية من القيمة الفارغة (Null Safety)
                // نستخدم ?? لضمان عدم تمرير Null أبداً
                string currentUserName = lblUsername?.Text ?? "Unknown";
                dailySalePage.solduser = currentUserName;

                // 4. ضبط المنسدلة (ComboBox)
                if (dailySalePage.cbocashier != null)
                {
                    // التحقق من وجود الاسم في القائمة
                    bool exists = false;
                    foreach (var item in dailySalePage.cbocashier.Items)
                    {
                        if (item?.ToString() == currentUserName)
                        {
                            dailySalePage.cbocashier.SelectedItem = item;
                            exists = true;
                            break;
                        }
                    }

                    if (!exists)
                    {
                        dailySalePage.cbocashier.Items.Add(currentUserName);
                        dailySalePage.cbocashier.SelectedItem = currentUserName;
                    }

                    // قفل المنسدلة حتى لا يغيرها الكاشير
                    dailySalePage.cbocashier.IsEnabled = false;
                }

                // 5. تحميل البيانات
                dailySalePage.LoadSold();

                // 6. طريقة العرض (بما أننا في صفحة كاشير):
                // إذا كان لديكِ Frame في النافذة الرئيسية اسمه MainFrame:
                var parentWindow = Window.GetWindow(this);
                // البحث عن الفريم (Frame) داخل النافذة الرئيسية لتغيير الصفحة
                var frame = parentWindow?.FindName("MainFrame") as Frame;

                if (frame != null)
                {
                    frame.Navigate(dailySalePage);
                }
                else
                {
                    // إذا لم يتوفر Frame، نفتحها في نافذة منبثقة (الحل الأضمن)
                    Window popupWindow = new Window
                    {
                        Content = dailySalePage,
                        Title = "سجل المبيعات اليومية 🌸",
                        Width = 1100,
                        Height = 700,
                        WindowStartupLocation = WindowStartupLocation.CenterScreen
                    };
                    popupWindow.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("عذراً لونا، حدث خطأ: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("هل ترغبين في تسجيل الخروج؟ 🌸", "تأكيد", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                this.Close();
        }

        private void btnChangePass_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fullText = lblUsername.Text;
                string userToChange = fullText.Split('-')[0].Trim();
                ChangePassword cp = new ChangePassword(userToChange);
                cp.Owner = this;
                cp.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                cp.ShowDialog();
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }
    }
}