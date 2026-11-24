using ShadowBlade.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Düğmeye tıklanınca ve üzerine gelinince arayüz sesi çalar. Fare üzerine gelince
    /// düğmeyi seçili yapar; böylece aynı anda yalnızca bir düğme vurgulu görünür.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class UiButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        private Selectable selectable;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (selectable is Button button)
                button.onClick.AddListener(() => AudioManager.Play(SfxId.UiClick));
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!selectable.IsInteractable())
                return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
                EventSystem.current.SetSelectedGameObject(gameObject, eventData);
            else
                AudioManager.Play(SfxId.UiHover);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (selectable.IsInteractable())
                AudioManager.Play(SfxId.UiHover);
        }
    }
}
