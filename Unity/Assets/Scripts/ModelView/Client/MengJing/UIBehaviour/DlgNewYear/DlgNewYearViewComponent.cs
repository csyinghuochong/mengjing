
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ET.Client
{
	[ComponentOf(typeof(DlgNewYear))]
	[EnableMethod]
	public  class DlgNewYearViewComponent : Entity,IAwake,IDestroy 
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

		public ES_NewYearCollectionWord ES_NewYearCollectionWord
		{
			get
			{
				ES_NewYearCollectionWord es = this.m_es_newyearcollectionword;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_NewYearCollectionWord.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_newyearcollectionword = this.AddChild<ES_NewYearCollectionWord, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_newyearcollectionword;
			}
		}

		public ES_NewYearMonster ES_NewYearMonster
		{
			get
			{
				ES_NewYearMonster es = this.m_es_newyearmonster;
				if (es == null)
				{
					string path = "Assets/Bundles/UI/Common/ES_NewYearMonster.prefab";
					// 实例化并绑定预制体引用，实例销毁后自动释放
					GameObject go = this.Root().GetComponent<ResourcesLoaderComponent>().LoadGameObjectSync(path, this.EG_SubViewRectTransform);
					go.SetActive(true);
					this.m_es_newyearmonster = this.AddChild<ES_NewYearMonster, Transform>(go.transform);
					go.SetActive(false);
				}

				return this.m_es_newyearmonster;
			}
		}
		
		public void DestroyWidget()
		{
			this.m_EG_SubViewRectTransform = null;
			this.m_E_FunctionSetBtnToggleGroup = null;
			this.m_es_newyearcollectionword = null;
			this.m_es_newyearmonster = null;
			this.uiTransform = null;
			
			this.AssetList.Clear();
			this.AssetList = null;
		}

		private UnityEngine.RectTransform m_EG_SubViewRectTransform = null;
		private UnityEngine.UI.ToggleGroup m_E_FunctionSetBtnToggleGroup = null;
		private EntityRef<ES_NewYearCollectionWord> m_es_newyearcollectionword = null;
		private EntityRef<ES_NewYearMonster> m_es_newyearmonster = null;
		public Transform uiTransform = null;
	}
}
