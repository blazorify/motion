// Blazorify.Motion JavaScript initializer, loaded automatically by Blazor.
//
// Plays the animations Animate components describe in data-bm-enter, data-bm-hover and data-bm-press, with
// element.animate, so the browser runs them and nothing crosses a Server connection while they play. Without this
// script the content simply shows.
//
// Elements are found on start and whenever any are added later: by an interactive render, by enhanced navigation,
// or by an interactive page replacing its prerendered markup.

const selector = '[data-bm-enter], [data-bm-hover], [data-bm-press], [data-bm-timeline]';
const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
const waiting = new WeakMap();
const entrances = new WeakMap();
// Elements that arrived as server markup, the only ones a page swaps for an interactive copy. Without it an element
// the page re-creates, as a new @key does, looks the same as a swap and would never play again.
const prerendered = new WeakSet();

const viewObserver = new IntersectionObserver(entries => {
	for (const entry of entries) {
		if (entry.isIntersecting) {
			viewObserver.unobserve(entry.target);

			for (const animation of waiting.get(entry.target) ?? []) {
				animation.play();
			}

			waiting.delete(entry.target);
		}
	}
});

function inView(element) {
	const box = element.getBoundingClientRect();

	return box.bottom > 0 && box.top < window.innerHeight && box.right > 0 && box.left < window.innerWidth;
}

// Reads a description from the markup. Reduced motion is applied here, every time, so a visitor who changes the
// setting mid-visit gets it on the next animation: movement is dropped and what is left is a short fade, or nothing.
function describe(json) {
	let motion;

	try {
		motion = JSON.parse(json);
	} catch (ex) {
		console.error('[Blazorify.Motion]', ex);
		return null;
	}

	if (reducedMotion.matches) {
		motion.keyframes = motion.keyframes.filter(k => {
			return k.opacity !== undefined;
		}).map(k => {
			return { offset: k.offset, opacity: k.opacity };
		});
		motion.duration = Math.min(motion.duration, 200);

		if (motion.keyframes.length === 0) {
			return null;
		}
	}

	return motion;
}

// Creates the element's entrance paused at its first frame, starting offset milliseconds after it is played.
function prepare(element, offset = 0) {
	const motion = describe(element.dataset.bmEnter);

	if (motion === null) {
		return [];
	}

	const keyframes = motion.keyframes;
	const duration = motion.duration;

	const targets = motion.stagger > 0 ? [...element.children] : [element];

	const animations = targets.map((target, index) => {
		// fill: backwards holds the first frame through the delay and while paused; once finished, the element
		// returns to its own style, which is where every preset ends.
		const animation = target.animate(keyframes, {
			duration: duration,
			delay: offset + motion.delay + (index * motion.stagger),
			easing: motion.easing,
			fill: 'backwards',
		});

		animation.pause();

		return animation;
	});

	entrances.set(element, animations);

	return animations;
}

// A hover or press state is one animation the element keeps, played forward and back as the state comes and goes.
// It is created on first use; making one per event would pile them up. A state gives only where it moves to, so
// it starts from the element as it is and, played back to the start, leaves it untouched.
function toggle(element, json) {
	let animation = null;

	return forward => {
		if (animation === null) {
			const motion = describe(json);

			if (motion === null) {
				return;
			}

			animation = element.animate(motion.keyframes, {
				duration: motion.duration,
				easing: motion.easing,
				fill: 'both',
			});
			animation.pause();
		}

		const time = animation.currentTime;
		const end = animation.effect.getTiming().duration;

		// play() at either end in the direction already reached would rewind and replay the whole way.
		if ((forward && time >= end) || (!forward && time <= 0)) {
			animation.playbackRate = forward ? 1 : -1;
			return;
		}

		animation.playbackRate = forward ? 1 : -1;
		animation.play();
	};
}

function bind(element) {
	if (element.dataset.bmHover) {
		const hover = toggle(element, element.dataset.bmHover);

		element.addEventListener('pointerenter', () => {
			hover(true);
		});
		element.addEventListener('pointerleave', () => {
			hover(false);
		});
		element.addEventListener('focusin', () => {
			hover(true);
		});
		element.addEventListener('focusout', () => {
			hover(false);
		});
	}

	if (element.dataset.bmPress) {
		const press = toggle(element, element.dataset.bmPress);

		element.addEventListener('pointerdown', () => {
			press(true);
		});

		for (const name of ['pointerup', 'pointerleave', 'pointercancel']) {
			element.addEventListener(name, () => {
				press(false);
			});
		}

		element.addEventListener('keydown', e => {
			if ((e.key === 'Enter' || e.key === ' ') && !e.repeat) {
				press(true);
			}
		});
		element.addEventListener('keyup', e => {
			if (e.key === 'Enter' || e.key === ' ') {
				press(false);
			}
		});
	}
}

// Every scroll entrance, and what it was last tied to.
const followed = new Map();

// The rules the script itself needs: one holds an element where it ends up, over the animation moving it, while the
// page is measured, the other keeps a held scene on the screen. Made on first use, as a browser too old for scroll
// timelines may not have it either.
let rules = null;

function addRules() {
	if (rules === null) {
		rules = new CSSStyleSheet();
		rules.replaceSync(`
			[data-bm-in-place] { transform: none !important; }
			[data-bm-held] > :first-child { position: sticky !important; top: var(--bm-top) !important; }
		`);
		document.adoptedStyleSheets = [...document.adoptedStyleSheets, rules];
	}
}

function findTarget(element) {
	const selector = element.dataset.bmTarget;

	if (selector === undefined) {
		return element;
	}

	try {
		return document.querySelector(selector);
	} catch (ex) {
		// Looked for again on every change to the page, so it is reported once.
		if (!followed.has(element)) {
			console.error('[Blazorify.Motion]', ex);
		}

		return null;
	}
}

// Lengths in pixels: Firefox and Safari take nothing else for a range from script. The browser does the sum on an
// element of its own, with the page's transitions off, or it would be read half way through one. Returns null when
// one is not a length.
function pixels(element, lengths) {
	const unknown = lengths.find(l => {
		return l !== undefined && !CSS.supports('scroll-margin-top', l);
	});

	if (unknown !== undefined) {
		console.error('[Blazorify.Motion]', `"${unknown}" is not a CSS length.`);
		return null;
	}

	const ruler = document.createElement('div');

	ruler.style.setProperty('transition', 'none', 'important');
	element.append(ruler);

	const measured = lengths.map(l => {
		if (l === undefined) {
			return null;
		}

		ruler.style.scrollMarginTop = l;

		return parseFloat(getComputedStyle(ruler).scrollMarginTop);
	});

	ruler.remove();

	return measured;
}

// How far the subject's top edge can still be scrolled past the top of the screen, in pixels; negative when it never
// gets there. Measured with every animated element in place: one that moves in from below makes the page longer
// until it has arrived, and an end counted from there would never be reached.
function reach(subject, scroller) {
	const moved = document.getAnimations().filter(a => {
		return a.effect?.target?.closest('[data-bm-state]') && !(a instanceof CSSTransition) && !(a instanceof CSSAnimation)
			&& a.effect.getKeyframes().some(k => {
				return k.transform !== undefined;
			});
	}).map(a => {
		return a.effect.target;
	});

	addRules();

	for (const element of moved) {
		element.dataset.bmInPlace = '';
	}

	const page = scroller === document.scrollingElement;
	const edge = page ? 0 : scroller.getBoundingClientRect().top + scroller.clientTop;
	const top = subject.getBoundingClientRect().top - edge;
	// A phone's screen is taller than the page's own height for it once the address bar is hidden.
	const height = page ? Math.max(scroller.clientHeight, window.innerHeight) : scroller.clientHeight;
	const left = Math.max(scroller.scrollHeight - height - scroller.scrollTop, -scroller.scrollTop);

	for (const element of moved) {
		delete element.dataset.bmInPlace;
	}

	// The page's height is rounded, so the last pixel may not exist.
	return Math.floor(left - top) - 1;
}

// The stretch of scroll the entrance plays over: from and to when given, counted from where the subject's top edge
// meets the top of the screen, otherwise the subject's passage across it. Where the page ends before the range does,
// the range ends with it. Null when there is nothing to play, as when the page ends before the range starts.
function stretch(element, subject, timeline) {
	const { bmFrom, bmTo } = element.dataset;

	if (bmFrom === undefined && bmTo === undefined) {
		return { rangeStart: 'cover 0%', rangeEnd: 'cover 100%' };
	}

	const measured = pixels(element, [bmFrom, bmTo]);

	if (measured === null) {
		return null;
	}

	const [from, to] = measured;
	const scroller = timeline.source ?? document.scrollingElement;
	const last = reach(subject, scroller);

	if ((from ?? -scroller.clientHeight) >= last) {
		return null;
	}

	// An end before its start would leave the content hidden for good in Safari.
	const end = Math.max(from ?? -Infinity, to ?? subject.getBoundingClientRect().height);

	return {
		rangeStart: from === null ? 'cover 0%' : `exit-crossing ${from}px`,
		rangeEnd: to === null && end < last ? 'cover 100%' : `exit-crossing ${Math.min(end, last)}px`,
	};
}

// Ties the entrance to the scroll through a timeline the browser runs itself. With no target on the page, a range
// that cannot be read or no scroll timelines in the browser, nothing is created and the element simply shows.
function follow(element, resized) {
	const { bmEnter, bmTarget, bmFrom, bmTo } = element.dataset;
	const key = JSON.stringify([bmEnter, bmTarget, bmFrom, bmTo]);
	const subject = findTarget(element);
	const previous = followed.get(element);
	const same = previous?.key === key && previous.subject === subject;
	const chosen = bmTarget !== undefined || bmFrom !== undefined || bmTo !== undefined;

	if (same && !(resized && chosen)) {
		return;
	}

	let timeline = null;
	let range = null;

	if (subject !== null && !(chosen && reducedMotion.matches)) {
		// Without an inset of its own the timeline counts a page's scroll-padding as the top of the screen.
		timeline = new ViewTimeline(chosen ? { subject, inset: '0px' } : { subject });
		range = stretch(element, subject, timeline);
	}

	if (same && previous.range?.rangeStart === range?.rangeStart && previous.range?.rangeEnd === range?.rangeEnd) {
		return;
	}

	const motion = range === null ? null : describe(bmEnter);
	const link = { key, subject, range, animation: null };

	followed.set(element, link);

	if (motion !== null) {
		link.animation = element.animate(motion.keyframes, { timeline, ...range, easing: 'linear', fill: 'both' });
	}

	if (same && link.animation !== null) {
		handOver(previous.animation, link.animation);
	} else {
		previous?.animation?.cancel();
	}
}

// Cancels an animation once the one that takes its place has taken hold, a frame later. Until then the old one keeps
// the content from flashing up.
function handOver(old, animation) {
	if (old) {
		animation.ready.catch(() => {}).then(() => {
			old.cancel();
		});
	}
}

// The elements whose size decides where a range or a scene ends: its target or content, and everything beside it and
// beside what it is in.
// The page's own box is not enough, as one with a set height does not grow with its content.
const sized = new Set();
const sizeObserver = new ResizeObserver(() => {
	followAll(true);

	// Holding a scene changes the page's size, which has to wait for the next frame.
	requestAnimationFrame(() => {
		holdAll(true);
	});
});

// Returns whether an element watched until now has left, which no size change tells of.
function watchSizes() {
	const wanted = new Set();
	const measured = [...scenes.keys()].map(t => {
		return t.firstElementChild;
	});

	for (const [element, link] of followed) {
		if (link.subject !== null && (element.dataset.bmFrom !== undefined || element.dataset.bmTo !== undefined)) {
			measured.push(link.subject);
		}
	}

	for (const subject of measured) {
		wanted.add(subject);

		for (let parent = subject.parentElement; parent !== null; parent = parent.parentElement) {
			wanted.add(parent);

			for (const child of parent.children) {
				wanted.add(child);
			}
		}
	}

	const gone = [...sized].filter(e => {
		return !wanted.has(e);
	});

	for (const element of gone) {
		sizeObserver.unobserve(element);
		sized.delete(element);
	}

	for (const element of wanted) {
		if (!sized.has(element)) {
			sizeObserver.observe(element);
			sized.add(element);
		}
	}

	return gone.length > 0;
}

// Keeps every scroll entrance tied to what its markup names. The target can arrive after it, leave, or be replaced,
// as when a page swaps its prerendered markup, and its range changes with the sizes of the window and the page.
function followAll(resized) {
	if (!('ViewTimeline' in window)) {
		return;
	}

	const present = new Set([...document.querySelectorAll('[data-bm-enter][data-bm-on="scroll"]')].filter(e => {
		return !inTimeline(e);
	}));

	for (const [element, link] of followed) {
		if (!present.has(element)) {
			link.animation?.cancel();
			followed.delete(element);
		}
	}

	for (const element of present) {
		follow(element, resized);
	}
}

// A scene is an element of its own, the track, around the content. Held, the track is made taller by the scrolling the
// steps take and the content sticks inside it, so it stays on the screen for exactly that much scrolling. Otherwise
// both are left as they were rendered, with every step current.
const scenes = new Map();
const phone = window.matchMedia('(max-width: 767.98px)');

// How far from a step's end still counts as being there: a browser rounds where it scrolls to.
const slack = 2;

const stepEvent = {
	createEventArgs: e => {
		return { step: e.detail };
	},
};

function stepsOf(track) {
	return [...track.querySelectorAll('[data-bm-step]')].filter(s => {
		return s.closest('[data-bm-scene]') === track;
	});
}

// How much of the top of the screen the page's sticky or fixed header takes. One that sticks inside a part of the page
// the scene is not in will have scrolled away by then, and one half a screen tall is a sidebar.
function headerHeight(track) {
	const candidates = new Set();

	for (const header of document.querySelectorAll('header, nav, [role="banner"]')) {
		for (let element = header; element !== null && !element.contains(track) && !track.contains(element); element = element.parentElement) {
			candidates.add(element);
		}
	}

	return [...candidates].reduce((height, element) => {
		const style = getComputedStyle(element);
		const top = parseFloat(style.top);

		if (!['sticky', 'fixed'].includes(style.position) || Number.isNaN(top) || element.offsetHeight > window.innerHeight / 2) {
			return height;
		}

		if (style.position === 'sticky' && element.parentElement.getBoundingClientRect().bottom < track.getBoundingClientRect().bottom) {
			return height;
		}

		return top < window.innerHeight / 2 ? Math.max(height, top + element.offsetHeight) : height;
	}, 0);
}

// How far the scroll is into a held scene, in pixels.
function position(track, scene) {
	return scene.top - track.getBoundingClientRect().top;
}

function currentStep(track, scene) {
	const index = Math.floor((position(track, scene) + slack) / scene.length);

	return Math.min(Math.max(index, 0), scene.steps.length - 1);
}

// Only what differs is written: writing a class sets off the observer that watches for it.
function setCurrent(steps, isCurrent) {
	steps.forEach((step, index) => {
		if (step.classList.contains('bm-current') !== isCurrent(index)) {
			step.classList.toggle('bm-current', isCurrent(index));
		}
	});
}

function show(track, scene) {
	scene.current = currentStep(track, scene);
	// The step it is part way through or at the end of, when it rests at one, to come back to if a length changes.
	scene.rest = Math.abs(position(track, scene) - (Math.round(position(track, scene) / scene.length) * scene.length)) <= slack
		? Math.round(position(track, scene) / scene.length)
		: null;
	scene.seen = window.scrollY;

	setCurrent(scene.steps, index => {
		return index === scene.current;
	});

	if (scene.current !== scene.told) {
		scene.told = scene.current;
		// Blazor hears of its own events only as they bubble up to the document.
		track.dispatchEvent(new CustomEvent('bmstep', { bubbles: true, detail: scene.current }));
	}
}

// Runs --bm-progress on an element from 0 to 1 over a stretch of scroll, counted from where the track's top edge meets
// the top of the screen.
function runProgress(scene, element, track, start, end) {
	const range = { rangeStart: `exit-crossing ${start}px`, rangeEnd: `exit-crossing ${end}px` };
	const previous = scene.progress.get(element);

	if (previous?.range.rangeStart === range.rangeStart && previous.range.rangeEnd === range.rangeEnd) {
		return;
	}

	const animation = element.animate({ '--bm-progress': [0, 1] }, {
		timeline: new ViewTimeline({ subject: track, inset: '0px' }),
		...range,
		easing: 'linear',
		fill: 'both',
	});

	handOver(previous?.animation, animation);
	scene.progress.set(element, { range, animation });
}

function letGo(track, scene) {
	delete track.dataset.bmHeld;
	track.style.removeProperty('height');
	track.style.removeProperty('--bm-top');

	for (const { animation } of scene.progress.values()) {
		animation.cancel();
	}

	scene.progress.clear();
	scene.held = false;
	setCurrent(scene.steps, () => {
		return true;
	});
}

// Whether the scene can be held here, having laid it out as held to find out.
function layOut(track, scene) {
	const { bmTop, bmMinHeight, bmPhones, bmStepLength } = track.dataset;
	const content = track.firstElementChild;

	if (reducedMotion.matches || (phone.matches && bmPhones === undefined) || scene.steps.length === 0) {
		return false;
	}

	const measured = pixels(track, [bmTop, bmMinHeight, bmStepLength]);

	if (measured === null || measured[2] <= 0 || window.innerHeight < (measured[1] ?? 0)) {
		return false;
	}

	// An ancestor that scrolls or hides its overflow keeps the content from sticking to the screen.
	if (new ViewTimeline({ subject: track }).source !== document.scrollingElement) {
		return false;
	}

	addRules();
	scene.top = measured[0] ?? headerHeight(track);
	scene.length = measured[2];
	track.dataset.bmHeld = '';
	track.style.setProperty('--bm-top', `${scene.top}px`);
	setCurrent(scene.steps, index => {
		return index === currentStep(track, scene);
	});

	if (scene.top + content.offsetHeight > document.documentElement.clientHeight) {
		return false;
	}

	const scrolling = scene.steps.length * scene.length;

	track.style.height = `${content.offsetHeight + parseFloat(getComputedStyle(content).marginBottom) + scrolling}px`;

	// Where the page ends before the last step does, the steps share the scrolling there is.
	scene.length = Math.min(scrolling, reach(track, document.scrollingElement) + scene.top) / scene.steps.length;

	return scene.length > 2 * slack;
}

function hold(track, scene) {
	const { held, length, rest, seen } = scene;

	if (!layOut(track, scene)) {
		letGo(track, scene);
		return;
	}

	scene.held = true;

	// Steps of another length move under the visitor, who stays at the one they were at.
	if (held && rest !== null && rest >= 0 && rest <= scene.steps.length && length !== scene.length && seen === window.scrollY) {
		window.scrollTo({ top: window.scrollY - position(track, scene) + (rest * scene.length), behavior: 'instant' });
	}

	for (const [element, { animation }] of scene.progress) {
		if (element !== track.firstElementChild && !scene.steps.includes(element)) {
			animation.cancel();
			scene.progress.delete(element);
		}
	}

	runProgress(scene, track.firstElementChild, track, -scene.top, (scene.steps.length * scene.length) - scene.top);
	scene.steps.forEach((step, index) => {
		runProgress(scene, step, track, (index * scene.length) - scene.top, ((index + 1) * scene.length) - scene.top);
	});
	show(track, scene);

	if (!held) {
		finish(track, scene);
	}
}

// Blazor writes a step's whole class when the page changes it, and every step is current in what it writes.
const classObserver = new MutationObserver(() => {
	for (const scene of scenes.values()) {
		setCurrent(scene.steps, index => {
			return !scene.held || index === scene.current;
		});
	}
});

// Holds every scene that can be, and lets go of the others. Measured again only when something about it changed.
function holdAll(resized) {
	if (!('ViewTimeline' in window && 'onscrollend' in window && 'registerProperty' in CSS)) {
		return;
	}

	const tracks = [...document.querySelectorAll('[data-bm-scene]')];
	const heights = [];

	for (const [track, scene] of scenes) {
		if (!tracks.includes(track)) {
			for (const { animation } of scene.progress.values()) {
				animation.cancel();
			}

			heights.push(track.style.height);
			scenes.delete(track);
		}
	}

	for (const track of tracks) {
		const { bmTop, bmMinHeight, bmPhones, bmStepLength } = track.dataset;
		const key = JSON.stringify([bmTop, bmMinHeight, bmPhones, bmStepLength]);
		const steps = stepsOf(track);
		let scene = scenes.get(track);

		if (scene === undefined) {
			scene = { held: false, told: 0, rest: null, steps: [], progress: new Map() };
			scenes.set(track, scene);
			// The copy a page swaps in starts as tall as the one it replaces, or the browser would scroll back to fit.
			track.style.height = heights.shift() ?? '';
		}

		const same = scene.key === key && scene.steps.length === steps.length && steps.every((s, index) => {
			return s === scene.steps[index];
		});

		// Enhanced navigation takes away what the server did not write.
		if (same && !resized && scene.held === (track.dataset.bmHeld !== undefined)) {
			continue;
		}

		scene.key = key;
		scene.steps = steps;

		for (const step of steps) {
			classObserver.observe(step, { attributeFilter: ['class'] });
		}

		hold(track, scene);
	}

	listenToScroll();
}

function goToPosition(track, scene, index) {
	window.scrollTo({ top: window.scrollY - position(track, scene) + (index * scene.length), behavior: 'smooth' });
}

function goToStep(track, step) {
	const scene = scenes.get(track);

	if (step === undefined) {
		return;
	}

	if (scene?.held) {
		goToPosition(track, scene, scene.steps.indexOf(step));
		return;
	}

	const box = step.getBoundingClientRect();
	const top = headerHeight(track);

	if (box.top < top || box.bottom > window.innerHeight) {
		window.scrollTo({ top: window.scrollY + box.top - top, behavior: reducedMotion.matches ? 'instant' : 'smooth' });
	}
}

let listening = false;
let scrolled = 0;
let down = true;

// A visitor who stops part way through a step is taken to its end, the way they were going. Going back to the nearer end
// would undo every turn of the wheel and press of an arrow key too short for a whole step.
function finish(track, scene) {
	const at = position(track, scene);
	const part = at / scene.length;

	if (at > slack && at < (scene.steps.length * scene.length) - slack && Math.abs(at - (Math.round(part) * scene.length)) > slack) {
		goToPosition(track, scene, down ? Math.ceil(part) : Math.floor(part));
	}
}

function heldScenes() {
	return [...scenes].filter(([, scene]) => {
		return scene.held;
	});
}

// Tells which step is current and which way the scroll goes. Progress is the browser's to run.
function onScroll() {
	if (window.scrollY !== scrolled) {
		down = window.scrollY > scrolled;
		scrolled = window.scrollY;
	}

	for (const [track, scene] of heldScenes()) {
		show(track, scene);
	}
}

function onScrollEnd() {
	for (const [track, scene] of heldScenes()) {
		finish(track, scene);
	}
}

// Only a page with a held scene has its scrolling listened to.
function listenToScroll() {
	const wanted = heldScenes().length > 0;

	if (wanted === listening) {
		return;
	}

	listening = wanted;

	if (wanted) {
		scrolled = window.scrollY;
		window.addEventListener('scroll', onScroll, { passive: true });
		document.addEventListener('scrollend', onScrollEnd);
	} else {
		window.removeEventListener('scroll', onScroll);
		document.removeEventListener('scrollend', onScrollEnd);
	}
}

function listen() {
	if ('registerProperty' in CSS) {
		// 1 wherever nothing sets it, so a bar drawn from it is full in a scene that is plain content.
		CSS.registerProperty({ name: '--bm-progress', syntax: '<number>', inherits: true, initialValue: '1' });
	}

	reducedMotion.addEventListener('change', () => {
		update(true);
	});

	document.addEventListener('click', e => {
		const step = e.target.closest?.('[data-bm-go]')?.closest('[data-bm-step]');
		const track = step?.closest('[data-bm-scene]');

		if (track) {
			goToStep(track, step);
		}
	});

	// The keyboard reaching into a step brings that step up; a press is the button's own to answer.
	document.addEventListener('focusin', e => {
		const step = e.target.closest?.('[data-bm-step]');
		const track = step?.closest('[data-bm-scene]');
		const scene = scenes.get(track);

		if (scene?.held && e.target.matches(':focus-visible') && scene.steps.indexOf(step) !== scene.current) {
			goToStep(track, step);
		}
	});
}

// Brings all that the scroll drives in line with the page as it now is.
function update(resized) {
	holdAll(resized);
	followAll(resized);

	if ('ViewTimeline' in window && watchSizes() && !resized) {
		holdAll(true);
		followAll(true);
	}
}

// The timeline's entrances as one sequence, each starting as the one before ends, moved by its At. The ends are
// read from the animations themselves, so reduced motion, delays and staggers close the sequence up or stretch it.
function sequence(timeline) {
	const animations = [];
	let end = 0;

	for (const member of members(timeline)) {
		const start = Math.max(0, end + Number(member.dataset.bmAt ?? 0));
		const prepared = prepare(member, start);

		end = prepared.reduce((latest, a) => {
			return Math.max(latest, a.effect.getComputedTiming().endTime);
		}, start);
		animations.push(...prepared);
	}

	entrances.set(timeline, animations);

	return animations;
}

// The scroll plays the sequence instead of the clock: each entrance takes the share of the scroll its time took.
// Pinned, that scroll is the stretch the timeline stays pinned for; otherwise its passage across the screen.
function scrub(timeline) {
	if (!('ViewTimeline' in window)) {
		return;
	}

	const planned = sequence(timeline);
	const total = planned.reduce((latest, a) => {
		return Math.max(latest, a.effect.getComputedTiming().endTime);
	}, 0);
	const pinned = timeline.parentElement.dataset.bmPin !== undefined;
	const scroll = new ViewTimeline({ subject: pinned ? timeline.parentElement : timeline });
	const range = pinned ? 'contain' : 'cover';

	for (const animation of planned) {
		const timing = animation.effect.getTiming();

		animation.cancel();

		if (total > 0) {
			animation.effect.target.animate(animation.effect.getKeyframes(), {
				timeline: scroll,
				rangeStart: `${range} ${(timing.delay / total) * 100}%`,
				rangeEnd: `${range} ${((timing.delay + timing.duration) / total) * 100}%`,
				easing: timing.easing,
				fill: 'both',
			});
		}
	}

	entrances.delete(timeline);
}

function members(timeline) {
	return [...timeline.querySelectorAll('[data-bm-enter]')].filter(e => {
		return e.parentElement.closest('[data-bm-timeline]') === timeline;
	});
}

// Inside a timeline an entrance waits for the timeline; its own trigger is not used.
function inTimeline(element) {
	return element.parentElement?.closest('[data-bm-timeline]') != null;
}

function arrive(element, initial) {
	if (element.dataset.bmState) {
		return;
	}

	element.dataset.bmState = 'seen';
	bind(element);

	const timeline = element.dataset.bmTimeline !== undefined;

	if ((!element.dataset.bmEnter && !timeline) || inTimeline(element)) {
		return;
	}

	const entrance = () => {
		return timeline ? sequence(element) : prepare(element);
	};

	if (element.dataset.bmOn === 'scroll') {
		if (timeline) {
			scrub(element);
		}

		return;
	}

	if (element.dataset.bmOn === 'load') {
		for (const animation of entrance()) {
			animation.play();
		}

		return;
	}

	// Already on screen as the page loads: hiding it now would blink it out and back.
	if (initial && inView(element)) {
		return;
	}

	waiting.set(element, entrance());
	viewObserver.observe(element);
}

// Where an element's entrance stood when it left the page: waiting to be seen, part way through, or done.
function standing(element) {
	if (waiting.has(element)) {
		return { waiting: true };
	}

	const times = (entrances.get(element) ?? []).map(a => {
		return a.playState === 'running' ? a.currentTime : null;
	});

	return { times: times.some(t => t !== null) ? times : null };
}

// An interactive page swaps its prerendered markup for its own copy, which would play every entrance a second
// time. The copy picks up where the prerendered element stood instead.
function resume(element, previous) {
	element.dataset.bmState = 'seen';
	bind(element);

	const timeline = element.dataset.bmTimeline !== undefined;

	if ((!element.dataset.bmEnter && !timeline) || inTimeline(element)) {
		return;
	}

	const entrance = () => {
		return timeline ? sequence(element) : prepare(element);
	};

	if (element.dataset.bmOn === 'scroll') {
		if (timeline) {
			scrub(element);
		}

		return;
	}

	if (previous.waiting) {
		waiting.set(element, entrance());
		viewObserver.observe(element);
		return;
	}

	if (previous.times !== null) {
		entrance().forEach((animation, index) => {
			animation.currentTime = previous.times[index] ?? 0;
			animation.play();
		});
	}
}

function signature(element) {
	return [element.tagName, element.dataset.bmTimeline, element.dataset.bmEnter, element.dataset.bmOn, element.dataset.bmHover, element.dataset.bmPress, element.dataset.bmAt].join('|');
}

function within(node) {
	if (node.nodeType !== Node.ELEMENT_NODE) {
		return [];
	}

	return node.matches(selector) ? [node, ...node.querySelectorAll(selector)] : [...node.querySelectorAll(selector)];
}

function scan(node, initial) {
	if (node.nodeType !== Node.ELEMENT_NODE) {
		return;
	}

	if (node.matches(selector)) {
		arrive(node, initial);
	}

	for (const element of node.querySelectorAll(selector)) {
		arrive(element, initial);
	}
}

function forget(node) {
	if (node.nodeType !== Node.ELEMENT_NODE) {
		return;
	}

	for (const element of [node, ...node.querySelectorAll(selector)]) {
		if (waiting.has(element)) {
			viewObserver.unobserve(element);
			waiting.delete(element);
		}
	}
}

let started = false;

function start() {
	if (started) {
		return;
	}

	started = true;
	mark();
	scan(document.documentElement, true);
	listen();
	update(false);

	new MutationObserver(mutations => {
		// First, as anything that measured the page before a swapped scene is held again would see it short, and the
		// browser would scroll back to fit.
		holdAll(false);

		const gone = [];

		for (const mutation of mutations) {
			for (const node of mutation.removedNodes) {
				for (const element of within(node)) {
					if (element.dataset.bmState && prerendered.has(element)) {
						gone.push({ signature: signature(element), standing: standing(element) });
					}
				}

				forget(node);
			}
		}

		for (const mutation of mutations) {
			for (const node of mutation.addedNodes) {
				for (const element of within(node)) {
					const index = element.dataset.bmState ? -1 : gone.findIndex(g => {
						return g.signature === signature(element);
					});

					if (index >= 0) {
						resume(element, gone.splice(index, 1)[0].standing);
					}
				}

				scan(node, false);
			}
		}

		update(false);
	}).observe(document, {
		childList: true,
		subtree: true,
		attributeFilter: [
			'id', 'data-bm-enter', 'data-bm-on', 'data-bm-target', 'data-bm-from', 'data-bm-to',
			'data-bm-top', 'data-bm-min-height', 'data-bm-phones', 'data-bm-step-length',
		],
	});

	window.addEventListener('resize', () => {
		update(true);
	});
}

// Called from C#: Animate.Play and IMotion.Play. Resolves when the animation ends.
export async function play(element, json) {
	const motion = describe(json);

	if (motion === null) {
		return;
	}

	try {
		await element.animate(motion.keyframes, { duration: motion.duration, easing: motion.easing }).finished;
	} catch {
		// Cancelled, as when the element leaves the page; there is nothing left to wait for.
	}
}

// Called from C#: Timeline.Play. Plays the sequence again from the start, on the clock whatever its trigger, and
// resolves when it ends.
export async function replay(timeline) {
	for (const animation of entrances.get(timeline) ?? []) {
		animation.cancel();
	}

	const animations = sequence(timeline);

	for (const animation of animations) {
		animation.play();
	}

	try {
		await Promise.all(animations.map(a => {
			return a.finished;
		}));
	} catch {
		// Cancelled, as when it is played again or leaves the page.
	}
}

const exits = new WeakMap();

// Called from C# when Animate is hidden. The last frame is held until Blazor removes the element. Resolves to
// false when settle stopped the exit first, so the element is kept.
export async function exit(element, json) {
	const motion = describe(json);

	if (motion === null) {
		return true;
	}

	const animation = element.animate(motion.keyframes, {
		duration: motion.duration,
		easing: motion.easing,
		fill: 'forwards',
	});

	exits.set(element, animation);

	try {
		await animation.finished;
		return true;
	} catch {
		return false;
	} finally {
		exits.delete(element);
	}
}

// Called from C# when Animate is shown again while its exit plays.
export function settle(element) {
	exits.get(element)?.cancel();
}

// Called from C#: Scene.GoTo.
export function goTo(track, index) {
	goToStep(track, stepsOf(track)[index] ?? stepsOf(track).at(-1));
}

// C# calls through this rather than importing the script itself, which would fetch and run a second copy.
globalThis.blazorifyMotion = { play, replay, exit, settle, goTo };

// Marks the server markup now on the page. Enhanced navigation calls it as soon as it has put a page's markup in,
// before the script has seen any of it, so nothing already marked as seen is taken for server markup.
function mark() {
	for (const element of document.querySelectorAll(selector)) {
		if (!element.dataset.bmState) {
			prerendered.add(element);
		}
	}
}

// Blazor Web App (blazor.web.js)
export function afterWebStarted(blazor) {
	blazor.addEventListener('enhancedload', () => {
		mark();
		update(false);
	});
	blazor.registerCustomEventType('bmstep', stepEvent);
	start();
}

// Standalone WebAssembly, Server (blazor.server.js) and Hybrid
export function afterStarted(blazor) {
	blazor.registerCustomEventType('bmstep', stepEvent);
	start();
}
