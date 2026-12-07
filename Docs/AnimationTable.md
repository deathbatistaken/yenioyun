# Karakter ve Müşteri Animasyon Tablosu (Animation Table)

Bu doküman, projede yer alan tüm Animator State'lerini, tetiklenme mekanizmalarını, çıkış koşullarını ve sürelerini detaylandırır.

---

## 1. GardenCharacterAnimator State & Geçiş Tablosu

| State Adı | Klip / Dosya | Tetikleyen Kod & Olay | Çıkış Koşulu (Exit Condition) | Has Exit Time? | Geçiş Süresi (Duration) | Klip Hızı |
|---|---|---|---|---|---|---|
| **Idle** | `Idle.fbx` | `Speed < 0.05` ve `IsCarrying == false` (PlayerController, Customer, WorkerAI) | `Speed > 0.05` (Walk) veya `IsCarrying == true` (Carry) | Hayır (0) | 0.12s | 1.0x |
| **Walk** | `Walk.fbx` | `Speed > 0.05` ve `IsCarrying == false` | `Speed < 0.05` (Idle), `Speed > 0.75` (Run) veya `IsCarrying == true` | Hayır (0) | 0.12s | 1.0x |
| **Run** | `Run.fbx` | `Speed > 0.75` ve `IsCarrying == false` (Hızlı joystick hareketi) | `Speed < 0.75` (Walk) veya `IsCarrying == true` (CarryWalk) | Hayır (0) | 0.15s | 1.0x |
| **Carry (Idle)** | `Carry.fbx` | `IsCarrying == true` ve `Speed < 0.05` (ItemStacker sırtında ürün varken durma) | `Speed > 0.05` (CarryWalk) veya `IsCarrying == false` (Idle) | Hayır (0) | 0.12s | 1.0x |
| **CarryWalk** | `Holding Walk.fbx` | `IsCarrying == true` ve `Speed > 0.05` (Sırtta ürün varken yürüme) | `Speed < 0.05` (Carry) veya `IsCarrying == false` (Walk) | Hayır (0) | 0.12s | 1.0x |
| **Slash** | `Slash.fbx` | `HarvestSystem.cs` -> `animator.SetTrigger("Slash")` (Olgun çalıya yaklaşıldığında) | Klip %35'e ulaştığında (`ExitTime = 0.35`) `Idle` veya `Walk` state'ine döner | Evet (Exit: 0.35) | 0.08s | 2.2x (Seri ve akıcı biçme) |
| **Cheer** | `Cheer.fbx` | `Customer.cs` -> `animator.SetTrigger("Cheer")` (Sipariş tamamlandığında sevinme) | Müşteri durum makinesinde `MAX_CELEBRATE_DURATION = 0.5s` dolunca derhal `Leaving` yürüyüşüne geçer; kasanın başında bloke kalmaz | Evet (Exit: 0.50) | 0.15s | 1.0x |

---

## 2. Tespit Edilen Animasyon Hataları ve Düzeltmeler

1. **Has Exit Time ve Müşteri Kilitlenmesi:**
   - *Sorun:* `Cheer` animasyonunun `Exit Time: 0.85` olması ve `NavMeshAgent` eksikliğinden dolayı müşterinin kasanın önünde donup kalması.
   - *Düzeltme:* `Customer.cs` içine durum makinesi ve 0.5s sevinme zaman aşımı eklendi; animasyon klibine bağımlı kalmadan kasa slotu anında serbest bırakılıyor ve müşteri paralel çıkış yoluna yönlendiriliyor.
2. **Çift Tetiklenen Slash (Alet Savurma):**
   - *Sorun:* Hem `HarvestSystem` hem de `ToolTrimmer` aynı anda `OverlapSphere` taraması yapıp `Slash` trigger'ı çağırıyordu.
   - *Düzeltme:* `ToolTrimmer`, sahnede `HarvestSystem` varsa tarama yapmayacak şekilde filtrelendi; biçme senkronizasyonu tek merkezden sağlandı.
3. **Animator Parametre String Dağınıklığı:**
   - *Sorun:* Kodun farklı yerlerinde `"Speed"`, `"Cheer"`, `"Slash"`, `"IsCarrying"` string olarak çağrılıyordu.
   - *Düzeltme:* `Animator.StringToHash` (ör. `SpeedHash`, `CheerHash`) sabitlerine dönüştürülerek GC tahsisi ve string arama maliyeti sıfırlandı.
