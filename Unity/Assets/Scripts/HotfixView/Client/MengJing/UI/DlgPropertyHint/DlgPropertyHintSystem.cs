using UnityEngine;
using UnityEngine.UI;

namespace ET.Client
{
    [FriendOf(typeof(DlgPropertyHint))]
    public static class DlgPropertyHintSystem
    {
        public static void RegisterUIEvent(this DlgPropertyHint self)
        {
        }

        public static void ShowWindow(this DlgPropertyHint self, Entity contextData = null)
        {
        }

        public static void OnUpdateData(this DlgPropertyHint self, Vector2 pointerPosition, string name, int numericType)
        {
            self.View.E_PropertyNameTextText.text = name;
            Text description = self.View.E_PropertyDesTextText;
            description.text = ItemViewData.PropertyHint.TryGetValue(numericType, out string text) ? text : "暂无属性说明";

            Text threshold = self.View.E_ThresholdTextText;
            threshold.text = ItemViewData.AttributeToName.TryGetValue(numericType, out NumericAttribute attribute)
                ? attribute.Threshold ?? string.Empty
                : string.Empty;
            bool showThreshold = !string.IsNullOrEmpty(threshold.text);
            threshold.gameObject.SetActive(showThreshold);

            float height = description.preferredHeight + 100f;
            if (showThreshold)
            {
                float thresholdHeight = threshold.preferredHeight;
                threshold.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, thresholdHeight);
                height += thresholdHeight + 8f;
            }

            RectTransform background = self.View.E_BackDiImage.rectTransform;
            background.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            RectTransform positionNode = self.View.EG_PositionNodeRectTransform;
            Canvas canvas = positionNode.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform canvasRect = (RectTransform)canvas.transform;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pointerPosition, camera, out Vector2 localPoint);

            const float pointerGap = 12f;
            Vector2 halfSize = background.rect.size * 0.5f;
            Rect bounds = canvasRect.rect;
            float y = localPoint.y + halfSize.y + pointerGap;
            if (y + halfSize.y > bounds.yMax)
            {
                y = localPoint.y - halfSize.y - pointerGap;
            }

            Vector2 center = new Vector2(
                Mathf.Clamp(localPoint.x, bounds.xMin + halfSize.x, bounds.xMax - halfSize.x),
                Mathf.Clamp(y, bounds.yMin + halfSize.y, bounds.yMax - halfSize.y));
            positionNode.position += canvasRect.TransformPoint(center) - background.position;
        }
    }
}
