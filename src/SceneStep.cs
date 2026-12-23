using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Motion {
	/// <summary>
	/// One step of a <see cref="Scene" />. While the scroll is at it, it carries the class <c>bm-current</c>, and
	/// <c>--bm-progress</c> on it runs from 0 to 1 over its own scrolling.
	/// </summary>
	public sealed class SceneStep : ComponentBase {
		/// <summary>
		/// The content of the step.
		/// </summary>
		[Parameter]
		public RenderFragment? ChildContent { get; set; }

		/// <summary>
		/// Any other attributes, passed to the element as written.
		/// </summary>
		[Parameter(CaptureUnmatchedValues = true)]
		public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

		/// <inheritdoc />
		protected override void BuildRenderTree(RenderTreeBuilder builder) {
			var look = this.AdditionalAttributes?.GetValueOrDefault("class");

			builder.OpenElement(0, "div");
			builder.AddMultipleAttributes(1, this.AdditionalAttributes);
			// Current until the script holds the scene and picks one, so a page that dims the others shows them all
			// wherever the scene is plain content.
			builder.AddAttribute(2, "class", look is null ? "bm-current" : $"{look} bm-current");
			builder.AddAttribute(3, "data-bm-step", true);
			builder.AddContent(4, this.ChildContent);
			builder.CloseElement();
		}
	}
}
