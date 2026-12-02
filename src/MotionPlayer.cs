using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Blazorify.Motion {
	/// <inheritdoc />
	internal sealed class MotionPlayer : IMotion, IAsyncDisposable {
		private readonly MotionScript script;

		public MotionPlayer(IJSRuntime js) {
			this.script = new MotionScript(js);
		}

		/// <inheritdoc />
		public Task Play(ElementReference element, Keyframes keyframes, Int32 duration = 600, Easing? easing = null) {
			ArgumentNullException.ThrowIfNull(keyframes);

			return this.script.Play(element, keyframes.Describe(duration, 0, 0, easing ?? Easing.EaseOut));
		}

		public ValueTask DisposeAsync() {
			return this.script.DisposeAsync();
		}
	}
}
