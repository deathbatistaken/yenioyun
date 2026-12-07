#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace GardenArcade.Editor
{
    public enum BodyRegion : byte
    {
        Skin = 0,
        Torso = 1,
        UpperArm = 2,
        Pelvis = 3,
        Legs = 4,
        Feet = 5
    }

    public struct OutfitPalette
    {
        public Color shirtColor;
        public Color sleeveColor;
        public Color beltColor;
        public Color pantsColor;
        public Color shoesColor;
        public Color soleColor;
    }

    /// <summary>
    /// Karakter base mesh'inin UV haritasını ve kemik ağırlıklarını analiz ederek
    /// fotogerçekçi gölgelendirmeyi koruyan, zengin ve stilize kıyafet kaplamaları (Skin / Outfit) üretir.
    /// </summary>
    public static class CharacterSkinPainter
    {
        private const string OutDir = "Assets/_Project/Art/Materials/Textures";

        public static void GenerateAllOutfits()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Materials/Textures"))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Textures");
            }

            // 1. OYUNCU KIYAFETİ (Mavi Bahçıvan Gömleği, Kot Pantolon, Deri Çizme)
            OutfitPalette playerPalette = new OutfitPalette
            {
                shirtColor = new Color(0.18f, 0.48f, 0.88f),      // Canlı denim bahçıvan mavisi
                sleeveColor = new Color(0.20f, 0.50f, 0.90f),     // Gömlek kolu
                beltColor = new Color(0.38f, 0.22f, 0.12f),       // Kahverengi deri kemer
                pantsColor = new Color(0.12f, 0.18f, 0.32f),      // Koyu lacivert kot
                shoesColor = new Color(0.42f, 0.26f, 0.16f),      // Toprak kahvesi bahçıvan botu
                soleColor = new Color(0.15f, 0.12f, 0.10f)
            };

            // 2. YARDIMCI İŞÇİ KIYAFETİ (Güvenlik Turuncusu / Sarı Yelek, İşçi Pantolonu, Çelik Burun Bot)
            OutfitPalette workerPalette = new OutfitPalette
            {
                shirtColor = new Color(0.96f, 0.52f, 0.08f),      // Güvenlik turuncusu işçi yeleği
                sleeveColor = new Color(0.25f, 0.28f, 0.32f),     // Koyu gri iç tişört
                beltColor = new Color(0.20f, 0.20f, 0.20f),       // Takım kemeri
                pantsColor = new Color(0.26f, 0.30f, 0.35f),      // Dayanıklı işçi pantolonu
                shoesColor = new Color(0.22f, 0.18f, 0.14f),      // İş güvenliği botu
                soleColor = new Color(0.10f, 0.10f, 0.10f)
            };

            // 3. MÜŞTERİ KADIN KIYAFETİ (Zarif Mercan/Pembe Bluz, Şık Tayt, Beyaz Spor Ayakkabı)
            OutfitPalette customerPalette = new OutfitPalette
            {
                shirtColor = new Color(0.94f, 0.42f, 0.52f),      // Zarif mercan/pembe bluz
                sleeveColor = new Color(0.95f, 0.48f, 0.56f),
                beltColor = new Color(0.40f, 0.18f, 0.25f),
                pantsColor = new Color(0.16f, 0.18f, 0.24f),      // Şık koyu pantolon
                shoesColor = new Color(0.92f, 0.92f, 0.95f),      // Beyaz sneaker
                soleColor = new Color(0.85f, 0.85f, 0.88f)
            };

            // 4. UZMAN İŞÇİ KIYAFETİ (Zümrüt Yeşili / Ormancı Yeşili Tişört, Koyu Kot, Deri Bot)
            OutfitPalette specialistPalette = new OutfitPalette
            {
                shirtColor = new Color(0.12f, 0.70f, 0.38f),      // Zümrüt yeşili uzman tulumu
                sleeveColor = new Color(0.15f, 0.75f, 0.42f),
                beltColor = new Color(0.32f, 0.20f, 0.12f),
                pantsColor = new Color(0.18f, 0.24f, 0.32f),
                shoesColor = new Color(0.35f, 0.22f, 0.14f),
                soleColor = new Color(0.12f, 0.10f, 0.08f)
            };

            string maleMeshPath = "Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Male_FullBody.fbx";
            string femaleMeshPath = "Assets/_Project/Art/Meshes/Characters/Base Characters/Unity/Superhero_Female_FullBody.fbx";

            string maleTexPath = "Assets/_Project/Art/Meshes/Characters/Base Characters/Textures/T_Superhero_Male_Ligh.png";
            string femaleTexPath = "Assets/_Project/Art/Meshes/Characters/Base Characters/Textures/T_Superhero_Female_Light_BaseColor.png";

            PaintOutfitTexture(maleMeshPath, maleTexPath, playerPalette, $"{OutDir}/T_Player_Hero_Outfit.png");
            PaintOutfitTexture(maleMeshPath, maleTexPath, workerPalette, $"{OutDir}/T_Worker_Outfit.png");
            PaintOutfitTexture(maleMeshPath, maleTexPath, specialistPalette, $"{OutDir}/T_Specialist_Outfit.png");
            PaintOutfitTexture(femaleMeshPath, femaleTexPath, customerPalette, $"{OutDir}/T_Customer_Female_Outfit.png");

            AssetDatabase.Refresh();
        }

        private static void PaintOutfitTexture(string fbxPath, string baseTexPath, OutfitPalette palette, string outPath)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTexPath);
            if (fbx == null || baseTex == null)
            {
                Debug.LogError($"[CharacterSkinPainter] Gerekli FBX veya Texture bulunamadı: {fbxPath}, {baseTexPath}");
                return;
            }

            // En büyük SkinnedMeshRenderer (Vücut Mesh'i)
            SkinnedMeshRenderer[] smrs = fbx.GetComponentsInChildren<SkinnedMeshRenderer>();
            SkinnedMeshRenderer bodySmr = null;
            int maxVerts = 0;
            foreach (var s in smrs)
            {
                if (s.sharedMesh != null && s.sharedMesh.vertexCount > maxVerts)
                {
                    maxVerts = s.sharedMesh.vertexCount;
                    bodySmr = s;
                }
            }

            if (bodySmr == null) return;
            Mesh mesh = bodySmr.sharedMesh;

            // Base Texture'ı oku (Readable değilse geçici RenderTexture ile oku)
            Texture2D readableBase = MakeTextureReadable(baseTex);
            int width = readableBase.width;
            int height = readableBase.height;

            Color32[] srcPixels = readableBase.GetPixels32();
            Color32[] destPixels = new Color32[width * height];
            Array.Copy(srcPixels, destPixels, srcPixels.Length);

            // 1. Köşeleri Sınıflandır
            BodyRegion[] vertRegions = new BodyRegion[mesh.vertexCount];
            for (int i = 0; i < mesh.vertexCount; i++)
            {
                var bw = mesh.boneWeights[i];
                int bIdx = bw.weight0 >= bw.weight1 ? bw.boneIndex0 : bw.boneIndex1;
                string bName = bodySmr.bones[bIdx].name.ToLowerInvariant();

                if (bName.Contains("head") || bName.Contains("neck")) vertRegions[i] = BodyRegion.Skin;
                else if (bName.Contains("foot") || bName.Contains("toe") || bName.Contains("ball")) vertRegions[i] = BodyRegion.Feet;
                else if (bName.Contains("thigh") || bName.Contains("calf")) vertRegions[i] = BodyRegion.Legs;
                else if (bName.Contains("pelvis")) vertRegions[i] = BodyRegion.Pelvis;
                else if (bName.Contains("upperarm")) vertRegions[i] = BodyRegion.UpperArm;
                else if (bName.Contains("lowerarm") || bName.Contains("hand") || bName.Contains("thumb") || bName.Contains("index") || bName.Contains("middle") || bName.Contains("ring") || bName.Contains("pinky")) vertRegions[i] = BodyRegion.Skin;
                else if (bName.Contains("spine") || bName.Contains("clavicle")) vertRegions[i] = BodyRegion.Torso;
                else vertRegions[i] = BodyRegion.Torso;
            }

            // 2. Üçgenleri UV Düzleminde Tara ve Boya
            Vector2[] uvs = mesh.uv;
            int[] tris = mesh.triangles;

            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t];
                int i1 = tris[t + 1];
                int i2 = tris[t + 2];

                BodyRegion r0 = vertRegions[i0];
                BodyRegion r1 = vertRegions[i1];
                BodyRegion r2 = vertRegions[i2];

                // Çoğunluk bölge
                BodyRegion dominant = r0;
                if (r1 == r2) dominant = r1;
                else if (r0 == r1 || r0 == r2) dominant = r0;

                if (dominant == BodyRegion.Skin) continue; // Yüz, eller ve boyun orijinal kalsın

                Color targetColor;
                switch (dominant)
                {
                    case BodyRegion.Torso: targetColor = palette.shirtColor; break;
                    case BodyRegion.UpperArm: targetColor = palette.sleeveColor; break;
                    case BodyRegion.Pelvis: targetColor = palette.beltColor; break;
                    case BodyRegion.Legs: targetColor = palette.pantsColor; break;
                    case BodyRegion.Feet: targetColor = palette.shoesColor; break;
                    default: targetColor = palette.shirtColor; break;
                }

                Vector2 p0 = new Vector2(uvs[i0].x * width, uvs[i0].y * height);
                Vector2 p1 = new Vector2(uvs[i1].x * width, uvs[i1].y * height);
                Vector2 p2 = new Vector2(uvs[i2].x * width, uvs[i2].y * height);

                RasterizeTriangle(p0, p1, p2, targetColor, width, height, srcPixels, destPixels);
            }

            Texture2D outTex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            outTex.SetPixels32(destPixels);
            outTex.Apply();

            byte[] pngBytes = outTex.EncodeToPNG();
            File.WriteAllBytes(outPath, pngBytes);

            UnityEngine.Object.DestroyImmediate(readableBase);
            UnityEngine.Object.DestroyImmediate(outTex);

            Debug.Log($"<color=cyan>[CharacterSkinPainter] Başarıyla üretildi: {outPath}</color>");
        }

        private static void RasterizeTriangle(Vector2 p0, Vector2 p1, Vector2 p2, Color clothColor, int width, int height, Color32[] src, Color32[] dest)
        {
            int minX = Mathf.Clamp((int)Mathf.Floor(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x))), 0, width - 1);
            int maxX = Mathf.Clamp((int)Mathf.Ceil(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x))), 0, width - 1);
            int minY = Mathf.Clamp((int)Mathf.Floor(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y))), 0, height - 1);
            int maxY = Mathf.Clamp((int)Mathf.Ceil(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y))), 0, height - 1);

            float d = (p1.y - p2.y) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.y - p2.y);
            if (Mathf.Abs(d) < 0.0001f) return;

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = y * width;
                for (int x = minX; x <= maxX; x++)
                {
                    float w0 = ((p1.y - p2.y) * (x - p2.x) + (p2.x - p1.x) * (y - p2.y)) / d;
                    float w1 = ((p2.y - p0.y) * (x - p2.x) + (p0.x - p2.x) * (y - p2.y)) / d;
                    float w2 = 1.0f - w0 - w1;

                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f)
                    {
                        int idx = rowOffset + x;
                        Color32 orig = src[idx];
                        // Orijinal gölgelendirme (Luminance) ile kumaşı zenginleştir
                        float lum = (orig.r * 0.299f + orig.g * 0.587f + orig.b * 0.114f) / 135f;
                        lum = Mathf.Clamp(lum, 0.45f, 1.4f);

                        byte r = (byte)Mathf.Clamp((int)(clothColor.r * lum * 255f), 0, 255);
                        byte g = (byte)Mathf.Clamp((int)(clothColor.g * lum * 255f), 0, 255);
                        byte b = (byte)Mathf.Clamp((int)(clothColor.b * lum * 255f), 0, 255);

                        dest[idx] = new Color32(r, g, b, 255);
                    }
                }
            }
        }

        private static Texture2D MakeTextureReadable(Texture2D source)
        {
            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return readable;
        }
    }
}
#endif
