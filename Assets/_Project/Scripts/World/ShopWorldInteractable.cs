using UnityEngine;
using UnityEngine.EventSystems;
using GardenArcade.UI;

namespace GardenArcade.World
{
    /// <summary>
    /// 3D dünyadaki etkileşimli noktalar için yardımcı bileşen.
    /// Geliştirme (Upgrades) noktaları ekranı açmaz (yalnızca görsel bilgilendirme amaçlıdır);
    /// Upgrade ekranı yalnızca HUD üzerindeki Upgrade butonundan açılır.
    /// </summary>
    public class ShopWorldInteractable : MonoBehaviour
    {
        public enum InteractTargetType
        {
            Shop,
            Upgrades
        }

        [SerializeField] private InteractTargetType targetType = InteractTargetType.Shop;
        [SerializeField] private float interactionRadius = 3.5f;
        [SerializeField] private float maxInteractDistance = 15f;

        public void SetTargetType(InteractTargetType type) => targetType = type;
        public void SetInteractionRadius(float r) => interactionRadius = r;

        private void OnMouseDown()
        {
            if (targetType == InteractTargetType.Upgrades) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TriggerOpenTools();
        }

        private void Update()
        {
            if (targetType == InteractTargetType.Upgrades) return;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                        return;

                    Ray ray = Camera.main != null ? Camera.main.ScreenPointToRay(touch.position) : default;
                    if (Physics.Raycast(ray, out RaycastHit hit, maxInteractDistance))
                    {
                        if (hit.transform == transform || hit.transform.IsChildOf(transform))
                        {
                            TriggerOpenTools();
                        }
                    }
                }
            }
        }

        private void TriggerOpenTools()
        {
            // Sahnedeki Market tezgahına dokunulduğunda yalnızca Aletler sekmesi gösterilir;
            // Geliştirme ekranının tek giriş noktası HUD butonudur.
            ShopPanelUI shop = ShopPanelUI.Instance ?? Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            if (shop != null)
            {
                shop.OpenFromController(ShopTab.Tools);
            }
        }
    }
}
