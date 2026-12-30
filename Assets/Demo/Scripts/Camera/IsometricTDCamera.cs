using UnityEngine;

namespace MagicTerritory.CameraSystem
{
    /// <summary>
    /// 《逃离鸭科夫》同款近中距 45° 斜俯视相机（兼顾大比例萌系主角 + 全局纵览）
    /// 功能：
    ///   - 默认人物占屏高约 18~20%，清晰展示 Kipfel 动作与枪械细节
    ///   - 平滑跟随领主 + 轻微移动前瞻
    ///   - 鼠标滚轮平滑缩放（近景 <-> 远景）
    ///   - 按 Tab 键一键切换「全局战术纵览」与「领主跟随」
    ///   - 预留 Shake() 震屏接口，供火炮爆炸/Boss陨石调用
    /// </summary>
    public class IsometricTDCamera : MonoBehaviour
    {
        [Header("跟随目标")]
        [Tooltip("跟随的主角 Transform（留空时自动查找场景中的 KipfelAnimController）")]
        public Transform target;

        [Tooltip("聚焦在主角胸口高度，避免角色偏下")]
        public float focusYOffset = 0.55f;

        [Tooltip("领地中心点（用于全局纵览和边界软限制）")]
        public Vector3 territoryCenter = Vector3.zero;

        [Header("鸭科夫风格 45° 镜头比例")]
        [Range(28f, 65f)]
        [Tooltip("俯仰角（推荐 42°~46°，斜俯视立体感强且看清正面与枪械）")]
        public float pitchAngle = 44f;

        [Tooltip("水平旋转角（0° 时 4 条斜十字辐射路正好指向屏幕四角）")]
        public float yawAngle = 0f;

        [Range(22f, 55f)]
        [Tooltip("偏长焦 FOV（推荐 28°~32°，消除畸变，人物精致饱满）")]
        public float cameraFov = 30f;

        [Tooltip("默认相机距离（10.5 左右对应鸭科夫式人物占比）")]
        public float defaultDistance = 10.5f;

        [Tooltip("滚轮最近/最远缩放距离")]
        public float minDistance = 7.0f;
        public float maxDistance = 28f;
        public float zoomSpeed = 7f;
        public float zoomSmoothTime = 0.12f;

        [Header("跟随平滑与视野边界")]
        public float followSmoothTime = 0.14f;

        [Tooltip("相机焦点最多偏离领地中心的半径（防止主角跑边缘时画面甩出地图）")]
        public float maxFocusRadius = 22f;

        [Header("战术纵览模式 (按 Tab 切换)")]
        public bool overviewMode = false;
        public float overviewDistance = 28f;

        private Camera _cam;
        private float _targetDistance;
        private float _currentDistance;
        private float _zoomVelocity;
        private Vector3 _currentFocusPos;
        private Vector3 _focusVelocity;

        // 震屏状态
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _targetDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
            _currentDistance = _targetDistance;
            if (_cam != null) _cam.fieldOfView = cameraFov;
        }

        private void Start()
        {
            TryFindTarget();
            _currentFocusPos = GetDesiredFocusPosition();
            ApplyCameraTransform(true);
        }

        private void Update()
        {
            if (target == null) TryFindTarget();

            // 按 Tab 切换全局战术纵览视角
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                overviewMode = !overviewMode;
            }

            // 鼠标滚轮缩放
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                overviewMode = false;
                _targetDistance = Mathf.Clamp(_targetDistance - scroll * zoomSpeed * 2.5f, minDistance, maxDistance);
            }
        }

        private void LateUpdate()
        {
            if (_cam != null && !Mathf.Approximately(_cam.fieldOfView, cameraFov))
            {
                _cam.fieldOfView = cameraFov;
            }
            ApplyCameraTransform(false);
        }

        /// <summary>
        /// 触发一次相机微震（供火炮轰炸、自爆魔菇、Boss陨石调用）
        /// </summary>
        public void Shake(float intensity = 0.22f, float duration = 0.18f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(duration, 0.05f);
            _shakeTimer = _shakeDuration;
        }

        private void TryFindTarget()
        {
            if (target != null) return;
            var kipfel = FindObjectOfType<KipfelAnimController>();
            if (kipfel != null)
            {
                target = kipfel.transform;
            }
        }

        private Vector3 GetDesiredFocusPosition()
        {
            if (overviewMode || target == null)
            {
                return territoryCenter + Vector3.up * focusYOffset;
            }

            Vector3 desired = target.position;
            desired.y = territoryCenter.y + focusYOffset;

            Vector3 offsetFromCenter = desired - territoryCenter;
            offsetFromCenter.y = 0f;
            if (offsetFromCenter.magnitude > maxFocusRadius)
            {
                offsetFromCenter = offsetFromCenter.normalized * maxFocusRadius;
            }
            return new Vector3(
                territoryCenter.x + offsetFromCenter.x,
                territoryCenter.y + focusYOffset,
                territoryCenter.z + offsetFromCenter.z
            );
        }

        private void ApplyCameraTransform(bool immediate)
        {
            Vector3 desiredFocus = GetDesiredFocusPosition();
            float desiredDist = overviewMode ? overviewDistance : _targetDistance;

            if (immediate)
            {
                _currentFocusPos = desiredFocus;
                _currentDistance = desiredDist;
            }
            else
            {
                _currentFocusPos = Vector3.SmoothDamp(_currentFocusPos, desiredFocus, ref _focusVelocity, followSmoothTime);
                _currentDistance = Mathf.SmoothDamp(_currentDistance, desiredDist, ref _zoomVelocity, zoomSmoothTime);
            }

            Quaternion rot = Quaternion.Euler(pitchAngle, yawAngle, 0f);
            Vector3 camPos = _currentFocusPos - (rot * Vector3.forward) * _currentDistance;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float damp = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                camPos += Random.insideUnitSphere * (_shakeIntensity * damp);
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = camPos;
            transform.rotation = rot;
        }
    }
}
