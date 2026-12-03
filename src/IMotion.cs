using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Blazorify.Motion {
	/// <summary>
	/// Plays an animation on any element from C#, such as a form that shakes when it is sent with errors.
	/// Registered by <c>AddBlazorifyMotion()</c>; it needs an interactive page.
	/// </summary>
	public interface IMotion {
		/// <summary>
		/// Plays the keyframes once on the element and returns when they end. Under reduced motion only their fade
		/// plays, or nothing.
		/// </summary>
		/// <param name="element">
		/// The element to animate, captured with <c>@ref</c>.
		/// </param>
		/// <param name="keyframes">
		/// The animation, such as <see cref="Preset.Shake" />.
		/// </param>
		/// <param name="duration">
		/// How long it runs, in milliseconds.
		/// </param>
		/// <param name="easing">
		/// How its pace changes. The default eases out.
		/// </param>
		Task Play(ElementReference element, Keyframes keyframes, Int32 duration = 600, Easing? easing = null);
	}
}
