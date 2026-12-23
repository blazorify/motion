using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace Blazorify.Motion {
	/// <summary>
	/// Plays the <see cref="Animate" /> entrances inside it as one sequence: each starts as the one before ends,
	/// or earlier or later by its <see cref="Animate.At" />. The timeline's trigger decides when the sequence plays;
	/// the entrances' own triggers are not used.
	/// </summary>
	public sealed class Timeline : ComponentBase {
		private readonly MotionScript script;
		private ElementReference element;

		public Timeline(IJSRuntime js) {
			this.script = new MotionScript(js);
		}

		/// <summary>
		/// When the sequence plays. The default is the first time the timeline scrolls into view.
		/// </summary>
		[Parameter]
		public Trigger On { get; set; } = Trigger.View;

		/// <summary>
		/// With <see cref="Trigger.Scroll" />, how much scrolling the timeline stays pinned for while the scroll plays
		/// it, as a CSS length such as <c>200vh</c>. Pinned, it fills the screen.
		/// </summary>
		[Parameter]
		public String? Pin { get; set; }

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

		/// <summary>
		/// Plays the sequence again from the start and returns when it ends. Needs an interactive page. Under
		/// reduced motion only the entrances' fades play.
		/// </summary>
		public Task Play() {
			return this.script.Replay(this.element);
		}

		/// <inheritdoc />
		protected override void OnAfterRender(Boolean firstRender) {
			if (firstRender) {
				_ = this.script.Load();
			}
		}

		/// <inheritdoc />
		protected override void BuildRenderTree(RenderTreeBuilder builder) {
			if (this.On == Trigger.Load) {
				builder.AddMarkupContent(0, Animate.LoadHidden);
			}

			var pinned = this.On == Trigger.Scroll && this.Pin is not null;

			// The container is taller than the screen by the pin, and the timeline sticks to the top inside it, so it
			// stays in place for exactly that much scrolling.
			if (pinned) {
				builder.OpenElement(1, "div");
				builder.AddAttribute(2, "style", $"height: calc(100vh + {this.Pin})");
				builder.AddAttribute(3, "data-bm-pin", true);
			}

			builder.OpenElement(4, this.Tag);
			builder.AddMultipleAttributes(5, this.AdditionalAttributes);

			if (pinned) {
				var style = this.AdditionalAttributes?.GetValueOrDefault("style");

				builder.AddAttribute(6, "style", style is null ? "position: sticky; top: 0; height: 100vh" : $"position: sticky; top: 0; height: 100vh; {style}");
			}

			builder.AddAttribute(7, "data-bm-timeline", true);
			builder.AddAttribute(8, "data-bm-on", this.On switch {
				Trigger.Load => "load",
				Trigger.Scroll => "scroll",
				_ => "view",
			});
			builder.AddElementReferenceCapture(9, r => {
				this.element = r;
			});
			builder.AddContent(10, this.ChildContent);
			builder.CloseElement();

			if (pinned) {
				builder.CloseElement();
			}
		}
	}
}
