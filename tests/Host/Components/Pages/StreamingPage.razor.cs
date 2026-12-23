using System;
using System.Threading.Tasks;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class StreamingPage {
		private Boolean arrived;

		protected override async Task OnInitializedAsync() {
			await Task.Delay(1500);

			this.arrived = true;
		}
	}
}
