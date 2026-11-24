using System.Collections.Generic;
using ShadowBlade.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>Oyuncunun canını sol üstte kalp simgeleriyle gösterir.</summary>
    [DisallowMultipleComponent]
    public sealed class HealthHud : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField] private RectTransform container;
        [SerializeField] private Sprite heartSprite;
        [SerializeField] private Color fullColor = new Color(0.9f, 0.2f, 0.35f, 1f);
        [SerializeField] private Color emptyColor = new Color(0.1f, 0.05f, 0.1f, 0.45f);
        [SerializeField] private Vector2 heartSize = new Vector2(48f, 44f);

        private readonly List<Image> hearts = new List<Image>();

        private void OnEnable()
        {
            if (target == null)
                return;
            target.Changed += Refresh;
            Refresh(target);
        }

        private void OnDisable()
        {
            if (target != null)
                target.Changed -= Refresh;
        }

        private void Refresh(Health h)
        {
            while (hearts.Count < h.Max)
            {
                var go = new GameObject("Heart" + hearts.Count, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(container, false);
                var img = go.GetComponent<Image>();
                img.sprite = heartSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                ((RectTransform)go.transform).sizeDelta = heartSize;
                hearts.Add(img);
            }
            for (int i = 0; i < hearts.Count; i++)
            {
                hearts[i].gameObject.SetActive(i < h.Max);
                hearts[i].color = i < h.Current ? fullColor : emptyColor;
            }
        }
    }
}
