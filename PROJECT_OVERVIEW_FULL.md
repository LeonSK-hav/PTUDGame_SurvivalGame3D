# TONG QUAN FULL DU AN SURVIVAL GAME 3D

**Ten du an:** Survival Game 3D  
**Engine:** Unity 2023.2.22f1  
**Loai du an:** Single-player 3D survival / action / zombie survival  
**Ngay tao tai lieu:** 16/12/2026  
**Phat trien chinh:** C#, Unity, UnityEngine, Input System, NavMesh, URP/HDRP asset support  
**Trang thai:** Prototype/vertical slice dang hoan thien, co full gameplay loop tu nha base den 10 ban do va ket thuc.

> Tai lieu nay la ban tong hop toan dien cho muc dich bao cao va nghien cuu. Noi dung duoc kiem chieu truc tiep voi source trong thu muc `Assets/Scripts`, cac Scene, ScriptableObject va Build Settings hien tai.

---

## I. TOM LUOC TONG THE

Survival Game 3D la mot tuong tac sinh ton mot nguoi choi dat trong the gioi sau thien tai bang zombie. Nguoi choi xuat phat tai mot ngoi nha tru an, thu thap vat pham, su dung kho do, trang bi vu khi va giap, tham gia cac ban do ngoai troi, gianh kinh nghiem, tang cap, giai cac nhiem vu, thu thap 5 chia khoa va cuoi cung den Bay dap heli tai Map 10 de thoat.

Gameplay loop cot loi la:

```text
Nha tru an
  -> Thu thap / mua / trang bi
  -> Mo Ban do (M)
  -> Di den map theo Level va chia khoa
  -> Tim cuoc/chien dau zombie
  -> Nhan EXP, coin, item va chia khoa
  -> Quay ve Nha
  -> Doi cua hang, sua sang kho do, ngu
  -> Mo khoa map thu nhan do va Boss
  -> Dat Lv.50 + 5 chia khoa
  -> Thoat tai Map 10
```

Du an co 10 map mo rong va Nha, 3 cap Zombie, 10 episode nhiem vu chinh, he thong EXP/Level toi Lv.50, kho do 35 o, cua hang mua-ban ngau nhien theo ngay, 4 slot vu khi, 4 loai dan, trang bi mũ/ao/quần/giày/phụ kiện, he thong ngay-dem, ngu tai giuong, quay ve nha bang Extraction Point, Game Over va Victory ending.

---

## II. BAC HOAT DONG VA KIEN TRUC TOAN DU AN

### 1. Lop Engine/Runtime

Unity dung de quan ly:

- Vong doi MonoBehaviour.
- Load/unload Scene.
- CharacterController va Rigidbody.
- Animation Controller va Animation Event.
- NavMeshAgent va NavMesh.
- Raycast, SphereCast va Physics collision.
- New Input System.
- TextMeshPro.
- Particle system, audio, video va Lighting.

### 2. Lop du lieu

Du an su dung ca du lieu Inspector cung va du lieu runtime:

- `ItemData`: ScriptableObject mo ta vat pham.
- `WeaponData`: ScriptableObject mo ta vu khi.
- `QuestData` / `QuestObjective`: du lieu nhiem vu.
- `MapLocationData`: ScriptableObject mo ta mot dia diem.
- `ZombieSkinDatabase`: mau ngoai hinh va zombie dong vat.
- `Map248AssetCatalog`: catalog prefab va environment cho Map 2/4/8.

### 3. Lop gameplay

Lua hinh:

- Player movement va camera.
- Combat.
- Health/stamina/level/stats.
- Inventory/shop/equipment.
- Quest/map/progress.
- Zombie/spawning/drops.
- Day-night/sleep/fence.
- UI/audio/scene transitions.

### 4. Lop persistent state

`GameProgressManager` la vung duy truyen bo nho giua Scene. Singleton nay dung DontDestroyOnLoad va luu:

- Level va EXP.
- Coin.
- HP hien tai.
- Base stats.
- Trang bi.
- Kho do.
- 4 slot vu khi.
- Slot vu khi dang chon.
- Map da tham.
- Chia khoa da thu thap.
- Trang thai Boss key da danh bai.
- Trang thai Spawn Zombie theo tung scene.
- Thu tu Episode nhiem vu va progress nhiem vu.

### 5. Lop UI

UI duoc chia thanh cac manager va panel rieng:

- `UIManager`: mo/dong UI va khoa input gameplay.
- `MapUI`: ban do va navigation.
- `QuestUI`: nhiem vu va thuong.
- `InventoryManager`: kho do.
- `ShopManager` / `ShopUIManager`: mua-ban.
- `PlayerProfileUI`.
- `WeaponHUD` / `WeaponSlotWheelUI`.
- `GameOverManager`.
- `VictoryUI`.
- `AudioManager` / `VolumeSettings`.

---

## III. THONG TIN KI THUAT DU AN

| Muc | Hien trang |
|---|---|
| Unity | 2023.2.22f1 |
| Ngon ngu | C# |
| Render pipeline | Cac asset URP va HDRP co trong du an; cai dat scene thuc te can kiem tra trong Inspector |
| Input | `InputSystem_Actions.inputactions` va Unity New Input System |
| AI | NavMeshAgent |
| UI | TextMeshPro va Unity UI |
| Luu Scene zombie | In-memory dictionary trong `GameProgressManager`, khong phai save file/PersistentDataPath |
| Build Scene | 12 scene chinh trong EditorBuildSettings |
| Scene tong quát | 17 Unity scene trong asset tree |
| Script C# trong Assets/Scripts | 65 file |
| Prefab trong Assets | 1736 file |
| ItemData trong Assets/Items | 76 asset |

---

## IV. CAU TRUC THU MUC CODE

### 1. Thu muc Scripts

#### He thong Player

- `PlayerController.cs`
- `PlayerHealth.cs`
- `PlayerStats.cs`
- `PlayerStamina.cs`
- `PlayerLevelSystem.cs`
- `PlayerProfileUI.cs`
- `FPSCamere.cs`
- `PlayerInteraction.cs`
- `PlayerInputs.cs`

#### He thong vu khi va chien dau

- `WeaponController.cs`
- `MeleeController.cs`
- `WeaponData.cs`
- `WeaponSwitcher.cs`
- `WeaponHUD.cs`
- `WeaponSlotWheelUI.cs`

#### Kho do/vat pham

- `ItemData.cs`
- `ItemGenerator.cs`
- `ItemSlot.cs`
- `InventoryManager.cs`
- `WorldItem.cs`
- `SelectionManager.cs`

#### Mua-ban

- `ShopManager.cs`
- `ShopUIManager.cs`

#### Zombie

- `ZombieAI.cs`
- `ZombieWaveSpawner.cs`
- `ZombieSkinDatabase.cs`

#### Nhiem vu va map

- `QuestData.cs`
- `QuestManager.cs`
- `QuestUI.cs`
- `MapLocationData.cs`
- `WorldMapManager.cs`
- `MapUI.cs`

#### Progress va scene

- `GameProgressManager.cs`
- `SceneController.cs`
- `ExtractionPoint.cs`
- `EscapePoint.cs`
- `EscapeKeyPickup.cs`

#### Ngay dem va ngu

- Script cycle nam ngoai `Assets/Scripts`: `Assets/Procedural Skybox 2.0 Lite/Materials/DayAndNightCycle.cs`
- `Assets/Scripts/Interaction/BedInteraction.cs`
- `Assets/Scripts/Structures/FenceHealth.cs`

#### UI, am thanh va hieu ung

- `UIManager.cs`
- `AudioManager.cs`
- `VolumeSettings.cs`
- `UIEffectPulsing.cs`
- `ButtonImageChanger.cs`
- `ButtonTextColorChanger.cs`

#### Vat the va mo truong

- `EnvironmentCollisionSetup.cs`
- `DestructibleObject.cs`
- `ObjectHealthBar.cs`
- `ObjectHealthBarManager.cs`
- `LadderClimb.cs`
- `CardDoorController.cs`
- `InteractableObject.cs`
- `Target.cs`

#### Utility va Editor

- `Assets/Scripts/Editor/MapSceneGenerator.cs`
- `Assets/Scripts/Editor/CardKeyAssetGenerator.cs`
- `PrefabToIconGenerator.cs`
- `PantsIconAndPhysicsGenerator.cs`
- `ShoeIconAndPhysicsGenerator.cs`
- `CartridgeIconAndPhysicsGenerator.cs`
- `TestAddItem.cs`
- `InputDebugger.cs`
- `InputManager.cs`

### 2. Build settings

`ProjectSettings/EditorBuildSettings.asset` xac dinh cac scene co the duoc `SceneManager.LoadScene`:

1. `StartScene`
2. `SampleScene`
3. `Map01_Outskirts`
4. `Map02_GasStation`
5. `Map03_Police`
6. `Map04_Suburbs`
7. `Map05_Hospital`
8. `Map06_Military`
9. `Map07_PowerPlant`
10. `Map08_Industrial`
11. `Map09_Border`
12. `Map10_Helipad`

Scene `Map10_Helipad_Ending` co trong Assets nhung khong nam trong danh sach Build Settings hien tai. Cac scene test, scene huong dan va scene cat cuon khong phai la build chinh neu khong duoc dua vao Build Settings.

---

## V. LO TRINH NGUOI CHOI VA CAC MAN CHOI

### 1. StartScene

Day la menu bat dau cua game:

- Bat dau tro choi.
- Hinh anh/Canvas menu.
- Load len nha/trang hien tai.
- Nut thoat.

He thong Scene Controller quan ly load scene va reload. Unity scene co the reset lien quan den progress thong qua `GameProgressManager`.

### 2. Nha tru an

Nha tru an la home/base:

- Diem an toan so voi map ngoai.
- Co Inventory.
- Co Shop.
- Co giuong de ngu.
- Co Player profile.
- Co World Map.
- Co Quest UI.
- Co Time UI.
- Nguoi choi quay lai home sau moi lan tham do.

### 3. 10 map kham pha

He thong map nay gom 10 Scene, mo khoa lan luot theo:

- Level.
- Chia khoa tu map truoc.
- Trang thai kham pha.

Bang map tong quat:

| Map | Scene | Ten | Level mo khoa | Chia khoa yeu cau |
|---|---|---|---:|---|
| 1 | Map01_Outskirts | Rung Ngoai O | 5 | Khong |
| 2 | Map02_GasStation | Tram Xang Hoang | 10 | Khong |
| 3 | Map03_Police | Don Canh Sat Cu | 15 | `key_alpha` sau khi hoan thanh |
| 4 | Map04_Suburbs | Khu Dan Cu Tan | 20 | Khong |
| 5 | Map05_Hospital | Benh Vien Da Chien | 25 | `key_beta` sau khi hoan thanh |
| 6 | Map06_Military | Kho Quan Su | 30 | Khong |
| 7 | Map07_PowerPlant | Nha May Dien | 35 | `key_gamma` sau khi hoan thanh |
| 8 | Map08_Industrial | Khu Cong Nghiep | 40 | Khong |
| 9 | Map09_Border | Tram Bien Gioi | 45 | `key_master` sau khi hoan thanh |
| 10 | Map10_Helipad | Bai Dap Di Tan | 50 | 4 chia khoa Alpha/Beta/Gamma/Master |

Map la `MapLocationData` runtime. Cac diem mo ban do co vi tri 2D rieng cho UI va mo ta gameplay rieng.

### 4. Vi tri route ve nha

Moi map co `ExtractionPoint` cho phep nhan [E] va quay ve nha:

- Nguoi choi phai nam trong ban kinh tuong tac.
- Capture progress truoc khi load scene.
- Neu map hien tai khong phai nha, nang gio trong game them 3 gio.
- Ban do hien thi banner dat den.

### 5. Victory

Tai Map 10, `EscapePoint` yeu cau:

- Level >= 50.
- Co 5 chia khoa trong Inventory hoac da duoc GameProgressManager ghi nhan.

Neu du dieu kien:

- Hien video ket thuc neu co `endingVideo`.
- Sau video hien bang tong ket.
- Thong ke Level, tong zombie da diet, so map da tham va so chia khoa.
- Co the Play Again hoac ve Main Menu.

---

## VI. HE THONG NGUOI CHOI

### 1. Di chuyen

`PlayerController` quan ly:

- Di bo.
- Chay nhanh.
- Nhay.
- Trong luc.
- Bam dat tren dia hinh doc.
- Leo thang.
- Am thanh buoc chan.
- Day vat co Rigidbody va maxPushSpeed.

Thong so mac dinh:

| Thong so | Gia tri mac dinh |
|---|---:|
| Walk speed | 5 m/s |
| Run speed | 8 m/s |
| Gravity | -15 m/s2 |
| Jump height | 1.2 m |
| Grounded gravity | -2 |
| Terminal velocity | -30 |

Player bi khoa gameplay khi UI dang mo, con tro hien hoac thao tac khong o trang thai gameplay.

### 2. Camera va aim

`FPSCamere` la camera camera goc nhin thu nhat. Mouse dieu khien yaw/pitch va hien thi crosshair ngu can cho combat.

Raycast shoot xuat phat tu camera va danh gia theo `shootingMask`.

### 3. Health

`PlayerHealth` luu:

- `currentHP`.
- `maxHP`.
- `isDead`.

Khi nhan sat thuong:

```text
FinalDamage = IncomingDamage * (1 - DamageReduction)
```

`DamageReduction = Defense / (Defense + 100)`, gioi han 75% o cau hinh hien tai.

Khi HP <= 0:

- Goi `GameOverManager.ShowGameOver()`.
- Dung thoi gian.
- Hien con tro va panel Game Over.
- Cho Restart/Main Menu/Quit.

### 4. Stamina

`PlayerStamina` dieu khien:

- 100 stamina mac dinh.
- Tieu hao sprint 20/s.
- Hoi 15/s sau 1 giay ngung sprint.
- Khong cho sprint neu stamina khong du.

Ly tuong:

- Sprint lien tuc khoang 5 giay tu full.
- Hoi tu 0 khoang 6.67 giay cong delay.

### 5. Level va EXP

`PlayerLevelSystem`:

- Level 1 den 50.
- EXP bat dau 0.
- EXP yeu cau Level hien tai duoc tinh:

```text
GetExpRequiredForLevel(level) =
100 + 35 * (level - 1) + 2 * (level - 1)^2
```

Moi cap:

| Bonus | Gia tri |
|---|---:|
| HP toi da | +20 |
| Damage | +5 |
| Defense | +2 |
| Agility | +2 |

HP hien tai tang cung luong HP max tang, khong hoi day.

### 6. Stats va trang bi

`PlayerStats` co:

- Base HP.
- Base Damage.
- Base Defense.
- Base Agility.
- Coin.
- Ten nguoi choi.
- Trang bi dang gan vao tung EquipmentType.

Bonus trang bi duoc cong len:

- HP: `healAmount`.
- Damage: `damageBonus`.
- Defense: `defenseBonus`.
- Agility: `agilityBonus`.

Agility dieu khien toc do:

```text
moveMultiplier =
min(1.6, 1 + max(0, agility - 10) * 0.015)
```

Vi du:

- Agility 10: x1.00.
- Agility 18: x1.12.
- Agility 28: x1.27.
- Agility 48: x1.57.
- Tu Agility 50 tro len: cheo x1.60.

### 7. Danh thuc va can thiet

`LadderClimb` cho phep leo thang.

`BedInteraction` cho phep ngu vao ban dem:

- Chi ngu khi ban dem neu `requireNightToSleep`.
- Hien prompt khi nhin giuong.
- Cho mot-left-click hoac E.
- Fade ui va tien den sang som.
- Co kich ban canh giac hang rao neu he thong hang rao bat.

---

## VII. HE THONG CHIEN DAU

### 1. He thong vu khi chung

`WeaponController` hien thuc:

- Range.
- Fire rate.
- Damage.
- Magazine size.
- Reload duration.
- Shoot/reload sound.
- Muzzle flash.
- Animator state Aim/Aim Shoot/Idle/Walk/Run.

Tung vu khi co `WeaponData` Rieng.

### 2. Cac loai vu khi

`WeaponData.isMelee` quy dinh vu khi can chien.

Vu khi sung:

- Co AmmoType.
- Co magazine.
- Tieu hao dan.
- Reload tu Inventory.

Vu khi can chien:

- Khong dung ammo.
- Co attackDamage.
- Co attackRange.
- Co attackRadius.
- Co swingCooldown.
- Co hitDelay.
- Co the dung animation event.

### 3. Weapon slot

`WeaponSwitcher` co 4 slot co dinh:

| Slot | Chuc nang |
|---|---|
| 0 | Sung 1 |
| 1 | Sung 2 |
| 2 | Vu khi can chien |
| 3 | Unarmed |

Nguoi choi co the mo wheel slot va chon vu khi.

Du lieu duoc khong chua qua scene hoa boi `GameProgressManager` va `WeaponSwitcher` Restore.

### 4. Ban sung

Sung duoc xet:

- Next fire time theo fire rate.
- Reload state.
- Dan hien tai.
- Dan trong Inventory.
- Camera raycast.
- Mask va range.

Khi hit:

- Uu tien `ZombieAI.TakeDamage`.
- Target vat hai duoc xu ly `Target`.
- Destructible object co health rieng.

### 5. Cac loai Ammo

Enum:

- `PistolAmmo`
- `RifleAmmo`
- `ShotgunAmmo`
- `SniperAmmo`

Moi WeaponData lien ket den `ammoTypeItem` neu co hoac dung AmmoType truc tiep.

### 6. Melee

Melee:

- Quet va cham bang Sphere/collider.
- Day damage vao ZombieAI.
- Co hieu ung va am thanh swing/hit.
- Co cooldown va animation.

Bonus Level vao melee dang co loi logic can chu y:

- Melee tinh hieu so `currentDamage - baseDamage`.
- Level tang ca currentDamage va baseDamage cung 5, nen moi khi len level nhieu level thuong hien tai khong tang melee `attackDamage` neu khong co trang bi. Chi bonus Damage tu Item moi lam tang doan Difference nay.

---

## VIII. HE THONG ITEM VA INVENTORY

### 1. ItemType

`ItemData` co ba kieu:

- `Consumable`: do dung dung mot lan.
- `Permanent`: dung cu/vu khi.
- `Equipment`: trang bi.

### 2. EquipmentType

- `Weapon`
- `Helmet`
- `Armor`
- `Pants`
- `Boots`
- `Accessories`
- `None`

### 3. Thuoc tinh Item

Moi item co:

- Ten.
- Icon.
- Gia.
- Required level.
- World prefab.
- Heal amount.
- Damage bonus.
- Defense bonus.
- Agility bonus.
- Max stack.
- Key/trade flags.
- Ammo type.

### 4. Inventory

Inventory co:

- 35 o mac dinh.
- Them item.
- Stack item khong phai equipment.
- Equipment duoc xem nhu o rieng.
- Chon item.
- Xem name/usage/count.
- Dung item.
- Trang bi item.
- Thao trang bi.
- Keo tha giua cac o.
- Vut item ra map.

Inventory co khoang trong duoc tinh theo:

- Space trong stack giong item.
- O trong.

Neu du:

- Tra ve false.
- Khong nhat WorldItem.

### 5. World item

`WorldItem` hien thi vat pham tren map.

Quy trinh:

1. Spawn prefab.
2. Choi vat ly.
3. Sau 0.5 giay cho nhat.
4. Khi player nam trong khoang 5m, chuyen sang pull state.
5. PlayerInteraction nhan E va AddItem vao inventory.

Luu y: phan code chuyen vat ly ve player dang bi comment trong phien ban hien tai, vi vay PlayerInteraction van la chinh xac co the nhat khi Raycast trung vat pham va thuoc khoang.

### 6. Item init va test

Trong Unity Editor, `InventoryManager` co the tu dong them:

- M1911.
- 32 vien Pistol ammo.
- 5 qua tao.

Day la khoi test va chi chay trong dieu kien UNITY_EDITOR.

---

## IX. SHOP VA KINH TE

### 1. Dau cua hang

`ShopManager` quan ly:

- Danh sach ShopItem.
- Stock.
- Gia mua.
- Gia ban.
- So luong mua.
- Coin cua nguoi choi.

### 2. Shop mua

Cua hang mua co:

- List item ngau nhien.
- Khoa theo ngay (`lastGeneratedDay`).
- Reset moi ngay.
- Sap xep:
  1. Consumable.
  2. Equipment.
  3. Ammo.
  4. Unclassified.

Shop khong tu dong cap nhat moi khoang thoi gian khi map load lai neu cung ngay va instance van duy tri duoc.

### 3. Shop ban

Trong che do sell:

- Lay item hien co trong Inventory.
- Tinh gia mua/ban.
- Cho phep xac dinh so luong.
- Cong coin khi ban.

### 4. Coin

Nguon coin co:

- Bounty quest.
- Episode reward.
- Ban item.
- Duoc luu/restore qua `GameProgressManager`.

---

## X. HE THONG NHIEM VU

### 1. He thong episode

`QuestManager` quan ly 10 Episode main quest.

Loai muc tieu:

- `KillZombies`
- `ReachLevel`
- `VisitMap`
- `CollectKey`
- `EquipArmor`

Moi Episode co:

- Thu tu episode.
- Title.
- Story.
- Danh sach Objective.
- EXP reward.
- Coin reward.

### 2. 10 episode mac dinh

| Episode | Ten | Muc tieu chinh | Thuong |
|---:|---|---|---|
| 1 | Khoi Dau Sinh Ton | Diet 5 zombie | 150 EXP, 100 coin |
| 2 | Chuan Bi Hanh Trang | Len Lv.5, trang bi 1 mon | 200 EXP, 150 coin |
| 3 | Trinh Sat Ngoai O | Kham pha Map 1 | 300 EXP, 200 coin |
| 4 | Tiep Te Tram Xang | Len Lv.10, den Map 2 | 500 EXP, 300 coin |
| 5 | Chia khoa dau tien | Len Lv.15 va lay Alpha | 800 EXP, 450 coin |
| 6 | Tien vao benh vien | Len Lv.25 va lay Beta | 1500 EXP, 700 coin |
| 7 | Khoi phuc nguon dien | Len Lv.35 va lay Gamma | 2500 EXP, 1000 coin |
| 8 | Pha vong vay bien gioi | Len Lv.45 va lay Master | 4000 EXP, 1500 coin |
| 9 | Gio khac quyet dinh | Len Lv.50, vao Map 10 | 5000 EXP, 2000 coin |
| 10 | Thoat khoi dia nguc | Lay Ignition va thoat | Khong co reward |

### 3. Repeatable bounty

Ngoai Episode co nhiem vu san zombie lap lai:

- Target: 10 kills.
- Reward: 150 EXP.
- 80 coin.

Khi dat target:

- Bounty reset kill progress sau khi claim.
- Co the gan lai reward.

### 4. Retroactive progress

`QuestManager` dong bo lai progress khi load Scene:

- Level.
- Map visited.
- Key collected.
- Armor equipped.

Dieu nay giup check nhiem vu khong bi thiet vi event da xay ra truoc.

---

## XI. HE THONG NGAY-DEM

### 1. Chu ky

`DayAndNightCycle` dua tren thong so:

- Cycle duration mac dinh 120 giay neu duoc auto bootstrap.
- Start hour 7:00.
- Night 20:00-07:00.
- Hoang hon 17:00.
- Binh minh 04:00.

Mot ngay game co the ngan hon mot ngay thuc te.

### 2. Chuyet dong mat troi

He thong dieu khien:

- Sun rotation.
- Light intensity.
- Skybox zenith/horizon.
- Atmosphere thickness.
- Stars.

### 3. Warning

Sau 20:00:

- Hien/thoi text Warning.
- Mau dong ho chuyen sang red.
- Zombie co the nhan buff night chase.

### 4. Shared time

Thoi gian duoc luu static khi chuyen scene:

- Day count.
- Timer.
- Cycle duration.
- Start hour.
- Night/day/sunset/dawn settings.
- Skybox.

Day giup giao nhau giua Nha va cac map khong reset toan bo ngay moi khi vao scene moi.

### 5. Travel time

Khi quay ve nha tu map ngoai, `WorldMapManager` cong them 3 gio vao dong ho chung.

---

## XII. HE THONG ZOMBIE

### 1. 3 tier

Enum `ZombieType`:

| Tier | Vai tro |
|---|---|
| Normal | So luong lon, mau trung binh |
| Medium | Runner, chay nhanh, goi bầy |
| Boss | Mau cao, kho long, cuong no va goi horde |

Thong so presets tinh trong `ZombieAI`:

| Thong so | Normal | Medium | Boss |
|---|---:|---:|---:|
| Max HP | 100 | 180 | 600 |
| Damage | 10 | 18 | 35 |
| Wander speed | 1.6 | 2.2 | 2.4 |
| Run speed | 3.5 | 5.2 | 5.8 |
| Attack cooldown | 1.2 | 0.85 | 0.9 |
| Hit duration | 0.4 | 0.2 | 0.08 |
| Detection range | 15 | 22 | 30 |
| Lose target range | 25 | 32 | 45 |
| EXP | 20 | 50 | 200 |
| Scale | 1.0 | 1.15 | 1.7 |

### 2. Normal

- Di dao.
- Tuan tra.
- Phat hien nguoi choi.
- Trung tien va tan cong.
- Roi loot thong thuong.

### 3. Medium/Runner

- Chay nhanh hon.
- Co ten hieu `Runner`.
- Goi zombie lan can trong ban kinh `callHordeRadius`.
- Co phan `isAggroed`.

### 4. Boss

- Scale lon.
- Mau cao.
- Range tan cong lon hon.
- Khung khung khi bi ban.
- Co summon horde.
- Khi duoi 50% HP vao Enrage:
  - Run speed tang.
  - Damage tang.
  - Attack cooldown giam.
  - Tieu de thanh Cuong No.

### 5. AI behavior

Vong loop ZombieAI:

```text
Khong thay player
  -> Wander/Waît
  -> Tim vi tri hop le tren NavMesh
  -> Di den vi tri

Thay player trong detectionRange
  -> Aggro
  -> Cha? neu qua xa
  -> Repath theo khoang thoi gian
  -> Run ve player
  -> Neu trong attackDistance
     -> Dung
     -> Xoay mat
     -> Attack animation
     -> Attack cooldown

Mat target qua loseTargetRange
  -> Tro lai wander
```

Zombie co:

- Ground snapping.
- Terrain boundary clamp.
- House collision avoiding.
- NavMesh agent.
- Hit red flash.
- Health bar UI tren dau.
- Auto hide health bar.
- Night chase buff.
- Sleep freeze behavior.

### 6. Zombie health bar

Thanh mau:

- Tao ban sao rieng.
- Dat tren dau zombie.
- Chon UI canvas.
- An/ho? khi ra sau camera.
- Tieu de hien sau 2 giay dau.
- Thanh mau hien 3.5 giay sau last hit.

UI cam co chong loi `PlayerHealth` thuoc `Zombie_HP_Bar` de tranh ghi 100/100 nham len thanh.

### 7. Ground snapping

Zombie:

- Snap den ground khi spawn.
- Raycast ground lien tuc.
- Dieu chinh `baseOffset` lech theo Terrain.
- Constrain trong map bounds.
- Snap lai NavMesh neu agent Warp that bai.

### 8. Map boundary

He thong cache cac map bounds. Neu can:

- Clamp target.
- Clamp Wander.
- Tao boundaries tu Terrain/MapBoundaryWalls.
- Khong cho zombie thoat ngoai.

---

## XIII. HE THONG SPAWN ZOMBIE

### 1. Thanh phan spawner

`ZombieWaveSpawner`:

- Tim hoac tao 4 corner spawn points.
- Sinh zombie vao 4 goc.
- Sinh them zombie roam tren map.
- Sinh theo level va profile map.
- Sinh moi ngay.
- Sinh zombie animals.
- Luu/restore state.

### 2. Spawn profile theo map

Bang profile hien tai:

| Map | Normal/Medium/Boss | Corner Level | Roam khoi tao | Cap |
|---|---:|---:|---:|---:|
| Nha | Theo Level | 20-38 | 20 | 90 |
| Map 1 | 100/0/0 | 20-26 | 20 | 90 |
| Map 2 | 70/30/0 | 22-30 | 20 | 90 |
| Map 3 | 58/40/2 | 24-32 | 22 | 90 |
| Map 4 | 45/55/0 | 26-34 | 24 | 90 |
| Map 5 | 42/50/8 | 28-36 | 24 | 95 |
| Map 6 | 38/54/8 | 28-38 | 24 | 95 |
| Map 7 | 32/54/14 | 32-42 | 26 | 105 |
| Map 8 | 40/60/0 | 38-48 | 32 | 120 |
| Map 9 | 22/54/24 | 36-46 | 28 | 115 |
| Map 10 | 15/53/32 | 40-52 | 30 | 125 |

### 3. Cong thuc corner wave

```text
levelT = clamp((PlayerLevel - 1) / 49, 0, 1)
desired = round(lerp(minCornerWave, maxCornerWave, levelT))
spawn = min(desired, availableCap)
```

Muc spawn tao 4 diem canh goc va van co the bi giam neu cap da day.

### 4. Initial roam

Chi o wave khi vao map lan dau hoac restore co y dinh sinh roam:

- Tim vi tri tren map.
- Phai cach player.
- Phai o tren NavMesh.
- Phai con slot.

Wave ngay moi chi sinh corner, khong sinh them roam.

### 5. State scene zombie

Moi scene luu:

- `hasInitialized`
- `lastSpawnedDay`
- `aliveNormal`
- `aliveMedium`
- `aliveBoss`

Phuc hoi zombie khi quay lai scene bi phan tich chi tiet trong tai lieu `PHAN_TICH_CAN_BANG_SPAWN_ZOMBIE.md`.

### 6. Spawn Boss theo named boss

Mot so map co boss rieng:

- Map 3: Boss Cảnh Sát.
- Map 5: Boss Y Te.
- Map 7: Boss Ky Su.
- Map 9: Boss Chi Huy.
- Map 10: Boss Cuoi.

Boss co:

- Item chia khoa chac chan.
- Item phu tuy map.
- Max HP/damage/scale rieng.
- Horde radius rieng.
- Run speed rieng.

### 7. Zombie animals

Ngoai zombie nhan vat, spawner con co:

- Zombie animals.
- Meat drop pool.
- 1-3 meat moi con.
- Khong dung loot pool thong thuong.

---

## XIV. ITEM DROP

### 1. Slot luot loai

Moi Zombie khi chet co the mo 0-4 slot:

| Tier | 0 slot | 1 slot | 2 slot | 3 slot | 4 slot |
|---|---:|---:|---:|---:|---:|
| Normal | 40% | 45% | 15% | 0 | 0 |
| Medium | 10% | 40% | 35% | 15% | 0 |
| Boss | 0 | 5% | 30% | 35% | 30% |

### 2. Nhom vat pham

Pool duoc lay tu Scene hoac ItemData:

- Weapon.
- Equipment.
- Ammo.
- Consumable/Food.

Thuong le:

- Map 2 co ao/quan va shotgun ammo.
- Map 4 co mu/giay.
- Map 8 co heavy ammo/vu khi cao.
- Pool chan mot so map co the khong co equipment.

### 3. Weighted roll

Sau khi chon group, chon item theo gia:

- Normal: uu tien gia re voi `10000 / Price`.
- Medium: su dung can bac hai gia.
- Boss: uu tien item dat voi `Price^1.25`.

Ammo:

- Normal: 8-15 vien.
- Medium: 15-29 vien.
- Boss: 30-59 vien.
- Giai han boi `maxStack`.

### 4. Guaranteed boss item

`guaranteedBossDropItem` co the chac chan roi:

- Key Alpha.
- Key Beta.
- Key Gamma.
- Key Master.
- Key Ignition.

`secondaryBossDropItem` co the rơi vao map 9/10/other.

---

## XV. BAN DO VA DIEU HUONG

### 1. MapUI

Nhan M:

- Mo World Map.
- Khoa gameplay.
- Hien node map.
- Hien trang thai locked/unlocked.
- Xem ten/cap/chu so.
- Mo popup travel.

### 2. Die kien mo khoa

Map unlock neu:

- Player level du so.
- Day du requiredKeyIds.

Neu thieu:

- Map hien locked.
- Hien ly do.

### 3. Travel

Truoc khi travel:

- Capture progress.
- Cap nhat `currentMapId`.
- Neu quay ve nha thi cong 3 gio.
- Mark visited.
- Load scene neu kha dung.
- Hien banner.

---

## XVI. HE THONG TUONG TAC MOI TRUONG

### 1. InteractableObject

Co the moi tac giua:

- Raycast trung vat the.
- UI prompt.
- Event/toggle object.

### 2. CardDoorController

Cua ma:

- Doi card_security.
- Mo khoa cung item.
- Slide offset.
- Hien UI prompt.

### 3. EscapeKeyPickup

Key pickup:

- Gan keyId.
- Collect vao Progress.
- Collect vao Inventory neu co.
- Bien mat sau khi lay.
- Mark boss defeat.

### 4. ExtractionPoint

Cho quay ve nha tu map.

### 5. LadderClimb

Trigger:

- Bat IsClimbing khi nhan W.
- Ket thuc khi thoat trigger.

### 6. FenceHealth

Mau rao co the tat mac dinh:

- `disableFenceHealthSystem = true`.
- Neu bat, co health/destructible.
- Barricade tag.
- Warning sleep.
- Sleep night damage.
- Game Over neu rao bi pha.

### 7. DestructibleObject/ObjectHealthBar

Vat phan huy:

- Health.
- Heal.
- TakeDamage.
- OnHealthChanged.
- OnDied.
- Thanh mau the gioi.

---

## XVII. HE THONG UI

### 1. UIManager

UIManager quan ly:

- Open UI panels.
- Close UI panels.
- Khoa movement/combat.
- Con tro visible/locked.
- Tim object theo scene path.
- Pause menu.
- Notifications.

### 2. HUD player

HUD gom:

- HP bar.
- Level bar.
- Stamina.
- Coin.
- Ten player.
- Quest.
- Weapon slot.
- World map badge.
- Inventory indicator.

### 3. Pause menu

Co:

- Resume.
- Settings.
- Main menu.
- Quit neu duoc cau hinh.

### 4. Notification

Dung panel de hien:

- Item khong hop le.
- Inventory full.
- Ten khong hop le.
- Quest completed.
- Travel locked.

---

## XVIII. HE THONG AM THANH

`AudioManager` quan ly:

- Master volume.
- Effect volume.
- Play music.
- Pause/Resume music.
- Stop effect.
- Singleton.

Nguon audio:

- Footsteps.
- Jump.
- Landing.
- Weapon shoot/reload.
- Melee swing/hit.
- Zombie attack.
- Warning.
- Environment.

`VolumeSettings` lien ket slider giao dien va player volume.

---

## XIX. HE THONG ANIMATION

Du an dung nhieu Animator:

- Player.
- Gun.
- Melee.
- Zombie.
- Door.
- UI.

Zombie Animator can chu y:

- Trigger ten phai dung.
- Run bool.
- Speed float.
- Attack trigger.

Player weapon animator co cac state:

- Idle.
- Walk.
- Run.
- Aim.
- Aim Shoot.

Cutscene ending dung `VideoPlayer` va `RenderTexture`.

---

## XX. PERSISTENCE VA CHUYEN SCENE

### 1. DontDestroyOnLoad

Cac singleton duoc giu giua scene:

- `GameProgressManager`
- `WorldMapManager`
- `QuestManager`
- `VictoryUI`
- `MapUI`
- mot so UI manager runtime

### 2. Capture state

Truoc moi travel:

- Level/EXP.
- Coin.
- HP.
- Base stats.
- Inventory.
- Equipment.
- Weapon slots/bullets.
- Quest.

### 3. Restore state

Khi load scene moi:

- Spawn player va UI moi.
- PlayerLevel restore.
- PlayerStats restore.
- Inventory restore.
- Equipment restore.
- Weapons restore va setup.

### 4. Single scene mode

Game dung load scene `Single`, nen Object runtime cu bi huy khi scene moi load.

Zombie state duoc reconstruct tu:

- Alive normal/medium/boss count.
- Existing scene zombies.
- Scene saved date.

Day chung va zombie state la hai loai persistence khac nhau:

- Day dem la static shared state.
- Zombie state la count tai `GameProgressManager`.

---

## XXI. CAC SCENE VA TAI NGUYEN

### 1. Scene theo assets

17 scene duoc tim thay:

- 7 scene goc/test/small samples.
- 10 map + ending.
- 1 cutscene anim.

### 2. Categories tai nguyen

Thu muc Assets co nhieu gói environment:

- Abandoned Asylum.
- Modular House.
- Hospital Horror Pack.
- Gas Station.
- Police Station.
- Suburbs.
- Military.
- Industrial.
- Terrain Sample Assets.
- Low Poly Survival collection.
- Zombie/CatBorg packs.
- Gun packs.
- UI packages.

### 3. Prefabs chinh

Du an co:

- Player.
- Zombie.
- Zombie UI.
- Weapons.
- World item.
- Inventory screen.
- Shop screen.
- Quest UI.
- Map UI.
- Bed and sleep UI.
- Fence health UI.
- Houses.
- Terrain furniture.
- Map props.

---

## XXII. MO HINH DU LIEU CHU YEU

### 1. Player state

```text
PlayerStats
  baseMaxHp
  baseDamage
  baseDefense
  baseAgility
  currentMaxHp
  currentDamage
  currentDefense
  currentAgility
  coins
  equippedItems

PlayerLevel
  level
  currentExp
  expToNextLevel

PlayerHealth
  maxHP
  currentHP
  isDead
```

### 2. Inventory state

```text
InventorySlot
  ItemData itemData
  int count
```

List slots co 35 item.

### 3. Weapon state

```text
WeaponSlot
  ItemData itemData
  int currentBullets
  bool hasWeapon
```

4 slot.

### 4. Quest state

```text
QuestData
  episodeNumber
  title
  storyText
  objectives
  expReward
  coinReward

Objective
  objectiveId
  description
  type
  targetId
  targetCount
```

### 5. Map state

```text
MapLocationData
  mapId
  mapName
  isHome
  sceneName
  requiredLevel
  requiredKeyIds
  rewardKeyId
  lootTier
  mapPosition
  description
```

### 6. Zombie state

```text
ZombieAI
  zombieType
  maxHealth
  currentHealth
  damageAmount
  runSpeed
  wanderSpeed
  attackCooldown
  detectionRange
  loseTargetRange
  expReward
  guaranteedBossDropItem
  isZombieAnimal
```

---

## XXIII. LUONG SU KIEN CHINH

### 1. Khoi dong

```text
RuntimeInitialize
  -> Khoi tao static/singletons
  -> Auto ensure UI/manager
  -> Load/restore progress
  -> Khoi tao Player
  -> Khoi tao Inventory
  -> Khoi tao ZombieSpawner
  -> Khoi tao DayNight
```

### 2. Travel

```text
Player mo map M
  -> Chon map
  -> Check Level/Key
  -> Capture state
  -> Update currentMapId
  -> Load scene
  -> Restore state
  -> Spawn zombie
  -> Hien discovery banner
```

### 3. Combat

```text
Nhap attack
  -> Chon vu khi
  -> Kiem tra UI
  -> Kiem tra ammo/cooldown
  -> Raycast/melee sphere
  -> Giam health Zombie
  -> Hit flash/UI
  -> Kiem tra death
  -> Drop loot
  -> Cong EXP/kill progress
```

### 4. Zombie aggro

```text
Detect player
  -> Medium alert bầy
  -> Boss summon bầy
  -> NavMesh chase
  -> Attack khi trong range
  -> Lose target va wander
```

### 5. Sleep

```text
Player aim vao giuong
  -> E/click
  -> Check night
  -> Check fence
  -> Fade
  -> Advance day
  -> Spawn next day zombies
  -> Fade in
```

### 6. Victory

```text
Di den EscapePoint
  -> Check Lv.50
  -> Check 5 keys
  -> Play ending video
  -> Hien Victory
  -> Play again/main menu
```

---

## XXIV. CAC HE THONG PHAN CAP

### 1. Zombie tier theo level

- Nha lv1-7: 100% Normal.
- Nha lv8-19: Normal/Medium.
- Nha lv20-50: Normal/Medium/Boss.
- Map 1-10: ti le profile rieng, khong thay doi theo level trong phien ban hien tai.

### 2. Player level

Level mo:

- Map 1: 5.
- Map 2: 10.
- Map 3: 15.
- Map 4: 20.
- Map 5: 25.
- Map 6: 30.
- Map 7: 35.
- Map 8: 40.
- Map 9: 45.
- Map 10: 50.

### 3. Map item tier

`MapLocationData.lootTier` duoc dat 1-3:

- 1: map dau.
- 2: map trung.
- 3: map cuoi.

`Map248AssetCatalog` cung cap environment va loot cho Map 2/4/8.

---

## XXV. CAC VAN DE CAN LUU Y

### 1. WorldItem pull logic

Pull bay ve player dang bi comment, nen item khong tu dong bay. He thong khan do nhat phu thuoc vao `PlayerInteraction`.

### 2. Fence system

Mac dinh `disableFenceHealthSystem = true`, vay he thong rao dang khong kich hoat trong runtime neu Inspector khong thay doi.

### 3. Cap zombie

Cap thap nhat:

- Profile cap bi clamp voi `maxAliveZombies`.
- Mac dinh spawner la 50, nhung profile tinh cap thuc te toi thieu 90 hoac cao hon.

### 4. Key progress

Key duoc luu o:

- Inventory.
- `GameProgressManager`.

EscapePoint lay so lon hon hai nguon.

### 5. Scene persistence

Game khong co encrypted save file/PersistentDataPath. Tinh toi persistent chi trong mot phien Unity runtime. Quay lai after application close se reset trừ Player trong scene default va progress runtime.

### 6. Zombie state

Restore zombie:

- Khong restore exact vi tri, health hoac status.
- Chi restore approximate tier count.

### 7. Existing zombies

Khi vao Scene lan dau:

- Diversify existing zombies.
- Them wave moi.

Khi quay lai scene da luu:

- Restore count va clear scene regular.
- Khong restore exact ai state.

---

## XXVI. DANH GIA CHAT LUONG CODE

### 1. Diem manh

- Singleton manager ro rang.
- System duoc tach theo chuc nang.
- Su dung ScriptableObject cho du lieu.
- Co runtime auto-bootstrap.
- Co cross-scene progress.
- Co 10 map va gameplay loop hoan chinh.
- Co 3 tier zombie va loot scaling.
- Co editor tooling va catalog.

### 2. Diem co the cai thien

- Nhieu singleton va FindObject theo runtime.
- Mot so logic phu thuoc chuoi scene va ten scene.
- State zombie chi la count.
- Khong co save file persistent.
- Mot so hung bi disable mac dinh.
- Mot so code rat dai va full responsibility.
- Multi-scene UI va singleton co the co race condition.
- Nen tach Data/Service/Presentation layer.
- Nen them Unit Tests va PlayMode Tests.

---

## XXVII. KIEM TRA VA KICH HOAT DU AN

### 1. Mo Unity

1. Mo Unity 2023.2.22f1.
2. Mo thu muc project `D:\SurvivalGame`.
3. Chon `Assets/Scenes/StartScene.unity`.
4. Chay Play.

### 2. Cau hinh build

Kiem tra `EditorBuildSettings` co:

- StartScene.
- SampleScene.
- 10 map.

### 3. Test Player

- Di chuyen.
- Nhay.
- Sprint.
- Lay item.
- Mo inventory.
- Trang bi.
- Ban sung.
- Can chien.
- Doi vu khi.

### 4. Test map

- Nhan M.
- Mo khoa.
- Chon map.
- Check key.
- Check progress.
- Quay ve nha.
- Check thoi gian.

### 5. Test zombie

- Normal/Medium/Boss.
- Chay ngay/dem.
- Wander.
- Aggro.
- Enrage.
- Death.
- Drop.

### 6. Test ending

Co the dung development test [;] o `Map10_Helipad_Ending` neu VictoryUI hoat dong.

---

## XXVIII. HUONG DAN VIET BAO CAO TU TAI LIEU NAY

Tai lieu nay co the duoc tach thanh 30 trang theo cach sau:

| Trang | Noi dung |
|---|---|
| 1 | Bia |
| 2 | Loi cam doan |
| 3 | Tom tat |
| 4 | Muc luc |
| 5 | Gioi thieu de tai |
| 6 | Muc tieu va pham vi |
| 7 | Cong nghe |
| 8 | Kien truc tong the |
| 9 | Cau truc thu muc |
| 10 | Lo trinh nguoi choi |
| 11 | Scene va map |
| 12 | Player movement |
| 13 | Health/stamina/stats |
| 14 | Level/EXP |
| 15 | Combat gun |
| 16 | Melee combat |
| 17 | Inventory |
| 18 | Shop |
| 19 | Item drop |
| 20 | Quest episode |
| 21 | World map |
| 22 | Day-night/sleep |
| 23 | Zombie tier |
| 24 | Zombie AI |
| 25 | Zombie spawn |
| 26 | Key/Boss/ending |
| 27 | UI/audio/animation |
| 28 | Data and persistence |
| 29 | Testing/limitations |
| 30 | Ket luan va huong mo rong |

---

## XXIX. HUONG MO RONG

### 1. Save file

Them JSON/Binary/Cloud save:

- Inventory.
- Player stats.
- Quest.
- Key.
- Zombie state.
- Day-night.
- Settings.

### 2. Multiplayer

Neu mo rong multiplayer:

- Player sync.
- Zombie host-authoritative.
- Loot ownership.
- Map state sync.
- Session save.

### 3. Game balance

Can co:

- Difficulty mode.
- Boss tuning.
- Loot probability curve.
- EXP pacing.
- Day difficulty scaling.

### 4. Audio va visual

- Them aim FOV.
- Dynamic weather.
- Zombie LOD.
- Better occlusion.
- Post-processing.

### 5. Testing

Them:

- Unit test cho Level formula.
- Unit test cho Defense.
- PlayMode test cho travel.
- PlayMode test cho inventory.
- PlayMode test cho zombie spawn.
- Automated build.

---

## XXX. KET LUAN

Du an Survival Game 3D da xay dung duoc mot gameplay loop hoan chinh: sinh ton trong Nha, san zombie, tang level, thu thap vat pham, nang cap trang bi, mo khoa 10 map, tien tu cac bang zoombie cap do, thu thap 5 chia khoa va hoan thanh ending.

Du an co:

- He thong phan tan cua game manh me.
- He thong Spawn va profile theo map.
- Zombie tier va boss.
- Loot va cua hang.
- Quest va Level.
- Cross-scene progress.
- Day-night va ending.

No van la mot prototype lon va can duoc hoan thien them o mat persistent save, spawn restoration, test tu dong, voi balance va UI chot san xuat.

Tai lieu lien quan:

- [PLAYER_SYSTEMS.md](./PLAYER_SYSTEMS.md): chi tiet Player va combat.
- [BAO_CAO_TONG_HOP_LOGIC_ZOMBIE.md](./BAO_CAO_TONG_HOP_LOGIC_ZOMBIE.md): chi tiet AI, tier va loot Zombie.
- [PHAN_TICH_CAN_BANG_SPAWN_ZOMBIE.md](./PHAN_TICH_CAN_BANG_SPAWN_ZOMBIE.md): chinh xac toi cach spawn va can bang theo cap.
