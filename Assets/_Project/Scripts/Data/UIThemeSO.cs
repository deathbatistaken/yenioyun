using UnityEngine;
using TMPro;

namespace GardenArcade.Data
{
    /// <summary>
    /// Tüm oyun arayüzünün (HUD, Butonlar, Modallar, Kartlar) görsel tutarlılığını sağlayan
    /// merkezi UI Tema Tanım Nesnesi (ScriptableObject).
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "GardenArcade/UI Theme")]
    public class UIThemeSO : ScriptableObject
    {
        [Header("Renk Paleti (Sleek Dark Glassmorphism)")]
        public Color primaryPanelBg = new Color(0.08f, 0.12f, 0.18f, 0.94f);
        public Color cardBg = new Color(0.14f, 0.19f, 0.27f, 0.96f);
        public Color cardSelectedBg = new Color(0.18f, 0.26f, 0.36f, 0.98f);
        public Color overlayDimBg = new Color(0.02f, 0.04f, 0.07f, 0.75f);

        [Header("Vurgu ve Durum Renkleri")]
        public Color goldAccent = new Color(1.0f, 0.84f, 0.18f, 1f);
        public Color greenSuccess = new Color(0.22f, 0.82f, 0.42f, 1f);
        public Color redDanger = new Color(0.94f, 0.28f, 0.28f, 1f);
        public Color orangeWarning = new Color(0.98f, 0.62f, 0.14f, 1f);
        public Color textPrimary = Color.white;
        public Color textSecondary = new Color(0.72f, 0.78f, 0.86f, 1f);
        public Color textDisabled = new Color(0.45f, 0.50f, 0.56f, 1f);

        [Header("Buton Durum Renkleri")]
        public Color buttonNormal = new Color(0.22f, 0.78f, 0.42f, 1f);
        public Color buttonPressed = new Color(0.16f, 0.62f, 0.32f, 1f);
        public Color buttonDisabled = new Color(0.28f, 0.34f, 0.40f, 0.85f);
        public Color shopButtonNormal = new Color(0.98f, 0.65f, 0.12f, 1f);
        public Color closeButtonNormal = new Color(0.90f, 0.26f, 0.26f, 1f);

        [Header("Geometri & Tipografi")]
        public int defaultCornerRadius = 18;
        public int cardCornerRadius = 14;
        public int buttonCornerRadius = 16;
        public float defaultOutlineWidth = 0.15f;
        public Color defaultOutlineColor = new Color(0f, 0f, 0f, 0.6f);

        [Header("Font Varlığı (TextMesh Pro)")]
        public TMP_FontAsset primaryFont;
    }
}
