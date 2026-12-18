# SURVIVAL GAME

Game sinh tồn góc nhìn thứ nhất giữa thế giới hậu tận thế đầy zombie. Bắt đầu từ một ngôi nhà trú ẩn, chuẩn bị trang bị rồi tiến vào những khu vực nguy hiểm hơn để kiếm kinh nghiệm, lên cấp và tìm đường thoát hiểm.

> **Mục tiêu:** sống sót, khám phá 10 bản đồ, thu thập 5 chìa khóa và đến được bãi đáp trực thăng.

![Màn hình bắt đầu của Survival Game](docs/images/start-menu.jpg)

## Giới thiệu

**Survival Game** là game FPS 3D xây dựng bằng Unity. Người chơi chiến đấu với zombie, thu thập vật phẩm và đạn dược, quản lý túi đồ, hoàn thành nhiệm vụ và phát triển nhân vật. Các khu vực khám phá được mở khóa dần theo cấp độ; một số bản đồ có boss canh giữ chìa khóa cần thiết cho hành trình thoát hiểm.

| Thông tin | Chi tiết |
| --- | --- |
| Thể loại | Sinh tồn, hành động, FPS |
| Góc nhìn | Góc nhìn thứ nhất |
| Engine | Unity 2023.2.22f1 |
| Ngôn ngữ trong game | Tiếng Việt |

## Tính năng chính

- **Chiến đấu FPS:** sử dụng súng và vũ khí cận chiến để chống lại nhiều loại zombie, bao gồm cả boss.
- **Tiến trình nhân vật:** tiêu diệt zombie, nhận EXP và lên cấp để tăng sức mạnh.
- **10 bản đồ khám phá:** mở khóa theo cấp độ, từ khu rừng ngoại ô đến bãi đáp di tản.
- **Căn cứ trú ẩn:** quay về nhà để ghé shop, sắp xếp trang bị và nghỉ ngơi.
- **Túi đồ và trang bị:** quản lý vật phẩm, vũ khí, đạn dược và vật phẩm hồi phục.
- **Nhiệm vụ và thưởng:** theo dõi mục tiêu, nhận EXP và coins để hỗ trợ chuyến đi.
- **Ngày và đêm:** lên kế hoạch khám phá và chuẩn bị trước khi rời căn cứ.
- **Nhiệm vụ thoát hiểm:** đánh bại boss, thu thập đủ chìa khóa và kích hoạt trực thăng.

## Bắt đầu chơi

1. Tại **Ngôi Nhà Trú Ẩn**, kiểm tra túi đồ và chuẩn bị vũ khí, đạn dược.
2. Tiêu diệt zombie để kiếm EXP, coins và vật phẩm; hoàn thành nhiệm vụ để nhận thêm thưởng.
3. Mở bản đồ bằng **M** và chọn khu vực đã đủ cấp độ để khám phá.
4. Tìm đường sống sót, nhặt tiếp tế và quay về nhà qua điểm thoát hiểm của bản đồ.
5. Đạt cấp độ yêu cầu, đánh bại các boss và thu thập chìa khóa.
6. Đến **Bãi Đáp Di Tản** ở cấp 50, lấy chìa khóa cuối cùng và tương tác với trực thăng để hoàn thành hành trình.

### Điều khiển mặc định

| Phím / thao tác | Chức năng |
| --- | --- |
| `W` `A` `S` `D` | Di chuyển |
| Chuột | Nhìn và ngắm |
| Chuột trái | Tấn công / bắn |
| `Left Shift` | Chạy nhanh |
| `Space` | Nhảy |
| `E` | Tương tác, nhặt vật phẩm hoặc sử dụng điểm tương tác |
| `R` | Nạp đạn |
| Phím số / lăn chuột | Đổi vũ khí |
| `Q` | Mở vòng chọn vũ khí |
| `M` | Mở bản đồ |
| `J` | Mở nhiệm vụ |

*Một số thao tác tương tác cũng có thể thực hiện bằng nút bấm hiển thị trong giao diện.*

## Bản đồ và tiến trình

Ngôi Nhà Trú Ẩn là căn cứ ban đầu. Mười bản đồ bên dưới lần lượt mở khóa từ cấp 5 đến cấp 50, mỗi bản đồ cách nhau 5 cấp.

| # | Khu vực | Cấp mở khóa | Mục tiêu / chìa khóa |
| --- | --- | ---: | --- |
| 1 | Rừng Ngoại Ô | Lv. 5 | Làm quen chiến đấu và tìm tiếp tế |
| 2 | Trạm Xăng Hoang | Lv. 10 | Đối đầu zombie mạnh hơn, bổ sung trang bị |
| 3 | Đồn Cảnh Sát Cũ | Lv. 15 | Hạ boss và tìm **Chìa Khóa #1 (Alpha)** |
| 4 | Khu Dân Cư Tàn | Lv. 20 | Khám phá khu phố đổ nát, tìm vật phẩm |
| 5 | Bệnh Viện Dã Chiến | Lv. 25 | Hạ boss và tìm **Chìa Khóa #2 (Beta)** |
| 6 | Kho Quân Sự | Lv. 30 | Tìm nguồn vũ khí và đạn dược |
| 7 | Nhà Máy Điện | Lv. 35 | Hạ boss và tìm **Chìa Khóa #3 (Gamma)** |
| 8 | Khu Công Nghiệp | Lv. 40 | Đối mặt mật độ zombie cao |
| 9 | Trạm Biên Giới | Lv. 45 | Hạ boss và tìm **Chìa Khóa #4 (Master)** |
| 10 | Bãi Đáp Di Tản | Lv. 50 + 4 chìa khóa | Hạ boss cuối, lấy **Chìa Khóa #5 (Ignition)** và thoát hiểm |

**Lưu ý:** Bản đồ cuối yêu cầu bốn chìa khóa từ các bản đồ trước. Sau khi lấy đủ chìa khóa, đến gần trực thăng và nhấn `E` để thoát hiểm.

## Hình ảnh trong game

### Căn cứ và giao diện

<p align="center">
  <img src="docs/images/safehouse.jpg" width="48%" alt="Ngôi Nhà Trú Ẩn">
  <img src="docs/images/resting-at-home.jpg" width="48%" alt="Nghỉ ngơi tại căn cứ">
</p>
<p align="center">
  <img src="docs/images/world-map.jpg" width="48%" alt="Bản đồ thế giới và các khu vực mở khóa">
  <img src="docs/images/quest.jpg" width="48%" alt="Giao diện nhiệm vụ">
</p>
<p align="center">
  <img src="docs/images/shop-inventory.jpg" width="48%" alt="Shop và túi đồ">
</p>

### Các khu vực khám phá

<p align="center">
  <img src="docs/images/map-01-outskirts.jpg" width="48%" alt="Rừng Ngoại Ô">
  <img src="docs/images/map-02-gas-station.jpg" width="48%" alt="Trạm Xăng Hoang">
</p>
<p align="center">
  <img src="docs/images/map-02-gas-station-detail.jpg" width="48%" alt="Một góc khác của khu vực Trạm Xăng">
  <img src="docs/images/map-03-police.jpg" width="48%" alt="Đồn Cảnh Sát Cũ">
</p>
<p align="center">
  <img src="docs/images/map-04-suburbs.jpg" width="48%" alt="Khu Dân Cư Tàn">
  <img src="docs/images/map-05-hospital.jpg" width="48%" alt="Bệnh Viện Dã Chiến">
</p>
<p align="center">
  <img src="docs/images/map-06-military.jpg" width="48%" alt="Kho Quân Sự">
  <img src="docs/images/map-07-power-plant.jpg" width="48%" alt="Nhà Máy Điện">
</p>
<p align="center">
  <img src="docs/images/map-08-industrial.jpg" width="48%" alt="Khu Công Nghiệp">
  <img src="docs/images/map-09-border.jpg" width="48%" alt="Trạm Biên Giới">
</p>

### Sinh tồn và chiến đấu

<p align="center">
  <img src="docs/images/gameplay.jpg" width="48%" alt="Khám phá và chiến đấu trong game">
  <img src="docs/images/night-survival.jpg" width="48%" alt="Sinh tồn vào ban đêm">
</p>
<p align="center">
  <img src="docs/images/boss-fight.jpg" width="48%" alt="Đối đầu boss zombie">
  <img src="docs/images/map-10-helipad.jpg" width="48%" alt="Bãi Đáp Di Tản">
</p>

## Chạy project

Đây là project Unity. Để mở project:

1. Clone repository về máy.
2. Mở **Unity Hub**, chọn **Add project from disk** và trỏ đến thư mục project.
3. Mở project bằng **Unity 2023.2.22f1**.
4. Mở scene bắt đầu trong `Assets/Scenes/StartScene.unity`, sau đó nhấn **Play** trong Unity Editor.

> Repository chứa project Unity, không phải bản phát hành cài đặt sẵn. Thời gian mở project lần đầu có thể lâu hơn do Unity cần import asset.

## Công nghệ

- Unity 2023.2.22f1
- C#
- Universal Render Pipeline (URP)
- Unity Input System
- AI Navigation

---

*Chúc bạn sống sót và thoát khỏi vùng dịch!*
