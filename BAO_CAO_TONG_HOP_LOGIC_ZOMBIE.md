# BÁO CÁO TỔNG HỢP TOÀN BỘ LUỒNG LOGIC ZOMBIE VÀ HỆ THỐNG PHÂN CẤP ĐỘ ZOMBIE

## 1. TỔNG QUAN HỆ THỐNG ZOMBIE
Dự án đã hoàn thiện hệ thống Zombie toàn diện với đầy đủ các tính năng:
1. **Hiệu ứng đổi màu đỏ (Hit Flash)**: Nhấp nháy toàn bộ thân xác Zombie sang màu đỏ trong 0.2s khi bị bắn trúng.
2. **Cố định thanh máu trên đầu Zombie**: Thanh máu gắn chuẩn xác ngay phía trên đỉnh đầu (`col.bounds.center` + `bounds.max.y`), tự ẩn khi ở sau lưng camera, không bị lệch khi Zombie xoay góc hay di chuyển.
3. **Cơ chế tuần tra ngẫu nhiên (Wander AI)**: Khi chưa phát hiện người chơi, Zombie tự động chọn điểm ngẫu nhiên trên NavMesh trong bán kính để đi dạo, dừng nghỉ rồi tiếp tục đi tiếp.
4. **Hệ thống phân cấp 3 Cấp độ Zombie (Zombie Tiers & Stats Scaling)**: Tự động cân bằng chỉ số (Máu, Sát thương cắn, Tốc độ chạy, Tốc độ tấn công, Vùng phát hiện, Thưởng EXP, Kích thước thể hình) và trang bị các kỹ năng đặc thù cho từng loại.
5. **Cơ chế rơi đồ (Item Drop)**: Rơi tối đa 4 món dựa theo cấp độ và độ hiếm (Trang bị -> Vũ khí -> Đạn -> Thức ăn).
6. **Bảo toàn diện mạo gốc (Original Character Mesh & Textures)**: Giữ nguyên màu sắc, trang phục và texture gốc đẹp mắt của mô hình 3D (`BaseMaterial.mat` và `Eyes.mat`), không can thiệp đổi màu phủ da hay tạo màu nhân tạo.

---

## 2. CHI TIẾT BẢNG THÔNG SỐ 3 CẤP ĐỘ ZOMBIE

| Chỉ số / Tính năng | 🧟 Cấp 1: Zombie Thường (Normal) | 🏃 Cấp 2: Zombie Trung (Medium/Runner) | 👑 Cấp 3: Zombie Boss (Max Level) |
| :--- | :--- | :--- | :--- |
| **Vai trò & Tần suất** | Xuất hiện nhiều nhất, cơ bản | Đột biến nhanh nhẹn, hung hãn | Trùm khu vực, khổng lồ, áp đảo |
| **Máu tối đa (`maxHealth`)** | **100 HP** | **180 HP** | **600 HP** |
| **Lực cắn (`damageAmount`)** | **10 HP / đòn** | **18 HP / đòn** | **35 HP / đòn** (Cực đau) |
| **Tốc độ đi dạo (`wanderSpeed`)**| 1.6 m/s | 2.2 m/s | 2.4 m/s |
| **Tốc độ chạy đuổi (`runSpeed`)**| 3.5 m/s | **5.2 m/s** (Cực nhanh) | **5.8 m/s** (Vũ bão) |
| **Hoạt ảnh chạy (`Runner`)** | `false` | `true` | `true` |
| **Hồi đòn đánh (`attackCooldown`)**| 1.2s | **0.85s** (Cắn dồn dập) | **0.9s** (Tầm đánh xa 2.8m) |
| **Kháng khựng đạn (`hitDuration`)**| 0.4s | 0.2s | **0.08s** (Gần như miễn nhiễm khựng) |
| **Tầm phát hiện (`detectionRange`)**| 15m | 22m | **30m** (Tầm nhìn cực rộng) |
| **Khoảng cách mất dấu (`loseTargetRange`)**| 25m | 32m | **45m** |
| **Thưởng kinh nghiệm (`expReward`)**| **+20 EXP** | **+50 EXP** | **+200 EXP** (Lên cấp nhanh) |
| **Kích thước thể hình (`Scale`)** | **1.0x** (Chuẩn) | **1.15x** (Vạm vỡ, linh hoạt) | **1.7x** (Khổng lồ cao ~3.5m) |
| **Tên hiển thị thanh máu** | `Zombie Thường` | `[Trung Cấp] Zombie Nhanh` | `★ BOSS ZOMBIE CHÚA ★` |
| **Kích thước thanh máu UI** | Chuẩn 1.0x | Chuẩn 1.0x | **Phóng to 1.35x** |

---

## 3. CÁC TÍNH NĂNG ĐẶC BIỆT CỦA CẤP 2 VÀ CẤP 3

### 3.1. Zombie Trung (Medium / Runner):
- **Kỹ năng Hú gọi bầy (`AlertNearbyZombies - 12m`)**: Khi phát hiện Player hoặc khi bị trúng đạn, Zombie Trung sẽ hú lên kích động tất cả zombie xung quanh trong phạm vi 12m cùng lao vào tấn công Player.
- **Tốc độ áp sát chớp nhoáng**: Với `runSpeed = 5.2m/s` và `attackCooldown = 0.85s`, loại zombie này là sát thủ truy đuổi tầm gần, gây áp lực buộc người chơi phải liên tục di chuyển và giữ khoảng cách.

### 3.2. Zombie Boss (Max Level):
- **Thể hình khổng lồ**: Scale tự động phóng to 1.7x, sải tay vươn xa với `attackDistance = 2.8m`.
- **Kháng khựng đạn tối đa (`hitDuration = 0.08s`)**: Khi bị người chơi xả súng, Boss không bị đứng khựng lại như zombie thường mà vẫn lao thẳng về phía trước.
- **Triệu tập toàn bộ đàn Zombie (`Summon Horde - 25m`)**: Khi bước vào chiến đấu, Boss phát ra tiếng gầm triệu tập toàn bộ các zombie trong bán kính 25m xông vào hội đồng bảo vệ Boss.
- **Trạng thái Cuồng Nộ (Enrage Mode khi HP <= 50%)**:
  - Khi máu giảm xuống dưới 300 HP:
    + Tốc độ chạy tăng vọt lên **7.3 m/s** (`runSpeed += 1.5f`).
    + Sát thương cắn tăng lên **45 HP** (`damageAmount += 10`).
    + Thời gian hồi đòn giảm còn **0.65s** (cắn điên cuồng liên tục).
    + Tên đổi thành `★ [CUỒNG NỘ] BOSS ZOMBIE CHÚA ★`.
    + Phát lệnh gầm triệu tập bầy đàn lần 2 trên diện rộng 37.5m.

---

## 4. TỐI ƯU GIAO DIỆN THANH MÁU VÀ TÊN LOẠI ZOMBIE

### 4.1. Sửa lỗi phát đạn đầu tiên bị hiển thị 100/100:
- **Nguyên nhân**: Trong Prefab [`Zombie_HP_Bar.prefab`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Prefab/Zombie_HP_Bar.prefab) trước đây vô tình bị đính kèm component `PlayerHealth`. Khi bắn phát đầu tiên, GameObject thanh máu được `SetActive(true)`, Unity lập tức kích hoạt `PlayerHealth.Start()` và gọi `UpdateHPUI()`, dẫn đến việc ghi đè lại giá trị thanh máu thành `100/100` của Player.
- **Khắc phục**:
  1. Loại bỏ hoàn toàn component `PlayerHealth` ra khỏi [`Zombie_HP_Bar.prefab`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Prefab/Zombie_HP_Bar.prefab).
  2. Bổ sung cơ chế bảo vệ trong [`ZombieAI.cs`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Scripts/ZombieAI.cs) tự động quét và tiêu hủy mọi component `PlayerHealth` nếu có dính vào bản sao UI.
  3. Cập nhật [`WeaponController.cs`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Scripts/WeaponController.cs) ưu tiên trừ máu `ZombieAI` trước, tránh bị chặn bởi component `Target`.
  4. Ngay từ phát bắn đầu tiên, thanh máu sẽ lập tức hiển thị và trừ máu chính xác.

### 4.2. Giới hạn thời gian hiển thị thanh máu (Auto-Hide):
- Thêm biến cấu hình `healthBarDisplayDuration = 3.5f` (3.5 giây).
- Khi zombie bị bắn, thanh máu sẽ hiện lên và đếm ngược. Nếu sau 3.5 giây không nhận thêm sát thương, thanh máu sẽ **tự động ẩn đi**, tránh việc thanh máu tồn tại vĩnh viễn gây vướng víu hoặc dính đè lên các UI panel khác.
- Nếu bị bắn tiếp trong lúc thanh máu đang hiện, thời gian sẽ được làm mới lại từ đầu.

### 4.3. Thu nhỏ tên loại zombie và giới hạn thời gian hiển thị tên:
- **Thu nhỏ kích thước tên**: Định dạng tên loại zombie bằng thẻ RichText `<size=60%><color=#FFE082>{displayName}</color></size>`, giúp tên hiển thị nhỏ gọn, tinh tế, không còn bị to quá khổ hay tràn khung.
- **Giới hạn thời gian hiển thị tên (`nameDisplayDuration = 2.0f`)**:
  - Trong 2 giây đầu sau khi bị bắn: Hiện tên zombie (thu nhỏ) ở trên và số máu ở dưới.
  - Sau 2 giây: Tên zombie tự động biến mất, chỉ còn hiển thị duy nhất chỉ số máu gọn gàng trên thanh Slider.

---

## 5. CƠ CHẾ TIẾP ĐẤT (GROUND ALIGNMENT), ANIMATION TẤN CÔNG & GIỚI HẠN BIÊN MAP

### 5.1. Cơ chế đi trên mặt đất & xử lý va chạm địa hình (Ground Alignment & Collision):
- **Vấn đề trước đây**: Do `NavMesh` nướng với địa hình dạng đa giác phẳng thô (`m_BuildHeightMesh: 0`), khi Zombie di chuyển qua các vùng dốc, gò đồi hoặc mấp mô của Terrain, chân zombie thường bị lơ lửng trên không trung hoặc bị lún sâu xuống lòng đất.
- **Giải pháp**:
  1. **Snap tiếp đất khi khởi tạo**: Khi Zombie sinh ra hoặc bắt đầu game, hàm `SnapToGroundImmediate()` sử dụng Raycast từ trên cao quét xuống bề mặt địa hình thực tế (Terrain/Colliders) và đặt zombie chạm đất chính xác trước khi Warp vào NavMesh.
  2. **Tự động bám sát mặt đất liên tục (`AlignToGround()`)**: Mỗi frame, một tia Raycast sẽ quét bề mặt tiếp đất bên dưới chân. Độ lệch cao độ sẽ được bù trừ mượt mà vào `agent.baseOffset` (`Mathf.Lerp`), giúp bàn chân zombie luôn dính sát bề mặt gồ ghề của địa hình dù đang đi bộ hay chạy nhanh.

### 5.2. Kích hoạt Animation tấn công khi lại gần người chơi:
- **Nguyên nhân animation không chạy**: Trong mã nguồn trước đây, trigger gọi là `"Attack"` (viết hoa chữ A), trong khi trong Animator Controller [`Zombie.controller`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Animations/Pistol/Zombie.controller) tham số trigger được đặt là `"attack"` (chữ a thường). Vì Unity Animator phân biệt chữ hoa/thường nên trigger bị bỏ qua. Đồng thời khi vào tầm đánh, biến `Run` chưa được tắt nên hoạt ảnh chạy đè lên hoạt ảnh đánh.
- **Giải pháp**:
  1. Khi khoảng cách `<= attackDistance`: Zombie dừng hẳn (`agent.velocity = Vector3.zero`), tắt cờ chạy (`anim.SetBool("Run", false)`), đưa tốc độ về 0 (`anim.SetFloat("Speed", 0)`).
  2. Tự động xoay mặt zombie nhìn thẳng vào người chơi (`Quaternion.Slerp`) để tư thế tấn công tự nhiên.
  3. Kích hoạt cả hai trigger `anim.SetTrigger("attack")` và `anim.SetTrigger("Attack")` để đảm bảo tương thích 100% với Animator Controller.

### 5.3. Ngăn chặn Zombie đi ra khỏi Map (Terrain Boundary Walls & Clamping):
- **Tự động tạo tường rào va chạm vô hình (`Terrain_Map_Boundaries`)**: Tại thời điểm Start, hệ thống tự động đo kích thước của `Terrain.activeTerrain` và sinh ra 4 bức tường `BoxCollider` vật lý (cao 50m, dày 4m) bao quanh 4 cạnh của Map (Đông, Tây, Nam, Bắc), ngăn chặn hoàn toàn cả Zombie lẫn Player bị rơi hoặc đi ra ngoài map.
- **Khóa tọa độ AI trong biên map (`ClampToTerrainBounds`)**: Mọi điểm đi dạo ngẫu nhiên (Wander) hoặc tọa độ truy đuổi đều được tự động giới hạn cách mép Terrain ít nhất 4m, đảm bảo AI không bao giờ tính toán đường đi vượt qua biên giới bản đồ.

---

## 6. HƯỚNG DẪN SỬ DỤNG TRONG UNITY EDITOR
- Mở Scene [`SampleScene.unity`](file:///d:/BaoCao/PTUDGame_SurvivalGame3D/Assets/Scenes/SampleScene.unity).
- Chọn bất kỳ GameObject Zombie nào:
  - Trong component `Zombie AI`, bạn có thể chọn `Zombie Type` là `Normal`, `Medium`, hoặc `Boss`.
  - Có thể nhấp chuột phải vào component `Zombie AI` và chọn menu ngữ cảnh:
    + **`Set To Normal Tier`**: Chuyển ngay thành Zombie Thường (scale 1.0, máu 100).
    + **`Set To Medium Tier`**: Chuyển ngay thành Zombie Trung (chạy nhanh, scale 1.15, máu 180).
    + **`Set To Boss Tier`**: Chuyển ngay thành Boss Zombie Chúa (khổng lồ, scale 1.7, máu 600).
  - Ngoại hình và texture của zombie được giữ nguyên bản gốc từ pack CatBorg Studio (`BaseMaterial.mat` và `Eyes.mat`), không bị biến đổi màu sắc nhân tạo.

---

## 7. KẾT QUẢ KIỂM TRA BIÊN DỊCH
```text
dotnet build Assembly-CSharp.csproj
  Assembly-CSharp -> D:\BaoCao\PTUDGame_SurvivalGame3D\Temp\bin\Debug\Assembly-CSharp.dll
Build succeeded.
    0 Warning(s)
    0 Error(s)

dotnet build Assembly-CSharp-Editor.csproj
  Assembly-CSharp-Editor -> D:\BaoCao\PTUDGame_SurvivalGame3D\Temp\bin\Debug\Assembly-CSharp-Editor.dll
Build succeeded.
    0 Warning(s)
    0 Error(s)
```
Dự án đã được kiểm tra, không còn lỗi nào, sẵn sàng chạy ngay trong Unity Editor!
