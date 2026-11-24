using ShadowBlade.Player;
using UnityEngine;

namespace ShadowBlade.CameraSystem
{
    /// <summary>
    /// Oyuncuyu yumuşak takip eden 2D kamera; bakış yönüne göre biraz önden bakar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerMovement targetMovement;
        [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
        [SerializeField, Min(0f)] private float lookAhead = 2f;
        [SerializeField, Min(0.01f)] private float smoothTimeX = 0.18f;
        [SerializeField, Min(0.01f)] private float smoothTimeY = 0.3f;
        [Tooltip("Kameranın inemeyeceği en alt Y konumu.")]
        [SerializeField] private float minY = -2f;

        private float velocityX;
        private float velocityY;
        private float currentLookAhead;
        private float lookAheadVelocity;

        private void Start()
        {
            if (target == null)
                return;
            Vector3 p = transform.position;
            transform.position = new Vector3(target.position.x + offset.x,
                Mathf.Max(minY, target.position.y + offset.y), p.z);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            float desiredLook = targetMovement != null
                ? (targetMovement.IsFacingRight ? lookAhead : -lookAhead)
                : 0f;
            currentLookAhead = Mathf.SmoothDamp(currentLookAhead, desiredLook, ref lookAheadVelocity, 0.4f);

            Vector3 pos = transform.position;
            float goalX = target.position.x + offset.x + currentLookAhead;
            float goalY = Mathf.Max(minY, target.position.y + offset.y);
            pos.x = Mathf.SmoothDamp(pos.x, goalX, ref velocityX, smoothTimeX);
            pos.y = Mathf.SmoothDamp(pos.y, goalY, ref velocityY, smoothTimeY);
            transform.position = pos;
        }
    }
}
