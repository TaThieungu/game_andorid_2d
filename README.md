# Forest Guardians - Unity 2D

Prototype tower-defense 2D dành cho Android, chuyển từ bản HTML sang Unity 6 và C#.

## Mở project

1. Mở Unity Hub.
2. Chọn **Add > Add project from disk**.
3. Chọn thư mục `A:\mon_hoc_dai_hoc\nam5 ki1\ForestGuardiansUnity`.
4. Mở scene `Assets/Scenes/Main.unity` và nhấn Play.

## Điều khiển

- Chọn thẻ Vệ Binh ở thanh dưới.
- Nhấn/chạm vào ô cỏ để đặt đơn vị.
- Dùng nút Dừng, x1/x2 hoặc Chơi lại ở góc trên bên phải.

## Chiến dịch và mở khóa

- Màn 1 - Bìa Rừng: chỉ có Hoa Năng Lượng và Nấm Độc; kẻ địch gồm Miner và Chainsaw.
- Thắng màn 1 mở khóa Cú Gió và màn 2.
- Màn 2 - Đầm Sương: thêm robot Khiên, số lượng địch tăng và mở khóa Đá Linh Hồn khi chiến thắng.
- Màn 3 - Trái Tim Elaria: sử dụng đủ bốn Vệ Binh, xuất hiện toàn bộ robot và Boss Mũi Khoan.
- Robot Laser ở màn 3 chỉ xuất hiện từ nửa sau đợt 2; đợt đầu dành thời gian cho người chơi dựng hàng thủ.
- Mỗi màn có ba đợt; tiến trình mở khóa được lưu bằng PlayerPrefs.

## Cơ chế đã triển khai

- Ba màn chơi với số lượng robot tăng dần theo màn và theo đợt.
- Robot Laser bắn mỗi 3 giây, ưu tiên Vệ Binh gần nhất cùng hàng; nếu không có mục tiêu sẽ trừ một mạng Cây Linh Hồn.
- Boss có 1.800 máu, sau mỗi chu kỳ 10 giây đào xuống đất trong 5 giây, miễn nhiễm đạn và di chuyển nhanh hơn.
- Cây Linh Hồn có 5 mạng; mỗi robot hoặc laser lọt tới cây làm mất một mạng.
- Hoa tạo 20 năng lượng mỗi 5,5 giây; quả cầu năng lượng bay về HUD trước khi được cộng.
- Hoạt ảnh lắc lư, phát sáng, bắn đạn, bước đi, lưỡi cưa và mũi khoan.

## Xuất Android

Cần cài đủ Android Build Support, Android SDK & NDK Tools và OpenJDK trong Unity Hub trước khi chọn **File > Build Profiles > Android**.
