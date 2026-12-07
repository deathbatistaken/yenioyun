using UnityEngine;

namespace GardenArcade.Audio
{
    /// <summary>
    /// Harici ses dosyası (.wav, .mp3) bulunmadığında dahi oyunun %100 canlı,
    /// tatmin edici ve arcade-idle hissi veren ses efektlerine sahip olmasını sağlayan
    /// prosedürel ses sentezleyici (Procedural Audio Synthesizer).
    /// </summary>
    public static class AudioSynthesisUtility
    {
        private const int SampleRate = 44100;

        /// <summary>
        /// Çiçek / bitki biçilme sesi (Yumuşak yaprak hışırtısı ve pıtırtı).
        /// </summary>
        public static AudioClip CreateHarvestClip()
        {
            float duration = 0.11f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;
                float envelope = Mathf.Exp(-progress * 18f);

                // Hafif frekans düşüşü (480Hz -> 220Hz) + yumuşak gürültü hışırtısı
                float freq = Mathf.Lerp(480f, 220f, progress);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float noise = (Random.value * 2f - 1f) * 0.35f;

                samples[i] = (tone * 0.65f + noise) * envelope * 0.6f;
            }

            AudioClip clip = AudioClip.Create("Synth_Harvest", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Para / banknot toplama sesi (Yüksek perdeli, parlak sevimli madeni para tınısı).
        /// </summary>
        public static AudioClip CreateCashPickupClip()
        {
            float duration = 0.14f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;
                float envelope = Mathf.Exp(-progress * 12f);

                // Çift tonlu armonik yükseliş (988Hz -> 1318Hz, B5 -> E6)
                float freq = progress < 0.45f ? 988f : 1318f;
                float tone1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float tone2 = Mathf.Sin(2f * Mathf.PI * (freq * 2f) * t) * 0.3f;

                samples[i] = (tone1 + tone2) * envelope * 0.7f;
            }

            AudioClip clip = AudioClip.Create("Synth_CashPickup", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Satış kasası çan sesi (İki tonlu klasik 'Cha-Ching' melodisi).
        /// </summary>
        public static AudioClip CreateSaleClip()
        {
            float duration = 0.26f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;

                float envelope = 0f;
                float freq = 0f;

                if (progress < 0.35f)
                {
                    float p1 = progress / 0.35f;
                    envelope = Mathf.Exp(-p1 * 10f);
                    freq = 1046.5f; // C6
                }
                else
                {
                    float p2 = (progress - 0.35f) / 0.65f;
                    envelope = Mathf.Exp(-p2 * 7f);
                    freq = 1567.98f; // G6
                }

                float tone1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float tone2 = Mathf.Sin(2f * Mathf.PI * (freq * 2.5f) * t) * 0.25f;

                samples[i] = (tone1 + tone2) * envelope * 0.75f;
            }

            AudioClip clip = AudioClip.Create("Synth_Sale", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Bölge kilit açılışı sesi (Majör akor arpeji C5 -> E5 -> G5).
        /// </summary>
        public static AudioClip CreateZoneUnlockClip()
        {
            float duration = 0.48f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            float[] chordNotes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            float noteDur = duration / chordNotes.Length;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIndex = Mathf.Clamp(Mathf.FloorToInt(t / noteDur), 0, chordNotes.Length - 1);
                float noteT = t - (noteIndex * noteDur);
                float noteProgress = noteT / noteDur;

                float envelope = Mathf.Exp(-noteProgress * 5f);
                float freq = chordNotes[noteIndex];
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float sparkle = Mathf.Sin(2f * Mathf.PI * (freq * 3f) * t) * 0.15f;

                samples[i] = (tone + sparkle) * envelope * 0.7f;
            }

            AudioClip clip = AudioClip.Create("Synth_ZoneUnlock", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Görev tamamlanma zafer jingle'ı (Parlak ve coşkulu arpej).
        /// </summary>
        public static AudioClip CreateQuestCompleteClip()
        {
            float duration = 0.70f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            float[] melody = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.50f }; // C5, E5, G5, B5, C6
            float noteDur = duration / melody.Length;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                int idx = Mathf.Clamp(Mathf.FloorToInt(t / noteDur), 0, melody.Length - 1);
                float noteT = t - (idx * noteDur);
                float noteProg = noteT / noteDur;

                float envelope = Mathf.Exp(-noteProg * 4f);
                float freq = melody[idx];
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float warm = Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.25f;

                samples[i] = (tone + warm) * envelope * 0.8f;
            }

            AudioClip clip = AudioClip.Create("Synth_QuestComplete", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Kombo vuruş sesi (Her kombo kademesinde artan frekans).
        /// </summary>
        public static AudioClip CreateComboClip()
        {
            float duration = 0.12f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;
                float envelope = Mathf.Exp(-progress * 15f);

                float freq = Mathf.Lerp(400f, 950f, progress);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);

                samples[i] = tone * envelope * 0.75f;
            }

            AudioClip clip = AudioClip.Create("Synth_ComboHit", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Buton dokunuş sesi (Yumuşak pop).
        /// </summary>
        public static AudioClip CreateButtonClickClip()
        {
            float duration = 0.05f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;
                float envelope = Mathf.Exp(-progress * 30f);

                float freq = Mathf.Lerp(600f, 300f, progress);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create("Synth_ButtonClick", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Stat geliştirme / seviye atlama sesi (Yükselen synth süpürmesi).
        /// </summary>
        public static AudioClip CreateUpgradeClip()
        {
            float duration = 0.28f;
            int totalSamples = Mathf.FloorToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = (float)i / totalSamples;
                float envelope = Mathf.Sin(progress * Mathf.PI);

                float freq = Mathf.Lerp(330f, 880f, progress);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);

                samples[i] = tone * envelope * 0.75f;
            }

            AudioClip clip = AudioClip.Create("Synth_Upgrade", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

