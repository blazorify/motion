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
	}
}
