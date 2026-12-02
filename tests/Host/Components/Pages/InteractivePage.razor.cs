using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class InteractivePage {
		private readonly IMotion motion;
		private Boolean shown;
		private Boolean open = true;
		private Animate? form;
		private ElementReference card;

		public InteractivePage(IMotion motion) {
			this.motion = motion;
		}

		private void Show() {
			this.shown = true;
		}

		private void Toggle() {
			this.open = !this.open;
		}

		private Task Shake() {
			return this.form!.Play(Preset.Shake, duration: 2000);
		}

		private Task Pulse() {
			return this.motion.Play(this.card, Preset.Pulse, duration: 2000);
		}
	}
}
