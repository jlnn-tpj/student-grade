using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace GradeManagerApp
{
    public partial class TeacherForm : Form
    {
        private int _userId;
        private bool _isAdmin;

        public TeacherForm(int userId, string fullname, bool isAdmin = false)
        {
            InitializeComponent();
            _userId = userId;
            _isAdmin = isAdmin;
            this.Text = $"Teacher Portal - {fullname}" + (isAdmin ? " (Admin)" : "");
            LoadStudents();
            LoadGrades();
        }

        private void LoadStudents() // db load students 
        {
            string sql = "SELECT s.StudentId, u.FullName, s.StudentNumber FROM Students s JOIN Users u ON s.UserId = u.UserId";
            dgvStudents.DataSource = DBHelper.GetDataTable(sql);
        }

        private void LoadGrades() // db load grades
        {
            // include UploadedBy so we can check permissions; include Verified for status
            string sql = @"SELECT g.GradeId, u.FullName AS Student, g.Course, g.GradeValue, g.Verified, g.UploadedOn, g.UploadedBy
                           FROM Grades g
                           JOIN Students s ON g.StudentId = s.StudentId
                           JOIN Users u ON s.UserId = u.UserId";
            dgvGrades.DataSource = DBHelper.GetDataTable(sql);

            // hide internal columns if present
            if (dgvGrades.Columns["UploadedBy"] != null) dgvGrades.Columns["UploadedBy"].Visible = false;
            if (dgvGrades.Columns["Verified"] != null) dgvGrades.Columns["Verified"].Visible = false;
            if (dgvGrades.Columns["GradeId"] != null) dgvGrades.Columns["GradeId"].Visible = false;
        }

        private void btnUpload_Click(object sender, EventArgs e) // upload grade
        {
            if (dgvStudents.CurrentRow == null) { MessageBox.Show("Select a student"); return; }
            int studentId = Convert.ToInt32(dgvStudents.CurrentRow.Cells["StudentId"].Value);
            string course = txtCourse.Text.Trim();
            if (string.IsNullOrWhiteSpace(course)) { MessageBox.Show("Enter course."); return; }
            if (!decimal.TryParse(txtGrade.Text.Trim(), out decimal gradeVal))
            {
                MessageBox.Show("Invalid grade value");
                return;
            }
            try // insert grade
            {
                string sql = "INSERT INTO Grades (StudentId, Course, GradeValue, UploadedBy, Verified, UploadedOn) VALUES (@sid, @course, @grade, @ub, 0, @upOn)";
                DBHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@sid", studentId),
                    new SqlParameter("@course", course),
                    new SqlParameter("@grade", gradeVal),
                    new SqlParameter("@ub", _userId),
                    new SqlParameter("@upOn", DateTime.Now));
                MessageBox.Show("Grade uploaded (pending verification).");
                ClearEntryFields();
                LoadGrades();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Upload error: " + ex.Message);
            }
        }

        private void btnVerify_Click(object sender, EventArgs e)
        {
            if (!_isAdmin)
            {
                MessageBox.Show("Only admins can verify here. Teachers: ask admin to verify, or implement a verification workflow.");
                return;
            }
            if (dgvGrades.CurrentRow == null) return;
            int gradeId = Convert.ToInt32(dgvGrades.CurrentRow.Cells["GradeId"].Value);
            try
            {
                DBHelper.ExecuteNonQuery("UPDATE Grades SET Verified=1 WHERE GradeId=@gid", new SqlParameter("@gid", gradeId));
                MessageBox.Show("Grade verified.");
                LoadGrades();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Verify error: " + ex.Message);
            }
        }

        private void dgvGrades_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvGrades.CurrentRow == null)
            {
                ClearEntryFields();
                return;
            }

            var row = dgvGrades.CurrentRow;
            txtCourse.Text = Convert.ToString(row.Cells["Course"].Value ?? string.Empty);
            txtGrade.Text = Convert.ToString(row.Cells["GradeValue"].Value ?? string.Empty);
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvGrades.CurrentRow == null) { MessageBox.Show("Select a grade to update."); return; }
            var row = dgvGrades.CurrentRow;
            int gradeId = Convert.ToInt32(row.Cells["GradeId"].Value);
            int uploadedBy = row.Cells["UploadedBy"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["UploadedBy"].Value) : -1;
            bool verified = row.Cells["Verified"].Value != DBNull.Value && Convert.ToBoolean(row.Cells["Verified"].Value);

            // permission: admin can update any; teacher can update only their own unverified uploads
            if (!_isAdmin)
            {
                if (uploadedBy != _userId)
                {
                    MessageBox.Show("You can only update grades you uploaded.");
                    return;
                }
                if (verified)
                {
                    MessageBox.Show("Cannot update a verified grade.");
                    return;
                }
            }

            string course = txtCourse.Text.Trim();
            if (string.IsNullOrWhiteSpace(course)) { MessageBox.Show("Enter course."); return; }
            if (!decimal.TryParse(txtGrade.Text.Trim(), out decimal gradeVal))
            {
                MessageBox.Show("Invalid grade value");
                return;
            }

            try
            {
                string sql = "UPDATE Grades SET Course=@course, GradeValue=@grade WHERE GradeId=@gid";
                DBHelper.ExecuteNonQuery(sql,
                    new SqlParameter("@course", course),
                    new SqlParameter("@grade", gradeVal),
                    new SqlParameter("@gid", gradeId));
                MessageBox.Show("Grade updated.");
                LoadGrades();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Update error: " + ex.Message);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvGrades.CurrentRow == null) { MessageBox.Show("Select a grade to delete."); return; }
            var row = dgvGrades.CurrentRow;
            int gradeId = Convert.ToInt32(row.Cells["GradeId"].Value);
            int uploadedBy = row.Cells["UploadedBy"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["UploadedBy"].Value) : -1;
            bool verified = row.Cells["Verified"].Value != DBNull.Value && Convert.ToBoolean(row.Cells["Verified"].Value);

            // permission: admin can delete any; teacher can delete only their own unverified uploads
            if (!_isAdmin)
            {
                if (uploadedBy != _userId)
                {
                    MessageBox.Show("You can only delete grades you uploaded.");
                    return;
                }
                if (verified)
                {
                    MessageBox.Show("Cannot delete a verified grade.");
                    return;
                }
            }

            var confirm = MessageBox.Show("Delete selected grade?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                DBHelper.ExecuteNonQuery("DELETE FROM Grades WHERE GradeId=@gid", new SqlParameter("@gid", gradeId));
                MessageBox.Show("Grade deleted.");
                ClearEntryFields();
                LoadGrades();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete error: " + ex.Message);
            }
        }

        private void ClearEntryFields()
        {
            txtCourse.Text = string.Empty;
            txtGrade.Text = string.Empty;
        }
    }
}
