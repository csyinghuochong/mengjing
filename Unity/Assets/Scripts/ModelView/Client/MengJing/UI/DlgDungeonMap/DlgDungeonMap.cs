using System.Collections.Generic;
using UnityEngine;

namespace ET.Client
{
    [ComponentOf(typeof(UIBaseWindow))]
    public class DlgDungeonMap : Entity, IAwake, IUILogic
    {
        public DlgDungeonMapViewComponent View { get => this.GetComponent<DlgDungeonMapViewComponent>(); }
        
        public float Duration = 0.5f; // 动画持续时间
        public GameObject[] MapGameObjects;
        public GameObject CurrentMap;
        public int OriginalIndex;
        public Vector3 OriginalScale;
        public Vector2 OriginalAnchoredPosition;
        public Vector2[] CloudStartPositions;
        public float CloudDuration = 1.5f; // 开云动画时长
        public float CloudMoveDistance = 1600f; // 云层左右移动距离

        // EG_CloundSetMove 飘云
        public List<RectTransform> MoveCloudTemplates;          // 预制体里的云，作为模板
        public List<RectTransform> MoveCloudPool = new();       // 回收的云
        public List<RectTransform> MoveCloudActives = new();    // 正在飘的云
        public int MoveCloudVersion;                            // 每次重开递增，用来结束旧的生成循环
        public float MoveCloudDirection = -1f;                  // -1 从右往左，1 从左往右
        public float MoveCloudMinSpeed = 30f;                   // 最远（最小）云的速度
        public float MoveCloudMaxSpeed = 80f;                   // 最近（最大）云的速度
        public int MoveCloudMinInterval = 3000;                 // 生成间隔（毫秒）
        public int MoveCloudMaxInterval = 6000;
        public int MoveCloudPrewarmCount = 4;                   // 打开时先铺在屏幕上的云数量
        public int MoveCloudMaxCount = 10;                      // 同时存在的最大数量
        public int MoveCloudLaneCount = 5;                      // 高度分成几条航道，云会均匀分布在各航道
        public int Difficulty;
        public int ChapterId;
        public int LevelId { get; set; }
        public Dictionary<int, EntityRef<Scroll_Item_DungeonMapLevelItem>> ScrollItemDungeonMapLevelItems;
        public List<KeyValuePair> ShowBoosRefreshTime = new();
        public long Timer;
    }
}