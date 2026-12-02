using System;
using System.Collections.Generic;
using CaseOpening.Data;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseOpening.UI
{
    // 3D stage of the gun case: a tinted copy of the chest, its own camera and the weapon that
    // rises out of it. Renders into a transparent texture shown by a RawImage (same idea as Case3DView),
    // so the UI glow, fireworks and texts layer around it.
    public sealed class GunCaseStage : MonoBehaviour
    {
        private const int StageLayer = 30;               // only the stage camera draws this layer
        private const float FieldOfView = 30f;
        private const float WorldOffset = 60f;           // keeps the copy away from the Gold Case
        private const float ShakeTime = 0.9f;
        private const float LatchTime = 0.2f;
        private const float LidTime = 0.5f;

        [Header("Chest view")]
        [SerializeField, Range(-180f, 180f)] private float yaw = 25f;
        [SerializeField, Range(-10f, 60f)] private float pitch = 18f;
        [SerializeField, Range(0f, 45f)] private float swayAngle = 14f;
        [SerializeField, Min(0.5f)] private float swayPeriod = 6f;

        [Header("Motion")]
        [SerializeField, Range(0f, 120f)] private float lidOpenAngle = 70f;
        [SerializeField, Range(-90f, 90f)] private float latchOpenAngle = 25f;
        [SerializeField, Range(0.8f, 3f)] private float weaponLength = 1.7f;   // in chest widths
        [SerializeField, Min(1f)] private float spinSeconds = 12f;               // one turn while on display

        private readonly List<Material> ownedMaterials = new List<Material>();

        private RawImage display;
        private RenderTexture texture;
        private Camera stageCamera;
        private Light rimLight;
        private Transform worldRoot;
        private Transform caseRoot;
        private Transform lid;
        private Transform latch;
        private Transform weaponHolder;
        private Transform weaponSpin;

        private Vector3 caseHome;
        private Vector3 caseScale;
        private Quaternion lidClosed;
        private Quaternion latchClosed;
        private Vector3 caseCenter;
        private float caseWidth;
        private float caseHeight;
        private float aspect;

        private Vector3 idleFocus;
        private float idleViewHeight;
        private Vector3 focus;
        private float viewHeight;
        private float swayWeight = 1f;
        private float weaponFinalScale;
        private bool ready;

        public bool IsReady => ready;

        public static GunCaseStage Create(RectTransform parent, Transform sourceCase, Vector2 size, Color tint)
        {
            var go = new GameObject("ui_image_gun_stage", typeof(RectTransform), typeof(RawImage));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            var stage = go.AddComponent<GunCaseStage>();
            stage.Build(sourceCase, size, tint);
            return stage;
        }

        // ---------- Build ----------

        private void Build(Transform sourceCase, Vector2 size, Color tint)
        {
            if (sourceCase == null) return;

            worldRoot = new GameObject("gun_case_world").transform;

            GameObject copy = Instantiate(sourceCase.gameObject);
            copy.name = "GunCaseRoot";
            caseRoot = copy.transform;
            caseRoot.SetParent(worldRoot, false);
            caseRoot.SetPositionAndRotation(sourceCase.position + Vector3.right * WorldOffset, sourceCase.rotation);
            caseScale = caseRoot.localScale;
            caseHome = caseRoot.position;

            foreach (Transform child in caseRoot.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.SetActive(true);
                child.gameObject.layer = StageLayer;
            }

            Renderer[] renderers = caseRoot.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning("GunCaseStage: the chest copy has no renderers.");
                return;
            }

            TintChest(renderers, tint);

            lid = FindDeep(caseRoot, "Case_Top");
            latch = FindDeep(caseRoot, "Fastener");
            if (lid != null) lidClosed = lid.localRotation;
            if (latch != null) latchClosed = latch.localRotation;

            Bounds closed = BoundsOf(renderers);
            Bounds open = closed;
            if (lid != null)
            {
                lid.localRotation = LidOpenRotation();
                open = BoundsOf(renderers);
                lid.localRotation = lidClosed;
            }

            caseCenter = closed.center;
            caseWidth = Mathf.Max(0.01f, Mathf.Max(closed.size.x, closed.size.z));
            caseHeight = Mathf.Max(0.01f, closed.size.y);
            aspect = size.x / Mathf.Max(1f, size.y);

            // Chest fills about 45% of the width, and the opened lid must still fit vertically.
            idleViewHeight = Mathf.Max(caseWidth / 0.45f / aspect, open.size.y / 0.6f);
            idleFocus = Vector3.Lerp(closed.center, open.center, 0.5f);
            focus = idleFocus;
            viewHeight = idleViewHeight;

            Camera main = Camera.main;
            if (main != null) main.cullingMask &= ~(1 << StageLayer);

            texture = new RenderTexture(Mathf.RoundToInt(size.x), Mathf.RoundToInt(size.y), 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            stageCamera = new GameObject("gun_stage_camera").AddComponent<Camera>();
            stageCamera.transform.SetParent(worldRoot, false);
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = Color.clear;
            stageCamera.cullingMask = 1 << StageLayer;
            stageCamera.allowHDR = false; // an HDR target would lose the transparent background
            stageCamera.fieldOfView = FieldOfView;
            stageCamera.targetTexture = texture;

            rimLight = new GameObject("gun_stage_light").AddComponent<Light>();
            rimLight.transform.SetParent(worldRoot, false);
            rimLight.type = LightType.Point;
            rimLight.shadows = LightShadows.None;
            rimLight.range = caseWidth * 8f;
            rimLight.intensity = 0f;
            rimLight.transform.position = caseCenter + new Vector3(0f, caseHeight * 1.4f, -caseWidth * 0.9f);

            display = GetComponent<RawImage>();
            display.texture = texture;
            display.raycastTarget = false;

            ready = true;
            UpdateCamera();
        }

        private void TintChest(Renderer[] renderers, Color tint)
        {
            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.materials; // per-renderer copies, the Gold Case keeps its look
                for (int i = 0; i < materials.Length; i++)
                {
                    ownedMaterials.Add(materials[i]);
                    if (materials[i].HasProperty("_BaseColor"))
                        materials[i].SetColor("_BaseColor", materials[i].GetColor("_BaseColor") * tint);
                }
            }
        }

        // ---------- Play ----------

        // Shake, unlatch, lid up, burst, weapon rises and takes the stage while the chest drops away.
        public void PlayOpen(GunCaseData.Weapon weapon, Color color, Action onBurst, Action onShowcase)
        {
            ResetStage();
            if (!ready || !PrepareWeapon(weapon))
            {
                onBurst?.Invoke();
                onShowcase?.Invoke();
                return;
            }

            float burstTime = ShakeTime + LatchTime + LidTime;
            float finalLength = weaponLength * caseWidth * weapon.SizeMultiplier;
            Vector3 showFocus = idleFocus + Vector3.up * (caseHeight * 0.9f);
            float showViewHeight = Mathf.Max(finalLength / 0.74f / aspect, caseHeight * 1.6f);

            rimLight.color = color;

            Sequence seq = DOTween.Sequence().SetId(this).SetLink(gameObject);

            // Build-up: the chest shakes and glows from the inside.
            seq.Insert(0f, caseRoot.DOShakePosition(ShakeTime, caseWidth * 0.05f, 30, 90f, false, true));
            seq.Insert(0f, caseRoot.DOPunchScale(caseScale * 0.07f, ShakeTime, 8, 0.6f));
            seq.Insert(0f, DOTween.To(() => rimLight.intensity, v => rimLight.intensity = v, 3.5f, burstTime).SetEase(Ease.InQuad));

            // Latch unclips, lid swings up.
            if (latch != null)
                seq.Insert(ShakeTime, latch.DOLocalRotateQuaternion(LatchOpenRotation(), LatchTime).SetEase(Ease.OutQuad));
            if (lid != null)
                seq.Insert(ShakeTime + LatchTime, lid.DOLocalRotateQuaternion(LidOpenRotation(), LidTime).SetEase(Ease.OutBack));

            // Burst: the weapon shoots out, spins up and settles in the middle of the frame.
            seq.InsertCallback(burstTime, () =>
            {
                weaponHolder.gameObject.SetActive(true);
                onBurst?.Invoke();
            });
            seq.Insert(burstTime, weaponHolder.DOMove(showFocus, 1.1f).SetEase(Ease.OutCubic));
            seq.Insert(burstTime, weaponHolder.DOScale(weaponFinalScale, 1.2f).SetEase(Ease.InOutCubic)); // slow start: the camera zooms out first, no overshoot
            seq.Insert(burstTime, weaponSpin.DOLocalRotate(new Vector3(0f, 540f, 0f), 1.3f, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
            seq.Insert(burstTime, DOTween.To(() => focus, v => focus = v, showFocus, 1.2f).SetEase(Ease.OutCubic));
            seq.Insert(burstTime, DOTween.To(() => viewHeight, v => viewHeight = v, showViewHeight, 1.2f).SetEase(Ease.OutCubic));
            seq.Insert(burstTime, DOTween.To(() => swayWeight, v => swayWeight = v, 0.35f, 1.2f));
            seq.Insert(burstTime, DOTween.To(() => rimLight.intensity, v => rimLight.intensity = v, 12f, 0.12f));
            seq.Insert(burstTime + 0.12f, DOTween.To(() => rimLight.intensity, v => rimLight.intensity = v, 2.5f, 0.9f));

            // The chest drops out of the frame.
            seq.Insert(burstTime + 0.15f, caseRoot.DOMove(caseHome + Vector3.down * (caseHeight * 2.4f), 0.75f).SetEase(Ease.InBack));
            seq.InsertCallback(burstTime + 0.95f, () => caseRoot.gameObject.SetActive(false));

            seq.InsertCallback(burstTime + 1.3f, () =>
            {
                StartDisplayLoops(showFocus);
                onShowcase?.Invoke();
            });
        }

        public void ResetStage()
        {
            DOTween.Kill(this);
            DestroyWeapon();
            if (!ready) return;

            caseRoot.gameObject.SetActive(true);
            caseRoot.position = caseHome;
            caseRoot.localScale = caseScale;
            if (lid != null) lid.localRotation = lidClosed;
            if (latch != null) latch.localRotation = latchClosed;

            rimLight.intensity = 0f;
            swayWeight = 1f;
            focus = idleFocus;
            viewHeight = idleViewHeight;
        }

        private void StartDisplayLoops(Vector3 showFocus)
        {
            if (weaponHolder == null) return;
            weaponSpin.DOLocalRotate(new Vector3(0f, 360f, 0f), spinSeconds, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Incremental).SetId(this).SetLink(gameObject);
            weaponHolder.DOMoveY(showFocus.y + caseWidth * 0.04f, 1.8f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetId(this).SetLink(gameObject);
        }

        // ---------- Weapon ----------

        private bool PrepareWeapon(GunCaseData.Weapon weapon)
        {
            DestroyWeapon();
            if (weapon == null || weapon.Prefab == null) return false;

            GameObject instance = Instantiate(weapon.Prefab);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // FBX files can carry cameras, lights and animators; none of them belong on the stage.
            foreach (Camera extra in instance.GetComponentsInChildren<Camera>(true)) Destroy(extra);
            foreach (Light extra in instance.GetComponentsInChildren<Light>(true)) Destroy(extra);
            foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = StageLayer;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogError("GunCaseStage: '" + weapon.DisplayName + "' has no renderers.");
                Destroy(instance);
                return false;
            }
            ApplyMaterial(renderers, weapon.Material);

            // Lay the longest side horizontally so every weapon is shown the same way up.
            Quaternion orient = Quaternion.identity;
            if (weapon.AutoOrient)
            {
                Vector3 size = BoundsOf(renderers).size;
                if (size.y > size.x && size.y >= size.z) orient = Quaternion.Euler(0f, 0f, -90f);
                else if (size.z > size.x) orient = Quaternion.Euler(0f, 90f, 0f);
            }
            instance.transform.rotation = Quaternion.Euler(weapon.EulerOffset) * orient;

            // Center the model on the pivot, so it spins around its middle.
            Bounds bounds = BoundsOf(renderers);
            instance.transform.position = -bounds.center;
            float longest = Mathf.Max(0.0001f, bounds.size.x, bounds.size.y, bounds.size.z);
            weaponFinalScale = weaponLength * caseWidth * weapon.SizeMultiplier / longest;

            Vector3 localPosition = instance.transform.position;
            Quaternion localRotation = instance.transform.rotation;

            weaponHolder = new GameObject("weapon_holder").transform;
            weaponHolder.SetParent(worldRoot, false);
            weaponHolder.SetPositionAndRotation(caseCenter, Quaternion.Euler(10f, 0f, -7f));
            weaponHolder.localScale = Vector3.one * weaponFinalScale * 0.06f;

            weaponSpin = new GameObject("weapon_spin").transform;
            weaponSpin.SetParent(weaponHolder, false);

            instance.transform.SetParent(weaponSpin, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;

            weaponHolder.gameObject.SetActive(false);
            return true;
        }

        private static void ApplyMaterial(Renderer[] renderers, Material material)
        {
            if (material == null) return;
            foreach (Renderer renderer in renderers)
            {
                var materials = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
        }

        private void DestroyWeapon()
        {
            if (weaponHolder != null) Destroy(weaponHolder.gameObject);
            weaponHolder = null;
            weaponSpin = null;
        }

        // ---------- Camera ----------

        private void LateUpdate()
        {
            if (ready) UpdateCamera();
        }

        private void UpdateCamera()
        {
            float sway = Mathf.Sin(Time.time * Mathf.PI * 2f / swayPeriod) * swayAngle * swayWeight;
            Quaternion orbit = Quaternion.Euler(pitch, yaw + sway, 0f);
            float distance = viewHeight * 0.5f / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float depth = caseWidth * 3.5f;

            stageCamera.transform.SetPositionAndRotation(focus + orbit * Vector3.back * distance, orbit);
            stageCamera.nearClipPlane = Mathf.Max(0.01f, distance - depth);
            stageCamera.farClipPlane = distance + depth;
        }

        // ---------- Helpers ----------

        private Quaternion LidOpenRotation() => lidClosed * Quaternion.Euler(-lidOpenAngle, 0f, 0f);
        private Quaternion LatchOpenRotation() => latchClosed * Quaternion.Euler(latchOpenAngle, 0f, 0f);

        private static Bounds BoundsOf(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static Transform FindDeep(Transform root, string childName)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == childName) return child;
            return null;
        }

        private void OnEnable()
        {
            if (worldRoot != null) worldRoot.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (worldRoot != null) worldRoot.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
            if (worldRoot != null) Destroy(worldRoot.gameObject);
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
            if (texture == null) return;
            texture.Release();
            Destroy(texture);
        }
    }
}
