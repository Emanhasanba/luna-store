using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Input;

namespace KawaiiPOS
{
    public partial class Qty : Window
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private DBConnection dbcon = new DBConnection();
        private Cashier _cashier;

        private string? pcode;
        private double price;
        private string? transno;

        public Qty(Cashier cashier)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            this._cashier = cashier;

            // ضبط التركيز على مربع النص عند الفتح
            txtQty.Focus();
        }

        public void ProductDetails(string pcode, double price, string transno)
        {
            this.pcode = pcode;
            this.price = price;
            this.transno = transno;
        }

        private void txtQty_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                try
                {
                    if (string.IsNullOrEmpty(txtQty.Text)) return;

                    // التحقق من أن الكمية المدخلة رقم صحيح
                    if (!int.TryParse(txtQty.Text, out int quantity) || quantity <= 0)
                    {
                        MessageBox.Show("لونا، يرجى إدخال كمية صحيحة! 🌸");
                        return;
                    }

                    if (cn.State != System.Data.ConnectionState.Open) cn.Open();

                    // --- الجزء المضاف: التحقق من المتوفر في المخزن قبل الإضافة ---
                    int stockQty = 0;
                    using (MySqlCommand checkCmd = new MySqlCommand("SELECT qty FROM tb_product WHERE pcode = @pcode", cn))
                    {
                        checkCmd.Parameters.AddWithValue("@pcode", pcode);
                        object result = checkCmd.ExecuteScalar();
                        if (result != null) stockQty = Convert.ToInt32(result);
                    }

                    if (quantity > stockQty)
                    {
                        MessageBox.Show($"عذراً لونا! 🎀 المخزن لا يكفي.\nالمتوفر حالياً: {stockQty} فقط.",
                                        "نفاد المخزون", MessageBoxButton.OK, MessageBoxImage.Warning);
                        cn.Close();
                        return; // الخروج من الدالة لمنع الإضافة للسلة
                    }
                    // ---------------------------------------------------------

                    // التعديل: إضافة حقل status لضمان ظهور المنتج في السلة ✨
                    string query = @"INSERT INTO tbcart (transno, pcode, price, qty, disc, disc_percent, sdate, cashier, total, status) 
                                     VALUES (@transno, @pcode, @price, @qty, @disc, @disc_percent, @sdate, @cashier, @total, 'Pending')";

                    double totalWithoutDiscount = price * quantity;

                    cmd = new MySqlCommand(query, cn);
                    cmd.Parameters.AddWithValue("@transno", transno);
                    cmd.Parameters.AddWithValue("@pcode", pcode);
                    cmd.Parameters.AddWithValue("@price", price);
                    cmd.Parameters.AddWithValue("@qty", quantity);

                    // يبدأ بخصم 0 كما طلبتِ تماماً
                    cmd.Parameters.AddWithValue("@disc", 0.00);
                    cmd.Parameters.AddWithValue("@disc_percent", 0.00);

                    cmd.Parameters.AddWithValue("@sdate", DateTime.Now.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@cashier", _cashier.lblUsername.Text);
                    cmd.Parameters.AddWithValue("@total", totalWithoutDiscount);

                    cmd.ExecuteNonQuery();
                    cn.Close();

                    _cashier.LoadCart(); // تحديث السلة فوراً
                    this.Close();
                }
                catch (Exception ex)
                {
                    if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                    MessageBox.Show("خطأ في الإضافة: " + ex.Message);
                }
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void txtQty_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            // يبقى فارغاً
        }
    }
}