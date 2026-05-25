using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Controls;

namespace KawaiiPOS
{
    public partial class UserAccount : Page
    {
        MySqlConnection cn;
        MySqlCommand cmd;
        DBConnection dbcon = new DBConnection();

        public UserAccount()
        {
            InitializeComponent();
            cn = new MySqlConnection(dbcon.myConnection());
            LoadUsernames();
        }

        public void clear()
        {
            txtUsername.Clear();
            txtPass.Clear();
            txtRePass.Clear();
            txtFullName.Clear();
            cbRole.SelectedIndex = -1;
            txtChangeUser.Clear();
            txtNewPass.Clear();
            txtReTypeNewPass.Clear();
            txtUsername.Focus();
        }

        public void LoadUsernames()
        {
            try
            {
                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cbUserStatus.Items.Clear();
                cn.Open();
                cmd = new MySqlCommand("SELECT username FROM tbluser", cn);
                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        cbUserStatus.Items.Add(dr["username"].ToString());
                    }
                }
                cn.Close();
            }
            catch (Exception ex) { cn.Close(); MessageBox.Show("خطأ في التحميل: " + ex.Message); }
        }

        // 1. إنشاء حساب جديد مع التشفير ✨
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // ✅ التحقق من الحقول الأساسية
                if (string.IsNullOrEmpty(txtUsername.Text) ||
                    string.IsNullOrEmpty(txtPass.Password) ||
                    string.IsNullOrEmpty(txtRePass.Password))
                {
                    MessageBox.Show("يرجى ملء جميع الحقول الأساسية 🌸");
                    return;
                }
                if (string.IsNullOrEmpty(txtUsername.Text) || txtPass.Password != txtRePass.Password)
                {
                    MessageBox.Show("يرجى التأكد من البيانات وتطابق كلمة المرور 🌸");
                    return;
                }

                // ✨ تشفير كلمة السر قبل الحفظ ✨
                string hashedPass = dbcon.HashPassword(txtPass.Password);

                cn.Open();
                string sql = "INSERT INTO tbluser(username, password, role, name, isactive) VALUES(@user, @pass, @role, @name, 'True')";
                cmd = new MySqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@user", txtUsername.Text);
                cmd.Parameters.AddWithValue("@pass", hashedPass); // الحفظ بالقيمة المشفرة
                cmd.Parameters.AddWithValue("@role", cbRole.Text);
                cmd.Parameters.AddWithValue("@name", txtFullName.Text);
                cmd.ExecuteNonQuery();
                cn.Close();

                MessageBox.Show("تم حفظ الحساب الجديد بنجاح! ✨");
                clear();
                LoadUsernames();
            }
            catch (Exception ex) { cn.Close(); MessageBox.Show("خطأ في الحفظ: " + ex.Message); }
        }

        // 2. تحديث كلمة المرور مع التشفير ✨
        private void btnUpdatePass_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtChangeUser.Text))
                {
                    MessageBox.Show("لطفاً، اختاري المستخدم أولاً من قائمة التنشيط 🌸");
                    return;
                }
                if (txtNewPass.Password != txtReTypeNewPass.Password || string.IsNullOrEmpty(txtNewPass.Password))
                {
                    MessageBox.Show("كلمات المرور الجديدة غير متطابقة أو فارغة!");
                    return;
                }

                // ✨ تشفير كلمة السر الجديدة قبل التحديث ✨
                string hashedNewPass = dbcon.HashPassword(txtNewPass.Password);

                if (cn.State == System.Data.ConnectionState.Open) cn.Close();
                cn.Open();

                string sql = "UPDATE tbluser SET password=@newpass WHERE username=@user";
                cmd = new MySqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@newpass", hashedNewPass); // التحديث بالقيمة المشفرة
                cmd.Parameters.AddWithValue("@user", txtChangeUser.Text);

                int rowsAffected = cmd.ExecuteNonQuery();
                cn.Close();

                if (rowsAffected > 0)
                {
                    MessageBox.Show($"تم تحديث كلمة المرور لـ {txtChangeUser.Text} بنجاح! ✨");
                    clear();
                }
                else
                {
                    MessageBox.Show("لم يتم العثور على اسم المستخدم في قاعدة البيانات!");
                }
            }
            catch (Exception ex) { cn.Close(); MessageBox.Show("حدث خطأ: " + ex.Message); }
        }

        // 3. تعطيل وتنشيط الحساب (لا يحتاج تشفير)
        private void btnSaveStatus_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (cbUserStatus.SelectedItem == null) return;
                string status = (chkActive.IsChecked == true) ? "True" : "False";

                cn.Open();
                cmd = new MySqlCommand("UPDATE tbluser SET isactive=@status WHERE username=@user", cn);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@user", cbUserStatus.SelectedItem.ToString());
                cmd.ExecuteNonQuery();
                cn.Close();
                MessageBox.Show("تم تحديث حالة الحساب بنجاح! ✅");
            }
            catch (Exception ex) { cn.Close(); MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void chkActive_Checked(object sender, RoutedEventArgs e)
        {
            if (chkActive != null) chkActive.Content = "الحساب نشط حالياً ✨";
        }

        private void chkActive_Unchecked(object sender, RoutedEventArgs e)
        {
            if (chkActive != null) chkActive.Content = "الحساب معطل حالياً 🔒";
        }

        private void cbUserStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbUserStatus.SelectedItem != null)
                txtChangeUser.Text = cbUserStatus.SelectedItem.ToString();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e) => clear();
    }
}