using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Motion.Tests.Browser {
	/// <summary>
	/// A page without motion gets only the small starter, and the script that animates arrives with the first element
	/// that needs it, however that element gets on the page, in Chromium, Firefox and WebKit.
	/// </summary>
	public sealed class OnDemandBrowserTests : BrowserTests {
		private const String Script = "**/_content/Blazorify.Motion/motion*.js*";

		// Keeps what the library itself listens to and observes, told apart by the file the call comes from.
		private const String Watch = """
			window.kept = [];
			const ours = () => new Error().stack.includes('_content/Blazorify.Motion/');
			const listen = EventTarget.prototype.addEventListener;
			EventTarget.prototype.addEventListener = function (name, ...rest) {
				if (ours()) window.kept.push(name);
				return listen.call(this, name, ...rest);
			};
			for (const observer of ['MutationObserver', 'IntersectionObserver', 'ResizeObserver']) {
				const observe = window[observer].prototype.observe;
				window[observer].prototype.observe = function (...args) {
					if (ours()) window.kept.push(observer);
					return observe.apply(this, args);
				};
			}
			""";

		// Whether an element showed in full before its entrance hid it. Read after the frame is painted.
		private const String Flash = """
			window.flashed = [];
			window.found = [];
			const look = () => {
				for (const id of ['above', 'load', 'entering', 'form', 'streamed']) {
					const element = document.getElementById(id);
					if (element) {
						const style = getComputedStyle(element);
						if (!window.found.includes(id)) window.found.push(id);
						if (style.visibility === 'visible' && Number(style.opacity) === 1 && !window.settled) window.flashed.push(id);
					}
				}
				requestAnimationFrame(() => setTimeout(look));
			};
			requestAnimationFrame(look);
			""";

		// Keeps what had shown and went away again, by id.
		private const String Lost = """
			window.shown = [];
			window.lost = [];
			const watch = () => {
				for (const element of document.querySelectorAll('[data-bm-enter][id]')) {
					const visible = getComputedStyle(element).visibility === 'visible' && getComputedStyle(element).opacity === '1';
					if (visible && !window.shown.includes(element.id)) window.shown.push(element.id);
					if (!visible && window.shown.includes(element.id) && !window.lost.includes(element.id)) window.lost.push(element.id);
				}
				requestAnimationFrame(() => setTimeout(watch));
			};
			requestAnimationFrame(watch);
			""";

		// Lets the script the page is kept waiting for through.
		private Action release = () => { };

		public OnDemandBrowserTests(HostFixture host) : base(host) {
		}

		/// <summary>
		/// Every page of a site downloaded and ran the whole script, those that never move included.
		/// </summary>
		[Theory]
		[InlineData("chromium", "/plain")]
		[InlineData("firefox", "/plain")]
		[InlineData("webkit", "/plain")]
		[InlineData("chromium", "/plain-interactive")]
		[InlineData("firefox", "/plain-interactive")]
		[InlineData("webkit", "/plain-interactive")]
		[InlineData("chromium", "/plain-wasm")]
		[InlineData("firefox", "/plain-wasm")]
		[InlineData("webkit", "/plain-wasm")]
		public async Task WithoutMotion_OnlyTheStarterRuns(String engine, String path) {
			var (page, downloads) = await this.Open(engine, path, Watch);

			if (path == "/plain") {
				await page.WaitForFunctionAsync("window.blazorifyMotion");
			} else {
				await Interactive(page);
			}

			await page.WaitForTimeoutAsync(500);

			Assert.Empty(downloads);
			Assert.Empty(await page.EvaluateAsync<String[]>("window.kept"));
		}

		/// <summary>
		/// A page with motion downloads the script once, and once only as the visitor goes from page to page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WithMotion_TheScriptIsDownloadedOnce(String engine) {
			var (page, downloads) = await this.Open(engine, "/static");

			await page.WaitForFunctionAsync("document.querySelector('#load').dataset.bmState === 'seen'");
			await page.Locator("#to-interactive").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving')?.dataset.bmState === 'seen'");

			Assert.Single(downloads);
		}

		/// <summary>
		/// Going from a page without motion to one with a scene holds the scene, and its buttons answer.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task EnhancedNavigation_ToAScene_HoldsIt(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain");

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.EvaluateAsync("window.navigated = true");
			await page.Locator("#to-steps").ClickAsync();
			await Held(page);
			await page.EvaluateAsync("document.querySelector('#to-ship').click()");
			await page.WaitForFunctionAsync("document.querySelector('#ship').matches('.bm-current') && window.scrollY > 1700");

			Assert.True(await page.EvaluateAsync<Boolean>("window.navigated === true"), "The page was loaded, not navigated to.");
			Assert.Single(downloads);
		}

		/// <summary>
		/// Entrances on a page reached from one without motion all play, those in view included, and none shows and
		/// vanishes while the script is on its way.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task EnhancedNavigation_ToEntrances_PlaysThemWithoutAFlash(String engine) {
			var (page, _) = await this.Open(engine, "/plain", Flash, held: true);

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.Locator("#to-static").ClickAsync();
			await page.WaitForFunctionAsync("window.found.length === 2");
			await page.WaitForTimeoutAsync(300);
			this.release();
			await page.WaitForFunctionAsync("['above', 'load'].every(i => document.getElementById(i)?.getAnimations().some(a => a.playState === 'running' && a.effect.getComputedTiming().duration === 2000))");
			await page.EvaluateAsync("window.settled = true");

			Assert.Equal(["above", "load"], (await page.EvaluateAsync<String[]>("window.found")).Order());
			Assert.Empty(await page.EvaluateAsync<String[]>("window.flashed"));
		}

		/// <summary>
		/// The first motion of the page is added by a click, long after the page loaded: it plays, without showing first,
		/// and an input inside it can take the focus while the script is still on its way.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_FirstEntrance_PlaysWithoutAFlash(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain-interactive", Flash, held: true);

			await Interactive(page);
			await page.Locator("#enter").ClickAsync();
			await page.WaitForFunctionAsync("document.activeElement?.id === 'name'", null, new() { Timeout = 5000 });
			Assert.False(await page.EvaluateAsync<Boolean>("'bmState' in document.querySelector('#form').dataset"), "The script had already arrived.");
			await page.WaitForTimeoutAsync(300);
			this.release();
			await page.WaitForFunctionAsync("['entering', 'form'].every(i => document.getElementById(i)?.getAnimations().some(a => a.playState === 'running' && a.effect.getComputedTiming().duration === 2000))");
			await page.EvaluateAsync("window.settled = true");

			Assert.Empty(await page.EvaluateAsync<String[]>("window.flashed"));
			Assert.Single(downloads);
		}

		/// <summary>
		/// The first scene of the page is added by a click: it is held, C# hears its steps and can scroll to one.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_FirstScene_IsHeldAndHeard(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain-interactive");

			await Interactive(page);
			await page.Locator("#tell").ClickAsync();
			await Held(page);
			await page.Locator("#go").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#reached').textContent.endsWith('2')");

			Assert.Single(downloads);
		}

		/// <summary>
		/// The first scene of a WebAssembly page, added by a click, is held with nothing else asked of it.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WebAssembly_FirstScene_IsHeld(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain-wasm");

			await Interactive(page);
			Assert.Empty(downloads);
			await page.Locator("#tell").ClickAsync();
			await Held(page);

			Assert.Single(downloads);
		}

		/// <summary>
		/// A first scene in WebAssembly is held, and GoTo asked for as it is added, before the script can have arrived,
		/// is answered once it has.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WebAssembly_FirstScene_IsHeldAndGoesToAStep(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain-wasm", held: true);

			await Interactive(page);
			await page.Locator("#tell").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#scene')");
			await page.Locator("#go").ClickAsync();
			await page.WaitForTimeoutAsync(300);
			this.release();
			await Held(page);
			await page.WaitForFunctionAsync("document.querySelector('#ship').matches('.bm-current') && window.scrollY > 1700");

			Assert.Single(downloads);
		}

		/// <summary>
		/// The service animates a plain element on a page with no motion of its own. Asked twice while the script is on
		/// its way, both play, and it is downloaded and started once.
		/// </summary>
		[Theory]
		[InlineData("chromium", "/plain-interactive")]
		[InlineData("firefox", "/plain-interactive")]
		[InlineData("webkit", "/plain-interactive")]
		[InlineData("chromium", "/plain-wasm")]
		[InlineData("firefox", "/plain-wasm")]
		[InlineData("webkit", "/plain-wasm")]
		public async Task Play_OnAPlainElement_BringsTheScript(String engine, String path) {
			var (page, downloads) = await this.Open(engine, path, held: true);
			var errors = new List<String>();

			// Started a second time, the script fails on what it has already registered.
			page.Console += (_, message) => {
				if (message.Type == "error") {
					errors.Add(message.Text);
				}
			};

			await Interactive(page);
			await page.EvaluateAsync("() => { document.querySelector('#pulse').click(); document.querySelector('#pulse').click(); }");
			await page.WaitForTimeoutAsync(300);
			this.release();
			await page.WaitForFunctionAsync("document.querySelector('#card').getAnimations().filter(a => a.playState === 'running').length === 2");

			Assert.Single(downloads);
			Assert.Empty(errors);
		}

		/// <summary>
		/// Hidden and shown again before the script arrived, the element stays and ends fully visible; hidden for good,
		/// it plays its exit and leaves.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Exit_BeforeTheScriptArrived_StillAnswers(String engine) {
			var (page, _) = await this.Open(engine, "/plain-interactive", held: true);

			await Interactive(page);
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForTimeoutAsync(200);
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForTimeoutAsync(200);
			this.release();
			await page.WaitForTimeoutAsync(2000);

			Assert.Equal("1", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#leaving')).opacity"));

			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving')?.getAnimations().length > 0");
			await page.WaitForFunctionAsync("document.querySelector('#leaving') === null");
		}

		/// <summary>
		/// Should the script fail to load, content shows at once, an element told to leave leaves, and the page goes on
		/// answering.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WhenTheScriptFails_ContentShowsAndThePageGoesOn(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain-interactive", fails: true);

			await Interactive(page);
			await page.Locator("#enter").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#entering') && getComputedStyle(document.querySelector('#entering')).opacity === '1'", null, new() { Timeout = 2000 });
			await page.WaitForFunctionAsync("getComputedStyle(document.querySelector('#form')).visibility === 'visible' && getComputedStyle(document.querySelector('#form')).opacity === '1'", null, new() { Timeout = 1000 });
			await page.Locator("#pulse").ClickAsync();
			await page.Locator("#toggle").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#leaving') === null");
			await page.Locator("#tell").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelectorAll('.step.bm-current').length === 3");

			Assert.NotEmpty(downloads);
			Assert.Equal("none", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#blazor-error-ui') ?? document.createElement('i')).display || 'none'"));
		}

		/// <summary>
		/// A script that never answers leaves nothing hidden either: what waited for it shows after a few seconds.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WhenTheScriptHangs_ContentShowsAfterAWhile(String engine) {
			var (page, _) = await this.Open(engine, "/plain", held: true);

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.Locator("#to-static").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#above') && getComputedStyle(document.querySelector('#above')).opacity === '0'");
			await page.WaitForFunctionAsync("['above', 'load', 'below'].every(i => { const s = getComputedStyle(document.getElementById(i)); return s.opacity === '1' && s.visibility === 'visible'; })", null, new() { Timeout = 5000 });
		}

		/// <summary>
		/// What was shown because the script took too long stays as it is when the script arrives after all. It vanished
		/// and played, in front of a visitor already reading it.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task EnhancedNavigation_WhenTheScriptIsLate_WhatShowsStays(String engine) {
			var (page, _) = await this.Open(engine, "/plain", Lost, held: true);

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.Locator("#to-static").ClickAsync();
			await Shown(page, "above", "load");
			// Past the moment the starter stops waiting, which is a little after a load entrance shows by its own style.
			await page.WaitForTimeoutAsync(1500);
			this.release();
			await StaysShown(page, "above", "load");
		}

		/// <summary>
		/// The same for what a click adds to an interactive page.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_WhenTheScriptIsLate_WhatShowsStays(String engine) {
			var (page, _) = await this.Open(engine, "/plain-interactive", Lost, held: true);

			await Interactive(page);
			await page.Locator("#enter").ClickAsync();
			await Shown(page, "entering", "form");
			// Past the moment the starter stops waiting, which is a little after a load entrance shows by its own style.
			await page.WaitForTimeoutAsync(1500);
			this.release();
			await StaysShown(page, "entering", "form");
		}

		/// <summary>
		/// The same for a load entrance on the first page of the visit.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task FirstLoad_WhenTheScriptIsLate_WhatShowsStays(String engine) {
			var (page, _) = await this.Open(engine, "/static", Lost, held: true);

			await Shown(page, "above", "load");
			// Past the moment the starter stops waiting, which is a little after a load entrance shows by its own style.
			await page.WaitForTimeoutAsync(1500);
			this.release();
			await StaysShown(page, "above", "load");
		}

		/// <summary>
		/// On a slow connection the starter itself is late, and a load entrance has shown by its own style before the
		/// starter gives up waiting. It stays too.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task FirstLoad_WhenTheStarterIsLateToo_WhatShowsStays(String engine) {
			var page = await this.NewPage(engine);

			var start = await this.Hold(page, "**/Blazorify.Motion.*lib.module.js");
			var arrive = await this.Hold(page, Script);

			await page.AddInitScriptAsync(Lost);
			await page.GotoAsync($"{this.Host.BaseUrl}/static", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
			await page.WaitForTimeoutAsync(2000);
			start();
			await Shown(page, "above", "load");
			arrive();
			await StaysShown(page, "above", "load");
		}

		/// <summary>
		/// An entrance the script was never asked for, as when the connection to the server broke right after it was
		/// rendered, shows by itself.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task WhenNothingAsksForTheScript_ContentShowsAfterAWhile(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain");

			await page.WaitForFunctionAsync("window.blazorifyMotion && document.adoptedStyleSheets.length > 0");
			await page.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<p id=\"alone\" data-bm-enter=\"{}\">Alone</p>')");
			Assert.Equal("0", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#alone')).opacity"));
			await page.WaitForFunctionAsync("getComputedStyle(document.querySelector('#alone')).opacity === '1'", null, new() { Timeout = 6000 });

			Assert.Empty(downloads);
		}

		/// <summary>
		/// The page turns interactive after its content was shown and before the script arrives. The copy that takes the
		/// content's place shows too, rather than waiting for the script all over again.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task TurningInteractive_WhenTheScriptIsLate_WhatShowsStays(String engine) {
			var (page, _) = await this.Open(engine, "/plain", Lost, held: true);

			var connect = await this.Hold(page, "**/_blazor/negotiate*");

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.Locator("#to-interactive").ClickAsync();
			await Shown(page, "greeting", "leaving", "replayed");
			await page.EvaluateAsync("window.before = document.querySelector('#leaving')");
			connect();
			await page.WaitForFunctionAsync("document.querySelector('#leaving') !== window.before");
			Assert.False(await page.EvaluateAsync<Boolean>("'bmState' in document.querySelector('#leaving').dataset"), "The script had already arrived.");
			await page.WaitForTimeoutAsync(300);
			this.release();
			await StaysShown(page, "greeting", "leaving", "replayed");
		}

		/// <summary>
		/// The page turned interactive before the script arrived. An element it re-creates afterwards plays again: taken
		/// for the prerendered copy being swapped, it would stay still.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Interactive_BeforeTheScriptArrived_RecreatedPlaysAgain(String engine) {
			var (page, _) = await this.Open(engine, "/interactive", held: true);

			await Interactive(page);
			Assert.False(await page.EvaluateAsync<Boolean>("'bmState' in document.querySelector('#replayed').dataset"), "The script had already arrived.");
			this.release();
			await page.WaitForFunctionAsync("document.querySelector('#replayed').dataset.bmState === 'seen'");
			await page.WaitForFunctionAsync("document.querySelector('#replayed').getAnimations().length === 0");
			await page.EvaluateAsync("window.before = document.querySelector('#replayed')");
			await page.Locator("#again").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#replayed') !== window.before");
			await page.WaitForFunctionAsync("document.querySelector('#replayed').getAnimations().some(a => a.playState === 'running')", null, new() { Timeout = 800 });
		}

		/// <summary>
		/// On a first load the element in view was painted before the script arrived, so it is left as it is.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task FirstLoad_WithASlowScript_LeavesWhatIsInViewAlone(String engine) {
			var (page, _) = await this.Open(engine, "/static", held: true);

			Assert.Equal("1", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#above')).opacity"));
			await page.WaitForTimeoutAsync(300);
			this.release();

			await page.WaitForFunctionAsync("document.querySelector('#load').dataset.bmState === 'seen'");

			Assert.Equal(0, await page.EvaluateAsync<Int32>("document.querySelector('#above').getAnimations().length"));
			Assert.Equal("1", await page.EvaluateAsync<String>("getComputedStyle(document.querySelector('#above')).opacity"));
		}

		/// <summary>
		/// The page's first motion streams in after the page itself, and plays without showing first.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task Streaming_FirstEntrance_Plays(String engine) {
			var (page, downloads) = await this.Open(engine, "/plain", Flash);

			await page.WaitForFunctionAsync("window.blazorifyMotion");
			await page.Locator("#to-streaming").ClickAsync();
			await page.WaitForFunctionAsync("document.querySelector('#pending')");
			Assert.Empty(downloads);
			await page.WaitForFunctionAsync("document.querySelector('#streamed')?.getAnimations().some(a => a.playState === 'running' && a.effect.getComputedTiming().duration === 2000)");
			await page.EvaluateAsync("window.settled = true");

			Assert.Empty(await page.EvaluateAsync<String[]>("window.flashed"));
			Assert.Single(downloads);
		}

		/// <summary>
		/// An app that lives in a folder of its domain gets the script from that folder.
		/// </summary>
		[Theory]
		[InlineData("chromium")]
		[InlineData("firefox")]
		[InlineData("webkit")]
		public async Task UnderAFolder_TheScriptIsFound(String engine) {
			var (page, downloads) = await this.Open(engine, "/sub/static");

			await page.WaitForFunctionAsync("document.querySelector('#load').dataset.bmState === 'seen'");

			Assert.StartsWith($"{this.Host.BaseUrl}/sub/_content/Blazorify.Motion/", Assert.Single(downloads));
		}

		private static Task Shown(IPage page, params String[] ids) {
			return page.WaitForFunctionAsync("ids => ids.every(i => window.shown.includes(i))", ids);
		}

		// Waits for the script to have taken the elements over, and a little longer.
		private static async Task StaysShown(IPage page, params String[] ids) {
			await page.WaitForFunctionAsync("ids => ids.every(i => document.getElementById(i)?.dataset.bmState === 'seen')", ids);
			await page.WaitForTimeoutAsync(500);

			Assert.Subset((await page.EvaluateAsync<String[]>("window.shown")).ToHashSet(), ids.ToHashSet());
			Assert.Empty(await page.EvaluateAsync<String[]>("window.lost.filter(i => !document.getElementById(i) || document.getElementById(i).getBoundingClientRect().top < innerHeight)"));
			Assert.Empty(await page.EvaluateAsync<String[]>("ids => ids.filter(i => document.getElementById(i).getAnimations().length > 0)", ids));
		}

		private static Task Held(IPage page) {
			return page.WaitForFunctionAsync("document.querySelector('#scene')?.parentElement.matches('[data-bm-held]')", null, new() { Timeout = 8000 });
		}

		// A click before the page is interactive is lost, so the button is clicked until it answers.
		private static async Task Interactive(IPage page) {
			for (var attempt = 0; await page.Locator("#added").CountAsync() == 0 && attempt < 150; attempt++) {
				await page.EvaluateAsync("document.querySelector('#show').click()");
				await page.WaitForTimeoutAsync(200);
			}
		}

		private async Task<(IPage Page, List<String> Downloads)> Open(String engine, String path, String? before = null, Boolean held = false, Boolean fails = false) {
			var page = await this.NewPage(engine);
			var downloads = new List<String>();

			page.Request += (_, request) => {
				if (request.Url.Contains("_content/Blazorify.Motion/motion")) {
					downloads.Add(request.Url);
				}
			};

			if (fails) {
				await page.RouteAsync(Script, route => {
					return route.AbortAsync();
				});
			} else if (held) {
				this.release = await this.Hold(page, Script);
			}

			if (before is not null) {
				await page.AddInitScriptAsync(before);
			}

			await page.GotoAsync($"{this.Host.BaseUrl}{path}", new() { WaitUntil = held ? WaitUntilState.DOMContentLoaded : WaitUntilState.Load });

			return (page, downloads);
		}
	}
}
