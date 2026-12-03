using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Motion {
	/// <summary>
	/// Plays the <see cref="Animate" /> entrances inside it as one sequence: each starts as the one before ends,
	/// or earlier or later by its <see cref="Animate.At" />. The timeline's trigger decides when the sequence plays;
	/// the entrances' own triggers are not used.
	/// </summary>
	public sealed class Timeline : ComponentBase {
		/// <summary>
		/// When the sequence plays. The default is the first time the timeline scrolls into view.
		/// </summary>
		[Parameter]
		public Trigger On { get; set; } = Trigger.View;

		/// <summary>
		/// The element rendered around the content. The default is <c>div</c>.
		/// </summary>
		[Parameter]
		public String Tag { get; set; } = "div";

		/// <summary>
		/// The content, with the <see cref="Animate" /> entrances to play in turn.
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
			if (this.On == Trigger.Load) {
				builder.AddMarkupContent(0, Animate.LoadHidden);
			}

			builder.OpenElement(1, this.Tag);
			builder.AddMultipleAttributes(2, this.AdditionalAttributes);
			builder.AddAttribute(3, "data-bm-timeline", true);
			builder.AddAttribute(4, "data-bm-on", this.On switch {
				Trigger.Load => "load",
				Trigger.Scroll => "scroll",
				_ => "view",
			});
			builder.AddContent(5, this.ChildContent);
			builder.CloseElement();
		}
	}
}
