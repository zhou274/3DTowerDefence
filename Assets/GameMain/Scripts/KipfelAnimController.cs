using UnityEngine;

/// <summary>
/// 领主移动与动画控制器（适配 Kipfel_Controller 与 CharacterWeaponIK）
/// 已升级为《逃离鸭科夫》同款斜俯视 8 向丝滑跑动 + Space 战术滑步冲刺；
/// 完整保留 MoveZ / IsFiring 参数，无缝兼容现有武器 IK 与后续自动锁敌系统。
/// </summary>
[RequireComponent(typeof(Animator))]
public class KipfelAnimController : MonoBehaviour
{
    [Header("移动模式与参数")]
    [Tooltip("开启后为斜俯视 8 向直觉走位（WASD 对应屏幕上下左右）；关闭则退回旧版 A/D 原地转向")]
    public bool useIsometric8WayMovement = true;

    [Tooltip("是否同时实际移动角色（关闭后仅原地测试动画切换）")]
    public bool enableMovement = true;

    [Tooltip("前进/常规跑动速度（米/秒）")]
    public float forwardSpeed = 5.2f;

    [Tooltip("后退/边打边退速度（米/秒）")]
    public float backwardSpeed = 3.2f;

    [Tooltip("8 向移动时的平滑转身速度")]
    public float rotateSpeed = 14f;

    [Tooltip("旧版坦克模式下的左右转向速度（度/秒）")]
    public float turnSpeed = 150.0f;

    [Header("战术滑步 / 冲刺 (Space)")]
    public bool enableDash = true;
    public float dashSpeed = 12.5f;
    public float dashDuration = 0.16f;
    public float dashCooldown = 1.2f;

    [Header("射击测试与自动锁敌接口")]
    [Tooltip("是否允许鼠标左键或 J 键手动测试开火动画")]
    public bool allowManualFireTest = true;

    [Tooltip("手动/自动开火时是否允许继续风筝移动（鸭科夫式边跑边射）")]
    public bool allowMoveWhileFiring = true;

    private Animator _animator;
    private CharacterController _cc;
    private Transform _camTransform;

    private Transform _autoAimTarget;
    private bool _externalFiring;

    private Vector3 _dashDir;
    private float _dashTimer;
    private float _dashCdTimer;

    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int IsFiringHash = Animator.StringToHash("IsFiring");

    public bool IsDashing => _dashTimer > 0f;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _cc = GetComponent<CharacterController>();
    }

    private void Start()
    {
        if (Camera.main != null) _camTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;

        _dashCdTimer = Mathf.Max(0f, _dashCdTimer - Time.deltaTime);

        float inputV = Input.GetAxisRaw("Vertical");
        float inputH = Input.GetAxisRaw("Horizontal");

        bool manualFire = allowManualFireTest && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J));
        bool isFiring = _externalFiring || manualFire;

        SetFiring(isFiring);

        if (!useIsometric8WayMovement)
        {
            HandleLegacyTankMovement(inputV, inputH, isFiring);
            return;
        }

        HandleIsometricMovement(inputV, inputH, isFiring);
    }

    private void HandleIsometricMovement(float inputV, float inputH, bool isFiring)
    {
        Vector3 moveDir = GetCameraRelativeDirection(inputH, inputV);
        bool hasMoveInput = moveDir.sqrMagnitude > 0.01f;

        // Space 触发战术滑步冲刺
        if (enableDash && enableMovement && Input.GetKeyDown(KeyCode.Space) && _dashCdTimer <= 0f && _dashTimer <= 0f)
        {
            _dashDir = hasMoveInput ? moveDir : transform.forward;
            _dashTimer = dashDuration;
            _dashCdTimer = dashCooldown;
        }

        // 确定角色朝向：有自动锁定目标时面向目标（风筝射击），否则面向移动方向
        Vector3 desiredForward = Vector3.zero;
        if (_autoAimTarget != null && isFiring)
        {
            Vector3 toTarget = _autoAimTarget.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f) desiredForward = toTarget.normalized;
        }
        else if (_dashTimer > 0f)
        {
            desiredForward = _dashDir;
        }
        else if (hasMoveInput)
        {
            desiredForward = moveDir;
        }

        if (desiredForward.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(desiredForward, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-rotateSpeed * Time.deltaTime));
        }

        // 计算移动与动画参数 MoveZ
        bool canMoveNow = enableMovement && (!isFiring || allowMoveWhileFiring);
        if (_dashTimer > 0f)
        {
            _dashTimer -= Time.deltaTime;
            MoveWorld(_dashDir * (dashSpeed * Time.deltaTime));
            SetMoveZ(1f);
            return;
        }

        if (canMoveNow && hasMoveInput)
        {
            // 若锁定目标边退边打，根据移动方向与朝向夹角自动播放前跑/后退动画
            float forwardDot = Vector3.Dot(transform.forward, moveDir);
            float moveSpeed = (isFiring && forwardDot < -0.25f) ? backwardSpeed : forwardSpeed;
            MoveWorld(moveDir * (moveSpeed * Time.deltaTime));
            SetMoveZ(forwardDot < -0.25f ? -1f : 1f);
        }
        else
        {
            SetMoveZ(0f);
        }
    }

    private void HandleLegacyTankMovement(float moveZ, float turnInput, bool isFiring)
    {
        SetMoveZ(isFiring ? 0f : moveZ);
        if (!enableMovement) return;

        if (Mathf.Abs(turnInput) > 0.01f)
        {
            transform.Rotate(Vector3.up, turnInput * turnSpeed * Time.deltaTime);
        }

        if (!isFiring && Mathf.Abs(moveZ) > 0.01f)
        {
            float speed = moveZ > 0f ? forwardSpeed : backwardSpeed;
            transform.Translate(Vector3.forward * (moveZ * speed * Time.deltaTime), Space.Self);
        }
    }

    private Vector3 GetCameraRelativeDirection(float h, float v)
    {
        Vector3 raw = new Vector3(h, 0f, v);
        if (raw.sqrMagnitude < 0.01f) return Vector3.zero;
        if (_camTransform == null) return raw.normalized;

        Vector3 camForward = _camTransform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = _camTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        return (camForward * v + camRight * h).normalized;
    }

    private void MoveWorld(Vector3 worldDelta)
    {
        if (_cc != null && _cc.enabled)
        {
            _cc.Move(worldDelta);
        }
        else
        {
            transform.position += worldDelta;
        }
    }

    /// <summary>
    /// 供自动锁敌脚本调用：设置当前自动瞄准的敌人并切换开火状态
    /// </summary>
    public void SetAutoAimTarget(Transform target, bool firing)
    {
        _autoAimTarget = target;
        _externalFiring = firing;
    }

    /// <summary>
    /// 供外部脚本调用：设置前后移动动画参数（>0 前跑，<0 后退，0 待机）
    /// </summary>
    public void SetMoveZ(float moveZ)
    {
        if (_animator != null)
        {
            _animator.SetFloat(MoveZHash, moveZ);
        }
    }

    /// <summary>
    /// 供外部脚本调用：切换射击动画开关
    /// </summary>
    public void SetFiring(bool firing)
    {
        if (_animator != null)
        {
            _animator.SetBool(IsFiringHash, firing);
        }
    }
}
