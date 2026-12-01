# Soi Tiến Trình

Phần mềm nhỏ (một file `.exe` khoảng vài chục KB, không cần cài) giúp bạn xem tiến trình nào trong Task Manager là của Windows, tiến trình nào là ứng dụng cài thêm và tắt được.

## Tải về

Vào mục **[Releases](../../releases/latest)** rồi tải `SoiTienTrinh.exe`. Mở file lên và bấm **Yes** khi Windows hỏi quyền Admin.

> Lần đầu mở, SmartScreen có thể cảnh báo vì file chưa ký số: bấm **More info** → **Run anyway**.

## Phân loại

| Nhóm | Ý nghĩa | Tắt được? |
|---|---|---|
| ⚠ **Không rõ nguồn gốc** (nền đỏ) | Không có chữ ký số hoặc nhà phát hành, chạy từ thư mục Temp, hoặc **mang tên tiến trình hệ thống nhưng nằm sai chỗ** (dấu hiệu phần mềm độc) | Được. Nên kiểm tra trước |
| **Ứng dụng bên thứ ba** | Phần mềm bạn cài: Chrome, Zalo, UniKey, driver… | Được |
| **Ứng dụng Microsoft** (nền xanh) | Edge, Office, OneDrive, Teams… | Được |
| **Thành phần Windows** (nền xám) | File nằm trong `C:\Windows`, dịch vụ nền | Được, nhưng không nên |
| **Lõi Windows** | csrss, lsass, svchost, dwm… hoặc được Windows đánh dấu *critical* | **Không**: phần mềm chặn để tránh màn hình xanh |

## Tính năng

- Gộp các tiến trình trùng tên (ví dụ 20 tiến trình `chrome.exe` hiện thành 1 dòng, kèm tổng RAM). Có thể tắt tính năng gộp.
- Giải thích bằng tiếng Việt cho khoảng 100 tiến trình hay gặp.
- Xem tiến trình **được mở bởi** chương trình nào, tài khoản chạy và chữ ký số.
- Tìm theo tên, nhà phát hành hoặc đường dẫn. Có thể ẩn tiến trình Windows để chỉ còn thứ cần quan tâm.
- Tắt tiến trình (phím `Del`), mở thư mục chứa file (nhấp đúp), tìm trên Google.

## Build

GitHub Actions tự build và tạo Release mỗi lần đẩy code lên nhánh `main` (xem `.github/workflows/build.yml`).
Build thủ công: `dotnet build src/SoiTienTrinh/SoiTienTrinh.csproj -c Release`
