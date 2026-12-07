# Garden Arcade (Arcade Idle) Unity Projesi

Videodaki bahçe biçme, çiçek/bal istifleme, müşteri satışı ve arazi genişletme mekaniklerinin birebir mimarisiyle hazırlanmış tam Unity projesidir.

---

### Projeyi Unity'de Açma Adımları

1. **Unity Hub:**
   - Bilgisayarınızda **Unity Hub** kurulmuş ve şu an çalışmaktadır.
   - Unity Hub üzerinden **"Projects"** sekmesine gelin.
   - **"Add" -> "Add project from disk"** butonuna tıklayın.
   - Klasör olarak doğrudan bu klasörü seçin: `C:\Users\recep\Desktop\yenioyun`

2. **Unity Editor Kurulumu:**
   - Masaüstünüze 3.7 GB boyutundaki resmi Unity 2022 LTS kurulum dosyası indirilmiştir:
     `C:\Users\recep\Desktop\UnitySetup64-2022.3.62f3.exe`
   - Bu dosyaya çift tıklayarak kurulum sihirbazını birkaç dakika içinde tamamlayabilirsiniz (veya Unity Hub içindeki *Installs -> Install Editor -> 2022.3 LTS* seçeneğini de kullanabilirsiniz).

3. **DOTween Entegrasyonu:**
   - En güncel resmi **DOTween v1.3.045** sürümü indirilmiş ve projeye dahil edilmiştir:
     `Assets/Plugins/Demigiant/DOTween/`
   - Projeyi ilk açtığınızda ekrana gelecek **"DOTween Setup"** penceresinde **"Setup DOTween"** butonuna basmanız yeterlidir.

---

### Kod Dosyaları ve Görevleri

- **Oyuncu ve Joystick:**
  - `Assets/Scripts/Player/PlayerController.cs`: Ekrana dokunulduğunda parmağın olduğu yerde beliren yüzen joystick ve 3D karakter hareketi.
  - `Assets/Scripts/Player/ItemStacker.cs`: Toplanan nesneleri oyuncunun sırtında dikey kule şeklinde istifler ve koşarken tatmin edici yaylanma (wobble) efekti uygular.

- **Hasat Mekaniği:**
  - `Assets/Scripts/Harvesting/HarvestableBush.cs`: Yaklaşıldığında otomatik biçilen çiçekler/çalılar ve pıtırtı animasyonuyla yeniden büyüme sayacı.

- **Kasa, Satış ve Genişleme:**
  - `Assets/Scripts/Counter/CheckoutCounter.cs`: Oyuncu alana girdiğinde sırtındaki ürünleri müşteriye doğru yay çizerek (DOJump) fırlatan ve masaya para bırakan kasa.
  - `Assets/Scripts/Counter/UnlockZone.cs`: $15, $20, $60 yazan zemin karesi. Oyuncu içinde durdukça parasından harcar, sayaç sıfırlanınca yeni alan veya işçi açılır.
  - `Assets/Scripts/Core/CashPickup.cs`: Masadaki yeşil paraların oyuncuya doğru uçup cüzdana eklenmesi.

- **Müşteri Yapay Zekası ve Kuyruk:**
  - `Assets/Scripts/Customers/Customer.cs`: Sipariş balonu olan müşteri NPC'si.
  - `Assets/Scripts/Customers/CustomerQueueManager.cs`: Patika boyunca sıraya giren ve öndeki siparişi aldıkça bir adım öne kayan müşteri akışı.

- **Çekirdek Sistemler:**
  - `Assets/Scripts/Core/EconomyManager.cs`: Para durumunu tutan Singleton sınıf.
  - `Assets/Scripts/Core/CameraFollow.cs`: 45 derece izometrik yumuşak kamera takip scripti.
  - `Assets/Scripts/Core/UIManager.cs`: Sağ üst köşedeki $ Para ve MAX kapasite HUD arayüzü.
