using UnityEngine;

namespace ET.Client
{
    [FriendOf(typeof(ES_EquipTips))]
    [FriendOf(typeof(ES_ItemAppraisalTips))]
    [FriendOf(typeof(DlgEquipDuiBiTips))]
    public static class DlgEquipDuiBiTipsSystem
    {
        private const string EquipTipsPrefabPath = "Assets/Bundles/UI/Common/ES_EquipTips.prefab";
        private const string AppraisalTipsPrefabPath = "Assets/Bundles/UI/Common/ES_ItemAppraisalTips.prefab";

        public static void RegisterUIEvent(this DlgEquipDuiBiTips self)
        {
            self.View.E_CloseButton.AddListener(self.OnCloseButton);
        }

        public static void ShowWindow(this DlgEquipDuiBiTips self, Entity contextData = null)
        {
        }

        private static void OnCloseButton(this DlgEquipDuiBiTips self)
        {
            self.Root().GetComponent<UIComponent>().CloseWindow(WindowID.WindowID_EquipDuiBiTips);
        }

        public static void UpdateTips(this DlgEquipDuiBiTips self, ShowItemTips args, ItemInfo equippedItem, int width,
        Vector2 singleTipPosition)
        {
            if (args.BagInfo == null)
            {
                self.OnCloseButton();
                return;
            }

            bool compare = equippedItem != null;
            bool needsAppraisal = args.BagInfo.IfJianDing;
            ResourcesLoaderComponent loader = self.Root().GetComponent<ResourcesLoaderComponent>();

            string path = needsAppraisal ? AppraisalTipsPrefabPath : EquipTipsPrefabPath;
            GameObject selectedPrefab = LoadTipPrefab(loader, path);
            GameObject equippedPrefab = selectedPrefab;
            if (selectedPrefab != null && compare && needsAppraisal)
            {
                equippedPrefab = LoadTipPrefab(loader, EquipTipsPrefabPath);
            }

            if (selectedPrefab == null || equippedPrefab == null)
            {
                self.OnCloseButton();
                return;
            }

            DestroyTip(self.FirstTip);
            DestroyTip(self.SecondTip);
            self.FirstTip = null;
            self.SecondTip = null;

            RectTransform firstSlot = self.View.EG_Tips1RectTransform;
            if (!compare)
            {
                self.FirstTip = self.CreateSelectedTip(firstSlot, selectedPrefab, args, needsAppraisal).Tip;
                firstSlot.anchoredPosition = singleTipPosition;
                return;
            }

            (Entity firstTip, float firstHeight) = self.CreateEquipTip(firstSlot, equippedPrefab, equippedItem, ItemOperateEnum.None, args);
            self.FirstTip = firstTip;
            (Entity secondTip, float secondHeight) = self.CreateSelectedTip(self.View.EG_Tips2RectTransform, selectedPrefab, args, needsAppraisal);
            self.SecondTip = secondTip;
            self.PositionComparisonTips(args, width, firstHeight, secondHeight);
        }

        private static GameObject LoadTipPrefab(ResourcesLoaderComponent loader, string path)
        {
            GameObject prefab = loader.LoadAssetSync<GameObject>(path);
            if (prefab == null)
            {
                loader.UnLoadAsset(path);
                Log.Error($"装备提示预制体加载失败：{path}");
            }

            return prefab;
        }

        private static (Entity Tip, float Height) CreateSelectedTip(this DlgEquipDuiBiTips self, RectTransform parent, GameObject prefab,
        ShowItemTips args, bool needsAppraisal)
        {
            if (!needsAppraisal)
            {
                return self.CreateEquipTip(parent, prefab, args.BagInfo, args.ItemOperateEnum, args);
            }

            GameObject go = UnityEngine.Object.Instantiate(prefab, parent, false);
            ES_ItemAppraisalTips tip = self.View.AddChild<ES_ItemAppraisalTips, Transform>(go.transform);
            float height = tip.E_BackImage.rectTransform.sizeDelta.y;
            tip.RefreshInfo(args.BagInfo, args.ItemOperateEnum, args.CurrentHouse);
            return (tip, height);
        }

        private static (Entity Tip, float Height) CreateEquipTip(this DlgEquipDuiBiTips self, RectTransform parent, GameObject prefab,
        ItemInfo item, ItemOperateEnum operation, ShowItemTips args)
        {
            GameObject go = UnityEngine.Object.Instantiate(prefab, parent, false);
            ES_EquipTips tip = self.View.AddChild<ES_EquipTips, Transform>(go.transform);
            float height = tip.E_BackImage.rectTransform.sizeDelta.y;
            tip.RefreshInfo(item, operation, args.CurrentHouse, 0, args.EquipList);
            return (tip, height);
        }

        private static void DestroyTip(Entity tip)
        {
            Transform transform = tip switch
            {
                ES_EquipTips equipTip => equipTip.uiTransform,
                ES_ItemAppraisalTips appraisalTip => appraisalTip.uiTransform,
                _ => null,
            };
            if (transform != null)
            {
                GameObject go = transform.gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }

            tip?.Dispose();
        }

        private static void PositionComparisonTips(this DlgEquipDuiBiTips self, ShowItemTips args, int width, float firstHeight, float secondHeight)
        {
            GlobalComponent globalComponent = self.Root().GetComponent<GlobalComponent>();
            RectTransform canvas = globalComponent.NormalRoot.GetComponent<RectTransform>();
            Camera uiCamera = globalComponent.UICamera.GetComponent<Camera>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, new Vector2(args.InputPoint.x, args.InputPoint.y), uiCamera,
                out Vector2 point);

            int halfWidth = width / 2;
            float firstX;
            float secondX;
            if (point.x <= 0)
            {
                firstX = point.x + halfWidth - 50f;
                secondX = firstX + (firstHeight > secondHeight ? width + 50 : width);
            }
            else
            {
                secondX = point.x - halfWidth;
                firstX = secondX - (20 + width) - 30f;
            }

            float firstY = Mathf.Max(0f, (secondHeight - firstHeight) * 0.5f);
            float secondY = Mathf.Max(0f, (firstHeight - secondHeight) * 0.5f);
            self.View.EG_Tips1RectTransform.anchoredPosition = new Vector2(firstX, firstY);
            self.View.EG_Tips2RectTransform.anchoredPosition = new Vector2(secondX, secondY);
        }
    }
}
