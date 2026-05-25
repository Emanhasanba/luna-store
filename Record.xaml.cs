
using Microsoft.Win32;
using MySql.Data.MySqlClient;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class Record : Page
    {
        DBConnection dbcon = new DBConnection();

        public Record()
        {
            InitializeComponent();
            // تفعيل رخصة QuestPDF للطباعة
            QuestPDF.Settings.License = LicenseType.Community;

            // ضبط التواريخ افتراضياً لعام 2026 عند فتح النافذة
            DateTime today = DateTime.Now;

            // الأكثر مبيعاً: يبدأ من بداية الشهر الحالي
            dtTopFrom.SelectedDate = new DateTime(today.Year, today.Month, 1);
            dtTopTo.SelectedDate = today;

            // بقية التبويبات: تاريخ اليوم
            dtSoldFrom.SelectedDate = today;
            dtSoldTo.SelectedDate = today;
            dtCancelFrom.SelectedDate = today;
            dtCancelTo.SelectedDate = today;
            dtStockFrom.SelectedDate = today;
            dtStockTo.SelectedDate = today;
        }

        // دالة مساعدة لتنسيق التاريخ بشكل صحيح لقاعدة البيانات (تحل مشكلة الفلترة مدى الحياة)
        private string FormatDate(DateTime? date)
        {
            return date?.ToString("yyyy-MM-dd") ?? DateTime.Now.ToString("yyyy-MM-dd");
        }

        private void Dgv_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        // --- 1. تبويب الأكثر مبيعاً ---
        private void LoadTopSelling_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvTopSelling.Items.Clear();
                string sortField = (cbSortTop.SelectedIndex == 2) ? "total_qty" : "total_sum";

                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    string sql = $@"SELECT c.pcode, p.pdesc, SUM(c.qty) as total_qty, SUM(c.total) as total_sum 
                                   FROM tbcart c 
                                   INNER JOIN tb_product p ON c.pcode = p.pcode 
                                   WHERE STR_TO_DATE(c.sdate, '%Y-%m-%d') BETWEEN @d1 AND @d2 
                                   AND c.status = 'Sold' 
                                   GROUP BY c.pcode, p.pdesc 
                                   ORDER BY {sortField} DESC LIMIT 10";

                    MySqlCommand cmd = new MySqlCommand(sql, cn);
                    cmd.Parameters.AddWithValue("@d1", FormatDate(dtTopFrom.SelectedDate));
                    cmd.Parameters.AddWithValue("@d2", FormatDate(dtTopTo.SelectedDate));

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            dgvTopSelling.Items.Add(new
                            {
                                PCode = dr["pcode"].ToString(),
                                PDesc = dr["pdesc"].ToString(),
                                Qty = dr["total_qty"].ToString(),
                                Total = Convert.ToDouble(dr["total_sum"]).ToString("G29")
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ في الأكثر مبيعاً: " + ex.Message); }
        }

        // --- 2. تبويب السلع المباعة ---
        private void LoadSoldItems_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvSoldItems.Items.Clear();
                double grandTotal = 0;

                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    // جلب البيانات من الـ View المحدث
                    string sql = "SELECT * FROM vwsolditem WHERE STR_TO_DATE(sdate, '%Y-%m-%d') BETWEEN @d1 AND @d2 AND status = 'Sold'";
                    MySqlCommand cmd = new MySqlCommand(sql, cn);
                    cmd.Parameters.AddWithValue("@d1", dtSoldFrom.SelectedDate?.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@d2", dtSoldTo.SelectedDate?.ToString("yyyy-MM-dd"));

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            // جلب القيم مع التأكد من تحويلها لأرقام
                            double qty = Convert.ToDouble(dr["qty"]);
                            double disc = Convert.ToDouble(dr["disc"]);
                            double total = Convert.ToDouble(dr["total"]);

                            grandTotal += total;

                            // إضافة للجدول مع تنسيق "G29" السحري لإزالة الأصفار الزائدة
                            dgvSoldItems.Items.Add(new
                            {
                                pcode = dr["pcode"].ToString(),
                                pdesc = dr["pdesc"].ToString(),
                                // هنا السر: نحدد كل قيمة لوحدها بتنسيقها الصحيح
                                price = Convert.ToDouble(dr["price"]).ToString("G29"), // سيظهر 1,500.00 بشكل مستقل
                                qty = Convert.ToDouble(dr["qty"]).ToString("G29"),   // ستظهر 1 لوحدها
                                disc = Convert.ToDouble(dr["disc"]).ToString("G29"),  // الخصم لوحده
                                total = Convert.ToDouble(dr["total"]).ToString("G29")   // الإجمالي لوحده

                            });
                        }
                    }
                }
                lblTotalSold.Text = grandTotal.ToString("G29");
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ: " + ex.Message);
            }
        }

        // --- 3. تبويب نقص المخزون ---
        private void LoadCriticalItems_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvCritical.Items.Clear();
                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    // جلب البيانات من View النواقص
                    MySqlCommand cmd = new MySqlCommand("SELECT * FROM vmcriticalitems", cn);
                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            // معالجة الأرقام لتظهر صحيحة ونظيفة
                            double priceVal = Convert.ToDouble(dr["price"]);
                            double reorderVal = Convert.ToDouble(dr["reorder"]);
                            double qtyVal = Convert.ToDouble(dr["qty"]);

                            dgvCritical.Items.Add(new
                            {
                                pcode = dr["pcode"].ToString(),
                                barcode = dr["barcode"].ToString(),
                                pdesc = dr["pdesc"].ToString(),
                                brand = dr["brand"].ToString(),
                                category = dr["category"].ToString(),

                                // السعر يفضل بقاء الفواصل المالية له (مثلاً 1,500.00)
                                price = priceVal.ToString("G29"),

                                // الكمية وحد الطلب تظهر كأرقام صحيحة (مثلاً 10 بدل 10.00)
                                reorder = reorderVal.ToString("G29"),
                                qty = qtyVal.ToString("G29")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في النواقص: " + ex.Message);
            }
        }

        // --- 4. تبويب جرد المخزون (تم الإصلاح) ---
        private void LoadInventory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvInventory.Items.Clear();
                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    MySqlCommand cmd = new MySqlCommand("SELECT * FROM vminventorylist", cn);
                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            // تحويل القيم
                            double priceVal = Convert.ToDouble(dr["price"]);
                            double qtyVal = Convert.ToDouble(dr["qty"]);

                            dgvInventory.Items.Add(new
                            {
                                barcode = dr["barcode"].ToString(),
                                pdesc = dr["pdesc"].ToString(),
                                brand = dr["brand"].ToString(),
                                category = dr["category"].ToString(),

                                // السعر (N2 ليبقى مالي بفاصلتين)
                                price = priceVal.ToString("G29"),

                                // الكمية بصيغة F0 تظهر أرقام صحيحة فقط (مثلاً 19 بدل 19.00)
                                qty = qtyVal.ToString("G29")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في الجرد: " + ex.Message);
            }
        }

        // --- 5. العمليات الملغاة ---
        private void LoadCancelled_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvCancelled.Items.Clear(); // تنظيف الجدول قبل البدء

                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    // استعلام جلب البيانات
                    string sql = "SELECT * FROM vmcancelitems WHERE STR_TO_DATE(sdate, '%Y-%m-%d') BETWEEN @d1 AND @d2";
                    MySqlCommand cmd = new MySqlCommand(sql, cn);
                    cmd.Parameters.AddWithValue("@d1", dtCancelFrom.SelectedDate?.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@d2", dtCancelTo.SelectedDate?.ToString("yyyy-MM-dd"));

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        // فحص: هل توجد بيانات؟
                        if (dr.HasRows)
                        {
                            while (dr.Read())
                            {
                                // حساب القيم لعرضها بشكل جميل ومنفصل
                                double p = dr["price"] != DBNull.Value ? Convert.ToDouble(dr["price"]) : 0;
                                double q = dr["qty"] != DBNull.Value ? Convert.ToDouble(dr["qty"]) : 0;
                                double t = p * q;

                                dgvCancelled.Items.Add(new
                                {
                                    transno = dr["transno"].ToString(),
                                    pcode = dr["pcode"].ToString(),
                                    pdesc = dr["pdesc"].ToString(),
                                    price = p.ToString("G29"),
                                    qty = q.ToString("G29"),
                                    total = t.ToString("G29"),
                                    sdate = dr["sdate"].ToString(),
                                    voidby = dr["voidby"].ToString(), // يظهر "سارة/لونا"
                                    reason = dr["reason"].ToString(),
                                    action = dr["action"].ToString()
                                });
                            }
                        }
                        else
                        {
                            // الرسالة اللطيفة التي طلبتِها في حال عدم وجود بيانات
                            MessageBox.Show("لا توجد بيانات ملغاة لهذه الفترة يا لونا 🌸", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // رسالة في حال حدوث خطأ برمجي فعلي
                MessageBox.Show("عذراً، حدث خطأ غير متوقع: " + ex.Message, "مركز التقارير", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // --- 6. تاريخ التوريد ---
        private void LoadStockHistory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                dgvStockHistory.Items.Clear();
                using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
                {
                    cn.Open();
                    string sql = "SELECT * FROM vmstockinlist WHERE STR_TO_DATE(sdate, '%Y-%m-%d') BETWEEN @d1 AND @d2";
                    MySqlCommand cmd = new MySqlCommand(sql, cn);
                    cmd.Parameters.AddWithValue("@d1", FormatDate(dtStockFrom.SelectedDate));
                    cmd.Parameters.AddWithValue("@d2", FormatDate(dtStockTo.SelectedDate));

                    using (MySqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            // تحويل الكمية لتظهر بشكل مرن (صحيح أو عشري بدون أصفار زائدة)
                            double qtyVal = Convert.ToDouble(dr["qty"]);

                            dgvStockHistory.Items.Add(new
                            {
                                refno = dr["refno"].ToString(),
                                pdesc = dr["pdesc"].ToString(),
                                // هنا نستخدم G29 لضمان الدقة والجمال في العرض
                                qty = qtyVal.ToString("G29"),
                                stockinby = dr["stockinby"].ToString(),
                                sdate = dr["sdate"].ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في التوريد: " + ex.Message);
            }
        }
        // --- أزرار الطباعة (تم ربط جميع الدوال الناقصة) ---
        private void PrintTopSelling_Click(object sender, RoutedEventArgs e) => ExportToPdf("تقرير الأكثر مبيعاً", dgvTopSelling);
        private void PrintSoldItems_Click(object sender, RoutedEventArgs e) => ExportToPdf("سجل المبيعات", dgvSoldItems);
        private void PrintInventory_Click(object sender, RoutedEventArgs e) => ExportToPdf("جرد المخزون", dgvInventory);
        private void PrintCancelled_Click(object sender, RoutedEventArgs e) => ExportToPdf("سجل الملغيات", dgvCancelled);
        private void PrintStockHistory_Click(object sender, RoutedEventArgs e) => ExportToPdf("سجل التوريدات", dgvStockHistory);

        // محرك الطباعة PDF باستخدام QuestPDF
    private void ExportToPdf(string reportTitle, DataGrid grid)
{
    if (grid.Items.Count == 0)
    {
        MessageBox.Show("الجدول فارغ، لا توجد بيانات للطباعة 🌸");
        return;
    }

    string storeName = "متجر لونا 🌸";

    try
    {
        using (MySqlConnection cn = new MySqlConnection(dbcon.myConnection()))
        {
            cn.Open();
            using (var cmd = new MySqlCommand("SELECT store FROM tb_store LIMIT 1", cn))
            {
                var result = cmd.ExecuteScalar();
                if (result != null) storeName = result.ToString();
            }
        }

        var reportData = grid.Items.Cast<object>().ToList();
        var properties = reportData.First().GetType().GetProperties();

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
                    col.Item().Text("🌸 " + storeName + " 🌸").FontSize(20).FontColor("#AD1457").AlignCenter();
                    col.Item().PaddingTop(2).Text(reportTitle).FontSize(14).AlignCenter().FontColor("#D81B60");
                    col.Item().PaddingTop(5).LineHorizontal(1).LineColor("#FFC1D6");
                });

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30); // ت
                        foreach (var prop in properties)
                        {
                            // توسيع عمود التاريخ والمنتج لضمان ظهورهم بشكل صح
                            if (prop.Name.ToLower() == "sdate" || prop.Name.ToLower().Contains("date"))
                                columns.RelativeColumn(1.5f); 
                            else if (prop.Name.ToLower() == "pdesc")
                                columns.RelativeColumn(2.5f);
                            else
                                columns.RelativeColumn(1f);
                        }
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("ت");
                        foreach (var prop in properties)
                        {
                            header.Cell().Element(HeaderStyle).Text(TranslateHeader(prop.Name));
                        }
                        IContainer HeaderStyle(IContainer c) => c.Background("#FFD1E3").Padding(5).AlignCenter()
                            .DefaultTextStyle(x => x.SemiBold().FontColor("#AD1457").FontSize(9));
                    });

                    int index = 1;
                    foreach (var item in reportData)
                    {
                        string rowBg = (index % 2 == 0) ? "#FFF0F5" : "#FFFFFF";
                        table.Cell().Element(RowStyle).Background(rowBg).Text(index++.ToString());

                        foreach (var prop in properties)
                        {
                            var rawValue = prop.GetValue(item);
                            string finalVal = "";

                            // --- الجزء المسؤول عن ضبط التاريخ صح ---
                            if (prop.Name.ToLower() == "sdate" || rawValue is DateTime)
                            {
                                if (DateTime.TryParse(rawValue?.ToString(), out DateTime dt))
                                    finalVal = dt.ToString("yyyy/MM/dd"); // يظهر 2026/01/19 فقط
                                else
                                    finalVal = rawValue?.ToString() ?? "";
                            }
                            else
                            {
                                finalVal = rawValue?.ToString() ?? "";
                            }

                            table.Cell().Element(RowStyle).Background(rowBg).Text(finalVal);
                        }

                        IContainer RowStyle(IContainer c) => c.BorderBottom(0.5f).BorderColor("#FCE4EC").Padding(5).AlignCenter()
                            .DefaultTextStyle(x => x.FontSize(8).FontColor("#4A4A4A"));
                    }
                });

                page.Footer().PaddingTop(10).Row(r => {
                    string dateTimeStr = DateTime.Now.ToString("yyyy-MM-dd | hh:mm tt");
                    r.RelativeItem().Text("صدر في: " + dateTimeStr).FontSize(7).FontColor("#AD1457");
                    r.RelativeItem().AlignLeft().Text(x => {
                        x.Span("صفحة ").FontSize(7);
                        x.CurrentPageNumber().FontSize(7);
                    });
                });
            });
        });

        SaveFileDialog sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = $"{reportTitle}_{DateTime.Now:yyyyMMdd_HHmm}.pdf" };
        if (sfd.ShowDialog() == true)
        {
            doc.GeneratePdf(sfd.FileName);
            Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
        }
    }
    catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
}
        // دالة بسيطة لتحويل أسماء الأعمدة من الإنجليزية للعربية في الطباعة
        // دالة بسيطة لتحويل أسماء الأعمدة من الإنجليزية للعربية في الطباعة
        private string TranslateHeader(string englishName)
        {
            return englishName.ToLower() switch
            {
                "pcode" => "كود المنتج",
                "pdesc" => "المنتج",
                "qty" => "الكمية",
                "price" => "السعر",
                "total" => "الإجمالي",
                "disc" => "الخصم",          // هذه هي الإضافة التي ستحل مشكلتك
                "discount" => "الخصم",      // احتياطاً لو استخدمتِ الكلمة كاملة
                "barcode" => "باركود",
                "brand" => "الماركة",
                "category" => "الفئة",
                "transno" => "رقم الفاتورة",
                "sdate" => "تاريخ العمليات",  // اسم عام يناسب المبيعات والتوريد
                "refno" => "رقم المرجع",
                "stockinby" => "المستلم",
                "voidby" => "الملغي بواسطة", // إضافة لتقرير الملغيات
                "reason" => "السبب",         // إضافة لتقرير الملغيات
                "action" => "الإجراء",       // إضافة لتقرير الملغيات
                _ => englishName
            };
        }
    }
}
