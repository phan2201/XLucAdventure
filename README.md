# XLuc Adventure

Game chạy xe máy đi làm buổi sáng: từ nhà lên trung tâm Huế, 25,7 km đường thật tỷ lệ 1:1. Né ổ gà, chó, báo thủ, xe tải rơi thùng, kẹt xe trong phố, và phải tới chỗ làm trước 7:00.

## Chơi

Vào mục **Releases**, tải `XLuc-Adventure.zip`, giải nén rồi mở `XLucAdventure.exe` (Windows 64-bit). Game không có chữ ký số nên lần đầu Windows có thể hỏi lại.

Có bản mới thì màn đầu hiện nút cập nhật, bấm là game tự tải đúng phần đã đổi rồi mở lại.

Chơi chung 2 đến 4 người: mọi máy vào chung một mạng Radmin VPN (hoặc chung wifi), một người mở phòng, người khác bấm vào. Game nối thẳng giữa các máy qua UDP cổng 47720, không có máy chủ, không cần tài khoản.

Phím bấm, độ khó và mẹo chơi: xem `DOC-TRUOC.txt`.

## Mở dự án

Unity 6000.3 (URP 17.3). Mở dự án lần đầu, game tự dựng cảnh từ dữ liệu trong `Assets/XLuc/DuLieu`, nên kho không chứa `SinhRa`, cảnh và các khúc đường đã dựng. Muốn sửa cảnh thì sửa `Editor/DungCanh.cs`, `Editor/DungPho.cs` hoặc dữ liệu rồi chạy menu **XLuc > Dựng lại cảnh từ dữ liệu**.

- `CongCu/phat-hanh.ps1`: xuất game, đóng gói, đưa lên Releases.
- `CongCu/day-ma-nguon.ps1`: đưa mã nguồn lên kho.
- `CongCu/CapNhat.cs`: chương trình nhỏ thay tệp khi game tự cập nhật.

## Nguồn

- Bản đồ: © OpenStreetMap contributors (ODbL), Overture Maps Foundation.
- Ảnh vệ tinh: Copernicus Sentinel 2026.
- Phông chữ Barlow: giấy phép OFL, xem `Assets/XLuc/Phong/OFL.txt`.
- Xe và người của người chơi, ô tô, xe tải, xe buýt, quán vỉa hè, đồ lề đường và vài loại cây: model của nhiều tác giả trên Sketchfab, Poly Haven, Microsoft Rocketbox, tên và giấy phép từng cái ở `GHI-CONG-MODEL.md`.
- Người, xe máy khác trên đường và con chó dựng khối bằng TripoSG (MIT) từ ảnh vẽ bằng Z-Image-Turbo.

Số tầng nhà, màu sơn, bảng hiệu và một số trụ đèn là đoán thêm, không phải dữ liệu thật.