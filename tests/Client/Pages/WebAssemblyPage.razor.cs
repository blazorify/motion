using System;
using System.Threading.Tasks;

namespace Blazorify.Motion.Tests.Client.Pages {
	public partial class WebAssemblyPage {
		private Boolean shown;
		private Boolean open = true;
		private Timeline? told;

		private void Show() {
			this.shown = true;
		}

		private void Toggle() {
			this.open = !this.open;
		}

		private Task Retell() {
			return this.told!.Play();
		}
	}
}
