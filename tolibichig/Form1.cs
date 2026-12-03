using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace tolibichig
{
    public partial class Form1 : Form
    {
        private string connectionString = "";
        private string savedConnectionString = "";

        // засах болон устгах үгийн сонгогдсон id
        private int selectedId = -1;

        // бүх үгийг нэг удаа татаж хадгална, хайлтыг C# талд хийнэ
        private DataTable allWords = new DataTable();

        // Designer дээр байхгүй тул кодоор үүсгэх хэлний сонголт
        private ComboBox cmbLang = new ComboBox();

        // "Тухай" товч (кодоор үүсгэнэ)
        private Button btnAbout = new Button();

        public Form1()
        {
            InitializeComponent();

            connectionString = $"Data Source={GetDatabasePath("toli.db")};Version=3;";
            savedConnectionString = $"Data Source={GetDatabasePath("saved.db")};Version=3;";

            EnsureSavedTable();

            // "Хэл:" label (label5)-ийн хажууд ComboBox тавина
            cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLang.Location = new System.Drawing.Point(497, 12);
            cmbLang.Size = new System.Drawing.Size(100, 23);
            cmbLang.Items.AddRange(new object[] { "Бүгд", "Англи", "Монгол", "Орос" });
            cmbLang.SelectedIndex = 0;
            cmbLang.SelectedIndexChanged += cmbLang_SelectedIndexChanged;
            Controls.Add(cmbLang);

            // "Тухай" товч: "Санах" товчны баруун талд
            btnAbout.Text = "Тухай";
            btnAbout.Location = new System.Drawing.Point(544, 400);
            btnAbout.Size = new System.Drawing.Size(99, 33);
            btnAbout.UseVisualStyleBackColor = true;
            btnAbout.Click += btnAbout_Click;
            Controls.Add(btnAbout);

            dataGridView1.ReadOnly = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.CellClick += dataGridView1_CellClick;

            dataGridView2.ReadOnly = true;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView2.AllowUserToAddRows = false;

            LoadData();
            LoadSavedData();
        }

        private void Form1_Load(object sender, EventArgs e) { }

        private string GetDatabasePath(string fileName)
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            string dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Toli");
            Directory.CreateDirectory(dataDir);

            string targetPath = Path.Combine(dataDir, fileName);
            string sourcePath = Path.Combine(appDir, fileName);

            if (!File.Exists(targetPath) && File.Exists(sourcePath))
            {
                File.Copy(sourcePath, targetPath);
            }

            return targetPath;
        }

        // saved.db дотор хүснэгт байхгүй бол үүсгэнэ
        private void EnsureSavedTable()
        {
            try
            {
                using (var conn = new SQLiteConnection(savedConnectionString))
                {
                    conn.Open();
                    string q = @"CREATE TABLE IF NOT EXISTS saved_words (
                                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                                    eng TEXT, mon TEXT, rus TEXT);";
                    using (var cmd = new SQLiteCommand(q, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("saved.db бэлтгэхэд алдаа гарлаа: " + ex.Message);
            }
        }

        // words хүснэгтийг татаж, одоогийн шүүлтүүрийг хэвээр хэрэглэнэ
        private void LoadData()
        {
            try
            {
                using (var conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    var da = new SQLiteDataAdapter("SELECT * FROM words;", conn);
                    var dt = new DataTable();
                    da.Fill(dt);
                    dt.CaseSensitive = false; // кирилл үсгийг ялгахгүй хайна
                    allWords = dt;
                }
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Өгөгдөл татахад алдаа гарлаа: " + ex.Message);
            }
        }

        private void LoadSavedData()
        {
            try
            {
                using (var conn = new SQLiteConnection(savedConnectionString))
                {
                    conn.Open();
                    var da = new SQLiteDataAdapter("SELECT * FROM saved_words;", conn);
                    var dt = new DataTable();
                    da.Fill(dt);
                    dataGridView2.DataSource = dt;
                    UpdateStatus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Хадгалсан өгөгдөл татахад алдаа гарлаа: " + ex.Message);
            }
        }

        // DataView LIKE-д тусгай тэмдэгтүүдийг зайлуулах
        private static string EscapeLike(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (c == '*' || c == '%' || c == '[' || c == ']')
                    sb.Append('[').Append(c).Append(']');
                else if (c == '\'')
                    sb.Append("''");
                else
                    sb.Append(c);
            }
            return sb.ToString();
        }

        private void ApplyFilter()
        {
            string keyword = txtSearch.Text.Trim();
            string filter = "";

            if (keyword.Length > 0)
            {
                string k = EscapeLike(keyword);
                string eng = $"Convert(eng, 'System.String') LIKE '%{k}%'";
                string mon = $"Convert(mon, 'System.String') LIKE '%{k}%'";
                string rus = $"Convert(rus, 'System.String') LIKE '%{k}%'";

                switch (cmbLang.SelectedIndex)
                {
                    case 1: filter = eng; break;   // Англи
                    case 2: filter = mon; break;   // Монгол
                    case 3: filter = rus; break;   // Орос
                    default: filter = $"{eng} OR {mon} OR {rus}"; break;
                }
            }

            try
            {
                DataView view = allWords.DefaultView;
                view.RowFilter = filter;
                dataGridView1.DataSource = view;
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Хайхад алдаа гарлаа: " + ex.Message);
            }
        }

        // ---------- Designer-т холбогдсон event-үүд ----------

        private void txtSearch_TextChanged_1(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void cmbLang_SelectedIndexChanged(object? sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void txtEng_TextChanged(object sender, EventArgs e) { }
        private void txtMon_TextChanged(object sender, EventArgs e) { }
        private void txtRus_TextChanged(object sender, EventArgs e) { }
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }

        // мөр сонгоход id авч, текстбокснуудыг бөглөнө
        private void dataGridView1_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];

            if (row.Cells["id"].Value == null || row.Cells["id"].Value == DBNull.Value)
                return;

            selectedId = Convert.ToInt32(row.Cells["id"].Value);
            txtEng.Text = Convert.ToString(row.Cells["eng"].Value);
            txtMon.Text = Convert.ToString(row.Cells["mon"].Value);
            txtRus.Text = Convert.ToString(row.Cells["rus"].Value);
        }

        // Нэмэх
        private void btnAdd_Click_1(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtEng.Text) || string.IsNullOrWhiteSpace(txtMon.Text))
            {
                MessageBox.Show("Англи болон Монгол үгээ оруулна уу!");
                return;
            }

            try
            {
                using (var conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO words (eng, mon, rus) VALUES (@eng, @mon, @rus);";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@eng", txtEng.Text.Trim());
                        cmd.Parameters.AddWithValue("@mon", txtMon.Text.Trim());
                        cmd.Parameters.AddWithValue("@rus", txtRus.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Үг амжилттай нэмэгдлээ!");
                btnClear_Click_1(sender, e);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Нэмэхэд алдаа гарлаа: " + ex.Message);
            }
        }

        // Засах
        private void btnUpdate_Click_1(object sender, EventArgs e)
        {
            if (selectedId == -1)
            {
                MessageBox.Show("Эхлээд засах үгээ хүснэгтээс сонгоно уу!");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtEng.Text) || string.IsNullOrWhiteSpace(txtMon.Text))
            {
                MessageBox.Show("Англи болон Монгол үгээ оруулна уу!");
                return;
            }

            try
            {
                using (var conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE words SET eng = @eng, mon = @mon, rus = @rus WHERE id = @id;";
                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@eng", txtEng.Text.Trim());
                        cmd.Parameters.AddWithValue("@mon", txtMon.Text.Trim());
                        cmd.Parameters.AddWithValue("@rus", txtRus.Text.Trim());
                        cmd.Parameters.AddWithValue("@id", selectedId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Амжилттай засагдлаа!");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Засахад алдаа гарлаа: " + ex.Message);
            }
        }

        // Устгах
        private void btnDelete_Click_1(object sender, EventArgs e)
        {
            if (selectedId == -1)
            {
                MessageBox.Show("Эхлээд устгах үгээ хүснэгтээс сонгоно уу!");
                return;
            }

            DialogResult dr = MessageBox.Show("Энэ үгийг устгах уу?", "Баталгаажуулалт", MessageBoxButtons.YesNo);
            if (dr != DialogResult.Yes) return;

            try
            {
                using (var conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("DELETE FROM words WHERE id = @id;", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", selectedId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Амжилттай устгагдлаа!");
                btnClear_Click_1(sender, e);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Устгахад алдаа гарлаа: " + ex.Message);
            }
        }

        // Цэвэрлэх
        private void btnClear_Click_1(object sender, EventArgs e)
        {
            txtEng.Clear();
            txtMon.Clear();
            txtRus.Clear();
            selectedId = -1;
            dataGridView1.ClearSelection();
        }

        // "санах" (хадгалах) товч
        private void button5_Click(object sender, EventArgs e)
        {
            if (selectedId == -1)
            {
                MessageBox.Show("Эхлээд хадгалах үгээ хүснэгтээс сонгоно уу!");
                return;
            }

            DataGridViewRow? selectedRow = null;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["id"].Value != null && row.Cells["id"].Value != DBNull.Value
                    && Convert.ToInt32(row.Cells["id"].Value) == selectedId)
                {
                    selectedRow = row;
                    break;
                }
            }

            if (selectedRow == null)
            {
                MessageBox.Show("Сонгогдсон мөр олдсонгүй!");
                return;
            }

            string engWord = Convert.ToString(selectedRow.Cells["eng"].Value) ?? "";
            string monWord = Convert.ToString(selectedRow.Cells["mon"].Value) ?? "";
            string rusWord = Convert.ToString(selectedRow.Cells["rus"].Value) ?? "";

            try
            {
                using (var conn = new SQLiteConnection(savedConnectionString))
                {
                    conn.Open();

                    // давхар хадгалахаас сэргийлнэ
                    string checkQuery = "SELECT COUNT(*) FROM saved_words WHERE eng = @eng AND mon = @mon AND rus = @rus;";
                    using (var checkCmd = new SQLiteCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@eng", engWord);
                        checkCmd.Parameters.AddWithValue("@mon", monWord);
                        checkCmd.Parameters.AddWithValue("@rus", rusWord);
                        if (Convert.ToInt64(checkCmd.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Энэ үг өмнө нь хадгалагдсан байна!");
                            return;
                        }
                    }

                    string insertQuery = "INSERT INTO saved_words (eng, mon, rus) VALUES (@eng, @mon, @rus);";
                    using (var cmd = new SQLiteCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@eng", engWord);
                        cmd.Parameters.AddWithValue("@mon", monWord);
                        cmd.Parameters.AddWithValue("@rus", rusWord);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Сонгосон үг амжилттай хадгалагдлаа!");
                LoadSavedData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Хадгалахад алдаа гарлаа: " + ex.Message);
            }
        }

        // доод талын төлөвийн мөр
        private void UpdateStatus()
        {
            int total = allWords.DefaultView.Count;
            int saved = (dataGridView2.DataSource as DataTable)?.Rows.Count ?? 0;
            toolStripStatusLabel1.Text = $"Нийт: {total} үг · Санасан: {saved}";
        }

        // "Тухай" товч: програмын мэдээлэл харуулна
        private void btnAbout_Click(object? sender, EventArgs e)
        {
            var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            string version = v != null ? v.ToString(3) : "1.0.0";

            MessageBox.Show(
                "Англи - Монгол - Орос толь бичиг\n\n" +
                $"Хувилбар: {version}\n" +
                "Оюутны код: M.SW23D060\n" +
                "Оюутны нэр: Э.Энхбат",
                "Програмын тухай",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}