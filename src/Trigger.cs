namespace Blazorify.Motion {
	/// <summary>
	/// When an animation plays.
	/// </summary>
	public enum Trigger {
		/// <summary>
		/// The first time the element scrolls into view. An element already in view when the page loads is shown as
		/// it is, so content on the first screen never blinks out and back.
		/// </summary>
		View,

		/// <summary>
		/// As soon as the element is on the page.
		/// </summary>
		Load,

		/// <summary>
		/// Follows the scroll position: the animation runs from its start to its end as the element crosses the
		/// viewport, and back as the visitor scrolls up. <see cref="Animate.Target" />, <see cref="Animate.From" /> and
		/// <see cref="Animate.To" /> choose another element and stretch of scroll. Its duration and easing are not used.
		/// In a browser without scroll timelines the element simply shows.
		/// </summary>
		Scroll,
	}
}
