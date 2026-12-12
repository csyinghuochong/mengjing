using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [Invoke(TimerInvokeType.DungeonMapTimer)]
    public class DungeonMapTimer : ATimer<DlgDungeonMap>
    {
        protected override void Run(DlgDungeonMap self)
        {
            try
            {
                self.UpdateBossRefreshTimer();
            }
            catch (Exception e)
            {
                Log.Error(string.Format("move timer error: {0}\n{1}", self.Id, e.ToString()));
            }
        }
    }

    [FriendOf(typeof(Scroll_Item_DungeonMapLevelItem))]
    [FriendOf(typeof(DlgDungeonMap))]
    [FriendOf(typeof(DlgDungeonMapViewComponent))]
    public static class DlgDungeonMapSystem
    {
        public static void RegisterUIEvent(this DlgDungeonMap self)
        {
            // UI中的地图块Id 对应的 ChapterId
            Dictionary<int, int> dic = new Dictionary<int, int>();
            dic.Add(0, 9);
            dic.Add(1, 1);
            dic.Add(2, 2);
            dic.Add(3, 3);
            dic.Add(4, 4);
            dic.Add(5, 5);
            dic.Add(6, 6);
            dic.Add(7, 7);
            dic.Add(8, 8);

            self.MapGameObjects = new GameObject[dic.Count];
            for (int i = 0; i < self.MapGameObjects.Length; i++)
            {
                GameObject go = self.View.EG_MapPanelRectTransform.Find("Map" + i).gameObject;
                self.MapGameObjects[i] = go;

                int i1 = i;
                go.GetComponent<Button>().AddListener(() => { self.Enlarge(i1, dic[i1]); });
                CommonViewHelper.SetImageGray(self.Root(), go, !self.CanOpen(dic[i]));

                // alphaHitTestMinimumThreshold 属性用于指定 Image 组件在进行 alpha 值命中测试时的透明度阈值。
                // 默认情况下，该属性值为 0，表示所有不透明像素都可以通过 alpha 值命中测试。
                // 如果将该属性设置为大于 0 的值，则只有当图像中的像素透明度大于等于该阈值时，该像素才会被视为不透明像素，并且图像才会通过 alpha 值命中测试。
                go.GetComponent<Image>().alphaHitTestMinimumThreshold = 0.5f;

                self.ResetLevelsInfo( i1, dic[i1] );
            }

            self.View.E_NanDu_1_ButtonButton.AddListener(() => { self.OnNanDu_Button(1); });
            self.View.E_NanDu_2_ButtonButton.AddListener(() => { self.OnNanDu_Button(2); });
            self.View.E_NanDu_3_ButtonButton.AddListener(() => { self.OnNanDu_Button(3); });

            self.View.E_CloseButton.AddListener(() => { self.Root().GetComponent<UIComponent>().CloseWindow(WindowID.WindowID_DungeonMap); });
            self.View.E_LevelReturnButton.AddListener(self.ReEnlarge);
            self.View.E_EnterMapButton.AddListenerAsync(self.OnEnterMapButtonClick);
            self.View.E_BossRefreshButton.AddListener(() =>
            {
                self.View.E_BossRefreshButton.gameObject.SetActive(false);
                self.View.E_BossRefreshCloseButton.gameObject.SetActive(true);
                self.View.E_DungeonMapLevelItemsLoopVerticalScrollRect.gameObject.SetActive(true);
                self.CurrentMap.gameObject.SetActive(false);
            });
            self.View.E_BossRefreshCloseButton.AddListener(self.OnBoosRefreshClose);
            self.View.E_DungeonMapLevelItemsLoopVerticalScrollRect.AddItemRefreshListener(self.OnDungeonMapLevelItemsRefresh);
            // self.View.E_MapPanelDiButton.AddListener(() =>
            // {
            //     UIComponent uiComponent = self.Root().GetComponent<UIComponent>();
            //     uiComponent.CloseWindow(WindowID.WindowID_DungeonMap);
            // });
            //
            self.View.E_RefreshTimeText.text = string.Empty;
            self.View.EG_LevelPanelRectTransform.gameObject.SetActive(false);
            self.OnBoosRefresh().Coroutine();
            self.Root().GetComponent<UIComponent>().HideWindow(WindowID.WindowID_Main);
        }

        public static void ShowWindow(this DlgDungeonMap self, Entity contextData = null)
        {
            self.PlayOpenCloud();
            self.StartMoveCloud();
            self.ShowGuide().Coroutine();
        }

        #region 飘云

        /// <summary>
        /// EG_CloundSetMove 下的云作为模板，随机生成云朝一个方向飘
        /// </summary>
        private static void StartMoveCloud(this DlgDungeonMap self)
        {
            RectTransform root = self.View.EG_CloundSetMoveRectTransform;
            if (root == null)
            {
                return;
            }

            if (self.MoveCloudTemplates == null)
            {
                self.MoveCloudTemplates = new List<RectTransform>();
                for (int i = 0; i < root.childCount; i++)
                {
                    RectTransform child = root.GetChild(i) as RectTransform;
                    if (child.GetComponent<Image>() == null)
                    {
                        continue;
                    }

                    child.gameObject.SetActive(false);
                    self.MoveCloudTemplates.Add(child);
                }
            }

            if (self.MoveCloudTemplates.Count == 0)
            {
                return;
            }

            // 重新打开时清掉上一次的云
            for (int i = self.MoveCloudActives.Count - 1; i >= 0; i--)
            {
                self.RecycleMoveCloud(self.MoveCloudActives[i]);
            }

            // 先在屏幕内随机铺几朵，避免刚打开时空荡荡
            for (int i = 0; i < self.MoveCloudPrewarmCount; i++)
            {
                self.SpawnMoveCloud(true);
            }

            self.MoveCloudVersion++;
            self.MoveCloudLoop(self.MoveCloudVersion).Coroutine();
        }

        private static async ETTask MoveCloudLoop(this DlgDungeonMap self, int version)
        {
            long instanceId = self.InstanceId;
            TimerComponent timerComponent = self.Root().GetComponent<TimerComponent>();
            while (true)
            {
                await timerComponent.WaitAsync(RandomHelper.RandomNumber(self.MoveCloudMinInterval, self.MoveCloudMaxInterval));
                if (instanceId != self.InstanceId || version != self.MoveCloudVersion)
                {
                    return;
                }

                if (self.View.uiTransform == null || !self.View.uiTransform.gameObject.activeInHierarchy)
                {
                    continue;
                }

                self.SpawnMoveCloud(false);
            }
        }

        private static void SpawnMoveCloud(this DlgDungeonMap self, bool prewarm)
        {
            if (self.MoveCloudActives.Count >= self.MoveCloudMaxCount)
            {
                return;
            }

            RectTransform root = self.View.EG_CloundSetMoveRectTransform;
            Rect area = self.View.EG_MapPanelRectTransform.rect;
            RectTransform template = self.MoveCloudTemplates[RandomHelper.RandomNumber(0, self.MoveCloudTemplates.Count)];

            RectTransform cloud;
            if (self.MoveCloudPool.Count > 0)
            {
                cloud = self.MoveCloudPool[self.MoveCloudPool.Count - 1];
                self.MoveCloudPool.RemoveAt(self.MoveCloudPool.Count - 1);
            }
            else
            {
                cloud = UnityEngine.Object.Instantiate(template.gameObject, root).transform as RectTransform;
            }

            Image templateImage = template.GetComponent<Image>();
            Image image = cloud.GetComponent<Image>();
            image.sprite = templateImage.sprite;
            image.raycastTarget = false;
            cloud.sizeDelta = template.sizeDelta;
            cloud.anchorMin = template.anchorMin;
            cloud.anchorMax = template.anchorMax;
            cloud.pivot = template.pivot;

            // depth 0~1：越大表示越近，云越大、越不透明、飘得越快，形成层次感
            float depth = RandomHelper.RandFloat01();
            float scale = template.localScale.y * Mathf.Lerp(0.6f, 1.25f, depth);
            float flip = RandomHelper.RandomBool() ? 1f : -1f;
            cloud.localScale = new Vector3(scale * flip, scale, 1f);

            float alpha = Mathf.Lerp(0.45f, 0.95f, depth);
            float speed = Mathf.Lerp(self.MoveCloudMinSpeed, self.MoveCloudMaxSpeed, depth) * RandomHelper.RandomNumberFloat(0.85f, 1.15f);

            float halfWidth = area.width * 0.5f;
            float halfHeight = area.height * 0.5f;
            float cloudHalfWidth = cloud.sizeDelta.x * scale * 0.5f;
            float dir = self.MoveCloudDirection >= 0 ? 1f : -1f;

            float endX = dir * (halfWidth + cloudHalfWidth);
            float startX = prewarm ? RandomHelper.RandomNumberFloat(-halfWidth, halfWidth) : -endX;
            float y = self.GetMoveCloudY(halfHeight * 0.85f);
            float duration = Mathf.Abs(endX - startX) / speed;

            cloud.anchoredPosition = new Vector2(startX, y);
            cloud.gameObject.SetActive(true);

            // 远（小）的在后面，近（大）的在前面
            self.MoveCloudActives.Add(cloud);
            self.MoveCloudActives.Sort((a, b) => a.localScale.y.CompareTo(b.localScale.y));
            for (int i = 0; i < self.MoveCloudActives.Count; i++)
            {
                self.MoveCloudActives[i].SetAsLastSibling();
            }

            // 水平匀速飘动
            cloud.DOAnchorPosX(endX, duration).SetEase(Ease.Linear).onComplete = () => { self.RecycleMoveCloud(cloud); };
            // 上下缓慢起伏
            float floatHeight = RandomHelper.RandomNumberFloat(8f, 20f);
            cloud.DOAnchorPosY(y + floatHeight, RandomHelper.RandomNumberFloat(3f, 5f)).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);

            // 淡入 / 淡出
            Color color = image.color;
            color.a = prewarm ? alpha : 0f;
            image.color = color;
            if (!prewarm)
            {
                image.DOFade(alpha, Mathf.Min(3f, duration * 0.3f)).SetEase(Ease.OutSine);
            }

            float fadeOutTime = Mathf.Min(3f, duration * 0.3f);
            image.DOFade(0f, fadeOutTime).SetDelay(duration - fadeOutTime).SetEase(Ease.InSine);
        }

        /// <summary>
        /// 把高度分成若干条航道，优先选当前云最少的航道，避免云都挤在上半或下半
        /// </summary>
        private static float GetMoveCloudY(this DlgDungeonMap self, float halfRange)
        {
            int laneCount = Mathf.Max(1, self.MoveCloudLaneCount);
            float laneHeight = halfRange * 2f / laneCount;

            int[] counts = new int[laneCount];
            foreach (RectTransform active in self.MoveCloudActives)
            {
                int lane = Mathf.FloorToInt((active.anchoredPosition.y + halfRange) / laneHeight);
                if (lane >= 0 && lane < laneCount)
                {
                    counts[lane]++;
                }
            }

            int min = int.MaxValue;
            for (int i = 0; i < laneCount; i++)
            {
                min = Mathf.Min(min, counts[i]);
            }

            List<int> candidates = new();
            for (int i = 0; i < laneCount; i++)
            {
                if (counts[i] == min)
                {
                    candidates.Add(i);
                }
            }

            int selectLane = candidates[RandomHelper.RandomNumber(0, candidates.Count)];
            float laneBottom = -halfRange + selectLane * laneHeight;
            return RandomHelper.RandomNumberFloat(laneBottom, laneBottom + laneHeight);
        }

        private static void RecycleMoveCloud(this DlgDungeonMap self, RectTransform cloud)
        {
            if (cloud == null)
            {
                return;
            }

            cloud.DOKill();
            cloud.GetComponent<Image>().DOKill();
            cloud.gameObject.SetActive(false);
            self.MoveCloudActives.Remove(cloud);
            if (!self.MoveCloudPool.Contains(cloud))
            {
                self.MoveCloudPool.Add(cloud);
            }
        }

        private static void StopMoveCloud(this DlgDungeonMap self)
        {
            self.MoveCloudVersion++;
            for (int i = self.MoveCloudActives.Count - 1; i >= 0; i--)
            {
                self.RecycleMoveCloud(self.MoveCloudActives[i]);
            }
        }

        #endregion

        /// <summary>
        /// 打开界面时的开云效果：EG_OpenClound 下第一张云往左移、第二张云往右移，同时淡出
        /// </summary>
        private static void PlayOpenCloud(this DlgDungeonMap self)
        {
            RectTransform cloudRoot = self.View.EG_OpenCloundRectTransform;
            if (cloudRoot == null || cloudRoot.childCount < 2)
            {
                return;
            }

            if (self.CloudStartPositions == null)
            {
                self.CloudStartPositions = new Vector2[cloudRoot.childCount];
                for (int i = 0; i < cloudRoot.childCount; i++)
                {
                    RectTransform child = cloudRoot.GetChild(i) as RectTransform;
                    self.CloudStartPositions[i] = child.anchoredPosition;
                }
            }

            cloudRoot.gameObject.SetActive(true);

            int finished = 0;
            for (int i = 0; i < 2; i++)
            {
                RectTransform child = cloudRoot.GetChild(i) as RectTransform;
                child.DOKill();
                child.anchoredPosition = self.CloudStartPositions[i];

                Image image = child.GetComponent<Image>();
                if (image != null)
                {
                    image.DOKill();
                    Color color = image.color;
                    color.a = 1f;
                    image.color = color;
                    image.DOFade(0f, self.CloudDuration).SetEase(Ease.InQuad);
                }

                // 第一张往左，第二张往右
                float dir = i == 0 ? -1f : 1f;
                child.DOAnchorPosX(self.CloudStartPositions[i].x + dir * self.CloudMoveDistance, self.CloudDuration)
                        .SetEase(Ease.InOutQuad)
                        .onComplete = () =>
                {
                    if (++finished >= 2)
                    {
                        cloudRoot.gameObject.SetActive(false);
                    }
                };
            }
        }

        private static void KillOpenCloud(this DlgDungeonMap self)
        {
            RectTransform cloudRoot = self.View.EG_OpenCloundRectTransform;
            if (cloudRoot == null)
            {
                return;
            }

            for (int i = 0; i < cloudRoot.childCount; i++)
            {
                Transform child = cloudRoot.GetChild(i);
                child.DOKill();
                Image image = child.GetComponent<Image>();
                if (image != null)
                {
                    image.DOKill();
                }
            }
        }

        public static void BeforeUnload(this DlgDungeonMap self)
        {
            self.KillOpenCloud();
            self.StopMoveCloud();
            self.View.EG_MapPanelRectTransform.DOKill();
            self.Root().GetComponent<TimerComponent>().Remove(ref self.Timer);
            self.Root().GetComponent<UIComponent>().ShowWindow(WindowID.WindowID_Main);
        }

        public static async ETTask ShowGuide(this DlgDungeonMap self)
        {
            await self.Root().GetComponent<TimerComponent>().WaitAsync(10);
            self.Root().GetComponent<GuideComponent>().OnTrigger(GuideTriggerType.OpenUI, "UIDungeonMap");
        }
        
        private static async ETTask OnBoosRefresh(this DlgDungeonMap self)
        {
            await UserInfoNetHelper.RequestUserInfoInit(self.Root());

            var bossRevivesTime = self.Root().GetComponent<UserInfoComponentC>().UserInfo.MonsterRevives;

            bossRevivesTime.Sort((s1, s2) => long.Parse(s1.Value).CompareTo(long.Parse(s2.Value)));
            self.ShowBoosRefreshTime.Clear();
            self.ShowBoosRefreshTime.AddRange(bossRevivesTime);

            self.AddUIScrollItems(ref self.ScrollItemDungeonMapLevelItems, self.ShowBoosRefreshTime.Count);
            self.View.E_DungeonMapLevelItemsLoopVerticalScrollRect.SetVisible(true, self.ShowBoosRefreshTime.Count);

            if (self.ShowBoosRefreshTime.Count > 0)
            {
                self.Timer = self.Root().GetComponent<TimerComponent>().NewRepeatedTimer(1000, TimerInvokeType.DungeonMapTimer, self);
            }
        }

        public static void UpdateBossRefreshTimer(this DlgDungeonMap self)
        {
            long time = long.Parse(self.ShowBoosRefreshTime[0].Value);
            if (time > TimeHelper.ServerNow())
            {
                time -= TimeHelper.ServerNow();
                time /= 1000;
                int hour = (int)time / 3600;
                int min = (int)((time - (hour * 3600)) / 60);
                int sec = (int)(time - (hour * 3600) - (min * 60));
                using (zstring.Block())
                {
                    self.View.E_RefreshTimeText.text = zstring.Format("最近领主刷新：{0}时{1}分", hour, min);
                }
            }
            else
            {
                self.View.E_RefreshTimeText.text = "最近领主刷新：已刷新";
            }

            if (self.ScrollItemDungeonMapLevelItems != null)
            {
                foreach (Scroll_Item_DungeonMapLevelItem item in self.ScrollItemDungeonMapLevelItems.Values)
                {
                    if (item.uiTransform == null)
                    {
                        continue;
                    }

                    item.RefreshTime();
                }
            }
        }

        private static void OnDungeonMapLevelItemsRefresh(this DlgDungeonMap self, Transform transform, int index)
        {
            foreach (Scroll_Item_DungeonMapLevelItem item in self.ScrollItemDungeonMapLevelItems.Values)
            {
                if (item.uiTransform == transform)
                {
                    item.uiTransform = null;
                }
            }
            
            Scroll_Item_DungeonMapLevelItem scrollItemDungeonMapLevelItem = self.ScrollItemDungeonMapLevelItems[index].BindTrans(transform);
            scrollItemDungeonMapLevelItem.Refresh(self.ShowBoosRefreshTime[index].KeyId, long.Parse(self.ShowBoosRefreshTime[index].Value));
        }

        private static void OnBoosRefreshClose(this DlgDungeonMap self)
        {
            self.View.E_BossRefreshButton.gameObject.SetActive(true);
            self.View.E_BossRefreshCloseButton.gameObject.SetActive(false);
            self.View.E_DungeonMapLevelItemsLoopVerticalScrollRect.gameObject.SetActive(false);
            self.CurrentMap.gameObject.SetActive(true);
        }

        private static bool CanOpen(this DlgDungeonMap self, int chapterId)
        {
            if (chapterId == 9)
            {
                return true;
            }

            if (!DungeonSectionConfigCategory.Instance.Contain(chapterId))
            {
                return false;
            }

            int selfLv = self.Root().GetComponent<UserInfoComponentC>().UserInfo.Lv;

            int level = 100;
            int[] chapters = DungeonSectionConfigCategory.Instance.Get(chapterId).RandomArea;
            for (int i = 0; i < chapters.Length; i++)
            {
                DungeonConfig dungeonConfig = DungeonConfigCategory.Instance.Get(chapters[i]);
                if (dungeonConfig.EnterLv < level)
                {
                    level = dungeonConfig.EnterLv;
                }
            }

            return selfLv >= level;
        }

        private static void EnableBtns(this DlgDungeonMap self, bool enable)
        {
            foreach (GameObject go in self.MapGameObjects)
            {
                go.GetComponent<Button>().enabled = enable;
            }
        }

        private static void SetTitle(this DlgDungeonMap self, bool enable)
        {
            foreach (GameObject go in self.MapGameObjects)
            {
                go.transform.Find("Title")?.gameObject.SetActive(enable);
            }
        }

        private static void ResetLevelsInfo(this DlgDungeonMap self , int map, int chapterId)
        {
            if (map == 0) //返回天空之城
            {
                return;
            }
            GameObject currentMap = self.MapGameObjects[map];
            Transform transform = currentMap.transform.Find("Levels");
            if (transform == null)
            {
                return;
            }
            GameObject Levels = transform.gameObject;
            Levels.SetActive(false);
            //DungeonSectionConfigCategory.Instance.Get(chapterId);
        }
        
        private static void Enlarge(this DlgDungeonMap self, int map, int chapterId)
        {
            if (map == 0)  //返回天空之城
            {
                PopupTipHelp.OpenPopupTip(self.Root(), "系统提示", "是否返回主城出生点？", () =>
                {
                    EnterMapHelper.RequestTransfer( self.Root(), MapTypeEnum.MainCityScene, GlobalValueConfigCategory.Instance.MainCityID, 0, "0"  ).Coroutine();
                
                    UIComponent uiComponent = self.Root().GetComponent<UIComponent>();
                    uiComponent.CloseWindow(WindowID.WindowID_DungeonMap);

                }, null).Coroutine();
                return;
            }

            if (!self.CanOpen(chapterId))
            {
                FlyTipComponent.Instance.ShowFlyTip("未开启");
                return;
            }


            self.ChapterId = chapterId;
            self.EnableBtns(false);

            self.CurrentMap = self.MapGameObjects[map];
            self.OriginalIndex = self.CurrentMap.transform.GetSiblingIndex();
            RectTransform rectTransform = self.View.EG_MapPanelRectTransform;
            RectTransform buttonRectTransform = self.CurrentMap.GetComponent<RectTransform>();
            // 记录地图原始缩放和位置，返回时还原（各地图在预制体里的缩放不一定相同，不能写死）
            self.OriginalScale = buttonRectTransform.localScale;
            // 地图上的浮动动画每帧会写 anchoredPosition，换父节点后会把地图拉到错误位置，放大期间先停掉
            self.SetMapFloatAnim(self.CurrentMap, false);
            self.OriginalAnchoredPosition = buttonRectTransform.anchoredPosition;

            DungeonSectionConfig dungeonSectionConfig = DungeonSectionConfigCategory.Instance.Get(chapterId);
            
            float ScaleFactor = (float)dungeonSectionConfig.Size[0] / 0.32f;
            Vector3 targetScale = Vector3.one * ScaleFactor;
            
            rectTransform.DOScale(targetScale, self.Duration).SetEase(Ease.Linear);

            Vector3 buttonLocalPosition = self.View.uiTransform.InverseTransformPoint(buttonRectTransform.position);
            Vector3 targetPosition = rectTransform.localPosition - buttonLocalPosition;
            targetPosition *= ScaleFactor;
            
            targetPosition.x += dungeonSectionConfig.Offset[0];
            targetPosition.y += dungeonSectionConfig.Offset[1];
            
            self.View.E_MapPanelDiButtonButton.gameObject.SetActive(false);
            rectTransform.DOLocalMove(targetPosition, self.Duration).SetEase(Ease.Linear).onComplete = () =>
            {
                UserInfo userInfo = self.Root().GetComponent<UserInfoComponentC>().UserInfo;
                
                List<KeyValuePair> bossRevivesTime = self.Root().GetComponent<UserInfoComponentC>().UserInfo.MonsterRevives;
                self.SetTitle(false);
                
                List<Transform> levels = new();
                for (int i = 0; i < dungeonSectionConfig.RandomArea.Length; i++)
                {
                    Transform transform = self.CurrentMap.transform.Find("Levels/Level_" + i);
                    if (transform != null)
                    {
                        levels.Add(transform);
                    }
                    else
                    {
                        Log.Error($"地图图片上没有添加关卡 Levels/Level_{i}");
                        return;
                    }
                }

                for (int i = 0; i < dungeonSectionConfig.RandomArea.Length; i++)
                {
                    DungeonConfig dungeonConfig = DungeonConfigCategory.Instance.Get(dungeonSectionConfig.RandomArea[i]);

                    List<int> bossIds = SceneConfigHelper.GetLocalDungeonMonsters(dungeonConfig.Id);
                    for (int j = bossIds.Count - 1; j >= 0; j--)
                    {
                        MonsterConfig monsterConfig = MonsterConfigCategory.Instance.Get(bossIds[j]);
                        if (monsterConfig.MonsterType != MonsterTypeEnum.Boss)
                        {
                            bossIds.RemoveAt(j);
                        }
                    }

                    Transform level = levels[i].transform;
                    level.Find("Text").GetComponent<Text>().text = dungeonConfig.ChapterName;

                    if (userInfo.Lv < dungeonConfig.EnterLv)
                    {
                        // 等级不足 灰色 不可选择
                        level.GetComponent<Image>().color = self.View.E_Type0Image.color;
                        for (int j = 0; j < level.childCount; j++)
                        {
                            Image image = level.GetChild(j).GetComponent<Image>();
                            if (image != null)
                            {
                                image.color = self.View.E_Type0Image.color;
                            }
                        }
                        levels[i].GetComponent<Button>().AddListener(() => { FlyTipComponent.Instance.ShowFlyTip("等级不足"); });
                    }
                    else
                    {
                        int i1 = i;
                        levels[i].GetComponent<Button>().AddListener(() =>
                        {
                            // 选择关卡
                            self.OnSelect(dungeonConfig.Id, levels[i1], level.Find("SelectPosition"));
                        });

                        bool bossRevive = true;
                        long nowTime = TimeHelper.ServerNow();
                        foreach (int bossId in bossIds)
                        {
                            foreach (KeyValuePair pair in bossRevivesTime)
                            {
                                if (pair.KeyId == bossId && long.Parse(pair.Value) > nowTime)
                                {
                                    bossRevive = false;
                                    break;
                                }
                            }
                        }

                        self.View.E_Type2Image.gameObject.SetActive(bossRevive);
                        if (bossRevive)
                        {
                            // boss刷新 绿色 可以选择
                            level.GetComponent<Image>().color = self.View.E_Type2Image.color;
                            for (int j = 0; j < level.childCount; j++)
                            {
                                Image image = level.GetChild(j).GetComponent<Image>();
                                if (image != null)
                                {
                                    image.color = Color.white;
                                }
                            }
                        }
                        else
                        {
                            bool compele = true;
                            foreach (int bossId in bossIds)
                            {
                                bool contain = false;
                                foreach (KeyValuePair pair in bossRevivesTime)
                                {
                                    if (pair.KeyId == bossId)
                                    {
                                        contain = true;
                                        break;
                                    }
                                }

                                if (!contain)
                                {
                                    compele = false;
                                    break;
                                }
                            }

                            if (compele)
                            {
                                // 已通关 黄色 可以选择
                                level.GetComponent<Image>().color = self.View.E_Type1Image.color;
                                for (int j = 0; j < level.childCount; j++)
                                {
                                    Image image = level.GetChild(j).GetComponent<Image>();
                                    if (image != null)
                                    {
                                        image.color = Color.white;
                                    }
                                }
                            }
                            else
                            {
                                // 未通关 灰色 可以选择
                                level.GetComponent<Image>().color = self.View.E_Type0Image.color;
                                for (int j = 0; j < level.childCount; j++)
                                {
                                    Image image = level.GetChild(j).GetComponent<Image>();
                                    if (image != null)
                                    {
                                        image.color = self.View.E_Type0Image.color;
                                    }
                                }
                            }
                        }
                    }
                }
                
                // 默认选第一个
                self.OnSelect(dungeonSectionConfig.RandomArea[0], levels[0], levels[0].Find("SelectPosition"));
                self.CurrentMap.transform.SetParent(self.View.E_BlackBGImage.transform);
                self.CurrentMap.transform.Find("Levels").gameObject.SetActive(true);

                UserInfo userinfo = self.Root().GetComponent<UserInfoComponentC>().UserInfo;
                self.OnNanDu_Button(PlayerPrefsHelp.GetChapterDifficulty(string.Format("{0}{1}", userinfo.UserId, self.ChapterId)));
                
                self.View.EG_MapPanelRectTransform.gameObject.SetActive(false);
                self.View.EG_LevelPanelRectTransform.gameObject.SetActive(true);
                self.View.E_CloseButton.gameObject.SetActive(false);
                self.View.E_BossRefreshButton.gameObject.SetActive(true);
                self.View.E_BossRefreshCloseButton.gameObject.SetActive(false);
                self.View.E_DungeonMapLevelItemsLoopVerticalScrollRect.gameObject.SetActive(false);
                
                self.ShowGuide().Coroutine();
            };
        }

        private static void OnSelect(this DlgDungeonMap self, int dungeonConfigId, Transform transform, Transform parent_1)
        {
            self.LevelId = dungeonConfigId;
            self.ShowSelect(transform, parent_1);

            DungeonConfig dungeonConfig = DungeonConfigCategory.Instance.Get(dungeonConfigId);
            self.View.E_LevelNameText.text = dungeonConfig.ChapterName;
            self.View.E_LevelDesText.text = dungeonConfig.ChapterDes;
            
            self.View.E_EnterLevelText.text = string.Format("进入等级：{0}", dungeonConfig.EnterLv);

        }

        private static void ShowSelect(this DlgDungeonMap self, Transform transform, Transform parent_1)
        {
            self.View.E_SelectImage.gameObject.SetActive(true);
            RectTransform rectTransform = self.View.EG_LevelPanelRectTransform;
            Vector3 position = rectTransform.InverseTransformPoint(transform.position);
            position.y += 40;

            self.View.EG_SelectEffectRectTransform.gameObject.SetActive(false);
            self.View.EG_SelectEffectRectTransform.gameObject.SetActive(true);
            CommonViewHelper.SetParent(self.View.E_SelectImage.gameObject, parent_1.gameObject);
            CommonViewHelper.SetParent(self.View.EG_SelectEffectRectTransform.gameObject, transform.gameObject);
            //self.View.E_SelectImage.GetComponent<RectTransform>().localPosition = position;
        }

        private static void SetMapFloatAnim(this DlgDungeonMap self, GameObject map, bool enable)
        {
            DoTweeningMove move = map.GetComponent<DoTweeningMove>();
            if (move != null)
            {
                move.enabled = enable;
            }
        }

        public static void ReEnlarge(this DlgDungeonMap self)
        {
            RectTransform rectTransform = self.View.EG_MapPanelRectTransform;
            rectTransform.DOScale(Vector3.one, self.Duration).SetEase(Ease.Linear);
           
            self.CurrentMap.gameObject.SetActive(true);
            self.View.E_SelectImage.gameObject.SetActive(false);
            self.View.EG_LevelPanelRectTransform.gameObject.SetActive(false);
            self.View.E_CloseButton.gameObject.SetActive(true);
            self.View.EG_MapPanelRectTransform.gameObject.SetActive(true);
            self.CurrentMap.transform.SetParent(self.View.EG_MapPanelRectTransform, false);
            RectTransform mapRectTransform = self.CurrentMap.GetComponent<RectTransform>();
            mapRectTransform.localScale = self.OriginalScale;
            mapRectTransform.anchoredPosition = self.OriginalAnchoredPosition;
            self.SetMapFloatAnim(self.CurrentMap, true);
            self.CurrentMap.transform.SetSiblingIndex(self.OriginalIndex);
            self.SetTitle(true);
            self.CurrentMap.transform.Find("Levels").gameObject.SetActive(false);

            rectTransform.DOLocalMove(Vector3.zero, self.Duration).SetEase(Ease.Linear).onComplete = () =>
            {
                self.View.E_MapPanelDiButtonButton.gameObject.SetActive(true);
                self.EnableBtns(true);
            };
        }

        private static void OnNanDu_Button(this DlgDungeonMap self, int diff)
        {
            int openLv = DungeonSectionConfigCategory.Instance.Get(self.ChapterId).OpenLevel[diff - 1];
            UserInfo userInfo = self.Root().GetComponent<UserInfoComponentC>().UserInfo;
            if (userInfo.Lv < openLv)
            {
                self.Difficulty = 1;
                using (zstring.Block())
                {
                    FlyTipComponent.Instance.ShowFlyTip(zstring.Format("{0}级开启", openLv));
                }

                return;
            }

            self.Difficulty = diff;
            self.View.E_NanDu_1_SelectImage.gameObject.SetActive(diff == 1);
            self.View.E_NanDu_2_SelectImage.gameObject.SetActive(diff == 2);
            self.View.E_NanDu_3_SelectImage.gameObject.SetActive(diff == 3);

            switch (diff)
            {
                case 1:
                    self.View.E_NanDuTipText.text = "适合刚进入的探险者";
                    self.View.E_AdditionText.text = "正常爆率";
                    break;
                case 2:
                    self.View.E_NanDuTipText.text = "适合经常冒险";
                    self.View.E_AdditionText.text = "爆率提升20%";
                    break;
                case 3:
                    self.View.E_NanDuTipText.text = "不容一丝懈怠爆率提升50%";
                    self.View.E_AdditionText.text = "爆率提升50%";
                    break;
            }

            UserInfo userinfo = self.Root().GetComponent<UserInfoComponentC>().UserInfo;
            PlayerPrefsHelp.SetChapterDifficulty(string.Format("{0}{1}", userinfo.UserId, self.ChapterId), diff);
        }

        public static async ETTask OnEnterMapButtonClick(this DlgDungeonMap self)
        {
            // using (zstring.Block())
            // {
            //     FlyTipComponent.Instance.ShowFlyTip(zstring.Format("请求传送 副本Id:{0} 副本难度：{1}", self.LevelId, self.Difficulty));
            // }

            int errorCode = await EnterMapHelper.RequestTransfer(self.Root(), MapTypeEnum.LocalDungeon, self.LevelId, self.Difficulty);

            if (errorCode != ErrorCode.ERR_Success)
            {
                HintHelp.ShowErrorHint(self.Root(), errorCode);
                return;
            }

            UIComponent uiComponent = self.Root().GetComponent<UIComponent>();
            uiComponent.CloseWindow(WindowID.WindowID_DungeonMap);
        }
    }
}