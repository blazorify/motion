using Microsoft.Playwright;
using Xunit;

namespace Blazorify.Motion.Tests.Browser {
	/// <summary>
	/// Opens pages in the fixture's browsers and closes them as each test ends, passed or failed. A page left open keeps
	/// its memory and goes on running, and a whole suite of them takes more than a build machine has.
	/// </summary>
	public abstract class BrowserTests : IClassFixture<HostFixture>, IAsyncLifetime {
		private readonly List<IBrowserContext> contexts = [];
		private readonly List<TaskCompletionSource> holds = [];

		protected BrowserTests(HostFixture host) {
			this.Host = host;
		}

		protected HostFixture Host { get; }

		public Task InitializeAsync() {
			return Task.CompletedTask;
		}

		public async Task DisposeAsync() {
			foreach (var hold in this.holds) {
				hold.TrySetResult();
			}

			foreach (var context in this.contexts) {
				await context.CloseAsync();
			}
		}

		protected async Task<IPage> NewPage(String engine, BrowserNewContextOptions? options = null) {
			var browser = await this.Host.Browser(engine);
			var context = await browser.NewContextAsync(options);

			this.contexts.Add(context);

			return await context.NewPageAsync();
		}

		/// <summary>
		/// Keeps the page waiting for what it asks for at an address, until the returned action is called or the test
		/// ends.
		/// </summary>
		protected async Task<Action> Hold(IPage page, String url) {
			var hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

			this.holds.Add(hold);
			await page.RouteAsync(url, async route => {
				await hold.Task;

				try {
					await route.ContinueAsync();
				} catch (PlaywrightException) {
					// The test ended, and its page with it.
				}
			});

			return () => {
				hold.TrySetResult();
			};
		}
	}
}
