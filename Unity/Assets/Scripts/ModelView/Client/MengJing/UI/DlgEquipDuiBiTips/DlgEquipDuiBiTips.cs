namespace ET.Client
{
	 [ComponentOf(typeof(UIBaseWindow))]
	public  class DlgEquipDuiBiTips :Entity,IAwake,IUILogic
	{

		public EntityRef<Entity> FirstTip;
		public EntityRef<Entity> SecondTip;

		public DlgEquipDuiBiTipsViewComponent View { get => this.GetComponent<DlgEquipDuiBiTipsViewComponent>();} 

		 

	}
}
