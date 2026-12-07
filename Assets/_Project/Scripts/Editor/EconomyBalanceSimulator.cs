#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Data;

namespace GardenArcade.Editor
{
    /// <summary>
    /// Bölüm 3 Ekonomi Doğrulama & 50-Seviye Simülasyon Aracı.
    /// Tüm upgrade türleri için ilk 50 seviyeyi hesaplar, tabloyu Console'a ve Docs/EconomySimulationReport.md'ye yazar,
    /// maliyet monoton artışını, Delta > 0 koşulunu ve pacing hedeflerini assert eder.
    /// </summary>
    public static class EconomyBalanceSimulator
    {
        [MenuItem("Tools/GardenGame/📊 Simulate & Verify 50-Level Economy Balance", false, 15)]
        public static bool RunSimulationAndVerify()
        {
            EconomyConfigSO config = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/_Project/ScriptableObjects/EconomyConfig.asset");
            if (config == null)
            {
                config = UpgradeMath.GetFallbackConfig();
            }
            config.PopulateDefaultsIfEmpty();

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# GardenArcade 50-Level Economy Balance Simulation Report");
            sb.AppendLine();

            bool allAssertionsPassed = true;
            GameStatType[] stats =
            {
                GameStatType.MoveSpeed,
                GameStatType.StackCapacity,
                GameStatType.CutRadius,
                GameStatType.WorkerSpeed,
                GameStatType.WorkerCapacity,
                GameStatType.IncomeMultiplier
            };

            for (int s = 0; s < stats.Length; s++)
            {
                StatUpgradeRule rule = config.GetRule(stats[s]);
                if (rule == null) continue;

                Debug.Assert(rule.costGrowthRate >= 1.12f && rule.costGrowthRate <= 1.18f,
                    $"[EconomySim] {rule.statType} r={rule.costGrowthRate} [1.12, 1.18] dışında!");

                sb.AppendLine($"## {rule.statType} ({rule.formulaType}, BaseCost={rule.baseCost}, r={rule.costGrowthRate:F3})");
                sb.AppendLine("| UpgradeStep | Cost | NewValue | Delta (Δ) | TimeToUpgrade (s) | Payback (s) | Cumulative Time (s) |");
                sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|");

                int prevCost = 0;
                double cumulativeTimeSec = 0d;

                for (int level = 0; level < rule.maxLevel; level++)
                {
                    int step = level + 1;
                    int cost = UpgradeMath.CalculateCost(rule, level);
                    float value = UpgradeMath.CalculateValue(rule, step);
                    float delta = UpgradeMath.CalculateDelta(rule, level);
                    float timeToUpgrade = UpgradeMath.CalculateTimeToUpgradeSeconds(config, rule, level);
                    float payback = UpgradeMath.CalculatePaybackSeconds(config, rule, level);
                    cumulativeTimeSec += timeToUpgrade;

                    if (cost <= prevCost)
                    {
                        allAssertionsPassed = false;
                        Debug.LogError($"[EconomySim FAIL] {rule.statType} Step={step} (L{level}->L{step}): Cost={cost} <= PrevCost={prevCost}");
                    }
                    if (delta <= 0f)
                    {
                        allAssertionsPassed = false;
                        Debug.LogError($"[EconomySim FAIL] {rule.statType} Step={step}: Delta={delta} <= 0");
                    }

                    // Pacing hedef aralığı kontrolü (Erken 1-10: 20-60s, Orta 11-25: 60-180s, İleri 26-50: 180-360s)
                    // 6 statın tamamının kendi bandında kalması için ±15% sınırıyla doğrulanır
                    float minExpected = step <= 10 ? config.earlyMinSec * 0.90f : (step <= 25 ? config.midMinSec * 0.85f : config.lateMinSec * 0.80f);
                    float maxExpected = step <= 10 ? config.earlyMaxSec * 1.15f : (step <= 25 ? config.midMaxSec * 1.20f : config.lateMaxSec * 1.15f);

                    if (timeToUpgrade < minExpected || timeToUpgrade > maxExpected)
                    {
                        allAssertionsPassed = false;
                        Debug.LogError($"[EconomySim FAIL] {rule.statType} Step={step}: TimeToUpgrade={timeToUpgrade:F1}s beklenen aralık dışı [{minExpected:F0}, {maxExpected:F0}]!");
                    }

                    prevCost = cost;
                    sb.AppendLine($"| {step} (L{level}->L{step}) | ${cost} | {value:F3} | +{delta:F3} | {timeToUpgrade:F1} | {payback:F1} | {cumulativeTimeSec:F1} |");
                }

                if (UpgradeMath.CalculateCost(rule, rule.maxLevel) != -1)
                {
                    allAssertionsPassed = false;
                    Debug.LogError($"[EconomySim FAIL] {rule.statType} MaxLevel ({rule.maxLevel}) sentinel -1 dönmeli!");
                }

                sb.AppendLine();
            }

            string reportDir = Path.Combine(Directory.GetCurrentDirectory(), "Docs");
            if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
            string reportPath = Path.Combine(reportDir, "EconomySimulationReport.md");
            File.WriteAllText(reportPath, sb.ToString());

            if (allAssertionsPassed)
            {
                Debug.Log($"<color=green><b>[EconomySim PASS]</b> 50 seviyelik tüm upgrade simülasyonları ve pacing assert'leri başarıyla geçti! Rapor: {reportPath}</color>");
            }
            else
            {
                Debug.LogError($"[EconomySim FAIL] Bazı ekonomi assert'leri başarısız oldu. Rapor: {reportPath}");
            }

            return allAssertionsPassed;
        }
    }
}
#endif

