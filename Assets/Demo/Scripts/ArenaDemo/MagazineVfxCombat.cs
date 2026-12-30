using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MagicTerritory.CameraSystem;

namespace MagicTerritory.ArenaDemo
{
    /// <summary>
    /// 晴空度假镇「弹匣编程射击」实机视觉验证控制器：
    /// 1. 进 Play 后自动隐藏静态摆拍 VFX，接管真实战斗循环；
    /// 2. 自动锁敌射击，按底部 6 格弹匣依次循环触发：冰霜弹 → 分裂×3 → 连锁闪电 → 冰环震荡波 → 追踪星弹 → 超级暴击；
    /// 3. 生成纯代码 0 美术素材特效：发光弹道 + TrailRenderer + LineRenderer 连锁闪电 + Shader 扩散冰环 + 卡通伤害飘字 + HUD；
    /// 4. 支持点击底部两个弹匣格交换顺序，实时体验“子弹编程”组合效果！
    /// </summary>
    public class MagazineVfxCombat : MonoBehaviour
    {
        public enum SlotEffect
        {
            IceShot,
            Split3,
            ChainLightning,
            FrostShockwave,
            HomingStars,
            MegaCrit
        }

        [Header("核心引用")]
        public KipfelAnimController playerController;
        public Transform muzzlePoint;
        public GameObject staticPreviewVfxRoot;
        public Material shockwaveMaterial;

        [Header("战斗手感参数")]
        public float fireInterval = 0.34f;
        public float detectRange = 16f;
        public bool autoFire = true;

        private readonly SlotEffect[] _slots =
        {
            SlotEffect.IceShot,
            SlotEffect.Split3,
            SlotEffect.ChainLightning,
            SlotEffect.FrostShockwave,
            SlotEffect.HomingStars,
            SlotEffect.MegaCrit
        };

        private int _currentSlotIndex = 0;
        private int _selectedSwapIndex = -1;
        private float _fireTimer = 0.15f;
        private int _comboCount = 24;
        private float _waveTimer = 102f;
        private int _waveNumber = 4;

        private readonly List<SlimeMonster> _allMonsters = new List<SlimeMonster>();
        private IsometricTDCamera _isoCam;
        private Material _unlitMat;
        private Material _additiveMat;

        // UI
        private GameObject _hudRoot;
        private Image[] _slotFrames;
        private Text[] _slotLabels;
        private Text _comboText;
        private Text _waveText;
        private Transform _floatingTextParent;
        private Canvas _hudCanvas;

        private void Start()
        {
            if (staticPreviewVfxRoot != null)
            {
                staticPreviewVfxRoot.SetActive(false);
            }

            if (playerController == null) playerController = FindObjectOfType<KipfelAnimController>();
            _isoCam = FindObjectOfType<IsometricTDCamera>();

            _unlitMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _unlitMat.color = Color.white;

            Shader glowSh = Shader.Find("MagicTerritory/GlowTrail_URP14");
            if (glowSh == null) glowSh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (glowSh == null) glowSh = Shader.Find("Sprites/Default");
            _additiveMat = new Material(glowSh);

            _allMonsters.AddRange(FindObjectsOfType<SlimeMonster>(true));
            BuildArenaHUD();
            HighlightSlot(_currentSlotIndex);
        }

        private void Update()
        {
            if (playerController == null) return;

            _waveTimer = Mathf.Max(0f, _waveTimer - Time.deltaTime);
            if (_waveTimer <= 0.1f) { _waveTimer = 102f; _waveNumber++; }
            if (_waveText != null)
            {
                int mins = Mathf.FloorToInt(_waveTimer / 60f);
                int secs = Mathf.FloorToInt(_waveTimer % 60f);
                _waveText.text = $"WAVE {_waveNumber}\n{mins:00}:{secs:00}";
            }

            // 刷怪补充：确保场上一直有热闹的史莱姆群可以打
            EnsureMonstersAlive();

            SlimeMonster target = FindNearestMonster(playerController.transform.position);
            if (target != null && autoFire)
            {
                playerController.SetAutoAimTarget(target.transform, true);
                _fireTimer -= Time.deltaTime;
                if (_fireTimer <= 0f)
                {
                    _fireTimer = fireInterval;
                    FireCurrentSlot(target);
                }
            }
            else
            {
                playerController.SetAutoAimTarget(null, false);
            }
        }

        private void EnsureMonstersAlive()
        {
            int alive = 0;
            foreach (var m in _allMonsters)
            {
                if (m != null && !m.IsDead && m.gameObject.activeInHierarchy) alive++;
            }

            if (alive < 6)
            {
                foreach (var m in _allMonsters)
                {
                    if (m != null && m.IsDead)
                    {
                        Vector3 edgePos = new Vector3(Random.Range(4.5f, 9.8f), 0f, Random.Range(-6.5f, 6.0f));
                        m.ResetMonster(edgePos);
                        alive++;
                        if (alive >= 8) break;
                    }
                }
            }
        }

        private SlimeMonster FindNearestMonster(Vector3 fromPos)
        {
            SlimeMonster best = null;
            float bestDist = detectRange * detectRange;
            foreach (var m in _allMonsters)
            {
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy) continue;
                float d = (m.transform.position - fromPos).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = m;
                }
            }
            return best;
        }

        private Vector3 GetMuzzlePos()
        {
            if (muzzlePoint != null) return muzzlePoint.position;
            return playerController.transform.position + Vector3.up * 0.72f + playerController.transform.forward * 0.65f;
        }

        private void FireCurrentSlot(SlimeMonster target)
        {
            SlotEffect effect = _slots[_currentSlotIndex];
            HighlightSlot(_currentSlotIndex);
            _currentSlotIndex = (_currentSlotIndex + 1) % _slots.Length;

            Vector3 origin = GetMuzzlePos();
            Vector3 targetPos = target.transform.position + Vector3.up * 0.45f;
            Vector3 dir = (targetPos - origin);
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : playerController.transform.forward;

            // 枪口闪光星点
            SpawnMuzzleFlash(origin);

            switch (effect)
            {
                case SlotEffect.IceShot:
                    LaunchOrb(origin, dir, 18f, new Color(0.45f, 1.85f, 2.5f), 0.24f, 180f, false, true, false, false);
                    break;

                case SlotEffect.Split3:
                    float[] angles = { -16f, 0f, 16f };
                    foreach (float ang in angles)
                    {
                        Vector3 d = Quaternion.Euler(0f, ang, 0f) * dir;
                        LaunchOrb(origin, d, 16.5f, new Color(0.35f, 1.9f, 2.5f), 0.22f, 145f, true, false, false, false);
                    }
                    break;

                case SlotEffect.ChainLightning:
                    LaunchOrb(origin, dir, 22f, new Color(1.2f, 0.7f, 2.6f), 0.25f, 220f, false, false, true, false);
                    break;

                case SlotEffect.FrostShockwave:
                    LaunchOrb(origin, dir, 17f, new Color(0.4f, 1.7f, 2.6f), 0.28f, 210f, false, true, false, true);
                    break;

                case SlotEffect.HomingStars:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector3 d = Quaternion.Euler(0f, i * 26f, 0f) * dir;
                        LaunchOrb(origin, d, 15.5f, new Color(1.9f, 1.55f, 0.45f), 0.23f, 195f, true, false, false, false);
                    }
                    break;

                case SlotEffect.MegaCrit:
                    LaunchOrb(origin, dir, 24f, new Color(2.4f, 1.25f, 0.35f), 0.34f, 520f, false, false, true, true);
                    if (_isoCam != null) _isoCam.Shake(0.14f, 0.14f);
                    break;
            }
        }

        private void LaunchOrb(Vector3 start, Vector3 dir, float speed, Color hdrColor, float size,
            float damage, bool homing, bool freeze, bool chain, bool shockwave)
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "MagicBulletOrb";
            Destroy(orb.GetComponent<Collider>());
            orb.transform.position = start;
            orb.transform.localScale = Vector3.one * size;

            var mr = orb.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material orbMat = new Material(_unlitMat);
            orbMat.color = hdrColor;
            mr.sharedMaterial = orbMat;

            // 光丝拖尾 (TrailRenderer — 0 外部素材！)
            TrailRenderer tr = orb.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.startWidth = size * 0.9f;
            tr.endWidth = 0.02f;
            tr.material = _additiveMat;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(hdrColor, 0f), new GradientColorKey(new Color(0.25f, 0.85f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            tr.colorGradient = g;

            var proj = orb.AddComponent<MagicOrbProjectile>();
            proj.Init(this, dir, speed, damage, homing, freeze, chain, shockwave, hdrColor);
        }

        public void OnProjectileHit(SlimeMonster hitMonster, Vector3 hitPos, Vector3 moveDir,
            float baseDamage, bool freeze, bool chain, bool shockwave)
        {
            bool isCrit = baseDamage >= 400f || Random.value < 0.28f;
            float finalDmg = isCrit ? baseDamage * 1.45f : baseDamage;

            hitMonster.TakeDamage(finalDmg, moveDir, 3.6f, freeze);
            IncrementCombo();
            SpawnDamagePopup(hitPos + Vector3.up * 0.9f, isCrit ? $"CRIT {Mathf.RoundToInt(finalDmg)}!" : $"{Mathf.RoundToInt(finalDmg)}!",
                isCrit ? new Color(1f, 0.86f, 0.22f) : Color.white, isCrit ? 34 : 26);

            if (chain)
            {
                TriggerChainLightning(hitMonster, 4, baseDamage * 0.72f);
            }

            if (shockwave)
            {
                TriggerFrostShockwave(hitMonster.transform.position, 3.6f, baseDamage * 0.65f);
            }

            if (_isoCam != null && (isCrit || shockwave))
            {
                _isoCam.Shake(0.08f, 0.09f);
            }
        }

        private void TriggerChainLightning(SlimeMonster startMonster, int maxJumps, float jumpDamage)
        {
            var visited = new HashSet<SlimeMonster> { startMonster };
            SlimeMonster current = startMonster;

            for (int jump = 0; jump < maxJumps; jump++)
            {
                SlimeMonster next = null;
                float bestSq = 7.5f * 7.5f;
                foreach (var m in _allMonsters)
                {
                    if (m == null || m.IsDead || !m.gameObject.activeInHierarchy || visited.Contains(m)) continue;
                    float d = (m.transform.position - current.transform.position).sqrMagnitude;
                    if (d < bestSq)
                    {
                        bestSq = d;
                        next = m;
                    }
                }
                if (next == null) break;

                visited.Add(next);
                SpawnLightningArc(current.transform.position + Vector3.up * 0.5f, next.transform.position + Vector3.up * 0.5f);
                next.TakeDamage(jumpDamage, (next.transform.position - current.transform.position).normalized, 2.2f, false);
                IncrementCombo();
                if (jump == 1)
                {
                    SpawnDamagePopup(next.transform.position + Vector3.up * 1.15f, "CHAIN!", new Color(0.75f, 0.62f, 1.0f), 28);
                }
                current = next;
            }
        }

        private void SpawnLightningArc(Vector3 a, Vector3 b)
        {
            GameObject go = new GameObject("ChainLightningArc");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 7;
            lr.startWidth = 0.14f;
            lr.endWidth = 0.09f;
            lr.material = _additiveMat;
            lr.startColor = new Color(0.55f, 0.92f, 1f, 1f);
            lr.endColor = new Color(0.78f, 0.45f, 1f, 1f);
            lr.useWorldSpace = true;

            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (i > 0 && i < 6)
                {
                    p += new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.18f, 0.32f), Random.Range(-0.35f, 0.35f));
                }
                lr.SetPosition(i, p);
            }
            Destroy(go, 0.16f);
        }

        private void TriggerFrostShockwave(Vector3 center, float radius, float dmg)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "FrostShockwaveRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = new Vector3(center.x, 0.09f, center.z);
            ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mr = ring.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material mat = shockwaveMaterial != null
                ? new Material(shockwaveMaterial)
                : new Material(Shader.Find("MagicTerritory/ShockwaveRing_URP14"));
            mr.sharedMaterial = mat;

            var fx = ring.AddComponent<ShockwaveExpandFx>();
            fx.maxDiameter = radius * 2.1f;
            fx.mat = mat;

            // 范围内全部冻结+击退
            foreach (var m in _allMonsters)
            {
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy) continue;
                Vector3 diff = m.transform.position - center;
                diff.y = 0f;
                if (diff.magnitude <= radius)
                {
                    m.TakeDamage(dmg, diff.normalized, 4.5f, true);
                    IncrementCombo();
                }
            }
        }

        private void SpawnMuzzleFlash(Vector3 pos)
        {
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(flash.GetComponent<Collider>());
            flash.transform.position = pos;
            flash.transform.localScale = Vector3.one * 0.34f;
            var mr = flash.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material m = new Material(_unlitMat);
            m.color = new Color(2.4f, 2.0f, 0.85f);
            mr.sharedMaterial = m;
            Destroy(flash, 0.05f);
        }

        private void IncrementCombo()
        {
            _comboCount++;
            if (_comboText != null) _comboText.text = $"COMBO x{_comboCount}";
        }

        public List<SlimeMonster> GetMonsters() => _allMonsters;

        // =========================================================================
        // 极简二次元风格 HUD（与概念效果图布局完全一致）
        // =========================================================================
        private void BuildArenaHUD()
        {
            _hudRoot = new GameObject("ArenaShowcaseHUD");
            _hudCanvas = _hudRoot.AddComponent<Canvas>();
            _hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _hudCanvas.sortingOrder = 15;
            var scaler = _hudRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _hudRoot.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 飘字容器
            GameObject popLayer = new GameObject("DamagePopups");
            popLayer.transform.SetParent(_hudRoot.transform, false);
            var popRt = popLayer.AddComponent<RectTransform>();
            popRt.anchorMin = Vector2.zero; popRt.anchorMax = Vector2.one;
            popRt.offsetMin = Vector2.zero; popRt.offsetMax = Vector2.zero;
            _floatingTextParent = popLayer.transform;

            // 1. 左上角：HP 条 + 3 格冲刺能量
            var hpBg = MakePanel("HPPanel", _hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(280f, 68f), new Color(0.14f, 0.20f, 0.28f, 0.85f));
            MakeText("HPLabel", hpBg.transform, font, "KIPFEL  HP", 16, TextAnchor.UpperLeft,
                new Vector2(14f, -6f), new Vector2(200f, 24f), new Color(0.95f, 0.98f, 1f));
            MakePanel("HPFill", hpBg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -30f), new Vector2(244f, 14f), new Color(0.36f, 0.88f, 0.52f, 1f));
            for (int i = 0; i < 3; i++)
            {
                MakePanel($"DashPip_{i}", hpBg.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f + i * 44f, -50f), new Vector2(36f, 9f), new Color(0.38f, 0.86f, 1f, 1f));
            }

            // 2. 顶部居中：WAVE 倒计时胶囊
            var waveBg = MakePanel("WavePill", _hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(170f, 58f), new Color(0.14f, 0.20f, 0.28f, 0.88f));
            _waveText = MakeText("WaveText", waveBg.transform, font, "WAVE 4\n01:42", 20, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(170f, 58f), Color.white, true);

            // 3. 右上角：COMBO 徽章
            var comboBg = MakePanel("ComboBadge", _hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), new Vector2(220f, 54f), new Color(0.14f, 0.20f, 0.28f, 0.88f));
            _comboText = MakeText("ComboText", comboBg.transform, font, $"COMBO x{_comboCount}", 26, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(220f, 54f), new Color(1f, 0.82f, 0.25f), true);

            // 4. 底部居中：6 格「弹匣编程槽」（支持点击两格互换顺序！）
            var barBg = MakePanel("MagazineBar", _hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(560f, 94f), new Color(0.13f, 0.19f, 0.27f, 0.90f));
            MakeText("BarTip", barBg.transform, font, "弹匣编程序列（点击两格可实时调换顺序）", 13, TextAnchor.UpperCenter,
                new Vector2(0f, -4f), new Vector2(540f, 20f), new Color(0.75f, 0.86f, 0.95f));

            _slotFrames = new Image[_slots.Length];
            _slotLabels = new Text[_slots.Length];
            float startX = -225f;
            for (int i = 0; i < _slots.Length; i++)
            {
                int idx = i;
                GameObject btnObj = MakePanel($"Slot_{i}", barBg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * 90f, -8f), new Vector2(74f, 58f), new Color(0.20f, 0.30f, 0.42f, 1f));
                _slotFrames[i] = btnObj.GetComponent<Image>();
                var btn = btnObj.AddComponent<Button>();
                btn.onClick.AddListener(() => OnClickSlot(idx));

                _slotLabels[i] = MakeText("Label", btnObj.transform, font, GetSlotTitle(_slots[i]), 15, TextAnchor.MiddleCenter,
                    Vector2.zero, new Vector2(70f, 52f), Color.white, true);
            }
        }

        private void OnClickSlot(int idx)
        {
            if (_selectedSwapIndex < 0)
            {
                _selectedSwapIndex = idx;
                _slotFrames[idx].color = new Color(0.95f, 0.72f, 0.22f, 1f);
            }
            else
            {
                SlotEffect tmp = _slots[_selectedSwapIndex];
                _slots[_selectedSwapIndex] = _slots[idx];
                _slots[idx] = tmp;
                _slotLabels[_selectedSwapIndex].text = GetSlotTitle(_slots[_selectedSwapIndex]);
                _slotLabels[idx].text = GetSlotTitle(_slots[idx]);
                _selectedSwapIndex = -1;
                HighlightSlot(_currentSlotIndex);
            }
        }

        private void HighlightSlot(int activeIdx)
        {
            if (_slotFrames == null) return;
            for (int i = 0; i < _slotFrames.Length; i++)
            {
                if (i == _selectedSwapIndex)
                    _slotFrames[i].color = new Color(0.95f, 0.72f, 0.22f, 1f);
                else if (i == activeIdx)
                    _slotFrames[i].color = new Color(0.25f, 0.78f, 0.98f, 1f);
                else
                    _slotFrames[i].color = new Color(0.19f, 0.28f, 0.40f, 0.95f);
            }
        }

        private static string GetSlotTitle(SlotEffect e)
        {
            switch (e)
            {
                case SlotEffect.IceShot:        return "❄\n冰霜";
                case SlotEffect.Split3:         return "✦×3\n分裂";
                case SlotEffect.ChainLightning: return "⚡\n闪电链";
                case SlotEffect.FrostShockwave: return "◎\n冰环";
                case SlotEffect.HomingStars:    return "★\n追踪";
                case SlotEffect.MegaCrit:       return "CRIT\n暴击";
                default:                        return "?";
            }
        }

        private void SpawnDamagePopup(Vector3 worldPos, string text, Color col, int fontSize)
        {
            if (_floatingTextParent == null || Camera.main == null) return;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f) return;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject go = new GameObject("DmgPopup");
            go.transform.SetParent(_floatingTextParent, false);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = col;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.10f, 0.18f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, 50f);
            rt.position = screenPos;

            go.AddComponent<DamagePopupFloat>();
        }

        private static GameObject MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text MakeText(string name, Transform parent, Font font, string content, int size,
            TextAnchor align, Vector2 pos, Vector2 rectSize, Color color, bool bold = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize;
            return t;
        }
    }

    public class MagicOrbProjectile : MonoBehaviour
    {
        private MagazineVfxCombat _owner;
        private Vector3 _dir;
        private float _speed;
        private float _damage;
        private bool _homing;
        private bool _freeze;
        private bool _chain;
        private bool _shockwave;
        private float _life = 1.4f;

        public void Init(MagazineVfxCombat owner, Vector3 dir, float speed, float damage,
            bool homing, bool freeze, bool chain, bool shockwave, Color col)
        {
            _owner = owner;
            _dir = dir.normalized;
            _speed = speed;
            _damage = damage;
            _homing = homing;
            _freeze = freeze;
            _chain = chain;
            _shockwave = shockwave;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f) { Destroy(gameObject); return; }

            var monsters = _owner.GetMonsters();
            if (_homing)
            {
                SlimeMonster nearest = null;
                float bestSq = 100f;
                foreach (var m in monsters)
                {
                    if (m == null || m.IsDead || !m.gameObject.activeInHierarchy) continue;
                    float d = (m.transform.position - transform.position).sqrMagnitude;
                    if (d < bestSq) { bestSq = d; nearest = m; }
                }
                if (nearest != null)
                {
                    Vector3 desired = (nearest.transform.position + Vector3.up * 0.45f) - transform.position;
                    desired.y = 0f;
                    if (desired.sqrMagnitude > 0.01f)
                    {
                        _dir = Vector3.Slerp(_dir, desired.normalized, 9f * dt).normalized;
                    }
                }
            }

            transform.position += _dir * (_speed * dt);

            // 极简球体命中检测（0 物理引擎穿模 Bug）
            foreach (var m in monsters)
            {
                if (m == null || m.IsDead || !m.gameObject.activeInHierarchy) continue;
                Vector3 diff = m.transform.position - transform.position;
                diff.y = 0f;
                float hitRadius = m.kind == SlimeMonster.MonsterKind.KingSlime ? 1.15f : 0.78f;
                if (diff.sqrMagnitude <= hitRadius * hitRadius)
                {
                    _owner.OnProjectileHit(m, transform.position, _dir, _damage, _freeze, _chain, _shockwave);
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }

    public class ShockwaveExpandFx : MonoBehaviour
    {
        public float maxDiameter = 7.2f;
        public Material mat;
        private float _t = 0f;
        private const float Duration = 0.38f;
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        private void Update()
        {
            _t += Time.deltaTime;
            float p = Mathf.Clamp01(_t / Duration);
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);
            float d = Mathf.Lerp(0.8f, maxDiameter, easeOut);
            transform.localScale = new Vector3(d, d, 1f);
            if (mat != null) mat.SetFloat(AlphaId, 1f - p * p);
            if (_t >= Duration) Destroy(gameObject);
        }
    }

    public class DamagePopupFloat : MonoBehaviour
    {
        private float _t = 0f;
        private Text _txt;

        private void Awake() { _txt = GetComponent<Text>(); }

        private void Update()
        {
            _t += Time.deltaTime;
            transform.position += Vector3.up * (68f * Time.deltaTime);
            float popScale = _t < 0.1f ? Mathf.Lerp(0.6f, 1.2f, _t / 0.1f) : Mathf.Lerp(1.2f, 1.0f, (_t - 0.1f) / 0.2f);
            transform.localScale = Vector3.one * popScale;
            if (_txt != null && _t > 0.45f)
            {
                Color c = _txt.color;
                c.a = Mathf.Clamp01(1f - (_t - 0.45f) / 0.25f);
                _txt.color = c;
            }
            if (_t >= 0.72f) Destroy(gameObject);
        }
    }
}
