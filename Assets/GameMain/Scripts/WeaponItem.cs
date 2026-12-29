using UnityEngine;

/// <summary>
/// 武器数据组件（挂在每一把武器的根节点 / 武器 Prefab 上）
/// 不同武器（步枪、双手手枪、单手手枪等）各自配置自己的抓点、持枪姿势、IK 权重和可选动画覆盖表。
/// 约定：武器根节点局部坐标系下 +Z 朝枪口方向，+Y 朝瞄具上方，原点 (0,0,0) 在右手握把附近。
/// </summary>
public class WeaponItem : MonoBehaviour
{
    [Header("基本信息")]
    public string weaponName = "Assault Rifle";

    [Header("武器挂点（在 Scene 窗口手动摆好拖进来即可）")]
    [Tooltip("右手握把抓取点（绿色球）")]
    public Transform rightHandGrip;

    [Tooltip("左手托护木/叠握点（黄色球）。单手手枪直接留空即可！")]
    public Transform leftHandGrip;

    [Tooltip("枪口发射点（青色球 + 射线），后续生成子弹和枪口火光用")]
    public Transform muzzlePoint;

    [Header("专属动画覆盖（可选）")]
    [Tooltip("例如手枪可配一套 AnimatorOverrideController 替换待机/射击动作；留空则使用角色默认状态机")]
    public AnimatorOverrideController overrideController;

    [Header("双手 IK 权重（单手手枪把 Left Hand Weight 设为 0 即可）")]
    [Range(0f, 1f)] public float rightHandWeight = 1.0f;
    [Range(0f, 1f)] public float leftHandWeight = 1.0f;
    [Range(0f, 1f)] public float handRotationWeight = 0.35f;
    [Range(0f, 1f)] public float elbowHintWeight = 0.75f;

    [Header("三种动作下的持枪位置（相对角色胸口 Chest，X右 Y上 Z前）")]
    public Vector3 idleOffset = new Vector3(0.095f, -0.045f, 0.135f);
    public Vector3 idleEuler = new Vector3(12f, -42f, 0f);

    public Vector3 runOffset = new Vector3(0.105f, -0.030f, 0.145f);
    public Vector3 runEuler = new Vector3(8f, -46f, 0f);

    public Vector3 aimOffset = new Vector3(0.080f, 0.030f, 0.125f);
    public Vector3 aimEuler = new Vector3(0f, -12f, 0f);

    [Header("程序化微动效")]
    [Tooltip("开火时的后坐力幅度")]
    public float fireRecoilAmount = 0.015f;

    [Tooltip("奔跑时的端枪上下晃动幅度")]
    public float runSwayAmount = 0.006f;

    /// <summary>
    /// 选中武器时在 Scene 窗口画出抓点和枪口，方便制作新武器 Prefab 时精准对齐
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (rightHandGrip != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(rightHandGrip.position, 0.02f);
        }
        if (leftHandGrip != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(leftHandGrip.position, 0.02f);
        }
        if (muzzlePoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(muzzlePoint.position, 0.018f);
            Gizmos.DrawRay(muzzlePoint.position, muzzlePoint.forward * 0.3f);
        }
    }
}
