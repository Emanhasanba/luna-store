using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Data;

namespace KawaiiPOS
{
    public partial class Settle : Window
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private DBConnection dbcon = new DBConnection();
        private Cashier cashier;

        public Settle(Cashier cashier)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            this.cashier = cashier;
            txtCash.Focus();
        }

        private void btn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
                txtCash.Text += btn.Content.ToString();
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            txtCash.Clear();
            txtCash.Focus();
        }

        private void txtCash_TextChanged(object sender, TextChangedEventArgs e) { }

        // إتمام العملية وتنسيق الرسائل بشكل راقي يا لونا 🌸
        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                long total = (long)Math.Round(double.Parse(txtSaleAmount.Text));
                long cash = string.IsNullOrEmpty(txtCash.Text) ? 0 : (long)Math.Round(double.Parse(txtCash.Text));

                if (cash < total)
                {
                    MessageBox.Show("المبلغ غير كافٍ! 🌸", "تنبيه لونا", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                long change = cash - total;
                string currentTransNo = cashier.lblTranNo.Text;

                if (cn.State != ConnectionState.Open) cn.Open();

                // 1. تحديث حالة الفاتورة
                string query = "UPDATE tbcart SET status = 'Sold' WHERE transno = @transno";
                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@transno", currentTransNo);
                cmd.ExecuteNonQuery();

                // 2. تحديث كميات المنتجات
                UpdateStock();
                cn.Close();

                // 🌸 الخطوة الأهم: إخفاء واجهة الدفع الحالية فوراً قبل فتح الفاتورة
                this.Hide();

                // 3. فتح واجهة الفاتورة
                Receipt frmReceipt = new Receipt(currentTransNo);

                // إذا أردتِ إرسال المبالغ للفاتورة (اختياري)
                // frmReceipt.lblCashPaid.Text = cash.ToString("N0");
                // frmReceipt.lblChange.Text = change.ToString("N0");

                frmReceipt.ShowDialog(); // ستظهر الفاتورة الآن وواجهة الدفع مخفية

                // 4. إعادة تهيئة الكاشير لعملية جديدة (يتم التنفيذ بعد إغلاق الفاتورة)
                cashier.GetTransNo();
                cashier.LoadCart();

                // إغلاق واجهة الدفع نهائياً من الذاكرة
                this.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("حدث خطأ بسيط: " + ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void UpdateStock()
        {
            string stockQuery = "UPDATE tb_product p INNER JOIN tbcart c ON p.pcode = c.pcode SET p.qty = p.qty - c.qty WHERE c.transno = @transno";
            using (MySqlCommand cmdStock = new MySqlCommand(stockQuery, cn))
            {
                cmdStock.Parameters.AddWithValue("@transno", cashier.lblTranNo.Text);
                cmdStock.ExecuteNonQuery();
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}