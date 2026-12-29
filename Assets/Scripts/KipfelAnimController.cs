using UnityEngine;

/// <summary>
/// 简单角色移动与动画串联测试脚本（适配 Kipfel_Controller）
/// 操作方式：
///   W / S（或 ↑ / ↓）：前进奔跑 / 后退奔跑
///   A / D（或 ← / →）：左右转向
///   按住 鼠标左键 或 J 键：播放射击（Gunplay）动画
/// </summary>
[RequireComponent(typeof(Animator))]
public class KipfelAnimController : MonoBehaviour
{
    [Header("移动参数")]
    [Tooltip("是否同时实际移动角色（关闭后仅原地测试动画切换）")]
    public bool enableMovement = true;

    [Tooltip("前进速度（米/秒）")]
    public float forwardSpeed = 4.0f;

    [Tooltip("后退速度（米/秒）")]
    public float backwardSpeed = 2.5f;

    [Tooltip("左右转向速度（度/秒）")]
    public float turnSpeed = 150.0f;

    private Animator _animator;

    // 使用 StringToHash 避免每帧字符串哈希开销
    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int IsFiringHash = Animator.StringToHash("IsFiring");

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void Update()
    {
        // 读取键盘与鼠标输入（Legacy Input Manager）
        float moveZ = Input.GetAxisRaw("Vertical");     // W = +1, S = -1, 未按 = 0
        float turnInput = Input.GetAxisRaw("Horizontal"); // D = +1, A = -1
        bool isFiring = Input.GetMouseButton(0) || Input.GetKey(KeyCode.J);

        // 1. 驱动 Animator 参数
        SetFiring(isFiring);
        SetMoveZ(isFiring ? 0f : moveZ);

        // 2. 控制角色实际位移与转向（射击时原地停下）
        if (!enableMovement)
            return;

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

    /// <summary>
    /// 供外部脚本（如塔防 AI / 寻路）调用：设置前后移动动画参数（>0 前跑，<0 后退，0 待机）
    /// </summary>
    public void SetMoveZ(float moveZ)
    {
        if (_animator != null)
        {
            _animator.SetFloat(MoveZHash, moveZ);
        }
    }

    /// <summary>
    /// 供外部脚本（如塔防攻击逻辑）调用：切换射击动画开关
    /// </summary>
    public void SetFiring(bool firing)
    {
        if (_animator != null)
        {
            _animator.SetBool(IsFiringHash, firing);
        }
    }
}
