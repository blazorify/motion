using Blazorify.Motion;

namespace Microsoft.Extensions.DependencyInjection {
	public static class AddBlazorifyMotionExtension {
		/// <summary>
		/// Registers <see cref="IMotion" />, for playing animations from C#. Markup animations need no registration.
		/// </summary>
		public static IServiceCollection AddBlazorifyMotion(this IServiceCollection services) {
			services.AddScoped<IMotion, MotionPlayer>();

			return services;
		}
	}
}
