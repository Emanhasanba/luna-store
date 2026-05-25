using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class Tax : Window
    {
        private Cashier cashier;
        private MySqlConnection cn;
        private MySqlCommand cmd;
        private DBConnection dbcon = new DBConnection();
        // متغير لمنع التعليق وتكرار الحدث
        private bool isCalculating = false;

        public Tax(Cashier cust)
        {
            InitializeComponent();
            this.cashier = cust;
            cn = new MySqlConnection(dbcon.myConnection());
            txtTaxPercent.Focus();
        }

        private void CalculateTax(object sender, TextChangedEventArgs e)
        {
            if (isCalculating) return;
            if (txtTaxPercent == null || txtBeforeTax == null || lblGrandTotal == null) return;

            try
            {
                isCalculating = true;

                // تنظيف النص من أي فواصل قديمة لتحويله لرقم صحيح
                double.TryParse(txtBeforeTax.Text.Replace(",", ""), out double priceValue);
                double.TryParse(txtTaxPercent.Text, out double percentValue);

                // الحسابات
                double taxAmount = priceValue * (percentValue / 100);
                double grandTotal = priceValue + taxAmount;

                // "F0" تعني رقم ثابت بدون أي خانات عشرية (Fixed-point 0 decimal places)
                // هذا سيحل مشكلة المربعات نهائياً لأن النص سيكون أرقاماً فقط
                txtTaxAmount.Text = taxAmount.ToString("F0");
                lblGrandTotal.Text = grandTotal.ToString("F0");
            }
            catch { }
            finally
            {
                isCalculating = false;
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtId.Text))
                {
                    MessageBox.Show("من فضلكِ لونا، حددي الصنف أولاً! 🌸");
                    return;
                }

                if (MessageBox.Show("هل أنتِ متأكدة من حفظ الضريبة؟ ✨", "تأكيد الحفظ", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    if (cn.State != ConnectionState.Open) cn.Open();

                    // تحديث قاعدة البيانات
                    string query = @"UPDATE tbcart SET 
                                     tax_amount = @tax, 
                                     tax_percent = @percent, 
                                     total = (price * qty) - disc + @tax 
                                     WHERE id = @id";

                    cmd = new MySqlCommand(query, cn);

                    double finalTax = 0;
                    double finalPercent = 0;
                    double.TryParse(txtTaxAmount.Text, out finalTax);
                    double.TryParse(txtTaxPercent.Text, out finalPercent);

                    cmd.Parameters.AddWithValue("@tax", finalTax);
                    cmd.Parameters.AddWithValue("@percent", finalPercent);
                    cmd.Parameters.AddWithValue("@id", txtId.Text);

                    cmd.ExecuteNonQuery();
                    cn.Close();

                    cashier.LoadCart();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("حدث خطأ يا لونا: " + ex.Message);
            }
        }
    }
}