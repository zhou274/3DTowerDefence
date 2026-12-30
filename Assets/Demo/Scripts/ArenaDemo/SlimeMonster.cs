using UnityEngine;

namespace MagicTerritory.ArenaDemo
{
    /// <summary>
    /// 零骨骼动画 Q 弹果冻史莱姆 / 悬浮魔方怪控制器
    /// 纯代码实现：Q 弹跳动形变 (Squash & Stretch)、受击闪白、冰冻减速、击退、死亡果冻水珠爆裂。
    /// </summary>
    public class SlimeMonster : MonoBehaviour
    {
        public enum MonsterKind { PinkSlime, LavenderSlime, KingSlime, CrystalCube }

        [Header("基础属性")]
        public MonsterKind kind = MonsterKind.PinkSlime;
        public float maxHp = 900f;
        public float moveSpeed = 1.8f;
        public float hopFrequency = 3.2f;
        public float hopHeight = 0.24f;
        public Vector3 restScale = new Vector3(1.15f, 0.88f, 1.15f);

        [Header("引用")]
        public Transform visualRoot;
        public Renderer bodyRenderer;

        public float CurrentHp { get; private set; }
        public bool IsDead { get; private set; }

        private Transform _player;
        private Vector3 _knockbackVel;
        private float _flashTimer;
        private float _freezeTimer;
        private float _phaseOffset;
        private MaterialPropertyBlock _mpb;
        private static readonly int FlashId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FreezeId = Shader.PropertyToID("_FreezeAmount");
        private float _baseY;

        private void Awake()
        {
            CurrentHp = maxHp;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            _mpb = new MaterialPropertyBlock();
            _baseY = transform.position.y;
            if (visualRoot == null) visualRoot = transform;
        }

        public void ResetMonster(Vector3 spawnPos, float hpOverride = -1f)
        {
            IsDead = false;
            CurrentHp = hpOverride > 0f ? hpOverride : maxHp;
            _knockbackVel = Vector3.zero;
            _flashTimer = 0f;
            _freezeTimer = 0f;
            transform.position = new Vector3(spawnPos.x, _baseY, spawnPos.z);
            gameObject.SetActive(true);
            ApplyMaterialProps();
        }

        private void Update()
        {
            if (IsDead) return;

            if (_player == null)
            {
                var k = FindObjectOfType<KipfelAnimController>();
                if (k != null) _player = k.transform;
            }

            float dt = Time.deltaTime;
            if (_flashTimer > 0f) _flashTimer = Mathf.Max(0f, _flashTimer - dt * 6.5f);
            if (_freezeTimer > 0f) _freezeTimer = Mathf.Max(0f, _freezeTimer - dt);

            float speedFactor = _freezeTimer > 0f ? 0.35f : 1f;

            // 追逐主角（保持安全展示间距，避免糊成一团）
            Vector3 moveDelta = Vector3.zero;
            if (_player != null)
            {
                Vector3 toPlayer = _player.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;
                if (dist > 1.35f)
                {
                    Vector3 dir = toPlayer / dist;
                    moveDelta = dir * (moveSpeed * speedFactor * dt);
                    Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 8f * dt);
                }
            }

            // 击退阻尼
            if (_knockbackVel.sqrMagnitude > 0.001f)
            {
                moveDelta += _knockbackVel * dt;
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, 9f * dt);
            }

            Vector3 nextPos = transform.position + moveDelta;
            nextPos.x = Mathf.Clamp(nextPos.x, -11.5f, 11.5f);
            nextPos.z = Mathf.Clamp(nextPos.z, -10.5f, 10.5f);
            nextPos.y = _baseY;
            transform.position = nextPos;

            // 纯代码程序化动画：果冻 Q 弹跳动 / 魔方悬浮旋转
            float t = Time.time * hopFrequency + _phaseOffset;
            if (kind == MonsterKind.CrystalCube)
            {
                float hover = Mathf.Sin(t * 0.9f) * 0.16f;
                visualRoot.localPosition = new Vector3(0f, 0.85f + hover, 0f);
                visualRoot.localRotation = Quaternion.Euler(22f + Mathf.Sin(t * 0.6f) * 8f, Time.time * 55f + _phaseOffset * 30f, 18f);
                float hitScale = 1f + _flashTimer * 0.18f;
                visualRoot.localScale = restScale * hitScale;
            }
            else
            {
                float bounce = Mathf.Abs(Mathf.Sin(t));
                float squash = Mathf.Sin(t * 2f) * 0.12f;
                float hitSquash = _flashTimer * 0.24f;
                visualRoot.localPosition = new Vector3(0f, bounce * hopHeight, 0f);
                visualRoot.localScale = new Vector3(
                    restScale.x * (1f - squash * 0.5f + hitSquash),
                    restScale.y * (1f + squash - hitSquash * 0.85f),
                    restScale.z * (1f - squash * 0.5f + hitSquash)
                );
            }

            ApplyMaterialProps();
        }

        public bool TakeDamage(float dmg, Vector3 hitDir, float knockback = 3.2f, bool applyFreeze = false)
        {
            if (IsDead) return false;

            CurrentHp -= dmg;
            _flashTimer = 1f;
            if (applyFreeze) _freezeTimer = 2.0f;

            hitDir.y = 0f;
            if (hitDir.sqrMagnitude > 0.001f)
            {
                float resistance = kind == MonsterKind.KingSlime ? 0.35f : 1f;
                _knockbackVel += hitDir.normalized * (knockback * resistance);
            }

            ApplyMaterialProps();

            if (CurrentHp <= 0f)
            {
                IsDead = true;
                SpawnDeathBurst();
                gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        private void ApplyMaterialProps()
        {
            if (bodyRenderer == null) return;
            bodyRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(FlashId, _flashTimer);
            _mpb.SetFloat(FreezeId, _freezeTimer > 0f ? 1f : 0f);
            bodyRenderer.SetPropertyBlock(_mpb);
        }

        private void SpawnDeathBurst()
        {
            Color burstCol = kind == MonsterKind.LavenderSlime ? new Color(0.75f, 0.55f, 1.0f) :
                             kind == MonsterKind.CrystalCube   ? new Color(0.42f, 0.72f, 1.0f) :
                             kind == MonsterKind.KingSlime     ? new Color(1.0f, 0.76f, 0.35f) :
                                                                 new Color(1.0f, 0.52f, 0.65f);

            int droplets = kind == MonsterKind.KingSlime ? 12 : 7;
            for (int i = 0; i < droplets; i++)
            {
                GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drop.name = "JellyDroplet";
                Destroy(drop.GetComponent<Collider>());
                drop.transform.position = transform.position + Vector3.up * 0.45f;
                float s = Random.Range(0.14f, 0.28f);
                drop.transform.localScale = Vector3.one * s;
                var mr = drop.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = burstCol * 1.45f;
                mr.sharedMaterial = mat;

                var mover = drop.AddComponent<JellyDropletPop>();
                Vector2 rnd = Random.insideUnitCircle.normalized * Random.Range(2.4f, 5.2f);
                mover.velocity = new Vector3(rnd.x, Random.Range(3.2f, 5.8f), rnd.y);
            }
        }
    }

    public class JellyDropletPop : MonoBehaviour
    {
        public Vector3 velocity;
        private float _life = 0.55f;

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f) { Destroy(gameObject); return; }

            velocity.y -= 14f * dt;
            transform.position += velocity * dt;
            if (transform.position.y < 0.08f)
            {
                Vector3 p = transform.position;
                p.y = 0.08f;
                transform.position = p;
                velocity.y *= -0.35f;
                velocity.x *= 0.7f;
                velocity.z *= 0.7f;
            }
            transform.localScale *= (1f - dt * 1.4f);
        }
    }
}
