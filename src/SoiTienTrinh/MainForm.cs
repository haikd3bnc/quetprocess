using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SoiTienTrinh
{
    /// <summary>Một dòng trong danh sách: một tiến trình, hoặc nhiều tiến trình cùng tên khi bật "Gộp".</summary>
    internal sealed class Entry
    {
        public List<ProcInfo> Items = new List<ProcInfo>();
        public ProcInfo First => Items[0];
        public long Memory => Items.Sum(i => i.Memory);
        public Category Category => Items.Min(i => i.Category); // nếu lẫn lộn, lấy mức "đáng chú ý" hơn
        public bool AnyCritical => Items.Any(i => i.Category == Category.Critical);
    }

    internal sealed class MainForm : Form
    {
        readonly ListView list = new ListView();
        readonly TextBox search = new TextBox();
        readonly CheckBox chkGroup = new CheckBox();
        readonly CheckBox chkHideWindows = new CheckBox();
        readonly Button btnRefresh = new Button();
        readonly Button btnKill = new Button();
        readonly Button btnOpen = new Button();
        readonly Button btnGoogle = new Button();
        readonly TextBox details = new TextBox();
        readonly Label status = new Label();
        readonly Label adminWarn = new Label();

        List<ProcInfo> procs = new List<ProcInfo>();
        int sortColumn = -1;
        bool sortDesc = true;
        bool scanning;

        static readonly Color CSuspicious = Color.FromArgb(255, 228, 225);
        static readonly Color CThird = Color.White;
        static readonly Color CMicrosoft = Color.FromArgb(232, 241, 255);
        static readonly Color CWindows = Color.FromArgb(242, 242, 242);
        static readonly Color CCritical = Color.FromArgb(230, 230, 230);

        public MainForm()
        {
            Text = "Soi Tiến Trình – xem tiến trình nào của hệ thống, cái nào tắt được";
            Font = new Font("Segoe UI", 9.5f);
            Size = new Size(1150, 760);
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ---- Thanh trên cùng ----
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 8, 8, 4), WrapContents = true };
            top.Controls.Add(new Label { Text = "Tìm:", AutoSize = true, Margin = new Padding(0, 7, 4, 0) });
            search.Width = 220;
            search.TextChanged += (s, e) => Populate();
            top.Controls.Add(search);

            chkGroup.Text = "Gộp tiến trình trùng tên";
            chkGroup.Checked = true;
            chkGroup.AutoSize = true;
            chkGroup.Margin = new Padding(16, 6, 0, 0);
            chkGroup.CheckedChanged += (s, e) => Populate();
            top.Controls.Add(chkGroup);

            chkHideWindows.Text = "Ẩn tiến trình của Windows";
            chkHideWindows.AutoSize = true;
            chkHideWindows.Margin = new Padding(16, 6, 0, 0);
            chkHideWindows.CheckedChanged += (s, e) => Populate();
            top.Controls.Add(chkHideWindows);

            btnRefresh.Text = "⟳ Quét lại (F5)";
            btnRefresh.AutoSize = true;
            btnRefresh.Margin = new Padding(16, 2, 0, 0);
            btnRefresh.Click += async (s, e) => await ScanAsync();
            top.Controls.Add(btnRefresh);

            adminWarn.Dock = DockStyle.Top;
            adminWarn.AutoSize = false;
            adminWarn.Height = 26;
            adminWarn.TextAlign = ContentAlignment.MiddleLeft;
            adminWarn.Padding = new Padding(8, 0, 0, 0);
            adminWarn.BackColor = Color.FromArgb(255, 243, 205);
            adminWarn.Text = "Đang chạy KHÔNG có quyền Admin: một số tiến trình sẽ không đọc được chi tiết và không tắt được. Bấm vào đây để chạy lại bằng quyền Admin.";
            adminWarn.Cursor = Cursors.Hand;
            adminWarn.Click += (s, e) => RestartAsAdmin();
            adminWarn.Visible = !Native.IsAdmin();

            // ---- Danh sách ----
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.MultiSelect = true;
            list.ShowGroups = true;
            list.GridLines = false;
            list.Columns.Add("Tên tiến trình", 210);
            list.Columns.Add("Số lượng", 70, HorizontalAlignment.Right);
            list.Columns.Add("RAM", 90, HorizontalAlignment.Right);
            list.Columns.Add("Loại", 100);
            list.Columns.Add("Nhà phát hành", 180);
            list.Columns.Add("Mô tả", 260);
            list.Columns.Add("Đường dẫn", 400);
            list.ColumnClick += OnColumnClick;
            list.SelectedIndexChanged += (s, e) => ShowDetails();
            list.DoubleClick += (s, e) => OpenLocation();
            list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) KillSelected(); };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Tắt tiến trình", null, (s, e) => KillSelected());
            menu.Items.Add("Mở vị trí file", null, (s, e) => OpenLocation());
            menu.Items.Add("Tìm trên Google", null, (s, e) => SearchGoogle());
            menu.Items.Add("Sao chép tên", null, (s, e) => { var en = Selected().FirstOrDefault(); if (en != null) Clipboard.SetText(en.First.Name + ".exe"); });
            list.ContextMenuStrip = menu;

            // ---- Khung chi tiết ----
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 190, Padding = new Padding(8, 4, 8, 4) };
            details.Multiline = true;
            details.ReadOnly = true;
            details.ScrollBars = ScrollBars.Vertical;
            details.Dock = DockStyle.Fill;
            details.BackColor = Color.White;
            details.Text = "Chọn một tiến trình để xem giải thích.";

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 190, FlowDirection = FlowDirection.TopDown, Padding = new Padding(8, 0, 0, 0) };
            foreach (var b in new[] { btnKill, btnOpen, btnGoogle }) { b.Width = 175; b.Height = 34; buttons.Controls.Add(b); }
            btnKill.Text = "✕ Tắt tiến trình (Del)";
            btnKill.BackColor = Color.FromArgb(220, 53, 69);
            btnKill.ForeColor = Color.White;
            btnKill.FlatStyle = FlatStyle.Flat;
            btnKill.Click += (s, e) => KillSelected();
            btnOpen.Text = "📂 Mở vị trí file";
            btnOpen.Click += (s, e) => OpenLocation();
            btnGoogle.Text = "🔎 Tìm trên Google";
            btnGoogle.Click += (s, e) => SearchGoogle();
            bottom.Controls.Add(details);
            bottom.Controls.Add(buttons);

            status.Dock = DockStyle.Bottom;
            status.Height = 24;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(8, 0, 0, 0);

            Controls.Add(list);
            Controls.Add(new Splitter { Dock = DockStyle.Bottom, Height = 4 });
            Controls.Add(bottom);
            Controls.Add(status);
            Controls.Add(adminWarn);
            Controls.Add(top);

            KeyPreview = true;
            KeyDown += async (s, e) => { if (e.KeyCode == Keys.F5) await ScanAsync(); };
            Shown += async (s, e) => await ScanAsync();
            UpdateButtons();
        }

        // ================= Quét =================
        async Task ScanAsync()
        {
            if (scanning) return;
            scanning = true;
            btnRefresh.Enabled = false;
            status.Text = "Đang quét tiến trình…";
            UseWaitCursor = true;
            try
            {
                procs = await Task.Run(() => Scanner.Scan());
                Populate();
            }
            catch (Exception ex)
            {
                status.Text = "Lỗi khi quét: " + ex.Message;
            }
            finally
            {
                UseWaitCursor = false;
                btnRefresh.Enabled = true;
                scanning = false;
            }
        }

        void Populate()
        {
            string q = search.Text.Trim();
            IEnumerable<ProcInfo> src = procs;
            if (chkHideWindows.Checked) src = src.Where(p => p.Category != Category.Windows && p.Category != Category.Critical);
            if (q.Length > 0)
                src = src.Where(p => Contains(p.Name, q) || Contains(p.Company, q) || Contains(p.Signer, q)
                                  || Contains(p.FileDescription, q) || Contains(p.Path, q) || p.Pid.ToString() == q);

            var entries = new List<Entry>();
            if (chkGroup.Checked)
            {
                foreach (var g in src.GroupBy(p => (p.Name + "|" + (p.Path ?? "")).ToLowerInvariant()))
                {
                    var e = new Entry();
                    e.Items.AddRange(g);
                    entries.Add(e);
                }
            }
            else
            {
                foreach (var p in src) { var e = new Entry(); e.Items.Add(p); entries.Add(e); }
            }

            list.BeginUpdate();
            list.Items.Clear();
            list.Groups.Clear();
            var groups = new Dictionary<Category, ListViewGroup>();
            foreach (Category c in Enum.GetValues(typeof(Category)))
            {
                int n = entries.Count(e => e.Category == c);
                var g = new ListViewGroup(Scanner.CategoryName(c) + $"  ({n})", HorizontalAlignment.Left);
                groups[c] = g;
                list.Groups.Add(g);
            }

            foreach (var e in entries)
            {
                var p = e.First;
                string name = p.Name + (p.Name.Contains(" ") ? "" : ".exe");
                if (!chkGroup.Checked || e.Items.Count == 1) name += $"  [{p.Pid}]";
                var it = new ListViewItem(name) { Tag = e, Group = groups[e.Category] };
                it.SubItems.Add(e.Items.Count.ToString());
                it.SubItems.Add(FormatMem(e.Memory));
                it.SubItems.Add(Scanner.CategoryShort(e.Category));
                it.SubItems.Add(p.Signer ?? p.Company ?? "");
                it.SubItems.Add(KnownProcesses.Describe(p.Name) ?? p.FileDescription ?? (p.HasWindow ? p.WindowTitle : "") ?? "");
                it.SubItems.Add(p.Path ?? "(không đọc được)");
                it.BackColor = ColorOf(e.Category);
                if (e.Category == Category.Critical) it.ForeColor = Color.DimGray;
                if (e.Category == Category.Suspicious) it.ForeColor = Color.FromArgb(150, 0, 0);
                list.Items.Add(it);
            }
            list.ListViewItemSorter = new EntryComparer(sortColumn, sortDesc);
            list.Sort();
            list.EndUpdate();

            long total = procs.Sum(p => p.Memory);
            var counts = procs.GroupBy(p => p.Category).ToDictionary(g => g.Key, g => g.Count());
            Func<Category, int> C = c => counts.ContainsKey(c) ? counts[c] : 0;
            status.Text = $"Tổng {procs.Count} tiến trình, {FormatMem(total)} RAM   |   Nên kiểm tra: {C(Category.Suspicious)}   " +
                          $"Bên thứ ba: {C(Category.ThirdParty)}   Microsoft: {C(Category.Microsoft)}   " +
                          $"Windows: {C(Category.Windows)}   Lõi Windows: {C(Category.Critical)}";
            ShowDetails();
        }

        static bool Contains(string s, string q) => s != null && s.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;

        static Color ColorOf(Category c)
        {
            switch (c)
            {
                case Category.Suspicious: return CSuspicious;
                case Category.ThirdParty: return CThird;
                case Category.Microsoft: return CMicrosoft;
                case Category.Windows: return CWindows;
                default: return CCritical;
            }
        }

        static string FormatMem(long bytes)
        {
            double mb = bytes / 1024.0 / 1024.0;
            return mb >= 1024 ? (mb / 1024).ToString("0.00") + " GB" : mb.ToString("0.0") + " MB";
        }

        void OnColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (sortColumn == e.Column) sortDesc = !sortDesc;
            else { sortColumn = e.Column; sortDesc = e.Column == 1 || e.Column == 2; }
            list.ListViewItemSorter = new EntryComparer(sortColumn, sortDesc);
            list.Sort();
        }

        sealed class EntryComparer : IComparer
        {
            readonly int col; readonly bool desc;
            public EntryComparer(int col, bool desc) { this.col = col; this.desc = desc; }
            public int Compare(object x, object y)
            {
                var a = (Entry)((ListViewItem)x).Tag;
                var b = (Entry)((ListViewItem)y).Tag;
                if (col < 0) return b.Memory.CompareTo(a.Memory); // mặc định: RAM giảm dần
                int r;
                switch (col)
                {
                    case 1: r = a.Items.Count.CompareTo(b.Items.Count); break;
                    case 2: r = a.Memory.CompareTo(b.Memory); break;
                    case 3: r = a.Category.CompareTo(b.Category); break;
                    default:
                        r = string.Compare(((ListViewItem)x).SubItems[col].Text, ((ListViewItem)y).SubItems[col].Text, StringComparison.CurrentCultureIgnoreCase);
                        break;
                }
                return desc ? -r : r;
            }
        }

        // ================= Chi tiết =================
        List<Entry> Selected() => list.SelectedItems.Cast<ListViewItem>().Select(i => (Entry)i.Tag).ToList();

        void ShowDetails()
        {
            UpdateButtons();
            var sel = Selected();
            if (sel.Count == 0) { details.Text = "Chọn một tiến trình để xem giải thích. Nhấp đúp để mở thư mục chứa file."; return; }
            if (sel.Count > 1)
            {
                details.Text = $"Đã chọn {sel.Count} mục ({sel.Sum(e => e.Items.Count)} tiến trình, {FormatMem(sel.Sum(e => e.Memory))} RAM).";
                return;
            }

            var e0 = sel[0];
            var p = e0.First;
            var sb = new StringBuilder();
            sb.AppendLine($"{p.Name}.exe   —   {Scanner.CategoryName(e0.Category)}");
            sb.AppendLine();
            string known = KnownProcesses.Describe(p.Name);
            if (known != null) sb.AppendLine("Là gì:  " + known);
            sb.AppendLine("Đánh giá:  " + p.Reason);
            sb.AppendLine();
            if (p.FileDescription != null) sb.AppendLine("Mô tả trong file:  " + p.FileDescription);
            sb.AppendLine("Nhà phát hành:  " + (p.Company ?? "(không ghi)"));
            sb.AppendLine("Chữ ký số:  " + (p.Signer ?? (p.Path != null && p.Path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase)
                                                        ? "(ký qua catalog của Windows)" : "(không có)")));
            sb.AppendLine("Đường dẫn:  " + (p.Path ?? "(Windows không cho đọc)"));
            sb.AppendLine("Tài khoản chạy:  " + (p.Owner ?? "(không đọc được)") + (p.SessionId == 0 ? "   — chạy nền dưới dạng dịch vụ" : ""));
            if (p.ParentName != null) sb.AppendLine($"Được mở bởi:  {p.ParentName}.exe [{p.ParentPid}]");
            if (p.HasWindow && !string.IsNullOrEmpty(p.WindowTitle)) sb.AppendLine("Cửa sổ:  " + p.WindowTitle);
            sb.AppendLine($"PID:  {string.Join(", ", e0.Items.Select(i => i.Pid))}   RAM:  {FormatMem(e0.Memory)}");
            details.Text = sb.ToString().Replace("\n", "\r\n").Replace("\r\r", "\r");
        }

        void UpdateButtons()
        {
            var sel = Selected();
            btnKill.Enabled = sel.Count > 0 && sel.All(e => !e.AnyCritical);
            btnKill.BackColor = btnKill.Enabled ? Color.FromArgb(220, 53, 69) : Color.Silver;
            btnOpen.Enabled = sel.Count == 1 && sel[0].First.Path != null;
            btnGoogle.Enabled = sel.Count == 1;
        }

        // ================= Hành động =================
        void KillSelected()
        {
            var sel = Selected();
            if (sel.Count == 0) return;
            if (sel.Any(e => e.AnyCritical))
            {
                MessageBox.Show(this, "Trong lựa chọn có tiến trình lõi của Windows. Tắt chúng sẽ làm treo máy hoặc màn hình xanh nên phần mềm không cho phép.",
                    "Không thể tắt", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            int n = sel.Sum(e => e.Items.Count);
            var names = string.Join("\n", sel.Select(e => $"  • {e.First.Name}.exe" + (e.Items.Count > 1 ? $" (×{e.Items.Count})" : "")));
            string msg = $"Tắt {n} tiến trình sau?\n\n{names}\n\nDữ liệu chưa lưu trong các chương trình này sẽ bị mất.";
            var icon = MessageBoxIcon.Question;
            if (sel.Any(e => e.Category == Category.Windows))
            {
                msg += "\n\n⚠ Có tiến trình thuộc Windows. Tắt có thể làm mất taskbar, âm thanh, mạng, bộ gõ… cho đến khi khởi động lại máy. Chỉ tắt nếu bạn biết rõ nó là gì.";
                icon = MessageBoxIcon.Warning;
            }
            if (MessageBox.Show(this, msg, "Xác nhận tắt tiến trình", MessageBoxButtons.YesNo, icon, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            int self = Process.GetCurrentProcess().Id;
            var errors = new List<string>();
            int ok = 0;
            foreach (var p in sel.SelectMany(e => e.Items))
            {
                if (p.Pid == self) continue;
                try
                {
                    using (var proc = Process.GetProcessById(p.Pid))
                    {
                        proc.Kill();
                        proc.WaitForExit(2000);
                    }
                    ok++;
                }
                catch (ArgumentException) { ok++; } // đã tự thoát
                catch (Exception ex) { errors.Add($"{p.Name}.exe [{p.Pid}]: {ex.Message}"); }
            }

            if (errors.Count > 0)
                MessageBox.Show(this, $"Đã tắt {ok}/{n}.\n\nKhông tắt được:\n" + string.Join("\n", errors.Take(15)) +
                    (Native.IsAdmin() ? "\n\n(Windows hoặc phần mềm diệt virus đang bảo vệ tiến trình này.)" : "\n\nHãy chạy phần mềm bằng quyền Admin rồi thử lại."),
                    "Kết quả", MessageBoxButtons.OK, MessageBoxIcon.Information);

            _ = ScanAsync();
        }

        void OpenLocation()
        {
            var sel = Selected();
            if (sel.Count != 1 || sel[0].First.Path == null) return;
            try { Process.Start("explorer.exe", "/select,\"" + sel[0].First.Path + "\""); } catch { }
        }

        void SearchGoogle()
        {
            var sel = Selected();
            if (sel.Count != 1) return;
            var q = Uri.EscapeDataString(sel[0].First.Name + ".exe là gì");
            try { Process.Start(new ProcessStartInfo("https://www.google.com/search?q=" + q) { UseShellExecute = true }); } catch { }
        }

        void RestartAsAdmin()
        {
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch { /* người dùng bấm "No" ở UAC */ }
        }
    }
}
