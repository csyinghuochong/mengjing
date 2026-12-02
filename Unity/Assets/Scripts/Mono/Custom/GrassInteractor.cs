using System.Collections.Generic;
using UnityEngine;

namespace ET
{
    /// <summary>
    /// 挂在玩家 / NPC / 车辆等会压草的物体上。
    /// 所有激活的 GrassInteractor 每帧把位置和半径写入全局 Shader 变量
    /// _GrassInteractors / _GrassInteractorCount，供 Grass_01.shader 使用。
    /// 最多 8 个；超出时取离主相机最近的 8 个。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class GrassInteractor : MonoBehaviour
    {
        public const int MaxInteractors = 8; // 与 GrassInteraction.hlsl 中 GRASS_MAX_INTERACTORS 保持一致

        [Tooltip("影响半径（米）")]
        [Min(0.01f)]
        public float radius = 2f;

        [Tooltip("相对物体轴心的偏移。轴心不在脚底时用它把交互点移到脚底")]
        public Vector3 offset = Vector3.zero;

        static readonly List<GrassInteractor> s_Active = new List<GrassInteractor>();
        static readonly Vector4[] s_Data = new Vector4[MaxInteractors];
        static readonly int s_InteractorsId = Shader.PropertyToID("_GrassInteractors");
        static readonly int s_CountId = Shader.PropertyToID("_GrassInteractorCount");
        static int s_LastUploadFrame = -1;

        public Vector3 WorldPosition => transform.position + offset;

        void OnEnable()
        {
            if (!s_Active.Contains(this)) s_Active.Add(this);
        }

        void OnDisable()
        {
            s_Active.Remove(this);
            Upload();
        }

        void LateUpdate()
        {
            // 运行时每帧只上传一次（第一个执行 LateUpdate 的 interactor 负责）
            if (Application.isPlaying && s_LastUploadFrame == Time.frameCount) return;
            s_LastUploadFrame = Time.frameCount;
            Upload();
        }

        static void Upload()
        {
            // 超过上限时按离相机距离排序，保留最近的
            if (s_Active.Count > MaxInteractors)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 camPos = cam.transform.position;
                    s_Active.Sort((a, b) => (a.WorldPosition - camPos).sqrMagnitude.CompareTo((b.WorldPosition - camPos).sqrMagnitude));
                }
            }

            int count = Mathf.Min(s_Active.Count, MaxInteractors);
            for (int i = 0; i < MaxInteractors; i++)
            {
                if (i < count)
                {
                    Vector3 p = s_Active[i].WorldPosition;
                    s_Data[i] = new Vector4(p.x, p.y, p.z, s_Active[i].radius);
                }
                else
                {
                    s_Data[i] = Vector4.zero;
                }
            }

            // 始终上传完整长度的数组：Unity 会按第一次设置的长度固定全局数组大小
            Shader.SetGlobalVectorArray(s_InteractorsId, s_Data);
            Shader.SetGlobalFloat(s_CountId, count);
        }
    }
}