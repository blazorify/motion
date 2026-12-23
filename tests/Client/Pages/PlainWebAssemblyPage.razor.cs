using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Motion.Tests.Client.Pages {
	public partial class PlainWebAssemblyPage {
		private readonly IMotion motion;
		private Boolean shown;
		private Boolean told;
		private Scene? scene;
		private ElementReference card;

		public PlainWebAssemblyPage(IMotion motion) {
			this.motion = motion;
		}

		private void Show() {
			this.shown = true;
		}

		private Task Pulse() {
			return this.motion.Play(this.card, Preset.Pulse, duration: 2000);
		}

		private void Tell() {
			this.told = true;
		}

		private Task Go() {
			return this.scene!.GoTo(2);
		}
	}
}
