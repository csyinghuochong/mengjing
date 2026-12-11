using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ET
{
    /// <summary>
    /// 获取当前进程实际占用的内存（系统视角，包含 Unity 引擎、托管堆、显存映射、HybridCLR 等所有部分）。
    /// 放在 Loader（AOT）程序集，因为 iOS 的 DllImport 不能放在热更程序集里。
    /// iOS：phys_footprint（和 Xcode 内存仪表一致，系统按它杀进程），另外能拿到距离被杀还剩多少。
    /// Android：/proc/self/status 的 VmRSS。
    /// 编辑器/PC：进程工作集（编辑器下是整个编辑器进程）。
    /// </summary>
    public static class AppMemoryHelper
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern long ETGetPhysFootprint();

        [DllImport("__Internal")]
        private static extern long ETGetAvailableMemory();
#endif

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        [StructLayout(LayoutKind.Sequential)]
        private struct ProcessMemoryCounters
        {
            public uint cb;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")]
        private static extern bool GetProcessMemoryInfo(IntPtr process, out ProcessMemoryCounters counters, uint size);
#endif

        /// <summary>
        /// 进程占用内存（字节），获取失败返回 -1。
        /// </summary>
        public static long GetProcessMemory()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                return ETGetPhysFootprint();
#elif UNITY_ANDROID && !UNITY_EDITOR
                long kb = ReadProcStatusKB("VmRSS:");
                return kb < 0 ? -1 : kb * 1024L;
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                // Unity的Mono在Windows上Process.WorkingSet64返回0，直接调系统API
                uint size = (uint)Marshal.SizeOf<ProcessMemoryCounters>();
                return GetProcessMemoryInfo(GetCurrentProcess(), out ProcessMemoryCounters counters, size) ? (long)counters.WorkingSetSize.ToUInt64() : -1;
#else
                using System.Diagnostics.Process process = System.Diagnostics.Process.GetCurrentProcess();
                return process.WorkingSet64 > 0 ? process.WorkingSet64 : -1;
#endif
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// 距离被系统杀掉还能再用多少内存（字节），只有 iOS 13+ 支持，其他平台返回 -1。
        /// </summary>
        public static long GetAvailableMemory()
        {
            try
            {
#if UNITY_IOS && !UNITY_EDITOR
                return ETGetAvailableMemory();
#else
                return -1;
#endif
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>
        /// 进程内存的叫法，用于界面显示。
        /// </summary>
        public static string ProcessMemoryName
        {
            get
            {
#if UNITY_EDITOR
                return "编辑器进程";
#elif UNITY_IOS
                return "进程(footprint)";
#elif UNITY_ANDROID
                return "进程(RSS)";
#else
                return "进程";
#endif
            }
        }

        private static long ReadProcStatusKB(string key)
        {
            foreach (string line in File.ReadLines("/proc/self/status"))
            {
                if (!line.StartsWith(key, StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = line.Substring(key.Length).Trim().Split(' ');
                return long.TryParse(parts[0], out long kb) ? kb : -1;
            }

            return -1;
        }
    }
}
