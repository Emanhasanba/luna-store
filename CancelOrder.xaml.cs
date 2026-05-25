using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;

namespace KawaiiPOS
{
    public partial class CancelOrder : Window
    {
        private MySqlConnection cn;
        private DBConnection dbcon = new DBConnection();
        public int originalQty; // الكمية الأصلية قبل الإلغاء
        private DailySalePage dailySalePage;

        public CancelOrder(DailySalePage page)
        {
            InitializeComponent();
            string connectionString = dbcon.myConnection() ?? "";
            cn = new MySqlConnection(connectionString);
            this.dailySalePage = page;
            txtCancelBy.Text = "لونا 🌸";
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtReason.Text) || string.IsNullOrWhiteSpace(txtCancelQty.Text))
            {
                MessageBox.Show("الرجاء تعبئة السبب والكمية 🌸");
                return;
            }

            if (int.Parse(txtCancelQty.Text) > originalQty)
            {
                MessageBox.Show("عذراً لونا، لا يمكن إلغاء كمية أكبر من الموجودة! ✨");
                return;
            }

            Void voidFrame = new Void(this);
            voidFrame.ShowDialog();
        }

        public void ProcessCancellation(string adminName)
        {
            try
            {
                // 1. سؤال لونا: نعم أو لا؟
                MessageBoxResult result = MessageBox.Show("هل تريد إعادة الكمية الملغاة إلى المخزن؟", "تحديث المخزن", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();

                // 2. تحديد الكمية المراد إلغاؤها بدقة (مثلاً 3)
                int qtyToCancel = int.Parse(txtCancelQty.Text);
                int id = int.Parse(txtId.Text);
                string productCode = txtPCode.Text;
                double unitPrice = double.Parse(txtPrice.Text);

                // 3. تحديث المخزن (فقط إذا اختارت لونا نعم)
                // نستخدم qtyToCancel (الـ 3 قطع) وليس المتبقي
                if (result == MessageBoxResult.Yes)
                {
                    string updateStockSql = "UPDATE tb_product SET qty = qty + @qtyToReturn WHERE pcode = @pcode";
                    using (MySqlCommand cmdStock = new MySqlCommand(updateStockSql, cn))
                    {
                        cmdStock.Parameters.AddWithValue("@qtyToReturn", qtyToCancel); // هنا السر: نرجع الـ 3
                        cmdStock.Parameters.AddWithValue("@pcode", productCode);
                        cmdStock.ExecuteNonQuery();
                    }
                }

                // 4. تحديث جدول tbcart (إنقاص المبيعات وتعديل الخصم)
                // الحسبة هنا للمتبقي (الـ 2 قطعة)
                string updateCartSql = @"UPDATE tbcart 
                                 SET disc = (disc / qty) * (qty - @cancelQty),
                                     total = ((qty - @cancelQty) * price) - ((disc / qty) * (qty - @cancelQty)),
                                     qty = qty - @cancelQty
                                 WHERE id = @id";

                using (MySqlCommand cmdUpdate = new MySqlCommand(updateCartSql, cn))
                {
                    cmdUpdate.Parameters.AddWithValue("@cancelQty", qtyToCancel);
                    cmdUpdate.Parameters.AddWithValue("@id", id);
                    cmdUpdate.ExecuteNonQuery();
                }

                // 5. توثيق الـ 3 قطع الملغاة في جدول tbcancel
                string sqlInsert = @"INSERT INTO tbcancel (transno, pcode, price, qty, total, sdate, voidby, cancelledby, reason, action) 
                             VALUES (@transno, @pcode, @price, @qty, @total, @sdate, @voidby, @cancelledby, @reason, @action)";

                using (MySqlCommand cmdInsert = new MySqlCommand(sqlInsert, cn))
                {
                    double amountForCancelled = qtyToCancel * unitPrice; // حساب قيمة الـ 3 قطع

                    cmdInsert.Parameters.AddWithValue("@transno", txtTransNo.Text);
                    cmdInsert.Parameters.AddWithValue("@pcode", productCode);
                    cmdInsert.Parameters.AddWithValue("@price", unitPrice);
                    cmdInsert.Parameters.AddWithValue("@qty", qtyToCancel); // تسجيل الـ 3 ملغية
                    cmdInsert.Parameters.AddWithValue("@total", amountForCancelled);
                    cmdInsert.Parameters.AddWithValue("@sdate", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmdInsert.Parameters.AddWithValue("@voidby", txtCancelBy.Text);
                    cmdInsert.Parameters.AddWithValue("@cancelledby", adminName);
                    cmdInsert.Parameters.AddWithValue("@reason", txtReason.Text);
                    cmdInsert.Parameters.AddWithValue("@action", result == MessageBoxResult.Yes ? "تم الإرجاع للمخزن" : "إلغاء بدون إرجاع");
                    cmdInsert.ExecuteNonQuery();
                }

                // 6. التحقق النهائي من حالة السطر
                string statusSql = "UPDATE tbcart SET status = 'Cancelled' WHERE id = @id AND qty <= 0";
                using (MySqlCommand cmdStatus = new MySqlCommand(statusSql, cn))
                {
                    cmdStatus.Parameters.AddWithValue("@id", id);
                    cmdStatus.ExecuteNonQuery();
                }

                cn.Close();
                MessageBox.Show($"تم إلغاء {qtyToCancel} قطع وتحديث المخزن بنجاح! ✨🌸");

                if (dailySalePage != null) dailySalePage.LoadSold();
                this.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}