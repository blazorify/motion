using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Blazorify.Motion {
	/// <summary>
	/// The frames of an animation, from offset 0 (its start) to 1 (its end). Each frame says how visible the
	/// element is and how far it is moved, scaled and turned from where the page puts it.
	/// </summary>
	/// <remarks>
	/// Keyframes never change once made: <see cref="At" /> returns a new set, so the shared <see cref="Preset" />
	/// values can be extended safely.
	/// </remarks>
	public sealed class Keyframes {
		private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) {
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		};

		private readonly Frame[] frames;

		/// <summary>
		/// Starts an empty set of keyframes.
		/// </summary>
		public Keyframes() {
			this.frames = [];
		}

		private Keyframes(Frame[] frames) {
			this.frames = frames;
		}

		internal IReadOnlyList<Frame> Frames {
			get {
				return this.frames;
			}
		}

		/// <summary>
		/// Returns these keyframes with one more frame.
		/// </summary>
		/// <param name="offset">
		/// Where the frame falls in the animation, from 0 (start) to 1 (end).
		/// </param>
		/// <param name="opacity">
		/// How visible the element is, from 0 (hidden) to 1 (fully shown).
		/// </param>
		/// <param name="x">
		/// How far the element is moved right, as a CSS length such as <c>"2rem"</c> or <c>"-100%"</c>.
		/// </param>
		/// <param name="y">
		/// How far the element is moved down, as a CSS length.
		/// </param>
		/// <param name="scale">
		/// The element's size relative to its own, 1 being unchanged.
		/// </param>
		/// <param name="rotate">
		/// How far the element is turned clockwise, in degrees.
		/// </param>
		public Keyframes At(Double offset, Double? opacity = null, String? x = null, String? y = null, Double? scale = null, Double? rotate = null) {
			if (!(offset >= 0 && offset <= 1)) {
				throw new ArgumentOutOfRangeException(nameof(offset), offset, "A keyframe's offset is between 0 and 1.");
			}

			List<String> transform = [];

			if (x is not null || y is not null) {
				transform.Add($"translate({x ?? "0"}, {y ?? "0"})");
			}

			if (scale is not null) {
				transform.Add(String.Create(CultureInfo.InvariantCulture, $"scale({scale})"));
			}

			if (rotate is not null) {
				transform.Add(String.Create(CultureInfo.InvariantCulture, $"rotate({rotate}deg)"));
			}

			var frame = new Frame(offset, opacity, transform.Count > 0 ? String.Join(" ", transform) : null);

			return new Keyframes([.. this.frames.Append(frame).OrderBy(f => {
				return f.Offset;
			})]);
		}

		/// <summary>
		/// The animation as the JSON the script reads: these keyframes with their timing.
		/// </summary>
		internal String Describe(Int32 duration, Int32 delay, Int32 stagger, Easing easing) {
			return JsonSerializer.Serialize(new Motion(this.frames, duration, delay, stagger, easing.ToString()), Json);
		}

		internal sealed record Frame(Double Offset, Double? Opacity, String? Transform);

		private sealed record Motion(Frame[] Keyframes, Int32 Duration, Int32 Delay, Int32 Stagger, String Easing);
	}
}
