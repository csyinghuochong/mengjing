using System;
using System.Collections.Generic;
using UnityEngine;

namespace ET
{
    /// <summary>
    /// 当前已加载资源的一项快照。
    /// 注意：保持为class。热更代码里对struct做List.Sort等泛型操作时，IL2CPP可能没有对应的AOT实例，iOS上会崩溃。
    /// </summary>
    public sealed class ResourceDebugItem
    {
        public string Location;
        public string TypeName;
        /// <summary>总引用数（手动 + 持有者 + 绑定）</summary>
        public int RefCount;
        /// <summary>手动引用数（不传持有者的加载）</summary>
        public int ManualRefCount;
        public float LoadTime;
        public float LastUseTime;
        public bool Loading;
    }

    /// <summary>
    /// 一条加载/卸载记录。
    /// </summary>
    public sealed class ResourceDebugRecord
    {
        public string Location;
        public string TypeName;
        /// <summary>卸载原因 / 加载结果</summary>
        public string Reason;
        public float Time;
        public int Frame;
        public DateTime ClockTime;
    }

    /// <summary>
    /// 资源调试信息：ResourcesLoaderComponent负责记录和提供快照，ResourceDebugOverlay负责在屏幕上显示。
    /// 开关：ResourceDebugInfo.Enabled（静态变量，默认关闭），
    /// 编辑器和Development Build默认显示右上角的「资源」悬浮按钮，编辑器下F9切换。
    /// </summary>
    public static class ResourceDebugInfo
    {
        /// <summary>每类记录最多保存多少条</summary>
        public static int MaxRecords = 300;

        private static bool enabled;

        /// <summary>
        /// 是否显示资源面板（默认关闭）。设置为true时会自动创建面板。
        /// </summary>
        public static bool Enabled
        {
            get => enabled;
            set
            {
                enabled = value;
                if (value)
                {
                    ResourceDebugOverlay.Ensure();
                }
            }
        }

        private static bool showToggleButton = Application.isEditor || Debug.isDebugBuild;

        /// <summary>
        /// 是否显示「资源」悬浮按钮（用来开关面板）。编辑器和Development Build默认显示，正式包默认隐藏，
        /// 正式包需要时可以通过GM/代码设置为true。
        /// </summary>
        public static bool ShowToggleButton
        {
            get => showToggleButton;
            set
            {
                showToggleButton = value;
                if (value)
                {
                    ResourceDebugOverlay.Ensure();
                }
            }
        }

        /// <summary>填充当前已加载资源的快照（由ResourcesLoaderComponent设置）</summary>
        public static Action<List<ResourceDebugItem>> SnapshotProvider;

        /// <summary>汇总信息（由ResourcesLoaderComponent设置）</summary>
        public static Func<string> SummaryProvider;

        /// <summary>手动触发一次零引用资源回收（由ResourcesLoaderComponent设置）</summary>
        public static Action UnloadUnusedAction;

        public static readonly List<ResourceDebugRecord> LoadRecords = new();
        public static readonly List<ResourceDebugRecord> UnloadRecords = new();

        /// <summary>累计加载/卸载次数</summary>
        public static int TotalLoadCount;
        public static int TotalUnloadCount;

        /// <summary>最近一批卸载发生的帧（同一帧卸载的视为同一批）</summary>
        public static int LastUnloadFrame = -1;

        public static void RecordLoad(string location, string typeName, string result)
        {
            TotalLoadCount++;
            Add(LoadRecords, location, typeName, result);
        }

        public static void RecordUnload(string location, string typeName, string reason)
        {
            TotalUnloadCount++;
            LastUnloadFrame = Time.frameCount;
            Add(UnloadRecords, location, typeName, reason);
        }

        public static void ClearRecords()
        {
            LoadRecords.Clear();
            UnloadRecords.Clear();
            LastUnloadFrame = -1;
        }

        private static void Add(List<ResourceDebugRecord> records, string location, string typeName, string reason)
        {
            if (records.Count >= MaxRecords)
            {
                records.RemoveRange(0, records.Count - MaxRecords + 1);
            }

            records.Add(new ResourceDebugRecord
            {
                Location = location,
                TypeName = typeName,
                Reason = reason,
                Time = Time.realtimeSinceStartup,
                Frame = Time.frameCount,
                ClockTime = DateTime.Now,
            });
        }
    }
}
