using Microsoft.Win32;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using SkiaSharp;
using ZXing;
using ZXing.SkiaSharp;
using ZXing.QrCode;

namespace KawaiiPOS
{
    public partial class Barcode : Page
    {
        private MySqlConnection cn;
        private DBConnection dbcon = new DBConnection();
        private SKBitmap? _currentBarcodeBitmap;
        private string _pcodeFileName = "";

        public Barcode()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadProductFeed();
        }

        public void LoadProductFeed()
        {
            List<ProductViewModel> products = new List<ProductViewModel>();
            try
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();

                // الاستعلام الذي يربط الجداول لجلب الأسماء بدلاً من الـ ID
                string query = @"SELECT p.pcode, p.barcode, p.pdesc, b.Brand, cat.Category, p.price 
                                FROM tb_product AS p 
                                INNER JOIN tb_brands AS b ON p.bid = b.id 
                                INNER JOIN tb_category AS cat ON p.pcid = cat.id 
                                WHERE p.pdesc LIKE @search OR p.pcode LIKE @search";

                using (var cmd = new MySqlCommand(query, cn))
                {
                    cmd.Parameters.AddWithValue("@search", $"%{(txtSearch?.Text ?? "")}%");
                    using (var dr = cmd.ExecuteReader())
                    {
                        int i = 0;
                        while (dr.Read())
                        {
                            products.Add(new ProductViewModel
                            {
                                No = ++i,
                                Pcode = dr["pcode"]?.ToString(),
                                Barcode = dr["barcode"]?.ToString(),
                                Description = dr["pdesc"]?.ToString(),
                                Brand = dr["Brand"]?.ToString(),
                                Category = dr["Category"]?.ToString(),
                                Price = $"{Convert.ToDouble(dr["price"]):#,##0.00} ل س"
                            });
                        }
                    }
                }
                dgvBarcode.ItemsSource = products;
            }
            catch (Exception ex) { MessageBox.Show("خطأ قاعدة البيانات: " + ex.Message); }
            finally { cn.Close(); }
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            if (dgvBarcode.SelectedItem is not ProductViewModel selected) return;

            try
            {
                _pcodeFileName = selected.Pcode ?? "QR";

                // الطريقة الأكثر أماناً: وضع كود المنتج فقط
                // أو وضع رابط (URL) لصفحة المنتج في متجرك
                string secureInfo = selected.Pcode;

                var writer = new BarcodeWriter
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new QrCodeEncodingOptions
                    {
                        Height = 300,
                        Width = 300,
                        Margin = 2,
                        ErrorCorrection = ZXing.QrCode.Internal.ErrorCorrectionLevel.M // مستوى حماية متوسط وسهل المسح
                    }
                };

                _currentBarcodeBitmap = writer.Write(secureInfo);

                // عرض المعاينة
                using (var image = SKImage.FromBitmap(_currentBarcodeBitmap))
                using (var data = image.Encode(SKEncodedImageFormat.Png, 100))
                using (var stream = new MemoryStream())
                {
                    data.SaveTo(stream);
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.StreamSource = new MemoryStream(stream.ToArray());
                    bitmap.EndInit();
                    imgBarcodePreview.Source = bitmap;
                }

                txtStatus.Text = "✅ تم توليد رمز آمن (ID المنتج فقط)";
            }
            catch (Exception ex) { MessageBox.Show("حدث خطأ: " + ex.Message); }
        }
        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_currentBarcodeBitmap == null) return;
            SaveFileDialog save = new SaveFileDialog { FileName = $"Full_QR_{_pcodeFileName}", Filter = "PNG Image|*.png" };
            if (save.ShowDialog() == true)
            {
                using var image = SKImage.FromBitmap(_currentBarcodeBitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                using var stream = File.OpenWrite(save.FileName);
                data.SaveTo(stream);
                MessageBox.Show("تم حفظ الملصق الشامل بنجاح 💖");
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadProductFeed();
    }

    public class ProductViewModel
    {
        public int No { get; set; }
        public string? Pcode { get; set; }
        public string? Barcode { get; set; }
        public string? Description { get; set; }
        public string? Brand { get; set; }
        public string? Category { get; set; }
        public string? Price { get; set; }
    }
}