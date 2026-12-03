using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;


[UnityEngine.Scripting.Preserve]
public class InverseAspectRatioPanel : VisualElement
{
	[UnityEngine.Scripting.Preserve]
	public new class UxmlFactory : UxmlFactory<InverseAspectRatioPanel, UxmlTraits> {}

	[UnityEngine.Scripting.Preserve]
	public new class UxmlTraits : VisualElement.UxmlTraits { }

	private CustomStyleProperty<int> aspectRatioX = new CustomStyleProperty<int>("--aspect-ratio-x");
	private CustomStyleProperty<int> aspectRatioY = new CustomStyleProperty<int>("--aspect-ratio-y");

	public int AspectRatioX { get; set; } = 16;
	public int AspectRatioY { get; set; } = 9;

	public InverseAspectRatioPanel()
	{
		RegisterCallback<AttachToPanelEvent>( OnAttachToPanelEvent );
	}

	void OnAttachToPanelEvent( AttachToPanelEvent e )
	{
		parent?.RegisterCallback<GeometryChangedEvent>( OnGeometryChangedEvent );
		RegisterCallback<CustomStyleResolvedEvent>( OnStylesResolved );
		FitToParent();
	}

	void OnStylesResolved(CustomStyleResolvedEvent customStyleResolvedEvent)
	{
		if (customStyleResolvedEvent.customStyle.TryGetValue(aspectRatioX, out int temporalAspectRatioX)
		    && customStyleResolvedEvent.customStyle.TryGetValue(aspectRatioY, out int temporalAspectRatioY))
		{
			AspectRatioX = temporalAspectRatioX;
			AspectRatioY = temporalAspectRatioY;
		}
	}

	void OnGeometryChangedEvent( GeometryChangedEvent e )
	{
		FitToParent();
	}

	void FitToParent()
	{
		if (parent == null) return;
		var parentW = parent.resolvedStyle.width;
		var parentH = parent.resolvedStyle.height;
		if (float.IsNaN( parentW ) || float.IsNaN( parentH )) return;

		if (AspectRatioX <= 0.0f || AspectRatioY <= 0.0f)
		{
			style.width = parentW;
			style.height = parentH;
			return;
		}

		var ratio = Mathf.Max( parentW / AspectRatioX, parentH / AspectRatioY );

		var targetW = Mathf.Ceil( AspectRatioX * ratio );
		var targetH = Mathf.Ceil( AspectRatioY * ratio );
		
		style.width = targetW;
		style.height = targetH;
	}
}