using System;
using System.Data;
using MySql.Data.MySqlClient;
using System.Windows;
using System.Security.Cryptography; // مكتبة التشفير ✨
using System.Text; // مكتبة النصوص ✨

namespace KawaiiPOS
{
    public class DBConnection
    {
        // 1. نص الاتصال بقاعدة البيانات
        public string myConnection()
        {
            return "Server=localhost;Database=kawaiipos;Uid=root;Pwd=;";
        }

        // ✨ 2. دالة تشفير كلمة السر (SHA256) ✨
        // هذه الدالة هي المحرك الأساسي؛ تحول "123" إلى رمز طويل لا يمكن فكه
        public string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password.Trim()));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        // 3. دالة جلب البيانات وتحويلها لجدول (DataTable)
        public DataTable GetTable(string query)
        {
            DataTable table = new DataTable();
            try
            {
                using (MySqlConnection cn = new MySqlConnection(myConnection()))
                {
                    using (MySqlDataAdapter adapter = new MySqlDataAdapter(query, cn))
                    {
                        adapter.Fill(table);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في جلب البيانات: " + ex.Message);
            }
            return table;
        }

        // 4. دالة جلب كلمة المرور (المشفرة) من القاعدة للمطابقة
        public string getPassword(string nameInUi)
        {
            string password = "";
            try
            {
                using (MySqlConnection cn = new MySqlConnection(myConnection()))
                {
                    cn.Open();
                    // نستخدم LOWER لضمان مطابقة الاسم بغض النظر عن حالة الأحرف
                    string sql = "SELECT password FROM tbluser WHERE LOWER(name) = LOWER(@n) OR LOWER(username) = LOWER(@n)";
                    using (MySqlCommand cmd = new MySqlCommand(sql, cn))
                    {
                        cmd.Parameters.AddWithValue("@n", nameInUi.Trim());
                        object result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            password = result.ToString().Trim();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في الاتصال: " + ex.Message);
            }
            return password;
        }

        // 5. تحديث جلسة المستخدم النشط
        public void UpdateUserSession(string identifier)
        {
            try
            {
                using (MySqlConnection cn = new MySqlConnection(myConnection()))
                {
                    cn.Open();
                    // جعل الجميع غير نشطين
                    string disableAll = "UPDATE tbluser SET isactive = 'False'";
                    using (MySqlCommand cmd1 = new MySqlCommand(disableAll, cn)) { cmd1.ExecuteNonQuery(); }

                    // تفعيل المستخدم الحالي فقط
                    string enableCurrent = "UPDATE tbluser SET isactive = 'True' WHERE username = @id OR name = @id";
                    using (MySqlCommand cmd2 = new MySqlCommand(enableCurrent, cn))
                    {
                        cmd2.Parameters.AddWithValue("@id", identifier.Trim());
                        cmd2.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("خطأ في تحديث جلسة المستخدم: " + ex.Message);
            }
        }

        // 6. جلب اسم المستخدم النشط
        public string GetActiveUserName()
        {
            string name = "";
            try
            {
                using (MySqlConnection cn = new MySqlConnection(myConnection()))
                {
                    cn.Open();
                    string sql = "SELECT name FROM tbluser WHERE isactive = 'True' LIMIT 1";
                    using (MySqlCommand cmd = new MySqlCommand(sql, cn))
                    {
                        object result = cmd.ExecuteScalar();
                        if (result != null) name = result.ToString();
                    }
                }
            }
            catch { }
            return name;
        }
    }
}