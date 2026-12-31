using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MagicTerritory.EditorTools
{
    /// <summary>
    /// Kipfel 顶级二次元大作 / 动漫 MMO 质感一键优化器（URP 14 + lilToon 深度调优）：
    /// - 皮肤：次表面暖红过渡 (SSS) + 双层柔和阴影 + 瓷感 MatCap + 柔和轮廓压暗 (RimShade) + 染色细描边
    /// - 头发：动态各向异性天使环高光 (Anisotropy) + 伴生丝滑天使环 MatCap + 丁香紫二层阴影 + 逆光发梢透光
    /// - 服饰：丝绒/缎面布料光泽 MatCap + 微观织物法线 (Bump2nd) + 冷紫/深靛双层褶皱阴影 + 暖阳/冷天双侧边缘光
    /// - 金属：高对比二次元金属 MatCap + 真实金属度/高光滑度 + 精致星芒闪粉 (Glitter)
    /// - 眼睛：角膜湿润星芒 MatCap（精准遮罩仅作用于虹膜）+ 虹膜底部 HDR 微发光
    /// - 光影后处理：ACES 电影级色调映射 + 高质量 Bloom + 色彩对比微调 + 角色专属柔和面部补光与轮廓光
    /// </summary>
    public static class KipfelAAAOptimizer
    {
        private const string KipfelMatDir = "Assets/GameRes/Prefabs/Roles/MOCHIYAMA/Kipfel/Material/PC";
        private const string KipfelTexDir = "Assets/GameRes/Prefabs/Roles/MOCHIYAMA/Kipfel/Texture/PC";
        private const string AAATexDir = "Assets/GameRes/Textures/KipfelAAA";
        private const string LilTangentPath = "Packages/jp.lilxyzw.liltoon/Texture/lil_tangent.png";
        private const string ProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        public enum StylePreset
        {
            ClearAnimeMMO,      // 清透大作版（原神 / 蓝色协议风格）
            RichContrastAnime   // 浓郁高对比版（鸣潮 / 崩铁风格）
        }

        [MenuItem("Tools/Kipfel 顶级二次元质感/1. 一键应用顶级二次元 MMO 质感（清透大作版）", false, 10)]
        public static void ApplyClearAnimePreset()
        {
            ApplyAll(StylePreset.ClearAnimeMMO);
        }

        [MenuItem("Tools/Kipfel 顶级二次元质感/2. 一键应用浓郁高对比质感（鸣潮·崩铁风）", false, 11)]
        public static void ApplyRichContrastPreset()
        {
            ApplyAll(StylePreset.RichContrastAnime);
        }

        [MenuItem("Tools/Kipfel 顶级二次元质感/3. 为场景内 Kipfel 挂载专属补光与轮廓光", false, 20)]
        public static void SetupCharacterLightRigInScene()
        {
            GameObject kipfel = FindKipfelInScene();
            if (kipfel == null)
            {
                EditorUtility.DisplayDialog("未找到 Kipfel", "当前场景中未找到 Kipfel_Game 角色对象，请先打开包含角色的场景。", "确定");
                return;
            }
            EnsureCharacterLightRig(kipfel.transform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[KipfelAAAOptimizer] 已为场景中的 Kipfel 挂载/更新角色专属柔和补光与轮廓光 (Kipfel_CharacterLightRig)！");
        }

        [MenuItem("Tools/Kipfel 顶级二次元质感/4. 将 Scene 视图拉近至 Kipfel 角色近景鉴赏角度", false, 30)]
        public static void FocusSceneViewOnKipfel()
        {
            GameObject kipfel = FindKipfelInScene();
            if (kipfel == null)
            {
                EditorUtility.DisplayDialog("未找到 Kipfel", "当前场景中未找到 Kipfel_Game 角色对象。", "确定");
                return;
            }

            SceneView sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                Vector3 pivot = kipfel.transform.position + Vector3.up * (1.05f * kipfel.transform.lossyScale.y);
                Vector3 forward = kipfel.transform.forward;
                Quaternion lookRot = Quaternion.LookRotation((-forward * 0.85f + kipfel.transform.right * 0.45f + Vector3.down * 0.14f).normalized, Vector3.up);
                sv.LookAt(pivot, lookRot, 1.35f * kipfel.transform.lossyScale.y, false, false);
                sv.Repaint();
            }
        }

        public static void ApplyAll(StylePreset preset)
        {
            ApplyAAAPresetToAllKipfelMaterials(preset);
            UpgradePostProcessingProfile(preset);

            GameObject kipfel = FindKipfelInScene();
            if (kipfel != null)
            {
                EnsureCharacterLightRig(kipfel.transform);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[KipfelAAAOptimizer] 顶级二次元 MMO 质感 ({preset}) 已全部应用完成！");
        }

        /// <summary>
        /// 供外部场景构建器（如 SunnyArenaShowcaseBuilder）调用：直接对角色及其材质应用 AAA 预设与专属补光。
        /// </summary>
        public static void ApplyAAAPresetToKipfel(GameObject kipfel, StylePreset preset = StylePreset.ClearAnimeMMO)
        {
            ApplyAAAPresetToAllKipfelMaterials(preset);
            UpgradePostProcessingProfile(preset);
            if (kipfel != null)
            {
                EnsureCharacterLightRig(kipfel.transform);
            }
        }

        public static void ApplyAAAPresetToAllKipfelMaterials(StylePreset preset)
        {
            Texture2D texMetalMatCap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/MatCap_AnimeMetal.png");
            Texture2D texHairMatCap  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/MatCap_AnimeHairSheen.png");
            Texture2D texSkinMatCap  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/MatCap_AnimeSkinPorcelain.png");
            Texture2D texClothMatCap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/MatCap_AnimeClothVelvet.png");
            Texture2D texEyeMatCap   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/MatCap_AnimeEyeGleam.png");
            Texture2D texClothNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/DetailNormal_ClothWeave.png");
            Texture2D texHairNoise   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{AAATexDir}/Hair_AnisoShiftNoise.png");
            Texture2D texLilTangent  = AssetDatabase.LoadAssetAtPath<Texture2D>(LilTangentPath);
            Texture2D texEyeEmMask   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{KipfelTexDir}/SubTexture/kipfel_body_eye_mask_emission.png");

            bool rich = preset == StylePreset.RichContrastAnime;
            float shadowBoost = rich ? 0.12f : 0.0f;
            float unlitScale  = rich ? 0.65f : 1.0f;
            float minLightAdj = rich ? -0.05f : 0.0f;

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { KipfelMatDir });
            int upgraded = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null) continue;

                string n = m.name;

                if (n.Contains("fakeshadow"))
                {
                    Color fakeCol = rich ? new Color(0.88f, 0.72f, 0.74f, 1f) : new Color(0.93f, 0.78f, 0.78f, 1f);
                    SetColor(m, "_BaseColor", fakeCol);
                    SetColor(m, "_Color", fakeCol);
                    EditorUtility.SetDirty(m);
                    upgraded++;
                    continue;
                }

                if (!m.shader.name.Contains("lilToon")) continue;

                if (n.Contains("skin"))
                {
                    ConfigureSkin(m, texSkinMatCap, shadowBoost, unlitScale, minLightAdj);
                }
                else if (n.Equals("Hair"))
                {
                    ConfigureHair(m, texHairMatCap, texLilTangent, texHairNoise, shadowBoost, unlitScale, minLightAdj);
                }
                else if (n.Contains("Silver"))
                {
                    ConfigureSilver(m, texMetalMatCap, shadowBoost, unlitScale, minLightAdj);
                }
                else if (n.Contains("eye"))
                {
                    ConfigureEye(m, texEyeMatCap, texEyeEmMask, rich);
                }
                else if (n.Contains("Outfit_alpha"))
                {
                    ConfigureOutfit(m, texClothMatCap, null, true, shadowBoost, unlitScale, minLightAdj);
                }
                else if (n.Contains("Outfit"))
                {
                    ConfigureOutfit(m, texClothMatCap, texClothNormal, false, shadowBoost, unlitScale, minLightAdj);
                }
                else if (n.Contains("Body_alpha"))
                {
                    SetFloat(m, "_AsUnlit", 0.22f * unlitScale);
                    SetFloat(m, "_LightMinLimit", Mathf.Max(0.15f, 0.40f + minLightAdj));
                    SetFloat(m, "_LightMaxLimit", 1.22f);
                }

                EditorUtility.SetDirty(m);
                upgraded++;
            }

            Debug.Log($"[KipfelAAAOptimizer] 已精修 {upgraded} 个 Kipfel 材质资产。");
        }

        private static void ConfigureSkin(Material m, Texture2D skinMatCap, float shadowBoost, float unlitScale, float minLightAdj)
        {
            SetFloat(m, "_AsUnlit", 0.08f * unlitScale);
            SetFloat(m, "_LightMinLimit", Mathf.Max(0.20f, 0.32f + minLightAdj));
            SetFloat(m, "_LightMaxLimit", 1.22f);
            SetFloat(m, "_ShadowEnvStrength", 0.12f);

            SetFloat(m, "_UseShadow", 1f);
            SetFloat(m, "_ShadowStrength", Mathf.Clamp01(0.56f + shadowBoost));
            SetFloat(m, "_ShadowBorder", 0.48f);
            SetFloat(m, "_ShadowBlur", 0.18f);
            SetFloat(m, "_ShadowReceive", 0.20f);
            SetColor(m, "_ShadowColor", new Color(0.95f, 0.78f, 0.76f, 1f));
            SetColor(m, "_ShadowBorderColor", new Color(1.00f, 0.52f, 0.44f, 1f));
            SetFloat(m, "_ShadowBorderRange", 0.15f);
            SetColor(m, "_Shadow2ndColor", new Color(0.84f, 0.64f, 0.68f, 0.62f));
            SetFloat(m, "_Shadow2ndBorder", 0.24f);
            SetFloat(m, "_Shadow2ndBlur", 0.22f);
            SetFloat(m, "_Shadow2ndReceive", 0.12f);
            SetFloat(m, "_ShadowMainStrength", 0.10f);

            SetFloat(m, "_UseRimShade", 1f);
            SetColor(m, "_RimShadeColor", new Color(0.94f, 0.78f, 0.78f, 1f));
            SetFloat(m, "_RimShadeBorder", 0.55f);
            SetFloat(m, "_RimShadeBlur", 0.65f);
            SetFloat(m, "_RimShadeFresnelPower", 2.2f);

            if (skinMatCap != null)
            {
                SetFloat(m, "_UseMatCap", 1f);
                SetTex(m, "_MatCapTex", skinMatCap);
                SetFloat(m, "_MatCapBlend", 0.16f);
                SetFloat(m, "_MatCapBlendMode", 2f);
                SetColor(m, "_MatCapColor", new Color(1.00f, 0.96f, 0.94f, 1f));
                SetFloat(m, "_MatCapEnableLighting", 0.85f);
                SetFloat(m, "_MatCapShadowMask", 0.78f);
                SetFloat(m, "_MatCapMainStrength", 0.15f);
            }

            SetFloat(m, "_UseBacklight", 1f);
            SetColor(m, "_BacklightColor", new Color(1.00f, 0.74f, 0.68f, 1f));
            SetFloat(m, "_BacklightBorder", 0.52f);
            SetFloat(m, "_BacklightBlur", 0.24f);
            SetFloat(m, "_BacklightDirectivity", 3.5f);
            SetFloat(m, "_BacklightViewStrength", 0.85f);

            SetFloat(m, "_UseRim", 1f);
            SetColor(m, "_RimColor", new Color(1.00f, 0.93f, 0.84f, 1f));
            SetColor(m, "_RimIndirColor", new Color(0.86f, 0.82f, 0.96f, 1f));
            SetFloat(m, "_RimBorder", 0.58f);
            SetFloat(m, "_RimBlur", 0.30f);
            SetFloat(m, "_RimFresnelPower", 3.8f);
            SetFloat(m, "_RimDirStrength", 0.65f);
            SetFloat(m, "_RimDirRange", 0.15f);
            SetFloat(m, "_RimIndirRange", 0.35f);
            SetFloat(m, "_RimShadowMask", 0.55f);
            SetFloat(m, "_RimBlendMode", 2f);

            SetFloat(m, "_UseReflection", 0f);
            ConfigureOutline(m, 0.085f, new Color(0.56f, 0.35f, 0.33f, 1f), new Color(0f, 1.25f, 0.62f, 1f));
        }

        private static void ConfigureHair(Material m, Texture2D hairMatCap, Texture2D tangentMap, Texture2D shiftNoise,
            float shadowBoost, float unlitScale, float minLightAdj)
        {
            SetFloat(m, "_AsUnlit", 0.06f * unlitScale);
            SetFloat(m, "_LightMinLimit", Mathf.Max(0.16f, 0.24f + minLightAdj));
            SetFloat(m, "_LightMaxLimit", 1.25f);
            SetFloat(m, "_ShadowEnvStrength", 0.18f);

            SetFloat(m, "_UseShadow", 1f);
            SetFloat(m, "_ShadowStrength", Mathf.Clamp01(0.74f + shadowBoost));
            SetFloat(m, "_ShadowBorder", 0.46f);
            SetFloat(m, "_ShadowBlur", 0.14f);
            SetFloat(m, "_ShadowReceive", 0.32f);
            SetColor(m, "_ShadowColor", new Color(0.84f, 0.75f, 0.78f, 1f));
            SetColor(m, "_ShadowBorderColor", new Color(1.00f, 0.76f, 0.58f, 1f));
            SetFloat(m, "_ShadowBorderRange", 0.12f);
            SetColor(m, "_Shadow2ndColor", new Color(0.65f, 0.54f, 0.64f, 0.82f));
            SetFloat(m, "_Shadow2ndBorder", 0.22f);
            SetFloat(m, "_Shadow2ndBlur", 0.18f);
            SetFloat(m, "_Shadow2ndReceive", 0.22f);
            SetFloat(m, "_ShadowMainStrength", 0.12f);

            SetFloat(m, "_UseReflection", 1f);
            SetFloat(m, "_ApplySpecular", 1f);
            SetFloat(m, "_ApplyReflection", 0f);
            SetFloat(m, "_SpecularToon", 1f);
            SetFloat(m, "_SpecularBorder", 0.46f);
            SetFloat(m, "_SpecularBlur", 0.14f);
            SetFloat(m, "_Smoothness", 0.74f);
            SetFloat(m, "_Metallic", 0f);
            SetColor(m, "_ReflectionColor", new Color(1.00f, 0.96f, 0.86f, 1f));
            SetFloat(m, "_ReflectionBlendMode", 2f);

            SetFloat(m, "_UseAnisotropy", 1f);
            SetFloat(m, "_Anisotropy2Reflection", 1f);
            if (tangentMap != null) SetTex(m, "_AnisotropyTangentMap", tangentMap);
            if (shiftNoise != null)
            {
                SetTex(m, "_AnisotropyShiftNoiseMask", shiftNoise);
                m.SetTextureScale("_AnisotropyShiftNoiseMask", new Vector2(6f, 2f));
            }
            SetFloat(m, "_AnisotropyScale", 0.90f);
            SetFloat(m, "_AnisotropyTangentWidth", 0.85f);
            SetFloat(m, "_AnisotropyBitangentWidth", 0.20f);
            SetFloat(m, "_AnisotropyShift", 0.10f);
            SetFloat(m, "_AnisotropyShiftNoiseScale", 0.22f);
            SetFloat(m, "_AnisotropySpecularStrength", 1.35f);
            SetFloat(m, "_Anisotropy2ndTangentWidth", 1.10f);
            SetFloat(m, "_Anisotropy2ndBitangentWidth", 0.34f);
            SetFloat(m, "_Anisotropy2ndShift", -0.18f);
            SetFloat(m, "_Anisotropy2ndShiftNoiseScale", 0.18f);
            SetFloat(m, "_Anisotropy2ndSpecularStrength", 0.55f);

            if (hairMatCap != null)
            {
                SetFloat(m, "_UseMatCap", 1f);
                SetTex(m, "_MatCapTex", hairMatCap);
                SetFloat(m, "_MatCapBlend", 0.32f);
                SetFloat(m, "_MatCapBlendMode", 2f);
                SetColor(m, "_MatCapColor", new Color(1.00f, 0.96f, 0.88f, 1f));
                SetFloat(m, "_MatCapEnableLighting", 0.82f);
                SetFloat(m, "_MatCapShadowMask", 0.65f);
                SetFloat(m, "_MatCapMainStrength", 0.20f);
            }

            SetFloat(m, "_UseRim", 1f);
            SetColor(m, "_RimColor", new Color(1.00f, 0.95f, 0.82f, 1f));
            SetColor(m, "_RimIndirColor", new Color(0.84f, 0.78f, 1.00f, 1f));
            SetFloat(m, "_RimBorder", 0.54f);
            SetFloat(m, "_RimBlur", 0.26f);
            SetFloat(m, "_RimFresnelPower", 3.4f);
            SetFloat(m, "_RimDirStrength", 0.60f);
            SetFloat(m, "_RimDirRange", 0.12f);
            SetFloat(m, "_RimIndirRange", 0.45f);
            SetFloat(m, "_RimShadowMask", 0.42f);
            SetFloat(m, "_RimBlendMode", 2f);

            SetFloat(m, "_UseRimShade", 1f);
            SetColor(m, "_RimShadeColor", new Color(0.76f, 0.66f, 0.72f, 1f));
            SetFloat(m, "_RimShadeBorder", 0.52f);
            SetFloat(m, "_RimShadeBlur", 0.60f);
            SetFloat(m, "_RimShadeFresnelPower", 2.0f);

            SetFloat(m, "_UseBacklight", 1f);
            SetColor(m, "_BacklightColor", new Color(1.00f, 0.92f, 0.78f, 1f));
            SetFloat(m, "_BacklightBorder", 0.46f);
            SetFloat(m, "_BacklightBlur", 0.22f);
            SetFloat(m, "_BacklightDirectivity", 4.0f);
            SetFloat(m, "_BacklightViewStrength", 0.90f);

            ConfigureOutline(m, 0.105f, new Color(0.46f, 0.36f, 0.40f, 1f), new Color(0f, 1.25f, 0.48f, 1f));
        }

        private static void ConfigureOutfit(Material m, Texture2D clothMatCap, Texture2D clothNormal, bool isAlpha,
            float shadowBoost, float unlitScale, float minLightAdj)
        {
            SetFloat(m, "_AsUnlit", (isAlpha ? 0.08f : 0.05f) * unlitScale);
            SetFloat(m, "_LightMinLimit", Mathf.Max(0.14f, (isAlpha ? 0.25f : 0.20f) + minLightAdj));
            SetFloat(m, "_LightMaxLimit", 1.25f);
            SetFloat(m, "_ShadowEnvStrength", 0.18f);

            SetFloat(m, "_UseShadow", 1f);
            SetFloat(m, "_ShadowStrength", Mathf.Clamp01((isAlpha ? 0.62f : 0.78f) + shadowBoost));
            SetFloat(m, "_ShadowBorder", 0.46f);
            SetFloat(m, "_ShadowBlur", 0.12f);
            SetFloat(m, "_ShadowReceive", isAlpha ? 0.30f : 0.55f);
            SetColor(m, "_ShadowColor", new Color(0.74f, 0.76f, 0.85f, 1f));
            SetColor(m, "_ShadowBorderColor", new Color(0.96f, 0.76f, 0.68f, 1f));
            SetFloat(m, "_ShadowBorderRange", 0.07f);
            SetColor(m, "_Shadow2ndColor", new Color(0.52f, 0.52f, 0.64f, 0.85f));
            SetFloat(m, "_Shadow2ndBorder", 0.20f);
            SetFloat(m, "_Shadow2ndBlur", 0.14f);
            SetFloat(m, "_Shadow2ndReceive", 0.35f);
            SetFloat(m, "_ShadowMainStrength", 0.10f);

            if (!isAlpha && clothNormal != null)
            {
                SetFloat(m, "_UseBump2ndMap", 1f);
                SetTex(m, "_Bump2ndMap", clothNormal);
                m.SetTextureScale("_Bump2ndMap", new Vector2(26f, 26f));
                SetFloat(m, "_Bump2ndScale", 0.18f);
            }
            else
            {
                SetFloat(m, "_UseBump2ndMap", 0f);
            }

            SetFloat(m, "_UseReflection", 1f);
            SetFloat(m, "_ApplySpecular", 1f);
            SetFloat(m, "_ApplyReflection", 0f);
            SetFloat(m, "_SpecularToon", 0f);
            SetFloat(m, "_Smoothness", 0.26f);
            SetFloat(m, "_Metallic", 0f);
            SetColor(m, "_ReflectionColor", new Color(0.85f, 0.85f, 0.90f, 1f));
            SetFloat(m, "_ReflectionBlendMode", 2f);

            if (clothMatCap != null)
            {
                SetFloat(m, "_UseMatCap", 1f);
                SetTex(m, "_MatCapTex", clothMatCap);
                SetFloat(m, "_MatCapBlend", isAlpha ? 0.22f : 0.24f);
                SetFloat(m, "_MatCapBlendMode", 2f);
                SetFloat(m, "_MatCapMainStrength", 0.62f);
                SetColor(m, "_MatCapColor", new Color(1.00f, 0.98f, 0.95f, 1f));
                SetFloat(m, "_MatCapEnableLighting", 0.85f);
                SetFloat(m, "_MatCapShadowMask", 0.55f);
            }

            SetFloat(m, "_UseRim", 1f);
            SetColor(m, "_RimColor", new Color(1.00f, 0.96f, 0.86f, 1f));
            SetColor(m, "_RimIndirColor", new Color(0.76f, 0.84f, 1.00f, 1f));
            SetFloat(m, "_RimBorder", 0.56f);
            SetFloat(m, "_RimBlur", 0.26f);
            SetFloat(m, "_RimFresnelPower", 3.4f);
            SetFloat(m, "_RimDirStrength", 0.65f);
            SetFloat(m, "_RimDirRange", 0.12f);
            SetFloat(m, "_RimIndirRange", 0.45f);
            SetFloat(m, "_RimShadowMask", 0.45f);
            SetFloat(m, "_RimBlendMode", 2f);

            SetFloat(m, "_UseRimShade", 1f);
            SetColor(m, "_RimShadeColor", new Color(0.68f, 0.70f, 0.80f, 1f));
            SetFloat(m, "_RimShadeBorder", 0.50f);
            SetFloat(m, "_RimShadeBlur", 0.55f);
            SetFloat(m, "_RimShadeFresnelPower", 2.2f);

            SetFloat(m, "_UseBacklight", 1f);
            SetFloat(m, "_BacklightBorder", 0.50f);
            SetFloat(m, "_BacklightBlur", 0.22f);
            SetFloat(m, "_BacklightDirectivity", 3.5f);

            ConfigureOutline(m, isAlpha ? 0.09f : 0.115f, new Color(0.32f, 0.29f, 0.35f, 1f), new Color(0f, 1.20f, 0.42f, 1f));
        }

        private static void ConfigureSilver(Material m, Texture2D metalMatCap, float shadowBoost, float unlitScale, float minLightAdj)
        {
            SetFloat(m, "_AsUnlit", 0.04f * unlitScale);
            SetFloat(m, "_LightMinLimit", Mathf.Max(0.12f, 0.18f + minLightAdj));
            SetFloat(m, "_LightMaxLimit", 1.45f);
            SetFloat(m, "_ShadowEnvStrength", 0.22f);

            SetFloat(m, "_UseShadow", 1f);
            SetFloat(m, "_ShadowStrength", Mathf.Clamp01(0.82f + shadowBoost));
            SetFloat(m, "_ShadowBorder", 0.48f);
            SetFloat(m, "_ShadowBlur", 0.06f);
            SetFloat(m, "_ShadowReceive", 0.45f);
            SetColor(m, "_ShadowColor", new Color(0.58f, 0.64f, 0.78f, 1f));
            SetColor(m, "_Shadow2ndColor", new Color(0.34f, 0.38f, 0.52f, 0.90f));
            SetFloat(m, "_Shadow2ndBorder", 0.22f);
            SetFloat(m, "_Shadow2ndBlur", 0.08f);

            SetFloat(m, "_UseReflection", 1f);
            SetFloat(m, "_Metallic", 0.88f);
            SetFloat(m, "_Smoothness", 0.88f);
            SetFloat(m, "_ApplySpecular", 1f);
            SetFloat(m, "_ApplyReflection", 1f);
            SetFloat(m, "_SpecularToon", 1f);
            SetFloat(m, "_SpecularBorder", 0.42f);
            SetFloat(m, "_SpecularBlur", 0.08f);
            SetColor(m, "_ReflectionColor", new Color(1.25f, 1.28f, 1.38f, 1f));
            SetFloat(m, "_ReflectionBlendMode", 1f);

            if (metalMatCap != null)
            {
                SetFloat(m, "_UseMatCap", 1f);
                SetTex(m, "_MatCapTex", metalMatCap);
                SetTex(m, "_MatCapBlendMask", null);
                SetFloat(m, "_MatCapBlend", 0.78f);
                SetFloat(m, "_MatCapBlendMode", 2f);
                SetFloat(m, "_MatCapMainStrength", 0.15f);
                SetColor(m, "_MatCapColor", new Color(1.18f, 1.22f, 1.30f, 1f));
                SetFloat(m, "_MatCapEnableLighting", 0.65f);
                SetFloat(m, "_MatCapShadowMask", 0.25f);
            }

            SetFloat(m, "_UseGlitter", 1f);
            SetColor(m, "_GlitterColor", new Color(1.35f, 1.38f, 1.45f, 1f));
            SetFloat(m, "_GlitterEnableLighting", 0.85f);

            SetFloat(m, "_UseRim", 1f);
            SetColor(m, "_RimColor", new Color(1.20f, 1.25f, 1.35f, 1f));
            SetFloat(m, "_RimBorder", 0.52f);
            SetFloat(m, "_RimBlur", 0.16f);
            SetFloat(m, "_RimFresnelPower", 2.8f);
            SetFloat(m, "_RimBlendMode", 1f);

            ConfigureOutline(m, 0.105f, new Color(0.22f, 0.24f, 0.34f, 1f), new Color(0f, 1.15f, 0.35f, 1f));
        }

        private static void ConfigureEye(Material m, Texture2D eyeMatCap, Texture2D eyeEmissionMask, bool rich)
        {
            SetFloat(m, "_AsUnlit", rich ? 0.22f : 0.28f);
            SetFloat(m, "_LightMinLimit", 0.45f);
            SetFloat(m, "_LightMaxLimit", 1.28f);

            SetFloat(m, "_UseShadow", 1f);
            SetFloat(m, "_ShadowStrength", 0.24f);
            SetFloat(m, "_ShadowBorder", 0.35f);
            SetFloat(m, "_ShadowBlur", 0.25f);
            SetFloat(m, "_ShadowReceive", 0f);
            SetColor(m, "_ShadowColor", new Color(0.80f, 0.84f, 0.94f, 1f));

            if (eyeMatCap != null)
            {
                SetFloat(m, "_UseMatCap", 1f);
                SetTex(m, "_MatCapTex", eyeMatCap);
                if (eyeEmissionMask != null) SetTex(m, "_MatCapBlendMask", eyeEmissionMask);
                SetFloat(m, "_MatCapBlend", 0.72f);
                SetFloat(m, "_MatCapBlendMode", 1f);
                SetColor(m, "_MatCapColor", new Color(1.25f, 1.25f, 1.30f, 1f));
                SetFloat(m, "_MatCapEnableLighting", 0.35f);
                SetFloat(m, "_MatCapShadowMask", 0.10f);
                SetFloat(m, "_MatCapMainStrength", 0f);
            }

            SetFloat(m, "_UseEmission", 1f);
            SetFloat(m, "_EmissionBlend", 0.85f);
            SetColor(m, "_EmissionColor", new Color(1.42f, 1.48f, 1.36f, 1f));
        }

        private static void ConfigureOutline(Material m, float width, Color color, Color hsvg)
        {
            SetFloat(m, "_OutlineWidth", width);
            SetFloat(m, "_OutlineFixWidth", 0.55f);
            SetFloat(m, "_OutlineEnableLighting", 0.85f);
            SetColor(m, "_OutlineColor", color);
            SetColor(m, "_OutlineTexHSVG", hsvg);
            if (m.HasProperty("_MainTex") && m.HasProperty("_OutlineTex"))
            {
                Texture mainTex = m.GetTexture("_MainTex");
                if (mainTex != null) m.SetTexture("_OutlineTex", mainTex);
            }
        }

        public static void UpgradePostProcessingProfile(StylePreset preset)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null) return;

            bool rich = preset == StylePreset.RichContrastAnime;

            if (!profile.TryGet(out Tonemapping tone))
                tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(rich ? 0.44f : 0.38f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);

            if (!profile.TryGet(out ColorAdjustments colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.postExposure.Override(rich ? 0.04f : 0.08f);
            colorAdj.contrast.Override(rich ? 14f : 9f);
            colorAdj.saturation.Override(rich ? 12f : 9f);

            EditorUtility.SetDirty(profile);
        }

        public static void EnsureCharacterLightRig(Transform kipfelRoot)
        {
            if (kipfelRoot == null) return;

            Transform existing = kipfelRoot.Find("Kipfel_CharacterLightRig");
            GameObject rigObj = existing != null ? existing.gameObject : new GameObject("Kipfel_CharacterLightRig");
            rigObj.transform.SetParent(kipfelRoot, false);
            rigObj.transform.localPosition = Vector3.zero;
            rigObj.transform.localRotation = Quaternion.identity;

            // 1. 柔和面部补光（跟随角色，消除鼻下/发帘死黑，无阴影防穿帮）
            CreateOrUpdatePointLight(
                rigObj.transform,
                "FaceFill_WarmSoft",
                new Vector3(0.28f, 1.15f, 0.85f),
                new Color(1.00f, 0.94f, 0.88f),
                0.38f,
                2.4f
            );

            // 2. 冷天光背轮廓补光（让头发与服饰边缘在任意视角都有高级层次分离感）
            CreateOrUpdatePointLight(
                rigObj.transform,
                "RimAccent_CoolSky",
                new Vector3(-0.55f, 1.38f, -0.78f),
                new Color(0.76f, 0.86f, 1.00f),
                0.55f,
                2.6f
            );

            // 3. 暖地反光（极微弱底部漫反射，消除裙底和下巴死黑）
            CreateOrUpdatePointLight(
                rigObj.transform,
                "GroundBounce_Warm",
                new Vector3(0.0f, 0.25f, 0.55f),
                new Color(1.00f, 0.88f, 0.78f),
                0.18f,
                1.8f
            );
        }

        private static void CreateOrUpdatePointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            Transform t = parent.Find(name);
            GameObject go = t != null ? t.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            Light l = go.GetComponent<Light>();
            if (l == null) l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.Auto;
        }

        private static GameObject FindKipfelInScene()
        {
            GameObject go = GameObject.Find("Kipfel_Game");
            if (go != null) return go;
            foreach (var r in Object.FindObjectsOfType<SkinnedMeshRenderer>(true))
            {
                if (r.name.Contains("Kipfel") || (r.transform.root != null && r.transform.root.name.Contains("Kipfel")))
                    return r.transform.root.gameObject;
            }
            return null;
        }

        private static void SetFloat(Material m, string prop, float val)
        {
            if (m.HasProperty(prop)) m.SetFloat(prop, val);
        }

        private static void SetColor(Material m, string prop, Color val)
        {
            if (m.HasProperty(prop)) m.SetColor(prop, val);
        }

        private static void SetTex(Material m, string prop, Texture val)
        {
            if (m.HasProperty(prop)) m.SetTexture(prop, val);
        }
    }
}
