using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace KawaiiPOS
{
    public partial class ChangePassword : Window
    {
        DBConnection db = new DBConnection();
        string currentUser = "";

        public ChangePassword(string usernameFromMain)
        {
            InitializeComponent();
            char[] splitters = new char[] { '-', '|', ' ' };
            this.currentUser = usernameFromMain.Split(splitters)[0].Trim();
            txtUsername.Text = currentUser;
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // ✨ 1. تشفير كلمة السر التي أدخلها المستخدم الآن لمقارنتها بالمشفر في القاعدة
                string inputPassHashed = db.HashPassword(txtCurrentPass.Password.Trim());

                // 2. جلب كلمة المرور المشفرة من القاعدة
                string passwordInDb = db.getPassword(currentUser).Trim();

                if (string.IsNullOrEmpty(passwordInDb))
                {
                    MessageBox.Show($"لم يتم العثور على بيانات للمستخدم: {currentUser} 🌸", "تنبيه");
                    return;
                }

                // ✨ 3. المقارنة الآن تتم بين "مشفر" و "مشفر"
                if (inputPassHashed != passwordInDb)
                {
                    MessageBox.Show("كلمة المرور الحالية غير صحيحة! ❌", "خطأ");
                    return;
                }

                // 4. التأكد من أن كلمة السر الجديدة ليست فارغة
                if (string.IsNullOrWhiteSpace(txtNewPass.Password))
                {
                    MessageBox.Show("الرجاء إدخال كلمة سر جديدة ✨");
                    return;
                }

                if (MessageBox.Show("هل أنتِ متأكدة من حفظ التغييرات؟ ✨", "تأكيد", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    using (MySqlConnection cn = new MySqlConnection(db.myConnection()))
                    {
                        cn.Open();
                        // ✨ 5. تشفير كلمة السر الجديدة قبل حفظها ✨
                        string newPassHashed = db.HashPassword(txtNewPass.Password.Trim());

                        string query = "UPDATE tbluser SET password = @newpass WHERE username = @user OR name = @user";
                        using (MySqlCommand cmd = new MySqlCommand(query, cn))
                        {
                            cmd.Parameters.AddWithValue("@newpass", newPassHashed);
                            cmd.Parameters.AddWithValue("@user", currentUser);
                            cmd.ExecuteNonQuery();

                            MessageBox.Show("تم تحديث كلمة المرور بنجاح 🎉🌸", "نجاح");
                            this.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}