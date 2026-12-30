using System.Collections.Generic;
using MagicTerritory.CameraSystem;
using MagicTerritory.Core;
using MagicTerritory.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MagicTerritory.EditorTools
{
    /// <summary>
    /// 《逃离鸭科夫》风格 · 生存魔导领地一键示范场景构建器（基于 Kenney Survival Kit）
    ///
    /// 学习要点（完整展示了 3D 俯视角独立游戏场景搭建的 6 层结构）：
    ///   01_Terrain_And_Roads      : 明亮草地层次 + 4条斜十字主路 + 路边自然石板过渡
    ///   02_Center_BaseCamp        : 中央指挥主堡 + 篝火休息区 + 军械工坊角（营造生活感）
    ///   03_BuildSlots_19          : 严格按设计蓝图半径排布的 19 个固定建造点位（木台+色标）
    ///   04_Camp_Perimeter_Fences  : 环绕领地的木栅栏围墙，在 4 条路口自动留出门洞与路标篝火
    ///   05_Forest_And_Nature      : 聚簇法（Cluster）外围森林，自动避开道路与建造点位（净空检测）
    ///   06_Enemy_SpawnGates       : 4 个方向的外围魔物刷怪门地标
    ///   + 自动配置鸭科夫比例 44° 相机、清新日夜切换、左下角圆形小地图！
    ///
    /// 使用方法：Unity 顶部菜单 -> Tools -> 搭建鸭科夫风格生存领地场景 (Survival Kit + 小地图)
    /// </summary>
    public static class DuckovTerritorySceneBuilder
    {
        private const string KitRoot = "Assets/GameRes/Models/FBX format";
        private const string KitColorMapPath = "Assets/GameRes/Models/FBX format/Textures/colormap.png";
        private const string MatFolder = "Assets/GameRes/Materials/SurvivalScene";
        private const string ToonShaderName = "MagicTerritory/ChibiToon_URP14";

        private static readonly float[] LaneAngles = { 45f, 135f, 225f, 315f };
        private static readonly string[] LaneNames = { "NE", "SE", "SW", "NW" };

        [MenuItem("Tools/搭建鸭科夫风格生存领地场景 (Survival Kit + 小地图)")]
        public static void BuildDuckovSurvivalScene()
        {
            // 检查是否已存在旧白盒或旧场景根物体
            GameObject oldWhitebox = GameObject.Find("Territory_Whitebox");
            GameObject oldSurvival = GameObject.Find("Territory_SurvivalCamp");
            if (oldWhitebox != null || oldSurvival != null)
            {
                bool proceed = EditorUtility.DisplayDialog(
                    "重建生存领地场景",
                    "检测到当前场景里已有旧的领地白盒或生存营地，是否替换成全新搭建的 Survival Kit 鸭科夫风格场景？",
                    "替换并生成",
                    "取消"
                );
                if (!proceed) return;
                if (oldWhitebox != null) Undo.DestroyObjectImmediate(oldWhitebox);
                if (oldSurvival != null) Undo.DestroyObjectImmediate(oldSurvival);
            }

            // 1. 准备统一日系清新 Toon 材质（1 个共享 SurvivalKit 材质 + 地表/光效材质）
            EnsureFolder("Assets/GameRes", "Materials");
            EnsureFolder("Assets/GameRes/Materials", "SurvivalScene");

            Texture2D kitColormap = AssetDatabase.LoadAssetAtPath<Texture2D>(KitColorMapPath);
            Material matKit = GetOrCreateToonMat("SK_UnifiedToon", Color.white, new Color(0.58f, 0.62f, 0.86f), null, kitColormap, 0.28f);

            // 鸭科夫风格高明度清新色板
            Material matOuterGrass   = GetOrCreateToonMat("SK_OuterGrass",   new Color(0.46f, 0.76f, 0.44f), new Color(0.42f, 0.56f, 0.76f), null, null, 0.12f);
            Material matInnerMeadow  = GetOrCreateToonMat("SK_InnerMeadow",  new Color(0.62f, 0.86f, 0.48f), new Color(0.46f, 0.62f, 0.78f), null, null, 0.15f);
            Material matDirtRoad     = GetOrCreateToonMat("SK_DirtRoad",     new Color(0.90f, 0.81f, 0.64f), new Color(0.64f, 0.58f, 0.74f), null, null, 0.12f);
            Material matKeepCrystal  = GetOrCreateToonMat("SK_KeepCrystal",  new Color(0.52f, 0.92f, 1.00f), new Color(0.35f, 0.65f, 0.95f), new Color(0.45f, 1.65f, 2.35f), null, 0.5f);
            Material matCampfireGlow = GetOrCreateToonMat("SK_CampfireGlow", new Color(1.00f, 0.62f, 0.18f), new Color(0.90f, 0.35f, 0.15f), new Color(2.4f, 1.05f, 0.22f), null, 0.4f);
            Material matSlotEconomy  = GetOrCreateToonMat("SK_SlotEconomy",  new Color(0.99f, 0.82f, 0.30f), new Color(0.75f, 0.56f, 0.46f), new Color(0.20f, 0.14f, 0.02f), null, 0.35f);
            Material matSlotTower    = GetOrCreateToonMat("SK_SlotTower",    new Color(0.42f, 0.78f, 0.98f), new Color(0.42f, 0.56f, 0.84f), new Color(0.06f, 0.15f, 0.25f), null, 0.35f);
            Material matSlotWall     = GetOrCreateToonMat("SK_SlotWall",     new Color(0.88f, 0.90f, 0.94f), new Color(0.58f, 0.60f, 0.78f), null, null, 0.25f);
            Material matSlotOutpost  = GetOrCreateToonMat("SK_SlotOutpost",  new Color(0.98f, 0.62f, 0.32f), new Color(0.70f, 0.46f, 0.56f), new Color(0.22f, 0.09f, 0.02f), null, 0.35f);
            Material matSpawnCrystal = GetOrCreateToonMat("SK_SpawnCrystal", new Color(0.68f, 0.26f, 0.94f), new Color(0.36f, 0.16f, 0.58f), new Color(1.45f, 0.35f, 1.85f), null, 0.5f);

            GameObject root = new GameObject("Territory_SurvivalCamp");
            Undo.RegisterCreatedObjectUndo(root, "Create Duckov Survival Territory");

            List<Light> nightLights = new List<Light>();
            List<Vector3> reservedPositions = new List<Vector3>(); // 用于净空检测，防止树和石头挡住建造位
            System.Random rng = new System.Random(20261230);       // 固定随机种子，布局美观可复现

            // =========================================================================
            // 第 1 层：地表层次与 4 条 X 型辐射泥土路
            // =========================================================================
            GameObject terrainGroup = CreateGroup("01_Terrain_And_Roads", root.transform);

            GameObject outerGround = CreatePrimitive("OuterForestGround", PrimitiveType.Cylinder, terrainGroup.transform,
                new Vector3(0f, -0.56f, 0f), Vector3.zero, new Vector3(114f, 0.5f, 114f), matOuterGrass);
            outerGround.isStatic = true;

            GameObject innerMeadow = CreatePrimitive("InnerCampMeadow", PrimitiveType.Cylinder, terrainGroup.transform,
                new Vector3(0f, -0.45f, 0f), Vector3.zero, new Vector3(38.5f, 0.46f, 38.5f), matInnerMeadow);
            innerMeadow.isStatic = true;

            GameObject centerPlaza = CreatePrimitive("CenterCampPlaza", PrimitiveType.Cylinder, terrainGroup.transform,
                new Vector3(0f, -0.43f, 0f), Vector3.zero, new Vector3(10.2f, 0.45f, 10.2f), matDirtRoad);
            centerPlaza.isStatic = true;

            // 4 条 X 型斜十字辐射泥土路 + 路边自然石板与草丛过渡
            for (int i = 0; i < 4; i++)
            {
                float angle = LaneAngles[i];
                Vector3 dir = AngleToDir(angle);
                Vector3 right = AngleToDir(angle + 90f);

                GameObject road = CreatePrimitive($"Road_{LaneNames[i]}", PrimitiveType.Cube, terrainGroup.transform,
                    dir * 19.5f + new Vector3(0f, 0.015f, 0f),
                    new Vector3(0f, angle, 0f),
                    new Vector3(4.2f, 0.04f, 39f),
                    matDirtRoad);
                road.isStatic = true;

                // 沿路两侧点缀低矮踏脚石与小草，打破笔直几何边缘（鸭科夫自然感关键！）
                for (float d = 7.5f; d <= 32f; d += 4.5f)
                {
                    float side = ((int)d % 2 == 0) ? 1f : -1f;
                    Vector3 edgePos = dir * d + right * (side * (2.35f + (float)rng.NextDouble() * 0.45f));
                    SpawnKitModel("rock-flat-grass", terrainGroup.transform, edgePos,
                        new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * 1.35f, matKit, false);

                    Vector3 grassPos = dir * (d + 1.8f) - right * (side * (2.4f + (float)rng.NextDouble() * 0.6f));
                    SpawnKitModel(rng.NextDouble() > 0.5 ? "patch-grass" : "grass", terrainGroup.transform, grassPos,
                        new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * 1.45f, matKit, false);
                }
            }

            // =========================================================================
            // 第 2 层：中央魔导生存营地（主堡 + 篝火休息角 + 军械工坊角）
            // =========================================================================
            GameObject baseGroup = CreateGroup("02_Center_BaseCamp", root.transform);
            reservedPositions.Add(Vector3.zero);

            // 2.1 中央木台与铁皮指挥主堡（由 Survival Kit 模块拼装）
            SpawnKitModel("structure-floor", baseGroup.transform, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(2.8f, 1.0f, 2.8f), matKit);
            SpawnKitModel("structure-metal-doorway", baseGroup.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 180f, 0f), Vector3.one * 2.15f, matKit);
            SpawnKitModel("structure-roof", baseGroup.transform, new Vector3(0f, 2.15f, 0f), new Vector3(0f, 45f, 0f), Vector3.one * 2.2f, matKit);

            // 主堡屋顶悬浮魔力水晶核心 + 夜晚天蓝魔导光
            CreatePrimitive("KeepMagicCrystal", PrimitiveType.Cube, baseGroup.transform,
                new Vector3(0f, 3.85f, 0f), new Vector3(45f, 45f, 0f), new Vector3(0.85f, 0.85f, 0.85f), matKeepCrystal);
            nightLights.Add(CreatePointLight("KeepCrystalLight", baseGroup.transform, new Vector3(0f, 4.2f, 0f), new Color(0.45f, 0.88f, 1.0f), 18f));

            // 2.2 西侧温馨篝火休息区（让营地立刻活起来！）
            Vector3 campPos = new Vector3(-3.4f, 0.02f, -1.0f);
            SpawnKitModel("campfire-pit", baseGroup.transform, campPos, Vector3.zero, Vector3.one * 1.45f, matKit);
            CreatePrimitive("CampfireEmber", PrimitiveType.Sphere, baseGroup.transform,
                campPos + new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), matCampfireGlow);
            nightLights.Add(CreatePointLight("CampfireNightLight", baseGroup.transform, campPos + Vector3.up * 1.1f, new Color(1.0f, 0.65f, 0.25f), 11f));

            SpawnKitModel("tent-canvas", baseGroup.transform, new Vector3(-4.1f, 0.02f, 1.55f), new Vector3(0f, 140f, 0f), Vector3.one * 1.65f, matKit);
            SpawnKitModel("tree-log-small", baseGroup.transform, new Vector3(-2.3f, 0.02f, -1.85f), new Vector3(0f, 32f, 0f), Vector3.one * 1.35f, matKit);
            SpawnKitModel("bedroll", baseGroup.transform, new Vector3(-4.4f, 0.02f, -0.35f), new Vector3(0f, 78f, 0f), Vector3.one * 1.3f, matKit);

            // 2.3 东侧军械补给工坊角（呼应拿步枪的 Kipfel！）
            SpawnKitModel("workbench-anvil", baseGroup.transform, new Vector3(3.15f, 0.02f, 1.15f), new Vector3(0f, -125f, 0f), Vector3.one * 1.45f, matKit);
            SpawnKitModel("workbench", baseGroup.transform, new Vector3(3.6f, 0.02f, -0.55f), new Vector3(0f, -95f, 0f), Vector3.one * 1.45f, matKit);
            SpawnKitModel("box-large", baseGroup.transform, new Vector3(2.5f, 0.02f, -2.0f), new Vector3(0f, 18f, 0f), Vector3.one * 1.35f, matKit);
            SpawnKitModel("barrel", baseGroup.transform, new Vector3(3.45f, 0.02f, -2.15f), Vector3.zero, Vector3.one * 1.35f, matKit);
            SpawnKitModel("chest", baseGroup.transform, new Vector3(1.85f, 0.02f, 2.25f), new Vector3(0f, 210f, 0f), Vector3.one * 1.35f, matKit);

            // =========================================================================
            // 第 3 层：19 个固定建造点位（木台底座 + 战术色环 + 主题氛围道具）
            // =========================================================================
            GameObject slotsGroup = CreateGroup("03_BuildSlots_19", root.transform);

            // 3.1 内圈安全区（R=7.2~7.6m：2 经济位 + 2 内防塔位）
            CreateDressedSlot("Slot_Inner_Economy_01", slotsGroup.transform, PolarToPos(0f, 7.2f), 0f, 2.4f, matSlotEconomy, matKit, "resource-wood");
            CreateDressedSlot("Slot_Inner_Economy_02", slotsGroup.transform, PolarToPos(180f, 7.2f), 0f, 2.4f, matSlotEconomy, matKit, "resource-planks");
            CreateDressedSlot("Slot_Inner_Tower_01",   slotsGroup.transform, PolarToPos(90f, 7.6f), 0f, 2.2f, matSlotTower, matKit, null);
            CreateDressedSlot("Slot_Inner_Tower_02",   slotsGroup.transform, PolarToPos(270f, 7.6f), 0f, 2.2f, matSlotTower, matKit, null);
            reservedPositions.AddRange(new[] { PolarToPos(0f, 7.2f), PolarToPos(180f, 7.2f), PolarToPos(90f, 7.6f), PolarToPos(270f, 7.6f) });

            // 3.2 中圈防线（4 个隘口城墙位 R=15m + 6 个高台防御塔位 R=12.6m）
            for (int i = 0; i < 4; i++)
            {
                float angle = LaneAngles[i];
                Vector3 wallPos = PolarToPos(angle, 15f);
                reservedPositions.Add(wallPos);

                GameObject wallSlot = CreateGroup($"Slot_Mid_Wall_{LaneNames[i]}", slotsGroup.transform);
                wallSlot.transform.position = wallPos;
                wallSlot.transform.rotation = Quaternion.Euler(0f, angle, 0f);

                // 城墙建造位清晰底座
                CreatePrimitive("WallPad", PrimitiveType.Cube, wallSlot.transform,
                    new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(4.5f, 0.14f, 1.25f), matSlotWall);
                // 路口两侧固定木质加固桩 + 指向怪区的路标
                SpawnKitModel("fence-fortified", wallSlot.transform, new Vector3(-2.65f, 0.02f, 0f), Vector3.zero, Vector3.one * 1.35f, matKit);
                SpawnKitModel("fence-fortified", wallSlot.transform, new Vector3(2.65f, 0.02f, 0f), Vector3.zero, Vector3.one * 1.35f, matKit);
                SpawnKitModel("signpost", wallSlot.transform, new Vector3(3.15f, 0.02f, 1.2f), new Vector3(0f, 20f, 0f), Vector3.one * 1.4f, matKit, false);
            }

            float[] midTowerAngles = { 25f, 65f, 155f, 205f, 245f, 335f };
            for (int i = 0; i < midTowerAngles.Length; i++)
            {
                Vector3 pos = PolarToPos(midTowerAngles[i], 12.6f);
                reservedPositions.Add(pos);
                CreateDressedSlot($"Slot_Mid_Tower_0{i + 1}", slotsGroup.transform, pos, midTowerAngles[i], 2.35f, matSlotTower, matKit, null);
            }

            // 3.3 外圈高危富矿/前哨位（主堡 Lv2 解锁区，R=23.5m）
            float[] outpostAngles = { 0f, 90f, 180f, 270f };
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = PolarToPos(outpostAngles[i], 23.5f);
                reservedPositions.Add(pos);
                CreateDressedSlot($"Slot_Outer_Outpost_0{i + 1}", slotsGroup.transform, pos, outpostAngles[i], 2.65f, matSlotOutpost, matKit, "resource-stone-large");
            }

            // =========================================================================
            // 第 4 层：领地外圈木栅栏围墙（自动在 4 条路口留出门洞 + 守门夜晚篝火）
            // =========================================================================
            GameObject fenceGroup = CreateGroup("04_Camp_Perimeter_Fences", root.transform);
            float fenceRadius = 18.2f;
            int fenceSegments = 48;
            for (int i = 0; i < fenceSegments; i++)
            {
                float angle = i * (360f / fenceSegments);
                // 靠近 4 条主路（±12° 内）留出宽敞路口门洞，不挡怪物和玩家
                if (IsNearAnyLane(angle, 12.5f)) continue;

                Vector3 pos = PolarToPos(angle, fenceRadius);
                string fenceName = (i % 4 == 0) ? "fence-fortified" : "fence";
                SpawnKitModel(fenceName, fenceGroup.transform, pos, new Vector3(0f, angle, 0f), new Vector3(1.65f, 1.55f, 1.55f), matKit);
            }

            // 4 个路口旁立上守门篝火架（夜晚点亮暖黄火光，氛围绝美！）
            for (int i = 0; i < 4; i++)
            {
                float gateLampAngle = LaneAngles[i] + 13.5f;
                Vector3 lampPos = PolarToPos(gateLampAngle, 17.5f);
                SpawnKitModel("campfire-stand", fenceGroup.transform, lampPos, new Vector3(0f, gateLampAngle, 0f), Vector3.one * 1.45f, matKit);
                CreatePrimitive($"GateFire_{LaneNames[i]}", PrimitiveType.Sphere, fenceGroup.transform,
                    lampPos + new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), matCampfireGlow);
                nightLights.Add(CreatePointLight($"GateLampLight_{LaneNames[i]}", fenceGroup.transform,
                    lampPos + Vector3.up * 1.6f, new Color(1.0f, 0.74f, 0.35f), 13f));
            }

            // =========================================================================
            // 第 5 层：鸭科夫式「聚簇法」森林与自然草地（严格净空检测，绝不挡路/挡点位）
            // =========================================================================
            GameObject natureGroup = CreateGroup("05_Forest_And_Nature", root.transform);
            string[] greenTrees  = { "tree", "tree-tall" };
            string[] autumnTrees = { "tree-autumn", "tree-autumn-tall" };
            string[] rocks       = { "rock-a", "rock-b", "rock-c" };
            string[] grasses     = { "grass", "grass-large", "patch-grass", "patch-grass-large" };

            // 5.1 外围森林聚簇（R = 20.5m ~ 47m，44 个自然树丛）
            int clusterCount = 0;
            int maxAttempts = 260;
            for (int attempt = 0; attempt < maxAttempts && clusterCount < 44; attempt++)
            {
                float angle = (float)(rng.NextDouble() * 360.0);
                float radius = 20.8f + (float)(rng.NextDouble() * 26.0);
                Vector3 center = PolarToPos(angle, radius);

                // 净空检查：远离 4 条道路与 19 个建造点位
                if (!IsPositionClear(center, 4.4f, 4.2f, reservedPositions)) continue;
                clusterCount++;

                // 主树（75% 清新绿树 + 25% 温暖秋叶树增加鸭科夫色彩层次）
                bool isAutumn = rng.NextDouble() < 0.25;
                string[] pool = isAutumn ? autumnTrees : greenTrees;
                string mainTree = pool[rng.Next(pool.Length)];
                float treeScale = 1.95f + (float)rng.NextDouble() * 0.75f;
                SpawnKitModel(mainTree, natureGroup.transform, center,
                    new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * treeScale, matKit);

                // 伴生副树（70% 概率在旁边长一棵小一点的树形成簇）
                if (rng.NextDouble() < 0.70)
                {
                    Vector3 subPos = center + PolarToPos((float)rng.NextDouble() * 360f, 1.8f + (float)rng.NextDouble() * 1.4f);
                    if (IsPositionClear(subPos, 3.8f, 3.6f, reservedPositions))
                    {
                        string subTree = pool[rng.Next(pool.Length)];
                        float subScale = 1.35f + (float)rng.NextDouble() * 0.5f;
                        SpawnKitModel(subTree, natureGroup.transform, subPos,
                            new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * subScale, matKit);
                    }
                }

                // 树脚下配 1 块圆润石头或倒木
                Vector3 rockPos = center + PolarToPos((float)rng.NextDouble() * 360f, 1.5f + (float)rng.NextDouble() * 1.3f);
                if (IsPositionClear(rockPos, 3.3f, 3.2f, reservedPositions))
                {
                    string prop = rng.NextDouble() < 0.22 ? "tree-log" : rocks[rng.Next(rocks.Length)];
                    SpawnKitModel(prop, natureGroup.transform, rockPos,
                        new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (1.25f + (float)rng.NextDouble() * 0.6f), matKit);
                }

                // 周围撒 2~3 簇小草
                int tuftCount = 2 + rng.Next(2);
                for (int g = 0; g < tuftCount; g++)
                {
                    Vector3 grassPos = center + PolarToPos((float)rng.NextDouble() * 360f, 1.2f + (float)rng.NextDouble() * 2.4f);
                    if (IsPositionClear(grassPos, 2.8f, 2.5f, reservedPositions))
                    {
                        SpawnKitModel(grasses[rng.Next(grasses.Length)], natureGroup.transform, grassPos,
                            new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (1.3f + (float)rng.NextDouble() * 0.6f), matKit, false);
                    }
                }
            }

            // 5.2 领地内部草坪精致点缀（低矮草丛、踏脚石与零星木桶，绝不挡视线和走位）
            for (int i = 0; i < 36; i++)
            {
                float angle = (float)(rng.NextDouble() * 360.0);
                float radius = 6.2f + (float)(rng.NextDouble() * 10.8);
                Vector3 pos = PolarToPos(angle, radius);
                if (!IsPositionClear(pos, 3.1f, 2.6f, reservedPositions)) continue;

                string tinyProp = rng.NextDouble() < 0.18 ? "rock-flat-grass" : grasses[rng.Next(grasses.Length)];
                SpawnKitModel(tinyProp, natureGroup.transform, pos,
                    new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (1.15f + (float)rng.NextDouble() * 0.45f), matKit, false);
            }

            // =========================================================================
            // 第 6 层：4 个外围刷怪门地标（R = 36m）
            // =========================================================================
            GameObject spawnGroup = CreateGroup("06_Enemy_SpawnGates", root.transform);
            for (int i = 0; i < 4; i++)
            {
                float angle = LaneAngles[i];
                Vector3 pos = PolarToPos(angle, 36f);
                GameObject gate = CreateGroup($"SpawnPoint_{LaneNames[i]}", spawnGroup.transform);
                gate.transform.position = pos;
                gate.transform.rotation = Quaternion.Euler(0f, angle, 0f);

                SpawnKitModel("rock-b", gate.transform, new Vector3(-2.6f, 0f, 0f), new Vector3(0f, 35f, 0f), Vector3.one * 2.1f, matKit);
                SpawnKitModel("rock-c", gate.transform, new Vector3(2.6f, 0f, 0f), new Vector3(0f, -40f, 0f), Vector3.one * 2.1f, matKit);
                GameObject crystal = CreatePrimitive("PortalCrystal", PrimitiveType.Cube, gate.transform,
                    new Vector3(0f, 2.1f, 0f), new Vector3(45f, 45f, 0f), new Vector3(1.1f, 1.1f, 1.1f), matSpawnCrystal);
                Object.DestroyImmediate(crystal.GetComponent<Collider>());
            }

            // =========================================================================
            // 第 7 层：配置鸭科夫比例相机 + 明亮日夜光影 + 左下角圆形小地图
            // =========================================================================
            Light dirLight = FindOrCreateDirectionalLight();
            GameObject sysObj = GameObject.Find("GameSystems");
            if (sysObj == null)
            {
                sysObj = new GameObject("GameSystems");
                Undo.RegisterCreatedObjectUndo(sysObj, "Create GameSystems");
            }

            DayNightController dayNight = sysObj.GetComponent<DayNightController>();
            if (dayNight == null) dayNight = sysObj.AddComponent<DayNightController>();
            dayNight.mainDirectionalLight = dirLight;
            dayNight.nightPointLights = nightLights.ToArray();
            dayNight.dayLightIntensity = 1.18f;
            dayNight.ApplyBlend(0f); // 默认清新白天！

            // 挂上左下角圆形小地图
            MinimapController minimap = sysObj.GetComponent<MinimapController>();
            if (minimap == null) minimap = sysObj.AddComponent<MinimapController>();
            minimap.territoryCenter = Vector3.zero;
            minimap.minimapWorldRadius = 36f;

            // 配置 Main Camera 为鸭科夫近中距饱满视角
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
            mainCam.backgroundColor = new Color(0.76f, 0.90f, 0.97f);

            IsometricTDCamera isoCam = mainCam.GetComponent<IsometricTDCamera>();
            if (isoCam == null) isoCam = mainCam.gameObject.AddComponent<IsometricTDCamera>();
            isoCam.territoryCenter = Vector3.zero;
            isoCam.focusYOffset = 0.55f;
            isoCam.pitchAngle = 44f;
            isoCam.yawAngle = 0f;
            isoCam.cameraFov = 30f;
            isoCam.defaultDistance = 9.8f; // 鸭科夫同款饱满清晰人物占比！
            isoCam.minDistance = 6.8f;
            isoCam.maxDistance = 28f;
            isoCam.overviewDistance = 29f;

            // 定位主角到中央主堡南侧空地
            KipfelAnimController existingHero = Object.FindObjectOfType<KipfelAnimController>();
            Transform heroTr = existingHero != null ? existingHero.transform : null;
            if (heroTr == null)
            {
                GameObject kipfelPrefab = FindKipfelPrefab();
                if (kipfelPrefab != null)
                {
                    GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(kipfelPrefab);
                    hero.transform.position = new Vector3(0f, 0.05f, -4.3f);
                    hero.transform.rotation = Quaternion.identity;
                    if (hero.GetComponent<KipfelAnimController>() == null)
                    {
                        hero.AddComponent<KipfelAnimController>();
                    }
                    heroTr = hero.transform;
                    Undo.RegisterCreatedObjectUndo(hero, "Spawn Kipfel Hero");
                }
            }
            else
            {
                heroTr.position = new Vector3(0f, 0.05f, -4.3f);
            }

            if (heroTr != null)
            {
                isoCam.target = heroTr;
                minimap.playerTarget = heroTr;
            }

            // 立即把相机对准主角位置预览
            Vector3 previewFocus = (heroTr != null ? heroTr.position : Vector3.zero) + Vector3.up * isoCam.focusYOffset;
            Quaternion previewRot = Quaternion.Euler(isoCam.pitchAngle, isoCam.yawAngle, 0f);
            mainCam.transform.rotation = previewRot;
            mainCam.transform.position = previewFocus - (previewRot * Vector3.forward) * isoCam.defaultDistance;

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;

            Debug.Log("[DuckovTerritorySceneBuilder] 鸭科夫风格生存领地场景搭建完成！包含中央营地、木栅栏围墙、44组外围森林聚簇、19个建造点位、昼夜篝火光影(N键)与左下角圆形小地图！");
        }

        // =========================================================================
        // 辅助方法：净空检测、点位装饰、模型实例化与材质统一
        // =========================================================================

        private static void CreateDressedSlot(string slotName, Transform parent, Vector3 pos, float rotY,
            float diameter, Material ringMat, Material kitMat, string decorProp)
        {
            GameObject slot = CreateGroup(slotName, parent);
            slot.transform.position = pos;
            slot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // 清晰色标底座圆盘
            CreatePrimitive("SlotRing", PrimitiveType.Cylinder, slot.transform,
                new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(diameter, 0.06f, diameter), ringMat);
            // 中央铺一块生存木板台面
            SpawnKitModel("floor-old", slot.transform, new Vector3(0f, 0.09f, 0f), Vector3.zero, Vector3.one * (diameter * 0.56f), kitMat, false);

            // 经济/富矿位旁边摆一点资源堆暗示用途
            if (!string.IsNullOrEmpty(decorProp))
            {
                SpawnKitModel(decorProp, slot.transform, new Vector3(diameter * 0.42f, 0.04f, -diameter * 0.25f),
                    new Vector3(0f, 35f, 0f), Vector3.one * 1.15f, kitMat, false);
            }
        }

        private static GameObject SpawnKitModel(string fbxName, Transform parent, Vector3 localPos,
            Vector3 localEuler, Vector3 localScale, Material unifiedMat, bool markStatic = true)
        {
            string assetPath = $"{KitRoot}/{fbxName}.fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localEulerAngles = localEuler;
            inst.transform.localScale = localScale;
            if (markStatic) inst.isStatic = true;

            // 统一替换成我们的 URP 14 ChibiToon 材质，保证全部模型画风清新一致、不发黑不发粉！
            if (unifiedMat != null)
            {
                foreach (var rend in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] mats = new Material[rend.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = unifiedMat;
                    rend.sharedMaterials = mats;
                }
            }
            return inst;
        }

        private static bool IsNearAnyLane(float angleDeg, float halfGapDeg)
        {
            foreach (float lane in LaneAngles)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(angleDeg, lane)) < halfGapDeg) return true;
            }
            return false;
        }

        /// <summary>
        /// 场景布景核心算法：净空检测
        /// 确保程序摆放的树/石头/草丛绝对不会落在 4 条主路宽度内、也不会盖住 19 个建造点位或中央营地。
        /// </summary>
        private static bool IsPositionClear(Vector3 pos, float roadHalfClearance, float slotClearance, List<Vector3> reserved)
        {
            // 1. 避开中央营地区域
            if (new Vector2(pos.x, pos.z).magnitude < 6.0f) return false;

            // 2. 避开 4 条辐射主路（点到射线垂直距离）
            Vector2 p = new Vector2(pos.x, pos.z);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d3 = AngleToDir(LaneAngles[i]);
                Vector2 dir = new Vector2(d3.x, d3.z);
                float proj = Vector2.Dot(p, dir);
                if (proj > 0f && proj < 42f)
                {
                    Vector2 closest = dir * proj;
                    if (Vector2.Distance(p, closest) < roadHalfClearance) return false;
                }
            }

            // 3. 避开 19 个固定建造点位
            foreach (Vector3 r in reserved)
            {
                float distSq = (pos.x - r.x) * (pos.x - r.x) + (pos.z - r.z) * (pos.z - r.z);
                if (distSq < slotClearance * slotClearance) return false;
            }

            return true;
        }

        private static Vector3 AngleToDir(float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        }

        private static Vector3 PolarToPos(float angleDeg, float radius) => AngleToDir(angleDeg) * radius;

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
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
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
                return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        private static Material GetOrCreateToonMat(string matName, Color baseColor, Color shadowColor,
            Color? emission, Texture2D baseMap, float rimIntensity)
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

            if (baseMap != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowColor);
            if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", rimIntensity);
            if (emission.HasValue && mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(target)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
