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
			Assert.Equal("visible", await Visibility(page, "#load"));
			Assert.Equal("1", await Opacity(page, "#below"));
		}

		/// <summary>
		/// A load entrance on the first screen is never painted before the script reaches it. It was: shown, hidden by
		/// the script and faded back in, a blink at the top of the page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Load_IsNotShownBeforeItPlays(String engine) {
			var page = await this.Open(engine, "/static", new(), """
				window.shownEarly = false;
				const look = () => {
					const element = document.getElementById('load');
					if (element && !element.dataset.bmState && getComputedStyle(element).visibility === 'visible') {
						window.shownEarly = true;
					}
					if (!element || !element.dataset.bmState) {
						requestAnimationFrame(look);
					}
				};
				requestAnimationFrame(look);
				""");

			await page.WaitForFunctionAsync("document.querySelector('#load').dataset.bmState === 'seen'");

			Assert.False(await page.EvaluateAsync<Boolean>("window.shownEarly"), "The element was painted before it played.");
		}

		/// <summary>
		/// Should the script never arrive, a hidden load entrance shows after a few seconds anyway: content is never
		/// lost to a failed download.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Load_WithoutTheScript_ShowsAfterAWhile(String engine) {
			var browser = await this.host.Browser(engine);
			var context = await browser.NewContextAsync();
			var page = await context.NewPageAsync();

			await page.RouteAsync("**/Blazorify.Motion.*lib.module.js", route => {
				return route.AbortAsync();
			});
			await page.GotoAsync($"{this.host.BaseUrl}/static");

			Assert.Equal("hidden", await Visibility(page, "#load"));

			await page.WaitForFunctionAsync("getComputedStyle(document.querySelector('#load')).visibility === 'visible'", null, new() { Timeout = 5000 });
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

		/// <summary>
		/// An interactive page swaps its prerendered markup for its own copy. The entrance already playing carries on
		/// instead of starting over, a timeline's included, and an element left alone on the first screen stays alone, rather than both
		/// playing a second time as the page turns interactive.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Prerendered_TurningInteractive_DoesNotReplay(String engine) {
			var page = await this.Open(engine, "/interactive", new(), """
				window.swapped = false;
				window.dropped = false;
				window.greeted = false;
				let last = null;
				let highest = 0;
				let toldHighest = 0;
				window.toldDropped = false;
				const look = () => {
					const leaving = document.getElementById('leaving');
					const greeting = document.getElementById('greeting');
					if (leaving) {
						if (last && leaving !== last) {
							window.swapped = true;
						}
						last = leaving;
					}
					// Before the script reaches it the element is hidden, and its opacity says nothing.
					if (leaving && leaving.dataset.bmState) {
						const opacity = Number(getComputedStyle(leaving).opacity);
						if (opacity < highest - 0.05) {
							window.dropped = true;
						}
						highest = Math.max(highest, opacity);
					}
					const told = document.querySelector('#told[data-bm-state] [data-bm-enter]');
					if (told) {
						const opacity = Number(getComputedStyle(told).opacity);
						if (opacity < toldHighest - 0.05) {
							window.toldDropped = true;
						}
						toldHighest = Math.max(toldHighest, opacity);
					}
					if (greeting && greeting.getAnimations().length > 0) {
						window.greeted = true;
					}
					requestAnimationFrame(look);
				};
				requestAnimationFrame(look);
				""");

			await page.WaitForFunctionAsync("window.swapped");
			await page.WaitForTimeoutAsync(500);

			Assert.False(await page.EvaluateAsync<Boolean>("window.dropped"), "The entrance started over.");
			Assert.False(await page.EvaluateAsync<Boolean>("window.greeted"), "The element in view played.");
			Assert.False(await page.EvaluateAsync<Boolean>("window.toldDropped"), "The timeline started over.");
		}

		/// <summary>
		/// An entrance the interactive page re-creates, as a new <c>@key</c> does, plays again. It looked like the
		/// prerendered copy being swapped and was left alone: Website's "play again" buttons on /motion did nothing.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_Recreated_PlaysAgain(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.WaitForFunctionAsync("document.querySelector('#replayed').getAnimations().length === 0");
			await page.EvaluateAsync("window.before = document.querySelector('#replayed')");
			await page.Locator("#again").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#replayed') !== window.before");

			Assert.Equal("running", await PlayState(page, "#replayed"));
		}

		/// <summary>
		/// Reached by enhanced navigation, the page's prerendered markup arrives in place of the old page's, and is then
		/// swapped for the interactive copy like on a first load: the entrance carries on rather than starting over.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task EnhancedNavigation_TurningInteractive_DoesNotReplay(String engine) {
			var page = await this.Open(engine, "/static", new());

			await page.EvaluateAsync("""
				() => {
					window.navigated = true;
					window.swapped = false;
					window.restarted = false;
					let last = null;
					let reached = 0;
					let replaced = false;
					const look = () => {
						const leaving = document.getElementById('leaving');
						if (leaving && last && leaving !== last) {
							replaced = true;
						}
						last = leaving ?? last;
						const time = leaving?.getAnimations()[0]?.currentTime ?? null;
						if (time !== null) {
							// The copy's entrance has to be as far along as the one it replaced, give or take the timer's rounding.
							if (replaced && !window.swapped) {
								window.swapped = true;
								window.restarted = time < reached - 8;
							}
							reached = time;
						}
						requestAnimationFrame(look);
					};
					requestAnimationFrame(look);
				}
				""");
			await page.Locator("#to-interactive").ClickAsync();
			await page.WaitForFunctionAsync("window.swapped");
			await page.WaitForTimeoutAsync(500);

			Assert.True(await page.EvaluateAsync<Boolean>("window.navigated === true"), "The page was loaded, not navigated to.");
			Assert.False(await page.EvaluateAsync<Boolean>("window.restarted"), "The entrance started over.");
		}

		/// <summary>
		/// The script is downloaded once. C# importing it by its plain path while Blazor loaded it by its fingerprinted
		/// one fetched it twice, and ran two copies that shared nothing.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Play_FromCSharp_UsesTheScriptAlreadyLoaded(String engine) {
			var browser = await this.host.Browser(engine);
			var context = await browser.NewContextAsync();
			var page = await context.NewPageAsync();
			var downloads = 0;

			page.Request += (_, request) => {
				if (request.Url.Contains("Blazorify.Motion") && request.Url.EndsWith("lib.module.js")) {
					downloads++;
				}
			};
			await page.GotoAsync($"{this.host.BaseUrl}/interactive");

			for (var attempt = 0; await page.EvaluateAsync<Int32>("document.querySelector('#form').getAnimations().length") == 0 && attempt < 50; attempt++) {
				await page.Locator("#shake").ClickAsync();
				await page.WaitForTimeoutAsync(200);
			}

			Assert.Equal("running", await PlayState(page, "#form"));
			Assert.Equal(1, downloads);
		}

		/// <summary>
		/// A timeline plays its entrances in turn, each as the one before ends, and At moves one against that: the
		/// subtitle set to -200 starts 200 milliseconds before the headline ends.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_PlaysEntrancesInTurn(String engine) {
			var page = await this.Open(engine, "/timeline", new());

			await page.WaitForFunctionAsync("[...document.querySelectorAll('#first [data-bm-enter]')].every(e => e.getAnimations().length > 0)");

			var starts = await Starts(page, "#first");

			Assert.Equal([0, 800, 1800], starts);
			Assert.Equal("running", await PlayState(page, "#first [data-bm-enter]"));
		}

		/// <summary>
		/// Under reduced motion each entrance is cut to a short fade, and the sequence closes up with it rather than
		/// leaving gaps where the movement was.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_UnderReducedMotion_ClosesUp(String engine) {
			var page = await this.Open(engine, "/timeline", new() { ReducedMotion = ReducedMotion.Reduce });

			await page.WaitForFunctionAsync("[...document.querySelectorAll('#first [data-bm-enter]')].every(e => e.getAnimations().length > 0)");

			var starts = await Starts(page, "#first");

			Assert.Equal([0, 0, 200], starts);
		}

		/// <summary>
		/// A timeline below the fold waits, every entrance in it, the one marked to play on load included: inside a
		/// timeline only the timeline's trigger counts.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_View_PlaysWhenScrolledIntoView(String engine) {
			var page = await this.Open(engine, "/timeline", new());

			await page.WaitForFunctionAsync("[...document.querySelectorAll('#below [data-bm-enter]')].every(e => e.getAnimations().length > 0)");

			Assert.True(await page.EvaluateAsync<Boolean>("[...document.querySelectorAll('#below [data-bm-enter]')].every(e => e.getAnimations().every(a => a.playState === 'paused'))"), "An entrance played before its timeline.");

			await page.Locator("#below").ScrollIntoViewIfNeededAsync();
			await page.WaitForFunctionAsync("[...document.querySelectorAll('#below [data-bm-enter]')].every(e => e.getAnimations()[0].playState === 'running')");
		}

		/// <summary>
		/// A timeline already in view when the page loads is left as it is, as a single entrance is.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_InViewAtLoad_IsLeftAlone(String engine) {
			var page = await this.Open(engine, "/timeline", new());

			await page.WaitForFunctionAsync("document.querySelector('#first [data-bm-enter]').getAnimations().length > 0");

			Assert.Equal(0, await page.EvaluateAsync<Int32>("document.querySelector('#intro [data-bm-enter]').getAnimations().length"));
		}

		/// <summary>
		/// Pinned, the timeline holds still at the top while the scroll plays its entrances in turn, each over its
		/// share of the pinned stretch: a third each for three entrances of the same length.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_Pinned_ScrollPlaysItInTurn(String engine) {
			var page = await this.Open(engine, "/scene", new());

			await page.WaitForFunctionAsync("document.querySelector('#pinned [data-bm-enter]').getAnimations().length > 0");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#pinned').parentElement.offsetTop + window.innerHeight * 0.5)");
			await page.WaitForTimeoutAsync(200);
			var early = await Progress(page, "#pinned");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#pinned').parentElement.offsetTop + window.innerHeight * 1.5)");
			await page.WaitForTimeoutAsync(200);
			var middle = await Progress(page, "#pinned");
			var top = await page.EvaluateAsync<Double>("document.querySelector('#pinned').getBoundingClientRect().top");

			Assert.Equal(0.5, early[0], 0.1);
			Assert.Equal(0, early[1]);
			Assert.Equal(1, middle[0]);
			Assert.Equal(0.5, middle[1], 0.1);
			Assert.Equal(0, middle[2]);
			Assert.Equal(0, top, 1);
		}

		/// <summary>
		/// Not pinned, the timeline's passage across the screen plays it, forward as it rises and back as it sinks:
		/// early in its passage the first entrance is under way and the second has not started.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_Scroll_FollowsItsPassage(String engine) {
			var page = await this.Open(engine, "/scene", new());

			await page.WaitForFunctionAsync("document.querySelector('#story [data-bm-enter]').getAnimations().length > 0");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#story').offsetTop - window.innerHeight * 0.8)");
			await page.WaitForTimeoutAsync(200);
			var early = await Progress(page, "#story");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#story').offsetTop - window.innerHeight * 0.6)");
			await page.WaitForTimeoutAsync(200);
			var later = await Progress(page, "#story");

			await page.EvaluateAsync("window.scrollTo(0, document.querySelector('#story').offsetTop - window.innerHeight * 0.8)");
			await page.WaitForTimeoutAsync(200);
			var back = await Progress(page, "#story");

			Assert.True(later[0] > early[0], $"Progress went from {early[0]} to {later[0]} scrolling down.");
			Assert.Equal(early[0], back[0], 0.02);
			Assert.Equal(0, later[1]);
		}

		/// <summary>
		/// Play on a timeline reference plays its sequence again from the start, after it has finished.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Timeline_Play_FromAReference_PlaysAgain(String engine) {
			var page = await this.OpenInteractive(engine);

			await page.WaitForFunctionAsync("document.querySelector('#told [data-bm-enter]').getAnimations().length === 0");
			await page.Locator("#retell").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#told [data-bm-enter]').getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#told [data-bm-enter]"));
		}

		/// <summary>
		/// On a WebAssembly page the exit is played by the same script, called from the browser's own .NET, and the
		/// element is removed only once it ends. Exits had been proven on Server alone.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WebAssembly_Exit_PlaysBeforeTheElementIsRemoved(String engine) {
			var page = await this.OpenInteractive(engine, "/wasm");

			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().some(a => a.effect.getComputedTiming().fill === 'forwards')");

			Assert.Equal("running", await PlayState(page, "#leaving"));

			await page.WaitForFunctionAsync("document.querySelector('#leaving') === null");
		}

		/// <summary>
		/// On a WebAssembly page, shown again while its exit plays, the element stays and ends fully visible.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WebAssembly_Exit_ShownAgainMidway_StaysVisible(String engine) {
			var page = await this.OpenInteractive(engine, "/wasm");

			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().some(a => a.effect.getComputedTiming().fill === 'forwards')");
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving').getAnimations().every(a => a.effect.getComputedTiming().fill !== 'forwards')");
			await page.WaitForTimeoutAsync(1200);

			Assert.Equal("1", await Opacity(page, "#leaving"));
		}

		/// <summary>
		/// On a WebAssembly page, Play on a timeline reference plays its sequence again after it has finished.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WebAssembly_Timeline_Play_PlaysAgain(String engine) {
			var page = await this.OpenInteractive(engine, "/wasm");

			await page.WaitForFunctionAsync("document.querySelector('#told [data-bm-enter]').getAnimations().length === 0");
			await page.Locator("#retell").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#told [data-bm-enter]').getAnimations().length > 0");

			Assert.Equal("running", await PlayState(page, "#told [data-bm-enter]"));
		}

		private async Task<IPage> OpenInteractive(String engine, String path = "/interactive") {
			var page = await this.Open(engine, path, new());

			// A click before the circuit connects is lost, and nothing on the page says when it has, so the first
			// button, which reveals an element, is clicked until it does. WebAssembly downloads the runtime first.
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 150; attempt++) {
				await page.Locator("#show").ClickAsync();
				await page.WaitForTimeoutAsync(200);
			}

			return page;
		}

		private async Task<IPage> Open(String engine, String path, BrowserNewContextOptions options, String? watch = null) {
			var browser = await this.host.Browser(engine);
			var context = await browser.NewContextAsync(options);
			var page = await context.NewPageAsync();

			if (watch is not null) {
				await page.AddInitScriptAsync(watch);
			}

			await page.GotoAsync($"{this.host.BaseUrl}{path}");

			return page;
		}

		private static Task<String> Opacity(IPage page, String selector) {
			return page.EvaluateAsync<String>($"getComputedStyle(document.querySelector('{selector}')).opacity");
		}

		private static Task<Double[]> Progress(IPage page, String timeline) {
			return page.EvaluateAsync<Double[]>($"[...document.querySelectorAll('{timeline} [data-bm-enter]')].map(e => e.getAnimations()[0].effect.getComputedTiming().progress ?? 0)");
		}

		private static Task<Int32[]> Starts(IPage page, String timeline) {
			return page.EvaluateAsync<Int32[]>($"[...document.querySelectorAll('{timeline} [data-bm-enter]')].map(e => Math.round(e.getAnimations()[0].effect.getTiming().delay))");
		}

		private static Task<String> Visibility(IPage page, String selector) {
			return page.EvaluateAsync<String>($"getComputedStyle(document.querySelector('{selector}')).visibility");
		}

		private static Task<String> PlayState(IPage page, String selector) {
			return page.EvaluateAsync<String>($"document.querySelector('{selector}').getAnimations()[0].playState");
		}
	}
}
