using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace ET
{
    /// <summary>
    /// 运行时资源调试面板（编辑器和真机通用，OnGUI绘制，不依赖UI预制体）。
    /// 显示：帧率、内存占用、当前已加载资源（引用数）、最近加载记录、最近卸载记录（最近一批高亮）。
    /// 开关：右上角「资源」按钮 / 编辑器F9 / 代码 ResourceDebugInfo.Enabled。
    /// </summary>
    public class ResourceDebugOverlay : MonoBehaviour
    {
        private const float DesignHeight = 720f;
        private const float RowHeight = 26f;
        private const float RefreshInterval = 0.5f;
        private const string BundlePrefix = "Assets/Bundles/";

        private static ResourceDebugOverlay instance;

        private static readonly string[] tabNames = { "已加载", "最近加载", "最近卸载" };
        private static readonly string[] sortNames = { "引用数", "最近使用", "加载时间", "名称" };

        private readonly List<ResourceDebugItem> snapshot = new();
        private readonly List<ResourceDebugItem> filteredItems = new();
        private readonly List<ResourceDebugRecord> filteredRecords = new();

        private int tab;
        private int sortMode;
        private string search = string.Empty;
        private float nextRefreshTime;
        private string summary = string.Empty;
        private string memoryLine1 = string.Empty;
        private string memoryLine2 = string.Empty;
        private long peakProcessMemory;

        // 帧率统计（每个统计周期结束时计算一次）
        private int fpsFrames;
        private float fpsWindowStart = -1f;
        private float fpsWorstFrame;
        private string fpsLine = string.Empty;
        private Vector2 scroll;
        private bool dragging;
        private Vector2 lastDragPosition;

        private const float ButtonWidth = 72f;
        private const float ButtonHeight = 36f;
        private Vector2 buttonPosition = new(-1f, -1f);
        private bool buttonPressed;
        private bool buttonMoved;
        private Vector2 buttonPressPosition;

        private GUIStyle boxStyle;
        private GUIStyle rowStyle;
        private GUIStyle headerStyle;
        private GUIStyle buttonStyle;
        private GUIStyle textFieldStyle;
        private GUIStyle toggleStyle;
        private Texture2D backgroundTexture;
        private Texture2D rowTexture;

        /// <summary>
        /// 确保面板存在（DontDestroyOnLoad，只创建一个）。
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }

            GameObject go = new("[ResourceDebugOverlay]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ResourceDebugOverlay>();
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(KeyCode.F9))
            {
                ResourceDebugInfo.Enabled = !ResourceDebugInfo.Enabled;
            }
#endif
            if (ResourceDebugInfo.Enabled)
            {
                this.UpdateFps();
            }
            else
            {
                // 面板关闭时不统计，重新打开时从头开始
                this.fpsWindowStart = -1f;
            }

            if (ResourceDebugInfo.Enabled && Time.realtimeSinceStartup >= this.nextRefreshTime)
            {
                this.nextRefreshTime = Time.realtimeSinceStartup + RefreshInterval;
                this.Refresh();
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }

            if (this.backgroundTexture != null)
            {
                Destroy(this.backgroundTexture);
            }

            if (this.rowTexture != null)
            {
                Destroy(this.rowTexture);
            }
        }

        private void Refresh()
        {
            this.snapshot.Clear();
            try
            {
                ResourceDebugInfo.SnapshotProvider?.Invoke(this.snapshot);
                this.summary = ResourceDebugInfo.SummaryProvider?.Invoke() ?? "资源组件未创建";
            }
            catch (Exception e)
            {
                this.summary = "获取资源信息失败: " + e.Message;
            }

            this.RefreshMemory();
        }

        private void UpdateFps()
        {
            float now = Time.realtimeSinceStartup;
            if (this.fpsWindowStart < 0f)
            {
                this.fpsWindowStart = now;
                this.fpsFrames = 0;
                this.fpsWorstFrame = 0f;
                this.fpsLine = "帧率 统计中...";
                return;
            }

            this.fpsFrames++;
            this.fpsWorstFrame = Mathf.Max(this.fpsWorstFrame, Time.unscaledDeltaTime);
            float elapsed = now - this.fpsWindowStart;
            if (elapsed < RefreshInterval)
            {
                return;
            }

            float fps = this.fpsFrames / elapsed;
            float avgMs = elapsed * 1000f / this.fpsFrames;
            int target = Application.targetFrameRate > 0
                    ? Application.targetFrameRate
                    : Application.isMobilePlatform ? 30 : Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            if (QualitySettings.vSyncCount > 0)
            {
                target = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value / QualitySettings.vSyncCount);
            }

            // 达到目标90%以上绿色，60%以上黄色，否则红色
            string color = fps >= target * 0.9f ? "#9EE493" : fps >= target * 0.6f ? "#FFD966" : "#FF6B6B";
            this.fpsLine = $"<color={color}>帧率 {fps:0.0}</color>   平均帧耗时 {avgMs:0.0}ms   最慢一帧 {this.fpsWorstFrame * 1000f:0.0}ms   目标 {target}";

            this.fpsWindowStart = now;
            this.fpsFrames = 0;
            this.fpsWorstFrame = 0f;
        }

        private void RefreshMemory()
        {
            long process = AppMemoryHelper.GetProcessMemory();
            long available = AppMemoryHelper.GetAvailableMemory();
            if (process > this.peakProcessMemory)
            {
                this.peakProcessMemory = process;
            }

            // 剩余可用少于500MB标黄，少于200MB标红（iOS按它判断是否杀进程）
            string color = available < 0 ? "#FFFFFF" : available < 200L << 20 ? "#FF6B6B" : available < 500L << 20 ? "#FFD966" : "#9EE493";
            this.memoryLine1 = $"<color={color}>{AppMemoryHelper.ProcessMemoryName} {FormatBytes(process)}</color>"
                    + $"   峰值 {FormatBytes(this.peakProcessMemory)}"
                    + (available >= 0 ? $"   <color={color}>剩余可用 {FormatBytes(available)}</color>" : string.Empty)
                    + $"   设备内存 {SystemInfo.systemMemorySize}MB";

            long graphics = Profiler.GetAllocatedMemoryForGraphicsDriver();
            this.memoryLine2 = $"Unity已分配 {FormatBytes(Profiler.GetTotalAllocatedMemoryLong())} / 保留 {FormatBytes(Profiler.GetTotalReservedMemoryLong())}"
                    + $"   托管堆 {FormatBytes(Profiler.GetMonoUsedSizeLong())} / {FormatBytes(Profiler.GetMonoHeapSizeLong())}"
                    + (graphics > 0 ? $"   显存 {FormatBytes(graphics)}" : string.Empty);
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 0)
            {
                return "-";
            }

            if (bytes >= 1L << 30)
            {
                return $"{bytes / (double)(1L << 30):0.00}GB";
            }

            return $"{bytes / (double)(1L << 20):0.0}MB";
        }

        private void OnGUI()
        {
            bool enabled = ResourceDebugInfo.Enabled;
            if (!enabled && !ResourceDebugInfo.ShowToggleButton)
            {
                return;
            }

            this.InitStyles();

            float scale = Mathf.Max(1f, Screen.height / DesignHeight);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            Rect safe = Screen.safeArea;
            float left = safe.xMin / scale;
            float top = (Screen.height - safe.yMax) / scale;

            // 开关按钮：可拖动。先处理按钮，按钮上的点击/拖动不会传给列表
            this.DrawToggleButton(width, height, enabled);

            if (enabled)
            {
                Rect panel = new(left + 8f, top + 8f, Mathf.Min(width - left - 16f, 1000f), height - top - 16f);
                this.DrawPanel(panel);
            }

            GUI.matrix = oldMatrix;
        }

        private void DrawToggleButton(float width, float height, bool enabled)
        {
            if (this.buttonPosition.x < 0f)
            {
                this.buttonPosition = new Vector2(width - ButtonWidth - 12f, height * 0.5f);
            }

            this.buttonPosition.x = Mathf.Clamp(this.buttonPosition.x, 0f, width - ButtonWidth);
            this.buttonPosition.y = Mathf.Clamp(this.buttonPosition.y, 0f, height - ButtonHeight);
            Rect rect = new(this.buttonPosition.x, this.buttonPosition.y, ButtonWidth, ButtonHeight);

            Event e = Event.current;
            switch (e.type)
            {
                case EventType.MouseDown when rect.Contains(e.mousePosition):
                    this.buttonPressed = true;
                    this.buttonMoved = false;
                    this.buttonPressPosition = e.mousePosition;
                    e.Use();
                    break;
                case EventType.MouseDrag when this.buttonPressed:
                    if (this.buttonMoved || (e.mousePosition - this.buttonPressPosition).sqrMagnitude > 64f)
                    {
                        this.buttonMoved = true;
                        this.buttonPosition += e.delta;
                    }

                    e.Use();
                    break;
                case EventType.MouseUp when this.buttonPressed:
                    this.buttonPressed = false;
                    if (!this.buttonMoved)
                    {
                        ResourceDebugInfo.Enabled = !enabled;
                        if (!enabled)
                        {
                            this.Refresh();
                        }
                    }

                    e.Use();
                    break;
            }

            GUI.Box(rect, GUIContent.none, this.boxStyle);
            GUI.Label(rect, enabled ? "<color=#FFB347>资源 ×</color>" : "资源", this.toggleStyle);
        }

        private void DrawPanel(Rect panel)
        {
            GUI.Box(panel, GUIContent.none, this.boxStyle);
            float x = panel.x + 8f;
            float y = panel.y + 6f;
            float w = panel.width - 16f;

            // 汇总
            GUI.Label(new Rect(x, y, w, 24f),
                $"{this.summary}    累计加载 {ResourceDebugInfo.TotalLoadCount}  卸载 {ResourceDebugInfo.TotalUnloadCount}", this.headerStyle);
            y += 28f;

            // 帧率
            GUI.Label(new Rect(x, y, w, 24f), this.fpsLine, this.rowStyle);
            y += 24f;

            // 内存
            GUI.Label(new Rect(x, y, w, 24f), this.memoryLine1, this.rowStyle);
            y += 24f;
            GUI.Label(new Rect(x, y, w, 24f), this.memoryLine2, this.rowStyle);
            y += 28f;

            // 操作按钮
            float bw = 110f;
            if (GUI.Button(new Rect(x, y, bw, 32f), "回收零引用", this.buttonStyle))
            {
                ResourceDebugInfo.UnloadUnusedAction?.Invoke();
                this.Refresh();
            }

            if (GUI.Button(new Rect(x + bw + 6f, y, bw, 32f), "清空记录", this.buttonStyle))
            {
                ResourceDebugInfo.ClearRecords();
            }

            if (GUI.Button(new Rect(x + (bw + 6f) * 2, y, bw, 32f), "刷新", this.buttonStyle))
            {
                this.Refresh();
            }

            y += 38f;

            // 页签
            string[] tabs =
            {
                $"{tabNames[0]} ({this.snapshot.Count})",
                $"{tabNames[1]} ({ResourceDebugInfo.LoadRecords.Count})",
                $"{tabNames[2]} ({ResourceDebugInfo.UnloadRecords.Count})",
            };
            int newTab = GUI.Toolbar(new Rect(x, y, w, 32f), this.tab, tabs, this.buttonStyle);
            if (newTab != this.tab)
            {
                this.tab = newTab;
                this.scroll = Vector2.zero;
            }

            y += 38f;

            // 搜索 + 排序
            GUI.Label(new Rect(x, y + 4f, 44f, 24f), "搜索", this.rowStyle);
            float searchWidth = this.tab == 0 ? w * 0.4f : w - 50f;
            this.search = GUI.TextField(new Rect(x + 48f, y, searchWidth, 30f), this.search ?? string.Empty, this.textFieldStyle);
            if (this.tab == 0)
            {
                float sx = x + 56f + searchWidth;
                this.sortMode = GUI.Toolbar(new Rect(sx, y, x + w - sx, 30f), this.sortMode, sortNames, this.buttonStyle);
            }

            y += 36f;

            Rect listRect = new(x, y, w, panel.yMax - y - 6f);
            switch (this.tab)
            {
                case 0:
                    this.DrawLoaded(listRect);
                    break;
                case 1:
                    this.DrawRecords(listRect, ResourceDebugInfo.LoadRecords, false);
                    break;
                default:
                    this.DrawRecords(listRect, ResourceDebugInfo.UnloadRecords, true);
                    break;
            }
        }

        private void DrawLoaded(Rect listRect)
        {
            this.filteredItems.Clear();
            foreach (ResourceDebugItem item in this.snapshot)
            {
                if (this.Match(item.Location, item.TypeName))
                {
                    this.filteredItems.Add(item);
                }
            }

            switch (this.sortMode)
            {
                case 0:
                    this.filteredItems.Sort((a, b) => b.RefCount != a.RefCount ? b.RefCount.CompareTo(a.RefCount) : string.CompareOrdinal(a.Location, b.Location));
                    break;
                case 1:
                    this.filteredItems.Sort((a, b) => b.LastUseTime.CompareTo(a.LastUseTime));
                    break;
                case 2:
                    this.filteredItems.Sort((a, b) => b.LoadTime.CompareTo(a.LoadTime));
                    break;
                default:
                    this.filteredItems.Sort((a, b) => string.CompareOrdinal(a.Location, b.Location));
                    break;
            }

            float now = Time.realtimeSinceStartup;
            this.BeginList(listRect, this.filteredItems.Count, out int first, out int last, out Rect viewRect);
            for (int i = first; i < last; i++)
            {
                ResourceDebugItem item = this.filteredItems[i];
                string color = item.Loading ? "#66CCFF" : item.RefCount <= 0 ? "#AAAAAA" : "#FFFFFF";
                string state = item.Loading
                        ? "加载中"
                        : item.RefCount <= 0
                                ? $"零引用 {now - item.LastUseTime:0}s"
                                : $"引用 {item.RefCount}" + (item.ManualRefCount > 0 ? $"(手动{item.ManualRefCount})" : string.Empty);
                this.DrawRow(viewRect, i, color, state, 150f, item.TypeName, 110f, ShortPath(item.Location));
            }

            GUI.EndScrollView();
        }

        private void DrawRecords(Rect listRect, List<ResourceDebugRecord> records, bool isUnload)
        {
            this.filteredRecords.Clear();
            for (int i = records.Count - 1; i >= 0; i--)
            {
                ResourceDebugRecord record = records[i];
                if (this.Match(record.Location, record.TypeName) || this.Match(record.Reason, null))
                {
                    this.filteredRecords.Add(record);
                }
            }

            // 卸载页：顶部显示最近一批的汇总
            if (isUnload)
            {
                int lastBatch = 0;
                string lastReason = string.Empty;
                string lastTime = string.Empty;
                foreach (ResourceDebugRecord record in records)
                {
                    if (record.Frame == ResourceDebugInfo.LastUnloadFrame)
                    {
                        lastBatch++;
                        lastReason = record.Reason;
                        lastTime = record.ClockTime.ToString("HH:mm:ss");
                    }
                }

                GUI.Label(new Rect(listRect.x, listRect.y, listRect.width, 24f),
                    lastBatch > 0 ? $"<color=#FFB347>上一批卸载：{lastTime}  {lastReason}  共{lastBatch}个（橙色）</color>" : "还没有卸载记录", this.rowStyle);
                listRect.y += 26f;
                listRect.height -= 26f;
            }

            this.BeginList(listRect, this.filteredRecords.Count, out int first, out int last, out Rect viewRect);
            for (int i = first; i < last; i++)
            {
                ResourceDebugRecord record = this.filteredRecords[i];
                string color = isUnload
                        ? record.Frame == ResourceDebugInfo.LastUnloadFrame ? "#FFB347" : "#DDDDDD"
                        : record.Reason == "成功" ? "#9EE493" : "#FF6B6B";
                this.DrawRow(viewRect, i, color, $"{record.ClockTime:HH:mm:ss}  {record.Reason}", 210f, record.TypeName, 110f, ShortPath(record.Location));
            }

            GUI.EndScrollView();
        }

        /// <summary>
        /// 只绘制可见行；支持手指/鼠标拖动滚动。
        /// </summary>
        private void BeginList(Rect listRect, int count, out int first, out int last, out Rect viewRect)
        {
            float contentHeight = count * RowHeight;
            viewRect = new Rect(0f, 0f, listRect.width - 20f, Mathf.Max(contentHeight, listRect.height));

            Event e = Event.current;
            if (e.type == EventType.MouseDown && listRect.Contains(e.mousePosition))
            {
                this.dragging = true;
                this.lastDragPosition = e.mousePosition;
            }
            else if (e.type == EventType.MouseDrag && this.dragging)
            {
                this.scroll.y -= e.mousePosition.y - this.lastDragPosition.y;
                this.lastDragPosition = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseUp)
            {
                this.dragging = false;
            }

            this.scroll.y = Mathf.Clamp(this.scroll.y, 0f, Mathf.Max(0f, contentHeight - listRect.height));
            this.scroll = GUI.BeginScrollView(listRect, this.scroll, viewRect);
            first = Mathf.Max(0, Mathf.FloorToInt(this.scroll.y / RowHeight));
            last = Mathf.Min(count, first + Mathf.CeilToInt(listRect.height / RowHeight) + 1);
        }

        /// <summary>
        /// 三列：状态/时间+原因、类型、路径（中文字体不等宽，按固定列宽分别绘制才能对齐）。
        /// </summary>
        private void DrawRow(Rect viewRect, int index, string color, string col1, float width1, string col2, float width2, string col3)
        {
            Rect row = new(0f, index * RowHeight, viewRect.width, RowHeight);
            if (index % 2 == 0)
            {
                GUI.DrawTexture(row, this.rowTexture);
            }

            float x = row.x + 4f;
            GUI.Label(new Rect(x, row.y, width1, RowHeight), $"<color={color}>{col1}</color>", this.rowStyle);
            x += width1;
            GUI.Label(new Rect(x, row.y, width2, RowHeight), $"<color={color}>{col2}</color>", this.rowStyle);
            x += width2;
            GUI.Label(new Rect(x, row.y, row.xMax - x, RowHeight), $"<color={color}>{col3}</color>", this.rowStyle);
        }

        private bool Match(string a, string b)
        {
            if (string.IsNullOrEmpty(this.search))
            {
                return true;
            }

            return (a != null && a.IndexOf(this.search, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (b != null && b.IndexOf(this.search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string ShortPath(string location)
        {
            if (string.IsNullOrEmpty(location))
            {
                return string.Empty;
            }

            return location.StartsWith(BundlePrefix, StringComparison.Ordinal) ? location.Substring(BundlePrefix.Length) : location;
        }

        private void InitStyles()
        {
            if (this.boxStyle != null)
            {
                return;
            }

            this.backgroundTexture = new Texture2D(1, 1);
            this.backgroundTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.82f));
            this.backgroundTexture.Apply();
            this.rowTexture = new Texture2D(1, 1);
            this.rowTexture.SetPixel(0, 0, new Color(1f, 1f, 1f, 0.06f));
            this.rowTexture.Apply();

            this.boxStyle = new GUIStyle(GUI.skin.box) { normal = { background = this.backgroundTexture } };
            this.rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft };
            this.rowStyle.normal.textColor = Color.white;
            this.headerStyle = new GUIStyle(this.rowStyle) { fontSize = 17, fontStyle = FontStyle.Bold };
            this.buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16 };
            this.textFieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 16 };
            this.toggleStyle = new GUIStyle(this.headerStyle) { alignment = TextAnchor.MiddleCenter };
        }
    }
}
