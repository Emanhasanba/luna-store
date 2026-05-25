using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;

namespace KawaiiPOS
{
    public partial class Discount : Window
    {
        Cashier cashier;
        MySqlConnection cn;
        MySqlCommand cmd;
        DBConnection dbcon = new DBConnection();


        public Discount(Cashier cust)
        {
            InitializeComponent();
            this.cashier = cust;
            cn = new MySqlConnection(dbcon.myConnection());
            txtDiscPercent.Focus();
        }

        // حساب الخصم لحظياً أثناء الكتابة لونا 🌸
        private void CalculateDiscount(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            try
            {
                double totalPrice = double.Parse(txtTotalPrice.Text);
                double discPercent = 0;

                if (!double.TryParse(txtDiscPercent.Text, out discPercent)) discPercent = 0;

                double discAmount = (discPercent / 100) * totalPrice;
                double netTotal = totalPrice - discAmount;

                txtDiscAmount.Text = discAmount.ToString("F0");
                lblNetTotal.Text = netTotal.ToString("F0");
            }
            catch { }
        }

        // اعتماد الخصم وحفظه في قاعدة البيانات ✨
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MessageBox.Show("هل أنتِ متأكدة من اعتماد هذا الخصم؟ 🌸", "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    cn.Open();
                    // التعديل: تحديث النسبة (disc_percent) والمبلغ (disc) معاً ✨
                    string query = @"UPDATE tbcart SET 
                             disc = @disc, 
                             disc_percent = @percent, 
                             total = (price * qty) - @disc 
                             WHERE id = @id";

                    cmd = new MySqlCommand(query, cn);

                    // نفترض أن لديكِ TextBox للنسبة اسمه txtPercent (أو استخرجيها من الحساب)
                    double discountAmount = double.Parse(txtDiscAmount.Text);
                    double totalBeforeDisc = double.Parse(txtTotalPrice.Text);
                    double percent = (discountAmount / totalBeforeDisc) * 100;

                    cmd.Parameters.AddWithValue("@disc", discountAmount);
                    cmd.Parameters.AddWithValue("@percent", percent); // حفظ النسبة (مثلاً 50)
                    cmd.Parameters.AddWithValue("@id", txtId.Text);

                    cmd.ExecuteNonQuery();
                    cn.Close();

                    this.Close();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ في حفظ الخصم: " + ex.Message);
            }
        }
    }
}