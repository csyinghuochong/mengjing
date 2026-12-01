
using UnityEngine;
using UnityEngine.UI;
namespace ET.Client
{
	[ComponentOf(typeof(DlgPropertyHint))]
	[EnableMethod]
	public  class DlgPropertyHintViewComponent : Entity,IAwake,IDestroy 
	{
		public UnityEngine.RectTransform EG_PositionNodeRectTransform
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_EG_PositionNodeRectTransform == null )
     			{
		    		this.m_EG_PositionNodeRectTransform = UIFindHelper.FindDeepChild<UnityEngine.RectTransform>(this.uiTransform.gameObject,"EG_PositionNode");
     			}
     			return this.m_EG_PositionNodeRectTransform;
     		}
     	}

		public UnityEngine.UI.Image E_BackDiImage
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_BackDiImage == null )
     			{
		    		this.m_E_BackDiImage = UIFindHelper.FindDeepChild<UnityEngine.UI.Image>(this.uiTransform.gameObject,"EG_PositionNode/E_BackDi");
     			}
     			return this.m_E_BackDiImage;
     		}
     	}

		public UnityEngine.UI.Text E_PropertyNameTextText
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_PropertyNameTextText == null )
     			{
		    		this.m_E_PropertyNameTextText = UIFindHelper.FindDeepChild<UnityEngine.UI.Text>(this.uiTransform.gameObject,"EG_PositionNode/E_BackDi/E_PropertyNameText");
     			}
     			return this.m_E_PropertyNameTextText;
     		}
     	}

		public UnityEngine.UI.Text E_PropertyDesTextText
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_PropertyDesTextText == null )
     			{
		    		this.m_E_PropertyDesTextText = UIFindHelper.FindDeepChild<UnityEngine.UI.Text>(this.uiTransform.gameObject,"EG_PositionNode/E_BackDi/E_PropertyDesText");
     			}
     			return this.m_E_PropertyDesTextText;
     		}
     	}

		public UnityEngine.UI.Text E_ThresholdTextText
     	{
     		get
     		{
     			if (this.uiTransform == null)
     			{
     				Log.Error("uiTransform is null.");
     				return null;
     			}
     			if( this.m_E_ThresholdTextText == null )
     			{
		    		this.m_E_ThresholdTextText = UIFindHelper.FindDeepChild<UnityEngine.UI.Text>(this.uiTransform.gameObject,"EG_PositionNode/E_BackDi/E_ThresholdText");
     			}
     			return this.m_E_ThresholdTextText;
     		}
     	}

		public void DestroyWidget()
		{
			this.m_EG_PositionNodeRectTransform = null;
			this.m_E_BackDiImage = null;
			this.m_E_PropertyNameTextText = null;
			this.m_E_PropertyDesTextText = null;
			this.m_E_ThresholdTextText = null;
			this.uiTransform = null;
		}

		private UnityEngine.RectTransform m_EG_PositionNodeRectTransform = null;
		private UnityEngine.UI.Image m_E_BackDiImage = null;
		private UnityEngine.UI.Text m_E_PropertyNameTextText = null;
		private UnityEngine.UI.Text m_E_PropertyDesTextText = null;
		private UnityEngine.UI.Text m_E_ThresholdTextText = null;
		public Transform uiTransform = null;
	}
}
