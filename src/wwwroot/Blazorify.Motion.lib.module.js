// Blazorify.Motion JavaScript initializer, loaded automatically by Blazor.
//
// Plays the animations Animate components describe in data-bm-enter, with element.animate, so the browser runs
// them and nothing crosses a Server connection while they play. Without this script the content simply shows.
//
// Elements are found on start and whenever any are added later: by an interactive render, by enhanced navigation,
// or by an interactive page replacing its prerendered markup.

const selector = '[data-bm-enter]';
const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
const waiting = new WeakMap();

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

// Creates the element's animations paused at their first frame. Reduced motion is read here, on every element,
// so a visitor who changes the setting mid-visit gets it on the next one.
function prepare(element) {
	let motion;

	try {
		motion = JSON.parse(element.dataset.bmEnter);
	} catch (ex) {
		console.error('[Blazorify.Motion]', ex);
		return [];
	}

	let keyframes = motion.keyframes;
	let duration = motion.duration;

	if (reducedMotion.matches) {
		keyframes = keyframes.filter(k => {
			return k.opacity !== undefined;
		}).map(k => {
			return { offset: k.offset, opacity: k.opacity };
		});
		duration = Math.min(duration, 200);

		if (keyframes.length < 2) {
			return [];
		}
	}

	const targets = motion.stagger > 0 ? [...element.children] : [element];

	return targets.map((target, index) => {
		// fill: backwards holds the first frame through the delay and while paused; once finished, the element
		// returns to its own style, which is where every preset ends.
		const animation = target.animate(keyframes, {
			duration: duration,
			delay: motion.delay + (index * motion.stagger),
			easing: motion.easing,
			fill: 'backwards',
		});

		animation.pause();

		return animation;
	});
}

function arrive(element, initial) {
	if (element.dataset.bmState) {
		return;
	}

	element.dataset.bmState = 'seen';

	if (element.dataset.bmOn === 'load') {
		for (const animation of prepare(element)) {
			animation.play();
		}

		return;
	}

	// Already on screen as the page loads: hiding it now would blink it out and back.
	if (initial && inView(element)) {
		return;
	}

	waiting.set(element, prepare(element));
	viewObserver.observe(element);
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
	scan(document.documentElement, true);

	new MutationObserver(mutations => {
		for (const mutation of mutations) {
			for (const node of mutation.removedNodes) {
				forget(node);
			}

			for (const node of mutation.addedNodes) {
				scan(node, false);
			}
		}
	}).observe(document, { childList: true, subtree: true });
}

// Blazor Web App (blazor.web.js)
export function afterWebStarted() {
	start();
}

// Standalone WebAssembly, Server (blazor.server.js) and Hybrid
export function afterStarted() {
	start();
}
