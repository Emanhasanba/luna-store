using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace KawaiiPOS
{
    public partial class LookUpProduct : Window
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private MySqlDataReader? dr;
        private DBConnection dbcon = new DBConnection();
        private Cashier _cashier;

        public LookUpProduct(Cashier cashier)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            this._cashier = cashier;
            LoadProduct();
            txtSearch.Focus();
        }

        public void LoadProduct()
        {
            List<object> productList = new List<object>();
            try
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();

                string query = @"SELECT p.pcode, p.barcode, p.pdesc, b.Brand, c.Category, p.price 
                               FROM tb_product AS p 
                               INNER JOIN tb_brands AS b ON b.id = p.bid 
                               INNER JOIN tb_category AS c ON c.id = p.pcid 
                               WHERE p.pdesc LIKE @search OR p.pcode LIKE @search";

                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");
                dr = cmd.ExecuteReader();

                int i = 0;
                while (dr.Read())
                {
                    i++;
                    productList.Add(new
                    {
                        No = i,
                        Pcode = dr["pcode"]?.ToString() ?? "",
                        Barcode = dr["barcode"]?.ToString() ?? "",
                        Description = dr["pdesc"]?.ToString() ?? "",
                        Brand = dr["Brand"]?.ToString() ?? "",
                        Category = dr["Category"]?.ToString() ?? "",
                        // تم التعديل هنا: تحويل السعر لرقم لضمان عرض نظيف بدون أصفار زائدة
                        Price = dr["price"] != DBNull.Value ? Convert.ToDouble(dr["price"]) : 0.0
                    });
                }
                dr.Close();
                cn.Close();
                dgProduct.ItemsSource = productList;
            }
            catch (Exception ex)
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ: " + ex.Message);
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadProduct();

        private void OpenQty(object selectedItem)
        {
            dynamic selected = selectedItem;
            try
            {
                Qty qtyWindow = new Qty(_cashier);
                qtyWindow.ProductDetails(
                    selected.Pcode.ToString(),
                    Convert.ToDouble(selected.Price),
                    _cashier.lblTranNo.Text
                );
                qtyWindow.ShowDialog();
                _cashier.LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ: " + ex.Message);
            }
        }

        private void btnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            Button? btn = sender as Button;
            if (btn?.Tag != null) OpenQty(btn.Tag);
        }

        private void dgProduct_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgProduct.SelectedItem != null) OpenQty(dgProduct.SelectedItem);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape) this.Close();
        }
    }
}