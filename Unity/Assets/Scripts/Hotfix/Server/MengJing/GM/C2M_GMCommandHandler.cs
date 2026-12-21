using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace ET.Server
{
    [FriendOf(typeof(UserInfoComponentS))]
    [MessageLocationHandler(SceneType.Map)]
    public class C2M_GMCommandHandler: MessageLocationHandler<Unit, C2M_GMCommand>
    {
        protected override async ETTask Run(Unit unit, C2M_GMCommand message)
        {
            try
            {
                if (!GMHelp.IsGmAccount(message.Account)
                    && !CommonHelp.IsBanHaoZone(unit.Zone()))
                {
                    return;
                }
                
                string[] commands = message.GMMsg.Split('#');
                if (commands.Length == 0)
                {
                    return;
                }

                if (message.GMMsg == "#completetask")
                {
                    unit.GetComponent<TaskComponentS>().CompletCurrentTask();
                    return;
                }
                
                if (message.GMMsg == "#killall")
                {
                    List<EntityRef<Unit>> units = unit.GetParent<UnitComponent>().GetAll();
                    for(int i = units.Count - 1; i >= 0; i--)
                    {
                        Unit uunit = units[i];
                        if (uunit.Type != UnitType.Monster)
                        {
                            continue;
                        }

                        if (!uunit.IsCanBeAttack())
                        {
                            continue;
                        }

                        uunit.GetComponent<NumericComponentS>().ApplyChange(NumericType.Now_Hp, -1000000000, attackid: unit.Id);
                    }
                    return;
                }

                if (message.GMMsg == "#ceshizhuangbei")
                {
                    string items = "1560103;1@1560203;1@1560303;1@1560403;1@1560503;1@1560601;1@1560701;1@1560801;1@1560901;1@1561001;1@1561103;1@1561003;1";
                    List<RewardItem> rewardItems = new List<RewardItem>();
                    foreach (string str in items.Split('@'))
                    {
                        string[] itemInfo = str.Split(';');
                        int itemId = int.Parse(itemInfo[0]);
                        int itemNumber = int.Parse(itemInfo[1]);
                        rewardItems.Add(new RewardItem() { ItemID = itemId, ItemNum = itemNumber });
                    }
                    bool restut = unit.GetComponent<BagComponentS>().OnAddItemData(rewardItems, string.Empty, $"{ItemGetWay.GM}_{TimeHelper.ServerNow()}", true, true);
                    return;
                }
                
                // 宠物等级提升到和玩家一样
                if (message.GMMsg == "#cwlv")
                {
                    PetComponentS petComponent = unit.GetComponent<PetComponentS>();
                    int playerLv = unit.GetComponent<UserInfoComponentS>().GetUserLv();
                    foreach (RolePetInfo rolePetInfo in petComponent.RolePetInfos)
                    {
                        if (rolePetInfo.PetLv < playerLv)
                        {
                            petComponent.PetAddLv(rolePetInfo, playerLv - rolePetInfo.PetLv);
                        }
                    }

                    return;
                }
                
                // 发一套宠物装备
                if (message.GMMsg == "#cwzhuangbei")
                {
                    string items = "1800401;1@1800402;1@1800403;1@1800404;1";
                    List<RewardItem> rewardItems = new List<RewardItem>();
                    foreach (string str in items.Split('@'))
                    {
                        string[] itemInfo = str.Split(';');
                        int itemId = int.Parse(itemInfo[0]);
                        int itemNumber = int.Parse(itemInfo[1]);
                        rewardItems.Add(new RewardItem() { ItemID = itemId, ItemNum = itemNumber });
                    }
                    bool restut = unit.GetComponent<BagComponentS>().OnAddItemData(rewardItems, string.Empty, $"{ItemGetWay.GM}_{TimeHelper.ServerNow()}", true, true);
                    return;
                }

                if (message.GMMsg == "#hightest")
                {
                    // 提升等级
                    int level = 70 - unit.GetComponent<UserInfoComponentS>().UserInfo.Lv;
                    unit.GetComponent<UserInfoComponentS>().UpdateRoleData(UserDataType.Lv, level.ToString());
                    
                    // 添加道具
                    string items = "10;100000@1;100000000@3;100000000@35;100000000@16;1000000@1000001;999@1000002;999@1000003;999@1000004;999@1000005;99@1000010;999@1000013;999@1000014;999@1000016;99@1000017;999@1000018;9999@1000019;9999@1000021;9999@1000022;9999@1000023;9999@1000025;9999@1000026;999@1000027;9999@1000028;9999@1000029;9999@1000030;9999@1000031;999@1000032;9999@1000034;999@1000035;999@1000036;999@1010002;999@1010011;999@1010012;999@1010013;999@1010014;999@1010015;999@1010030;999@1010031;999@1010032;1@1010033;1@1010034;999@1010035;999@1010036;999@1010038;999@1010045;9999@1010048;999@1010049;999@1010063;999@1010101;1@1010102;1@1010103;1@1010104;1@1020001;9999@1140000;9999@10001;1";
                    List<RewardItem> rewardItems = new List<RewardItem>();
                    foreach (string str in items.Split('@'))
                    {
                        string[] itemInfo = str.Split(';');
                        int itemId = int.Parse(itemInfo[0]);
                        int itemNumber = int.Parse(itemInfo[1]);
                        rewardItems.Add(new RewardItem() { ItemID = itemId, ItemNum = itemNumber });
                    }
                    bool restut = unit.GetComponent<BagComponentS>().OnAddItemData(rewardItems, string.Empty, $"{ItemGetWay.GM}_{TimeHelper.ServerNow()}", true, true);
                    
                    // 开启所有仓库页
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.CangKuNumber, 4);
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.JianYuanCangKu, 4);
                    
                    // 开启拾光收集
                    foreach (ShouJiItemConfig config in ShouJiItemConfigCategory.Instance.GetAll().Values)
                    {
                        if (config.StartType == 1)
                        {
                            unit.GetComponent<ShoujiComponentS>().OnGetItem(config.ItemID);
                        }

                        if (config.StartType == 2)
                        {
                            unit.GetComponent<ShoujiComponentS>().OnShouJiTreasure(config.Id, config.AcitveNum);
                        }
                    }
                    
                    // 坐骑
                    foreach (ZuoQiShowConfig config in ZuoQiShowConfigCategory.Instance.GetAll().Values)
                    {
                        unit.GetComponent<UserInfoComponentS>().OnHorseActive(config.Id, true);
                    }
                    unit.GetComponent<ChengJiuComponentS>().OpenAllJingLing();
                    unit.GetComponent<ChengJiuComponentS>().OpenAllPetTuJian();
                    
                    // 赛季等级
                    List<SeasonLevelConfig> seasonLevelConfigs = SeasonLevelConfigCategory.Instance.GetAll().Values.ToList();
                    unit.GetComponent<UserInfoComponentS>().UserInfo.SeasonLevel = seasonLevelConfigs[^1].Id;
                    
                    return;
                }
                
                if (message.GMMsg == "#middletest")
                {
                    // 提升等级
                    int level = 40 - unit.GetComponent<UserInfoComponentS>().UserInfo.Lv;
                    unit.GetComponent<UserInfoComponentS>().UpdateRoleData(UserDataType.Lv, level.ToString());
                    
                    // 添加道具
                    string items = "1;100000000@3;100000000@1030001;1";
                    List<RewardItem> rewardItems = new List<RewardItem>();
                    foreach (string str in items.Split('@'))
                    {
                        string[] itemInfo = str.Split(';');
                        int itemId = int.Parse(itemInfo[0]);
                        int itemNumber = int.Parse(itemInfo[1]);
                        rewardItems.Add(new RewardItem() { ItemID = itemId, ItemNum = itemNumber });
                    }
                    unit.GetComponent<BagComponentS>().OnAddItemData(rewardItems, string.Empty, $"{ItemGetWay.GM}_{TimeHelper.ServerNow()}", true, true);
                    
                    // 开启所有仓库页
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.CangKuNumber, 4);
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.JianYuanCangKu, 4);
                    
                    // 开启拾光收集
                    foreach (ShouJiItemConfig config in ShouJiItemConfigCategory.Instance.GetAll().Values)
                    {
                        if (config.StartType == 1)
                        {
                            unit.GetComponent<ShoujiComponentS>().OnGetItem(config.ItemID);
                        }

                        if (config.StartType == 2)
                        {
                            unit.GetComponent<ShoujiComponentS>().OnShouJiTreasure(config.Id, config.AcitveNum);
                        }
                    }
                    
                    // 坐骑
                    foreach (ZuoQiShowConfig config in ZuoQiShowConfigCategory.Instance.GetAll().Values)
                    {
                        unit.GetComponent<UserInfoComponentS>().OnHorseActive(config.Id, true);
                    }
                    unit.GetComponent<ChengJiuComponentS>().OpenAllJingLing();
                    unit.GetComponent<ChengJiuComponentS>().OpenAllPetTuJian();
                    return;
                }

                if (message.GMMsg == "#alljingling")
                {
                    unit.GetComponent<ChengJiuComponentS>().OpenAllJingLing();
                    unit.GetComponent<ChengJiuComponentS>().OpenAllPetTuJian();
                    return;
                }

                if (message.GMMsg == "#testmonster")
                {
                    List<Unit> allmonster = UnitHelper.GetUnitList(unit.Scene(), UnitType.Monster);
                    for (int i = 0; i < allmonster.Count; i++)
                    {
                        int monsterid = allmonster[i].ConfigId;
                        MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(monsterid);
                        if (monsterConfig.MonsterName.Contains("森林熊"))
                        {
                            Console.WriteLine($"森林熊:  {monsterid}");
                        }
                    }
                }

                if (message.GMMsg == "#allmonster")
                {
                    List<MonsterConfig> monsterConfigs = MonsterConfigCategory.Instance.GetAll().Values.ToList();
                    for (int i = 0; i < monsterConfigs.Count; i++)
                    {
                        await unit.Root().GetComponent<TimerComponent>().WaitAsync(1);
                        float3 pos = unit.Position;
                        float3 vector3 = new float3(pos.x + RandomHelper.RandFloat01() * 1, pos.y, pos.z + RandomHelper.RandFloat01() * 1);
                        Unit monster = UnitFactory.CreateMonster(unit.Scene(), monsterConfigs[i].Id, vector3, new CreateMonsterInfo()
                        {
                            Camp = CampEnum.CampMonster1
                        });
                    }
                    return;
                }

                // 获得并生成所有宠物
                if (message.GMMsg == "#allPet")
                {
                    PetComponentS petComponent = unit.GetComponent<PetComponentS>();
                    foreach (PetConfig config in PetConfigCategory.Instance.GetAll().Values)
                    {
                        bool have = false;
                        foreach (RolePetInfo rolePetInfo in petComponent.RolePetInfos)
                        {
                            if (rolePetInfo.ConfigId == config.Id)
                            {
                                have = true;
                                break;
                            }
                        }

                        if (!have)
                        {
                            petComponent.OnAddPet(ItemGetWay.GM, config.Id);
                        }
                    }


                    foreach (RolePetInfo rolePetInfo in petComponent.RolePetInfos)
                    {
                        UnitFactory.CreatePet(unit, rolePetInfo);
                    }

                    return;
                }

                // 免伤
                if (message.GMMsg == "#mianshang")
                {
                    BuffData buffData_1 = new BuffData();
                    buffData_1.SkillId = 67000278;
                    buffData_1.BuffId = 90106002;
                    unit.GetComponent<BuffManagerComponentS>().BuffFactory(buffData_1, unit, null);
                    return;
                }
                
                // 无限生命值
                if (message.GMMsg == "#maxHp")
                {
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.Base_MaxHp_Add, 999999999);
                    unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.Now_Hp, 999999999);
                    return;
                }

                // 添加技能（来源同技能书，永久保存，可用 #removeskill 移除）
                // #addskill#60000101
                // #addskill#60000101#60000102	一次添加多个技能
                if (commands.Length > 1 && commands[1] == "addskill")
                {
                    SkillSetComponentS skillSetComponent = unit.GetComponent<SkillSetComponentS>();
                    if (skillSetComponent == null)
                    {
                        Log.Error($"角色没有技能组件，unitId: {unit.Id}");
                        return;
                    }

                    for (int i = 2; i < commands.Length; i++)
                    {
                        int addSkillId = int.Parse(commands[i]);
                        if (!SkillConfigCategory.Instance.Contain(addSkillId))
                        {
                            Log.Error($"GM添加技能失败，技能配置不存在: {addSkillId}");
                            continue;
                        }

                        skillSetComponent.OnAddkillId(addSkillId, 0, SkillSetEnum.Skill, SkillSourceEnum.Book, false);
                    }

                    skillSetComponent.UpdateSkillSet();
                    return;
                }

                // 移除技能（不限来源，镶嵌的技能符文回到背包）
                // #removeskill#60000101
                // #removeskill#60000101#60000102	一次移除多个技能
                if (commands.Length > 1 && commands[1] == "removeskill")
                {
                    SkillSetComponentS skillSetComponent = unit.GetComponent<SkillSetComponentS>();
                    if (skillSetComponent == null)
                    {
                        Log.Error($"角色没有技能组件，unitId: {unit.Id}");
                        return;
                    }

                    for (int i = 2; i < commands.Length; i++)
                    {
                        int removeSkillId = int.Parse(commands[i]);
                        if (skillSetComponent.GetBySkillID(removeSkillId) == null)
                        {
                            Log.Error($"GM移除技能失败，角色没有该技能: {removeSkillId}");
                            continue;
                        }

                        skillSetComponent.OnRemoveSkillId(removeSkillId, -1, false);
                    }

                    skillSetComponent.UpdateSkillSet();
                    unit.GetComponent<SkillRuneComponent>()?.SyncToClient();
                    return;
                }

                switch (int.Parse(commands[0]))
                {
                    case 1: //新增道具1#12000003#200 【添加道具/道具id/道具数量】
                        int itemId = int.Parse(commands[1]);
                        int itemNumber = int.Parse(commands[2]);

                        List<RewardItem> rewardItems = new List<RewardItem>();
                        rewardItems.Add(new RewardItem() { ItemID = itemId, ItemNum = itemNumber });
                        unit.GetComponent<BagComponentS>()
                                 .OnAddItemData(rewardItems, string.Empty, $"{ItemGetWay.GM}_{TimeHelper.ServerNow()}", true, true);
                        break;
                    case 2:       //72009041死亡技能      //2#7#0.19#-25#310161#1 70001001 90000005-爆炸怪 72002013-脱战技能没移除2#-78#0#0.7#72004002#1  70001001  72009001
                        float posX = float.Parse(commands[1]);
                        float posY = float.Parse(commands[2]); 
                        float posZ = float.Parse(commands[3]);
                        int monsterId = int.Parse(commands[4]);
                        int number = int.Parse(commands[5]);
                        if (number > 100)
                        {
                            Log.Error("number > 100");
                            return;
                        }

                        for (int c = 0; c < number; c++)
                        {
                            await unit.Root().GetComponent<TimerComponent>().WaitAsync(1);
                            float3 vector3 = new float3(posX + RandomHelper.RandomNumberFloat(-1, 1), posY, posZ + RandomHelper.RandomNumberFloat(-1, 1));
                            Unit monster = UnitFactory.CreateMonster(unit.Scene(), monsterId, vector3, new CreateMonsterInfo()
                            { 
                                Camp = CampEnum.CampMonster1
                            });

                            //M2C_CreateSpilings createSpilings = new M2C_CreateSpilings();
                            //SpilingInfo spilingInfo = UnitHelper.CreateSpilingInfo(monster);
                            //createSpilings.Spilings.Add(spilingInfo);
                            //MessageHelper.Broadcast(unit, createSpilings);
                        }
                        break;
                    case 4: //直接接取某个任务      4#82000008
                        unit.GetComponent<TaskComponentS>().OnGMGetTask(int.Parse(commands[1]));
                        break;
                    case 5: //直接获得某个宠物      5#1000601
                        unit.GetComponent<PetComponentS>().OnAddPet(ItemGetWay.GM, int.Parse(commands[1]));
                        break;  
                    case 6:
                        int newLevel = int.Parse(commands[1]);
                        if (newLevel <= 70)
                        {
                            int level = newLevel - unit.GetComponent<UserInfoComponentS>().UserInfo.Lv;
                            unit.GetComponent<UserInfoComponentS>().UpdateRoleData(UserDataType.Lv, level.ToString());
                        }
                        break;
                    case 7:
						
						break;
					case 8:
						unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.Ling_DiLv, int.Parse(commands[1]), false);
						unit.GetComponent<NumericComponentS>().ApplyValue(NumericType.Ling_DiExp, 0, false);
						break;
					case 9:
                        
						break;
					case 10:
                        Log.Warning("刷新机器人！！");
                        
                        break;
					case 11:
                        BuffData buffData_2 = new BuffData();
                        buffData_2.SkillId = 67000278;
                        buffData_2.BuffId = int.Parse(commands[1]); 
                        //unit.GetComponent<BuffComponentS>().BuffFactory(buffData_2, unit, null);
                        break;
					case 12:
						for (int i = 0; i < long.Parse(commands[1]); i++)
						{
                            buffData_2 = new BuffData();
                            buffData_2.SkillId = 67000278;
                            buffData_2.BuffId = int.Parse(commands[2]);
                            //unit.GetComponent<BuffComponentS>().BuffFactory(buffData_2, unit, null);
                        }
						break;
					case 13:
						List<EntityRef<Unit>> players = unit.GetParent<UnitComponent>().GetAll();
						for (int player = 0; player < players.Count; player++)
						{
                            for (int i = 0; i < long.Parse(commands[1]); i++)
                            {
                                buffData_2 = new BuffData();
                                buffData_2.SkillId = 67000278;
                                buffData_2.BuffId = int.Parse(commands[2]);
                                //players[player].GetComponent<BuffComponentS>()?.BuffFactory(buffData_2, unit, null);
                            }
                        }
						break;
                    case 15:
                        List<ItemInfoProto> itemList = new List<ItemInfoProto>();
                        ItemInfoProto BagInfo_1 = ItemInfoProto.Create();
                        BagInfo_1.ItemID = 1;
                        BagInfo_1.ItemNum = 100;
                        itemList.Add(BagInfo_1);
                        MailInfo mailInfo = MailInfo.Create();
                        mailInfo.Status = 0;
                        mailInfo.Title = "测试邮件";
                        mailInfo.MailId = IdGenerater.Instance.GenerateId();
                        mailInfo.ItemList.AddRange(itemList);
                        MailHelp.SendUserMail( unit.Root(), unit.Id, mailInfo, ItemGetWay.GM).Coroutine();
                        break;
                    case 16:  //16#0#200
                        int addtype = int.Parse(commands[1]);
                        int addpoint = int.Parse(commands[2]);
                        unit.GetComponent<PetComponentS>().OnPetQiangHua(addtype, addpoint);
                        break;
                    case 17:
                        // 17#0	12种符文各一枚1级
                        // 17#10101	一枚指定配置的符文
                        // 17#10105#3	3枚指定配置的符文（这里 10105 是技能符文的 5 级）
                        RuneComponent runeComponent = unit.GetComponent<RuneComponent>();
                        if (runeComponent == null)
                        {
                            Log.Error($"角色没有符文组件，unitId: {unit.Id}");
                            break;
                        }

                        int runeConfigId = int.Parse(commands[1]);
                        if (runeConfigId == 0)
                        {
                            //Lv 为 1 的是每种符文最低级那一行
                            foreach (RuneConfig runeConfig in RuneConfigCategory.Instance.GetAll().Values)
                            {
                                if (runeConfig.Lv != 1)
                                {
                                    continue;
                                }

                                runeComponent.AddRune(runeConfig.Id);
                            }
                        }
                        else
                        {
                            int runeCount = commands.Length > 2 ? int.Parse(commands[2]) : 1;
                            for (int i = 0; i < runeCount; i++)
                            {
                                runeComponent.AddRune(runeConfigId);
                            }
                        }

                        runeComponent.SyncToClient();
                        break;
                    case 18:
                        // 18#0	所有技能符文1级各一枚
                        // 18#10011	一枚指定配置的技能符文
                        // 18#10011#3	3枚指定配置的技能符文
                        SkillRuneComponent skillRuneComponent = unit.GetComponent<SkillRuneComponent>();
                        if (skillRuneComponent == null)
                        {
                            Log.Error($"角色没有技能符文组件，unitId: {unit.Id}");
                            break;
                        }

                        int skillRuneConfigId = int.Parse(commands[1]);
                        if (skillRuneConfigId == 0)
                        {
                            //Level 为 1 的是每种技能符文最低级那一行
                            foreach (SkillRuneConfig skillRuneConfig in SkillRuneConfigCategory.Instance.GetAll().Values)
                            {
                                if (skillRuneConfig.Level != 1)
                                {
                                    continue;
                                }

                                skillRuneComponent.AddRune(skillRuneConfig.Id);
                            }
                        }
                        else
                        {
                            int skillRuneCount = commands.Length > 2 ? int.Parse(commands[2]) : 1;
                            for (int i = 0; i < skillRuneCount; i++)
                            {
                                skillRuneComponent.AddRune(skillRuneConfigId);
                            }
                        }

                        skillRuneComponent.SyncToClient();
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Debug(ex.ToString());
            }

            await ETTask.CompletedTask;
        }
    }
}