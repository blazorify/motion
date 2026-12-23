using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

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
		// Hover and press answer the visitor's hand, so they are short enough never to feel late.
		private const Int32 HoverDuration = 200;
		private const Int32 PressDuration = 120;

		// Painted before the script arrives, a Load entrance would show, vanish and play. Only where scripts run, and
		// revealed after three seconds should the script never come, so content is never lost to a failed load.
		internal const String LoadHidden = "<style>@media (scripting: enabled) { [data-bm-on=\"load\"]:not([data-bm-state]) { visibility: hidden; animation: bm-reveal 0s 3s forwards; } } @keyframes bm-reveal { to { visibility: visible; } }</style>";

		private readonly MotionScript script;
		private ElementReference element;
		private Boolean rendered;
		private Boolean exiting;
		private Boolean exitPending;
		private Boolean settlePending;

		/// <summary>
		/// Creates the component; Blazor supplies the JavaScript runtime.
		/// </summary>
		public Animate(IJSRuntime js) {
			this.script = new MotionScript(js);
		}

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
		/// With <see cref="Trigger.Scroll" />, the element whose place on the page the scroll is measured from, as a CSS
		/// selector such as <c>#story</c>; the first match is used. The default is the animated element itself. While
		/// there is no such element, the content simply shows.
		/// </summary>
		[Parameter]
		public String? Target { get; set; }

		/// <summary>
		/// With <see cref="Trigger.Scroll" />, where the animation starts, as a CSS length such as <c>-96px</c> from the
		/// point where the target's top edge reaches the top of the screen: negative is before it. The default is where
		/// the target enters the screen.
		/// </summary>
		[Parameter]
		public String? From { get; set; }

		/// <summary>
		/// With <see cref="Trigger.Scroll" />, where the animation ends, measured as <see cref="From" /> is. The default
		/// is where the target has left the screen. Where the page ends sooner, so does the animation.
		/// </summary>
		[Parameter]
		public String? To { get; set; }

		/// <summary>
		/// Inside a <see cref="Timeline" />, when the entrance starts, in milliseconds after the one before it ends: a
		/// negative value overlaps the two. Outside a timeline it does nothing.
		/// </summary>
		[Parameter]
		public Int32 At { get; set; }

		/// <summary>
		/// The element rendered around the content. The default is <c>div</c>.
		/// </summary>
		[Parameter]
		public String Tag { get; set; } = "div";

		/// <summary>
		/// The state the element moves to while the pointer is over it or it has keyboard focus, such as
		/// <see cref="Preset.Lift" />. Leaving plays it back.
		/// </summary>
		[Parameter]
		public Keyframes? Hover { get; set; }

		/// <summary>
		/// The state the element moves to while it is pressed, by pointer or with Enter or Space, such as
		/// <see cref="Preset.Push" />. Letting go plays it back.
		/// </summary>
		[Parameter]
		public Keyframes? Press { get; set; }

		/// <summary>
		/// Whether the element is on the page. Set to false, it plays <see cref="Exit" /> and is then removed; set
		/// back to true, it arrives again with <see cref="Enter" />. The default is true.
		/// </summary>
		[Parameter]
		public Boolean Show { get; set; } = true;

		/// <summary>
		/// The animation played before the element is removed, such as <see cref="Preset.FadeDown" />. Exits need an
		/// interactive page; on a static one a hidden element is simply not rendered.
		/// </summary>
		[Parameter]
		public Keyframes? Exit { get; set; }

		/// <summary>
		/// How long the entrance and the exit run, in milliseconds.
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

		/// <summary>
		/// Plays the keyframes once on the element and returns when they end, such as <see cref="Preset.Shake" /> on
		/// a form sent with errors. Needs an interactive page. Under reduced motion only their fade plays, or nothing.
		/// </summary>
		public Task Play(Keyframes keyframes, Int32 duration = 600, Easing? easing = null) {
			ArgumentNullException.ThrowIfNull(keyframes);

			return this.script.Play(this.element, keyframes.Describe(duration, 0, 0, easing ?? Easing.EaseOut));
		}

		/// <inheritdoc />
		protected override void OnParametersSet() {
			if (this.Show) {
				// Shown again while leaving: the exit is stopped, or the element would stay at its last frame.
				this.settlePending = this.exiting;
				this.exiting = false;
				this.exitPending = false;
				this.rendered = true;
			} else if (this.rendered && !this.exiting) {
				if (this.Exit is not null && this.RendererInfo.IsInteractive) {
					this.exiting = true;
					this.exitPending = true;
				} else {
					this.rendered = false;
				}
			}
		}

		/// <inheritdoc />
		protected override void OnAfterRender(Boolean firstRender) {
			if (this.rendered && (this.Enter ?? this.Hover ?? this.Press) is not null) {
				_ = this.script.Load();
			}
		}

		/// <inheritdoc />
		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			if (this.settlePending) {
				this.settlePending = false;

				await this.script.Settle(this.element);
			}

			if (this.exitPending) {
				this.exitPending = false;

				var ended = await this.script.Exit(this.element, this.Exit!.Describe(this.Duration, 0, 0, this.Easing));

				// Shown again meanwhile, the element stays; only an exit that ran to its end removes it.
				if (ended && this.exiting) {
					this.exiting = false;
					this.rendered = false;
					this.StateHasChanged();
				}
			}
		}

		/// <inheritdoc />
		protected override void BuildRenderTree(RenderTreeBuilder builder) {
			if (!this.rendered) {
				return;
			}

			if (this.Enter is not null && this.On == Trigger.Load) {
				builder.AddMarkupContent(0, LoadHidden);
			}

			builder.OpenElement(1, this.Tag);
			builder.AddMultipleAttributes(2, this.AdditionalAttributes);

			if (this.Enter is not null) {
				builder.AddAttribute(3, "data-bm-enter", this.Enter.Describe(this.Duration, this.Delay, this.Stagger, this.Easing));
				builder.AddAttribute(4, "data-bm-on", this.On switch {
					Trigger.Load => "load",
					Trigger.Scroll => "scroll",
					_ => "view",
				});

				if (this.At != 0) {
					builder.AddAttribute(5, "data-bm-at", this.At);
				}

				if (this.On == Trigger.Scroll) {
					builder.AddAttribute(6, "data-bm-target", this.Target);
					builder.AddAttribute(7, "data-bm-from", this.From);
					builder.AddAttribute(8, "data-bm-to", this.To);
				}
			}

			if (this.Hover is not null) {
				builder.AddAttribute(9, "data-bm-hover", this.Hover.Describe(HoverDuration, 0, 0, Easing.EaseOut));
			}

			if (this.Press is not null) {
				builder.AddAttribute(10, "data-bm-press", this.Press.Describe(PressDuration, 0, 0, Easing.EaseOut));
			}

			builder.AddElementReferenceCapture(11, r => {
				this.element = r;
			});
			builder.AddContent(12, this.ChildContent);
			builder.CloseElement();
		}
	}
}
