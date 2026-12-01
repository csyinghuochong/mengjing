using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
	[ComponentOf(typeof(DlgEquipDuiBiTips))]
	[EnableMethod]
	public  class DlgEquipDuiBiTipsViewComponent : Entity,IAwake,IDestroy 
	{
		public Button E_CloseButton
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_CloseButton == null )
     			{
		    		this.m_E_CloseButton = UIFindHelper.FindDeepChild<Button>(this.uiTransform.gameObject,"E_Close");
     			}
     			return this.m_E_CloseButton;
     		}
     	}

		public Image E_CloseImage
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_CloseImage == null )
     			{
		    		this.m_E_CloseImage = UIFindHelper.FindDeepChild<Image>(this.uiTransform.gameObject,"E_Close");
     			}
     			return this.m_E_CloseImage;
     		}
     	}

		public RectTransform EG_Tips1RectTransform
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_EG_Tips1RectTransform == null )
     			{
		    		this.m_EG_Tips1RectTransform = UIFindHelper.FindDeepChild<RectTransform>(this.uiTransform.gameObject,"EG_Tips1");
     			}
     			return this.m_EG_Tips1RectTransform;
     		}
     	}

		public RectTransform EG_Tips2RectTransform
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_EG_Tips2RectTransform == null )
     			{
		    		this.m_EG_Tips2RectTransform = UIFindHelper.FindDeepChild<RectTransform>(this.uiTransform.gameObject,"EG_Tips2");
     			}
     			return this.m_EG_Tips2RectTransform;
     		}
     	}

		public void DestroyWidget()
		{
			this.m_E_CloseButton = null;
			this.m_E_CloseImage = null;
			this.m_EG_Tips1RectTransform = null;
			this.m_EG_Tips2RectTransform = null;
			this.uiTransform = null;
		}

		private Button m_E_CloseButton = null;
		private Image m_E_CloseImage = null;
		private RectTransform m_EG_Tips1RectTransform = null;
		private RectTransform m_EG_Tips2RectTransform = null;
		public Transform uiTransform = null;
	}
}
