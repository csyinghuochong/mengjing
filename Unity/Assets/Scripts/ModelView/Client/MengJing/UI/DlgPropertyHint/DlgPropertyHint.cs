namespace ET.Client
{
	 [ComponentOf(typeof(UIBaseWindow))]
	public  class DlgPropertyHint :Entity,IAwake,IUILogic
	{

		public DlgPropertyHintViewComponent View { get => this.GetComponent<DlgPropertyHintViewComponent>();} 

		 

	}
}
