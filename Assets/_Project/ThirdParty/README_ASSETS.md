# Garden Arcade - 3D Asset & Animation Setup Guide

Bu dokümanda projeye kendi 3D modellerinizi ve Mixamo animasyonlarınızı nasıl ekleyeceğiniz adım adım açıklanmıştır.
Oyun mimarisi `VisualPrefabSetSO` (ScriptableObject) ve otomatik `MixamoAnimationPostprocessor` ile donatılmıştır; sürükle-bırak ile tüm modeller anında güncellenir.

---

## 1. Mixamo Animasyonlarını İndirme ve Ekleme
1. **https://www.mixamo.com** adresine gidin ve Adobe hesabınızla giriş yapın.
2. Aşağıdaki animasyonları arayın ve **"Download"** butonuna basarken şu ayarları seçin:
   - **Format:** FBX for Unity (.fbx)
   - **Skin:** Without Skin (Eğer sadece animasyon alıyorsanız)
   - **Frames per Second:** 30 veya 60
   - **Keyframe Reduction:** none
3. İndirilecek Animasyonlar:
   - **Idle** -> `Assets/_Project/Art/Animations/Mixamo/Idle.fbx`
   - **Walk** (In Place seçili olsun) -> `Assets/_Project/Art/Animations/Mixamo/Walk.fbx`
   - **Run** (In Place seçili olsun) -> `Assets/_Project/Art/Animations/Mixamo/Run.fbx`
   - **Carry / Holding Walk** -> `Assets/_Project/Art/Animations/Mixamo/Carry.fbx`
   - **Slash / Melee Swing** -> `Assets/_Project/Art/Animations/Mixamo/Slash.fbx`
   - **Cheer / Victory** -> `Assets/_Project/Art/Animations/Mixamo/Cheer.fbx`
4. Projedeki otomatik `MixamoAnimationPostprocessor.cs`, bu klasöre atılan FBX dosyalarının Rig ayarını otomatik olarak **Humanoid** yapar ve `Loop Time` ayarlarını açar.
5. Klipler henüz eklenmemişse oyun hiçbir hata vermez; `ProceduralBodyAnimator` fallback (eğilme, sekme, esneme) devreye girer.

---

## 2. 3D Karakter ve Çevre Modelleri (Kenney / Quaternius / KayKit)
1. **Karakter Modelleri (Oyuncu / Müşteri / İşçi):**
   - İndirdiğiniz `.fbx` veya `.obj` karakter modelini `Assets/_Project/Art/Meshes/Characters/` altına bırakın.
   - Rig sekmesinden `Humanoid` seçin ve Apply'a basın.
   - Prefab oluşturup `VisualPrefabSetSO` içerisindeki `playerPrefab`, `customerPrefab`, `workerPrefab` slotlarına sürükleyin.

2. **Bitkiler, Çiçekler ve Ağaçlar:**
   - Modelleri `Assets/_Project/Art/Meshes/Environment/` altına koyun.
   - `VisualPrefabSetSO` içerisindeki ilgili bitki/ağaç slotuna atayın.

3. **Alet ve Ekipmanlar:**
   - Tırpan, orak, motorlu çim biçme makinesi, lazer vb. modelleri `Assets/_Project/Art/Meshes/Tools/` altına koyun.
   - `Assets/_Project/ScriptableObjects/Tools/` altındaki `ToolDefinitionSO` varlıklarına sürükleyin.
