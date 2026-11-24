using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Ekrandaki dokunmatik tuşları yalnızca dokunmatik cihazlarda gösterir.
    /// Tuşlar Input System'in OnScreenButton bileşeniyle sanal klavye tuşlarına
    /// basar; böylece mevcut Move/Jump/Dash/Attack/Throw eylemleri aynen çalışır.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [Tooltip("Editörde dokunmatik tuşları test etmek için zorla göster.")]
        [SerializeField] private bool showInEditor;

        private static bool forceShow;

        /// <summary>Bu cihazda dokunmatik tuşlar gösterilmeli mi.</summary>
        public static bool ShouldShow =>
            forceShow || Application.isMobilePlatform || (!Application.isEditor && Touchscreen.current != null);

        private void Awake()
        {
            forceShow = Application.isEditor && showInEditor;
            EnsureDownButton();
            if (GetComponent<SkillChargeIndicator>() == null)
                gameObject.AddComponent<SkillChargeIndicator>();
            gameObject.SetActive(ShouldShow);
        }

        /// <summary>
        /// Tek yönlü platformdan inmek için "aşağı" tuşu: sahnede yoksa Sağ tuşunun
        /// kopyasından üretilir (aşağı + zıpla = platformdan in).
        /// </summary>
        private void EnsureDownButton()
        {
            Transform right = FindChild(transform, "Right");
            if (right == null || FindChild(transform, "Down") != null)
                return;
            Transform left = FindChild(transform, "Left");

            GameObject down = Instantiate(right.gameObject, right.parent);
            down.name = "Down";
            var osb = down.GetComponent<OnScreenButton>();
            if (osb != null)
                osb.controlPath = "<Keyboard>/s";
            var rt = (RectTransform)down.transform;
            var src = (RectTransform)right;
            Vector2 leftPos = left != null ? ((RectTransform)left).anchoredPosition : src.anchoredPosition;
            rt.anchoredPosition = new Vector2((leftPos.x + src.anchoredPosition.x) * 0.5f, src.anchoredPosition.y + src.sizeDelta.y * 0.85f);
            rt.sizeDelta = src.sizeDelta * 0.7f;
            // Sağ ok simgesini aşağı çevir.
            if (down.transform.childCount > 0)
                down.transform.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }
    }
}
