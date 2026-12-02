using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // Shows the 3D case inside the UI: a dedicated camera renders it to a transparent
    // texture that replaces the flat chest image, so UI effects (fade, shake, glow) still apply.
    public sealed class Case3DView : MonoBehaviour
    {
        private const int CaseLayer = 31; // unused layer, only the preview camera draws it

        [Header("References")]
        [SerializeField] private Transform caseRoot;
        [SerializeField] private Transform lid;
        [SerializeField] private Transform latch;
        [SerializeField] private Image flatImage;

        [Header("View")]
        [SerializeField, Range(-180f, 180f)] private float yaw = 25f;     // 0 = straight from the front
        [SerializeField, Range(-10f, 60f)] private float pitch = 18f;     // looking down
        [SerializeField, Range(0.5f, 1.5f)] private float distance = 0.95f; // smaller = bigger case
        [SerializeField, Min(0f)] private float displaySize = 700f;

        [Header("Motion")]
        [SerializeField, Range(0f, 45f)] private float swayAngle = 14f;
        [SerializeField, Min(0.5f)] private float swayPeriod = 6f;
        // The scene pose is the closed pose. These angles are added to it while opening.
        [SerializeField, Range(-120f, 120f)] private float lidOpenAngle = 70f;
        [SerializeField, Range(-90f, 90f)] private float latchOpenAngle = 25f;

        private Camera previewCamera;
        private RenderTexture texture;
        private Quaternion lidClosedRotation;
        private Quaternion latchClosedRotation;
        private Vector3 focus;
        private float cameraDistance;

        public bool IsReady => previewCamera != null;

        private void Awake()
        {
            if (caseRoot == null) return; // keeps the flat image as a fallback

            foreach (Transform child in caseRoot.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.SetActive(true);
                child.gameObject.layer = CaseLayer;
            }

            Renderer[] renderers = caseRoot.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            if (lid != null) lidClosedRotation = lid.localRotation;
            if (latch != null) latchClosedRotation = latch.localRotation;

            // Frame the case including the opened lid, so nothing gets cut off.
            Bounds bounds = renderers[0].bounds;
            Encapsulate(ref bounds, renderers);
            if (lid != null)
            {
                lid.localRotation = OpenRotation();
                Encapsulate(ref bounds, renderers);
                lid.localRotation = lidClosedRotation;
            }

            Camera main = Camera.main;
            if (main != null) main.cullingMask &= ~(1 << CaseLayer);

            CreateCamera(bounds);
            CreateDisplay();
        }

        private void LateUpdate()
        {
            if (previewCamera == null) return;

            float sway = Mathf.Sin(Time.time * Mathf.PI * 2f / swayPeriod) * swayAngle;
            Quaternion orbit = Quaternion.Euler(pitch, yaw + sway, 0f);
            previewCamera.transform.SetPositionAndRotation(focus + orbit * Vector3.back * cameraDistance, orbit);
        }

        // The latch unclips first, then the lid swings up.
        public Tween CreateOpenTween(float duration)
        {
            Sequence open = DOTween.Sequence();
            if (latch != null)
                open.Append(latch.DOLocalRotateQuaternion(LatchOpenRotation(), duration * 0.3f).SetEase(Ease.OutQuad));
            open.Append(lid.DOLocalRotateQuaternion(OpenRotation(), duration * 0.7f).SetEase(Ease.OutBack));
            return open;
        }

        public bool CanOpenLid => IsReady && lid != null;

        public void ResetLid()
        {
            if (!CanOpenLid) return;
            lid.DOKill();
            lid.localRotation = lidClosedRotation;
            if (latch == null) return;
            latch.DOKill();
            latch.localRotation = latchClosedRotation;
        }

        private Quaternion OpenRotation() => lidClosedRotation * Quaternion.Euler(-lidOpenAngle, 0f, 0f);
        private Quaternion LatchOpenRotation() => latchClosedRotation * Quaternion.Euler(latchOpenAngle, 0f, 0f);

        private static void Encapsulate(ref Bounds bounds, Renderer[] renderers)
        {
            for (int i = 0; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        }

        private void CreateCamera(Bounds bounds)
        {
            texture = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

            previewCamera = new GameObject("case_preview_camera").AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.cullingMask = 1 << CaseLayer;
            previewCamera.allowHDR = false; // HDR targets would lose the transparent background
            previewCamera.fieldOfView = 30f;
            previewCamera.targetTexture = texture;

            focus = bounds.center;
            float radius = Mathf.Max(0.01f, bounds.extents.magnitude);
            cameraDistance = radius / Mathf.Sin(previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * distance;
            previewCamera.nearClipPlane = Mathf.Max(0.01f, cameraDistance - radius * 2f);
            previewCamera.farClipPlane = cameraDistance + radius * 2f;
            LateUpdate();
        }

        private void CreateDisplay()
        {
            var go = new GameObject("ui_image_case_3d", typeof(RectTransform));
            go.layer = gameObject.layer;
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(displaySize, displaySize);

            RawImage image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;

            if (flatImage != null)
            {
                rect.SetSiblingIndex(flatImage.transform.GetSiblingIndex() + 1); // above the glow
                flatImage.enabled = false;
            }
        }

        // The preview camera only renders while the chest is on screen.
        private void OnEnable()
        {
            if (previewCamera != null) previewCamera.enabled = true;
        }

        private void OnDisable()
        {
            if (previewCamera != null) previewCamera.enabled = false;
        }

        private void OnDestroy()
        {
            if (lid != null) lid.DOKill();
            if (latch != null) latch.DOKill();
            if (previewCamera != null) Destroy(previewCamera.gameObject);
            if (texture == null) return;
            texture.Release();
            Destroy(texture);
        }
    }
}
