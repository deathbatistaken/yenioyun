using System;
using UnityEngine;

namespace GardenArcade.Core
{
    /// <summary>
    /// Oyunun ana ekonomi ve para yöneticisi (Singleton).
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [Header("Ekonomi Durumu")]
        [SerializeField] private int startingMoney = 0;
        
        public int CurrentMoney { get; private set; }

        public event Action<int> OnMoneyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CurrentMoney = startingMoney;
        }

        private void Start()
        {
            OnMoneyChanged?.Invoke(CurrentMoney);
            GameEvents.TriggerMoneyChanged(CurrentMoney);
        }

        /// <summary>
        /// Oyuncunun cüzdan bakiyesini doğrudan ayarlar (Kayıtlı oyunu yüklerken kullanılır).
        /// </summary>
        public void SetMoney(int amount)
        {
            CurrentMoney = Mathf.Max(0, amount);
            OnMoneyChanged?.Invoke(CurrentMoney);
            GameEvents.TriggerMoneyChanged(CurrentMoney);
        }

        /// <summary>
        /// Oyuncunun cüzdanına para ekler.
        /// </summary>
        public void AddMoney(int amount)
        {
            if (amount <= 0) return;
            CurrentMoney += amount;
            OnMoneyChanged?.Invoke(CurrentMoney);
            GameEvents.TriggerMoneyChanged(CurrentMoney);
        }

        /// <summary>
        /// Oyuncunun cüzdanından para harcar.
        /// </summary>
        public bool SpendMoney(int amount)
        {
            if (amount <= 0) return true;
            if (CurrentMoney >= amount)
            {
                CurrentMoney -= amount;
                OnMoneyChanged?.Invoke(CurrentMoney);
                GameEvents.TriggerMoneyChanged(CurrentMoney);
                return true;
            }
            return false;
        }

        public bool CanAfford(int amount)
        {
            return CurrentMoney >= amount;
        }
    }
}
