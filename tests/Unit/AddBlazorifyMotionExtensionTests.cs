using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace Blazorify.Motion.Tests.Unit {
	public class AddBlazorifyMotionExtensionTests {
		/// <summary>
		/// The service a page injects to animate any element is there once the library is registered.
		/// </summary>
		[Fact]
		public async Task AddBlazorifyMotion_RegistersTheMotionService() {
			var services = new ServiceCollection().AddScoped<IJSRuntime, Runtime>().AddBlazorifyMotion();

			await using (var provider = services.BuildServiceProvider()) {
				await using (var scope = provider.CreateAsyncScope()) {
					Assert.NotNull(scope.ServiceProvider.GetService<IMotion>());
				}
			}
		}

		private sealed class Runtime : IJSRuntime {
			public ValueTask<TValue> InvokeAsync<TValue>(String identifier, Object?[]? args) {
				throw new NotSupportedException();
			}

			public ValueTask<TValue> InvokeAsync<TValue>(String identifier, CancellationToken cancellationToken, Object?[]? args) {
				throw new NotSupportedException();
			}
		}
	}
}
