using System;
using System.Collections.Generic;

namespace SoiTienTrinh
{
    /// <summary>Danh sách tiến trình quen thuộc kèm giải thích tiếng Việt.</summary>
    internal static class KnownProcesses
    {
        static readonly StringComparer Ci = StringComparer.OrdinalIgnoreCase;

        /// <summary>Lõi Windows: tắt sẽ gây treo, màn hình xanh hoặc đăng xuất. Phần mềm KHÔNG cho tắt.</summary>
        public static readonly HashSet<string> Critical = new HashSet<string>(Ci)
        {
            "System", "Idle", "System Idle Process", "Registry", "Memory Compression", "Secure System",
            "smss", "csrss", "wininit", "winlogon", "services", "lsass", "LsaIso", "svchost",
            "fontdrvhost", "dwm", "MsMpEng", "SgrmBroker", "vmmem", "MemCompression",
        };

        /// <summary>Tên mà phần mềm độc hay "mượn" — nếu chạy ngoài thư mục Windows là đáng ngờ.</summary>
        public static readonly HashSet<string> MustLiveInWindows = new HashSet<string>(Ci)
        {
            "svchost", "csrss", "lsass", "smss", "wininit", "winlogon", "services", "dwm",
            "conhost", "rundll32", "taskhostw", "dllhost", "explorer", "spoolsv", "ctfmon",
            "RuntimeBroker", "sihost", "WmiPrvSE", "audiodg", "fontdrvhost", "lsm",
        };

        public static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>(Ci)
        {
            // --- Lõi hệ thống ---
            ["System"] = "Nhân (kernel) của Windows. Không thể và không được tắt.",
            ["Idle"] = "Thời gian CPU đang rảnh, không phải chương trình thật.",
            ["System Idle Process"] = "Thời gian CPU đang rảnh, không phải chương trình thật.",
            ["Registry"] = "Lưu dữ liệu Registry của Windows trong bộ nhớ.",
            ["Memory Compression"] = "Windows nén RAM để chạy được nhiều thứ hơn. Bình thường.",
            ["Secure System"] = "Thành phần bảo mật ảo hoá của Windows.",
            ["smss"] = "Session Manager – khởi động phiên làm việc của Windows.",
            ["csrss"] = "Client/Server Runtime – lõi Windows, tắt là màn hình xanh.",
            ["wininit"] = "Khởi động các dịch vụ nền khi bật máy. Lõi Windows.",
            ["winlogon"] = "Quản lý đăng nhập/đăng xuất, màn hình khoá.",
            ["services"] = "Trình quản lý tất cả dịch vụ (Services) của Windows.",
            ["lsass"] = "Xác thực đăng nhập, mật khẩu, bảo mật. Lõi Windows.",
            ["LsaIso"] = "Bảo vệ thông tin đăng nhập (Credential Guard).",
            ["svchost"] = "Vỏ chứa các dịch vụ Windows (mạng, âm thanh, cập nhật…). Có nhiều cái là bình thường.",
            ["fontdrvhost"] = "Dịch vụ hiển thị phông chữ.",
            ["dwm"] = "Desktop Window Manager – vẽ giao diện, hiệu ứng cửa sổ.",
            ["MsMpEng"] = "Diệt virus Microsoft Defender.",
            ["SgrmBroker"] = "Giám sát tính toàn vẹn hệ thống (bảo mật).",
            ["vmmem"] = "Bộ nhớ của máy ảo WSL / Hyper-V / Docker.",

            // --- Thành phần Windows ---
            ["explorer"] = "Windows Explorer – thanh Taskbar, Start, quản lý file. Tắt sẽ mất thanh taskbar (mở lại bằng Task Manager → Run new task → explorer).",
            ["sihost"] = "Shell Infrastructure Host – hỗ trợ giao diện Windows.",
            ["taskhostw"] = "Chạy các tác vụ nền của Windows.",
            ["ctfmon"] = "Hỗ trợ bộ gõ, bàn phím, nhập liệu. Tắt có thể không gõ được tiếng Việt.",
            ["RuntimeBroker"] = "Quản lý quyền cho các ứng dụng từ Microsoft Store.",
            ["SearchHost"] = "Ô tìm kiếm trên Taskbar/Start.",
            ["SearchApp"] = "Ô tìm kiếm trên Taskbar/Start.",
            ["SearchIndexer"] = "Lập chỉ mục để tìm file nhanh.",
            ["SearchProtocolHost"] = "Phụ trợ lập chỉ mục tìm kiếm.",
            ["SearchFilterHost"] = "Phụ trợ lập chỉ mục tìm kiếm.",
            ["StartMenuExperienceHost"] = "Menu Start.",
            ["ShellExperienceHost"] = "Giao diện Windows: thông báo, lịch, khay hệ thống.",
            ["ShellHost"] = "Giao diện Windows (Quick Settings).",
            ["TextInputHost"] = "Bàn phím ảo, emoji, bộ gõ.",
            ["ApplicationFrameHost"] = "Khung cửa sổ cho ứng dụng Store (Settings, Photos…).",
            ["SecurityHealthService"] = "Windows Security – trung tâm bảo mật.",
            ["SecurityHealthSystray"] = "Biểu tượng Windows Security ở khay hệ thống.",
            ["NisSrv"] = "Microsoft Defender – giám sát mạng.",
            ["MpDefenderCoreService"] = "Microsoft Defender – dịch vụ lõi.",
            ["smartscreen"] = "Windows SmartScreen – cảnh báo file/web nguy hiểm.",
            ["spoolsv"] = "Dịch vụ máy in. Không dùng máy in thì vẫn nên để.",
            ["WmiPrvSE"] = "WMI – cung cấp thông tin hệ thống cho phần mềm khác.",
            ["dllhost"] = "COM Surrogate – chạy thành phần phụ (ví dụ tạo ảnh thu nhỏ).",
            ["conhost"] = "Cửa sổ dòng lệnh đi kèm chương trình khác.",
            ["audiodg"] = "Xử lý âm thanh của Windows.",
            ["WUDFHost"] = "Driver thiết bị chạy ở chế độ người dùng (USB, cảm biến…).",
            ["unsecapp"] = "Phụ trợ WMI.",
            ["dasHost"] = "Kết nối thiết bị (Bluetooth, máy in mạng…).",
            ["CompPkgSrv"] = "Hỗ trợ ứng dụng Store.",
            ["UserOOBEBroker"] = "Thiết lập ban đầu của Windows.",
            ["LockApp"] = "Màn hình khoá.",
            ["backgroundTaskHost"] = "Tác vụ nền của ứng dụng Store.",
            ["AggregatorHost"] = "Thu thập dữ liệu chẩn đoán của Windows.",
            ["MoUsoCoreWorker"] = "Windows Update.",
            ["TiWorker"] = "Windows Update – cài bản cập nhật (thường ngốn CPU một lúc).",
            ["TrustedInstaller"] = "Windows Update – cài/sửa thành phần Windows.",
            ["wlanext"] = "Phụ trợ Wi-Fi.",
            ["CrossDeviceService"] = "Kết nối điện thoại với máy tính.",
            ["PhoneExperienceHost"] = "Phone Link – kết nối điện thoại. Không dùng có thể tắt.",
            ["Widgets"] = "Bảng Widgets (thời tiết, tin tức). Không dùng có thể tắt.",
            ["WidgetService"] = "Dịch vụ Widgets. Không dùng có thể tắt.",
            ["GameBar"] = "Xbox Game Bar. Không chơi game có thể tắt.",
            ["GameBarPresenceWriter"] = "Xbox Game Bar. Không chơi game có thể tắt.",
            ["Taskmgr"] = "Task Manager.",
            ["msedgewebview2"] = "Thành phần hiển thị web dùng bởi nhiều phần mềm (Widgets, Teams, Office…).",
            ["rundll32"] = "Chạy một chức năng nằm trong file DLL.",
            ["lsm"] = "Quản lý phiên đăng nhập.",
            ["SystemSettings"] = "Ứng dụng Settings (Cài đặt).",

            // --- Ứng dụng phổ biến ---
            ["msedge"] = "Trình duyệt Microsoft Edge. Có thể tắt (kể cả khi chạy ngầm).",
            ["MicrosoftEdgeUpdate"] = "Tự cập nhật Edge. Có thể tắt.",
            ["OneDrive"] = "Đồng bộ OneDrive. Tắt thì file không đồng bộ lên mây.",
            ["Teams"] = "Microsoft Teams. Có thể tắt.",
            ["ms-teams"] = "Microsoft Teams. Có thể tắt.",
            ["chrome"] = "Trình duyệt Google Chrome. Mỗi tab/tiện ích là một tiến trình. Có thể tắt.",
            ["GoogleUpdate"] = "Tự cập nhật phần mềm Google. Có thể tắt.",
            ["firefox"] = "Trình duyệt Firefox. Có thể tắt.",
            ["coccoc"] = "Trình duyệt Cốc Cốc. Có thể tắt.",
            ["browser"] = "Trình duyệt (Cốc Cốc/Yandex…). Có thể tắt.",
            ["Zalo"] = "Zalo PC. Có thể tắt.",
            ["Telegram"] = "Telegram. Có thể tắt.",
            ["Discord"] = "Discord. Có thể tắt.",
            ["steam"] = "Steam. Có thể tắt.",
            ["steamwebhelper"] = "Steam (phần giao diện web). Có thể tắt.",
            ["UniKey"] = "Bộ gõ tiếng Việt UniKey. Tắt thì không gõ dấu được.",
            ["UniKeyNT"] = "Bộ gõ tiếng Việt UniKey. Tắt thì không gõ dấu được.",
            ["EVKey64"] = "Bộ gõ tiếng Việt EVKey. Tắt thì không gõ dấu được.",
            ["EVKey"] = "Bộ gõ tiếng Việt EVKey. Tắt thì không gõ dấu được.",
            ["UltraViewer_Desktop"] = "UltraViewer – điều khiển máy từ xa. Không dùng thì nên tắt.",
            ["UltraViewer_Service"] = "UltraViewer – dịch vụ điều khiển từ xa. Không dùng thì nên tắt.",
            ["TeamViewer"] = "TeamViewer – điều khiển từ xa. Không dùng thì nên tắt.",
            ["TeamViewer_Service"] = "TeamViewer – dịch vụ điều khiển từ xa.",
            ["AnyDesk"] = "AnyDesk – điều khiển từ xa. Không dùng thì nên tắt.",
            ["nvcontainer"] = "Driver card màn hình NVIDIA.",
            ["NVDisplay.Container"] = "Driver card màn hình NVIDIA. Nên để.",
            ["RtkAudUService64"] = "Driver âm thanh Realtek. Nên để.",
            ["igfxEM"] = "Driver đồ hoạ Intel.",
            ["WINWORD"] = "Microsoft Word.",
            ["EXCEL"] = "Microsoft Excel.",
            ["POWERPNT"] = "Microsoft PowerPoint.",
            ["OUTLOOK"] = "Microsoft Outlook.",
            ["Spotify"] = "Spotify. Có thể tắt.",
            ["Claude"] = "Ứng dụng Claude. Có thể tắt.",
            ["SoiTienTrinh"] = "Chính là phần mềm này.",
        };

        public static string Describe(string name)
        {
            return name != null && Descriptions.TryGetValue(name, out var d) ? d : null;
        }
    }
}
