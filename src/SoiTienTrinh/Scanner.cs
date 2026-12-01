using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography.X509Certificates;

namespace SoiTienTrinh
{
    /// <summary>Thứ tự = thứ tự hiển thị (đáng chú ý lên đầu).</summary>
    internal enum Category
    {
        Suspicious = 0, // Không rõ nguồn gốc – nên kiểm tra
        ThirdParty = 1, // Ứng dụng bên thứ ba – tắt được
        Microsoft = 2,  // Ứng dụng của Microsoft – tắt được
        Windows = 3,    // Thành phần Windows – nên để yên
        Critical = 4,   // Lõi Windows – không được tắt
    }

    internal sealed class ProcInfo
    {
        public int Pid;
        public string Name;          // không có ".exe"
        public string Path;
        public string Company;
        public string FileDescription;
        public string Signer;
        public string Owner;
        public int SessionId;
        public int ParentPid;
        public string ParentName;
        public long Memory;
        public bool HasWindow;
        public string WindowTitle;
        public bool? IsCriticalFlag;
        public Category Category;
        public string Reason;

        public bool CanKill => Category != Category.Critical;
    }

    internal static class Scanner
    {
        static readonly string WinDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";
        static readonly Dictionary<string, (string company, string desc, string signer)> FileCache =
            new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase);

        public static List<ProcInfo> Scan()
        {
            var parents = Native.GetParentMap();
            var all = Process.GetProcesses();
            var names = new Dictionary<int, string>();
            foreach (var p in all) { try { names[p.Id] = p.ProcessName; } catch { } }

            int self = Process.GetCurrentProcess().Id;
            var list = new List<ProcInfo>(all.Length);
            foreach (var p in all)
            {
                using (p)
                {
                    var info = new ProcInfo();
                    try
                    {
                        info.Pid = p.Id;
                        info.Name = p.ProcessName;
                        try { info.SessionId = p.SessionId; } catch { info.SessionId = -1; }
                        try { info.Memory = p.WorkingSet64; } catch { }
                        try
                        {
                            info.HasWindow = p.MainWindowHandle != IntPtr.Zero;
                            if (info.HasWindow) info.WindowTitle = p.MainWindowTitle;
                        }
                        catch { }
                    }
                    catch { continue; } // tiến trình vừa thoát

                    if (info.Pid == 0) info.Name = "System Idle Process";
                    info.Path = Native.GetImagePath(info.Pid, out info.IsCriticalFlag);
                    info.Owner = Native.GetOwner(info.Pid);
                    if (parents.TryGetValue(info.Pid, out int pp) && pp != 0)
                    {
                        info.ParentPid = pp;
                        names.TryGetValue(pp, out info.ParentName);
                    }

                    if (info.Path != null) ReadFileInfo(info);
                    Classify(info);
                    if (info.Pid == self) { info.Category = Category.ThirdParty; info.Reason = "Chính là phần mềm Soi Tiến Trình này."; }
                    list.Add(info);
                }
            }
            return list;
        }

        static void ReadFileInfo(ProcInfo p)
        {
            if (!FileCache.TryGetValue(p.Path, out var c))
            {
                string company = null, desc = null, signer = null;
                try
                {
                    var v = FileVersionInfo.GetVersionInfo(p.Path);
                    company = Clean(v.CompanyName);
                    desc = Clean(v.FileDescription);
                }
                catch { }
                try
                {
                    // Chữ ký số nhúng trong file (Authenticode). File hệ thống thường ký qua catalog nên có thể không có.
                    var cert = X509Certificate.CreateFromSignedFile(p.Path);
                    signer = NameFromSubject(cert.Subject);
                }
                catch { }
                c = (company, desc, signer);
                FileCache[p.Path] = c;
            }
            p.Company = c.company;
            p.FileDescription = c.desc;
            p.Signer = c.signer;
        }

        static string Clean(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        static string NameFromSubject(string subject)
        {
            if (string.IsNullOrEmpty(subject)) return null;
            string cn = null, o = null;
            foreach (var part in subject.Split(','))
            {
                var t = part.Trim();
                if (t.StartsWith("O=", StringComparison.OrdinalIgnoreCase)) o = t.Substring(2).Trim('"');
                else if (t.StartsWith("CN=", StringComparison.OrdinalIgnoreCase)) cn = t.Substring(3).Trim('"');
            }
            return o ?? cn ?? subject;
        }

        static bool IsMicrosoft(string s) => s != null && s.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0;

        static bool IsServiceAccount(string owner)
        {
            if (owner == null) return false;
            return owner.StartsWith("NT AUTHORITY\\", StringComparison.OrdinalIgnoreCase)
                || owner.StartsWith("Font Driver Host\\", StringComparison.OrdinalIgnoreCase)
                || owner.StartsWith("Window Manager\\", StringComparison.OrdinalIgnoreCase);
        }

        static void Classify(ProcInfo p)
        {
            string path = p.Path;
            bool underWindows = path != null && path.StartsWith(WinDir, StringComparison.OrdinalIgnoreCase);
            string lower = path?.ToLowerInvariant() ?? "";
            bool inTemp = lower.Contains("\\appdata\\local\\temp\\") || lower.Contains("\\windows\\temp\\");

            // 1) Phần mềm độc hay đặt tên giống tiến trình hệ thống
            if (path != null && !underWindows && KnownProcesses.MustLiveInWindows.Contains(p.Name))
            {
                Set(p, Category.Suspicious, $"Mang tên tiến trình hệ thống \"{p.Name}\" nhưng KHÔNG nằm trong thư mục Windows. Có thể là phần mềm độc giả danh – nên quét virus.");
                return;
            }

            // 2) Lõi hệ thống
            if (p.Pid == 0 || p.Pid == 4 || p.IsCriticalFlag == true || KnownProcesses.Critical.Contains(p.Name))
            {
                Set(p, Category.Critical, p.IsCriticalFlag == true
                    ? "Windows đánh dấu đây là tiến trình tối quan trọng: tắt sẽ gây màn hình xanh/khởi động lại."
                    : "Lõi của Windows. Tắt có thể làm treo máy, mất mạng/âm thanh hoặc văng ra màn hình đăng nhập.");
                return;
            }

            if (path != null)
            {
                if (inTemp)
                {
                    Set(p, Category.Suspicious, "Đang chạy từ thư mục tạm (Temp). Bộ cài đặt hay làm vậy, nhưng phần mềm độc cũng thế – nếu không vừa cài gì thì nên kiểm tra.");
                    return;
                }
                if (underWindows)
                {
                    Set(p, Category.Windows, "File nằm trong thư mục Windows – là thành phần của hệ điều hành. Tắt được nhưng không nên, Windows thường tự mở lại.");
                    return;
                }
                if (IsMicrosoft(p.Signer) || IsMicrosoft(p.Company))
                {
                    Set(p, Category.Microsoft, "Ứng dụng của Microsoft cài thêm (Edge, Office, OneDrive, Teams…). Tắt được, lần sau mở lại vẫn bình thường.");
                    return;
                }
                if (p.Signer == null && p.Company == null)
                {
                    Set(p, Category.Suspicious, "Không có chữ ký số và không ghi nhà phát hành. Có thể là phần mềm nhỏ/tự viết, cũng có thể là phần mềm lạ – nếu không nhận ra thì nên kiểm tra.");
                    return;
                }
                Set(p, Category.ThirdParty, p.Signer != null
                    ? $"Ứng dụng của {p.Signer} (có chữ ký số). Tắt được, chỉ ảnh hưởng tới phần mềm đó."
                    : $"Ứng dụng của {p.Company}. Tắt được, chỉ ảnh hưởng tới phần mềm đó.");
                return;
            }

            // 3) Không đọc được đường dẫn (tiến trình được bảo vệ hoặc thiếu quyền)
            if (p.SessionId == 0 || IsServiceAccount(p.Owner) || KnownProcesses.Describe(p.Name) != null)
            {
                Set(p, Category.Windows, "Dịch vụ nền chạy bằng tài khoản hệ thống, Windows bảo vệ không cho đọc chi tiết. Nên để yên.");
                return;
            }
            Set(p, Category.Suspicious, "Không đọc được thông tin file. Nếu không nhận ra tên này thì nên tìm hiểu thêm.");
        }

        static void Set(ProcInfo p, Category c, string reason) { p.Category = c; p.Reason = reason; }

        public static string CategoryName(Category c)
        {
            switch (c)
            {
                case Category.Suspicious: return "⚠ Không rõ nguồn gốc – nên kiểm tra";
                case Category.ThirdParty: return "Ứng dụng bên thứ ba – tắt được";
                case Category.Microsoft: return "Ứng dụng Microsoft – tắt được";
                case Category.Windows: return "Thành phần Windows – nên để yên";
                default: return "Lõi Windows – KHÔNG được tắt";
            }
        }

        public static string CategoryShort(Category c)
        {
            switch (c)
            {
                case Category.Suspicious: return "Nên kiểm tra";
                case Category.ThirdParty: return "Bên thứ ba";
                case Category.Microsoft: return "Microsoft";
                case Category.Windows: return "Windows";
                default: return "Lõi Windows";
            }
        }
    }
}
