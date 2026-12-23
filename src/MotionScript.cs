using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Blazorify.Motion {
	/// <summary>
	/// The animations C# starts: exits and plays from code. They go to the starter Blazor already loaded as an
	/// initializer, which publishes itself as <c>blazorifyMotion</c> and loads the script that animates when it is first
	/// needed; importing that here would fetch a second copy that shares nothing with the first.
	/// </summary>
	internal sealed class MotionScript {
		// One runtime is one page, and once there the script stays, so it is asked for once however many components do.
		private static readonly ConditionalWeakTable<IJSRuntime, Object> asked = [];

		private readonly IJSRuntime js;

		public MotionScript(IJSRuntime js) {
			this.js = js;
		}

		/// <summary>
		/// Asks for the script that animates, for an element rendered after the page loaded, which nothing in the
		/// browser watches for. Never throws: an animation that cannot play must not take the page down.
		/// </summary>
		public async Task Load() {
			if (!asked.TryAdd(this.js, new Object())) {
				return;
			}

			try {
				await this.js.InvokeVoidAsync("blazorifyMotion.load").ConfigureAwait(false);
			} catch (Exception) {
				// The starter is not there or the visitor has left, and the content simply shows.
			}
		}

		/// <summary>
		/// Plays an animation once and returns when it ends.
		/// </summary>
		public async Task Play(ElementReference element, String motion) {
			await this.js.InvokeVoidAsync("blazorifyMotion.play", element, motion).ConfigureAwait(false);
		}

		/// <summary>
		/// Plays an exit and holds its last frame. Returns false when it was stopped before the end.
		/// </summary>
		public async Task<Boolean> Exit(ElementReference element, String motion) {
			return await this.js.InvokeAsync<Boolean>("blazorifyMotion.exit", element, motion).ConfigureAwait(false);
		}

		/// <summary>
		/// Plays a timeline's sequence again from the start and returns when it ends.
		/// </summary>
		public async Task Replay(ElementReference timeline) {
			await this.js.InvokeVoidAsync("blazorifyMotion.replay", timeline).ConfigureAwait(false);
		}

		/// <summary>
		/// Scrolls to a scene's step and returns once the scrolling has begun.
		/// </summary>
		public async Task GoTo(ElementReference scene, Int32 step) {
			await this.js.InvokeVoidAsync("blazorifyMotion.goTo", scene, step).ConfigureAwait(false);
		}

		/// <summary>
		/// Stops an exit that is playing.
		/// </summary>
		public async Task Settle(ElementReference element) {
			await this.js.InvokeVoidAsync("blazorifyMotion.settle", element).ConfigureAwait(false);
		}
	}
}
