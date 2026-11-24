using UnityEngine;

namespace ShadowBlade.Core
{
    /// <summary>
    /// Kamerayı her ekranda 16:9 tutar. Ekran daha genişse yanlara, daha dar ise
    /// üst ve alta siyah bant ekler; böylece her cihazda oyun alanı aynı görünür.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class FixedAspectCamera : MonoBehaviour
    {
        [SerializeField] private Vector2 aspect = new Vector2(16f, 9f);

        private Camera cam;
        private int lastWidth;
        private int lastHeight;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            CreateBarsCamera();
            Apply();
        }

        private void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight)
                Apply();
        }

        private void CreateBarsCamera()
        {
            // Bantların temiz siyah görünmesi için ana kameradan önce tüm ekranı temizleyen kamera.
            var go = new GameObject("LetterboxBars");
            go.transform.SetParent(transform, false);
            var bars = go.AddComponent<Camera>();
            bars.depth = cam.depth - 10f;
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
            bars.cullingMask = 0;
            bars.orthographic = true;
        }

        private void Apply()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (lastWidth <= 0 || lastHeight <= 0)
                return;

            float target = aspect.x / aspect.y;
            float window = (float)lastWidth / lastHeight;

            if (window > target)
            {
                float w = target / window;
                cam.rect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }
            else
            {
                float h = window / target;
                cam.rect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
            }
        }
    }
}
