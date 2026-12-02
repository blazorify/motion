using System;

namespace Blazorify.Motion {
	/// <summary>
	/// The animations most sites use. Entrances carry the names AOS and Animate.css made familiar and end where the
	/// page puts the element; hover and press states give only the state moved to, starting from wherever the
	/// element is.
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

		/// <summary>
		/// A hover state: rises a little, as if picked up.
		/// </summary>
		public static Keyframes Lift { get; } = new Keyframes().At(1, y: "-0.25rem");

		/// <summary>
		/// A hover state: grows a little.
		/// </summary>
		public static Keyframes Grow { get; } = new Keyframes().At(1, scale: 1.05);

		/// <summary>
		/// A press state: sinks a little under the finger.
		/// </summary>
		public static Keyframes Push { get; } = new Keyframes().At(1, scale: 0.96);

		/// <summary>
		/// Shakes from side to side, as a form does when it is sent with errors.
		/// </summary>
		public static Keyframes Shake { get; } = new Keyframes()
			.At(0, x: "0")
			.At(0.2, x: "-0.5rem")
			.At(0.4, x: "0.5rem")
			.At(0.6, x: "-0.5rem")
			.At(0.8, x: "0.5rem")
			.At(1, x: "0");

		/// <summary>
		/// Swells briefly and settles, to draw the eye.
		/// </summary>
		public static Keyframes Pulse { get; } = new Keyframes().At(0, scale: 1).At(0.5, scale: 1.06).At(1, scale: 1);

		private static Keyframes Entrance(Double? opacity, String x, String y) {
			return new Keyframes().At(0, opacity: opacity, x: x, y: y).At(1, opacity: opacity is null ? null : 1, x: "0", y: "0");
		}
	}
}
