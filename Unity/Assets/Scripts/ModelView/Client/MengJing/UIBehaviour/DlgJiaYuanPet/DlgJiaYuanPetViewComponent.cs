
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ET.Client
{
	[ComponentOf(typeof(DlgJiaYuanPet))]
	[EnableMethod]
	public  class DlgJiaYuanPetViewComponent : Entity,IAwake,IDestroy 
	{
		public List<string> AssetList = new();
		
		public UnityEngine.RectTransform EG_SubViewRectTransform
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_EG_SubViewRectTransform == null )
     			{
		    		this.m_EG_SubViewRectTransform = UIFindHelper.FindDeepChild<UnityEngine.RectTransform>(this.uiTransform.gameObject,"EG_SubView");
     			}
     			return this.m_EG_SubViewRectTransform;
     		}
     	}

		public UnityEngine.UI.ToggleGroup E_FunctionSetBtnToggleGroup
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_FunctionSetBtnToggleGroup == null )
     			{
		    		this.m_E_FunctionSetBtnToggleGroup = UIFindHelper.FindDeepChild<UnityEngine.UI.ToggleGroup>(this.uiTransform.gameObject,"E_FunctionSetBtn");
     			}
     			return this.m_E_FunctionSetBtnToggleGroup;
     		}
     	}

		public ES_JiaYuanPetWalk ES_JiaYuanPetWalk
		{
			get
			{
				ES_JiaYuanPetWalk es = this.m_es_jiayuanpetwalk;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_JiaYuanPetWalk.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_jiayuanpetwalk = this.AddChild<ES_JiaYuanPetWalk, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_jiayuanpetwalk;
			}
		}

		public ES_PetCangKu ES_PetCangKu
		{
			get
			{
				ES_PetCangKu es = this.m_es_petcangku;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_PetCangKu.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_petcangku = this.AddChild<ES_PetCangKu, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_petcangku;
			}
		}
		
		public void DestroyWidget()
		{
			this.m_EG_SubViewRectTransform = null;
			this.m_E_FunctionSetBtnToggleGroup = null;
			this.m_es_jiayuanpetwalk = null;
			this.m_es_petcangku = null;
			this.uiTransform = null;
			
			this.AssetList.Clear();
			this.AssetList = null;
		}

		private UnityEngine.RectTransform m_EG_SubViewRectTransform = null;
		private UnityEngine.UI.ToggleGroup m_E_FunctionSetBtnToggleGroup = null;
		private EntityRef<ES_JiaYuanPetWalk> m_es_jiayuanpetwalk = null;
		private EntityRef<ES_PetCangKu> m_es_petcangku = null;
		public Transform uiTransform = null;
	}
}
