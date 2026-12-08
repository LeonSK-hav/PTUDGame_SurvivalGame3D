# Tài liệu hệ thống Player — Survival Game 3D

> Tài liệu này tổng hợp chức năng, luồng và logic Player hiện có, bao gồm trang bị/đổi vũ khí,
> quản lý đạn dự trữ và HUD vũ khí.

---

## 1. Kiến trúc tổng thể của Player

```
Player (GameObject gốc)
├── CharacterController          ← PlayerController điều khiển
├── PlayerController.cs          ← Di chuyển, sprint, bước chân
├── PlayerHealth.cs              ← HP, nhận damage, chết
├── PlayerStats.cs               ← Coin, chỉ số gốc/hiện tại
├── PlayerLevelSystem.cs         ← EXP, Level (Singleton)
├── PlayerStamina.cs             ← Stamina (Tiêu hao/Hồi)
│
├── Camera (FPS Camera Object)
│   ├── FPSCamere.cs              ← Nhìn dọc, xoay thân
│   └── Weapon Holder
│       ├── WeaponSwitcher.cs     ← Quản lý các slot vũ khí
│       └── WeaponController.cs   ← Mỗi súng có controller riêng
├── PlayerInteraction.cs         ← Raycast nhặt WorldItem
└── Canvas / HUD
    └── WeaponHUD.cs              ← Tên/icon súng, đạn và trạng thái
```

> [!NOTE]
> `PlayerHealth`, `PlayerStats`, `PlayerLevelSystem`, `PlayerStamina` được gắn **cùng trên GameObject gốc Player** trong `SampleScene` để các component truy cập lẫn nhau bằng `GetComponent<>()`.

`WeaponHUD` trong `SampleScene` tham chiếu tới `WeaponSwitcher` và các thành phần UI của `WeaponHUDPanel`.

---

## 2. Di chuyển và góc nhìn

### 2.1 PlayerController — [`PlayerController.cs`](Assets/Scripts/PlayerController.cs)

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `walkSpeed` | `float` | Tốc độ đi bộ |
| `runSpeed` | `float` | Tốc độ chạy khi nhấn Sprint |
| `IsWalking` | `bool` | Public — dùng bởi WeaponController để set animation Walk |
| `IsRunning` | `bool` | Public — dùng bởi WeaponController để block bắn khi chạy |
| `IsGrounded` | `bool` | Public — trạng thái tiếp đất của CharacterController |
| `gravity` | `float` | Gia tốc trọng lực (mặc định -15 m/s²) |
| `jumpHeight` | `float` | Độ cao cú nhảy khi nhấn Space (mặc định 1.2m) |
| `groundedGravity` | `float` | Lực bám đất khi di chuyển trên địa hình dốc/gồ ghề (-2 m/s) |
| `terminalVelocity` | `float` | Tốc độ rơi tối đa (-30 m/s) |
| `jumpStaminaCost` | `float` | Thể lực tiêu hao khi nhảy (mặc định 0) |
| `footstepSound` | `AudioClip` | Clip bước chân phát qua AudioManager (chỉ phát khi trên đất) |
| `jumpSound` | `AudioClip` | Clip âm thanh khi nhảy |
| `landSound` | `AudioClip` | Clip âm thanh khi tiếp đất sau khi rơi |
| `walkStepInterval` | `float` | Chu kỳ bước khi đi bộ (giây) |
| `runStepInterval` | `float` | Chu kỳ bước khi chạy (giây) |
| `stamina` | `PlayerStamina` | Ref Stamina (nullable — nếu null thì sprint/jump luôn được phép) |

**Luồng Update mỗi frame:**
```
1. Kiểm tra gameplayInputBlocked (UI mở / cursor tự do) -> triệt tiêu moveInput nếu bị block
2. Đọc moveInput (Vector2) từ InputManager.Move và Jump từ phím Space
3. Cập nhật isGrounded = controller.isGrounded
4. Nếu vừa tiếp đất từ độ cao lớn -> phát landSound
5. Nếu đang trên mặt đất -> verticalVelocity = groundedGravity (-2 m/s) để bám dốc
6. Nếu có yêu cầu Nhảy (Jump) và isGrounded -> verticalVelocity = sqrt(jumpHeight * -2 * gravity) + phát jumpSound
7. Tích luỹ trọng lực rơi tự do: verticalVelocity += gravity * Time.deltaTime
8. Tính canRun = isMoving && sprintHeld && isGrounded (kèm PlayerStamina nếu có)
9. Cập nhật IsWalking / IsRunning; nhân tốc độ di chuyển theo `PlayerStats.GetMoveSpeedMultiplier()` (từ `currentAgility`)
10. Phát bước chân theo stepTimer nếu đang di chuyển trên mặt đất (isMoving && isGrounded)
11. Tổng hợp vận tốc: velocity = (moveDirection * moveSpeed) + Vector3.up * verticalVelocity
12. CharacterController.Move(velocity * deltaTime)
```

> [!NOTE]
> Hệ thống trọng lực sử dụng công thức vật lý rơi tự do chuẩn kết hợp lực hút giữ mặt đất (`groundedGravity = -2f`), giúp Player không bị nảy hoặc trượt khi di chuyển xuống dốc trên Terrain. Nhảy được kích hoạt bằng phím Space (`Player.Jump` action hoặc fallback bàn phím).

### 2.2 FPSCamere — [`FPSCamere.cs`](Assets/Scripts/FPSCamere.cs)

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `playerBody` | `Transform` | Transform gốc Player để xoay ngang |
| `yClamp` | `float` | Giới hạn góc nhìn dọc (±yClamp độ) |
| `Senstivity` | `float` | Độ nhạy chuột |

**Luồng:** Đọc Look → tính `mouseX`/`mouseY` → xoay camera cục bộ dọc (Euler X), xoay playerBody ngang (Rotate Y).  
Bị block khi: `UIManager.IsGameplayInputBlocked == true` **hoặc** `Cursor.visible || Cursor.lockState != Locked`.

---

## 3. Vũ khí hiện tại

### 3.1 WeaponController — [`WeaponController.cs`](Assets/Scripts/WeaponController.cs)

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `weaponData` | `WeaponData` | Cấu hình súng; nếu không gán thì dùng giá trị fallback trong Inspector |
| `BulletRange` | `float` | Tầm bắn raycast |
| `FireRate` | `float` | Thời gian giữa hai phát |
| `BulletsInMag` / `currentBullets` | `int` | Dung lượng và số đạn hiện có trong băng |
| `BulletsDamage` | `int` | Sát thương mỗi phát |
| `reloadDuration` | `float` | Thời gian nạp đạn |
| `muzzleFlash`, `shootSound`, `reloadSound` | Hiệu ứng/âm thanh | Có thể lấy từ `WeaponData` |
| `playerCamera`, `shootingMask` | `Transform`, `LayerMask` | Nguồn và phạm vi lọc raycast |
| `fallbackAmmoType` | `AmmoType` | Loại đạn fallback khi không cấu hình trong `WeaponData` |

**Luồng bắn:**
```
1. Kiểm tra gameplayInputBlocked (UI mở / cursor tự do)
2. Kiểm tra Fire action (WasPressedThisFrame || IsPressed)
3. Kiểm tra `!player.IsRunning`, không reload, đúng thời điểm bắn và còn đạn trong băng
   → Shoot():
     a. `currentBullets--` (đạn trong băng; đạn inventory chỉ bị trừ khi nạp)
     b. Phát muzzleFlash, animation "Shoot", âm thanh
     c. Raycast từ camera forward theo shootingMask
     d. Nếu trúng Target → Target.OnHit() (đổi màu đỏ)
     e. Nếu trúng ZombieAI → ZombieAI.TakeDamage(BulletsDamage)
```

**Reload:** Nhấn **R** để bắt đầu coroutine theo `reloadDuration`. Súng xác định số đạn còn thiếu và số đạn dự trữ qua `InventoryManager`, sau đó chỉ nạp/trừ số nhỏ hơn giữa hai giá trị. `RemoveAmmo` ưu tiên `ammoTypeItem`, rồi dùng item khác cùng `AmmoType` nếu cần. Nếu không cấu hình item hoặc loại đạn (`AmmoType.None`), chế độ fallback nạp không giới hạn; `fallbackAmmoType` mặc định là `PistolAmmo`.

**Animation/âm thanh:** `WeaponController` cập nhật bool `Walk`/`Run`, phát trigger `Shoot`/`Reload`, muzzle flash và âm thanh nếu đã gán.

### 3.2 WeaponData, WeaponSwitcher và trang bị từ Inventory

- `WeaponData` chứa tên/icon, `requiredLevel`, damage, fireRate, range, magazineSize, reloadDuration, âm thanh/hiệu ứng và cấu hình loại đạn (`ammoType`/`ammoTypeItem`). `SetupWeapon` áp dụng các giá trị này cho `WeaponController`. Cấu hình mẫu M1911 yêu cầu Level 1, sát thương 25, băng 8 viên và dùng `PistolAmmo`.
- `WeaponSwitcher` quản lý **4 slot cố định**: `Slot 0` (Súng chính - Trên), `Slot 1` (Súng phụ - Phải), `Slot 2` (Cận chiến - Dưới), `Slot 3` (Tay không / Ô mở rộng vũ khí ném - Trái). Mặc định tắt lăn chuột đổi súng trực tiếp ngoài gameplay (`allowDirectGameplaySwitch = false`).
- `WeaponSlotWheelUI` ([`WeaponSlotWheelUI.cs`](Assets/Scripts/WeaponSlotWheelUI.cs)): nhấn **Q** để mở/đóng bảng 4 slot hình chữ thập. Khi mở sẽ **đóng băng thế giới** (`Time.timeScale = 0f`), khóa input gameplay qua `UIManager`, cho phép lăn chuột (hoặc phím `1-4`) xoay đều qua 4 ô với hiệu ứng sáng ô đang chọn; khi đóng **Q** sẽ đổi vũ khí trên tay sang ô đang sáng (chọn ô trống/Tay không sẽ cất vũ khí khỏi tay). Nhấn **Chuột trái** khi chọn ô có vũ khí sẽ mở hộp thoại xác nhận **Có / Không** để cất vũ khí đó về Inventory (`WeaponSwitcher.UnequipWeapon`).
- Nút **Trang bị** trong Inventory chuyển item vũ khí sang `WeaponSwitcher.EquipWeaponFromInventory`: vũ khí cận chiến vào cố định Slot 2, súng vào Slot 0 hoặc Slot 1; nếu đã đủ slot tương ứng thì hoán đổi và trả item vũ khí cũ về Inventory, đồng thời phát `onSlotsUpdated` để cập nhật UI 4 slot.

### 3.3 WeaponHUD và trạng thái triển khai

| Chức năng | Hiện trạng | Ghi chú |
|---|---|---|
| Cấu hình dữ liệu súng | ✅ Hoàn thành (`WeaponData.cs`) | Combat stats, âm thanh, icon, cấp độ và loại đạn |
| Đổi/trang bị nhiều vũ khí | ✅ Hoàn thành (`WeaponSwitcher.cs`) | 4 slot cố định (2 súng, 1 cận chiến, 1 tay không/mở rộng), hoán đổi với Inventory |
| Bảng 4 slot chữ thập & đóng băng | ✅ Hoàn thành (`WeaponSlotWheelUI.cs`) | Mở/đóng bằng phím `Q`, đóng băng `Time.timeScale = 0`, lăn chuột chọn ô, chuột trái cất về túi (Có/Không) |
| Reload và đạn dự trữ | ✅ Hoàn thành | Coroutine reload; trừ số đạn thực dùng từ Inventory |
| Tên/icon/đạn/trạng thái HUD | ✅ Hoàn thành (`WeaponHUD.cs`) | Đồng bộ realtime; `SampleScene` đã gán các tham chiếu UI |
| Crosshair và HUD từng slot | Chưa thấy triển khai | `WeaponHUD` hiện hiển thị vũ khí đang dùng, không phải danh sách slot hay crosshair |

---

## 4. Nhặt vật phẩm thế giới

### 4.1 PlayerInteraction — [`PlayerInteraction.cs`](Assets/Scripts/PlayerInteraction.cs)

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `interactDistance` | `float` | Tầm nhặt tối đa (mặc định 3m) |
| `interactKey` | `Key` | Phím tương tác (mặc định E) |
| `interactionLayers` | `LayerMask` | Chỉ raycast vào layer này |
| `playerRoot` | `Transform` | Gốc Player để lọc self-hit |
| `inventoryManager` | `InventoryManager` | Ref kho đồ |
| `interactionPrompt` | `GameObject` | Panel hiện "[E] Nhặt..." |
| `handIcon` | `Image` | Icon tay trên HUD |
| `promptText` | `TextMeshProUGUI` | Text mô tả item |

**Luồng mỗi frame:**
```
1. Nếu timeScale <= 0 hoặc UI block → ClearTarget() và return
2. RaycastAll từ tâm viewport (0.5, 0.5) theo interactionLayers
3. Lọc bỏ hit vào playerRoot và con của playerRoot
4. Lấy hit gần nhất còn lại
5. Nếu hit có WorldItem hợp lệ (itemData != null, count > 0):
   → SetPromptVisible(true), cập nhật promptText
   → Nếu interactKey.wasPressedThisFrame → TryPickUp(worldItem)
6. Nếu không có hit hợp lệ → ClearTarget()
```

**TryPickUp:** Gọi `inventoryManager.AddItem(worldItem.itemData, worldItem.count)` → nếu thành công thì `Destroy(worldItem.gameObject)`.

### 4.2 WorldItem — [`WorldItem.cs`](Assets/Scripts/WorldItem.cs)

- `Init(ItemData, int)`: Gán dữ liệu và bật `canBePickedUp` sau 0.5 giây (để rơi xuống đất ổn định).
- Phát hiện khoảng cách đến Player trong `Update` (< 5m set `isBeingPulled = true`) nhưng **đoạn bay về Player đang bị comment**.
- Vật phẩm thực tế chỉ được nhặt qua `PlayerInteraction` (Raycast + phím E).

---

## 5. Máu và sống sót

### 5.1 PlayerHealth — [`PlayerHealth.cs`](Assets/Scripts/PlayerHealth.cs)

| Thuộc tính / Hàm | Mô tả |
|---|---|
| `maxHP` | Đồng bộ từ `PlayerStats.currentMaxHp` lúc Start |
| `currentHP` | HP hiện tại (private) |
| `CanHeal` | `!isDead && currentHP < maxHP` — dùng để chặn dùng thuốc khi đầy máu |
| `TakeDamage(float)` | Áp dụng giảm sát thương theo `PlayerStats.GetDamageReductionRatio()`, trừ máu, cập nhật UI, gọi `Die()` nếu về 0 |
| `Heal(float)` | Hồi máu, cập nhật UI |
| `SyncMaxHealth()` | Gọi từ `PlayerLevelSystem.LevelUp()` để tăng maxHP khi lên cấp |

**Luồng chết:**
```
Die() → isDead = true → GameOverManager.Instance.ShowGameOver()
```

> [!NOTE]
> Trong `SampleScene`, `PlayerHealth`, `PlayerStats` và `PlayerLevelSystem` nằm trên GameObject gốc `Player`; `PlayerLevelSystem` lấy hai component còn lại từ cùng GameObject trong `Awake`.

### 5.2 UI HP

- `hpSlider` (Slider) và `hpText` (TextMeshProUGUI) được cập nhật bởi `UpdateHPUI()` mỗi khi HP thay đổi.
- `PlayerProfileUI.Update()` cũng đọc `playerHealth.CurrentHealth` / `MaxHealth` để vẽ lại HP slider trong panel Profile.

---

## 6. Stamina

### PlayerStamina — [`PlayerStamina.cs`](Assets/Scripts/PlayerStamina.cs)

| Thuộc tính | Giá trị mặc định | Mô tả |
|---|---|---|
| `maxStamina` | 100 | Stamina tối đa |
| `drainRate` | 20/s | Mức tiêu hao khi chạy |
| `regenRate` | 15/s | Mức hồi khi không chạy |
| `regenDelay` | 1s | Độ trễ trước khi bắt đầu hồi |

**Trạng thái kiệt sức (`isExhausted`):** Bật khi stamina về 0, chỉ tắt khi stamina phục hồi > 10% max. Ngăn sprint liên tục bằng cách nhả-ấn nhanh.

`UpdateStamina(isMoving, sprintRequested)` → trả về `bool canSprint`, được gọi từ `PlayerController.Update()`.

---

## 7. Chỉ số và cấp độ

### 7.1 PlayerStats — [`PlayerStats.cs`](Assets/Scripts/PlayerStats.cs)

| Hàm | Mô tả |
|---|---|
| `AddBaseStatsOnLevelUp(hp, dmg, def, agi)` | Cộng vào base stats khi lên cấp |
| `TryEquipItem(ItemData, out ItemData)` | Kiểm tra `requiredLevel`, gán trang bị theo `EquipmentType` slot (`Helmet`, `Armor`, `Pants`, `Boots`, `Accessories`), trả về đồ cũ nếu có, gọi `RecalculateStats()` và `PlayerHealth.SyncMaxHealth()` |
| `UnequipSlot(EquipmentType)` | Tháo trang bị ở slot chỉ định, tính lại chỉ số và đồng bộ `maxHP` |
| `GetEquippedItem(EquipmentType)` | Lấy `ItemData` đang mặc ở slot tương ứng |
| `RecalculateStats()` | Tổng hợp `base*` + tổng bonus từ tất cả trang bị đang mặc (`equippedItems`) → `current*` |
| `GetDamageReductionRatio()` | Công thức giảm sát thương theo `currentDefense`: `def / (def + 100)`, giới hạn tối đa `maxDamageReduction` (mặc định `0.75` = 75%) |
| `GetMoveSpeedMultiplier()` | Hệ số tốc độ từ `currentAgility`: mốc chuẩn `10 = 1.0x`, mỗi điểm vượt thêm `+1.5%`, giới hạn tối đa `maxMoveSpeedMultiplier` (mặc định `1.6x`) |

### 7.2 PlayerLevelSystem — [`PlayerLevelSystem.cs`](Assets/Scripts/PlayerLevelSystem.cs)

**Singleton** (`PlayerLevelSystem.Instance`).

| Thông số | Mô tả |
|---|---|
| `expToNextLevel` | Ban đầu 100, tăng × 1.2 mỗi lần lên cấp |
| Mỗi lần lên cấp | +20 maxHP, +5 Damage, +2 Defense, +2 Agility |

**Nguồn EXP:** `ZombieAI.Die()` → `PlayerLevelSystem.Instance.AddExp(expReward)`.

Phần thưởng EXP theo cấp zombie:
| Zombie | EXP |
|---|---|
| Normal | 20 |
| Medium | 50 |
| Boss | 200 |

### 7.3 PlayerProfileUI — [`PlayerProfileUI.cs`](Assets/Scripts/PlayerProfileUI.cs)

Cập nhật realtime trong `Update()`: tên, level, Damage, Defense, Agility (gốc + bonus), HP slider/text, EXP slider/text.

---

## 8. Inventory và sử dụng vật phẩm

### InventoryManager — [`InventoryManager.cs`](Assets/Scripts/InventoryManager.cs)

**Cấu trúc dữ liệu:** `List<InventorySlot>` (35 ô mặc định), mỗi slot gồm `ItemData` + `count`.

| Chức năng | Hàm | Ghi chú |
|---|---|---|
| Thêm vào kho | `AddItem(ItemData, int)` | Stack theo `ItemData.maxStack`; trả về false nếu đầy |
| Chọn slot | `OnSelectSlot(int)` | Hiển thị tên, mô tả, số lượng |
| Dùng/trang bị | `OnUseItemButtonClicked()` | Vũ khí chuyển cho `WeaponSwitcher`; quần áo/mũ/giày (`ItemType.Equipment`) chuyển cho `EquipEquipmentFromInventory()` để mặc theo slot và hoán đổi đồ cũ về túi; vật phẩm tiêu hao gọi `ApplyItemEffect()` |
| Đạn dự trữ | `GetAmmoCount()` / `RemoveAmmo()` | Đếm theo `AmmoType`; khi reload ưu tiên item đạn đã cấu hình |
| Kéo thả | `IBeginDrag/IDrag/IEndDragHandler` | Đổi vị trí hoặc gộp stack |
| Vứt ra thế giới | `DropItemToWorld(int)` | Tạo prefab WorldItem; đạn → 1 object tổng; vật phẩm khác → N object (N = count) |
| Nhặt bằng Raycast | Qua `PlayerInteraction` → `AddItem()` | Chính sách nhặt chính hiện tại |

**Lưu ý về dùng và hoán đổi vũ khí:**
- Khi trang bị vũ khí từ Inventory (`EquipWeaponFromInventory`), quy trình hoán đổi được thực hiện **atomic**: ô túi đồ được tạm thời dọn chỗ TRƯỚC khi gọi `WeaponSwitcher`, đảm bảo rằng dù túi đồ đang đầy 35/35 thì vũ khí cũ vẫn luôn có chỗ trống để trở về túi an toàn, nếu trang bị thất bại sẽ tự động hoàn tác (chống hoàn toàn lỗi mất đồ).
- `WeaponSwitcher` phân tách riêng danh sách `weapons` (tối đa 3 slot thực tế của Player) và `templateWeapons` (toàn bộ các mẫu vũ khí trong scene). Các mẫu template gốc không bao giờ bị hủy bởi `Destroy` mà chỉ ẩn đi làm khuôn nhân bản, giữ trọn vẹn vị trí tay cầm, scale, và Animator Controller.
- Khi tháo súng/dao, `WeaponController.GetSourceItemData()` bóc tách tên chuẩn mực (loại bỏ clone/GUID mà không cắt cụt tiền tố `SM_` / `SSG_`), đảm bảo mọi vũ khí cận chiến hay súng quân sự đều trả về đúng `ItemData`.
- Hệ thống đạn phân định rõ rệt: `SM_Chuck_Pistol_Box_9.19` (`PistolAmmo`, 9x19mm) cho súng ngắn; `Rifle_Ammo_5.56` (`RifleAmmo`, 5.56mm) cho súng trường/tiểu liên; `12G_low` (`ShotgunAmmo`) cho `Bennelli_M4`; và `Ammo_9x39mm_SPP` (`SniperAmmo`) cho `M107`. Mỗi loại tự cộng dồn độc lập trong kho.
- Khi mặc trang bị bảo hộ (Mũ, Áo, Quần, Giày, Phụ kiện) qua nút **Trang bị**, `InventoryManager.EquipEquipmentFromInventory()` thực hiện hoán đổi **atomic** với `PlayerStats.TryEquipItem()` (tương tự vũ khí để không mất đồ khi túi đầy 35/35), đồng thời cập nhật `PlayerProfileUI` (`Defense`, `Agility`), giảm sát thương nhận từ zombie (`PlayerHealth.TakeDamage`) và tăng tốc độ di chuyển (`PlayerController`).

---

## 9. Luồng đầy đủ Player trong một vòng lặp gameplay

```mermaid
flowchart TD
    A[Player Input] --> B[PlayerController\ndi chuyển / sprint / nhảy / trọng lực]
    A --> C[FPSCamere\nnhìn / xoay]
    A --> D[WeaponController\nbắn / reload]
    A --> E[PlayerInteraction\nnhặt vật phẩm E]

    B --> F[PlayerStamina\ntiêu hao / hồi]
    F --> B

    D --> G[ZombieAI.TakeDamage]
    G --> H{Zombie chết?}
    H -->|Có| I[PlayerLevelSystem\n+EXP]
    H -->|Có| J[ZombieAI.DropLoot\nWorldItem xuất hiện]
    I --> K{Lên cấp?}
    K -->|Có| L[PlayerStats\n+base stats]
    L --> M[PlayerHealth\nSyncMaxHealth]

    E --> N[InventoryManager\nAddItem]
    J -.->|Nhặt qua Raycast| E

    O[ZombieAI.TryAttack] --> P[PlayerHealth\nTakeDamage]
    P --> Q{HP = 0?}
    Q -->|Có| R[GameOverManager\nShowGameOver]

    N --> S[InventoryManager\nApplyItemEffect\ndùng thuốc]
    S --> M2[PlayerHealth.Heal]

    N -.->|Đạn dự trữ| T[InventoryManager\nGetAmmoCount / RemoveAmmo]
    T -->|Reload| D
    D --> U[WeaponHUD\nđạn / tên / trạng thái]
    V[InventoryManager\nTrang bị súng] --> W[WeaponSwitcher\nslot / level gate]
    W --> D

    B -.->|IsRunning| D
    B -.->|IsWalking/IsRunning| D
```

---

## 10. Phần mở rộng vũ khí chưa triển khai

### Tình trạng vũ khí cận chiến

4 `ItemData` asset cận chiến **đã tồn tại** trong `Assets/Items/`:

| Asset | Level yêu cầu | damageBonus | ammoType | Prefab |
|---|---|---|---|---|
| `SM_Camping_Knife.asset` | 1 | +10 | None | `Assets/Prefab/SM_Camping_Knife.prefab` |
| `SM_Camping_Axe.asset` | 2 | +30 | None | `Assets/Prefab/SM_Camping_Axe.prefab` |
| `SM_Hammer.asset` | — | — | None | `Assets/Prefab/SM_Hammer.prefab` |
| `SM_Sledgehammer.asset` | — | — | None | `Assets/Prefab/SM_Sledgehammer.prefab` |

> [!NOTE]
> `InventoryManager.IsWeaponItem()` đã nhận diện đúng các item này (`equipmentType == Weapon`) → nút **Trang bị** hiển thị. Tuy nhiên `WeaponSwitcher.FindTemplateWeapon()` cần tìm thấy một `WeaponController` hoặc `MeleeController` tương ứng; nếu không có, việc trang bị sẽ thất bại.

**Tiến độ triển khai vũ khí cận chiến:**
- ✅ `MeleeController.cs`: Đã xây dựng hoàn tất, kế thừa `WeaponController`, quét va chạm đa tầng (`SphereCast` + `OverlapSphere` dự phòng), xử lý damage lên `ZombieAI` và `Target`, kết nối bonus damage từ `PlayerStats`, phát âm thanh chém gió / trúng đòn và hiệu ứng hạt.
- ✅ Khắc phục lỗi kẹt Animation: Bổ sung `ResolveAnimator()` linh hoạt, cưỡng chế kích hoạt `animator.Play("Attack", 0, 0f)` song song với Trigger, và tích hợp cơ chế chém vật lý bổ trợ (`procedural swing`) mượt mà giúp vũ khí luôn vung chém rõ ràng ngay cả khi clip animation chưa set đầy đủ bone rig.
- ✅ Cấu hình `WeaponData`: Đã tạo 5 asset cấu hình trong `Assets/Resources/Weapons/` (`WeaponData_SM_Camping_Knife`, `WeaponData_SM_Camping_Axe`, `WeaponData_SM_Hammer`, `WeaponData_SM_Sledgehammer`, `WeaponData_Pan`).
- ✅ Animator Controllers riêng biệt: Đã tạo 5 bộ Animator Controller độc lập trong `Assets/Animations/Weapons/` (`Knife`, `Axe`, `Hammer`, `Sledgehammer`, `Pan`) với đầy đủ các parameter `Attack` (trigger), `Walk` (bool), `Run` (bool) và state transitions chuẩn.
- ✅ Tự động trang bị & Auto-load: `WeaponSwitcher` tự động nhận diện vũ khí cận chiến, gắn `MeleeController`, add `Animator` và load đúng `*.controller` tương ứng khi trang bị từ Inventory.
- ✅ `WeaponHUD`: Hiển thị "MELEE" và ẩn trạng thái đạn/reload.

### Các hạng mục khác chưa triển khai

- HUD hiện chưa có crosshair thích ứng hoặc thanh hiển thị toàn bộ slot vũ khí.
- `PlayerStats.damageBonus` từ item trang bị (bao gồm vũ khí cận chiến) chưa được kết nối vào bất kỳ cơ chế damage nào; sát thương súng hiện lấy từ `WeaponData` hoặc giá trị fallback Inspector.

---

## 11. Các hằng số và điểm tham chiếu quan trọng

| Hằng số / Giá trị | Vị trí | Giá trị hiện tại |
|---|---|---|
| Tốc độ đi bộ | `PlayerController.walkSpeed` | Inspector (mặc định 5) |
| Tốc độ chạy | `PlayerController.runSpeed` | Inspector (mặc định 8) |
| Trọng lực (Gravity) | `PlayerController.gravity` | -15 m/s² |
| Độ cao nhảy (Jump) | `PlayerController.jumpHeight` | 1.2m |
| Lực bám đất (Grounded) | `PlayerController.groundedGravity` | -2 m/s |
| HP ban đầu | `PlayerStats.baseMaxHp` | 100 |
| Damage gốc | `PlayerStats.baseDamage` | 10 |
| Defense gốc | `PlayerStats.baseDefense` | 5 |
| Agility gốc | `PlayerStats.baseAgility` | 10 |
| Stamina tối đa | `PlayerStamina.maxStamina` | 100 |
| Coin ban đầu | `PlayerStats.coins` | 1000 |
| EXP để lên cấp đầu | `PlayerLevelSystem.expToNextLevel` | 100 |
| Hệ số EXP per level | `PlayerLevelSystem.LevelUp()` | × 1.2 |
| Tầm nhặt vật phẩm | `PlayerInteraction.interactDistance` | 3m |
| Số ô inventory | `InventoryManager.totalSlots` | 35 |

---

## 12. Phạm vi tài liệu này

Tài liệu được tổng hợp từ các file C# chính liên quan đến Player:
[`PlayerController`](Assets/Scripts/PlayerController.cs) · [`FPSCamere`](Assets/Scripts/FPSCamere.cs) · [`PlayerHealth`](Assets/Scripts/PlayerHealth.cs) · [`PlayerStats`](Assets/Scripts/PlayerStats.cs) · [`PlayerLevelSystem`](Assets/Scripts/PlayerLevelSystem.cs) · [`PlayerStamina`](Assets/Scripts/PlayerStamina.cs) · [`PlayerInteraction`](Assets/Scripts/PlayerInteraction.cs) · [`WeaponController`](Assets/Scripts/WeaponController.cs) · [`InventoryManager`](Assets/Scripts/InventoryManager.cs) · [`WorldItem`](Assets/Scripts/WorldItem.cs)
· [`WeaponData`](Assets/Scripts/WeaponData.cs) · [`WeaponSwitcher`](Assets/Scripts/WeaponSwitcher.cs) · [`WeaponHUD`](Assets/Scripts/WeaponHUD.cs)

Chưa xác minh cấu hình Animator, Inspector assignment và NavMesh trong Unity Editor.

---

## 13. Hệ thống Tiến trình, Nhiệm vụ, Bản đồ & Kết thúc Game (Lv 1 → Lv 50+)

* **[`GameProgressManager.cs`](Assets/Scripts/GameProgressManager.cs):** Singleton `DontDestroyOnLoad` lưu trữ và khôi phục toàn bộ trạng thái Player xuyên suốt các Scene (`Level/EXP`, `Coins`, `BaseStats`, `HP`, `Inventory`, trang bị bảo hộ, 4 slot vũ khí, danh sách Map đã khám phá, 5 Chìa Khóa, số zombie đã diệt).
* **[`WorldMapManager.cs`](Assets/Scripts/WorldMapManager.cs) & [`MapUI.cs`](Assets/Scripts/MapUI.cs):**
  * Quản lý Ngôi Nhà Trú Ẩn cố định + **10 Map khám phá** mở khóa mỗi **5 Level** (`Lv 5` → `Lv 50`), với Map 10 yêu cầu thêm đủ 4 Chìa Khóa trước đó.
  * Thêm nút **`BẢN ĐỒ [M]`** trên HUD Gameplay, hiển thị trạng thái *Khóa (Lv yêu cầu)*, *Chưa khám phá (`!` vàng)*, *Đã khám phá*, popup xác nhận di chuyển và banner thông báo khi khám phá khu vực mới.
  * [`ExtractionPoint.cs`](Assets/Scripts/ExtractionPoint.cs): Điểm rút lui `[E]` ở cuối Map để quay về Ngôi Nhà.
* **[`QuestManager.cs`](Assets/Scripts/QuestManager.cs) & [`QuestUI.cs`](Assets/Scripts/QuestUI.cs):**
  * Chuỗi **10 Episode** dẫn dắt từ Lv 1 đến Endgame (kèm nhiệm vụ phụ săn 10 Zombie lặp lại), tự động theo dõi sự kiện diệt Zombie (`ZombieAI.OnAnyZombieDied`), lên cấp, mặc trang bị, khám phá Map và nhặt Chìa Khóa.
  * Thêm nút **`NHIỆM VỤ [J]`** trên HUD Gameplay có chấm đỏ `!` khi có nhiệm vụ sẵn sàng nhận thưởng.
* **[`EscapeKeyPickup.cs`](Assets/Scripts/EscapeKeyPickup.cs), [`EscapePoint.cs`](Assets/Scripts/EscapePoint.cs) & [`VictoryUI.cs`](Assets/Scripts/VictoryUI.cs):**
  * Hỗ trợ 5 Chìa Khóa thoát hiểm (`key_alpha`, `key_beta`, `key_gamma`, `key_master`, `key_ignition`) và điểm thoát hiểm tại Map 10 (Lv 50 + 5 Keys) để kích hoạt màn hình **VICTORY / ENDING**.
