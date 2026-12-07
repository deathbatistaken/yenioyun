# Garden Arcade - Mimari & Geliştirici Rehberi

Bu proje Unity 6 (URP) ile geliştirilmiş, dikey mobil (1080x1920) arcade idle / tycoon bahçe oyunudur.
Proje tamamen **Event-Driven (Gevşek Bağlı)** mimari, **ScriptableObject Veri Tabanı** ve **Stilize Low-Poly** görsel tasarımı ile inşa edilmiştir.

---

## 1. Dizin ve Mimari Düzeni
- `Assets/_Project/Scripts/Core/`: `GameEvents`, `PlayerStatsRuntime`, `SaveSystem`, `NumberFormatter`, `UIManager`
- `Assets/_Project/Scripts/Data/`: `ToolDefinitionSO`, `UpgradeDefinitionSO`, `ZoneDefinitionSO`, `QuestDefinitionSO`, `VisualPrefabSetSO`
- `Assets/_Project/Scripts/Player/`: `PlayerController`, `ToolTrimmer`, `ItemStacker`, `WorkerAI`, `ProceduralBodyAnimator`
- `Assets/_Project/Scripts/World/`: `ZoneManager` (3x3 24m Grid Sektör Genişlemesi)
- `Assets/_Project/Scripts/Juice/`: `CameraJuice`, `FloatingTextPool`, `ComboHarvestSystem`
- `Assets/_Project/Scripts/Audio/`: `AudioManager`, `SfxLibrarySO`
- `Assets/_Project/Scripts/UI/`: `SafeAreaFitter`, `UISpriteUtility`, `ShopPanelUI`, `QuestCompletePopup`
- `Assets/_Project/Art/Shaders/`: `FoliageWindSway.shader`, `StylizedGroundToon.shader`, `StylizedWater.shader`
- `Assets/_Project/ThirdParty/`: `LICENSES.md`, `README_ASSETS.md`

---

## 2. Yeni İçerik Nasıl Eklenir?

### A. Yeni Bölge / Sektör Nasıl Eklenir? (Map Sector / Zone)
1. `Assets/_Project/ScriptableObjects/Zones/` klasörüne sağ tıklayın:
   - `Create -> GardenArcade -> Map -> Zone Definition` seçeneğini seçin.
2. Açılan dosyada:
   - **Zone ID:** Benzersiz bir kimlik verin (Örn: `Zone_Lavender`).
   - **Display Name:** Oyuncuya gösterilecek ad (Örn: `Lavanta Bahçesi`).
   - **Unlock Cost:** Kilit açma maliyeti (Örn: `180`).
   - **Precondition Zone IDs:** Bu bölgenin açılması için önceden açılması gereken sektör kimlikleri.
   - **Sector Content Prefab:** Bölge açılınca içinde belirecek tarla/bina prefabı.
   - **Grid Coord:** 3x3 harita koordinatı (Örn: `Vector2Int(1, -1)`).
3. `ZoneManager` bu listeyi otomatik tarar ve önkoşullar sağlandığında bölgeyi açar.

### B. Yeni Alet / Ekipman Seviyesi Nasıl Eklenir? (Tool Tier)
1. `Assets/_Project/ScriptableObjects/Tools/` klasörüne sağ tıklayın:
   - `Create -> GardenArcade -> Tools -> Tool Definition` seçeneğini seçin.
2. Parametreleri belirleyin:
   - **Tier:** Alet kademesi (El Orağı, Tırpan, Motorlu Çim Biçme, Elektrikli Kesici, Lazer Kesici).
   - **Tool Name:** Ekipman adı.
   - **Cut Radius:** Biçme menzili (Örn: `3.5`).
   - **Swing Speed:** Savurma hızı (Örn: `0.08`).
   - **Model Prefab:** Karakterin eline takılacak 3D alet modeli.
   - **Slash VFX & SFX:** Vuruş parçacığı ve ses efekti.
3. Market (`ShopPanelUI`) otomatik olarak bu aleti satın alınabilir aletler listesine ekler.

### C. Yeni Görev / Milestone Nasıl Eklenir? (Quest)
1. `Assets/_Project/ScriptableObjects/Quests/` klasörüne sağ tıklayın:
   - `Create -> GardenArcade -> Quests -> Quest Definition` seçeneğini seçin.
2. Parametreleri doldurun:
   - **Objective Type:** `HarvestCrops`, `EarnMoney`, `SellCrops`, `UnlockZone`.
   - **Target Amount:** Hedef miktar (Örn: `20`).
   - **Cash Reward:** Görev ödülü (Örn: `150`).
   - **Time Limit:** Süre kısıtı (0 = Süresiz).
   - **Next Quest:** Bu görev bitince zincirleme açılacak bir sonraki görev SO referansı.
3. Görev bittiğinde `QuestCompletePopup` otomatik olarak tebrik ekranını açar ve ödülü oyuncuya aktarır.

### D. 3D Karakter & Mixamo Animasyonları Ekleme
- Mixamo'dan indirilen Humanoid FBX'leri `Assets/_Project/Art/Animations/Mixamo/` içine atın.
- `MixamoAnimationPostprocessor.cs` dosyaları otomatik olarak `Humanoid` ve `Loop Time` ayarlar.
- Karakter modellerini `VisualPrefabSetSO` içerisindeki slotlara sürükleyerek saniyeler içinde değiştirin.

---

## 3. UI/UX Standartları
- **Referans Çözünürlük:** 1080x1920 (Match: 0.5 - Hem dikey hem yatay ekranlarda kusursuz ölçekleme).
- **Safe Area:** `SafeAreaFitter` çentikli telefonlarda (iPhone Dynamic Island, delikli ekranlar) içeriğin taşmasını engeller.
- **Sayı Kısaltma:** `NumberFormatter.FormatCash()` tüm sayıları K, M, B, T ve aa formatında aşağı kırparak metin taşmalarını engeller.
- **Doluluk Barı:** `UISpriteUtility.GetWhitePixel()` ile donatılmış olup `Image.Type.Filled` hiçbir zaman bozulmaz.
