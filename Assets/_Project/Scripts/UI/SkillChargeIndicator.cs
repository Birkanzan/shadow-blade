using System.Collections;
using ShadowBlade.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowBlade.UI
{
    /// <summary>
    /// Sis bombası ve kunai dolum göstergesi.
    /// <list type="bullet">
    /// <item>Dokunmatik modda (TouchControls üstünde): SmokeBomb ve Throw tuşlarının üstüne
    /// dairesel dolum gölgesi ve kalan kunai sayısı çizer.</item>
    /// <item>Masaüstü modda (<see cref="CreateDesktop"/>): sol altta yazılı gösterge.</item>
    /// </list>
    /// Kullanılamayan yeteneğe basılınca ilgili gösterge sallanır.
    /// </summary>
    public sealed class SkillChargeIndicator : MonoBehaviour
    {
        private static readonly Color ShadeColor = new Color(0f, 0f, 0f, 0.6f);

        private PlayerCombat combat;
        private PlayerTeleport teleport;
        private bool desktop;

        // Dokunmatik
        private Image smokeShade;
        private Image throwShade;
        private Image throwButton;
        private TextMeshProUGUI throwCount;
        private Transform smokeTarget;
        private Transform throwTarget;

        // Masaüstü
        private TextMeshProUGUI kunaiLabel;
        private TextMeshProUGUI smokeLabel;

        /// <summary>Masaüstü göstergesini verilen tuvalin sol altına kurar.</summary>
        public static SkillChargeIndicator CreateDesktop(Transform canvas, TMP_FontAsset font)
        {
            var go = new GameObject("SkillHud", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.015f, 0.02f);
            rt.anchorMax = new Vector2(0.3f, 0.16f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var ind = go.AddComponent<SkillChargeIndicator>();
            ind.desktop = true;
            ind.kunaiLabel = ind.Label("Kunai", font, new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            ind.smokeLabel = ind.Label("Smoke", font, new Vector2(0f, 0f), new Vector2(1f, 0.5f));
            ind.throwTarget = ind.kunaiLabel.transform;
            ind.smokeTarget = ind.smokeLabel.transform;
            return ind;
        }

        public void Bind(PlayerCombat playerCombat, PlayerTeleport playerTeleport)
        {
            Unsubscribe();
            combat = playerCombat;
            teleport = playerTeleport;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (combat != null)
                combat.ThrowDenied += OnThrowDenied;
            if (teleport != null)
                teleport.Denied += OnSmokeDenied;
        }

        private void Unsubscribe()
        {
            if (combat != null)
                combat.ThrowDenied -= OnThrowDenied;
            if (teleport != null)
                teleport.Denied -= OnSmokeDenied;
        }

        private void Start()
        {
            // Bind çağrılmadıysa yedek: sahnedeki oyuncuyu bul.
            if (combat == null && teleport == null)
                Bind(FindAnyObjectByType<PlayerCombat>(), FindAnyObjectByType<PlayerTeleport>());
            if (desktop)
                return;

            smokeTarget = Find("SmokeBomb");
            smokeShade = CreateShade(smokeTarget);
            throwTarget = Find("Throw");
            throwShade = CreateShade(throwTarget);
            if (throwTarget != null)
            {
                throwButton = throwTarget.GetComponent<Image>();
                throwCount = CreateCount(throwTarget);
            }
        }

        private void OnThrowDenied() => Shake(throwTarget);
        private void OnSmokeDenied() => Shake(smokeTarget);

        private void Shake(Transform target)
        {
            if (target != null && isActiveAndEnabled)
                StartCoroutine(ShakeRoutine(target));
        }

        private static IEnumerator ShakeRoutine(Transform target)
        {
            var rt = (RectTransform)target;
            Vector2 basePos = rt.anchoredPosition;
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * 10f * (1f - t / 0.25f), 0f);
                yield return null;
            }
            rt.anchoredPosition = basePos;
        }

        private Transform Find(string name)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child.name == name)
                    return child;
            return null;
        }

        private TextMeshProUGUI Label(string name, TMP_FontAsset font, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
                text.font = font;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 34f;
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            text.raycastTarget = false;
            return text;
        }

        private static Image CreateShade(Transform button)
        {
            if (button == null)
                return null;
            var go = new GameObject("CooldownShade", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(button, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            var src = button.GetComponent<Image>();
            img.sprite = src != null ? src.sprite : null;
            img.color = ShadeColor;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = false;
            img.raycastTarget = false;
            img.fillAmount = 0f;
            return img;
        }

        private static TextMeshProUGUI CreateCount(Transform button)
        {
            var go = new GameObject("Count", typeof(RectTransform));
            go.transform.SetParent(button, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.55f, 0.55f);
            rt.anchorMax = new Vector2(1.05f, 1.05f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 40f;
            text.fontStyle = FontStyles.Bold;
            text.outlineWidth = 0.25f;
            text.outlineColor = Color.black;
            text.raycastTarget = false;
            return text;
        }

        private void Update()
        {
            if (desktop)
                UpdateDesktop();
            else
                UpdateTouch();
        }

        private void UpdateTouch()
        {
            if (smokeShade != null && teleport != null)
                smokeShade.fillAmount = teleport.CooldownFraction;
            if (combat == null)
                return;

            int left = combat.KunaiLeft;
            if (throwShade != null)
                throwShade.fillAmount = left >= combat.MaxKunai ? 0f : 1f - combat.KunaiRefillProgress;
            if (throwCount != null)
            {
                throwCount.text = left.ToString();
                throwCount.color = left > 0 ? Color.white : new Color(1f, 0.4f, 0.4f);
            }
            if (throwButton != null)
            {
                Color c = throwButton.color;
                c.a = left > 0 ? 0.55f : 0.3f;
                throwButton.color = c;
            }
        }

        private void UpdateDesktop()
        {
            if (combat != null && kunaiLabel != null)
            {
                int left = combat.KunaiLeft;
                string refill = left < combat.MaxKunai
                    ? $"  <size=75%><color=#BBBBBB>dolum %{Mathf.RoundToInt(combat.KunaiRefillProgress * 100f)}</color></size>"
                    : "";
                kunaiLabel.text = $"KUNAI (K)  {left}/{combat.MaxKunai}{refill}";
                kunaiLabel.color = left > 0 ? Color.white : new Color(1f, 0.45f, 0.45f);
            }
            if (teleport != null && smokeLabel != null)
            {
                float remaining = teleport.CooldownRemaining;
                smokeLabel.text = remaining > 0f ? $"SİS (L)  {remaining:0.0} sn" : "SİS (L)  HAZIR";
                smokeLabel.color = remaining > 0f ? new Color(0.75f, 0.75f, 0.8f) : new Color(0.6f, 1f, 0.7f);
            }
        }
    }
}
