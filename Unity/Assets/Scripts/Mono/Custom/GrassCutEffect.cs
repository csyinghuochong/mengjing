using System.Collections.Generic;
using UnityEngine;

namespace ET
{
    /// <summary>
    /// 割草飞溅特效：攻击范围内的草喷出草叶粒子，地上的草不会被删除。
    /// 手动挂在场景的 GrassSet 节点上（哪些场景需要由策划/美术决定）。
    /// 1. Awake 时遍历本节点下所有草（LODGroup）的位置，建立 XZ 网格索引；
    /// 2. Cut 时按技能伤害形状查询范围内的草，随机抽若干个点，用子节点上的 ParticleSystem.Emit 喷射；
    /// 3. 可选：在命中区域临时放一个 GrassInteractor，让草被"砍"得晃一下。
    /// GrassSet 被隐藏（低画质 / AdditiveHide）时组件随之禁用，不会喷射。
    /// </summary>
    [DisallowMultipleComponent]
    public class GrassCutEffect : MonoBehaviour
    {
        /// <summary>
        /// 编辑器里添加组件时自动挂到子节点的草叶粒子预制体
        /// </summary>
        public const string ParticlePrefabPath = "Assets/Res/Effect/GrassCut/GrassCutFx.prefab";

        /// <summary>
        /// 当前生效的割草组件（所在 GrassSet 处于显示状态时才有值）
        /// </summary>
        public static GrassCutEffect Instance { get; private set; }

        [Tooltip("草叶粒子（World 空间，Loop 开、Emission 关，由脚本 Emit）。为空时自动取子节点上的 ParticleSystem")]
        public ParticleSystem particles;

        [Tooltip("一次攻击最多在多少棵草上喷射")]
        [Min(1)]
        public int maxPointsPerCut = 14;

        [Tooltip("每棵草喷出的草叶数量（随机范围）")]
        public Vector2Int emitPerPoint = new Vector2Int(6, 10);

        [Tooltip("草叶从草根往上多高处喷出")]
        public float emitHeight = 0.25f;

        [Tooltip("喷射时在草的位置附近的随机偏移半径")]
        public float emitJitter = 0.35f;

        [Tooltip("草叶向上的初速度范围")]
        public Vector2 upSpeed = new Vector2(3f, 5.5f);

        [Tooltip("草叶水平向外的初速度范围")]
        public Vector2 outSpeed = new Vector2(1f, 2.6f);

        [Tooltip("草叶大小范围")]
        public Vector2 size = new Vector2(0.3f, 0.55f);

        [Tooltip("草叶生命期范围")]
        public Vector2 lifetime = new Vector2(0.7f, 1.1f);

        [Tooltip("草叶颜色（两色之间随机）")]
        public Color colorA = new Color(0.55f, 0.82f, 0.24f, 1f);

        public Color colorB = new Color(0.86f, 0.96f, 0.45f, 1f);

        [Tooltip("超过此距离（相对主相机）的命中点不喷射")]
        public float maxCameraDistance = 40f;

        [Tooltip("空间网格大小（米）")]
        [Min(0.5f)]
        public float cellSize = 2f;

        [Header("遮挡剔除")]
        [Tooltip("草根上方多高以上有碰撞体（石头、帐篷、地形等）就认为这棵草被盖住、看不见，不参与割草")]
        public float coverHeight = 0.5f;

        [Tooltip("从草根上方多高处向下检测遮挡（要高于场景里最高的石头/帐篷）")]
        public float coverProbeHeight = 15f;

        [Tooltip("参与遮挡检测的层")]
        public LayerMask coverMask = ~0;

        [Header("草晃动")]
        [Tooltip("命中时让草晃一下（占用 GrassInteractor 名额，最多 8 个）")]
        public bool shakeGrass = true;

        [Tooltip("晃动持续时间")]
        public float shakeDuration = 0.35f;

        [Tooltip("晃动半径上限")]
        public float shakeMaxRadius = 2.5f;

        [Tooltip("同时存在的晃动点数量")]
        [Range(1, 3)]
        public int shakeSlots = 2;

        private readonly Dictionary<long, List<Vector3>> cells = new Dictionary<long, List<Vector3>>();
        private readonly List<Vector3> candidates = new List<Vector3>(256);
        private bool indexBuilt;

        private ShakeSlot[] shakes;
        private int nextShake;

        private class ShakeSlot
        {
            public GrassInteractor Interactor;
            public float StartTime;
            public float MaxRadius;
        }

        private void Awake()
        {
            if (particles == null)
            {
                particles = GetComponentInChildren<ParticleSystem>(true);
            }

            shakes = new ShakeSlot[shakeSlots];
            for (int i = 0; i < shakeSlots; i++)
            {
                GameObject go = new GameObject("GrassCutShake_" + i);
                go.transform.SetParent(transform, false);
                go.SetActive(false);
                GrassInteractor interactor = go.AddComponent<GrassInteractor>();
                shakes[i] = new ShakeSlot { Interactor = interactor };
            }
        }

        private void Start()
        {
            // 放在 Start：同一批激活的石头、帐篷等碰撞体都已注册，遮挡检测才准确
            EnsureIndex();
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (shakes != null)
            {
                for (int i = 0; i < shakes.Length; i++)
                {
                    shakes[i].Interactor.gameObject.SetActive(false);
                }
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// 在 Inspector 里添加组件时，自动在子节点放一个草叶粒子预制体
        /// </summary>
        private void Reset()
        {
            ParticleSystem existing = GetComponentInChildren<ParticleSystem>(true);
            if (existing != null)
            {
                particles = existing;
                return;
            }

            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ParticlePrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"GrassCutEffect: 找不到草叶粒子预制体 {ParticlePrefabPath}，请手动指定 particles");
                return;
            }

            GameObject go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add GrassCutFx");
            particles = go.GetComponent<ParticleSystem>();
        }
#endif

        private void Update()
        {
            if (shakes == null)
            {
                return;
            }

            float now = Time.time;
            for (int i = 0; i < shakes.Length; i++)
            {
                ShakeSlot slot = shakes[i];
                if (!slot.Interactor.gameObject.activeSelf)
                {
                    continue;
                }

                float t = (now - slot.StartTime) / Mathf.Max(0.01f, shakeDuration);
                if (t >= 1f)
                {
                    slot.Interactor.gameObject.SetActive(false);
                    continue;
                }

                // 半径快速张开再收回：草先被推开再弹回
                float k = Mathf.Sin(t * Mathf.PI);
                slot.Interactor.radius = Mathf.Max(0.01f, slot.MaxRadius * k);
            }
        }

        /// <summary>
        /// 草处于显示状态且索引里有草
        /// </summary>
        public bool IsAvailable
        {
            get
            {
                EnsureIndex();
                return isActiveAndEnabled && cells.Count > 0;
            }
        }

        private void EnsureIndex()
        {
            if (indexBuilt)
            {
                return;
            }

            indexBuilt = true;
            cells.Clear();
            IndexedCount = 0;
            SkippedInactiveCount = 0;
            SkippedCoveredCount = 0;

            // 每棵草是一个带 LODGroup 的预制体；没有 LODGroup 时退化为 MeshRenderer
            LODGroup[] groups = GetComponentsInChildren<LODGroup>(true);
            if (groups.Length > 0)
            {
                for (int i = 0; i < groups.Length; i++)
                {
                    TryAddGrass(groups[i].transform);
                }
            }
            else
            {
                MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    TryAddGrass(renderers[i].transform);
                }
            }
        }

        /// <summary>索引里的草数量</summary>
        public int IndexedCount { get; private set; }

        /// <summary>因自身或父节点被隐藏而跳过的草</summary>
        public int SkippedInactiveCount { get; private set; }

        /// <summary>因被石头、帐篷、地形等盖住而跳过的草</summary>
        public int SkippedCoveredCount { get; private set; }

        private void TryAddGrass(Transform grass)
        {
            // 草本身或它到本节点之间的父节点被隐藏：看不见
            for (Transform t = grass; t != null && t != transform; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                {
                    SkippedInactiveCount++;
                    return;
                }
            }

            Vector3 p = grass.position;
            if (IsCovered(p))
            {
                SkippedCoveredCount++;
                return;
            }

            IndexedCount++;
            AddPoint(p);
        }

        /// <summary>
        /// 草根上方 coverHeight 以上有碰撞体（石头、帐篷、地形等）则认为被盖住。
        /// 从高处向下射线：射线起点在碰撞体内部时检测不到，所以起点要高于场景里最高的遮挡物。
        /// </summary>
        private bool IsCovered(Vector3 root)
        {
            float distance = coverProbeHeight - coverHeight;
            if (distance <= 0f)
            {
                return false;
            }

            Vector3 origin = root + Vector3.up * coverProbeHeight;
            return Physics.Raycast(origin, Vector3.down, distance, coverMask, QueryTriggerInteraction.Ignore);
        }

        private void AddPoint(Vector3 p)
        {
            long key = CellKey(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.z / cellSize));
            if (!cells.TryGetValue(key, out List<Vector3> list))
            {
                list = new List<Vector3>(8);
                cells.Add(key, list);
            }

            list.Add(p);
        }

        private static long CellKey(int x, int z)
        {
            return ((long)x << 32) | (uint)z;
        }

        /// <summary>
        /// 按技能伤害形状割草。
        /// rangeType: 0/1 圆形(range0=半径)；2 矩形(range0=宽度, range1=向前长度)；3 扇形(range0=半径, range1=半角)。
        /// angleDeg: 技能朝向（绕 Y 轴角度，与服务端 TargetAngle 一致）。
        /// </summary>
        public void Cut(int rangeType, Vector3 center, float angleDeg, float range0, float range1)
        {
            if (particles == null || range0 <= 0f || !IsAvailable)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam != null && (cam.transform.position - center).sqrMagnitude > maxCameraDistance * maxCameraDistance)
            {
                return;
            }

            Vector3 forward = Quaternion.Euler(0f, angleDeg, 0f) * Vector3.forward;
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);

            // 计算形状的 XZ 包围盒
            float reach;
            Vector3 shapeCenter;
            switch (rangeType)
            {
                case 2:
                    reach = Mathf.Sqrt(range0 * range0 * 0.25f + range1 * range1 * 0.25f);
                    shapeCenter = center + forward * (range1 * 0.5f);
                    break;
                default:
                    reach = range0;
                    shapeCenter = center;
                    break;
            }

            candidates.Clear();
            int minX = Mathf.FloorToInt((shapeCenter.x - reach) / cellSize);
            int maxX = Mathf.FloorToInt((shapeCenter.x + reach) / cellSize);
            int minZ = Mathf.FloorToInt((shapeCenter.z - reach) / cellSize);
            int maxZ = Mathf.FloorToInt((shapeCenter.z + reach) / cellSize);
            float cosHalf = Mathf.Cos(Mathf.Clamp(range1, 0f, 180f) * Mathf.Deg2Rad);

            for (int x = minX; x <= maxX; x++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    if (!cells.TryGetValue(CellKey(x, z), out List<Vector3> list))
                    {
                        continue;
                    }

                    for (int i = 0; i < list.Count; i++)
                    {
                        Vector3 p = list[i];
                        if (Contains(rangeType, center, forward, right, range0, range1, cosHalf, p))
                        {
                            candidates.Add(p);
                        }
                    }
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            // Emit 只在粒子系统处于播放状态时生效（预制体 Loop 开、Emission 关）
            if (!particles.isPlaying)
            {
                particles.Play();
            }

            // 随机抽取 maxPointsPerCut 个点（部分 Fisher-Yates）
            int pick = Mathf.Min(maxPointsPerCut, candidates.Count);
            for (int i = 0; i < pick; i++)
            {
                int j = Random.Range(i, candidates.Count);
                Vector3 tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
                EmitAt(candidates[i], center);
            }

            if (shakeGrass)
            {
                StartShake(shapeCenter, Mathf.Min(reach, shakeMaxRadius));
            }
        }

        private static bool Contains(int rangeType, Vector3 center, Vector3 forward, Vector3 right, float range0, float range1, float cosHalf, Vector3 p)
        {
            float dx = p.x - center.x;
            float dz = p.z - center.z;
            switch (rangeType)
            {
                case 2:
                {
                    float along = dx * forward.x + dz * forward.z;
                    if (along < 0f || along > range1)
                    {
                        return false;
                    }

                    float side = dx * right.x + dz * right.z;
                    return Mathf.Abs(side) <= range0 * 0.5f;
                }
                case 3:
                {
                    float sq = dx * dx + dz * dz;
                    if (sq > range0 * range0)
                    {
                        return false;
                    }

                    if (sq < 0.0001f)
                    {
                        return true;
                    }

                    float inv = 1f / Mathf.Sqrt(sq);
                    return (dx * forward.x + dz * forward.z) * inv >= cosHalf;
                }
                default:
                    return dx * dx + dz * dz <= range0 * range0;
            }
        }

        private void EmitAt(Vector3 grassPos, Vector3 attackCenter)
        {
            // 草叶整体朝远离攻击中心的方向飞
            Vector3 away = grassPos - attackCenter;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
            {
                away = Random.insideUnitSphere;
                away.y = 0f;
            }

            away.Normalize();

            int count = Random.Range(emitPerPoint.x, emitPerPoint.y + 1);
            ParticleSystem.EmitParams ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = Random.insideUnitCircle * emitJitter;
                ep.position = grassPos + new Vector3(jitter.x, emitHeight * Random.Range(0.6f, 1.4f), jitter.y);

                Vector3 dir = (away + new Vector3(Random.Range(-0.7f, 0.7f), 0f, Random.Range(-0.7f, 0.7f))).normalized;
                ep.velocity = dir * Random.Range(outSpeed.x, outSpeed.y) + Vector3.up * Random.Range(upSpeed.x, upSpeed.y);

                float s = Random.Range(size.x, size.y);
                ep.startSize3D = new Vector3(s * 0.35f, s, s);
                ep.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                ep.angularVelocity3D = new Vector3(Random.Range(-540f, 540f), Random.Range(-360f, 360f), Random.Range(-540f, 540f));
                ep.startLifetime = Random.Range(lifetime.x, lifetime.y);
                ep.startColor = Color.Lerp(colorA, colorB, Random.value);
                particles.Emit(ep, 1);
            }
        }

        private void StartShake(Vector3 position, float radius)
        {
            if (shakes == null || shakes.Length == 0 || radius <= 0.05f)
            {
                return;
            }

            ShakeSlot slot = shakes[nextShake];
            nextShake = (nextShake + 1) % shakes.Length;

            slot.StartTime = Time.time;
            slot.MaxRadius = radius;
            slot.Interactor.radius = 0.01f;
            slot.Interactor.transform.position = position;
            slot.Interactor.gameObject.SetActive(true);
        }
    }
}
