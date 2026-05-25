using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace KawaiiPOS
{
    public partial class ProductStockIn : Window
    {
        MySqlConnection cn;
        MySqlCommand cmd;
        DBConnection dbcon = new DBConnection();
        StockIn stockInParent; // مرجع للنافذة الأم لتحديث جدولها

        public ProductStockIn(StockIn parent)
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            this.stockInParent = parent;
            LoadProducts();
        }

        // 1. تحميل المنتجات من جدول tb_product
        public void LoadProducts()
        {
            try
            {
                int i = 0;
                DataTable dt = new DataTable();
                dt.Columns.Add("No");
                dt.Columns.Add("Pcode");
                dt.Columns.Add("Description");
                // حذفنا dt.Columns.Add("Qty"); لأننا لا نحتاجها هنا

                cn.Open();
                // جلب الكود والوصف فقط
                string query = "SELECT pcode, pdesc FROM tb_product WHERE pdesc LIKE @search OR pcode LIKE @search";
                cmd = new MySqlCommand(query, cn);
                cmd.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");

                MySqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dt.Rows.Add(i, dr["pcode"].ToString(), dr["pdesc"].ToString());
                }
                dr.Close();
                cn.Close();

                dgvProduct.ItemsSource = dt.DefaultView;
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show("خطأ في تحميل المنتجات: " + ex.Message);
            }
        }

        // 2. البحث التلقائي أثناء الكتابة
        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadProducts();
        }

        // 3. عند الضغط على زر "اختيار ✨"
        private void btnSelect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // جلب السطر المحدد من الجدول
                DataRowView row = (DataRowView)((Button)e.Source).DataContext;

                // --- تصميم واجهة لونا المخصصة برمجياً ---
                Window customDialog = new Window
                {
                    Title = "تأكيد الإضافة",
                    Width = 350,
                    Height = 250,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = System.Windows.Media.Brushes.Transparent,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Topmost = true
                };

                Border border = new Border
                {
                    Background = System.Windows.Media.Brushes.White,
                    CornerRadius = new CornerRadius(20),
                    BorderBrush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#DB7093"),
                    BorderThickness = new Thickness(3),
                    Padding = new Thickness(20)
                };

                StackPanel stack = new StackPanel { FlowDirection = FlowDirection.RightToLeft };
                stack.Children.Add(new TextBlock { Text = "🌸 إضافة صنف جديد للمخزن", FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#C71585"), Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Center });
                stack.Children.Add(new TextBlock { Text = $"الصنف: {row["Description"]}", FontSize = 11, Foreground = System.Windows.Media.Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
                stack.Children.Add(new TextBlock { Text = "لطفاً لونا، أدخلي الكمية المستلمة:", FontSize = 12, Margin = new Thickness(0, 0, 0, 5) });

                TextBox txtQty = new TextBox { Text = "1", Height = 35, FontSize = 18, TextAlignment = TextAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 15) };
                stack.Children.Add(txtQty);

                UniformGrid buttonsGrid = new UniformGrid { Columns = 2 };
                // لون بنفسجي بدلاً من الأزرق 🎀
                Button btnYes = new Button { Content = "نعم، إضافة ✨", Height = 35, Margin = new Thickness(5), Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#9370DB"), Foreground = System.Windows.Media.Brushes.White, FontWeight = FontWeights.Bold };
                Button btnNo = new Button { Content = "لا، إلغاء", Height = 35, Margin = new Thickness(5), Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#FFB6C1"), Foreground = System.Windows.Media.Brushes.White };

                btnYes.Click += (s, ev) => { customDialog.DialogResult = true; customDialog.Close(); };
                btnNo.Click += (s, ev) => { customDialog.DialogResult = false; customDialog.Close(); };

                buttonsGrid.Children.Add(btnYes);
                buttonsGrid.Children.Add(btnNo);
                stack.Children.Add(buttonsGrid);
                border.Child = stack;
                customDialog.Content = border;

                if (customDialog.ShowDialog() == true)
                {
                    if (int.TryParse(txtQty.Text, out int qty) && qty > 0)
                    {
                        cn.Open();

                        // 1. إضافة السجل (لاحظي الحالة 'Pending' لكي يراها جدول الاستلام)
                        string queryInsert = @"INSERT INTO tbstockin (refno, pcode, qty, sdate, stockinby, supplierid, status) 
                                     VALUES (@refno, @pcode, @qty, @sdate, @by, @supplierid, 'Pending')";

                        cmd = new MySqlCommand(queryInsert, cn);
                        cmd.Parameters.AddWithValue("@refno", stockInParent.txtRefNo.Text);
                        cmd.Parameters.AddWithValue("@pcode", row["Pcode"]); // التأكد من مطابقة اسم العمود في DataTable
                        cmd.Parameters.AddWithValue("@qty", qty);
                        cmd.Parameters.AddWithValue("@sdate", stockInParent.dtStockDate.SelectedDate);
                        cmd.Parameters.AddWithValue("@by", stockInParent.txtStockInBy.Text);
                        cmd.Parameters.AddWithValue("@supplierid", stockInParent.cmbSupplier.SelectedValue);
                        cmd.ExecuteNonQuery();

                        // 2. تحديث جدول المنتجات فوراً
                        string queryUpdate = "UPDATE tb_product SET qty = qty + @qty WHERE pcode = @pcode";
                        using (MySqlCommand cmdUp = new MySqlCommand(queryUpdate, cn))
                        {
                            cmdUp.Parameters.AddWithValue("@qty", qty);
                            cmdUp.Parameters.AddWithValue("@pcode", row["Pcode"]);
                            cmdUp.ExecuteNonQuery();
                        }

                        cn.Close();

                        // 3. تحديث جدول النافذة الأم
                        stockInParent.LoadStockIn();

                        // 4. إغلاق هذه النافذة للعودة للجدول الأساسي (اختياري)
                        // this.Close(); 
                    }
                    else
                    {
                        MessageBox.Show("عذراً لونا، يرجى إدخال رقم صحيح 🎀");
                    }
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                MessageBox.Show("خطأ أثناء الإضافة: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void dgvProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}