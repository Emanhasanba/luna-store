using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Windows.Navigation;

namespace KawaiiPOS
{
    // كلاس بيانات التقرير المحدث 🌸
    public class SaleReportItem
    {
        public string InvoiceNo { get; set; } = "";
        public string Description { get; set; } = "";
        public string Price { get; set; } = "";
        public string Qty { get; set; } = "";
        public string Discount { get; set; } = "";
        public string Tax { get; set; } = "";
        public string Total { get; set; } = "";
        public string Cashier { get; set; } = "";
    }

    public partial class DailySalePage : Page
    {
        private MySqlConnection cn;
        private MySqlCommand? cmd;
        private MySqlDataReader? dr;
        private DBConnection dbcon = new DBConnection();

        public string solduser { get; set; } = "";
        string storeName = "متجر لونا الرسمي";
        string storeAddress = "العنوان غير محدد";

        public DailySalePage()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            QuestPDF.Settings.License = LicenseType.Community;

            dtFrom.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            dtTo.SelectedDate = DateTime.Now;

            LoadCashier();
            LoadSold();
        }

        public void LoadStoreInfo()
        {
            try
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();
                cmd = new MySqlCommand("SELECT store, address FROM tb_store WHERE id = 1 LIMIT 1", cn);
                using (dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        storeName = dr["store"]?.ToString() ?? storeName;
                        storeAddress = dr["address"]?.ToString() ?? storeAddress;
                    }
                }
            }
            catch { }
            finally { cn.Close(); }
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e) => LoadSold();

        public void LoadCashier()
        {
            try
            {
                cbocashier.Items.Clear();
                cbocashier.Items.Add("جميع الموظفين");
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();
                cmd = new MySqlCommand("SELECT DISTINCT name FROM tbluser", cn);
                using (dr = cmd.ExecuteReader())
                {
                    while (dr.Read()) cbocashier.Items.Add(dr["name"]?.ToString() ?? "");
                }
                cbocashier.SelectedIndex = 0;
            }
            catch (Exception ex) { MessageBox.Show("خطأ تحميل الموظفين: " + ex.Message); }
            finally { cn.Close(); }
        }

        public void LoadSold()
        {
            if (dgDailySales == null || cbocashier == null || lblTotal == null) return;

            int i = 0;
            double grandTotal = 0;
            dgDailySales.Items.Clear();

            try
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();

                // قمنا بإضافة c.tax_amount هنا لملء حقل الضريبة ✨
                string sql = @"SELECT c.id, c.transno, c.pcode, p.pdesc, c.price, c.qty, c.disc, c.tax_amount, c.total, 
                               CAST(c.sdate AS CHAR) as sdate_str, c.cashier 
                        FROM tbcart AS c 
                        INNER JOIN tb_product AS p ON c.pcode = p.pcode 
                        WHERE c.status LIKE 'Sold'";

                if (dtFrom?.SelectedDate != null && dtTo?.SelectedDate != null)
                    sql += " AND c.sdate BETWEEN @from AND @to";

                string selectedCashier = cbocashier.Text ?? "";
                bool isSpecificUser = (selectedCashier != "جميع الموظفين" && !string.IsNullOrEmpty(selectedCashier));
                if (isSpecificUser) sql += " AND c.cashier LIKE @cashier";

                cmd = new MySqlCommand(sql, cn);

                if (dtFrom?.SelectedDate != null && dtTo?.SelectedDate != null)
                {
                    cmd.Parameters.AddWithValue("@from", dtFrom.SelectedDate.Value.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@to", dtTo.SelectedDate.Value.ToString("yyyy-MM-dd"));
                }
                if (isSpecificUser)
                    cmd.Parameters.AddWithValue("@cashier", "%" + selectedCashier.Trim() + "%");

                using (dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        i++;
                        double price = dr["price"] != DBNull.Value ? Convert.ToDouble(dr["price"]) : 0;
                        double disc = dr["disc"] != DBNull.Value ? Convert.ToDouble(dr["disc"]) : 0;
                        double tax = dr["tax_amount"] != DBNull.Value ? Convert.ToDouble(dr["tax_amount"]) : 0;
                        double total = dr["total"] != DBNull.Value ? Convert.ToDouble(dr["total"]) : 0;
                        grandTotal += total;

                        dgDailySales.Items.Add(new
                        {
                            No = i,
                            Id = dr["id"]?.ToString() ?? "",
                            Date = dr["sdate_str"]?.ToString() ?? "",
                            InvoiceNo = dr["transno"]?.ToString() ?? "",
                            Pcode = dr["pcode"]?.ToString() ?? "",
                            Description = dr["pdesc"]?.ToString() ?? "",
                            Price = price.ToString("N0"),
                            Qty = dr["qty"]?.ToString() ?? "0",
                            Discount = disc.ToString("N0"),
                            Tax = tax.ToString("N0"), // ملء حقل الضريبة ليعرض في الـ DataGrid
                            Total = total.ToString("N0"),
                            Cashier = dr["cashier"]?.ToString() ?? ""
                        });
                    }
                }
                lblTotal.Text = grandTotal.ToString("N0");
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            finally { cn.Close(); }
        }

        private void btnCancelRow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button?.DataContext == null) return;
                dynamic selectedRow = button.DataContext;

                CancelOrder frm = new CancelOrder(this);
                frm.txtId.Text = selectedRow.Id?.ToString();
                frm.txtTransNo.Text = selectedRow.InvoiceNo?.ToString();
                frm.txtPCode.Text = selectedRow.Pcode?.ToString();
                frm.txtDesc.Text = selectedRow.Description?.ToString();
                frm.txtPrice.Text = selectedRow.Price?.ToString().Replace(",", "") ?? "0";
                frm.txtQty.Text = selectedRow.Qty?.ToString();
                frm.txtCancelBy.Text = this.solduser;
                frm.originalQty = int.Parse(selectedRow.Qty?.ToString() ?? "0");
                frm.ShowDialog();
            }
            catch (Exception ex) { MessageBox.Show("حدث خطأ: " + ex.Message); }
        }

        public void btnPrint_Click(object sender, RoutedEventArgs e)
        {
            if (dgDailySales.Items.Count == 0) return;

            // 1. جلب معلومات المتجر
            string currentStoreName = "متجر لونا";
            string currentStoreAddress = "العنوان غير محدد";

            try
            {
                if (cn.State == ConnectionState.Open) cn.Close();
                cn.Open();
                cmd = new MySqlCommand("SELECT * FROM tb_store LIMIT 1", cn);
                dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    currentStoreName = dr["store"].ToString();
                    currentStoreAddress = dr["address"].ToString();
                }
                dr.Close();
                cn.Close();
            }
            catch { }

            // 2. تحضير الوقت والتاريخ الحالي ✨
            string reportDate = DateTime.Now.ToString("yyyy-MM-dd"); // التاريخ
            string reportTime = DateTime.Now.ToString("hh:mm tt");   // الوقت (12 ساعة)

            var itemsToPrint = new List<SaleReportItem>();
            foreach (var item in dgDailySales.Items)
            {
                dynamic s = item;
                itemsToPrint.Add(new SaleReportItem
                {
                    InvoiceNo = s.InvoiceNo,
                    Description = s.Description,
                    Price = s.Price,
                    Qty = s.Qty,
                    Discount = s.Discount,
                    Tax = s.Tax,
                    Total = s.Total,
                    Cashier = s.Cashier
                });
            }

            try
            {
                var doc = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(1, Unit.Centimetre);
                        page.PageColor("#FFF9FB");
                        page.ContentFromRightToLeft();

                        page.Header().Column(col =>
                        {
                            // اسم المتجر والعنوان
                            col.Item().AlignCenter().Text($"🌸 {currentStoreName} 🌸").FontSize(20).FontColor("#AD1457").Bold();
                            col.Item().AlignCenter().Text(currentStoreAddress).FontSize(11).FontColor("#616161");

                            // إضافة التاريخ والوقت في سطر واحد تحت العنوان 📅🕒
                            col.Item().AlignCenter().Text(text => {
                                text.Span("تاريخ التقرير: ").FontSize(10);
                                text.Span(reportDate).FontSize(10).Bold();
                                text.Span(" | ").FontSize(10);
                                text.Span("وقت الإصدار: ").FontSize(10);
                                text.Span(reportTime).FontSize(10).Bold();
                            });
                            col.Item().PaddingTop(10).PaddingBottom(5).AlignCenter().Text("تقرير مبيعات تفصيلي")
    .FontSize(16)        // كبّرنا الخط قليلاً للوضوح
    .FontColor("#AD1457")
    .SemiBold();
                            col.Item().PaddingTop(5).LineHorizontal(1).LineColor("#FFC1D6");
                        });

                        page.Content().PaddingVertical(10).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(1.2f);
                                cols.RelativeColumn(1.2f);
                                cols.RelativeColumn(2.5f);
                                cols.RelativeColumn(1);
                                cols.RelativeColumn(0.7f);
                                cols.RelativeColumn(0.8f);
                                cols.RelativeColumn(0.8f);
                                cols.RelativeColumn(1.2f);
                            });

                            table.Header(h =>
                            {
                                string[] headers = { "الفاتورة", "الموظف", "الصنف", "السعر", "الكمية", "الخصم", "الضريبة", "الإجمالي" };
                                foreach (var header in headers)
                                    h.Cell().Background("#FFD1E3").Padding(5).AlignCenter().Text(header).FontSize(8).Bold();
                            });

                            foreach (var sale in itemsToPrint)
                            {
                                table.Cell().Element(CellStyle).Text(sale.InvoiceNo);
                                table.Cell().Element(CellStyle).Text(sale.Cashier);
                                table.Cell().Element(CellStyle).AlignRight().Text(sale.Description);
                                table.Cell().Element(CellStyle).Text(sale.Price);
                                table.Cell().Element(CellStyle).Text(sale.Qty);
                                table.Cell().Element(CellStyle).Text(sale.Discount);
                                table.Cell().Element(CellStyle).Text(sale.Tax);
                                table.Cell().Element(CellStyle).Text(sale.Total);
                            }

                            static IContainer CellStyle(IContainer container) =>
                                container.BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).AlignCenter().DefaultTextStyle(x => x.FontSize(8));
                        });

                        page.Footer().AlignCenter().Text("شكراً لونا! ✨🌸").FontSize(9).FontColor("#FF80AB");
                    });
                });

                // كود الحفظ والفتح (نفسه السابق)
                SaveFileDialog sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = $"Sales_Report_{reportDate}" };
                if (sfd.ShowDialog() == true)
                {
                    doc.GeneratePdf(sfd.FileName);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ طباعة: " + ex.Message); }
        }
    }
}