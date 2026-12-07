# Garden Arcade – Sistem ve Sahne Mimarisi

Bu doküman, Garden Arcade projesinin Senior Gameplay & Technical Architecture yapısını özetler.

---

## 1. Mimari Genel Bakış ve Yaşam Döngüsü

Proje **Arcade Idle** türünde, **Event-Driven** ve **Veri Odaklı (ScriptableObject-Driven)** bir mimari üzerine kuruludur.
Sahne elle düzenlenmez; `GameSceneBuilder.cs` editör scripti ile tek tıkla (`BuildFullPlayableScene`) sıfırdan deterministik olarak inşa edilir.

```mermaid
graph TD
    Builder[GameSceneBuilder.cs] -->|İnşa Eder| Scene[MainGame.unity]
    Scene --> World[3D Dünya, Tarlalar, Kasa, Çitler]
    Scene --> Player[PlayerController + ItemStacker + HarvestSystem]
    Scene --> Economy[EconomyManager]
    Scene --> Queue[CustomerQueueManager + CheckoutCounter]
    Scene --> Camera[CameraFollow + CameraSettingsSO]
    Scene --> UI[Canvas_GameUI + SafeArea + UIManager + ShopPanelUI]
    Player -->|Hasat / Satış| GameEvents
    Queue -->|Ödeme Tamamlandı| GameEvents
    GameEvents -->|Olay Dinleme| Economy
    GameEvents -->|Olay Dinleme| UI
    GameEvents -->|Olay Dinleme| QuestManager
```

---

## 2. Çekirdek Bileşenler ve Görevleri

### 2.1 Oyuncu ve Hasat Döngüsü
- **`PlayerController.cs`**: Karakterin 3D CharacterController hareketini, fare/dokunmatik yüzen joystick girişini ve yönelimini yönetir.
- **`ItemStacker.cs`**: Toplanan mahsulleri (Mor Çiçek, Kırmızı Gül, Ayçiçeği, Çilek, Bal) oyuncunun sırtındaki sepette 2x2 grid ve katmanlar halinde istifler. Organik sarsıntı (wobble) ve doluluk rozeti (`MAX!`) sunar.
- **`HarvestSystem.cs` & `HarvestableBush.cs`**: Oyuncu veya yardımcı işçiler bitkilere yaklaştığında otomatik biçme yarıçapı (`CutRadius`) içinde hasat gerçekleştirir, pıtırtı (poof/wobble) animasyonuyla ürün fırlatır ve yeniden büyüme sayacını başlatır.

### 2.2 Satış Tezgahı ve Müşteri Akışı
- **`CustomerQueueManager.cs`**: Spawn noktasından yeni müşteriler üretir (`spawnInterval`), sıradaki slot noktalarına (`queuePositions`) yönlendirir. En öndeki müşteri tamamlandığında kuyruğu bir adım öne kaydırır (`ShiftQueueForward`).
- **`Customer.cs`**: Müşteri NPC'si. Sipariş balonu (`speechBubble`) gösterir. Ürün teslim aldıkça sayacı düşer. Sipariş tamamlandığında sevinir (`Cheer`) ve çıkış noktasına (`exitPoint`) yürür.
- **`CheckoutCounter.cs`**: Satış masası. Oyuncu veya işçi yaklaştığında sırttaki ürünleri masaya aktarır veya bekleyen müşteriye teslim eder (`DOJump`). Teslim edilen her ürün için masaya para desteleri (`CashPickup`) bırakır.

### 2.3 Ekonomi, Kayıt ve Görevler
- **`EconomyManager.cs`**: Toplam nakit miktarını tutan Singleton sınıf. Harcama ve kazanma işlemlerini doğrular, `GameEvents.OnMoneyChanged` tetikler.
- **`QuestManager.cs`**: Seviye ve bölge açma hedeflerini (`QuestDefinitionSO`) takip eder; tamamlandığında ödül dağıtır ve pop-up tetikler.
- **`PlayerStatsRuntime.cs` & `UpgradeDefinitionSO.cs`**: Koşu hızı, sırt kapasitesi, tırpan menzili ve işçi hızlarını yönetir.

### 2.4 Kamera Takip Sistemi
- **`CameraFollow.cs` & `CameraSettingsSO.cs`**: 45-55 derece izometrik açıda oyuncuyu `SmoothDamp` ile takip eder. Ekran en-boy oranına (Portrait, Landscape, Tablet) göre dinamik FOV ve mesafe hesaplar. Bölge açılışlarında (`FocusOnZoneUnlock`) geçici sinematik odak sunar.

### 2.5 Kullanıcı Arayüzü (UI/UX)
- **`Canvas_GameUI`**: `CanvasScaler` (Scale with Screen Size 1080x1920) ile ölçeklenen arayüz kökü.
- **`SafeAreaFitter.cs`**: Ekran çentik ve gesture bar alanlarını hesaplayıp HUD'u güvenli bölgeye çeker.
- **`UIManager.cs`**: Sol üst para kartı, orta hedef kartı, sağ üst çanta doluluk barı ve bildirimleri günceller.
- **`ShopPanelUI.cs`**: Modern 9-slice yuvarlak köşeli pencereli, animasyonlu market ve yükseltme modalı.
- **`UISpriteUtility.cs`**: Harici bağımlılık olmadan kodla prosedürel antialiased 9-slice yuvarlak köşeli sprite'lar ve temiz vektörel ikonlar üretir.

---

## 3. Sahne İnşa Kuralı (GameSceneBuilder)
Tüm sahne objeleri, katmanları, ışıkları ve manager bağlantıları `Assets/Scripts/Editor/GameSceneBuilder.cs` içinde kodla tanımlanmıştır.
Elle sahne üzerinden yapılan düzenlemeler bir sonraki rebuild işleminde kaybolacağı için, her mimari değişiklik doğrudan builder fonksiyonları ve ilgili script sınıfları üzerinden kodlanır.
