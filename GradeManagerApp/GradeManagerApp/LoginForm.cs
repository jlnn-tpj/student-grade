using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace GradeManagerApp
{ 
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }
      
        private void btnLogin_Click(object sender, EventArgs e)
        {
            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text.Trim();

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Enter username and password.");
                return;
            }

            try
            {
                string sql = "SELECT UserId, Username, PasswordHash, FullName, Role FROM Users WHERE Username=@u";
                var dt = DBHelper.GetDataTable(sql, new SqlParameter("@u", user));
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("Invalid credentials.");
                    return;
                }

                var row = dt.Rows[0];
                string stored = row["PasswordHash"].ToString();
                if (stored != pass)
                {
                    MessageBox.Show("Invalid credentials.");
                    return;
                }

                string role = row["Role"].ToString();
                int userId = Convert.ToInt32(row["UserId"]);
                string fullName = row["FullName"].ToString();

                if (role.Equals("Teacher", StringComparison.OrdinalIgnoreCase))
                {
                    var tcf = new TeacherForm(userId, fullName);
                    this.Hide();
                    tcf.ShowDialog();
                    this.Show();
                }
                else if (role.Equals("Student", StringComparison.OrdinalIgnoreCase))
                {
                    var dt2 = DBHelper.GetDataTable("SELECT StudentId FROM Students WHERE UserId=@uid", new SqlParameter("@uid", userId));
                    if (dt2.Rows.Count == 0) { MessageBox.Show("Student record not found."); return; }
                    int studentId = Convert.ToInt32(dt2.Rows[0]["StudentId"]);
                    var sf = new StudentForm(studentId, fullName);
                    this.Hide();
                    sf.ShowDialog();
                    this.Show();
                }
                else if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    var tcf = new TeacherForm(userId, fullName, isAdmin: true);
                    this.Hide();
                    tcf.ShowDialog();
                    this.Show();
                }
            }
            catch (Exception ex) // dagdag exception
            {
                MessageBox.Show("Login error: " + ex.Message);
            }
        }
    }
}
