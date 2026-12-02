using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Motion.Tests.Browser {
	/// <summary>
	/// What only a real browser shows: whether and when the script plays each animation, in Chromium, Firefox and
	/// WebKit, the engines behind the browsers the library supports. The test pages run each animation for two
	/// seconds, so it is still playing when it is looked at.
	/// </summary>
	public sealed class AnimateBrowserTests : IClassFixture<HostFixture> {
		private readonly HostFixture host;

		public AnimateBrowserTests(HostFixture host) {
			this.host = host;
		}

		/// <summary>
		/// With JavaScript off every element is fully visible, the one below the fold included: content never depends
		/// on the script, which a crawler or a failed download would otherwise turn into a blank page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WithoutJavaScript_ContentIsVisible(String engine) {
			var page = await this.Open(engine, "/static", new() { JavaScriptEnabled = false });

			Assert.Equal("1", await Opacity(page, "#load"));
			Assert.Equal("1", await Opacity(page, "#below"));
		}

		/// <summary>
		/// A load animation plays as soon as the script finds it, from its first frame.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Load_PlaysOnArrival(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.WaitForFunctionAsync("document.querySelector('#load').getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#load"));
			Assert.True(Double.Parse(await Opacity(page, "#load")) < 1, "The element is already fully visible.");
		}

		/// <summary>
		/// An element below the fold waits hidden at its first frame, and plays once it is scrolled into view.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task View_PlaysWhenScrolledIntoView(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.WaitForFunctionAsync("document.querySelector('#below').getAnimations().length > 0");

			Assert.Equal("paused", await PlayState(page, "#below"));
			Assert.Equal("0", await Opacity(page, "#below"));

			await page.Locator("#below").ScrollIntoViewIfNeededAsync();
			await page.WaitForFunctionAsync("document.querySelector('#below').getAnimations()[0].playState === 'running'");
		}

		/// <summary>
		/// An element already in view when the page loads is left as it is, so the first screen never blinks out and
		/// fades back in.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task View_InViewAtLoad_IsLeftAlone(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.WaitForFunctionAsync("document.querySelector('#load').getAnimations().length > 0");

			Assert.Equal(0, await page.EvaluateAsync<Int32>("document.querySelector('#above').getAnimations().length"));
			Assert.Equal("1", await Opacity(page, "#above"));
		}

		/// <summary>
		/// With a stagger each child plays in turn, the given number of milliseconds after the one before.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Stagger_PlaysChildrenInTurn(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.WaitForFunctionAsync("document.querySelector('#stagger li').getAnimations().length > 0");

			var delays = await page.EvaluateAsync<Double[]>("[...document.querySelectorAll('#stagger li')].map(li => li.getAnimations()[0].effect.getTiming().delay)");

			Assert.Equal([0d, 80d, 160d], delays);
		}

		/// <summary>
		/// When the visitor asks for reduced motion, the element still fades in but no longer moves.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task ReducedMotion_FadesWithoutMoving(String engine) {
			var page = await this.Open(engine, "/static", new() { ReducedMotion = ReducedMotion.Reduce });

			await page.WaitForFunctionAsync("document.querySelector('#load').getAnimations().length > 0");

			var frames = await page.EvaluateAsync<String[]>("document.querySelector('#load').getAnimations()[0].effect.getKeyframes().map(k => Object.keys(k).join(' '))");

			Assert.All(frames, f => {
				Assert.Contains("opacity", f);
				Assert.DoesNotContain("transform", f);
			});
		}

		/// <summary>
		/// An element an interactive page adds after loading, such as content revealed by a click, plays as it
		/// arrives.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_AddedElement_Plays(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.WaitForFunctionAsync("document.querySelector('#added')?.getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#added"));
		}

		/// <summary>
		/// Hovering plays the hover state forward and leaving plays it back, on one animation the element keeps:
		/// creating one per pointer event would pile them up on a busy page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Hover_PlaysForwardAndBack(String engine) {
			var page = await this.Open(engine, "/hover", new());

			await page.WaitForFunctionAsync("document.querySelector('#lift').dataset.bmState === 'seen'");
			await page.Locator("#lift").HoverAsync();
			await page.WaitForFunctionAsync("document.querySelector('#lift').getAnimations()[0]?.playbackRate === 1");
			await page.Mouse.MoveAsync(0, 0);
			await page.WaitForFunctionAsync("document.querySelector('#lift').getAnimations()[0].playbackRate === -1");
			await page.Locator("#lift").HoverAsync();

			Assert.Equal(1, await page.EvaluateAsync<Int32>("document.querySelector('#lift').getAnimations().length"));
		}

		/// <summary>
		/// Pressing plays the press state, from the keyboard as well as the pointer, and letting go plays it back.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Press_PlaysWhileHeld(String engine) {
			var page = await this.Open(engine, "/hover", new());

			await page.WaitForFunctionAsync("document.querySelector('#push').dataset.bmState === 'seen'");
			await page.Locator("#push").HoverAsync();
			await page.Mouse.DownAsync();
			await page.WaitForFunctionAsync("document.querySelector('#push').getAnimations()[0]?.playbackRate === 1");
			await page.Mouse.UpAsync();
			await page.WaitForFunctionAsync("document.querySelector('#push').getAnimations()[0].playbackRate === -1");

			await page.Locator("#push").FocusAsync();
			await page.Keyboard.DownAsync("Space");
			await page.WaitForFunctionAsync("document.querySelector('#push').getAnimations()[0].playbackRate === 1");
			await page.Keyboard.UpAsync("Space");
			await page.WaitForFunctionAsync("document.querySelector('#push').getAnimations()[0].playbackRate === -1");
		}

		/// <summary>
		/// Under reduced motion a hover state that only moves does nothing at all.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Hover_UnderReducedMotion_DoesNotMove(String engine) {
			var page = await this.Open(engine, "/hover", new() { ReducedMotion = ReducedMotion.Reduce });

			await page.WaitForFunctionAsync("document.querySelector('#lift').dataset.bmState === 'seen'");
			await page.Locator("#lift").HoverAsync();
			await page.WaitForTimeoutAsync(300);

			Assert.Equal(0, await page.EvaluateAsync<Int32>("document.querySelector('#lift').getAnimations().length"));
		}

		/// <summary>
		/// A scroll animation's progress follows the element across the viewport: further along as the page scrolls
		/// down, back again as it scrolls up.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Scroll_FollowsTheScrollPosition(String engine) {
			var page = await this.Open(engine, "/scroll", new());
			var progress = "document.querySelector('#scrolled').getAnimations()[0].effect.getComputedTiming().progress";

			await page.WaitForFunctionAsync("document.querySelector('#scrolled').getAnimations().length > 0");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#scrolled').offsetTop - window.innerHeight * 0.8)");
			await page.WaitForTimeoutAsync(200);
			var early = await page.EvaluateAsync<Double>(progress);

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#scrolled').offsetTop - window.innerHeight * 0.3)");
			await page.WaitForTimeoutAsync(200);
			var later = await page.EvaluateAsync<Double>(progress);

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#scrolled').offsetTop - window.innerHeight * 0.8)");
			await page.WaitForTimeoutAsync(200);
			var back = await page.EvaluateAsync<Double>(progress);

			Assert.True(later > early, $"Progress went from {early} to {later} scrolling down.");
			Assert.Equal(early, back, 0.02);
		}

		/// <summary>
		/// Hidden with an exit, the element stays on the page while the exit plays, and is removed once it ends.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Exit_PlaysBeforeTheElementIsRemoved(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().some(a => a.effect.getComputedTiming().fill === 'forwards')");

			Assert.Equal("running", await PlayState(page, "#leaving"));

			await page.WaitForFunctionAsync("document.querySelector('#leaving') === null");
		}

		/// <summary>
		/// Shown again while its exit is playing, the element stays and ends fully visible, not stuck half faded.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Exit_ShownAgainMidway_StaysVisible(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().some(a => a.effect.getComputedTiming().fill === 'forwards')");
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().every(a => a.effect.getComputedTiming().fill !== 'forwards')");
			await page.WaitForTimeoutAsync(1200);

			Assert.Equal("1", await Opacity(page, "#leaving"));
		}

		/// <summary>
		/// Play on a component reference runs the animation on that component's element.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Play_FromAReference_Animates(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.Locator("#shake").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#form').getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#form"));
		}

		/// <summary>
		/// The injected service animates any element a page holds a reference to.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Play_FromTheService_Animates(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.Locator("#pulse").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#card').getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#card"));
		}

		private async Task<IPage> OpenInteractive(String engine) {
			var page = await this.Open(engine, "/interactive", new());

			// A click before the circuit connects is lost, and nothing on the page says when it has, so the first
			// button, which reveals an element, is clicked until it does.
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 50; attempt++) {
				await page.Locator("#show").ClickAsync();
				await page.WaitForTimeoutAsync(200);
			}

			return page;
		}

		private async Task<IPage> Open(String engine, String path, BrowserNewContextOptions options) {
			var browser = await this.host.Browser(engine);
			var context = await browser.NewContextAsync(options);
			var page = await context.NewPageAsync();

			await page.GotoAsync($"{this.host.BaseUrl}{path}");

			return page;
		}

		private static Task<String> Opacity(IPage page, String selector) {
			return page.EvaluateAsync<String>($"getComputedStyle(document.querySelector('{selector}')).opacity");
		}

		private static Task<String> PlayState(IPage page, String selector) {
			return page.EvaluateAsync<String>($"document.querySelector('{selector}').getAnimations()[0].playState");
		}
	}
}
