namespace ET.Server
{
    /// <summary>
    /// 解除眩晕：添加时移除Buff持有者身上所有眩晕状态的Buff(BuffType=2, buffParameterType=7)
    /// </summary>
    public class RoleBuff_RemoveDizziness: BuffHandlerS
    {
        /// <param name="buffS"></param>
        /// <param name="theUnitFrom">buff持有者</param>
        /// <param name="theUnitBelongto">施法者</param>
        /// <param name="skillHandler"></param>
        public override void OnInit(BuffS buffS, Unit theUnitFrom, Unit theUnitBelongto, SkillS skillHandler)
        {
            buffS.OnBaseBuffInit(buffS.BuffData, theUnitFrom, theUnitBelongto);
            buffS.BeginTime = TimeHelper.ServerNow();

            // 标记为WaitRemove，下一次Check时会通知客户端移除，并在OnFinished中清除眩晕状态
            theUnitFrom.GetComponent<BuffManagerComponentS>()?.OnRemoveBuffByState(StateTypeEnum.Dizziness);
        }

        public override void OnUpdate(BuffS buffS)
        {
            if (TimeHelper.ServerNow() > buffS.BuffEndTime)
            {
                buffS.BuffState = BuffState.Finished;
            }
        }

        public override void OnFinished(BuffS buffS)
        {
        }
    }
}
