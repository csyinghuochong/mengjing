using UnityEngine;

namespace ET.Client
{
    [FriendOf(typeof(Scroll_Item_PetSelectItem))]
    [EntitySystemOf(typeof(Scroll_Item_PetSelectItem))]
    public static partial class Scroll_Item_PetSelectItemSystem
    {
        [EntitySystem]
        private static void Awake(this Scroll_Item_PetSelectItem self)
        {
        }

        [EntitySystem]
        private static void Destroy(this Scroll_Item_PetSelectItem self)
        {
            self.DestroyWidget();
        }

        public static void OnInitData(this Scroll_Item_PetSelectItem self, RolePetInfo rolePetInfo)
        {
            self.RolePetInfo = rolePetInfo;

            PetSkinConfig petSkinConfig = PetSkinConfigCategory.Instance.Get(rolePetInfo.SkinId);
            string path = ABPathHelper.GetAtlasPath_2(ABAtlasTypes.PetHeadIcon, petSkinConfig.IconID.ToString());
            Sprite sp = self.Root().GetComponent<ResourcesLoaderComponent>().LoadAssetSync<Sprite>(path, self);

            self.E_Img_PetHeroIonImage.BindSprite(sp);
            self.E_Lab_PetNameText.text = rolePetInfo.PetName;
            self.E_Lab_PetLvText.text = string.Format("{0}{1}", rolePetInfo.PetLv, LanguageComponent.Instance.LoadLocalization("级"));

            self.E_Image_ProtectImage.gameObject.SetActive(rolePetInfo.IsProtect);

            self.E_ImageDiButtonButton.AddListener(self.OnClickPetItem);
        }

        private static void OnClickPetItem(this Scroll_Item_PetSelectItem self)
        {
            if (self.RolePetInfo.IsProtect)
            {
                FlyTipComponent.Instance.ShowFlyTip("锁定宠物不能操作！");
                return;
            }

            EventSystem.Instance.Publish(self.Root(),
                new PetItemSelect { DataParamString = string.Format("{0}@{1}", self.OperationType.ToString(), self.RolePetInfo.Id) });

            self.Root().GetComponent<UIComponent>().CloseWindow(WindowID.WindowID_PetSelect);
        }
    }
}