using TMPro;
using UnityEngine;

namespace SkyParkour
{
    /// <summary>
    /// Short-lived world-space feedback popup that rises and fades on unscaled time.
    /// </summary>
    public class FloatingTextPopup : MonoBehaviour
    {
        private TextMeshPro _tmp;
        private Color _baseColor;
        private Vector3 _startPos;
        private float _elapsed;
        private const float Duration = 0.65f;
        private const float RiseHeight = 0.85f;

        public static void Spawn(Vector3 worldPos, string text, Color color)
        {
            var go = new GameObject("FloatingTextPopup");
            go.transform.position = worldPos + Vector3.up * 0.9f;
            var popup = go.AddComponent<FloatingTextPopup>();
            popup.Initialize(text, color);
        }

        private void Initialize(string text, Color color)
        {
            _tmp = gameObject.AddComponent<TextMeshPro>();
            _tmp.text = text;
            _tmp.fontSize = 4.5f;
            _tmp.fontStyle = FontStyles.Bold;
            _tmp.alignment = TextAlignmentOptions.Center;
            _baseColor = color;
            _tmp.color = _baseColor;
            _startPos = transform.position;
            FaceCamera();
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);
            float eased = Ease.OutCubic(t);

            transform.position = _startPos + Vector3.up * (RiseHeight * eased);
            if (_tmp != null)
            {
                float alpha = 1f - Mathf.Clamp01((t - 0.35f) / 0.65f);
                _tmp.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }

            FaceCamera();

            if (_elapsed >= Duration)
            {
                Destroy(gameObject);
            }
        }

        private void FaceCamera()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
            }
        }
    }
}
