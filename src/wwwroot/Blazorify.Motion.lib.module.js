// Blazorify.Motion JavaScript initializer, loaded automatically by Blazor on every page.
//
// Only looks for something to animate, as a page starts and as enhanced navigation or streaming changes it, and then
// loads motion.js, which does the rest. What an interactive component renders later it does not see, so the component
// asks for the script itself.

const selector = '[data-bm-enter], [data-bm-hover], [data-bm-press], [data-bm-timeline], [data-bm-scene]';

// The start of motion.js's SHA-256, so a browser never runs a copy it kept from an older version of the package.
const version = '9b4b84a3d5';

// Server markup, told apart from what an interactive page renders.
const prerendered = new WeakSet();

let motion = null;
let loading = null;
let hiding = false;

// How long content waits hidden for the script, in milliseconds.
const patience = 3000;

// Until the script arrives, an entrance added to a page that has started would show, vanish and play. The animation shows
// it a little after show() would have, should the script never have been asked for. Opacity, as the visibility a load
// entrance is hidden with keeps an input in it from taking the focus.
const hidden = `
	:is([data-bm-enter], [data-bm-timeline][data-bm-on="load"]):not([data-bm-state]) {
		visibility: inherit;
		opacity: 0;
		animation: bm-show 0s ${patience + 1000}ms forwards;
	}
	@keyframes bm-show { to { opacity: 1; } }
`;

// Shows a load entrance, which its own style would go on hiding. The script leaves alone what one of these animations has
// shown.
const shown = `
	[data-bm-on="load"]:not([data-bm-state]) { animation: bm-show 0s forwards; }
	@keyframes bm-show { to { visibility: inherit; } }
`;

let sheet = null;

function apply(rules) {
	if (!('adoptedStyleSheets' in document)) {
		return;
	}

	if (sheet === null) {
		sheet = new CSSStyleSheet();
		document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
	}

	sheet.replaceSync(rules);
}

// Stops waiting: the content shows, and so does any that comes later, as the copy an interactive page swaps in.
function show() {
	hiding = false;
	apply(shown);
}

// Where the app has an import map, this is the fingerprinted file, which the browser keeps for good.
function address() {
	const url = import.meta.resolve('./motion.js');

	return url.endsWith('/motion.js') ? `${url}?v=${version}` : url;
}

// Resolves to the script, or to null when it cannot be had; the content then simply shows.
function load() {
	loading ??= (async () => {
		const timer = setTimeout(show, patience);

		try {
			const script = await import(address());

			script.start(prerendered, !hiding);
			motion = script;
			sheet?.replaceSync('');
		} catch (ex) {
			console.error('[Blazorify.Motion]', ex);
			loading = null;
			show();
		} finally {
			clearTimeout(timer);
		}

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
		hiding = true;
		apply(hidden);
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
