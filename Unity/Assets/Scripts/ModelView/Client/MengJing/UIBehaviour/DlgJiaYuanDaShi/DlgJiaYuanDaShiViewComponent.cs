
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ET.Client
{
	[ComponentOf(typeof(DlgJiaYuanDaShi))]
	[EnableMethod]
	public  class DlgJiaYuanDaShiViewComponent : Entity,IAwake,IDestroy 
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

		public ES_JiaYuanDaShiPro ES_JiaYuanDaShiPro
		{
			get
			{
				ES_JiaYuanDaShiPro es = this.m_es_jiayuandashipro;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_JiaYuanDaShiPro.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_jiayuandashipro = this.AddChild<ES_JiaYuanDaShiPro, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_jiayuandashipro;
			}
		}

		public ES_JiaYuanDaShiShow ES_JiaYuanDaShiShow
		{
			get
			{
				ES_JiaYuanDaShiShow es = this.m_es_jiayuandashishow;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_JiaYuanDaShiShow.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_jiayuandashishow = this.AddChild<ES_JiaYuanDaShiShow, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_jiayuandashishow;
			}
		}

		public void DestroyWidget()
		{
			this.m_EG_SubViewRectTransform = null;
			this.m_E_FunctionSetBtnToggleGroup = null;
			this.m_es_jiayuandashipro = null;
			this.m_es_jiayuandashishow = null;
			this.uiTransform = null;
			
			this.AssetList.Clear();
			this.AssetList = null;
		}

		private UnityEngine.RectTransform m_EG_SubViewRectTransform = null;
		private UnityEngine.UI.ToggleGroup m_E_FunctionSetBtnToggleGroup = null;
		private EntityRef<ES_JiaYuanDaShiPro> m_es_jiayuandashipro = null;
		private EntityRef<ES_JiaYuanDaShiShow> m_es_jiayuandashishow = null;
		public Transform uiTransform = null;
	}
}
