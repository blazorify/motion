using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Motion.Tests.Host.Components.Pages {
	public partial class PlainInteractivePage {
		private readonly IMotion motion;
		private readonly List<Int32> reached = [];
		private Boolean shown;
		private Boolean told;
		private Boolean entered;
		private Boolean focus;
		private Boolean open = true;
		private Int32 round;
		private Scene? scene;
		private ElementReference card;
		private ElementReference name;

		public PlainInteractivePage(IMotion motion) {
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

		private void Enter() {
			this.entered = true;
			this.focus = true;
		}

		private void Toggle() {
			this.open = !this.open;
		}

		private void Again() {
			this.round++;
		}

		private Task Go() {
			return this.scene!.GoTo(2);
		}

		private void OnStep(Int32 step) {
			this.reached.Add(step);
		}

		protected override async Task OnAfterRenderAsync(Boolean firstRender) {
			if (this.focus) {
				this.focus = false;

				await this.name.FocusAsync();
			}
		}
	}
}
