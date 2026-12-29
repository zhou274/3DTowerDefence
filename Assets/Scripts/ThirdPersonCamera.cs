using UnityEngine;

/// <summary>
/// 轻量第三人称跟随相机（直接挂到 Main Camera 上即可使用）
/// 特性：
///   1. 自动跟随目标角色身后上方（适配 Kipfel 身高比例）
///   2. 按住【鼠标右键】拖动可自由环绕旋转视角（不与左键射击冲突）
///   3. 【鼠标滚轮】拉近/拉远镜头距离
///   4. 角色移动/转向时平滑自动回正到背后（可在 Inspector 开关）
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("跟随目标（不填会自动查找 KipfelAnimController）")]
    public Transform target;

    [Tooltip("注视点相对角色脚底的高度偏移（Kipfel 约 1.1~1.2 刚好在胸口/肩膀）")]
    public float lookAtHeight = 1.15f;

    [Header("距离与缩放")]
    [Tooltip("相机默认距离")]
    public float distance = 3.2f;
    public float minDistance = 1.5f;
    public float maxDistance = 8.0f;
    public float zoomSpeed = 2.5f;

    [Header("视角旋转（按住鼠标右键拖动）")]
    public float mouseSensitivityX = 3.0f;
    public float mouseSensitivityY = 2.0f;
    public float minPitch = -10.0f;
    public float maxPitch = 65.0f;

    [Header("跟随平滑度")]
    [Tooltip("位置跟随平滑速度")]
    public float positionSmoothSpeed = 10.0f;

    [Tooltip("松开右键且角色移动/转向时，是否自动平滑回正到角色背后")]
    public bool autoAlignBehindTarget = true;

    [Tooltip("自动回正到角色背后的速度")]
    public float autoAlignSpeed = 4.0f;

    private float _yaw;
    private float _pitch = 18.0f;

    private void Start()
    {
        // 如果没在 Inspector 手动拖入 Target，自动查找场景里的 KipfelAnimController
        if (target == null)
        {
            KipfelAnimController controller = FindObjectOfType<KipfelAnimController>();
            if (controller != null)
            {
                target = controller.transform;
            }
        }

        if (target != null)
        {
            _yaw = target.eulerAngles.y;
            SnapToTarget();
        }
    }

    // 相机必须在 LateUpdate 中更新，确保在角色 Update 移动之后再计算位置，避免画面抖动
    private void LateUpdate()
    {
        if (target == null)
            return;

        // 1. 滚轮缩放距离
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);
        }

        // 2. 按住鼠标右键自由旋转视角；松开右键且有移动输入时自动平滑回正到角色背后
        if (Input.GetMouseButton(1))
        {
            _yaw += Input.GetAxis("Mouse X") * mouseSensitivityX;
            _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivityY;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }
        else if (autoAlignBehindTarget)
        {
            bool hasMoveOrTurn =
                Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f ||
                Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f;

            if (hasMoveOrTurn)
            {
                _yaw = Mathf.LerpAngle(_yaw, target.eulerAngles.y, autoAlignSpeed * Time.deltaTime);
            }
        }

        // 3. 计算目标位置并平滑插值
        Vector3 lookAtPoint = target.position + Vector3.up * lookAtHeight;
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 desiredPosition = lookAtPoint - (rotation * Vector3.forward) * distance;

        transform.position = Vector3.Lerp(transform.position, desiredPosition, 1f - Mathf.Exp(-positionSmoothSpeed * Time.deltaTime));
        transform.LookAt(lookAtPoint);
    }

    private void SnapToTarget()
    {
        Vector3 lookAtPoint = target.position + Vector3.up * lookAtHeight;
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        transform.position = lookAtPoint - (rotation * Vector3.forward) * distance;
        transform.LookAt(lookAtPoint);
    }
}
