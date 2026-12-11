// 进程内存查询（供 ET.AppMemoryHelper 调用）。
// phys_footprint 就是 Xcode 内存仪表和系统 jetsam 判断用的数值。
#import <mach/mach.h>
#import <os/proc.h>

extern "C"
{
    long long ETGetPhysFootprint()
    {
        task_vm_info_data_t info;
        mach_msg_type_number_t count = TASK_VM_INFO_COUNT;
        kern_return_t kr = task_info(mach_task_self(), TASK_VM_INFO, (task_info_t)&info, &count);
        if (kr != KERN_SUCCESS)
        {
            return -1;
        }
        return (long long)info.phys_footprint;
    }

    long long ETGetAvailableMemory()
    {
        if (@available(iOS 13.0, *))
        {
            return (long long)os_proc_available_memory();
        }
        return -1;
    }
}
