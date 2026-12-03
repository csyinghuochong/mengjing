using System.Collections.Generic;
using UnityEngine;

namespace ET
{
    [DisallowMultipleComponent]
    public sealed class CloudSeaDrift : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private const float PhaseSpacing = 0.618034f;

        [Header("第一项对应世界 X 轴，第二项对应世界 Z 轴。两项的比例决定方向，例如 (1, 0) 沿世界 +X。")]
        [SerializeField] private Vector2 windDirection = new Vector2(1f, 0.4f);

        [Header("云片从上风侧漂到下风侧的总距离，以 Unity 单位计。原位置居中，两侧各占一半。")]
        [SerializeField, Min(0f)] private float driftDistance = 24f;

        [Header("一片云完成一次漂移所需的时间。距离相同时，时长越长，漂移越慢。")]
        [SerializeField, Min(1f)] private float cycleSeconds = 10f;

        [Header("淡入、淡出各占整个周期的比例。例如 0.17 表示开头 17% 淡入、结尾 17% 淡出。")]
        [SerializeField, Range(0.05f, 0.45f)] private float fadeFraction = 0.17f;

        [Header("为这一组云统一错开开场位置和淡入淡出时机。0.5 表示错开半个周期，两组可设不同值。")]
        [SerializeField, Range(0f, 1f)] private float phaseOffset = 0f;

        private sealed class Cloud
        {
            public MeshRenderer Renderer;
            public Vector3 Anchor;
            public Color Tint;
            public MaterialPropertyBlock OriginalProperties;
            public float Phase;
            public float Opacity = 1f;
        }

        private readonly List<Cloud> clouds = new List<Cloud>();
        private MaterialPropertyBlock fadeProperties;
        private double startTime;

        private void OnEnable()
        {
            fadeProperties ??= new MaterialPropertyBlock();
            foreach (Transform child in transform)
            {
                if (!child.TryGetComponent(out MeshRenderer renderer))
                    continue;

                Material material = renderer.sharedMaterial;
                if (!material || !material.HasProperty(BaseColor))
                    continue;

                MaterialPropertyBlock original = null;
                if (renderer.HasPropertyBlock())
                {
                    original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original);
                }

                clouds.Add(new Cloud
                {
                    Renderer = renderer,
                    Anchor = child.localPosition,
                    Tint = original != null && original.HasColor(BaseColor)
                        ? original.GetColor(BaseColor)
                        : material.GetColor(BaseColor),
                    OriginalProperties = original,
                    Phase = Mathf.Repeat(phaseOffset + clouds.Count * PhaseSpacing, 1f)
                });
            }

            startTime = Time.timeAsDouble;
            ApplyDrift(0f);
        }

        private void Update()
        {
            float period = Mathf.Max(1f, cycleSeconds);
            float cycleProgress = (float)((Time.timeAsDouble - startTime) % period / period);
            ApplyDrift(cycleProgress);
        }

        private void ApplyDrift(float cycleProgress)
        {
            Vector2 wind = windDirection.normalized;
            Vector3 span = transform.InverseTransformVector(new Vector3(wind.x, 0f, wind.y) * driftDistance);
            foreach (Cloud cloud in clouds)
            {
                if (!cloud.Renderer)
                    continue;

                float phase = Mathf.Repeat(cycleProgress + cloud.Phase, 1f);
                cloud.Renderer.transform.localPosition = cloud.Anchor + span * (phase - 0.5f);

                // Both ends of the path are transparent, so recycling never shows a jump.
                float edge = Mathf.Min(phase, 1f - phase);
                float opacity = Mathf.SmoothStep(0f, 1f, edge / fadeFraction);
                if (opacity == cloud.Opacity)
                    continue;

                if (opacity == 1f)
                {
                    cloud.Renderer.SetPropertyBlock(cloud.OriginalProperties);
                }
                else
                {
                    cloud.Renderer.GetPropertyBlock(fadeProperties);
                    Color tint = cloud.Tint;
                    tint.a *= opacity;
                    fadeProperties.SetColor(BaseColor, tint);
                    cloud.Renderer.SetPropertyBlock(fadeProperties);
                }

                cloud.Opacity = opacity;
            }
        }

        private void OnDisable()
        {
            foreach (Cloud cloud in clouds)
            {
                if (!cloud.Renderer)
                    continue;

                cloud.Renderer.transform.localPosition = cloud.Anchor;
                cloud.Renderer.SetPropertyBlock(cloud.OriginalProperties);
            }

            clouds.Clear();
        }
    }
}
