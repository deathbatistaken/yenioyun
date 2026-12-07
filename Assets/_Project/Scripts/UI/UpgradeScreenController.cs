using UnityEngine;
using GardenArcade.Core;
using GardenArcade.Data;
using GardenArcade.Player;

namespace GardenArcade.UI
{
    /// <summary>
    /// Geliştirme ve Market ekranının TEK resmi giriş noktası.
    /// Yalnızca HUD üzerindeki Upgrade/Market butonundan çağrılır;
    /// sahne başlangıcında, trigger temaslarında veya bakiye artınca kendiliğinden ekran açmaz.
    /// </summary>
    public class UpgradeScreenController : MonoBehaviour
    {
        public static UpgradeScreenController Instance { get; private set; }

        private static ShopPanelUI ResolvePanel()
        {
            return ShopPanelUI.Instance != null
                ? ShopPanelUI.Instance
                : Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
        }

        public bool IsOpen
        {
            get
            {
                ShopPanelUI panel = ResolvePanel();
                return panel != null && panel.IsOpen;
            }
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(this);
            }
        }

        /// <summary>
        /// Geliştirme ekranını açar (varsayılan olarak Geliştirmeler sekmesi).
        /// </summary>
        public void Open()
        {
            Open(ShopTab.Upgrades);
        }

        /// <summary>
        /// Geliştirme veya Aletler sekmesi ile ekranı açar.
        /// </summary>
        public void Open(ShopTab tab)
        {
            ShopPanelUI panel = ResolvePanel();
            if (panel == null) return;

            panel.OpenFromController(tab);
        }

        public void Close()
        {
            ShopPanelUI panel = ResolvePanel();
            if (panel != null)
            {
                panel.CloseShop();
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open(ShopTab.Upgrades);
        }

        /// <summary>
        /// Oyuncunun mevcut bakiyesiyle en az bir geliştirme veya kilitli alet alıp alamayacağını kontrol eder.
        /// HUD butonundaki bildirim noktası/pulse için kullanılır.
        /// </summary>
        public static bool HasAffordableUpgrade()
        {
            if (EconomyManager.Instance == null) return false;
            int money = EconomyManager.Instance.CurrentMoney;

            if (PlayerStatsRuntime.Instance != null)
            {
                GameStatType[] upgradeStats =
                {
                    GameStatType.MoveSpeed,
                    GameStatType.StackCapacity,
                    GameStatType.CutRadius,
                    GameStatType.WorkerSpeed,
                    GameStatType.WorkerCapacity
                };

                for (int i = 0; i < upgradeStats.Length; i++)
                {
                    int cost = PlayerStatsRuntime.Instance.GetUpgradeCost(upgradeStats[i]);
                    if (cost > 0 && money >= cost)
                    {
                        return true;
                    }
                }
            }

            if (ToolEquipmentController.Instance != null && ToolEquipmentController.Instance.Tools != null)
            {
                var tools = ToolEquipmentController.Instance.Tools;
                for (int i = 0; i < tools.Count; i++)
                {
                    var t = tools[i];
                    if (t != null && !ToolEquipmentController.Instance.IsToolUnlocked(t.toolId) && money >= t.unlockCost)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}

