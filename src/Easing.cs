using System;
using System.Globalization;
using System.Linq;

namespace Blazorify.Motion {
	/// <summary>
	/// How an animation's pace changes between its start and its end.
	/// </summary>
	public sealed class Easing {
		private readonly String css;

		private Easing(String css) {
			this.css = css;
		}

		/// <summary>
		/// The same pace throughout.
		/// </summary>
		public static Easing Linear { get; } = new("linear");

		/// <summary>
		/// The browser's default: a quick start that slows towards the end.
		/// </summary>
		public static Easing Ease { get; } = new("ease");

		/// <summary>
		/// Starts slowly and ends quickly.
		/// </summary>
		public static Easing EaseIn { get; } = new("ease-in");

		/// <summary>
		/// Starts quickly and settles slowly; the natural choice for anything arriving.
		/// </summary>
		public static Easing EaseOut { get; } = new("ease-out");

		/// <summary>
		/// Starts and ends slowly.
		/// </summary>
		public static Easing EaseInOut { get; } = new("ease-in-out");

		/// <summary>
		/// Overshoots its end a little and settles back, like a spring.
		/// </summary>
		/// <remarks>
		/// The spring is worked out here and handed to the browser as a CSS <c>linear()</c> curve, so it plays without
		/// a script running each frame.
		/// </remarks>
		public static Easing Spring { get; } = new(SampleSpring());

		/// <summary>
		/// A custom curve, as in CSS <c>cubic-bezier()</c>.
		/// </summary>
		public static Easing CubicBezier(Double x1, Double y1, Double x2, Double y2) {
			return new(String.Create(CultureInfo.InvariantCulture, $"cubic-bezier({x1}, {y1}, {x2}, {y2})"));
		}

		/// <summary>
		/// The easing as CSS.
		/// </summary>
		public override String ToString() {
			return this.css;
		}

		private static String SampleSpring() {
			// An underdamped spring that overshoots by about 10% and is still by the end of the animation.
			const Double damping = 0.6;
			const Double frequency = 11;
			const Int32 samples = 40;

			var damped = frequency * Math.Sqrt(1 - (damping * damping));
			var points = Enumerable.Range(0, samples + 1).Select(i => {
				var t = (Double)i / samples;
				var value = i == samples ? 1 : 1 - (Math.Exp(-damping * frequency * t) * (Math.Cos(damped * t) + (damping * frequency / damped * Math.Sin(damped * t))));

				return Math.Round(value, 4).ToString(CultureInfo.InvariantCulture);
			});

			return $"linear({String.Join(", ", points)})";
		}
	}
}
