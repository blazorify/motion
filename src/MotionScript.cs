using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Blazorify.Motion {
	/// <summary>
	/// The package's script, imported on first use, for the animations C# starts: exits and plays from code.
	/// Everything else the script finds in the markup by itself.
	/// </summary>
	internal sealed class MotionScript : IAsyncDisposable {
		private const String Path = "./_content/Blazorify.Motion/Blazorify.Motion.lib.module.js";

		private readonly IJSRuntime js;
		private Task<IJSObjectReference>? module;

		public MotionScript(IJSRuntime js) {
			this.js = js;
		}

		/// <summary>
		/// Plays an animation once and returns when it ends.
		/// </summary>
		public async Task Play(ElementReference element, String motion) {
			var module = await this.Module().ConfigureAwait(false);

			await module.InvokeVoidAsync("play", element, motion).ConfigureAwait(false);
		}

		public async ValueTask DisposeAsync() {
			if (this.module is null) {
				return;
			}

			try {
				var module = await this.module.ConfigureAwait(false);

				await module.DisposeAsync().ConfigureAwait(false);
			} catch (JSDisconnectedException) {
				// The circuit is already gone, and the module with it.
			}
		}

		/// <summary>
		/// The imported script, for calls only one component makes.
		/// </summary>
		public Task<IJSObjectReference> Module() {
			this.module ??= this.js.InvokeAsync<IJSObjectReference>("import", Path).AsTask();

			return this.module;
		}
	}
}
