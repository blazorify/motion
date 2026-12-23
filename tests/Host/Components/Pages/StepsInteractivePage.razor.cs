using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class StepsInteractivePage {
		private readonly List<Int32> reached = [];
		private Scene? scene;
		private Boolean shown;
		private Boolean more;
		private Boolean few;
		private String look = "step";
		private String length = "400px";

		private void OnStep(Int32 step) {
			this.reached.Add(step);
		}

		private Task Go() {
			return this.scene!.GoTo(2);
		}

		private void Show() {
			this.shown = true;
		}

		private void Add() {
			this.more = true;
		}

		private void Few() {
			this.few = !this.few;
		}

		private void Mark() {
			this.look = "step marked";
		}

		private void Lengthen() {
			this.length = "200px";
		}
	}
}
