using UnityEngine;
using UnityEngine.UIElements;

namespace Plugins.UIElements
{
	[UnityEngine.Scripting.Preserve]
	public class AspectRatioPanel : VisualElement
	{
		[UnityEngine.Scripting.Preserve]
		public new class UxmlFactory : UxmlFactory<AspectRatioPanel, UxmlTraits> {}

		[UnityEngine.Scripting.Preserve]
		public new class UxmlTraits : VisualElement.UxmlTraits { }

		private readonly CustomStyleProperty<int> _aspectRatioX = new("--aspect-ratio-x");
		private readonly CustomStyleProperty<int> _aspectRatioY = new("--aspect-ratio-y");

		private int AspectRatioX { get; set; } = 16;
		private int AspectRatioY { get; set; } = 9;

		public AspectRatioPanel() => RegisterCallback<AttachToPanelEvent>(OnAttachToPanelEvent);

		private void OnAttachToPanelEvent(AttachToPanelEvent e)
		{
			parent?.RegisterCallback<GeometryChangedEvent>( OnGeometryChangedEvent );
			RegisterCallback<CustomStyleResolvedEvent>( OnStylesResolved );
			FitToParent();
		}

		private void OnStylesResolved(CustomStyleResolvedEvent customStyleResolvedEvent)
		{
			if (customStyleResolvedEvent.customStyle.TryGetValue(_aspectRatioX, out var temporalAspectRatioX)
			    && customStyleResolvedEvent.customStyle.TryGetValue(_aspectRatioY, out var temporalAspectRatioY))
			{
				AspectRatioX = temporalAspectRatioX;
				AspectRatioY = temporalAspectRatioY;
			}
		}

		private void OnGeometryChangedEvent(GeometryChangedEvent e) => FitToParent();

		private void FitToParent()
		{
			if (parent == null)return;
		
			var parentW = parent.resolvedStyle.width;
			var parentH = parent.resolvedStyle.height;
			if (float.IsNaN( parentW ) || float.IsNaN( parentH )) return;

			if (AspectRatioX <= 0.0f || AspectRatioY <= 0.0f)
			{
				style.width = parentW;
				style.height = parentH;
				return;
			}

			var ratio = Mathf.Min( parentW / AspectRatioX, parentH / AspectRatioY );
			var targetW = Mathf.Floor( AspectRatioX * ratio );
			var targetH = Mathf.Floor( AspectRatioY * ratio );
			style.width = targetW;
			style.height = targetH;
		}
	}
}