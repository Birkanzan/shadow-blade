using UnityEngine;

namespace ShadowBlade.Environment
{
    /// <summary>
    /// Kameraya göre yavaş kayan, yatayda sonsuz tekrar eden arka plan katmanı.
    /// Komşu kopyalar ayna olarak oluşturulur; böylece kesintisiz olmayan
    /// resimlerde de dikiş yeri görünmez.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Tooltip("0 = dünyaya sabit, 1 = kamerayla birlikte hareket eder (en uzak).")]
        [SerializeField, Range(0f, 1f)] private float parallaxX = 0.85f;
        [SerializeField, Range(0f, 1f)] private float parallaxY = 1f;
        [Tooltip("Komşu kopyaları aynalayarak dikişi gizler.")]
        [SerializeField] private bool mirrorNeighbours = true;
        [Tooltip("Komşu parçalar bu kadar üst üste biner; kenarda ince çizgi görünmesini önler (dünya birimi).")]
        [SerializeField, Min(0f)] private float seamOverlap = 0.04f;

        private Vector3 startPosition;
        private Vector3 cameraStart;
        private float tileWidth;
        private Transform[] tiles;

        private void Start()
        {
            if (cameraTransform == null && UnityEngine.Camera.main != null)
                cameraTransform = UnityEngine.Camera.main.transform;
            if (cameraTransform == null)
            {
                enabled = false;
                return;
            }

            startPosition = transform.position;
            cameraStart = cameraTransform.position;

            var source = GetComponent<SpriteRenderer>();
            tileWidth = source.bounds.size.x - seamOverlap;

            // Ortadaki parça bu nesne; sağına ve soluna birer kopya ekle.
            tiles = new Transform[3];
            tiles[1] = transform;
            for (int i = 0; i < 2; i++)
            {
                var copy = new GameObject(name + (i == 0 ? "_L" : "_R"));
                copy.transform.SetParent(transform, false);
                copy.transform.localPosition = new Vector3((i == 0 ? -1f : 1f) * tileWidth / transform.lossyScale.x, 0f, 0f);
                var sr = copy.AddComponent<SpriteRenderer>();
                sr.sprite = source.sprite;
                sr.color = source.color;
                sr.sortingLayerID = source.sortingLayerID;
                sr.sortingOrder = source.sortingOrder;
                sr.sharedMaterial = source.sharedMaterial;
                sr.flipX = mirrorNeighbours ? !source.flipX : source.flipX;
                tiles[i == 0 ? 0 : 2] = copy.transform;
            }
        }

        private void LateUpdate()
        {
            Vector3 cameraDelta = cameraTransform.position - cameraStart;
            Vector3 pos = startPosition + new Vector3(cameraDelta.x * parallaxX, cameraDelta.y * parallaxY, 0f);

            // Kamera katmanın merkezinden bir parça genişliği uzaklaşırsa,
            // başlangıç noktasını iki parça (ayna çifti) kadar kaydır ki desen bozulmasın.
            float period = mirrorNeighbours ? tileWidth * 2f : tileWidth;
            float diff = cameraTransform.position.x - pos.x;
            if (Mathf.Abs(diff) > period * 0.5f)
            {
                float shift = Mathf.Round(diff / period) * period;
                startPosition.x += shift;
                pos.x += shift;
            }

            transform.position = pos;
        }
    }
}
