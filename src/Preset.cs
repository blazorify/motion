using System;

namespace Blazorify.Motion {
	/// <summary>
	/// The entrance animations most sites use, under the names AOS and Animate.css made familiar. Each ends where
	/// the page puts the element.
	/// </summary>
	public static class Preset {
		/// <summary>
		/// Fades in where it stands.
		/// </summary>
		public static Keyframes Fade { get; } = new Keyframes().At(0, opacity: 0).At(1, opacity: 1);

		/// <summary>
		/// Fades in while rising into place.
		/// </summary>
		public static Keyframes FadeUp { get; } = Entrance(opacity: 0, x: "0", y: "2rem");

		/// <summary>
		/// Fades in while dropping into place.
		/// </summary>
		public static Keyframes FadeDown { get; } = Entrance(opacity: 0, x: "0", y: "-2rem");

		/// <summary>
		/// Fades in while moving left into place, arriving from the right.
		/// </summary>
		public static Keyframes FadeLeft { get; } = Entrance(opacity: 0, x: "2rem", y: "0");

		/// <summary>
		/// Fades in while moving right into place, arriving from the left.
		/// </summary>
		public static Keyframes FadeRight { get; } = Entrance(opacity: 0, x: "-2rem", y: "0");

		/// <summary>
		/// Fades in while growing to its size.
		/// </summary>
		public static Keyframes ZoomIn { get; } = new Keyframes().At(0, opacity: 0, scale: 0.6).At(1, opacity: 1, scale: 1);

		/// <summary>
		/// Slides up by its own height into place, without fading.
		/// </summary>
		public static Keyframes SlideUp { get; } = Entrance(opacity: null, x: "0", y: "100%");

		/// <summary>
		/// Slides down by its own height into place, without fading.
		/// </summary>
		public static Keyframes SlideDown { get; } = Entrance(opacity: null, x: "0", y: "-100%");

		/// <summary>
		/// Slides left by its own width into place, without fading.
		/// </summary>
		public static Keyframes SlideLeft { get; } = Entrance(opacity: null, x: "100%", y: "0");

		/// <summary>
		/// Slides right by its own width into place, without fading.
		/// </summary>
		public static Keyframes SlideRight { get; } = Entrance(opacity: null, x: "-100%", y: "0");

		private static Keyframes Entrance(Double? opacity, String x, String y) {
			return new Keyframes().At(0, opacity: opacity, x: x, y: y).At(1, opacity: opacity is null ? null : 1, x: "0", y: "0");
		}
	}
}
