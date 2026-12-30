using UnityEngine;

/// <summary>
/// 通用角色武器 IK 控制器（挂在带 Animator 的任意 Humanoid 角色上）
/// 不写死任何具体枪械尺寸，所有姿势偏移、抓点、左右手权重与动画覆盖均从当前装备的 WeaponItem 读取。
/// 支持：步枪（双手）、双手手枪、单手手枪（左手自动自由摆动）、空手收枪以及运行时随时切换武器。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Animator))]
public class CharacterWeaponIK : MonoBehaviour
{
    public enum PreviewPose { Idle, Run, Aim }

    [Header("通用武器插槽与当前武器")]
    [Tooltip("角色身上的空武器插槽（缩放保持 1,1,1）")]
    public Transform weaponSocket;

    [Tooltip("当前装备的武器（留空时会自动查找 WeaponSocket 下的 WeaponItem）")]
    public WeaponItem currentWeapon;

    [Header("过渡与编辑预览")]
    [Tooltip("姿势切换及换枪时的平滑速度")]
    public float poseBlendSpeed = 12f;

    [Tooltip("编辑模式下（未点 Play）预览哪个姿势，方便调新武器参数")]
    public PreviewPose editModePreview = PreviewPose.Idle;

    private Animator _animator;
    private Transform _chest;
    private RuntimeAnimatorController _defaultController;

    private Vector3 _currentOffset;
    private Vector3 _currentEuler;
    private bool _poseInitialized;
    private bool _updatedInIKThisFrame;

    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int IsFiringHash = Animator.StringToHash("IsFiring");

    private void Awake()
    {
        CacheReferences();
        if (_animator != null && _defaultController == null)
        {
            _defaultController = _animator.runtimeAnimatorController;
        }
    }

    private void OnEnable()
    {
        CacheReferences();
    }

    private void Start()
    {
        CacheReferences();
        if (currentWeapon != null)
        {
            ApplyWeaponLocalAlignment(currentWeapon);
            ApplyWeaponController(currentWeapon);
            _currentOffset = currentWeapon.idleOffset;
            _currentEuler = currentWeapon.idleEuler;
            _poseInitialized = true;
            UpdateWeaponSocketTransform(1f);
        }
    }

    private void Update()
    {
        // 编辑模式下实时预览当前武器的朝向修正与 Idle / Run / Aim 姿态
        if (!Application.isPlaying)
        {
            if (weaponSocket == null || currentWeapon == null) CacheReferences();
            if (currentWeapon != null) ApplyWeaponLocalAlignment(currentWeapon);
            UpdateWeaponSocketTransform(1f);
        }
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;

        // 兜底：若 Animator Layer 未勾选 IK Pass，保证武器依然跟随角色和参数变化
        if (!_updatedInIKThisFrame)
        {
            float blendT = 1f - Mathf.Exp(-poseBlendSpeed * Time.deltaTime);
            UpdateWeaponSocketTransform(blendT);
        }
        _updatedInIKThisFrame = false;
    }

    /// <summary>
    /// 运行时一键切换武器（可传武器 Prefab 资产，也可传场景里已存在的武器实例）
    /// </summary>
    public void EquipWeapon(WeaponItem weaponAssetOrInstance)
    {
        if (weaponAssetOrInstance == null)
        {
            UnequipWeapon();
            return;
        }

        CacheReferences();
        EnsureWeaponSocket();

        // 清理或隐藏旧武器
        if (currentWeapon != null && currentWeapon != weaponAssetOrInstance)
        {
            currentWeapon.gameObject.SetActive(false);
        }

        // 判断传入的是 Prefab 还是场景中已有实例
        WeaponItem targetInstance;
        if (!weaponAssetOrInstance.gameObject.scene.IsValid())
        {
            targetInstance = Instantiate(weaponAssetOrInstance, weaponSocket);
            targetInstance.name = weaponAssetOrInstance.name;
        }
        else
        {
            targetInstance = weaponAssetOrInstance;
            targetInstance.transform.SetParent(weaponSocket, false);
            targetInstance.gameObject.SetActive(true);
        }

        currentWeapon = targetInstance;
        ApplyWeaponLocalAlignment(currentWeapon);
        ApplyWeaponController(currentWeapon);

        if (!_poseInitialized)
        {
            _currentOffset = currentWeapon.idleOffset;
            _currentEuler = currentWeapon.idleEuler;
            _poseInitialized = true;
            UpdateWeaponSocketTransform(1f);
        }
    }

    /// <summary>
    /// 按 WeaponItem 上的 BarrelAxis / WeaponScale / RightHandGrip 自动在 WeaponSocket 内摆正武器
    /// </summary>
    public void ApplyWeaponLocalAlignment(WeaponItem weapon)
    {
        if (weapon == null || weaponSocket == null) return;
        Transform wt = weapon.transform;
        if (wt.parent != weaponSocket) return;

        Quaternion rot = weapon.GetLocalCorrectionRotation();
        float sc = Mathf.Max(0.01f, weapon.weaponScale);
        wt.localRotation = rot;
        wt.localScale = Vector3.one * sc;

        if (weapon.pivotAtRightHandGrip && weapon.rightHandGrip != null)
        {
            Vector3 gripInWeapon = wt.InverseTransformPoint(weapon.rightHandGrip.position);
            wt.localPosition = -(rot * (gripInWeapon * sc));
        }
        else
        {
            wt.localPosition = Vector3.zero;
        }
    }

    /// <summary>
    /// 收起武器进入空手状态（自动恢复角色默认动画，双手 IK 停止生效）
    /// </summary>
    public void UnequipWeapon()
    {
        if (currentWeapon != null)
        {
            currentWeapon.gameObject.SetActive(false);
            currentWeapon = null;
        }

        if (Application.isPlaying && _animator != null && _defaultController != null)
        {
            _animator.runtimeAnimatorController = _defaultController;
        }
    }

    private void ApplyWeaponController(WeaponItem weapon)
    {
        if (!Application.isPlaying || _animator == null) return;

        if (_defaultController == null)
        {
            _defaultController = _animator.runtimeAnimatorController;
        }

        // 武器配了专属 OverrideController（如手枪动画）则切换，否则恢复角色默认状态机
        if (weapon.overrideController != null)
        {
            _animator.runtimeAnimatorController = weapon.overrideController;
        }
        else if (_defaultController != null)
        {
            _animator.runtimeAnimatorController = _defaultController;
        }
    }

    // Unity 原生 IK 核心：先同步武器位置，再按当前武器的配置把右手/左手吸到抓点上
    private void OnAnimatorIK(int layerIndex)
    {
        if (!Application.isPlaying || _animator == null || !_animator.isHuman)
            return;

        if (currentWeapon == null || !currentWeapon.gameObject.activeInHierarchy || weaponSocket == null)
            return;

        float blendT = 1f - Mathf.Exp(-poseBlendSpeed * Time.deltaTime);
        UpdateWeaponSocketTransform(blendT);
        _updatedInIKThisFrame = true;

        Vector3 chestPos = GetChestWorldPosition();
        Quaternion bodyRot = transform.rotation;

        // 1. 右手 IK
        bool useRightHand = currentWeapon.rightHandGrip != null && currentWeapon.rightHandWeight > 0.001f;
        if (useRightHand)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, currentWeapon.rightHandWeight);
            _animator.SetIKPosition(AvatarIKGoal.RightHand, currentWeapon.rightHandGrip.position);

            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, currentWeapon.handRotationWeight * currentWeapon.rightHandWeight);
            _animator.SetIKRotation(AvatarIKGoal.RightHand, currentWeapon.rightHandGrip.rotation);

            Vector3 rightElbowHint = chestPos + bodyRot * new Vector3(0.32f, -0.10f, -0.04f);
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, currentWeapon.elbowHintWeight * currentWeapon.rightHandWeight);
            _animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint);
        }

        // 2. 左手 IK（单手手枪把 leftHandGrip 留空或 leftHandWeight 设为 0，左手就会完全自由摆动！）
        bool useLeftHand = currentWeapon.leftHandGrip != null && currentWeapon.leftHandWeight > 0.001f;
        if (useLeftHand)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, currentWeapon.leftHandWeight);
            _animator.SetIKPosition(AvatarIKGoal.LeftHand, currentWeapon.leftHandGrip.position);

            _animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, currentWeapon.handRotationWeight * currentWeapon.leftHandWeight);
            _animator.SetIKRotation(AvatarIKGoal.LeftHand, currentWeapon.leftHandGrip.rotation);

            Vector3 leftElbowHint = chestPos + bodyRot * new Vector3(-0.32f, -0.10f, 0.04f);
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, currentWeapon.elbowHintWeight * currentWeapon.leftHandWeight);
            _animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbowHint);
        }
    }

    private void UpdateWeaponSocketTransform(float blendT)
    {
        if (weaponSocket == null || currentWeapon == null) return;

        ApplyWeaponLocalAlignment(currentWeapon);

        bool isFiring = false;
        bool isMoving = false;
        if (Application.isPlaying && _animator != null && _animator.runtimeAnimatorController != null)
        {
            isFiring = _animator.GetBool(IsFiringHash);
            isMoving = Mathf.Abs(_animator.GetFloat(MoveZHash)) > 0.1f;
        }
        else if (!Application.isPlaying)
        {
            isFiring = editModePreview == PreviewPose.Aim;
            isMoving = editModePreview == PreviewPose.Run;
        }

        Vector3 targetOffset;
        Vector3 targetEuler;
        if (isFiring)
        {
            targetOffset = currentWeapon.aimOffset;
            targetEuler = currentWeapon.aimEuler;
            if (Application.isPlaying && currentWeapon.fireRecoilAmount > 0f)
            {
                float recoil = Mathf.Sin(Time.time * 45f) * 0.5f + 0.5f;
                targetOffset.z -= recoil * currentWeapon.fireRecoilAmount;
                targetEuler.x -= recoil * 2.5f;
            }
        }
        else if (isMoving)
        {
            targetOffset = currentWeapon.runOffset;
            targetEuler = currentWeapon.runEuler;
            if (Application.isPlaying && currentWeapon.runSwayAmount > 0f)
            {
                float sway = Mathf.Sin(Time.time * 10f);
                targetOffset.y += sway * currentWeapon.runSwayAmount;
                targetEuler.z += sway * 2.0f;
            }
        }
        else
        {
            targetOffset = currentWeapon.idleOffset;
            targetEuler = currentWeapon.idleEuler;
        }

        if (!_poseInitialized || blendT >= 0.999f)
        {
            _currentOffset = targetOffset;
            _currentEuler = targetEuler;
            _poseInitialized = true;
        }
        else
        {
            _currentOffset = Vector3.Lerp(_currentOffset, targetOffset, blendT);
            _currentEuler = new Vector3(
                Mathf.LerpAngle(_currentEuler.x, targetEuler.x, blendT),
                Mathf.LerpAngle(_currentEuler.y, targetEuler.y, blendT),
                Mathf.LerpAngle(_currentEuler.z, targetEuler.z, blendT)
            );
        }

        Vector3 chestPos = GetChestWorldPosition();
        Quaternion bodyRot = transform.rotation;

        weaponSocket.position = chestPos + bodyRot * _currentOffset;
        weaponSocket.rotation = bodyRot * Quaternion.Euler(_currentEuler);
    }

    private void CacheReferences()
    {
        if (_animator == null) _animator = GetComponent<Animator>();

        if (_animator != null && _animator.isHuman)
        {
            _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
        }
        if (_chest == null)
        {
            _chest = FindChildRecursive(transform, "Chest");
        }

        if (weaponSocket == null)
        {
            weaponSocket = transform.Find("WeaponSocket");
        }

        if (currentWeapon == null && weaponSocket != null)
        {
            currentWeapon = weaponSocket.GetComponentInChildren<WeaponItem>(false);
        }
    }

    private void EnsureWeaponSocket()
    {
        if (weaponSocket != null) return;
        GameObject socketObj = new GameObject("WeaponSocket");
        socketObj.transform.SetParent(transform, false);
        weaponSocket = socketObj.transform;
    }

    private Vector3 GetChestWorldPosition()
    {
        if (_chest != null) return _chest.position;
        return transform.position + transform.up * 0.57f;
    }

    private static Transform FindChildRecursive(Transform parent, string targetName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName) return child;
            Transform found = FindChildRecursive(child, targetName);
            if (found != null) return found;
        }
        return null;
    }
}
