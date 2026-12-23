# Blazorify.Motion

Blazorify.Motion is animation for Blazor, described in C# and played by the browser's own engine.

An animation is written into the page's markup once and played with CSS and the Web Animations API. Nothing
crosses the connection while it plays, and there is nothing to register or link: the package's script loads
itself. A page without motion gets only a small starter; the rest is downloaded the first time a page needs it.

## Installation

```bash
dotnet add package Blazorify.Motion
```

Add `@using Blazorify.Motion` to `_Imports.razor`.

## Entrances

```razor
<Animate Enter="Preset.FadeUp">
	<h2>Arrives as it scrolls into view</h2>
</Animate>

<Animate Enter="Preset.Fade" On="Trigger.Load" Duration="800" Delay="200" Easing="Easing.Spring">
	<p>Arrives as the page loads</p>
</Animate>

<Animate Tag="ul" Enter="Preset.FadeUp" Stagger="80">
	<li>Each item</li>
	<li>arrives after</li>
	<li>the one before</li>
</Animate>
```

`On` is `Trigger.View` (the default, once), `Trigger.Load`, or `Trigger.Scroll`, which ties the animation to the
element's passage across the screen. Durations and delays are in milliseconds. Attributes such as `id`, `class`
and `aria-*` reach the rendered element.

## Following the scroll

```razor
<Animate Enter="Preset.FadeUp" On="Trigger.Scroll">
	<p>Moves as it crosses the screen</p>
</Animate>

<section id="story">…</section>

<Animate Enter="Preset.Fade" On="Trigger.Scroll" Target="#story" From="-96px" To="0px">
	<h6>Fades in over the last 96px before #story reaches the top of the screen</h6>
</Animate>
```

`Target` is a CSS selector for the element the scroll is measured from; without it, the animated element itself.
`From` and `To` are CSS lengths from the point where the target's top edge reaches the top of the screen, negative
before it. Left out, the animation starts as the target enters the screen and ends as it leaves.

The range is found again when the target arrives later, moves or changes size. Without a target on the page, or
with reduced motion, the content just shows. Where the page cannot scroll as far as `To`, as with a short section
at the very end, the animation ends as the page does; where it cannot reach `From` either, the content just shows.

## Your own keyframes

```razor
<Animate Enter="this.swing">…</Animate>

@code {
	private readonly Keyframes swing = new Keyframes()
		.At(0, opacity: 0, x: "-3rem", rotate: -10)
		.At(1, opacity: 1, x: "0", rotate: 0);
}
```

Lengths are CSS lengths, rotation is in degrees. The presets are `Fade`, `FadeUp`, `FadeDown`, `FadeLeft`,
`FadeRight`, `ZoomIn`, `SlideUp`, `SlideDown`, `SlideLeft`, `SlideRight`, `Lift`, `Grow`, `Push`, `Shake` and
`Pulse`.

## Hover and press

```razor
<Animate Hover="Preset.Lift" Press="Preset.Push">
	<button>Buy</button>
</Animate>
```

Hover also plays on keyboard focus, and press on Enter or Space. Leaving plays it back.

## Exits

```razor
<Animate Show="this.saved" Enter="Preset.FadeUp" Exit="Preset.FadeDown">
	<p>Saved</p>
</Animate>
```

Setting `Show` to false plays the exit and then removes the element. Shown again mid-exit, it stays.

## Timelines

```razor
<Timeline>
	<Animate Enter="Preset.FadeUp"><h1>Headline</h1></Animate>
	<Animate Enter="Preset.FadeUp" At="-200"><p>Starts before the headline ends</p></Animate>
	<Animate Enter="Preset.ZoomIn"><img src="hero.png" alt="" /></Animate>
</Timeline>

<Timeline On="Trigger.Scroll" Pin="300vh">
	…the scroll plays it while it stays at the top for 300vh
</Timeline>
```

Each entrance starts as the one before ends, earlier or later by its `At`. The timeline's `On` decides when the
sequence plays; the entrances' own `On` is not used. Pinned, the timeline is one screen tall.

## Scenes

A scene stays on the screen while the scroll goes through its steps one by one.

```razor
<Scene>
	<SceneStep class="step">
		<SceneButton>Order</SceneButton>
		<p>Pick what you need.</p>
	</SceneStep>
	<SceneStep class="step">
		<SceneButton>Pack</SceneButton>
		<p>We box it the same day.</p>
	</SceneStep>
</Scene>
```

```css
.step { opacity: 0.3; }
.step.bm-current { opacity: 1; }
.bar { scale: var(--bm-progress) 1; }
```

The current step has the class `bm-current`. `--bm-progress` runs from 0 to 1, on the scene over all of its steps and
on a step over that step's own scrolling. A visitor who stops part way through a step is taken to its end, the way
they were going. `SceneButton` scrolls to the step it is in, on a static page too, and so does the keyboard reaching
into a step.

| Parameter | Default | |
|---|---|---|
| `Top` | under the sticky or fixed header | How far from the top of the screen the scene stays |
| `StepLength` | `80vh` | How much scrolling each step takes |
| `MinHeight` | none | The lowest window the scene is held in |
| `Phones` | `false` | Whether it is held in windows narrower than 768px too |
| `StepChanged` | | Raised with the step that has become current, on an interactive page |

```razor
<Scene @ref="this.scene" Top="72px" MinHeight="600px" StepChanged="this.OnStep">…</Scene>
```

```csharp
await this.scene.GoTo(2);
```

`GoTo` and `StepChanged` count steps from 0. The scene is as tall as its content. It is plain content, with every step
current and all progress 1, on phones, where the window is too low to show all of it, with reduced motion, in a browser
without scroll-driven animations, inside an element that scrolls or hides its overflow, and with fewer than two steps.

## Playing from C#

```razor
<Animate @ref="this.form">…</Animate>
<Timeline @ref="this.hero">…</Timeline>

@code {
	private Animate? form;
	private Timeline? hero;

	private Task Reject() {
		return this.form!.Play(Preset.Shake, duration: 400);
	}

	private Task Retell() {
		return this.hero!.Play();
	}
}
```

Any element can be animated through the `IMotion` service, registered with
`builder.Services.AddBlazorifyMotion()`:

```csharp
await this.motion.Play(this.card, Preset.Pulse);
```

## Render modes

Entrances, hover, press, scroll and timelines work on static, Server and WebAssembly pages. Exits and playing
from C# need an interactive page, Server or WebAssembly; on a static page an element with `Show="false"` is
simply not rendered.

## Reduced motion

When the visitor asks the system for reduced motion, movement is dropped and what is left is a fade of at most
200 milliseconds. An animation with no fade in it does not play, nor does one given a `Target`, `From` or `To`.

## When a browser lacks something

Content is never left hidden:

- Without JavaScript, everything shows as written.
- Where the browser has no scroll-driven animations, scroll animations do not play and the content just shows.
- A `Trigger.Load` entrance is hidden until the script reaches it, and shows anyway after 3 seconds if the script
  never arrives.

## Prerequisites

- .NET 10

## Contributing

Contributions are welcome. Please open an issue to discuss a change before sending a pull request.

## License

This project is licensed under the [MIT License](LICENSE).
