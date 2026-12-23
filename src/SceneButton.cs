using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Motion {
	/// <summary>
	/// A button that scrolls to the <see cref="SceneStep" /> it is in. The script answers it, so it works on a static
	/// page too.
	/// </summary>
	public sealed class SceneButton : ComponentBase {
		/// <summary>
		/// The content of the button.
		/// </summary>
		[Parameter]
		public RenderFragment? ChildContent { get; set; }

		/// <summary>
		/// Any other attributes, passed to the button as written.
		/// </summary>
		[Parameter(CaptureUnmatchedValues = true)]
		public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

		/// <inheritdoc />
		protected override void BuildRenderTree(RenderTreeBuilder builder) {
			builder.OpenElement(0, "button");
			builder.AddAttribute(1, "type", "button");
			builder.AddMultipleAttributes(2, this.AdditionalAttributes);
			builder.AddAttribute(3, "data-bm-go", true);
			builder.AddContent(4, this.ChildContent);
			builder.CloseElement();
		}
	}
}
