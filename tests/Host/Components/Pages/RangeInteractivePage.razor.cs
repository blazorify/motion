using System;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class RangeInteractivePage {
		private String before = "150vh";
		private String from = "-96px";
		private Boolean shown;
		private Boolean late;

		private void Show() {
			this.shown = true;
		}

		private void Toggle() {
			this.late = !this.late;
		}

		private void Grow() {
			this.before = "200vh";
		}

		private void Widen() {
			this.from = "-192px";
		}
	}
}
