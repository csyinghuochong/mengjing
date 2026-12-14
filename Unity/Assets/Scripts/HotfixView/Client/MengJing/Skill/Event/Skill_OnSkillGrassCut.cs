using UnityEngine;

namespace ET.Client
{
    /// <summary>
    /// 主角技能命中时刻：在攻击范围内的草上喷射草叶。
    /// 只有场景里 GrassSet 挂了 GrassCutEffect 且处于显示状态时才有效果。
    /// </summary>
    [Event(SceneType.Demo)]
    public class Skill_OnSkillGrassCut: AEvent<Scene, SkillGrassCut>
    {
        protected override async ETTask Run(Scene scene, SkillGrassCut args)
        {
            GrassCutEffect effect = GrassCutEffect.Instance;
            if (effect != null)
            {
                effect.Cut(args.RangeType, new Vector3(args.Position.x, args.Position.y, args.Position.z), args.Angle, args.Range0, args.Range1);
            }

            await ETTask.CompletedTask;
        }
    }
}
