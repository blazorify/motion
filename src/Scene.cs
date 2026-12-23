using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Blazorify.Motion {
	/// <summary>
	/// Stays on the screen while the scroll goes through the <see cref="SceneStep" />s inside it one by one. It is as
	/// tall as its content.
	/// </summary>
	/// <remarks>
	/// The current step carries the class <c>bm-current</c>, and <c>--bm-progress</c> runs from 0 to 1: on the scene
	/// over all of its steps, on a step over that step's own scrolling. A visitor who stops part way through a step is
	/// taken to its end, the way they were going. On phones, in a window too low for it, under reduced motion, in
	/// browsers without scroll timelines and with fewer than two steps the scene is plain content: every step is current
	/// and all progress is 1.
	/// </remarks>
	public sealed class Scene : ComponentBase {
		private readonly MotionScript script;
		private ElementReference element;

		/// <summary>
		/// Creates the component; Blazor supplies the JavaScript runtime.
		/// </summary>
		public Scene(IJSRuntime js) {
			this.script = new MotionScript(js);
		}

		/// <summary>
		/// How far from the top of the screen the scene stays, as a CSS length such as <c>72px</c>. Left out, it stays
		/// right under the page's sticky or fixed header, or at the top where there is none.
		/// </summary>
		[Parameter]
		public String? Top { get; set; }

		/// <summary>
		/// The lowest window the scene is held in, as a CSS length such as <c>600px</c>; in a lower one it is plain
		/// content. It always is where the window is too low to show all of it.
		/// </summary>
		[Parameter]
		public String? MinHeight { get; set; }

		/// <summary>
		/// Whether the scene is held on phones too, windows narrower than 768px. The default is false.
		/// </summary>
		[Parameter]
		public Boolean Phones { get; set; }

		/// <summary>
		/// How much scrolling each step takes, as a CSS length. The default is <c>80vh</c>.
		/// </summary>
		[Parameter]
		public String StepLength { get; set; } = "80vh";

		/// <summary>
		/// Raised with the step that has become current, counted from 0. Needs an interactive page.
		/// </summary>
		[Parameter]
		public EventCallback<Int32> StepChanged { get; set; }

		/// <summary>
		/// The content, with the <see cref="SceneStep" />s the scroll goes through.
		/// </summary>
		[Parameter]
		public RenderFragment? ChildContent { get; set; }

		/// <summary>
		/// Any other attributes, passed to the element around the content as written.
		/// </summary>
		[Parameter(CaptureUnmatchedValues = true)]
		public IReadOnlyDictionary<String, Object>? AdditionalAttributes { get; set; }

		/// <summary>
		/// Scrolls to a step, counted from 0; past the last one, to the last. Needs an interactive page.
		/// </summary>
		public Task GoTo(Int32 step) {
			ArgumentOutOfRangeException.ThrowIfNegative(step);

			return this.script.GoTo(this.element, step);
		}

		/// <inheritdoc />
		protected override void OnAfterRender(Boolean firstRender) {
			if (firstRender) {
				_ = this.script.Load();
			}
		}

		/// <inheritdoc />
		protected override void BuildRenderTree(RenderTreeBuilder builder) {
			// The script makes this element taller by the scrolling the steps take, and the scene sticks inside it.
			builder.OpenElement(0, "div");
			builder.AddAttribute(1, "data-bm-scene", true);
			builder.AddAttribute(2, "data-bm-top", this.Top);
			builder.AddAttribute(3, "data-bm-min-height", this.MinHeight);
			builder.AddAttribute(4, "data-bm-phones", this.Phones);
			builder.AddAttribute(5, "data-bm-step-length", this.StepLength);

			// A scene inside a step of another is none of the outer one's steps.
			builder.AddEventStopPropagationAttribute(6, "onbmstep", true);

			if (this.StepChanged.HasDelegate) {
				builder.AddAttribute(7, "onbmstep", EventCallback.Factory.Create<SceneStepEventArgs>(this, e => {
					return this.StepChanged.InvokeAsync(e.Step);
				}));
			}

			builder.AddElementReferenceCapture(8, r => {
				this.element = r;
			});
			builder.OpenElement(9, "div");
			builder.AddMultipleAttributes(10, this.AdditionalAttributes);
			builder.AddContent(11, this.ChildContent);
			builder.CloseElement();
			builder.CloseElement();
		}
	}
}
