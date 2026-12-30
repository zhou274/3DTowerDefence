using System.Collections;
using UnityEngine;

namespace MagicTerritory.Core
{
    /// <summary>
    /// 昼夜光影平滑切换控制器（白天筹备 <-> 夜晚魔导战）
    /// 运行时按 N 键可即时预览昼夜过渡效果。
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        [Header("核心光源引用")]
        public Light mainDirectionalLight;
        public Light[] nightPointLights;

        [Header("白天筹备期（清新治愈）")]
        public Color dayLightColor = new Color(1.0f, 0.96f, 0.87f);
        public float dayLightIntensity = 1.25f;
        public Vector3 dayLightEuler = new Vector3(50f, -35f, 0f);
        public Color dayAmbientColor = new Color(0.72f, 0.84f, 0.97f);
        public Color dayFogColor = new Color(0.80f, 0.91f, 0.97f);

        [Header("夜晚魔导战（通透深蓝紫 + 魔法光效）")]
        public Color nightLightColor = new Color(0.56f, 0.68f, 0.98f);
        public float nightLightIntensity = 0.72f;
        public Vector3 nightLightEuler = new Vector3(38f, 25f, 0f);
        public Color nightAmbientColor = new Color(0.32f, 0.38f, 0.62f);
        public Color nightFogColor = new Color(0.18f, 0.22f, 0.42f);

        [Header("过渡设置")]
        public float transitionDuration = 1.6f;
        public float nightPointLightMaxIntensity = 4.0f;
        public bool allowDebugToggleKey = true;

        public bool IsNight { get; private set; }
        private Coroutine _transitionRoutine;

        private void Start()
        {
            ApplyBlend(0f);
        }

        private void Update()
        {
            if (allowDebugToggleKey && Input.GetKeyDown(KeyCode.N))
            {
                SetNightMode(!IsNight);
            }
        }

        [ContextMenu("预览：切换到夜晚魔导战")]
        public void SwitchToNight() => SetNightMode(true);

        [ContextMenu("预览：切换到白天筹备期")]
        public void SwitchToDay() => SetNightMode(false);

        public void SetNightMode(bool toNight)
        {
            IsNight = toNight;
            if (!Application.isPlaying)
            {
                ApplyBlend(toNight ? 1f : 0f);
                return;
            }

            if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
            _transitionRoutine = StartCoroutine(TransitionCoroutine(toNight));
        }

        private IEnumerator TransitionCoroutine(bool toNight)
        {
            float elapsed = 0f;
            float startT = toNight ? 0f : 1f;
            float endT = toNight ? 1f : 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(startT, endT, elapsed / transitionDuration);
                ApplyBlend(t);
                yield return null;
            }

            ApplyBlend(endT);
            _transitionRoutine = null;
        }

        public void ApplyBlend(float t)
        {
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = Color.Lerp(dayLightColor, nightLightColor, t);
                mainDirectionalLight.intensity = Mathf.Lerp(dayLightIntensity, nightLightIntensity, t);
                mainDirectionalLight.transform.rotation = Quaternion.Slerp(
                    Quaternion.Euler(dayLightEuler),
                    Quaternion.Euler(nightLightEuler),
                    t
                );
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(dayAmbientColor, nightAmbientColor, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = Mathf.Lerp(78f, 45f, t);
            RenderSettings.fogEndDistance = Mathf.Lerp(170f, 105f, t);
            RenderSettings.fogColor = Color.Lerp(dayFogColor, nightFogColor, t);

            if (nightPointLights != null)
            {
                float pointIntensity = Mathf.Lerp(0f, nightPointLightMaxIntensity, t);
                foreach (var pt in nightPointLights)
                {
                    if (pt == null) continue;
                    pt.intensity = pointIntensity;
                    pt.enabled = pointIntensity > 0.02f;
                }
            }
        }
    }
}
