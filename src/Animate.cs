using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazorify.Motion {
	/// <summary>
	/// Wraps content in one element that animates as it arrives.
	/// </summary>
	/// <remarks>
	/// The animation is written into the element's markup and played by the package's script with the browser's
	/// own engine, so it works the same on static, Server and WebAssembly pages and nothing crosses the connection
	/// while it plays. Without the script the content simply shows.
	/// </remarks>
	public sealed class Animate : ComponentBase {
		private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) {
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		};

		/// <summary>
		/// The animation played as the element arrives, such as <see cref="Preset.FadeUp" />.
		/// </summary>
		[Parameter]
		public Keyframes? Enter { get; set; }

		/// <summary>
		/// When the animation plays. The default is the first time the element scrolls into view.
		/// </summary>
		[Parameter]
		public Trigger On { get; set; } = Trigger.View;

		/// <summary>
		/// The element rendered around the content. The default is <c>div</c>.
		/// </summary>
		[Parameter]
		public String Tag { get; set; } = "div";

		/// <summary>
		/// How long the animation runs, in milliseconds.
		/// </summary>
		[Parameter]
		public Int32 Duration { get; set; } = 600;

		/// <summary>
		/// How long the animation waits before it starts, in milliseconds.
		/// </summary>
		[Parameter]
		public Int32 Delay { get; set; }

		/// <summary>
		/// When above zero, each child element animates in turn, this many milliseconds after the one before,
		/// instead of the whole element at once.
		/// </summary>
		[Parameter]
		public Int32 Stagger { get; set; }

		/// <summary>
		/// How the animation's pace changes. The default eases out.
		/// </summary>
		[Parameter]
		public Easing Easing { get; set; } = Easing.EaseOut;

		/// <summary>
		/// The content inside the element.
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
			builder.OpenElement(0, this.Tag);
			builder.AddMultipleAttributes(1, this.AdditionalAttributes);

			if (this.Enter is not null) {
				var motion = new Motion(
					[.. this.Enter.Frames.Select(f => {
						return new Frame(f.Offset, f.Opacity, f.Transform);
					})],
					this.Duration,
					this.Delay,
					this.Stagger,
					this.Easing.ToString()
				);

				builder.AddAttribute(2, "data-bm-enter", JsonSerializer.Serialize(motion, Json));
				builder.AddAttribute(3, "data-bm-on", this.On == Trigger.Load ? "load" : "view");
			}

			builder.AddContent(4, this.ChildContent);
			builder.CloseElement();
		}

		private sealed record Motion(Frame[] Keyframes, Int32 Duration, Int32 Delay, Int32 Stagger, String Easing);

		private sealed record Frame(Double Offset, Double? Opacity, String? Transform);
	}
}
