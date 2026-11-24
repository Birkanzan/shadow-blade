using ShadowBlade.Core;
using UnityEngine;

namespace ShadowBlade.Combat
{
    /// <summary>
    /// Kısa ömürlü sprite efekti: büyüyerek solar ve kendini siler.
    /// Kılıç izi ve vuruş kıvılcımı için kullanılır.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFlash : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float lifetime = 0.16f;
        [SerializeField] private float startScale = 0.8f;
        [SerializeField] private float endScale = 1.15f;
        [Tooltip("Ömrünün bu kısmı boyunca tam parlak kalır, sonra solar (0-1).")]
        [SerializeField, Range(0f, 1f)] private float holdFraction = 0.35f;

        private SpriteRenderer[] renderers;
        private Color[] baseColors;
        private float age;
        private float direction = 1f;

        private void Awake()
        {
            // Kök ve alt nesnelerdeki tüm sprite'lar birlikte solar (ör. parıltı katmanı).
            renderers = GetComponentsInChildren<SpriteRenderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                baseColors[i] = renderers[i].color;
            Apply(0f);
        }

        private void OnEnable()
        {
            // Havuzdan yeniden çıktığında baştan başla.
            age = 0f;
            direction = 1f;
            if (renderers != null)
                Apply(0f);
        }

        /// <summary>Sola bakarken efekti aynalar.</summary>
        public void SetDirection(float dir)
        {
            direction = dir < 0f ? -1f : 1f;
            Apply(age / lifetime);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = age / lifetime;
            if (t >= 1f)
            {
                Pool.Release(gameObject);
                return;
            }
            Apply(t);
        }

        private void Apply(float t)
        {
            float s = Mathf.Lerp(startScale, endScale, 1f - (1f - t) * (1f - t));
            transform.localScale = new Vector3(s * direction, s, 1f);
            float fade = t < holdFraction ? 1f : 1f - (t - holdFraction) / (1f - holdFraction);
            for (int i = 0; i < renderers.Length; i++)
            {
                Color c = baseColors[i];
                c.a *= fade;
                renderers[i].color = c;
            }
        }
    }
}
