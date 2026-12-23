using System;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class RangePatchedPage {
		[Parameter]
		public String Name { get; set; } = String.Empty;
	}
}
