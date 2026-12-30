using System.Collections.Generic;
using MagicTerritory.CameraSystem;
using MagicTerritory.Core;
using MagicTerritory.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MagicTerritory.EditorTools
{
    /// <summary>
    /// 《晴空度假镇 V2 · Thronefall 式双路汇合围合街区》一键搭建器
    /// 特点：
    ///   - 紧凑 2 路南→北纵深推进（A路第1波开，B路第4波开），中间设街心绿岛与横穿救火捷径，单人3秒支援全线
    ///   - 三道清晰纵深防线：前哨双墙(Z=-15) -> 中央广场总墙(Z=+7) -> 北侧主堡与安全经济院(Z=+17)
    ///   - U 型度假建筑群封死北/西/东三面边界，南侧用低矮栅栏+灌木+小车封边（绝不挡 44° 镜头）
    ///   - 自动给主角补齐 CharacterController 并加外围隐形围墙 Collider，彻底限制主角在 30m×46m 街区内活动
    /// </summary>
    public static class ResortTownMapBuilder
    {
        private const string PrefabRoot = "Assets/ResortTown/Prefabs/";
        private const string MatDir = "Assets/GameRes/Materials/ResortTD";

        [MenuItem("Tools/搭建晴空度假镇塔防地图 (V2 双路围合版)")]
        public static void BuildResortTownMap()
        {
            DestroyIfExists("Maps");
            DestroyIfExists("Territory_Whitebox");
            DestroyIfExists("Territory_SurvivalCamp");

            GameObject mapsRoot = new GameObject("Maps");
            Undo.RegisterCreatedObjectUndo(mapsRoot, "Build ResortTown V2 Map");

            var prefabCache = new Dictionary<string, GameObject>();
            var nightLights = new List<Light>();

            EnsureFolder("Assets/GameRes", "Materials");
            EnsureFolder("Assets/GameRes/Materials", "ResortTD");

            Material matCrystal = GetOrCreateToonMat("RT_KeepCrystal", new Color(0.45f, 0.90f, 1.00f), new Color(0.30f, 0.60f, 0.95f), new Color(0.45f, 1.55f, 2.40f));
            Material matEcon    = GetOrCreateToonMat("RT_SlotEcon",    new Color(0.98f, 0.78f, 0.24f), new Color(0.75f, 0.54f, 0.40f), new Color(0.18f, 0.12f, 0.02f));
            Material matTower   = GetOrCreateToonMat("RT_SlotTower",   new Color(0.28f, 0.64f, 0.98f), new Color(0.32f, 0.46f, 0.80f), new Color(0.05f, 0.12f, 0.24f));
            Material matMainTwr = GetOrCreateToonMat("RT_SlotMainTwr", new Color(0.18f, 0.78f, 0.98f), new Color(0.28f, 0.52f, 0.84f), new Color(0.08f, 0.18f, 0.28f));
            Material matWall    = GetOrCreateToonMat("RT_SlotWall",    new Color(0.92f, 0.94f, 0.98f), new Color(0.58f, 0.62f, 0.78f), new Color(0.06f, 0.08f, 0.12f));
            Material matOutpost = GetOrCreateToonMat("RT_SlotOutpost", new Color(0.96f, 0.54f, 0.22f), new Color(0.68f, 0.42f, 0.48f), new Color(0.22f, 0.08f, 0.02f));
            Material matSpawn   = GetOrCreateToonMat("RT_SpawnRift",   new Color(0.68f, 0.24f, 0.95f), new Color(0.35f, 0.15f, 0.58f), new Color(1.40f, 0.32f, 1.90f));

            // =========================================================================
            // 1. 01_Roads 父节点 (Y = -0.10)：西 A 路 + 东 B 路 + 中央横向汇合大道
            // =========================================================================
            GameObject roadsGroup = MakeGroup("01_Roads", mapsRoot.transform, -0.10f);
            float[] southNorthSteps = { -27f, -21f, -15f, -9f, -3f };
            foreach (float z in southNorthSteps)
            {
                // 西侧 A 路 (X = -9, RotY = 0 虚线沿南北)
                Place(prefabCache, "Ground/Road_1", roadsGroup.transform, -9f, 0f, z, 0f, 1f, true, false);
                // 东侧 B 路 (X = +9, RotY = 0 虚线沿南北)
                Place(prefabCache, "Ground/Road_1", roadsGroup.transform,  9f, 0f, z, 0f, 1f, true, false);

                // 两侧路牙 Border_1
                Place(prefabCache, "Ground/Border_1", roadsGroup.transform, -12.05f, 0f, z, 90f, 1f, true, false);
                Place(prefabCache, "Ground/Border_1", roadsGroup.transform,  -5.95f, 0f, z, 90f, 1f, true, false);
                Place(prefabCache, "Ground/Border_1", roadsGroup.transform,   5.95f, 0f, z, 90f, 1f, true, false);
                Place(prefabCache, "Ground/Border_1", roadsGroup.transform,  12.05f, 0f, z, 90f, 1f, true, false);
            }

            // 中段横向汇合大道 (Z = +3, X = -9, -3, +3, +9)
            float[] horizSteps = { -9f, -3f, 3f, 9f };
            foreach (float x in horizSteps)
            {
                Place(prefabCache, "Ground/Road_1", roadsGroup.transform, x, 0f, 3f, 90f, 1f, true, false);
            }
            // 横向大道边界路牙（中央 X∈[-6,+6] 北缘留空，直通广场总城墙！）
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform, -12.05f, 0f,  3.0f, 90f, 1f, true, false);
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform,  12.05f, 0f,  3.0f, 90f, 1f, true, false);
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform,  -9.0f,  0f,  6.05f, 0f, 1f, true, false);
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform,   9.0f,  0f,  6.05f, 0f, 1f, true, false);
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform,  -3.0f,  0f, -0.05f, 0f, 1f, true, false);
            Place(prefabCache, "Ground/Border_1", roadsGroup.transform,   3.0f,  0f, -0.05f, 0f, 1f, true, false);

            // =========================================================================
            // 2. 02_Sidewalks_And_Grass 父节点 (Y = 0.00)：广场 + 街心绿岛 + 两侧人行道 + 外围铺地
            // =========================================================================
            GameObject groundGroup = MakeGroup("02_Sidewalks_And_Grass", mapsRoot.transform, 0f);

            // 2.1 北侧中央广场与后排大本营 (X ∈ [-15, +15], Z ∈ [+6, +24])
            for (float x = -13.5f; x <= 13.6f; x += 3f)
            {
                for (float z = 7.5f; z <= 22.6f; z += 3f)
                {
                    Place(prefabCache, "Ground/Sidewalk_2", groundGroup.transform, x, 0f, z, 0f, 1f, true, false);
                }
            }

            // 2.2 东西两翼 3m 宽人行道带 (X = ±13.5, Z ∈ [-27, +6])
            for (float z = -25.5f; z <= 4.6f; z += 3f)
            {
                Place(prefabCache, "Ground/Sidewalk_2", groundGroup.transform, -13.5f, 0f, z, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk_2", groundGroup.transform,  13.5f, 0f, z, 0f, 1f, true, false);
            }

            // 2.3 中央街心绿岛 (X ∈ [-6, +6], Z ∈ [-24, 0]) + 横穿救火捷径 (Z = -9)
            float[] medianZ = { -3f, -9f, -15f, -21f };
            foreach (float mz in medianZ)
            {
                Place(prefabCache, "Ground/Grass", groundGroup.transform, -3f, 0f, mz, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Grass", groundGroup.transform,  3f, 0f, mz, 0f, 1f, true, false);
            }
            // 横穿救火石板人行道 (Z = -9, 微微抬高 +0.02 清晰分界)
            for (float sx = -4.5f; sx <= 4.6f; sx += 3f)
            {
                Place(prefabCache, "Ground/Sidewalk_2", groundGroup.transform, sx, 0.02f, -9f, 0f, 1f, true, false);
            }

            // 2.4 U 型建筑底部街区地砖（北/西/东建筑脚下）
            for (float bx = -27f; bx <= 27.1f; bx += 6f)
            {
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform, bx, 0f, 25.5f, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform, bx, 0f, 28.5f, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform, bx, 0f, 31.5f, 0f, 1f, true, false);
            }
            for (float bz = -6f; bz <= 21.1f; bz += 3f)
            {
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform, -18f, 0f, bz, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform, -24f, 0f, bz, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform,  18f, 0f, bz, 0f, 1f, true, false);
                Place(prefabCache, "Ground/Sidewalk", groundGroup.transform,  24f, 0f, bz, 0f, 1f, true, false);
            }

            // 2.5 外围大草坪裙边（铺满 -45..+45，杜绝任何镜头露白）
            for (float gx = -45f; gx <= 45.1f; gx += 6f)
            {
                for (float gz = -39f; gz <= 45.1f; gz += 6f)
                {
                    if (Mathf.Abs(gx) <= 14.5f && gz >= -27f && gz <= 23.5f) continue;
                    Place(prefabCache, "Ground/Grass", groundGroup.transform, gx, -0.06f, gz, 0f, 1f, true, false);
                }
            }

            // =========================================================================
            // 3. 03_U_Enclosing_Buildings：U 型连排度假建筑（封死北/西/东三面边界！）
            // =========================================================================
            GameObject bldgGroup = MakeGroup("03_U_Enclosing_Buildings", mapsRoot.transform, 0f);

            // 3.1 北侧天际线大墙（3 栋高楼紧挨封死北面，全部正面朝南！）
            Place(prefabCache, "Buildings/Building_7", bldgGroup.transform, -16.5f, 0f, 29.0f,   0f, 1.0f);
            Place(prefabCache, "Buildings/Building_9", bldgGroup.transform,   0.0f, 0f, 29.5f, 180f, 0.92f);
            Place(prefabCache, "Buildings/Building_8", bldgGroup.transform,  16.5f, 0f, 29.0f, 180f, 0.95f);

            // 3.2 西侧连排商业建筑（正面朝东面向街区，夹出精致步行街！）
            Place(prefabCache, "Buildings/Building_4", bldgGroup.transform, -21.0f, 0f, 16.5f,  90f, 0.92f);
            Place(prefabCache, "Buildings/Building_2", bldgGroup.transform, -20.2f, 0f,  6.5f,  90f, 0.92f);
            Place(prefabCache, "Buildings/Building_1", bldgGroup.transform, -19.2f, 0f, -2.5f, -90f, 0.92f);
            Place(prefabCache, "Props/Sign_coffee_house", bldgGroup.transform, -15.4f, 0f,  8.5f,  90f, 1f);
            Place(prefabCache, "Plants/Palm_2", bldgGroup.transform, -26.5f, 0f, 24.5f, 25f, 1f);
            Place(prefabCache, "Plants/Palm_1", bldgGroup.transform, -15.8f, 0f, 22.8f, 15f, 1f);

            // 3.3 东侧连排度假商铺（正面朝西面向街区！）
            Place(prefabCache, "Buildings/Building_5", bldgGroup.transform,  21.0f, 0f, 16.5f, -90f, 0.92f);
            Place(prefabCache, "Buildings/Building_2", bldgGroup.transform,  20.2f, 0f,  6.5f, -90f, 0.92f);
            Place(prefabCache, "Buildings/Building_1", bldgGroup.transform,  19.2f, 0f, -2.5f,  90f, 0.92f);
            Place(prefabCache, "Props/Sign_pizza", bldgGroup.transform,  15.4f, 0f,  8.5f, -90f, 1f);
            Place(prefabCache, "Plants/Palm_2", bldgGroup.transform,  26.5f, 0f, 24.5f, -40f, 1f);
            Place(prefabCache, "Plants/Clumb_1", bldgGroup.transform, 15.8f, 0f, 22.8f, -20f, 0.85f);

            // =========================================================================
            // 4. 04_South_LowBoundaries_And_MedianPark：南侧低矮围栏/灌木封边 + 街心绿岛
            // =========================================================================
            GameObject lowGroup = MakeGroup("04_South_LowBoundaries_And_MedianPark", mapsRoot.transform, 0f);

            // 4.1 西南段 & 东南段低矮围栏墙 (|X| = 15.4, Z = -8 .. -24，完全不挡 44° 镜头！)
            float[] fenceZ = { -8.5f, -12.5f, -16.5f, -20.5f, -24.5f };
            foreach (float fz in fenceZ)
            {
                Place(prefabCache, "Props/Fence_1", lowGroup.transform, -15.4f, 0f, fz, 90f, 1f);
                Place(prefabCache, "Props/Fence_2", lowGroup.transform,  15.4f, 0f, fz, 90f, 1f);
            }
            // 围栏外侧茂密灌木带 + 停放小车 + 远角棕榈
            Place(prefabCache, "Plants/Bush_1", lowGroup.transform, -17.8f, 0f, -10.5f, 20f, 1.4f, true, false);
            Place(prefabCache, "Plants/Bush_2", lowGroup.transform, -18.2f, 0f, -14.5f, 80f, 1.45f, true, false);
            Place(prefabCache, "Plants/Bush_1", lowGroup.transform, -17.6f, 0f, -19.0f, 130f, 1.35f, true, false);
            Place(prefabCache, "Vehicles/Car Green", lowGroup.transform, -19.5f, 0f, -23.0f, 15f, 1f);
            Place(prefabCache, "Plants/Palm_1", lowGroup.transform, -23.5f, 0f, -15.0f, 35f, 1f);

            Place(prefabCache, "Plants/Bush_2", lowGroup.transform,  17.8f, 0f, -10.5f, 50f, 1.4f, true, false);
            Place(prefabCache, "Plants/Bush_1", lowGroup.transform,  18.2f, 0f, -14.5f, 110f, 1.45f, true, false);
            Place(prefabCache, "Plants/Bush_2", lowGroup.transform,  17.6f, 0f, -19.0f, 10f, 1.35f, true, false);
            Place(prefabCache, "Vehicles/Car Red", lowGroup.transform,  19.5f, 0f, -23.0f, -15f, 1f);
            Place(prefabCache, "Plants/Palm_1", lowGroup.transform,  23.5f, 0f, -15.0f, -45f, 1f);

            // 南端街心公园底边封口栅栏 (Z = -24.2)
            Place(prefabCache, "Props/Fence_1", lowGroup.transform, -2.0f, 0f, -24.2f, 0f, 1f);
            Place(prefabCache, "Props/Fence_1", lowGroup.transform,  2.0f, 0f, -24.2f, 0f, 1f);

            // 4.2 街心绿岛低矮装饰（绝不遮挡视野，又让中间非常好看！）
            Place(prefabCache, "Plants/Bush_1", lowGroup.transform, -2.5f, 0f, -3.5f, 25f, 1.25f, true, false);
            Place(prefabCache, "Plants/Bush_2", lowGroup.transform,  2.6f, 0f, -3.8f, 95f, 1.20f, true, false);
            Place(prefabCache, "Props/Bench",   lowGroup.transform,  0.0f, 0f, -5.5f, 180f, 1f);
            Place(prefabCache, "Props/Umbrella",lowGroup.transform,  0.0f, 0f, -18.5f, 20f, 0.85f);
            Place(prefabCache, "Props/Table",   lowGroup.transform,  0.0f, 0f, -18.5f, 0f, 1f);
            Place(prefabCache, "Plants/Bush_2", lowGroup.transform, -3.2f, 0f, -21.0f, 60f, 1.25f, true, false);
            Place(prefabCache, "Plants/Bush_1", lowGroup.transform,  3.2f, 0f, -21.0f, 140f, 1.25f, true, false);

            // =========================================================================
            // 5. 05_CenterKeep_And_StreetProps：北侧主堡大本营 + 广场生活气息 + 路灯红绿灯
            // =========================================================================
            GameObject keepGroup = MakeGroup("05_CenterKeep_And_StreetProps", mapsRoot.transform, 0f);

            // 中央魔力主堡 (0, 0, +17.5)
            Place(prefabCache, "Props/Clumb_empty_1", keepGroup.transform, 0f, 0f, 17.5f, 0f, 1.4f);
            MakePad("KeepBasePedestal", keepGroup.transform, new Vector3(0f, 0.35f, 17.5f), new Vector3(1.6f, 0.35f, 1.6f), matWall, PrimitiveType.Cylinder);
            MakePad("KeepUpperRing",    keepGroup.transform, new Vector3(0f, 0.72f, 17.5f), new Vector3(1.1f, 0.12f, 1.1f), matEcon, PrimitiveType.Cylinder);
            GameObject keepCrystal = MakePad("KeepMagicCrystal", keepGroup.transform, new Vector3(0f, 2.05f, 17.5f), new Vector3(0.85f, 1.15f, 0.85f), matCrystal, PrimitiveType.Cube);
            keepCrystal.transform.localEulerAngles = new Vector3(45f, 45f, 0f);
            nightLights.Add(MakeNightLight("KeepCrystalLight", keepGroup.transform, new Vector3(0f, 3.0f, 17.5f), new Color(0.45f, 0.88f, 1.0f), 19f));

            // 后院温馨小道具（冰淇淋车、遮阳伞、长椅、小摩托）
            Place(prefabCache, "Vehicles/Ice_Cream_Cart", keepGroup.transform,  4.8f, 0.21f, 13.5f, -35f, 0.88f);
            Place(prefabCache, "Props/Umbrella",          keepGroup.transform, -5.0f, 0f,    13.5f,  15f, 0.72f);
            Place(prefabCache, "Props/Table",             keepGroup.transform, -5.0f, 0f,    13.5f,   0f, 0.9f);
            Place(prefabCache, "Props/Bench",             keepGroup.transform, -3.5f, 0f,    20.5f, 160f, 1f);
            Place(prefabCache, "Props/Bench",             keepGroup.transform,  3.5f, 0f,    20.5f, -160f, 1f);
            Place(prefabCache, "Vehicles/Motorbike Blue", keepGroup.transform, -13.2f, 0f,   12.0f,  75f, 1f);
            Place(prefabCache, "Vehicles/Motorbike Pizza",keepGroup.transform,  13.2f, 0f,   12.0f, -75f, 1f);

            // 汇合路口红绿灯 + 沿路路灯（配 4 盏夜晚暖黄点光源）
            Place(prefabCache, "Props/Traffic_Light 1", keepGroup.transform, -5.8f, 0f,  6.2f,   0f, 0.9f);
            Place(prefabCache, "Props/Traffic_Light 1", keepGroup.transform,  5.8f, 0f,  6.2f, 180f, 0.9f);

            Vector3[] lampCoords = {
                new Vector3(-12.6f, 0f,  -5.5f), new Vector3( 12.6f, 0f,  -5.5f),
                new Vector3(-12.6f, 0f, -18.0f), new Vector3( 12.6f, 0f, -18.0f),
                new Vector3( -5.4f, 0f,  11.5f), new Vector3(  5.4f, 0f,  11.5f)
            };
            float[] lampRots = { 90f, -90f, 90f, -90f, 90f, -90f };
            for (int i = 0; i < lampCoords.Length; i++)
            {
                Place(prefabCache, "Props/Lighter", keepGroup.transform, lampCoords[i].x, 0f, lampCoords[i].z, lampRots[i], 1f);
                if (i < 4)
                {
                    nightLights.Add(MakeNightLight("StreetNightLight_" + i, keepGroup.transform,
                        lampCoords[i] + Vector3.up * 3.4f, new Color(1f, 0.80f, 0.45f), 14f));
                }
            }

            // =========================================================================
            // 6. 06_TD_3Lines_Slots_And_Spawns：三道纵深防线（15 个高价值建造点位 + 2 刷怪口）
            // =========================================================================
            GameObject tdGroup = MakeGroup("06_TD_3Lines_Slots_And_Spawns", mapsRoot.transform, 0f);

            // 第三道（安全大后方 Z=+17.5）：2 个安全经济位
            MakePad("Slot_Safe_Mine_01", tdGroup.transform, new Vector3(-8.5f, 0.03f, 17.5f), new Vector3(2.5f, 0.04f, 2.5f), matEcon);
            MakePad("Slot_Safe_Mine_02", tdGroup.transform, new Vector3( 8.5f, 0.03f, 17.5f), new Vector3(2.5f, 0.04f, 2.5f), matEcon);

            // 第二道（广场总防线 Z=+2.5 ~ +8.5）：1 道宽幅总城墙 + 2 座核心主塔 + 2 座侧翼塔
            MakePad("Slot_Main_Wall",       tdGroup.transform, new Vector3(  0.0f, 0.03f, 7.2f), new Vector3(8.4f, 0.06f, 1.4f), matWall, PrimitiveType.Cube);
            MakePad("Slot_Plaza_Tower_01",  tdGroup.transform, new Vector3( -8.5f, 0.03f, 8.6f), new Vector3(2.5f, 0.05f, 2.5f), matMainTwr);
            MakePad("Slot_Plaza_Tower_02",  tdGroup.transform, new Vector3(  8.5f, 0.03f, 8.6f), new Vector3(2.5f, 0.05f, 2.5f), matMainTwr);
            MakePad("Slot_Plaza_Tower_03",  tdGroup.transform, new Vector3(-13.5f, 0.03f, 2.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);
            MakePad("Slot_Plaza_Tower_04",  tdGroup.transform, new Vector3( 13.5f, 0.03f, 2.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);

            // 第一道（南侧前哨双路防线 Z=-15 ~ -12）：A/B 双前墙 + 4 座前排塔 + 2 座高危外圈富矿
            MakePad("Slot_Front_Wall_A",    tdGroup.transform, new Vector3( -9.0f, -0.06f, -15.0f), new Vector3(5.4f, 0.06f, 1.4f), matWall, PrimitiveType.Cube);
            MakePad("Slot_Front_Wall_B",    tdGroup.transform, new Vector3(  9.0f, -0.06f, -15.0f), new Vector3(5.4f, 0.06f, 1.4f), matWall, PrimitiveType.Cube);

            Place(prefabCache, "Props/Cone", tdGroup.transform, -12.3f, 0f, -15.0f, 0f, 1f, true, false);
            Place(prefabCache, "Props/Cone", tdGroup.transform,  -5.7f, 0f, -15.0f, 0f, 1f, true, false);
            Place(prefabCache, "Props/Cone", tdGroup.transform,   5.7f, 0f, -15.0f, 0f, 1f, true, false);
            Place(prefabCache, "Props/Cone", tdGroup.transform,  12.3f, 0f, -15.0f, 0f, 1f, true, false);

            MakePad("Slot_Front_Tower_01",  tdGroup.transform, new Vector3(-13.5f, 0.03f, -12.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);
            MakePad("Slot_Front_Tower_02",  tdGroup.transform, new Vector3( -3.6f, 0.03f, -12.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);
            MakePad("Slot_Front_Tower_03",  tdGroup.transform, new Vector3(  3.6f, 0.03f, -12.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);
            MakePad("Slot_Front_Tower_04",  tdGroup.transform, new Vector3( 13.5f, 0.03f, -12.5f), new Vector3(2.2f, 0.05f, 2.2f), matTower);

            // 高危外圈富矿（主堡 Lv2 解锁，离刷怪口超近）
            MakePad("Slot_Outer_Mine_A",    tdGroup.transform, new Vector3(-13.5f, 0.03f, -20.5f), new Vector3(2.5f, 0.05f, 2.5f), matOutpost);
            MakePad("Slot_Outer_Mine_B",    tdGroup.transform, new Vector3( 13.5f, 0.03f, -20.5f), new Vector3(2.5f, 0.05f, 2.5f), matOutpost);

            // 南端 2 处刷怪口 (A路主刷怪 Z=-28, B路第4波开启 Z=-28)
            Vector3[] spawns = { new Vector3(-9f, 0f, -28f), new Vector3(9f, 0f, -28f) };
            string[] spawnNames = { "SpawnPoint_A_West", "SpawnPoint_B_East" };
            for (int i = 0; i < 2; i++)
            {
                GameObject sp = MakeGroup(spawnNames[i], tdGroup.transform, 0f);
                sp.transform.localPosition = spawns[i];
                Place(prefabCache, "Props/Block", sp.transform, -3.5f, 0f, 0f, 0f, 1f);
                Place(prefabCache, "Props/Block", sp.transform,  3.5f, 0f, 0f, 0f, 1f);
                GameObject rift = MakePad("RiftCrystal", sp.transform, new Vector3(0f, 1.8f, 0f), new Vector3(1.1f, 1.1f, 1.1f), matSpawn, PrimitiveType.Cube);
                rift.transform.localEulerAngles = new Vector3(45f, 45f, 0f);
                Object.DestroyImmediate(rift.GetComponent<Collider>());
            }

            // =========================================================================
            // 7. 07_PlayableBoundary_Colliders：清爽物理边界（限制主角在 30m×46m 街区内活动！）
            // =========================================================================
            GameObject boundsGroup = MakeGroup("07_PlayableBoundary_Colliders", mapsRoot.transform, 0f);
            // 地面碰撞板（保证 CharacterController 稳稳贴地）
            CreateInvisibleBox("GroundFloorCollider", boundsGroup.transform, new Vector3(0f, -0.5f, -2f), new Vector3(40f, 1f, 60f));
            // 四周围合隐形墙（贴合 U 型建筑立面与南侧栅栏）
            CreateInvisibleBox("Wall_North", boundsGroup.transform, new Vector3(  0.0f, 2f,  23.2f), new Vector3(34f, 4f, 1f));
            CreateInvisibleBox("Wall_South", boundsGroup.transform, new Vector3(  0.0f, 2f, -24.8f), new Vector3(34f, 4f, 1f));
            CreateInvisibleBox("Wall_West",  boundsGroup.transform, new Vector3(-15.0f, 2f,  -1.0f), new Vector3( 1f, 4f, 52f));
            CreateInvisibleBox("Wall_East",  boundsGroup.transform, new Vector3( 15.0f, 2f,  -1.0f), new Vector3( 1f, 4f, 52f));

            // =========================================================================
            // 8. 同步主角位置 + CharacterController、鸭科夫 44° 相机、昼夜系统与左下角小地图
            // =========================================================================
            GameObject kipfelObj = GameObject.Find("Kipfel_Game");
            Transform kipfelTr = kipfelObj != null ? kipfelObj.transform : null;
            if (kipfelTr == null)
            {
                KipfelAnimController[] allKipfels = Object.FindObjectsOfType<KipfelAnimController>(true);
                if (allKipfels.Length > 0)
                {
                    kipfelTr = allKipfels[0].transform;
                    kipfelTr.gameObject.SetActive(true);
                }
            }
            if (kipfelTr != null)
            {
                kipfelTr.position = new Vector3(0f, 0.02f, 12.0f);
                kipfelTr.eulerAngles = new Vector3(0f, 180f, 0f); // 面向正南前线！

                // 确保挂上 CharacterController，使外围建筑/栅栏边界真正挡住主角不乱跑出地图
                CharacterController cc = kipfelTr.GetComponent<CharacterController>();
                if (cc == null) cc = kipfelTr.gameObject.AddComponent<CharacterController>();
                cc.center = new Vector3(0f, 0.56f, 0f);
                cc.radius = 0.35f;
                cc.height = 1.12f;
                cc.stepOffset = 0.25f;
            }

            GameObject sysObj = GameObject.Find("GameSystems");
            if (sysObj == null)
            {
                sysObj = new GameObject("GameSystems");
                Undo.RegisterCreatedObjectUndo(sysObj, "Create GameSystems");
            }

            Light dirLight = null;
            foreach (Light l in Object.FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional) { dirLight = l; break; }
            }

            DayNightController dayNight = sysObj.GetComponent<DayNightController>();
            if (dayNight == null) dayNight = sysObj.AddComponent<DayNightController>();
            dayNight.mainDirectionalLight = dirLight;
            dayNight.nightPointLights = nightLights.ToArray();
            dayNight.dayLightIntensity = 1.25f;
            dayNight.ApplyBlend(0f);

            MinimapController minimap = sysObj.GetComponent<MinimapController>();
            if (minimap == null) minimap = sysObj.AddComponent<MinimapController>();
            minimap.territoryCenter = new Vector3(0f, 0f, -2f);
            minimap.minimapWorldRadius = 30f;
            if (kipfelTr != null) minimap.playerTarget = kipfelTr;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                IsometricTDCamera iso = mainCam.GetComponent<IsometricTDCamera>();
                if (iso == null) iso = mainCam.gameObject.AddComponent<IsometricTDCamera>();
                iso.territoryCenter = new Vector3(0f, 0f, -2f);
                iso.focusYOffset = 0.55f;
                iso.pitchAngle = 44f;
                iso.yawAngle = 0f;
                iso.cameraFov = 30f;
                iso.defaultDistance = 10.5f;
                iso.maxFocusRadius = 26f;
                iso.overviewDistance = 36f;
                if (kipfelTr != null) iso.target = kipfelTr;

                Vector3 focus = (kipfelTr != null ? kipfelTr.position : new Vector3(0f, 0f, 12f)) + Vector3.up * iso.focusYOffset;
                Quaternion rot = Quaternion.Euler(iso.pitchAngle, iso.yawAngle, 0f);
                mainCam.transform.rotation = rot;
                mainCam.transform.position = focus - (rot * Vector3.forward) * iso.defaultDistance;
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = mapsRoot;
            Debug.Log("[ResortTownMapBuilder] V2 双路汇合围合度假镇地图搭建完成！已配置 U 型建筑边界与物理围墙，主角活动区紧凑锁定在 30m×46m 内！");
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

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }

        private static GameObject MakeGroup(string name, Transform parent, float y)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = new Vector3(0f, y, 0f);
            return g;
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
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            return inst;
        }

        private static GameObject MakePad(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            PrimitiveType type = PrimitiveType.Cylinder, float rotY = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            go.transform.localScale = scale;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Light MakeNightLight(string name, Transform parent, Vector3 pos, Color col, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.range = range;
            l.intensity = 0f;
            l.enabled = false;
            return l;
        }

        private static Material GetOrCreateToonMat(string name, Color baseCol, Color shadowCol, Color? emission = null)
        {
            string path = MatDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("MagicTerritory/ChibiToon_URP14");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");

            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (sh != null)
            {
                m.shader = sh;
            }

            m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", shadowCol);
            if (m.HasProperty("_RimIntensity")) m.SetFloat("_RimIntensity", 0.25f);
            if (emission.HasValue && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission.Value);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(target)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
