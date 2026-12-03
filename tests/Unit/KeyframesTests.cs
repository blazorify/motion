using System;
using System.Globalization;
using Xunit;

namespace Blazorify.Motion.Tests.Unit {
	public class KeyframesTests {
		/// <summary>
		/// Movement is written as one CSS transform in a fixed order: translate, scale, rotate. The browser reads the
		/// order, so a frame that scales before it moves would land somewhere else.
		/// </summary>
		[Fact]
		public void At_WithEveryMovement_ComposesOneTransform() {
			var frame = new Keyframes().At(0, opacity: 0, x: "1rem", y: "-50%", scale: 0.5, rotate: -90).Frames[0];

			Assert.Equal(0, frame.Opacity);
			Assert.Equal("translate(1rem, -50%) scale(0.5) rotate(-90deg)", frame.Transform);
		}

		/// <summary>
		/// A frame that only fades carries no transform, so reduced motion and the browser leave movement alone.
		/// </summary>
		[Fact]
		public void At_WithOpacityOnly_HasNoTransform() {
			var frame = new Keyframes().At(1, opacity: 1).Frames[0];

			Assert.Null(frame.Transform);
		}

		/// <summary>
		/// Numbers reach CSS with a dot whatever the server's culture; a German server would otherwise write
		/// "scale(0,5)", which the browser drops.
		/// </summary>
		[Fact]
		public void At_UnderACommaCulture_WritesDots() {
			var culture = CultureInfo.CurrentCulture;

			try {
				CultureInfo.CurrentCulture = new CultureInfo("de-DE");

				var frame = new Keyframes().At(0.25, scale: 0.5, rotate: 12.5).Frames[0];

				Assert.Equal("scale(0.5) rotate(12.5deg)", frame.Transform);
			} finally {
				CultureInfo.CurrentCulture = culture;
			}
		}

		/// <summary>
		/// Presets are shared instances, so adding a frame returns a new set and leaves the one it came from alone.
		/// Otherwise one page extending <c>Preset.Fade</c> would change it for every page.
		/// </summary>
		[Fact]
		public void At_OnExistingKeyframes_LeavesTheOriginalUnchanged() {
			var original = Preset.Fade;
			var extended = original.At(0.5, opacity: 0.2);

			Assert.Equal(2, original.Frames.Count);
			Assert.Equal(3, extended.Frames.Count);
		}

		/// <summary>
		/// Frames are kept in offset order, as the browser requires, whatever order they were added in.
		/// </summary>
		[Fact]
		public void At_OutOfOrder_KeepsOffsetOrder() {
			var keyframes = new Keyframes().At(1, opacity: 1).At(0, opacity: 0);

			Assert.Equal([0d, 1d], [keyframes.Frames[0].Offset, keyframes.Frames[1].Offset]);
		}

		/// <summary>
		/// An offset outside 0 to 1 is refused where it is written, not by the browser later with no hint of where.
		/// </summary>
		[Theory]
		[InlineData(-0.1)]
		[InlineData(1.1)]
		[InlineData(Double.NaN)]
		public void At_OffsetOutsideZeroToOne_Throws(Double offset) {
			Assert.Throws<ArgumentOutOfRangeException>(() => {
				new Keyframes().At(offset, opacity: 1);
			});
		}
	}
}
