using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Motion.Tests.Browser {
	/// <summary>
	/// A scene of three steps that stays on the screen while the scroll goes through them, in Chromium, Firefox and
	/// WebKit. On the test page it sits 1000px below a 60px sticky header and each step takes 400px of scrolling, so it
	/// is held from 1000px to 2200px down.
	/// </summary>
	public sealed class SceneBrowserTests : IClassFixture<HostFixture> {
		private const Int32 Begin = 1000;

		private readonly HostFixture host;

		public SceneBrowserTests(HostFixture host) {
			this.host = host;
		}

		/// <summary>
		/// The scene stays right under the header, which it found by itself, for as long as its steps take, is no taller
		/// than its content, and then scrolls away.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_IsHeldUnderTheHeader(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");

			foreach (var (scroll, top) in new[] { (900, 160), (Begin, 60), (Begin + 400, 60), (Begin + 1200, 60), (Begin + 1300, -40) }) {
				await ScrollTo(page, scroll);
				await Eventually(page, "Math.round(document.querySelector('#scene').getBoundingClientRect().top)", top);
			}

			Assert.Equal(245, await page.EvaluateAsync<Double>("document.querySelector('#scene').offsetHeight"));
		}

		/// <summary>
		/// One step is current at a time, and progress says how far the scroll is: on the scene over all steps, on each
		/// step over its own.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_FollowsTheScroll(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await Eventually(page, Current, "order");
			await ScrollTo(page, Begin + 400);
			await Eventually(page, Current, "pack");
			await Eventually(page, Progress, "0.33 1.00 0.00 0.00");
			await ScrollTo(page, Begin + 800);
			await Eventually(page, Current, "ship");
			await Eventually(page, Progress, "0.67 1.00 1.00 0.00");
			await ScrollTo(page, Begin + 1200);
			await Eventually(page, Current, "ship");
			await Eventually(page, Progress, "1.00 1.00 1.00 1.00");
			await ScrollTo(page, Begin);
			await Eventually(page, Current, "order");
			await Eventually(page, Progress, "0.00 0.00 0.00 0.00");
		}

		/// <summary>
		/// Between two steps progress is in between, read before the step finishes by itself.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_PartWay_ProgressIsInBetween(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");

			var progress = await page.EvaluateAsync<Double>("""
				async () => {
					window.scrollTo({ top: 1600, behavior: 'instant' });
					await new Promise(r => requestAnimationFrame(() => setTimeout(r)));
					return Number(getComputedStyle(document.querySelector('#pack')).getPropertyValue('--bm-progress'));
				}
				""");

			Assert.InRange(progress, 0.45, 0.75);
		}

		/// <summary>
		/// A visitor who stops part way through a step is taken on the way they were going: a turn of the wheel or an
		/// arrow key moves on instead of springing back.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_StoppedPartWay_Finishes(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await ScrollTo(page, Begin + 400);
			await Eventually(page, Current, "pack");
			await ScrollTo(page, Begin + 460);
			await Eventually(page, Scroll, Begin + 800);
			await Eventually(page, Current, "ship");
			await ScrollTo(page, Begin + 740);
			await Eventually(page, Scroll, Begin + 400);
			await Eventually(page, Current, "pack");
		}

		/// <summary>
		/// A visitor turning the wheel notch by notch, or holding to the arrow key, gets through the scene and out below
		/// it, and back up again. Nothing traps them in a step.
		/// </summary>
		[Theory]
		[InlineData("chromium", "wheel")]
		[InlineData("firefox", "wheel")]
		[InlineData("webkit", "wheel")]
		[InlineData("chromium", "key")]
		[InlineData("firefox", "key")]
		[InlineData("webkit", "key")]
		public async Task Scene_ScrolledByHand_LetsTheVisitorThrough(String engine, String by) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await ScrollTo(page, Begin - 50);
			await page.Mouse.MoveAsync(600, 400);

			foreach (var direction in new[] { 1, -1 }) {
				for (var turn = 0; turn < 40; turn++) {
					var at = await page.EvaluateAsync<Double>("window.scrollY");

					if (direction > 0 ? at > Begin + 1250 : at < Begin - 40) {
						break;
					}

					if (by == "wheel") {
						await page.Mouse.WheelAsync(0, 100 * direction);
					} else {
						await page.Keyboard.PressAsync(direction > 0 ? "ArrowDown" : "ArrowUp");
					}

					await page.WaitForTimeoutAsync(350);
				}

				var reached = await page.EvaluateAsync<Double>("window.scrollY");

				Assert.True(direction > 0 ? reached > Begin + 1250 : reached < Begin - 40, $"Stuck at {reached} going {(direction > 0 ? "down" : "up")}.");
			}
		}

		/// <summary>
		/// Before and after the scene the page scrolls freely.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_OutsideIt_TheScrollIsLeftAlone(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await ScrollTo(page, Begin - 90);
			await page.WaitForTimeoutAsync(600);
			Assert.Equal(Begin - 90, await page.EvaluateAsync<Int32>(Scroll));
			await ScrollTo(page, Begin + 1290);
			await page.WaitForTimeoutAsync(600);
			Assert.Equal(Begin + 1290, await page.EvaluateAsync<Int32>(Scroll));
		}

		/// <summary>
		/// Pressing a step's button on a static page scrolls to that step, forward and back.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task SceneButton_Pressed_GoesToItsStep(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await ScrollTo(page, Begin);
			await Eventually(page, Current, "order");
			await page.Locator("#to-ship").ClickAsync();
			await Eventually(page, Scroll, Begin + 800);
			await Eventually(page, Current, "ship");
			await page.Locator("#to-pack").ClickAsync();
			await Eventually(page, Scroll, Begin + 400);
			await Eventually(page, Current, "pack");
		}

		/// <summary>
		/// The keyboard reaching into a step scrolls to it, or a visitor would be typing in a step that is not shown.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task SceneStep_ReachedByKeyboard_IsScrolledTo(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await ScrollTo(page, Begin);
			await Eventually(page, Current, "order");
			await page.Locator("#to-order").FocusAsync();
			await page.Keyboard.PressAsync("Tab");
			Assert.Equal("to-pack", await page.EvaluateAsync<String>("document.activeElement.id"));
			await Eventually(page, Current, "pack");
			await Eventually(page, Scroll, Begin + 400);
		}

		/// <summary>
		/// Without JavaScript, on a phone, in a window too low, under reduced motion and in a browser without scroll
		/// timelines the scene is plain content: nothing dimmed, nothing stuck, no empty stretch to scroll through.
		/// </summary>
		[Theory]
		[InlineData("chromium", "script")]
		[InlineData("firefox", "script")]
		[InlineData("webkit", "script")]
		[InlineData("chromium", "phone")]
		[InlineData("firefox", "phone")]
		[InlineData("webkit", "phone")]
		[InlineData("chromium", "low")]
		[InlineData("firefox", "low")]
		[InlineData("webkit", "low")]
		[InlineData("chromium", "motion")]
		[InlineData("firefox", "motion")]
		[InlineData("webkit", "motion")]
		[InlineData("chromium", "timelines")]
		[InlineData("firefox", "timelines")]
		[InlineData("webkit", "timelines")]
		public async Task Scene_WhereItCannotBeHeld_IsPlainContent(String engine, String without) {
			var page = await this.Open(engine, "/steps", without switch {
				"script" => new() { JavaScriptEnabled = false },
				"phone" => new() { ViewportSize = new() { Width = 390, Height = 844 } },
				"low" => new() { ViewportSize = new() { Width = 1280, Height = 300 } },
				"motion" => new() { ReducedMotion = ReducedMotion.Reduce },
				_ => new(),
			}, without == "timelines" ? """
				delete window.ViewTimeline;
				window.addEventListener('error', () => document.documentElement.dataset.broken = '');
				window.addEventListener('unhandledrejection', () => document.documentElement.dataset.broken = '');
				""" : null);

			await page.WaitForTimeoutAsync(500);

			Assert.False(await page.EvaluateAsync<Boolean>("document.documentElement.matches('[data-broken]')"), "The script failed.");

			Assert.Equal("order pack ship", await page.EvaluateAsync<String>(Current));
			Assert.Equal("1 1 1", await page.EvaluateAsync<String>("[...document.querySelectorAll('.step')].map(s => getComputedStyle(s).opacity).join(' ')"));
			Assert.Equal(245, await page.EvaluateAsync<Double>("document.querySelector('#scene').parentElement.offsetHeight"));
			Assert.Equal("static", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#scene')).position"));
			Assert.Contains(await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#order-bar')).scale"), new[] { "none", "1", "1 1" });
		}

		/// <summary>
		/// Turning reduced motion on while the scene is held lets it go at once, and off again it is held.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_ReducedMotionTurnedOn_IsLetGo(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
			await Eventually(page, "document.querySelector('#scene').parentElement.offsetHeight", 245);
			await Eventually(page, Current, "order pack ship");
			await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
			await Held(page, "#scene");
		}

		/// <summary>
		/// Each setting does what it says: the top, the lowest window, phones, and the scrolling a step takes, 80vh when
		/// left out. A length that is none, or an ancestor that would keep the scene from sticking, leaves plain content.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_Settings_AreFollowed(String engine) {
			var page = await this.Open(engine, "/steps-options", new() { ViewportSize = new() { Width = 1000, Height = 700 } });

			await Held(page, "#defaults");
			await Eventually(page, Track("#defaults"), 160 + (2 * 560));
			await Eventually(page, Track("#chosen"), 160 + (2 * 350));
			await Eventually(page, Track("#broken"), 160);
			await Eventually(page, Track("#clipped"), 160);
			await Eventually(page, Track("#single"), 80);
			// Under the page's own header, not a sidebar or one that has scrolled away with its section.
			await page.EvaluateAsync("window.scrollTo({ top: document.querySelector('#defaults').parentElement.getBoundingClientRect().top + window.scrollY - 60 + 560, behavior: 'instant' })");
			await Eventually(page, "Math.round(document.querySelector('#defaults').getBoundingClientRect().top)", 60);
			await page.EvaluateAsync("window.scrollTo({ top: document.querySelector('#chosen').parentElement.getBoundingClientRect().top + window.scrollY - 80 + 350, behavior: 'instant' })");
			await Eventually(page, "Math.round(document.querySelector('#chosen').getBoundingClientRect().top)", 80);
			await page.SetViewportSizeAsync(1000, 500);
			await Eventually(page, Track("#defaults"), 160 + (2 * 400));
			await Eventually(page, Track("#chosen"), 160);
			await page.SetViewportSizeAsync(390, 800);
			await Eventually(page, Track("#defaults"), 160);
			await Eventually(page, Track("#chosen"), 160 + (2 * 400));
		}

		/// <summary>
		/// A scene that ends the page, shorter than the screen, would run out of page before its last step is through. Its
		/// steps share the scrolling there is.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_AtTheEndOfThePage_StillFinishes(String engine) {
			var page = await this.Open(engine, "/steps-options", new() { ViewportSize = new() { Width = 1000, Height = 700 } });

			await Held(page, "#last");
			await ScrollTo(page, 100000);
			await Eventually(page, "document.querySelector('#last-two').matches('.bm-current')", true);
			await Eventually(page, "Number(getComputedStyle(document.querySelector('#last')).getPropertyValue('--bm-progress')).toFixed(2)", "1.00");
			await Eventually(page, "document.querySelectorAll('#last .bm-current').length", 1);
		}

		/// <summary>
		/// Content that grows inside the scene, as a late font or image does, makes it taller without shortening a step.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_ContentGrowing_IsMeasuredAgain(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await Held(page, "#scene");
			await page.EvaluateAsync("document.querySelector('#order').style.height = '180px'");
			await Eventually(page, Track("#scene"), 345 + 1200);
		}

		/// <summary>
		/// The page turning interactive while the visitor is in the scene leaves them where they were, with the same step
		/// current, and the page hears which step that is. The page is too short to scroll there while the scene is not held,
		/// and a browser that saw it so would scroll back.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_TurningInteractive_KeepsItsPlace(String engine) {
			var page = await this.Open(engine, "/steps-interactive", new(), """
				new MutationObserver((_, observer) => {
					if (document.querySelector('[data-bm-held]')) {
						observer.disconnect();
						window.first = document.querySelector('#scene');
						window.scrollTo({ top: 1400, behavior: 'instant' });
					}
				}).observe(document, { subtree: true, childList: true, attributes: true });
				""");

			await Interactive(page);
			Assert.True(await page.EvaluateAsync<Boolean>("window.first !== document.querySelector('#scene')"), "The page's markup was not replaced.");
			await Eventually(page, Current, "pack");
			await Eventually(page, Scroll, Begin + 400);
			await Eventually(page, Reached, "1");
		}

		/// <summary>
		/// Reached by enhanced navigation the scene is held too, and GoTo and StepChanged work, both counting from 0.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_GoTo_GoesToTheStep(String engine) {
			var page = await this.Open(engine, "/steps", new());

			await page.EvaluateAsync("window.navigated = true");
			await page.Locator("#to-interactive").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#go') !== null");
			await Interactive(page);
			Assert.True(await page.EvaluateAsync<Boolean>("window.navigated === true"), "The page was loaded, not navigated to.");
			await Held(page, "#scene");
			await page.Locator("#go").ClickAsync();
			await Eventually(page, Scroll, Begin + 800);
			await Eventually(page, Current, "ship");
			await Eventually(page, $"{Reached}.split(',').at(-1)", "2");
		}

		/// <summary>
		/// Where the scene is plain content GoTo still brings the step into view.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_GoToOnAPhone_ShowsTheStep(String engine) {
			var page = await this.Open(engine, "/steps-interactive", new() { ViewportSize = new() { Width = 390, Height = 700 } });

			await Interactive(page);
			await page.Locator("#go").ClickAsync();
			await Eventually(page, "Math.round(document.querySelector('#ship').getBoundingClientRect().top)", 60);
		}

		/// <summary>
		/// What C# changes takes effect: a step added, a shorter step with the visitor kept at the step they were at, and
		/// new classes on the steps without making every step current again.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_ChangedFromCSharp_TakesEffect(String engine) {
			var page = await this.Open(engine, "/steps-interactive", new());

			await Interactive(page);
			await Held(page, "#scene");
			await ScrollTo(page, Begin + 400);
			await Eventually(page, Current, "pack");
			await page.Locator("#mark").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#ship').matches('.marked')");
			await Eventually(page, Current, "pack");
			await page.Locator("#add").ClickAsync();
			await Eventually(page, Track("#scene"), 320 + 1600);
			await page.Locator("#lengthen").ClickAsync();
			await Eventually(page, Track("#scene"), 320 + 800);
			await Eventually(page, Scroll, Begin + 200);
			await Eventually(page, Current, "pack");
		}

		/// <summary>
		/// One step leaves nothing to go through, so the scene is plain content: steps taken away while the page runs let
		/// it go, and brought back it is held again.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scene_LeftWithOneStep_IsPlainContent(String engine) {
			var page = await this.Open(engine, "/steps-interactive", new());

			await Interactive(page);
			await Held(page, "#scene");
			await page.Locator("#few").ClickAsync();
			await Eventually(page, Track("#scene"), 80);
			await Eventually(page, "getComputedStyle(document.querySelector('#scene')).position", "static");
			await Eventually(page, "getComputedStyle(document.querySelector('#order')).getPropertyValue('--bm-progress')", "1");
			await page.Locator("#few").ClickAsync();
			await Held(page, "#scene");
			await Eventually(page, Track("#scene"), 240 + 1200);
			await Eventually(page, Current, "order");
		}

		private const String Current = "[...document.querySelectorAll('[data-bm-step].bm-current')].map(s => s.id).join(' ')";
		private const String Progress = "['#scene', '#order', '#pack', '#ship'].map(s => Number(getComputedStyle(document.querySelector(s)).getPropertyValue('--bm-progress')).toFixed(2)).join(' ')";
		private const String Scroll = "Math.round(window.scrollY / 2) * 2";
		private const String Reached = "document.querySelector('#reached').textContent";

		private static String Track(String scene) {
			return $"Math.round(document.querySelector('{scene}').parentElement.offsetHeight)";
		}

		private static Task Held(IPage page, String scene) {
			return page.WaitForFunctionAsync($"document.querySelector('{scene}').parentElement.matches('[data-bm-held]')", null, new() { Timeout = 8000 });
		}

		private static Task ScrollTo(IPage page, Int32 top) {
			return page.EvaluateAsync($"window.scrollTo({{ top: {top}, behavior: 'instant' }})");
		}

		// A click before the circuit connects is lost, so the button is clicked until it answers.
		private static async Task Interactive(IPage page) {
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 150; attempt++) {
				await page.EvaluateAsync("document.querySelector('#show').click()");
				await page.WaitForTimeoutAsync(200);
			}
		}

		// The value has to arrive, after the scrolling if there is any, and then hold.
		private static async Task Eventually<T>(IPage page, String expression, T expected) {
			var actual = default(T);

			for (var attempt = 0; attempt < 50; attempt++) {
				actual = await page.EvaluateAsync<T>(expression);

				if (EqualityComparer<T>.Default.Equals(actual, expected)) {
					await page.WaitForTimeoutAsync(150);
					actual = await page.EvaluateAsync<T>(expression);

					if (EqualityComparer<T>.Default.Equals(actual, expected)) {
						return;
					}
				}

				await page.WaitForTimeoutAsync(100);
			}

			Assert.Equal(expected, actual);
		}

		private async Task<IPage> Open(String engine, String path, BrowserNewContextOptions options, String? before = null) {
			var browser = await this.host.Browser(engine);
			var context = await browser.NewContextAsync(options);
			var page = await context.NewPageAsync();

			if (before is not null) {
				await page.AddInitScriptAsync(before);
			}

			await page.GotoAsync($"{this.host.BaseUrl}{path}");

			return page;
		}
	}
}
