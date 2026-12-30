using System.Collections.Generic;
using MagicTerritory.CameraSystem;
using MagicTerritory.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MagicTerritory.EditorTools
{
    /// <summary>
    /// 一键生成「中心领地 4 路白盒场景 + 45° 斜俯视相机 + 昼夜切换」
    /// 使用方式：新建一个空场景（推荐保存为 Assets/Scenes/Territory_01.unity），
    /// 然后点击 Unity 顶部菜单栏：Tools -> 生成中心领地白盒场景 (4路 + 19点位 + 45°镜头)
    /// </summary>
    public static class TerritoryWhiteboxBuilder
    {
        private const string MatFolder = "Assets/GameRes/Materials/Whitebox";
        private const string ToonShaderName = "MagicTerritory/ChibiToon_URP14";

        [MenuItem("Tools/生成中心领地白盒场景 (4路 + 19点位 + 45°镜头)")]
        public static void BuildTerritoryWhitebox()
        {
            // 若场景中已有旧白盒，先询问是否替换
            GameObject existing = GameObject.Find("Territory_Whitebox");
            if (existing != null)
            {
                bool replace = EditorUtility.DisplayDialog(
                    "检测到已有领地白盒",
                    "当前场景中已经存在 Territory_Whitebox，是否删除并重新生成？",
                    "重新生成",
                    "取消"
                );
                if (!replace) return;
                Undo.DestroyObjectImmediate(existing);
            }

            EnsureFolder("Assets/GameRes", "Materials");
            EnsureFolder("Assets/GameRes/Materials", "Whitebox");

            // 1. 创建统一的日系清新 Toon 白盒材质
            Material matOuterGrass   = GetOrCreateToonMat("WB_OuterGrass",   new Color(0.45f, 0.72f, 0.50f), new Color(0.36f, 0.48f, 0.72f));
            Material matInnerGrass   = GetOrCreateToonMat("WB_InnerGrass",   new Color(0.64f, 0.87f, 0.54f), new Color(0.44f, 0.58f, 0.78f));
            Material matRoad         = GetOrCreateToonMat("WB_Road",         new Color(0.92f, 0.86f, 0.73f), new Color(0.62f, 0.58f, 0.74f));
            Material matKeepStone    = GetOrCreateToonMat("WB_KeepStone",    new Color(0.98f, 0.96f, 0.91f), new Color(0.62f, 0.64f, 0.82f));
            Material matKeepRoof     = GetOrCreateToonMat("WB_KeepRoof",     new Color(0.32f, 0.62f, 0.96f), new Color(0.32f, 0.40f, 0.76f));
            Material matCrystal      = GetOrCreateToonMat("WB_KeepCrystal",  new Color(0.55f, 0.90f, 1.00f), new Color(0.35f, 0.65f, 0.95f), new Color(0.35f, 1.45f, 2.2f));
            Material matSlotEconomy  = GetOrCreateToonMat("WB_SlotEconomy",  new Color(0.99f, 0.82f, 0.34f), new Color(0.75f, 0.55f, 0.48f), new Color(0.18f, 0.12f, 0.02f));
            Material matSlotTower    = GetOrCreateToonMat("WB_SlotTower",    new Color(0.45f, 0.78f, 0.98f), new Color(0.42f, 0.54f, 0.82f), new Color(0.05f, 0.12f, 0.22f));
            Material matSlotWall     = GetOrCreateToonMat("WB_SlotWall",     new Color(0.86f, 0.88f, 0.92f), new Color(0.56f, 0.58f, 0.76f));
            Material matSlotOutpost  = GetOrCreateToonMat("WB_SlotOutpost",  new Color(0.98f, 0.64f, 0.36f), new Color(0.68f, 0.45f, 0.58f), new Color(0.22f, 0.08f, 0.02f));
            Material matSpawnGate    = GetOrCreateToonMat("WB_SpawnGate",    new Color(0.42f, 0.20f, 0.68f), new Color(0.25f, 0.14f, 0.48f), new Color(1.10f, 0.25f, 1.35f));

            GameObject root = new GameObject("Territory_Whitebox");
            Undo.RegisterCreatedObjectUndo(root, "Create Territory Whitebox");

            List<Light> nightLights = new List<Light>();

            // 2. 地面：外围大草地（半径 54m）+ 中心领地柔和草坪平台（半径 20.5m）
            GameObject groundGroup = CreateGroup("01_Ground_And_Roads", root.transform);
            GameObject outerGround = CreatePrimitive("OuterGround", PrimitiveType.Cylinder, groundGroup.transform,
                new Vector3(0f, -0.55f, 0f), Vector3.zero, new Vector3(108f, 0.5f, 108f), matOuterGrass);
            outerGround.isStatic = true;

            GameObject innerPlateau = CreatePrimitive("TerritoryPlateau", PrimitiveType.Cylinder, groundGroup.transform,
                new Vector3(0f, -0.45f, 0f), Vector3.zero, new Vector3(41f, 0.46f, 41f), matInnerGrass);
            innerPlateau.isStatic = true;

            // 领地中心石板广场（半径 4.5m）
            GameObject centerPlaza = CreatePrimitive("CenterPlaza", PrimitiveType.Cylinder, groundGroup.transform,
                new Vector3(0f, -0.43f, 0f), Vector3.zero, new Vector3(9.5f, 0.45f, 9.5f), matRoad);
            centerPlaza.isStatic = true;

            // 3. 4 条 X 型斜十字辐射主路（45° / 135° / 225° / 315°，宽 4.2m，从中心延展到 40m 刷怪口）
            float[] laneAngles = { 45f, 135f, 225f, 315f };
            string[] laneNames = { "NE", "SE", "SW", "NW" };

            for (int i = 0; i < 4; i++)
            {
                float rad = laneAngles[i] * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                GameObject road = CreatePrimitive($"Road_{laneNames[i]}", PrimitiveType.Cube, groundGroup.transform,
                    dir * 20f + new Vector3(0f, 0.015f, 0f),
                    new Vector3(0f, laneAngles[i], 0f),
                    new Vector3(4.2f, 0.04f, 40f),
                    matRoad);
                road.isStatic = true;
            }

            // 4. 中央魔力水晶主堡占位 (0, 0, 0)
            GameObject keepGroup = CreateGroup("02_CenterKeep", root.transform);
            CreatePrimitive("KeepBase", PrimitiveType.Cylinder, keepGroup.transform,
                new Vector3(0f, 0.3f, 0f), Vector3.zero, new Vector3(4.4f, 0.3f, 4.4f), matKeepStone);
            CreatePrimitive("KeepBody", PrimitiveType.Cube, keepGroup.transform,
                new Vector3(0f, 1.8f, 0f), Vector3.zero, new Vector3(2.8f, 2.6f, 2.8f), matKeepStone);
            CreatePrimitive("KeepRoof", PrimitiveType.Cube, keepGroup.transform,
                new Vector3(0f, 3.35f, 0f), new Vector3(0f, 45f, 0f), new Vector3(2.6f, 0.7f, 2.6f), matKeepRoof);
            CreatePrimitive("KeepCrystal", PrimitiveType.Cube, keepGroup.transform,
                new Vector3(0f, 4.9f, 0f), new Vector3(45f, 45f, 0f), new Vector3(0.95f, 0.95f, 0.95f), matCrystal);

            // 主堡夜晚魔力点光源
            nightLights.Add(CreatePointLight("KeepNightLight", keepGroup.transform, new Vector3(0f, 5.2f, 0f), new Color(0.45f, 0.85f, 1f), 20f));

            // 5. 19 个固定点位占位（完全对应设计蓝图半径！）
            GameObject slotsGroup = CreateGroup("03_BuildSlots_19", root.transform);

            // 5.1 内圈安全区（半径 7m：2 经济位 + 2 内防塔位，放在道路夹角 0°/90°/180°/270°）
            CreateBuildSlotPad("Slot_Inner_Economy_01", slotsGroup.transform, PolarToPos(0f, 7.2f), 0f, new Vector3(2.4f, 0.14f, 2.4f), matSlotEconomy);
            CreateBuildSlotPad("Slot_Inner_Economy_02", slotsGroup.transform, PolarToPos(180f, 7.2f), 0f, new Vector3(2.4f, 0.14f, 2.4f), matSlotEconomy);
            CreateBuildSlotPad("Slot_Inner_Tower_01",   slotsGroup.transform, PolarToPos(90f, 7.6f), 0f, new Vector3(2.2f, 0.18f, 2.2f), matSlotTower);
            CreateBuildSlotPad("Slot_Inner_Tower_02",   slotsGroup.transform, PolarToPos(270f, 7.6f), 0f, new Vector3(2.2f, 0.18f, 2.2f), matSlotTower);

            // 5.2 中圈防线（4 隘口城墙位 R=15m，正好卡死 4 条路宽 + 6 个高台防御塔位 R=12.5m）
            for (int i = 0; i < 4; i++)
            {
                Vector3 wallPos = PolarToPos(laneAngles[i], 15f);
                CreateBuildSlotPad($"Slot_Mid_Wall_{laneNames[i]}", slotsGroup.transform, wallPos, laneAngles[i],
                    new Vector3(4.6f, 0.22f, 1.3f), matSlotWall, PrimitiveType.Cube);

                // 每个城墙内侧顺手配一盏夜晚路灯点光源
                Vector3 lampPos = PolarToPos(laneAngles[i] + 10f, 13.5f) + Vector3.up * 2.4f;
                nightLights.Add(CreatePointLight($"NightLamp_{laneNames[i]}", slotsGroup.transform, lampPos, new Color(1f, 0.82f, 0.48f), 12f));
            }

            // 6 座中圈防御塔位（均匀分布在 4 条路旁高台，形成交叉火力）
            float[] midTowerAngles = { 25f, 65f, 155f, 205f, 245f, 335f };
            for (int i = 0; i < midTowerAngles.Length; i++)
            {
                CreateBuildSlotPad($"Slot_Mid_Tower_0{i + 1}", slotsGroup.transform,
                    PolarToPos(midTowerAngles[i], 12.6f), 0f, new Vector3(2.3f, 0.22f, 2.3f), matSlotTower);
            }

            // 5.3 外圈高危前哨点位（主堡 Lv2 解锁，R=23.5m，放在 4 条路外侧）
            float[] outpostAngles = { 0f, 90f, 180f, 270f };
            for (int i = 0; i < 4; i++)
            {
                CreateBuildSlotPad($"Slot_Outer_Outpost_0{i + 1}", slotsGroup.transform,
                    PolarToPos(outpostAngles[i], 23.5f), 0f, new Vector3(2.6f, 0.16f, 2.6f), matSlotOutpost);
            }

            // 6. 4 个外围刷怪口占位（R=38m）
            GameObject spawnGroup = CreateGroup("04_EnemySpawnPoints", root.transform);
            for (int i = 0; i < 4; i++)
            {
                Vector3 spawnPos = PolarToPos(laneAngles[i], 38f);
                GameObject gate = CreatePrimitive($"SpawnPoint_{laneNames[i]}", PrimitiveType.Cube, spawnGroup.transform,
                    spawnPos + new Vector3(0f, 1.5f, 0f),
                    new Vector3(0f, laneAngles[i], 0f),
                    new Vector3(3.6f, 3.0f, 0.8f),
                    matSpawnGate);
                // 刷怪门不需要物理碰撞挡住怪物
                Object.DestroyImmediate(gate.GetComponent<Collider>());
            }

            // 7. 配置明亮日系主光 + 昼夜切换控制器
            Light dirLight = FindOrCreateDirectionalLight();
            DayNightController dayNight = Object.FindObjectOfType<DayNightController>();
            if (dayNight == null)
            {
                GameObject sysObj = new GameObject("GameSystems");
                Undo.RegisterCreatedObjectUndo(sysObj, "Create GameSystems");
                dayNight = sysObj.AddComponent<DayNightController>();
            }
            dayNight.mainDirectionalLight = dirLight;
            dayNight.nightPointLights = nightLights.ToArray();
            dayNight.ApplyBlend(0f); // 默认以清新白天展示

            // 8. 配置 Main Camera 为 45° 斜俯视全局塔防相机
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
                Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
            }
            mainCam.fieldOfView = 30f;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.76f, 0.89f, 0.96f);

            IsometricTDCamera isoCam = mainCam.GetComponent<IsometricTDCamera>();
            if (isoCam == null) isoCam = mainCam.gameObject.AddComponent<IsometricTDCamera>();
            isoCam.territoryCenter = Vector3.zero;
            isoCam.focusYOffset = 0.55f;
            isoCam.pitchAngle = 44f;
            isoCam.yawAngle = 0f;
            isoCam.cameraFov = 30f;
            isoCam.defaultDistance = 10.5f;
            isoCam.minDistance = 7.0f;
            isoCam.maxDistance = 28f;
            isoCam.overviewDistance = 28f;

            // 立即把相机摆到 45° 预览位置
            Quaternion previewRot = Quaternion.Euler(isoCam.pitchAngle, isoCam.yawAngle, 0f);
            mainCam.transform.rotation = previewRot;
            mainCam.transform.position = new Vector3(0f, isoCam.focusYOffset, 0f) - (previewRot * Vector3.forward) * isoCam.defaultDistance;

            // 9. 如果场景里还没有主角，把 Kipfel_Game 放到主堡南侧空地方便立刻测试跑图！
            if (Object.FindObjectOfType<KipfelAnimController>() == null)
            {
                GameObject kipfelPrefab = FindKipfelPrefab();
                if (kipfelPrefab != null)
                {
                    GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(kipfelPrefab);
                    hero.transform.position = new Vector3(0f, 0.05f, -4.2f);
                    hero.transform.rotation = Quaternion.identity;
                    if (hero.GetComponent<KipfelAnimController>() == null)
                    {
                        hero.AddComponent<KipfelAnimController>();
                    }
                    isoCam.target = hero.transform;
                    Undo.RegisterCreatedObjectUndo(hero, "Spawn Kipfel Hero");
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;

            Debug.Log("[TerritoryWhitebox] 中心领地白盒已生成！包含：主堡 + 4条斜十字主路 + 19个固定点位 + 4个刷怪口 + 45°斜俯视相机 + 昼夜切换(运行后按 N 切换昼夜，按 Tab 切换全局纵览，滚轮缩放)！");
        }

        private static Vector3 PolarToPos(float angleDeg, float radius)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad) * radius, 0f, Mathf.Cos(rad) * radius);
        }

        private static GameObject CreateGroup(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
            Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            if (mat != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            return go;
        }

        private static void CreateBuildSlotPad(string name, Transform parent, Vector3 pos, float rotY,
            Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cylinder)
        {
            float yOffset = shape == PrimitiveType.Cylinder ? scale.y * 0.5f : scale.y * 0.5f;
            CreatePrimitive(name, shape, parent, pos + new Vector3(0f, yOffset, 0f), new Vector3(0f, rotY, 0f), scale, mat);
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light pt = go.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = color;
            pt.range = range;
            pt.intensity = 0f;
            pt.enabled = false;
            return pt;
        }

        private static Light FindOrCreateDirectionalLight()
        {
            foreach (var l in Object.FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional) return l;
            }
            GameObject go = new GameObject("Directional Light");
            Light dir = go.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.shadows = LightShadows.Soft;
            Undo.RegisterCreatedObjectUndo(go, "Create Directional Light");
            return dir;
        }

        private static GameObject FindKipfelPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("Kipfel_Game t:Prefab");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        private static Material GetOrCreateToonMat(string matName, Color baseColor, Color shadowColor, Color? emission = null)
        {
            string fullPath = $"{MatFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(fullPath);
            Shader shader = Shader.Find(ToonShaderName);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, fullPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowColor);
            if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", 0.38f);
            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(target))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
