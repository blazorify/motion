using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Motion.Tests.Browser {
	/// <summary>
	/// An animation tied to a chosen stretch of scroll, measured from another element, in Chromium, Firefox and
	/// WebKit. The example behind all of them is a title in a fixed header that fades in over the last 96px before its
	/// section reaches the top of the screen.
	/// </summary>
	public sealed class ScrollRangeBrowserTests : IClassFixture<HostFixture> {
		private readonly HostFixture host;

		public ScrollRangeBrowserTests(HostFixture host) {
			this.host = host;
		}

		/// <summary>
		/// The range starts and ends where it says, measured from the target and not from the animated element, and
		/// plays back as the visitor scrolls up. The page has a scroll-padding, as a site with a sticky header does,
		/// which browsers otherwise count as the top of the screen.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_FollowsTheTarget(String engine) {
			var page = await this.Open(engine, "/range", new());

			await ScrollTo(page, "#story", -140);
			await AssertOpacity(page, "#title", 0);
			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#title", 0.5);
			await ScrollTo(page, "#story", 0);
			await AssertOpacity(page, "#title", 1);
			await ScrollTo(page, "#story", 300);
			await AssertOpacity(page, "#title", 1);
			await ScrollTo(page, "#story", -72);
			await AssertOpacity(page, "#title", 0.25);
		}

		/// <summary>
		/// The browser moves the animation itself: it is bound to a scroll timeline, not redrawn by a scroll handler.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_IsRunByTheBrowser(String engine) {
			var page = await this.Open(engine, "/range", new(), """
				window.scrollListeners = 0;
				const add = EventTarget.prototype.addEventListener;
				EventTarget.prototype.addEventListener = function (type, ...rest) {
					if (type === 'scroll') {
						window.scrollListeners++;
					}
					return add.call(this, type, ...rest);
				};
				""");

			await page.WaitForFunctionAsync("document.querySelector('#title').getAnimations().some(a => a.timeline instanceof ViewTimeline && a.timeline.subject.id === 'story')");

			Assert.Equal(0, await page.EvaluateAsync<Int32>("window.scrollListeners"));
		}

		/// <summary>
		/// Any CSS length works, here -3em of a 32px font and a calc. Firefox and WebKit take only pixels for a range
		/// from script and reject the rest.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_InRelativeLengths_IsMeasured(String engine) {
			var page = await this.Open(engine, "/range", new());

			await ScrollTo(page, "#story", -72);
			await AssertOpacity(page, "#relative", 0.25);
			await ScrollTo(page, "#story", -24);
			await AssertOpacity(page, "#relative", 0.75);
		}

		/// <summary>
		/// A length relative to the screen is measured again when the window changes size, as when a phone is turned.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_InScreenLengths_FollowsAResize(String engine) {
			var page = await this.Open(engine, "/range", new() { ViewportSize = new() { Width = 1000, Height = 400 } });

			await page.EvaluateAsync("document.querySelector('#title').setAttribute('data-bm-from', '-20vh')");
			await ScrollTo(page, "#story", -40);
			await AssertOpacity(page, "#title", 0.5);
			await page.SetViewportSizeAsync(1000, 800);
			await page.WaitForFunctionAsync("window.innerHeight === 800");
			await page.WaitForTimeoutAsync(200);
			await ScrollTo(page, "#story", -40);
			await AssertOpacity(page, "#title", 0.75);
		}

		/// <summary>
		/// What is left out keeps its meaning: without From and To the target's whole passage plays it, without Target
		/// the element is measured itself.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_LeftOutInPart_FallsBackToThePassage(String engine) {
			var page = await this.Open(engine, "/range", new() { ViewportSize = new() { Width = 1000, Height = 500 } });

			// 600px tall on a 500px screen, the section passes in 1100px and is half way 50px past the top.
			await ScrollTo(page, "#story", 50);
			await AssertOpacity(page, "#whole", 0.5);
			await ScrollTo(page, "#own", -48);
			await AssertOpacity(page, "#own", 0.5);
		}

		/// <summary>
		/// An end before its start ends with the content showing. WebKit would keep it hidden for good.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_EndingBeforeItStarts_StillArrives(String engine) {
			var page = await this.Open(engine, "/range", new());

			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#backwards", 0);
			await ScrollTo(page, "#story", 50);
			await AssertOpacity(page, "#backwards", 1);
		}

		/// <summary>
		/// A target that is not on the page, a selector or a length the browser cannot read: the content shows, and the
		/// animations beside it still play.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_ThatCannotBeFound_LeavesTheContentShowing(String engine) {
			var page = await this.Open(engine, "/range", new());

			await AssertOpacity(page, "#title", 0);
			await AssertOpacity(page, "#missing", 1);
			await AssertOpacity(page, "#selector", 1);
			await AssertOpacity(page, "#length", 1);
		}

		/// <summary>
		/// A visitor who asks for less motion gets the title in place from the start.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_UnderReducedMotion_LeavesTheContentShowing(String engine) {
			var page = await this.Open(engine, "/range", new() { ReducedMotion = ReducedMotion.Reduce });

			await page.WaitForFunctionAsync("document.querySelector('#title').dataset.bmState");
			await AssertOpacity(page, "#title", 1);
			Assert.Equal(0, await page.EvaluateAsync<Int32>("document.querySelector('#title').getAnimations().length"));
		}

		/// <summary>
		/// A browser without scroll timelines shows the title in place, and reports nothing broken.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_WithoutScrollTimelines_LeavesTheContentShowing(String engine) {
			var page = await this.Open(engine, "/range", new(), """
				delete window.ViewTimeline;
				delete window.CSSStyleSheet;
				window.broken = [];
				window.addEventListener('error', e => window.broken.push(e.message));
				window.addEventListener('unhandledrejection', e => window.broken.push(String(e.reason)));
				""");

			await page.WaitForFunctionAsync("document.querySelector('#title').dataset.bmState");
			await AssertOpacity(page, "#title", 1);
			Assert.Equal(String.Empty, await page.EvaluateAsync<String>("window.broken.join()"));
		}

		/// <summary>
		/// Reached by enhanced navigation, a static page's range works as on a full load.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_AfterEnhancedNavigation_FollowsTheTarget(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.EvaluateAsync("window.navigated = true");
			await page.Locator("#to-range").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#title') !== null");
			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#title", 0.5);

			Assert.True(await page.EvaluateAsync<Boolean>("window.navigated === true"), "The page was loaded, not navigated to.");
		}

		/// <summary>
		/// Between two pages alike, enhanced navigation keeps the elements and changes only their attributes. A section
		/// that becomes the target that way is found too.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_TargetPatchedByEnhancedNavigation_IsFound(String engine) {
			var page = await this.Open(engine, "/range-patched/first", new());

			await page.EvaluateAsync("window.section = document.querySelector('.first')");
			await AssertOpacity(page, "#title", 1);
			await page.Locator("#to-second").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('.second') === window.section");
			await ScrollTo(page, ".second", -48);
			await AssertOpacity(page, "#title", 0.5);
		}

		/// <summary>
		/// The interactive copy of the page replaces both the title and its target; the range follows the new target,
		/// where one still bound to the prerendered section would never move again.
		/// </summary>
		[Theory]
		[InlineData("chromium", "/range-interactive")]
		[InlineData("firefox", "/range-interactive")]
		[InlineData("webkit", "/range-interactive")]
		[InlineData("chromium", "/static")]
		[InlineData("firefox", "/static")]
		[InlineData("webkit", "/static")]
		public async Task Range_OnceInteractive_FollowsTheTarget(String engine, String from) {
			var page = await this.OpenInteractive(engine, from);

			await ScrollTo(page, "#story", -140);
			await AssertOpacity(page, "#title", 0);
			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#title", 0.5);
		}

		/// <summary>
		/// A target that arrives later starts the range, and one that leaves lets the content show again.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_TargetArrivingAndLeaving_IsFollowed(String engine) {
			var page = await this.OpenInteractive(engine, "/range-interactive");

			await AssertOpacity(page, "#later", 1);
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#late') !== null");
			await ScrollTo(page, "#late", -48);
			await AssertOpacity(page, "#later", 0.5);
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#late') === null");
			await AssertOpacity(page, "#later", 1);
		}

		/// <summary>
		/// Content above growing, and the target itself changing height, move the range with the target.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_PageChangingSize_MovesWithTheTarget(String engine) {
			var page = await this.OpenInteractive(engine, "/range-interactive");
			var top = await page.EvaluateAsync<Double>("document.querySelector('#story').getBoundingClientRect().top + window.scrollY");

			await page.Locator("#grow").ClickAsync();
			await page.WaitForFunctionAsync($"document.querySelector('#story').getBoundingClientRect().top + window.scrollY > {top} + 100");
			await page.EvaluateAsync("document.querySelector('#story').style.height = '300px'");
			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#title", 0.5);
		}

		/// <summary>
		/// A range changed from C# takes effect on the element already on the page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_ChangedFromCSharp_TakesEffect(String engine) {
			var page = await this.OpenInteractive(engine, "/range-interactive");

			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#title", 0.5);
			await page.Locator("#widen").ClickAsync();
			await AssertOpacity(page, "#title", 0.75);
		}

		/// <summary>
		/// A short section at the end of a page never reaches the top of the screen. The title tied to it is there by the
		/// time the page has scrolled as far as it goes, where it used to stay faded for good.
		/// </summary>
		[Theory]
		[InlineData("chromium", "#title")]
		[InlineData("firefox", "#title")]
		[InlineData("webkit", "#title")]
		[InlineData("chromium", "#open")]
		[InlineData("firefox", "#open")]
		[InlineData("webkit", "#open")]
		public async Task Range_BeyondTheEndOfThePage_EndsWithThePage(String engine, String title) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, title, 0);
			await ScrollToEnd(page, 60);
			await AssertBetween(page, title);
			await ScrollToEnd(page, 0);
			await AssertOpacity(page, title, 1);
		}

		/// <summary>
		/// The last element of the page, moving up as it fades in, makes the page longer until it is in place. It is
		/// measured in place, or it would chase an end the page no longer has.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_MovingTheEndOfThePage_StillArrives(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, "#own", 0);
			await ScrollToEnd(page, 0);
			await AssertOpacity(page, "#own", 1);
		}

		/// <summary>
		/// Where the page cannot scroll even to the start, there is nothing to play and the content shows.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_StartingBeyondTheEndOfThePage_LeavesTheContentShowing(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, "#title", 0);
			await AssertOpacity(page, "#late", 1);
			await ScrollToEnd(page, 0);
			await AssertOpacity(page, "#late", 1);
		}

		/// <summary>
		/// The page growing after it loaded, as more results or a late image do, brings the asked range back within
		/// reach; shrinking again, it ends with the page once more. No window is resized, and the page's own box keeps
		/// its height, as with the common height: 100%.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_PageGrowingAndShrinking_FollowsItsEnd(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, "#late", 1);
			await page.EvaluateAsync("document.querySelector('#after').style.height = '2000px'");
			await AssertOpacity(page, "#late", 0);
			await ScrollTo(page, "#story", -48);
			await AssertOpacity(page, "#late", 0.5);
			await ScrollTo(page, "#story", -360);
			await AssertOpacity(page, "#title", 0.5);
			await page.EvaluateAsync("document.querySelector('#after').style.height = '0px'");
			await ScrollToEnd(page, 0);
			await AssertOpacity(page, "#title", 1);
			await AssertOpacity(page, "#late", 1);
		}

		/// <summary>
		/// A range that moves as the page grows does not let the hidden title flash up for a frame.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_MovingWithThePage_DoesNotFlash(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, "#title", 0);

			var highest = await page.EvaluateAsync<Double>("""
				async () => {
					const title = document.querySelector('#title');
					let highest = 0;
					for (let frame = 0; frame < 40; frame++) {
						if (frame % 4 === 0) {
							document.querySelector('#after').style.height = `${frame * 5}px`;
						}
						// Read once the frame is painted, before the next one starts.
						await new Promise(r => requestAnimationFrame(() => setTimeout(r)));
						highest = Math.max(highest, Number(getComputedStyle(title).opacity));
					}
					return highest;
				}
				""");

			Assert.Equal(0, highest, 0.03);
		}

		/// <summary>
		/// What follows the target being taken off the page, as a list that is filtered, shortens the page too.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_ContentAfterTheTargetRemoved_FollowsThePageEnd(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await page.EvaluateAsync("document.querySelector('#after').insertAdjacentHTML('afterend', '<p id=\"more\" style=\"height: 2000px\">More</p>')");
			await AssertOpacity(page, "#late", 0);
			await page.EvaluateAsync("document.querySelector('#more').remove()");
			await AssertOpacity(page, "#late", 1);
		}

		/// <summary>
		/// In a box that scrolls by itself, the end is the box's own.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Range_BeyondTheEndOfAScrollingBox_EndsWithTheBox(String engine) {
			var page = await this.Open(engine, "/range-end", new());

			await AssertOpacity(page, "#boxed", 0);
			await page.EvaluateAsync("document.querySelector('#box').scrollTop = 350");
			await AssertOpacity(page, "#boxed", 0.5);
			await page.EvaluateAsync("document.querySelector('#box').scrollTop = 400");
			await AssertOpacity(page, "#boxed", 1);
		}

		private async Task<IPage> OpenInteractive(String engine, String from) {
			var page = await this.Open(engine, from, new());

			if (from == "/static") {
				await page.Locator("#to-range-interactive").ClickAsync();
			}

			// A click before the circuit connects is lost, so the button is clicked until it answers.
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 150; attempt++) {
				await page.Locator("#show").ClickAsync();
				await page.WaitForTimeoutAsync(200);
			}

			return page;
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

		private static Task ScrollTo(IPage page, String selector, Int32 past) {
			return page.EvaluateAsync($"window.scrollTo({{ top: document.querySelector('{selector}').getBoundingClientRect().top + window.scrollY + ({past}), behavior: 'instant' }})");
		}

		private static Task ScrollToEnd(IPage page, Int32 before) {
			return page.EvaluateAsync($"window.scrollTo({{ top: document.documentElement.scrollHeight - window.innerHeight - {before}, behavior: 'instant' }})");
		}

		private static async Task AssertBetween(IPage page, String selector) {
			await page.WaitForTimeoutAsync(300);

			Assert.InRange(await page.EvaluateAsync<Double>($"Number(getComputedStyle(document.querySelector('{selector}')).opacity)"), 0.1, 0.9);
		}

		private static async Task AssertOpacity(IPage page, String selector, Double expected) {
			var opacity = Double.NaN;

			// The script and the next frame may still be on their way; the value has to arrive and then hold.
			for (var held = 0; held < 3; held++) {
				for (var attempt = 0; attempt < 50; attempt++) {
					opacity = await page.EvaluateAsync<Double>($"Number(getComputedStyle(document.querySelector('{selector}')).opacity)");

					if (Math.Abs(opacity - expected) <= 0.03) {
						break;
					}

					held = 0;
					await page.WaitForTimeoutAsync(100);
				}

				Assert.Equal(expected, opacity, 0.03);
				await page.WaitForTimeoutAsync(50);
			}
		}
	}
}
