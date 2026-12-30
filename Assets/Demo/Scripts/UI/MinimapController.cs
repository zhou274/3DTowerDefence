using UnityEngine;
using UnityEngine.UI;

namespace MagicTerritory.UI
{
    /// <summary>
    /// 左下角圆形战术小地图控制器（《逃离鸭科夫》风格）
    /// 运行时自动创建顶视正交 MinimapCamera、RenderTexture 和左下角圆形遮罩 UI，
    /// 并实时追踪主角 Kipfel 的位置与朝向、主堡核心与四个刷怪口方向。
    /// 无需手动摆放任何 Canvas 或 UI 图片，挂到场景物体上即可生效！
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("追踪目标与范围")]
        [Tooltip("留空时自动查找场景中的 KipfelAnimController")]
        public Transform playerTarget;

        [Tooltip("领地中心点")]
        public Vector3 territoryCenter = Vector3.zero;

        [Tooltip("主堡世界坐标（留空自动查找场景中的 KeepMagicCrystal）")]
        public Transform keepTarget;
        public Vector3 fallbackKeepPosition = new Vector3(0f, 0f, 17.5f);

        [Tooltip("刷怪口位置列表（留空自动查找 SpawnPoint_A_West / SpawnPoint_B_East）")]
        public Transform[] spawnTargets;
        public Vector3[] fallbackSpawnPositions = {
            new Vector3(-9f, 0f, -28f),
            new Vector3( 9f, 0f, -28f)
        };

        [Tooltip("小地图覆盖的世界半径（米），默认 30m 可一眼看全双路纵深防线+主堡+刷怪口")]
        public float minimapWorldRadius = 30f;

        [Header("左下角 UI 尺寸与边距")]
        public float mapDiameter = 188f;
        public Vector2 bottomLeftMargin = new Vector2(24f, 24f);
        public Color borderColor = new Color(0.16f, 0.21f, 0.30f, 0.92f);
        public Color playerDotColor = new Color(1.0f, 0.88f, 0.25f, 1f);
        public Color keepDotColor = new Color(0.35f, 0.88f, 1.0f, 1f);
        public Color spawnDotColor = new Color(0.96f, 0.34f, 0.62f, 0.95f);

        [Header("渲染设置")]
        public int renderTextureSize = 512;
        public float cameraHeight = 48f;

        private Camera _minimapCam;
        private RenderTexture _rt;
        private RectTransform _playerMarker;
        private RectTransform _keepMarker;
        private RectTransform[] _spawnMarkers;
        private GameObject _canvasRoot;

        private void Start()
        {
            TryFindPlayer();
            TryFindLandmarks();
            CreateMinimapCamera();
            CreateMinimapUI();
        }

        private void LateUpdate()
        {
            if (playerTarget == null) TryFindPlayer();
            UpdateMarkers();
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
            }
        }

        private void TryFindPlayer()
        {
            if (playerTarget != null) return;
            var kipfel = FindObjectOfType<KipfelAnimController>();
            if (kipfel != null) playerTarget = kipfel.transform;
        }

        private void TryFindLandmarks()
        {
            if (keepTarget == null)
            {
                GameObject keepObj = GameObject.Find("KeepMagicCrystal");
                if (keepObj != null) keepTarget = keepObj.transform;
            }

            if (spawnTargets == null || spawnTargets.Length == 0)
            {
                var found = new System.Collections.Generic.List<Transform>();
                GameObject spA = GameObject.Find("SpawnPoint_A_West");
                GameObject spB = GameObject.Find("SpawnPoint_B_East");
                if (spA != null) found.Add(spA.transform);
                if (spB != null) found.Add(spB.transform);
                if (found.Count > 0) spawnTargets = found.ToArray();
            }
        }

        private void CreateMinimapCamera()
        {
            GameObject camObj = new GameObject("MinimapCamera");
            camObj.transform.SetParent(transform, false);
            camObj.transform.position = territoryCenter + Vector3.up * cameraHeight;
            camObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            _minimapCam = camObj.AddComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = minimapWorldRadius;
            _minimapCam.nearClipPlane = 1f;
            _minimapCam.farClipPlane = cameraHeight + 30f;
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = new Color(0.28f, 0.48f, 0.34f, 1f);
            _minimapCam.depth = -10;
            _minimapCam.allowHDR = false;
            _minimapCam.allowMSAA = false;

            _rt = new RenderTexture(renderTextureSize, renderTextureSize, 16, RenderTextureFormat.ARGB32);
            _rt.name = "MinimapRT";
            _rt.filterMode = FilterMode.Bilinear;
            _rt.Create();
            _minimapCam.targetTexture = _rt;
        }

        private void CreateMinimapUI()
        {
            _canvasRoot = new GameObject("MinimapCanvas");
            Canvas canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasRoot.AddComponent<GraphicRaycaster>();

            Sprite circleSprite = CreateCircleSprite(128);
            Sprite arrowSprite = CreateArrowSprite(64);

            // 1. 外圈装饰边框（锚点固定在左下角）
            GameObject frameObj = new GameObject("MinimapFrame");
            frameObj.transform.SetParent(_canvasRoot.transform, false);
            Image frameImg = frameObj.AddComponent<Image>();
            frameImg.sprite = circleSprite;
            frameImg.color = borderColor;

            RectTransform frameRect = frameObj.GetComponent<RectTransform>();
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.zero;
            frameRect.pivot = Vector2.zero;
            frameRect.sizeDelta = new Vector2(mapDiameter + 12f, mapDiameter + 12f);
            frameRect.anchoredPosition = bottomLeftMargin;

            // 2. 圆形遮罩容器
            GameObject maskObj = new GameObject("CircleMask");
            maskObj.transform.SetParent(frameObj.transform, false);
            Image maskImg = maskObj.AddComponent<Image>();
            maskImg.sprite = circleSprite;
            maskImg.color = Color.white;
            Mask mask = maskObj.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            RectTransform maskRect = maskObj.GetComponent<RectTransform>();
            maskRect.anchorMin = new Vector2(0.5f, 0.5f);
            maskRect.anchorMax = new Vector2(0.5f, 0.5f);
            maskRect.pivot = new Vector2(0.5f, 0.5f);
            maskRect.sizeDelta = new Vector2(mapDiameter, mapDiameter);
            maskRect.anchoredPosition = Vector2.zero;

            // 3. 实时小地图画面 RawImage
            GameObject rawObj = new GameObject("MapImage");
            rawObj.transform.SetParent(maskObj.transform, false);
            RawImage raw = rawObj.AddComponent<RawImage>();
            raw.texture = _rt;
            RectTransform rawRect = rawObj.GetComponent<RectTransform>();
            rawRect.anchorMin = Vector2.zero;
            rawRect.anchorMax = Vector2.one;
            rawRect.offsetMin = Vector2.zero;
            rawRect.offsetMax = Vector2.zero;

            // 4. 刷怪口指示红点（自动匹配当前地图刷怪口数量）
            int spawnCount = (spawnTargets != null && spawnTargets.Length > 0)
                ? spawnTargets.Length
                : (fallbackSpawnPositions != null ? fallbackSpawnPositions.Length : 0);
            _spawnMarkers = new RectTransform[spawnCount];
            for (int i = 0; i < spawnCount; i++)
            {
                _spawnMarkers[i] = CreateIcon($"SpawnDot_{i}", maskObj.transform, circleSprite, spawnDotColor, 12f);
            }

            // 5. 北侧主堡天蓝图标
            _keepMarker = CreateIcon("KeepDot", maskObj.transform, circleSprite, keepDotColor, 14f);

            // 6. 主角金色方向箭头图标
            _playerMarker = CreateIcon("PlayerArrow", maskObj.transform, arrowSprite, playerDotColor, 18f);
        }

        private Vector2 WorldToMinimapPos(Vector3 worldPos, float uiRadius, float clampPadding = 8f)
        {
            Vector3 delta = worldPos - territoryCenter;
            Vector2 uiPos = new Vector2(delta.x, delta.z) / minimapWorldRadius * uiRadius;
            float maxR = Mathf.Max(4f, uiRadius - clampPadding);
            if (uiPos.magnitude > maxR)
            {
                uiPos = uiPos.normalized * maxR;
            }
            return uiPos;
        }

        private void UpdateMarkers()
        {
            if (_playerMarker == null) return;

            float uiRadius = mapDiameter * 0.5f;

            // 更新刷怪口图标位置
            if (_spawnMarkers != null)
            {
                for (int i = 0; i < _spawnMarkers.Length; i++)
                {
                    Vector3 worldPos = (spawnTargets != null && i < spawnTargets.Length && spawnTargets[i] != null)
                        ? spawnTargets[i].position
                        : fallbackSpawnPositions[i];
                    _spawnMarkers[i].anchoredPosition = WorldToMinimapPos(worldPos, uiRadius, 9f);
                }
            }

            // 更新主堡图标位置
            if (_keepMarker != null)
            {
                Vector3 keepPos = keepTarget != null ? keepTarget.position : fallbackKeepPosition;
                _keepMarker.anchoredPosition = WorldToMinimapPos(keepPos, uiRadius, 8f);
            }

            // 更新主角位置与朝向
            if (playerTarget != null)
            {
                _playerMarker.anchoredPosition = WorldToMinimapPos(playerTarget.position, uiRadius, 8f);

                // 角色朝向映射到小地图箭头旋转
                float yaw = playerTarget.eulerAngles.y;
                _playerMarker.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }
        }

        private static RectTransform CreateIcon(string name, Transform parent, Sprite sprite, Color color, float size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateArrowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f; // -1..1
                    float ny = (y + 0.5f) / size * 2f - 1f; // -1..1 (+Y 朝上)
                    // 简洁三角形方向箭头
                    bool inside = ny <= 0.85f && ny >= -0.75f && Mathf.Abs(nx) <= (0.85f - ny) * 0.52f && ny > -0.45f + Mathf.Abs(nx) * 0.45f;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
