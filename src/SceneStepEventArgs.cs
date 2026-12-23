using System;

namespace Blazorify.Motion {
	/// <summary>
	/// What the script sends when another step of a <see cref="Scene" /> becomes current.
	/// </summary>
	internal sealed class SceneStepEventArgs : EventArgs {
		/// <summary>
		/// The step, counted from 0.
		/// </summary>
		public Int32 Step { get; set; }
	}
}
