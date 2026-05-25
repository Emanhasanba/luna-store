using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Input;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.Win32;
using System.Globalization;

namespace KawaiiPOS
{
    public partial class Receipt : Window
    {
        private MySqlConnection? cn;
        private readonly DBConnection dbcon = new DBConnection();
        private readonly string _transNo;
        private string storeName = "";
        private string storeAddress = "";

        public Receipt(string transNo)
        {
            InitializeComponent();
            // تفعيل رخصة QuestPDF
            QuestPDF.Settings.License = LicenseType.Community;

            string? connString = dbcon.myConnection();
            if (string.IsNullOrEmpty(connString)) throw new Exception("فشل الاتصال! 🌸");
            cn = new MySqlConnection(connString);

            _transNo = transNo;
            LoadData();
        }

        #region Window Controls
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) this.DragMove();
        }

        private void btnMinimize_Click(object sender, RoutedEventArgs e) => this.WindowState = WindowState.Minimized;

        private void btnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized) this.WindowState = WindowState.Normal;
            else this.WindowState = WindowState.Maximized;
        }

        private void btnClose_Click(object sender, RoutedEventArgs e) => this.Close();
        #endregion

        // ... (باقي المكتبات والمشيد)

       private void LoadData()
{
    DataTable dt = new DataTable();
    try
    {
        if (cn == null) return;
        if (cn.State != ConnectionState.Open) cn.Open();

        // 1. جلب بيانات المتجر
        using (var cmdStore = new MySqlCommand("SELECT * FROM tb_store LIMIT 1", cn))
        using (var dr = cmdStore.ExecuteReader())
        {
            if (dr.Read())
            {
                lblStoreName.Text = storeName = dr["store"]?.ToString() ?? "متجر لونا 🌸";
                lblAddress.Text = storeAddress = dr["address"]?.ToString() ?? "";
            }
        }

        // 2. جلب بيانات المنتجات
        string query = @"SELECT p.pdesc, c.qty, c.price, c.disc_percent, c.disc, c.tax_amount, c.total, c.cashier 
                         FROM tbcart c INNER JOIN tb_product p ON c.pcode = p.pcode 
                         WHERE c.transno = @transno";

        using (var cmd = new MySqlCommand(query, cn))
        {
            cmd.Parameters.AddWithValue("@transno", _transNo);
            using (var da = new MySqlDataAdapter(cmd)) da.Fill(dt);
        }

        // إضافة الأعمدة الجديدة للتعامل مع العرض النظيف
        dt.Columns.Add("clean_qty");
        dt.Columns.Add("clean_disc_percent"); // هذا العمود هو المهم للخصم
        dt.Columns.Add("clean_total");
        dt.Columns.Add("tax_percent_display");

        decimal totalDisc = 0;
        decimal totalTax = 0;
        decimal grandTotal = 0;
        decimal subTotalBeforeAnything = 0;

        foreach (DataRow row in dt.Rows)
        {
            decimal price = Convert.ToDecimal(row["price"]);
            decimal qty = Convert.ToDecimal(row["qty"]);
            decimal rowTotal = Convert.ToDecimal(row["total"]);
            decimal rowDisc = Convert.ToDecimal(row["disc"]);
            decimal rowTax = Convert.ToDecimal(row["tax_amount"]);
            
            // تحويل نسبة الخصم إلى رقم صحيح فوراً ✂️
            decimal rawDiscPercent = Convert.ToDecimal(row["disc_percent"]);
            int fixedDiscPercent = (int)Math.Round(rawDiscPercent); 

            subTotalBeforeAnything += (price * qty);

            decimal priceAfterDisc = (price * qty) - rowDisc;
            decimal taxPercent = (priceAfterDisc > 0) ? (rowTax / priceAfterDisc) * 100 : 0;

            row["tax_percent_display"] = Math.Round(taxPercent, 0) + "%";
            row["clean_qty"] = qty.ToString("G29");
            
            // تخزين القيمة المقربة في العمود المخصص للعرض
            row["clean_disc_percent"] = fixedDiscPercent.ToString(); 
            
            row["clean_total"] = rowTotal.ToString("N0");

            totalDisc += rowDisc;
            totalTax += rowTax;
            grandTotal += rowTotal;
        }

        dgReceiptItems.ItemsSource = dt.DefaultView;
        lblTransNo.Text = _transNo;
        lblDateTime.Text = DateTime.Now.ToString("dddd، dd MMMM yyyy | hh:mm tt", new CultureInfo("ar-SA"))
                                   .Replace("AM", "صباحاً").Replace("PM", "مساءً");

        lblSubTotal.Text = subTotalBeforeAnything.ToString("N0") + " ل.س";
        lblDiscount.Text = totalDisc.ToString("N0") + " ل.س";
        lblTax.Text = totalTax.ToString("N0") + " ل.س";
        lblGrandTotal.Text = grandTotal.ToString("F0");

        if (dt.Rows.Count > 0)
            lblCashier.Text = "كاشير: " + (dt.Rows[0]["cashier"]?.ToString() ?? "لونا ✨");
    }
    catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
    finally { cn?.Close(); }
}

        // ... (باقي كود الـ PDF يبقى كما هو لأنه مرتبط بـ الـ Labels التي حدثناها)

        private void btnDownloadPDF_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var doc = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A5);
                        page.Margin(1, Unit.Centimetre);
                        page.PageColor("#FFF9FB");
                        page.ContentFromRightToLeft();

                        // الهيدر - نفس تصميمكِ
                        page.Header().Column(col => {
                            col.Item().Text("🌸 " + storeName + " 🌸").FontSize(22).FontColor("#AD1457").AlignCenter();
                            col.Item().Text(storeAddress).FontSize(10).AlignCenter();
                            col.Item().PaddingTop(5).LineHorizontal(1).LineColor("#FFC1D6");
                        });

                        page.Content().PaddingVertical(10).Column(col => {
                            col.Item().Row(r => {
                                r.RelativeItem().Text("رقم الفاتورة: " + _transNo).FontSize(9).Bold();
                                r.RelativeItem().AlignLeft().Text(lblDateTime.Text).FontSize(8);
                            });
                            col.Item().PaddingBottom(10).Text(lblCashier.Text).FontSize(9);

                            // الجدول - مع عمود الضريبة المحدث
                            col.Item().Table(table => {
                                table.ColumnsDefinition(cols => {
                                    cols.RelativeColumn(3);   // المنتج
                                    cols.RelativeColumn(1);   // كمية
                                    cols.RelativeColumn(1);   // خصم%
                                    cols.RelativeColumn(1);   // ضريبة%
                                    cols.RelativeColumn(1.5f); // إجمالي
                                });

                                table.Header(h => {
                                    h.Cell().Background("#FFD1E3").Padding(5).Text("المنتج").FontSize(9).Bold();
                                    h.Cell().Background("#FFD1E3").Padding(5).Text("كمية").FontSize(9).Bold();
                                    h.Cell().Background("#FFD1E3").Padding(5).Text("خصم%").FontSize(9).Bold();
                                    h.Cell().Background("#FFD1E3").Padding(5).Text("ضريبة%").FontSize(9).Bold();
                                    h.Cell().Background("#FFD1E3").Padding(5).Text("إجمالي").FontSize(9).Bold();
                                });

                                foreach (DataRowView row in dgReceiptItems.ItemsSource)
                                {
                                    table.Cell().BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).Text(row["pdesc"]?.ToString()).FontSize(9);
                                    table.Cell().BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).Text(row["clean_qty"].ToString()).FontSize(9);
                                    table.Cell().BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).Text(row["clean_disc_percent"].ToString() + "%").FontSize(9);
                                    table.Cell().BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).Text(row["tax_percent_display"].ToString()).FontSize(9);
                                    table.Cell().BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).Text(row["clean_total"].ToString()).FontSize(9).Bold();
                                }
                            });

                            // الفوتر للحسابات - الربط المباشر مع الشاشة لضمان التطابق
                            col.Item().PaddingTop(15).AlignRight().Background("#FFFFFF").Padding(10).Column(c => {
                                c.Item().Text("المجموع قبل الخصم: " + lblSubTotal.Text).FontSize(9);
                                c.Item().Text("إجمالي الخصم: -" + lblDiscount.Text).FontSize(9).FontColor("#D81B60");
                                c.Item().Text("إجمالي الضريبة: +" + lblTax.Text).FontSize(9);
                                c.Item().PaddingVertical(5).LineHorizontal(0.5f).LineColor("#AD1457");
                                c.Item().Row(r => {
                                    r.RelativeItem().Text("الصافي النهائي:").FontSize(14).Bold().FontColor("#AD1457");
                                    r.RelativeItem().AlignLeft().Text(lblGrandTotal.Text + " ل.س").FontSize(14).Bold().FontColor("#AD1457");
                                });
                            });
                        });
                        page.Footer().AlignCenter().Text("شكراً لزيارتكِ لمتجر لونا 🌸").FontSize(8);
                    });
                });

                SaveFileDialog sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = $"Invoice_{_transNo}.pdf" };
                if (sfd.ShowDialog() == true)
                {
                    doc.GeneratePdf(sfd.FileName);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}