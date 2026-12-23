// Blazorify.Motion JavaScript initializer, loaded automatically by Blazor on every page.
//
// Only looks for something to animate, as a page starts and as enhanced navigation or streaming changes it, and then
// loads motion.js, which does the rest. What an interactive component renders later it does not see, so the component
// asks for the script itself.

const selector = '[data-bm-enter], [data-bm-hover], [data-bm-press], [data-bm-timeline], [data-bm-scene]';

// The start of motion.js's SHA-256, so a browser never runs a copy it kept from an older version of the package.
const version = 'e5b326fc7d';

// Server markup, told apart from what an interactive page renders.
const prerendered = new WeakSet();

let motion = null;
let loading = null;
let curtain = null;

// Until the script arrives, an entrance added to a page that has started would show, vanish and play. Shown after three
// seconds should the script never come. Opacity, as the visibility a load entrance is hidden with keeps an input in it
// from taking the focus.
function drawCurtain() {
	if (!('adoptedStyleSheets' in document)) {
		return;
	}

	curtain = new CSSStyleSheet();
	curtain.replaceSync(`
		:is([data-bm-enter], [data-bm-timeline][data-bm-on="load"]):not([data-bm-state]) {
			visibility: inherit;
			opacity: 0;
			animation: bm-show 0s 3s forwards;
		}
		@keyframes bm-show { to { opacity: 1; } }
	`);
	document.adoptedStyleSheets = [...document.adoptedStyleSheets, curtain];
}

function liftCurtain() {
	if (curtain !== null) {
		document.adoptedStyleSheets = document.adoptedStyleSheets.filter(s => {
			return s !== curtain;
		});
		curtain = null;
	}
}

// Where the app has an import map, this is the fingerprinted file, which the browser keeps for good.
function address() {
	const url = import.meta.resolve('./motion.js');

	return url.endsWith('/motion.js') ? `${url}?v=${version}` : url;
}

// Resolves to the script, or to null when it cannot be had; the content then simply shows.
function load() {
	loading ??= (async () => {
		try {
			const script = await import(address());

			script.start(prerendered, curtain === null);
			motion = script;
		} catch (ex) {
			console.error('[Blazorify.Motion]', ex);
			loading = null;
		}

		liftCurtain();

		return motion;
	})();

	return loading;
}

// Marks the server markup now on the page. Enhanced navigation calls it as soon as it has put a page's markup in,
// before the script has seen any of it, so nothing already marked as seen is taken for server markup.
function mark() {
	for (const element of document.querySelectorAll(selector)) {
		if (!element.dataset.bmState) {
			prerendered.add(element);
		}
	}
}

function look() {
	mark();

	if (motion !== null) {
		motion.update(false);
	} else if (document.querySelector(selector) !== null) {
		load();
	}
}

function start(blazor) {
	blazor.registerCustomEventType('bmstep', {
		createEventArgs: e => {
			return { step: e.detail };
		},
	});

	if (loading === null && document.querySelector(selector) === null) {
		drawCurtain();
	}

	look();
}

function call(name, missing) {
	return async (...args) => {
		const script = await load();

		return script === null ? missing : script[name](...args);
	};
}

// C# calls through this. Without the script an exit counts as played, so the element still leaves.
globalThis.blazorifyMotion = {
	load: () => {
		load();
	},
	play: call('play'),
	replay: call('replay'),
	exit: call('exit', true),
	settle: call('settle'),
	goTo: call('goTo'),
};

// Blazor Web App (blazor.web.js)
export function afterWebStarted(blazor) {
	blazor.addEventListener('enhancedload', look);
	start(blazor);
}

// Standalone WebAssembly, Server (blazor.server.js) and Hybrid
export function afterStarted(blazor) {
	start(blazor);
}
