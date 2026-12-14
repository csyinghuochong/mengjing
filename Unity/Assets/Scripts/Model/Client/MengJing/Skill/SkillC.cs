using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{


    [ChildOf(typeof(SkillManagerComponentC))]
    public class SkillC :Entity,IAwake,IDestroy
    {
        public float3 NowPosition { get; set; }
        public SkillState SkillState { get; set; }

        public SkillConfig SkillConf { get; set; }
        public int EffectId { get; set; }

        public bool IsExcuteHurt { get; set; }
        public long SkillExcuteHurtTime { get; set; }
        
        /// <summary>
        /// 割草特效触发时间（伤害判定时刻），0 表示不触发或已触发
        /// </summary>
        public long GrassCutTime { get; set; }

        public long SkillShakeCameraTime { get; set; }
        public bool IsCanShakeCamera { get; set; }

        public List<long> EffectInstanceId  { get; set; }= new List<long>();

        private EntityRef<Unit> theUnitFrom;

        /// <summary>
        /// 来自哪个Unit
        /// </summary>
        public Unit TheUnitFrom { get => this.theUnitFrom; set => this.theUnitFrom = value; }

        public SkillInfo SkillInfo { get; set; }
        public float3 TargetPosition { get; set; }
        
    }
}