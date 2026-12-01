using UnityEngine;

namespace ET.Client
{
    [Event(SceneType.Demo)]
    public class ShowItemTips_CreateItemTips : AEvent<Scene, ShowItemTips>
    {
        protected override async ETTask Run(Scene root, ShowItemTips args)
        {
            int itemWidth = 462;
            ItemConfig itemConfig = ItemConfigCategory.Instance.Get(args.BagInfo.ItemID);
            if (args.ItemOperateEnum == ItemOperateEnum.XiangQianBag)
            {
                if (itemConfig.ItemType == (int)ItemTypeEnum.PetHeXin)
                {
                    return;
                }

                if (args.BagInfo.IfJianDing)
                {
                    return;
                }
            }

            if (args.ItemOperateEnum == ItemOperateEnum.Juese)
            {
                DlgRole dlgRole = root.GetComponent<UIComponent>().GetDlgLogic<DlgRole>();
                if (dlgRole != null && dlgRole.OnClickXiangQianItem(args.BagInfo))
                {
                    return;
                }
            }

            if (args.ItemOperateEnum == ItemOperateEnum.XiangQianBag
                && itemConfig.ItemType == (int)ItemTypeEnum.Equipment)
            {
                DlgRole dlgRole = root.GetComponent<UIComponent>().GetDlgLogic<DlgRole>();
                if (dlgRole != null && dlgRole.OnClickXiangQianItem(args.BagInfo))
                {
                    return;
                }

                return;
            }

            if (itemConfig.ItemType == (int)ItemTypeEnum.Equipment)
            {
                ItemInfo equippedItem = null;
                if (itemConfig.EquipType != 301 &&
                    args.ItemOperateEnum is ItemOperateEnum.Bag or ItemOperateEnum.PaiMaiBuy or ItemOperateEnum.PetEquipBag)
                {
                    equippedItem = root.GetComponent<BagComponentC>().GetEquipBySubType(ItemLocType.ItemLocEquip, itemConfig.ItemSubType);
                }

                UIComponent uiComponent = root.GetComponent<UIComponent>();
                EntityRef<UIComponent> uiRef = uiComponent;
                EntityRef<ItemInfo> selectedRef = args.BagInfo;
                EntityRef<ItemInfo> equippedRef = equippedItem;
                await uiComponent.ShowWindowAsync(WindowID.WindowID_EquipDuiBiTips);
                uiComponent = uiRef;
                DlgEquipDuiBiTips dialog = uiComponent?.GetDlgLogic<DlgEquipDuiBiTips>(true);
                if (dialog == null)
                {
                    return;
                }

                args.BagInfo = selectedRef;
                equippedItem = equippedRef;
                Vector2 singleTipPosition = equippedItem == null ? ReturnX(root, args, itemWidth) : Vector2.zero;
                dialog.UpdateTips(args, equippedItem, itemWidth, singleTipPosition);
            }
            else
            {
                UIComponent uiComponent = root.GetComponent<UIComponent>();
                await uiComponent.ShowWindowAsync(WindowID.WindowID_ItemTips);
                uiComponent.GetDlgLogic<DlgItemTips>().SetPosition(ReturnX(root, args, itemWidth));
                uiComponent.GetDlgLogic<DlgItemTips>().RefreshInfo(args.BagInfo, args.ItemOperateEnum, args.CurrentHouse);
            }
        }

        private Vector2 ReturnX(Scene root, ShowItemTips args, float weight)
        {
            Vector2 vectorPoint;
            GlobalComponent globalComponent = root.GetComponent<GlobalComponent>();
            RectTransform canvas = globalComponent.NormalRoot.GetComponent<RectTransform>();
            Camera uiCamera = globalComponent.UICamera.GetComponent<Camera>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, new Vector2(x: args.InputPoint.x, y: args.InputPoint.y), uiCamera,
                out vectorPoint);

            if (vectorPoint.x <= 0)
            {
                vectorPoint.x += (int)(weight * 0.5 + 50f);
            }
            else
            {
                vectorPoint.x -= (int)(weight * 0.5 + 50f);
            }

            vectorPoint.y = 0f;
            return vectorPoint;
        }
    }
}
