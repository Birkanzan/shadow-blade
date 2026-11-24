using ShadowBlade.Audio;
using ShadowBlade.Player;
using UnityEngine;

namespace ShadowBlade.Combat
{
    /// <summary>
    /// Oyuncu içinden geçince yeniden doğma noktasını buraya taşır ve canı doldurur.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private Color inactiveColor = new Color(0.55f, 0.5f, 0.55f, 0.6f);
        [SerializeField] private Color activeColor = new Color(1f, 0.55f, 0.25f, 1f);
        [Tooltip("Yeniden doğma konumu, checkpoint'e göre.")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.9f);

        private static Checkpoint current;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            SetActiveVisual(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var respawn = other.GetComponentInParent<PlayerRespawn>();
            if (respawn == null || current == this)
                return;

            if (current != null)
                current.SetActiveVisual(false);
            current = this;
            SetActiveVisual(true);
            AudioManager.Play(SfxId.Checkpoint);
            respawn.SetCheckpoint((Vector2)transform.position + spawnOffset, true);
        }

        private void SetActiveVisual(bool active)
        {
            if (glow != null)
            {
                glow.color = active ? activeColor : inactiveColor;
                glow.transform.localScale = Vector3.one * (active ? 1.2f : 0.7f);
            }
        }

        private void OnDestroy()
        {
            if (current == this)
                current = null;
        }
    }
}
