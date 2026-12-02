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
			var page = await this.Open(engine, "/interactive", new());

			// A click before the circuit connects is lost, and nothing on the page says when it has, so click until
			// the element arrives.
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 50; attempt++) {
				await page.Locator("#show").ClickAsync();
				await page.WaitForTimeoutAsync(200);
			}

			await page.WaitForFunctionAsync("document.querySelector('#added')?.getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#added"));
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
