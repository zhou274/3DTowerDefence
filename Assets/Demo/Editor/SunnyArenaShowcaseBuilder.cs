using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using MagicTerritory.ArenaDemo;
using MagicTerritory.CameraSystem;
using MagicTerritory.Core;
using MagicTerritory.UI;

namespace MagicTerritory.EditorTools
{
    /// <summary>
    /// 晴空度假镇「弹匣编程射击」实机效果演示场景一键搭建器（V2 精修版）：
    /// 严格复刻概念图构图：暖米石砖广场 + 斜向柏油大道 + 马卡龙商业街 + 红白遮阳伞与冰淇淋车、
    /// 质感精修 Kipfel + 彩色描边 Q 弹果冻史莱姆群 + 皇冠精英王 + 悬浮发光魔方怪、
    /// HDR 霓虹分裂拖尾 + 紫电连锁闪电 + 冰蓝扩散震荡光环 + Play 模式 100% 实机可玩连招战斗！
    /// </summary>
    public static class SunnyArenaShowcaseBuilder
    {
        private const string PrefabRoot = "Assets/ResortTown/Prefabs/";
        private const string MatDir = "Assets/GameRes/Materials/ArenaShowcase";

        [MenuItem("Tools/搭建晴空度假镇「弹匣射击」效果演示场景")]
        public static void BuildShowcaseScene()
        {
            EnsureFolder("Assets/GameRes", "Materials");
            EnsureFolder("Assets/GameRes/Materials", "ArenaShowcase");

            // 隐藏旧塔防地图（保留在场景里防误删，但取消激活避免重叠穿帮！）
            GameObject oldMaps = GameObject.Find("Maps");
            if (oldMaps != null) oldMaps.SetActive(false);

            DestroyIfExists("ResortTown_TD_Map");
            DestroyIfExists("Territory_Whitebox");
            DestroyIfExists("Territory_DuckovWorld");
            DestroyIfExists("SunnyArena_Showcase");

            var cache = new Dictionary<string, GameObject>();

            GameObject root = new GameObject("SunnyArena_Showcase");
            Undo.RegisterCreatedObjectUndo(root, "Create SunnyArena_Showcase");

            // =========================================================================
            // 1. 地面层（修复为 Ground/ 目录！Road Y=-0.10 / Sidewalk & Grass Y=0.00，零重叠闪烁！）
            // =========================================================================
            GameObject roadGroup = MakeGroup("01_Roads", root.transform, -0.10f);
            GameObject groundGroup = MakeGroup("02_Plaza_And_Grass", root.transform, 0f);

            // 斜向柏油主干道（位于 Z = -4.2，在 Yaw=+26° 镜头下精准呈左下→右上斜穿右半屏！）
            for (int ix = -4; ix <= 4; ix++)
            {
                Place(cache, "Ground/Road_1", roadGroup.transform, ix * 6f, 0f, -4.2f, 90f, 1f, true, false);
                Place(cache, "Ground/Border_1", roadGroup.transform, ix * 6f, 0f, -1.25f, 0f, 1f, true, false);
                Place(cache, "Ground/Border_1", roadGroup.transform, ix * 6f, 0f, -7.15f, 0f, 1f, true, false);
            }

            // 北侧大片暖米色石砖广场（Sidewalk 宽6×深3：无缝铺满 Z = +0.25, +3.25, +6.25, +9.25, +12.25）
            float[] plazaZs = { 0.25f, 3.25f, 6.25f, 9.25f, 12.25f };
            for (int ix = -4; ix <= 4; ix++)
            {
                foreach (float pz in plazaZs)
                {
                    Place(cache, "Ground/Sidewalk", groundGroup.transform, ix * 6f, 0f, pz, 0f, 1f, true, false);
                }
                // 马路南侧人行道 + 清新草坪（Z = -8.7 接白栅栏与绿植！）
                Place(cache, "Ground/Sidewalk", groundGroup.transform, ix * 6f, 0f, -8.7f, 0f, 1f, true, false);
                Place(cache, "Ground/Grass",    groundGroup.transform, ix * 6f, 0f, -13.2f, 0f, 1f, true, false);
            }

            // =========================================================================
            // 2. 北侧马卡龙色调商店街（精选小巧精致的 Building_1~6，前立面齐整落在 Z ≈ +6.2，绝不遮挡道具！）
            // =========================================================================
            GameObject bldgGroup = MakeGroup("03_Pastel_Storefronts", root.transform, 0f);
            Place(cache, "Buildings/Building_1", bldgGroup.transform, -11.5f, 0f,  9.2f, 180f, 1.0f);
            Place(cache, "Buildings/Building_4", bldgGroup.transform,  -5.2f, 0f,  9.8f, 180f, 0.92f);
            Place(cache, "Buildings/Building_1", bldgGroup.transform,   1.6f, 0f,  9.2f, 180f, 1.0f);
            Place(cache, "Buildings/Building_5", bldgGroup.transform,   8.2f, 0f,  9.8f, 180f, 0.92f);
            Place(cache, "Buildings/Building_2", bldgGroup.transform,  15.2f, 0f, 10.2f, 180f, 0.95f);

            // 左右远端封闭街景
            Place(cache, "Buildings/Building_2", bldgGroup.transform, -19.5f, 0f,  1.5f,  90f, 1.0f);
            Place(cache, "Buildings/Building_1", bldgGroup.transform, -19.5f, 0f, -6.0f,  90f, 1.0f);
            Place(cache, "Buildings/Building_2", bldgGroup.transform,  20.0f, 0f,  1.5f, -90f, 1.0f);

            // =========================================================================
            // 3. 精致阳光街区道具（严格对齐概念图：红白遮阳伞圆桌、冰淇淋车、黑板、花坛、白栅栏、圆润灌木！）
            // =========================================================================
            GameObject propGroup = MakeGroup("04_Cozy_StreetProps", root.transform, 0f);

            // 红白条纹遮阳伞 + 圆桌 + 椅子（在 Kipfel 左后方暖米广场上，完整入镜！）
            Place(cache, "Props/Umbrella", propGroup.transform, -3.2f, 0f, 2.4f,  15f, 0.86f);
            Place(cache, "Props/Table",    propGroup.transform, -3.2f, 0f, 2.4f,   0f, 0.92f);
            Place(cache, "Props/Chair",    propGroup.transform, -4.0f, 0f, 2.0f,  55f, 0.92f);
            Place(cache, "Props/Chair",    propGroup.transform, -2.4f, 0f, 2.1f, -60f, 0.92f);

            // 冰淇淋车（在画面中上方商店街前）
            Place(cache, "Vehicles/Ice_Cream_Cart", propGroup.transform, -0.3f, 0.21f, 3.0f, -22f, 0.84f);

            // 小黑板招牌、盆栽花坛、路灯、公园长椅
            Place(cache, "Props/Chalk_board",   propGroup.transform,  2.5f, 0f,  3.2f, -18f, 0.95f);
            Place(cache, "Props/Clumb_empty_1", propGroup.transform, -5.8f, 0f,  3.2f,   0f, 0.78f);
            Place(cache, "Props/Clumb_empty_2", propGroup.transform,  1.2f, 0f,  3.8f,   0f, 0.78f);
            Place(cache, "Props/Bench",         propGroup.transform, -1.8f, 0f, -7.8f, 180f, 0.92f);
            Place(cache, "Props/Lighter",       propGroup.transform, -7.6f, 0f,  3.8f,   0f, 0.95f);
            Place(cache, "Props/Lighter",       propGroup.transform,  6.8f, 0f,  4.0f,   0f, 0.95f);

            // 左侧圆润灌木 + 马路对面清爽白栅栏与绿植
            Place(cache, "Plants/Bush_1", propGroup.transform, -6.2f, 0f,  0.4f,  20f, 1.10f, true, false);
            Place(cache, "Plants/Bush_2", propGroup.transform, -5.2f, 0f, -0.5f,  95f, 1.00f, true, false);
            Place(cache, "Plants/Bush_1", propGroup.transform,  5.6f, 0f,  4.2f,  40f, 1.05f, true, false);
            Place(cache, "Plants/Bush_2", propGroup.transform,  5.8f, 0f, -8.8f, 120f, 1.25f, true, false);
            Place(cache, "Plants/Bush_1", propGroup.transform,  2.6f, 0f, -8.9f,  10f, 1.18f, true, false);

            for (int i = -3; i <= 3; i++)
            {
                Place(cache, "Props/Fence_1", propGroup.transform, i * 3.4f, 0f, -7.45f, 0f, 0.92f);
            }
            Place(cache, "Props/Fence_1", propGroup.transform, 8.2f, 0f, -1.15f, 0f, 0.92f);

            // =========================================================================
            // 4. 物理活动边界（限制在宽敞明亮的广场+大道内自由走位）
            // =========================================================================
            GameObject boundsGroup = MakeGroup("05_ArenaBoundary", root.transform, 0f);
            CreateInvisibleBox("GroundFloor", boundsGroup.transform, new Vector3(0f, -0.5f, -1f), new Vector3(36f, 1f, 28f));
            CreateInvisibleBox("Wall_North",  boundsGroup.transform, new Vector3(0f, 2f,  4.6f),  new Vector3(30f, 4f, 1f));
            CreateInvisibleBox("Wall_South",  boundsGroup.transform, new Vector3(0f, 2f, -7.3f),  new Vector3(30f, 4f, 1f));
            CreateInvisibleBox("Wall_West",   boundsGroup.transform, new Vector3(-11.5f, 2f, -1.5f), new Vector3(1f, 4f, 16f));
            CreateInvisibleBox("Wall_East",   boundsGroup.transform, new Vector3( 11.5f, 2f, -1.5f), new Vector3(1f, 4f, 16f));

            // =========================================================================
            // 5. 高饱和 Q 弹彩色描边果冻史莱姆群 + 皇冠精英王 + 悬浮魔方怪（精致比例匹配 Kipfel！）
            // =========================================================================
            GameObject monsterGroup = MakeGroup("06_Stylized_Monsters", root.transform, 0f);

            Material matPinkSlime = CreateJellyMat("Mat_JellySlime_Pink",
                new Color(1.0f, 0.28f, 0.42f, 0.92f), new Color(1.0f, 0.62f, 0.70f, 1f),
                new Color(1.0f, 0.92f, 0.96f, 1f), new Color(0.50f, 0.14f, 0.24f, 1f));

            Material matLavSlime = CreateJellyMat("Mat_JellySlime_Lavender",
                new Color(0.54f, 0.28f, 0.98f, 0.92f), new Color(0.78f, 0.62f, 1.0f, 1f),
                new Color(0.95f, 0.90f, 1.0f, 1f), new Color(0.28f, 0.14f, 0.52f, 1f));

            Material matKingSlime = CreateJellyMat("Mat_JellySlime_King",
                new Color(1.0f, 0.34f, 0.22f, 0.94f), new Color(1.0f, 0.68f, 0.44f, 1f),
                new Color(1.0f, 0.94f, 0.80f, 1f), new Color(0.52f, 0.16f, 0.12f, 1f));

            Material matCube = CreateJellyMat("Mat_CrystalCube_Indigo",
                new Color(0.14f, 0.14f, 0.62f, 0.95f), new Color(0.32f, 0.36f, 0.92f, 1f),
                new Color(0.65f, 0.90f, 1.0f, 1f), new Color(0.08f, 0.08f, 0.28f, 1f),
                new Color(0.08f, 0.14f, 0.48f, 1f));

            Material matCrown = CreateToonMat("Mat_SlimeKing_Crown", new Color(1.0f, 0.82f, 0.20f), new Color(0.82f, 0.50f, 0.10f), new Color(0.28f, 0.20f, 0.02f));
            Material matEyeDark = CreateUnlitMat("Mat_Monster_EyeDark", new Color(0.14f, 0.10f, 0.20f));
            Material matEyeWhite = CreateUnlitMat("Mat_Monster_EyeWhite", new Color(1.6f, 1.65f, 1.8f));
            Material matEyeCyan = CreateUnlitMat("Mat_Monster_EyeCyan", new Color(0.95f, 2.4f, 2.8f));
            Material matBlush = CreateUnlitMat("Mat_Monster_Blush", new Color(1.0f, 0.48f, 0.62f));

            // 严格对齐概念图的站位密度（位于右侧柏油大道与石砖广场交界！）
            Vector3 pFrontHitPink = new Vector3(0.9f, -0.05f, -2.1f);
            Vector3 pShockLav     = new Vector3(1.8f, -0.10f, -4.1f);
            Vector3 pMidLav       = new Vector3(2.3f, -0.10f, -2.2f);
            Vector3 pTopPink      = new Vector3(1.1f,  0.00f, -0.5f);
            Vector3 pTopLav       = new Vector3(2.7f, -0.05f, -0.7f);
            Vector3 pRightPink    = new Vector3(3.8f, -0.10f, -3.0f);
            Vector3 pRightLav     = new Vector3(3.5f, -0.10f, -5.0f);
            Vector3 pKing         = new Vector3(4.2f, -0.10f, -1.4f);
            Vector3 pCubeTop      = new Vector3(3.9f,  0.00f,  0.2f);
            Vector3 pCubeRight    = new Vector3(5.4f, -0.10f, -2.6f);

            BuildSlime("Slime_Pink_01",   monsterGroup.transform, pFrontHitPink, SlimeMonster.MonsterKind.PinkSlime,     0.64f, matPinkSlime, matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Lav_Shock", monsterGroup.transform, pShockLav,     SlimeMonster.MonsterKind.LavenderSlime, 0.72f, matLavSlime,  matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Lav_02",    monsterGroup.transform, pMidLav,       SlimeMonster.MonsterKind.LavenderSlime, 0.62f, matLavSlime,  matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Pink_02",   monsterGroup.transform, pTopPink,      SlimeMonster.MonsterKind.PinkSlime,     0.60f, matPinkSlime, matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Lav_03",    monsterGroup.transform, pTopLav,       SlimeMonster.MonsterKind.LavenderSlime, 0.63f, matLavSlime,  matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Pink_03",   monsterGroup.transform, pRightPink,    SlimeMonster.MonsterKind.PinkSlime,     0.64f, matPinkSlime, matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_Lav_04",    monsterGroup.transform, pRightLav,     SlimeMonster.MonsterKind.LavenderSlime, 0.66f, matLavSlime,  matEyeDark, matEyeWhite, matBlush, null);
            BuildSlime("Slime_King_Elite",monsterGroup.transform, pKing,         SlimeMonster.MonsterKind.KingSlime,     0.98f, matKingSlime, matEyeDark, matEyeWhite, matBlush, matCrown);

            BuildCrystalCube("CrystalCube_01", monsterGroup.transform, pCubeTop,   matCube, matEyeCyan);
            BuildCrystalCube("CrystalCube_02", monsterGroup.transform, pCubeRight, matCube, matEyeCyan);

            // =========================================================================
            // 6. Kipfel 位置、大占比缩放与精致二次元 lilToon 质感调优
            // =========================================================================
            GameObject kipfelObj = GameObject.Find("Kipfel_Game");
            Transform kipfelTr = kipfelObj != null ? kipfelObj.transform : null;
            if (kipfelTr == null)
            {
                KipfelAnimController[] allK = Object.FindObjectsOfType<KipfelAnimController>(true);
                if (allK.Length > 0) { kipfelTr = allK[0].transform; kipfelTr.gameObject.SetActive(true); }
            }

            Vector3 kipfelPos = new Vector3(-1.75f, 0.02f, -0.45f);
            if (kipfelTr != null)
            {
                kipfelTr.position = kipfelPos;
                kipfelTr.eulerAngles = new Vector3(0f, 114f, 0f); // 稳稳站在暖米石砖广场上，3/4 侧面朝右侧史莱姆群开火！
                kipfelTr.localScale = Vector3.one * 1.26f;

                CharacterController cc = kipfelTr.GetComponent<CharacterController>();
                if (cc == null) cc = kipfelTr.gameObject.AddComponent<CharacterController>();
                cc.center = new Vector3(0f, 0.56f, 0f);
                cc.radius = 0.35f;
                cc.height = 1.12f;
                cc.stepOffset = 0.25f;

                UpgradeKipfelLilToonQuality(kipfelTr.gameObject);
            }

            // =========================================================================
            // 7. Edit 模式高光霓虹预览特效组（进 Play 自动切换为真实实时弹匣战斗！）
            // =========================================================================
            Material matShockwave = CreateShockwaveMat("Mat_FrostShockwave_Ring");
            GameObject previewVfx = BuildStaticPreviewVfx(root.transform, kipfelPos, pFrontHitPink, pShockLav, pMidLav, pTopLav, pRightPink, pRightLav, matShockwave);

            // =========================================================================
            // 8. 暖阳动漫光影 + 33°/Yaw+26° 概念图机位 + 小地图 + 实时战斗控制器
            // =========================================================================
            ConfigureSunnyLighting();

            GameObject sysObj = GameObject.Find("GameSystems");
            if (sysObj == null) sysObj = new GameObject("GameSystems");

            DayNightController oldDn = sysObj.GetComponent<DayNightController>();
            if (oldDn != null) oldDn.enabled = false;

            MinimapController minimap = sysObj.GetComponent<MinimapController>();
            if (minimap == null) minimap = sysObj.AddComponent<MinimapController>();
            minimap.territoryCenter = new Vector3(0.5f, 0f, -2.0f);
            minimap.minimapWorldRadius = 15f;
            if (kipfelTr != null) minimap.playerTarget = kipfelTr;

            MagazineVfxCombat combat = sysObj.GetComponent<MagazineVfxCombat>();
            if (combat == null) combat = sysObj.AddComponent<MagazineVfxCombat>();
            if (kipfelTr != null) combat.playerController = kipfelTr.GetComponent<KipfelAnimController>();
            combat.staticPreviewVfxRoot = previewVfx;
            combat.shockwaveMaterial = matShockwave;
            combat.autoFire = true;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                IsometricTDCamera iso = mainCam.GetComponent<IsometricTDCamera>();
                if (iso == null) iso = mainCam.gameObject.AddComponent<IsometricTDCamera>();
                iso.territoryCenter = new Vector3(0.5f, 0f, -2.0f);
                iso.focusYOffset = 0.65f;
                iso.pitchAngle = 33f;       // 33° 绝佳斜俯角：人物立体生动、商店街屋檐与遮阳伞尽收眼底！
                iso.yawAngle = 26f;         // +26° 对角大道构图！
                iso.cameraFov = 28f;
                iso.defaultDistance = 11.4f;// 完整收纳遮阳伞、商店街、冰淇淋车、Kipfel 与右侧史莱姆群！
                iso.minDistance = 6.0f;
                iso.maxDistance = 22f;
                iso.maxFocusRadius = 11f;
                iso.overviewDistance = 18f;
                if (kipfelTr != null) iso.target = kipfelTr;

                Vector3 showcaseFocus = new Vector3(0.40f, 0.72f, -0.95f);
                Quaternion rot = Quaternion.Euler(iso.pitchAngle, iso.yawAngle, 0f);
                mainCam.fieldOfView = iso.cameraFov;
                mainCam.transform.rotation = rot;
                mainCam.transform.position = showcaseFocus - (rot * Vector3.forward) * iso.defaultDistance;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            Debug.Log("[SunnyArenaShowcaseBuilder] V2 精修版晴空度假镇「弹匣射击」效果演示场景搭建完成！");
        }

        private static void UpgradeKipfelLilToonQuality(GameObject kipfel)
        {
            var mats = new HashSet<Material>();
            foreach (Renderer r in kipfel.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null && m.shader != null && m.shader.name.Contains("lilToon")) mats.Add(m);
                }
            }

            foreach (Material m in mats)
            {
                string n = m.name;
                bool isEye = n.Contains("eye") || n.Contains("alpha");

                if (m.HasProperty("_LightMinLimit")) m.SetFloat("_LightMinLimit", 0.48f);
                if (m.HasProperty("_LightMaxLimit")) m.SetFloat("_LightMaxLimit", 1.20f);

                if (!isEye)
                {
                    if (m.HasProperty("_UseShadow")) m.SetFloat("_UseShadow", 1f);
                    if (m.HasProperty("_ShadowBorder")) m.SetFloat("_ShadowBorder", 0.45f);
                    if (m.HasProperty("_ShadowBlur")) m.SetFloat("_ShadowBlur", 0.16f);

                    if (n.Contains("skin"))
                    {
                        if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.96f, 0.82f, 0.80f, 1f));
                        if (m.HasProperty("_ShadowStrength")) m.SetFloat("_ShadowStrength", 0.45f);
                        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.15f);
                        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.36f, 0.24f, 0.22f, 1f));
                    }
                    else if (n.Contains("Hair"))
                    {
                        if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.80f, 0.72f, 0.65f, 1f));
                        if (m.HasProperty("_ShadowStrength")) m.SetFloat("_ShadowStrength", 0.72f);
                        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.16f);
                        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.28f, 0.22f, 0.20f, 1f));
                    }
                    else
                    {
                        if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", new Color(0.74f, 0.76f, 0.82f, 1f));
                        if (m.HasProperty("_ShadowStrength")) m.SetFloat("_ShadowStrength", 0.68f);
                        if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0.18f);
                        if (m.HasProperty("_OutlineColor")) m.SetColor("_OutlineColor", new Color(0.20f, 0.18f, 0.20f, 1f));
                    }

                    if (m.HasProperty("_UseRim")) m.SetFloat("_UseRim", 1f);
                    if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.84f, 1f));
                    if (m.HasProperty("_RimBorder")) m.SetFloat("_RimBorder", 0.58f);
                    if (m.HasProperty("_RimBlur")) m.SetFloat("_RimBlur", 0.28f);
                    if (m.HasProperty("_RimFresnelPower")) m.SetFloat("_RimFresnelPower", 3.0f);
                }
                EditorUtility.SetDirty(m);
            }
        }

        private static void ConfigureSunnyLighting()
        {
            Light dirLight = null;
            foreach (Light l in Object.FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }
            if (dirLight != null)
            {
                dirLight.transform.eulerAngles = new Vector3(40f, -35f, 0f);
                dirLight.color = new Color(1.0f, 0.95f, 0.84f);
                dirLight.intensity = 1.52f;
                dirLight.shadowStrength = 0.45f;
                dirLight.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.90f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.96f, 0.91f, 0.84f);
            RenderSettings.ambientGroundColor = new Color(0.78f, 0.72f, 0.64f);
            RenderSettings.fog = false;
        }

        private static void BuildSlime(string name, Transform parent, Vector3 pos, SlimeMonster.MonsterKind kind,
            float scale, Material bodyMat, Material eyeDark, Material eyeWhite, Material blushMat, Material crownMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0f, -108f, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "JellyBody";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.40f * scale, 0f);
            body.transform.localScale = new Vector3(1.14f, 0.82f, 1.14f) * scale;
            body.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            float eyeZ = 0.50f * scale;
            float eyeY = 0.46f * scale;
            float eyeX = 0.21f * scale;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = side < 0 ? "Eye_L" : "Eye_R";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(visual.transform, false);
                eye.transform.localPosition = new Vector3(side * eyeX, eyeY, eyeZ);
                eye.transform.localScale = new Vector3(0.11f, 0.16f, 0.08f) * scale;
                var mr = eye.GetComponent<MeshRenderer>();
                mr.sharedMaterial = eyeDark;
                mr.shadowCastingMode = ShadowCastingMode.Off;

                GameObject glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(glint.GetComponent<Collider>());
                glint.transform.SetParent(eye.transform, false);
                glint.transform.localPosition = new Vector3(-0.18f, 0.22f, 0.40f);
                glint.transform.localScale = new Vector3(0.38f, 0.34f, 0.35f);
                var gmr = glint.GetComponent<MeshRenderer>();
                gmr.sharedMaterial = eyeWhite;
                gmr.shadowCastingMode = ShadowCastingMode.Off;

                GameObject cheek = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(cheek.GetComponent<Collider>());
                cheek.transform.SetParent(visual.transform, false);
                cheek.transform.localPosition = new Vector3(side * (eyeX + 0.14f * scale), eyeY - 0.10f * scale, eyeZ - 0.04f * scale);
                cheek.transform.localScale = new Vector3(0.13f, 0.06f, 0.05f) * scale;
                var cmr = cheek.GetComponent<MeshRenderer>();
                cmr.sharedMaterial = blushMat;
                cmr.shadowCastingMode = ShadowCastingMode.Off;
            }

            if (crownMat != null)
            {
                GameObject crown = new GameObject("KingCrown");
                crown.transform.SetParent(visual.transform, false);
                crown.transform.localPosition = new Vector3(0f, 0.82f * scale, 0f);
                crown.transform.localEulerAngles = new Vector3(-8f, 0f, 6f);

                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(band.GetComponent<Collider>());
                band.transform.SetParent(crown.transform, false);
                band.transform.localScale = new Vector3(0.42f, 0.09f, 0.42f) * scale;
                band.GetComponent<MeshRenderer>().sharedMaterial = crownMat;

                for (int i = 0; i < 4; i++)
                {
                    float ang = i * 90f * Mathf.Deg2Rad;
                    GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(spike.GetComponent<Collider>());
                    spike.transform.SetParent(crown.transform, false);
                    spike.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.15f, 0.14f, Mathf.Sin(ang) * 0.15f) * scale;
                    spike.transform.localEulerAngles = new Vector3(0f, 45f, 45f);
                    spike.transform.localScale = new Vector3(0.11f, 0.14f, 0.11f) * scale;
                    spike.GetComponent<MeshRenderer>().sharedMaterial = crownMat;
                }
            }

            var comp = root.AddComponent<SlimeMonster>();
            comp.kind = kind;
            comp.visualRoot = visual.transform;
            comp.bodyRenderer = body.GetComponent<MeshRenderer>();
            comp.restScale = Vector3.one;
            comp.maxHp = kind == SlimeMonster.MonsterKind.KingSlime ? 2600f : 850f;
            comp.moveSpeed = kind == SlimeMonster.MonsterKind.KingSlime ? 1.25f : 1.75f;
        }

        private static void BuildCrystalCube(string name, Transform parent, Vector3 pos, Material bodyMat, Material eyeCyan)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = new Vector3(0f, -118f, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            visual.transform.localEulerAngles = new Vector3(16f, 24f, 12f);

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "CubeBody";
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(visual.transform, false);
            cube.transform.localScale = Vector3.one * 0.46f;
            cube.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(visual.transform, false);
                eye.transform.localPosition = new Vector3(side * 0.085f, 0.02f, 0.24f);
                eye.transform.localScale = new Vector3(0.06f, 0.08f, 0.03f);
                var mr = eye.GetComponent<MeshRenderer>();
                mr.sharedMaterial = eyeCyan;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            var comp = root.AddComponent<SlimeMonster>();
            comp.kind = SlimeMonster.MonsterKind.CrystalCube;
            comp.visualRoot = visual.transform;
            comp.bodyRenderer = cube.GetComponent<MeshRenderer>();
            comp.restScale = Vector3.one;
            comp.maxHp = 1100f;
            comp.moveSpeed = 1.6f;
        }

        private static GameObject BuildStaticPreviewVfx(Transform parent, Vector3 kipfelPos,
            Vector3 pHitPink, Vector3 pShockLav, Vector3 pMidLav, Vector3 pTopLav, Vector3 pRightPink, Vector3 pRightLav,
            Material shockwaveMat)
        {
            GameObject vfx = MakeGroup("07_Preview_StaticVFX", parent, 0f);

            Material matCyanOrb = CreateUnlitMat("Mat_VFX_CyanOrb", new Color(0.85f, 2.5f, 3.2f));
            Material matGoldFlash = CreateUnlitMat("Mat_VFX_GoldFlash", new Color(3.0f, 2.3f, 0.9f));
            Material matSpark = CreateUnlitMat("Mat_VFX_Spark", new Color(1.8f, 2.6f, 3.2f));

            Material matTrailCyan = CreateGlowTrailMat("Mat_VFX_TrailCyan",
                new Color(2.4f, 2.8f, 3.2f, 1f), new Color(0.25f, 1.85f, 2.8f, 1f), 0.34f);
            Material matLightning = CreateGlowTrailMat("Mat_VFX_Lightning",
                new Color(2.4f, 2.2f, 3.2f, 1f), new Color(0.85f, 0.45f, 2.8f, 1f), 0.30f);

            // 1. 枪口闪光 + 3 条霓虹弧形分裂弹道
            Vector3 muzzle = kipfelPos + new Vector3(0.68f, 0.62f, -0.22f);
            MakeGlowSphere("MuzzleFlash", vfx.transform, muzzle, 0.22f, matGoldFlash);

            Vector3[] splitTargets = {
                pHitPink  + new Vector3(-0.35f, 0.42f,  0.48f),
                pHitPink  + new Vector3(-0.18f, 0.36f,  0.00f),
                pShockLav + new Vector3(-0.72f, 0.34f,  0.65f)
            };
            float[] arcLift = { 0.35f, 0.08f, -0.22f };

            for (int i = 0; i < 3; i++)
            {
                MakeGlowSphere($"SplitOrb_{i}", vfx.transform, splitTargets[i], 0.19f, matCyanOrb);
                CreateCurveLine($"SplitTrail_{i}", vfx.transform, muzzle, splitTargets[i], arcLift[i], 0.10f, 0.15f,
                    new Color(1.0f, 0.94f, 0.65f, 0.85f), new Color(0.55f, 1.0f, 1.0f, 1f), matTrailCyan);
            }

            // 2. 紫蓝双色锯齿连锁闪电（串起 5 只史莱姆！）
            Vector3[] chainPairs = {
                pHitPink  + Vector3.up * 0.38f, pTopLav    + Vector3.up * 0.38f,
                pTopLav   + Vector3.up * 0.38f, pMidLav    + Vector3.up * 0.38f,
                pMidLav   + Vector3.up * 0.38f, pRightPink + Vector3.up * 0.38f,
                pHitPink  + Vector3.up * 0.36f, pShockLav  + Vector3.up * 0.36f,
                pShockLav + Vector3.up * 0.36f, pRightLav  + Vector3.up * 0.36f,
                pShockLav + Vector3.up * 0.38f, pRightPink + Vector3.up * 0.36f
            };
            for (int i = 0; i < chainPairs.Length; i += 2)
            {
                CreateJaggedLightning($"PreviewLightning_{i / 2}", vfx.transform, chainPairs[i], chainPairs[i + 1],
                    0.13f, matLightning, i * 19 + 7);
            }

            // 3. 冰蓝扩散震荡光环（紧贴地面，外圈锐利发光！）
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "PreviewFrostShockwave";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(vfx.transform, false);
            ring.transform.localPosition = new Vector3(pShockLav.x, -0.02f, pShockLav.z);
            ring.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            var rmr = ring.GetComponent<MeshRenderer>();
            rmr.sharedMaterial = shockwaveMat;
            rmr.shadowCastingMode = ShadowCastingMode.Off;

            // 星芒粒子点缀
            Vector3[] sparkOffsets = {
                new Vector3(-0.85f, 0.50f,  0.60f), new Vector3( 0.85f, 0.65f,  0.45f),
                new Vector3( 0.30f, 0.85f, -0.65f), new Vector3(-0.55f, 0.38f, -0.78f),
                new Vector3( 1.05f, 0.32f, -0.15f), new Vector3(-0.95f, 0.25f, -0.40f)
            };
            for (int i = 0; i < sparkOffsets.Length; i++)
            {
                MakeGlowSphere($"SparkStar_{i}", vfx.transform, pShockLav + sparkOffsets[i], 0.095f, matSpark);
            }

            return vfx;
        }

        private static void MakeGlowSphere(string name, Transform parent, Vector3 pos, float size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * size;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void CreateCurveLine(string name, Transform parent, Vector3 start, Vector3 end,
            float zArcOffset, float startW, float endW, Color startCol, Color endCol, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 14;
            lr.startWidth = startW;
            lr.endWidth = endW;
            lr.material = mat;
            lr.startColor = startCol;
            lr.endColor = endCol;
            lr.shadowCastingMode = ShadowCastingMode.Off;

            Vector3 mid = Vector3.Lerp(start, end, 0.5f) + new Vector3(0f, 0.14f, zArcOffset);
            for (int i = 0; i < 14; i++)
            {
                float t = i / 13f;
                Vector3 p = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * mid + t * t * end;
                lr.SetPosition(i, p);
            }
        }

        private static void CreateJaggedLightning(string name, Transform parent, Vector3 a, Vector3 b,
            float width, Material mat, int seed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 8;
            lr.startWidth = width;
            lr.endWidth = width * 0.72f;
            lr.material = mat;
            lr.startColor = new Color(0.62f, 0.96f, 1.0f, 1f);
            lr.endColor = new Color(0.92f, 0.62f, 1.0f, 1f);
            lr.shadowCastingMode = ShadowCastingMode.Off;

            var rng = new System.Random(seed);
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (i > 0 && i < 7)
                {
                    p.x += (float)(rng.NextDouble() * 0.44 - 0.22);
                    p.y += (float)(rng.NextDouble() * 0.34 - 0.12);
                    p.z += (float)(rng.NextDouble() * 0.44 - 0.22);
                }
                lr.SetPosition(i, p);
            }
        }

        private static Material CreateJellyMat(string name, Color baseCol, Color coreCol, Color rimCol, Color outlineCol, Color? emission = null)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicTerritory/JellySlime_URP14");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;

            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_CoreColor", coreCol);
            m.SetColor("_RimColor", rimCol);
            m.SetColor("_OutlineColor", outlineCol);
            m.SetFloat("_OutlineWidth", 0.028f);
            m.SetFloat("_SpecSize", 0.982f);
            if (emission.HasValue) m.SetColor("_EmissionColor", emission.Value);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateGlowTrailMat(string name, Color coreCol, Color glowCol, float coreWidth)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicTerritory/GlowTrail_URP14");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;

            m.SetColor("_CoreColor", coreCol);
            m.SetColor("_GlowColor", glowCol);
            m.SetFloat("_CoreWidth", coreWidth);
            m.SetFloat("_Alpha", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateShockwaveMat(string name)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicTerritory/ShockwaveRing_URP14");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;

            m.SetColor("_Color", new Color(0.28f, 1.95f, 2.85f, 1f));
            m.SetFloat("_RingRadius", 0.80f);
            m.SetFloat("_RingThickness", 0.13f);
            m.SetFloat("_InnerGlow", 0.30f);
            m.SetFloat("_Alpha", 1.0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateToonMat(string name, Color baseCol, Color shadowCol, Color emission)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicTerritory/ChibiToon_URP14");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowColor", shadowCol);
            m.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateUnlitMat(string name, Color col)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            m.SetColor("_BaseColor", col);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Place(Dictionary<string, GameObject> cache, string relPath, Transform parent,
            float x, float y, float z, float rotY = 0f, float scale = 1f, bool markStatic = true, bool castShadows = true)
        {
            if (!cache.TryGetValue(relPath, out GameObject prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + relPath + ".prefab");
                cache[relPath] = prefab;
            }
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = new Vector3(x, y, z);
            inst.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            inst.transform.localScale = Vector3.one * scale;
            if (markStatic)
            {
                inst.isStatic = true;
                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            }
            if (!castShadows)
            {
                foreach (MeshRenderer r in inst.GetComponentsInChildren<MeshRenderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return inst;
        }

        private static void CreateInvisibleBox(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            go.isStatic = true;
        }

        private static GameObject MakeGroup(string name, Transform parent, float y)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0f, y, 0f);
            return g;
        }

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(target)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
