
using UnityEngine;
using UnityEngine.UI;
namespace ET.Client
{
	[EntitySystemOf(typeof(DlgPropertyHintViewComponent))]
	[FriendOfAttribute(typeof(ET.Client.DlgPropertyHintViewComponent))]
	public static partial class DlgPropertyHintViewComponentSystem
	{
		[EntitySystem]
		private static void Awake(this DlgPropertyHintViewComponent self)
		{
			self.uiTransform = self.Parent.GetParent<UIBaseWindow>().uiTransform;
		}


		[EntitySystem]
		private static void Destroy(this DlgPropertyHintViewComponent self)
		{
			self.DestroyWidget();
		}
	}


}
