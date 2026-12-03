using System;
using System.Globalization;
using System.Linq;
using Xunit;

namespace Blazorify.Motion.Tests.Unit {
	public class EasingTests {
		/// <summary>
		/// The spring is sampled into CSS <c>linear()</c>, so the browser plays it without a frame loop: it starts at
		/// rest, overshoots its target once, and settles exactly on it.
		/// </summary>
		[Fact]
		public void Spring_IsSampledIntoLinear() {
			var css = Easing.Spring.ToString();

			Assert.StartsWith("linear(", css);

			var points = css["linear(".Length..^1].Split(", ").Select(p => {
				return Double.Parse(p, CultureInfo.InvariantCulture);
			}).ToArray();

			Assert.Equal(0, points[0]);
			Assert.Equal(1, points[^1]);
			Assert.True(points.Max() > 1.05, $"The spring peaks at {points.Max()}, without a visible overshoot.");
		}

		/// <summary>
		/// A custom curve is written with dots under any culture, or the browser drops it and plays linearly.
		/// </summary>
		[Fact]
		public void CubicBezier_UnderACommaCulture_WritesDots() {
			var culture = CultureInfo.CurrentCulture;

			try {
				CultureInfo.CurrentCulture = new CultureInfo("de-DE");

				Assert.Equal("cubic-bezier(0.25, 0.1, 0.25, 1)", Easing.CubicBezier(0.25, 0.1, 0.25, 1).ToString());
			} finally {
				CultureInfo.CurrentCulture = culture;
			}
		}
	}
}
