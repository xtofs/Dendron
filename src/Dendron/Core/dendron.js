// Dendron runtime: resolves selectors, executes commands, forwards events.
// Host-neutral: the host defines window.dendronHost.post(string).
(() => {
  const PROTOCOL = 5; // must match Protocol.Version
  const listeners = new Map(); // event type -> Set of selectors

  const post = message => window.dendronHost.post(JSON.stringify(message));

  // Not `code`: DOMException already has a numeric property of that name.
  const fail = (dendronCode, message) => Object.assign(new Error(message), { dendronCode });
  const describe = error => ({ code: error.dendronCode ?? 'commandFailed', message: error.message });

  function query(selector) {
    try {
      return document.querySelector(selector);
    } catch {
      throw fail('invalidSelector', `'${selector}' is not a valid selector`);
    }
  }

  function find(selector) {
    const element = query(selector);
    if (!element) throw fail('noMatch', `No element matches '${selector}'`);
    return element;
  }

  const ops = {
    text:        c => find(c.selector).textContent = c.value,
    html:        c => find(c.selector).innerHTML = c.value,
    appendHtml:  c => find(c.selector).insertAdjacentHTML('beforeend', c.value),
    prependHtml: c => find(c.selector).insertAdjacentHTML('afterbegin', c.value),
    value:       c => find(c.selector).value = c.value,
    addClass:    c => find(c.selector).classList.add(c.name),
    removeClass: c => find(c.selector).classList.remove(c.name),
    toggleClass: c => find(c.selector).classList.toggle(c.name),
    setAttr:     c => find(c.selector).setAttribute(c.name, c.value),
    toggleAttr:  c => find(c.selector).toggleAttribute(c.name, c.value),
    listen:      c => listen(c.event, c.selector),
    unlisten:    c => listeners.get(c.event)?.delete(c.selector),
  };

  // One capturing listener per event type on the document, so handlers keep
  // working after the DOM below them is replaced.
  function listen(type, selector) {
    query(selector); // an invalid selector would break dispatch for every other one
    if (!listeners.has(type)) {
      listeners.set(type, new Set());
      document.addEventListener(type, forward, true);
    }
    listeners.get(type).add(selector);
  }

  function forward(e) {
    if (!(e.target instanceof Element)) return;
    // Resolve every match before posting, while the DOM is still unchanged.
    const matches = [...listeners.get(e.type)]
      .map(selector => [selector, e.target.closest(selector)])
      .filter(([, element]) => element);

    for (const [selector, element] of matches) {
      post({
        type: 'event',
        event: {
          type: e.type,
          selector,
          id: element.id || null,
          // <li>, <progress> and others have a numeric `value`; only form text counts.
          value: typeof e.target.value === 'string' ? e.target.value : null,
          checked: typeof e.target.checked === 'boolean' ? e.target.checked : null,
          key: e.key ?? null,
          clientX: e.clientX ?? null, clientY: e.clientY ?? null,
          data: { ...element.dataset },
          ctrlKey: !!e.ctrlKey, shiftKey: !!e.shiftKey, altKey: !!e.altKey, metaKey: !!e.metaKey,
        },
      });
    }
  }

  // Each command fails on its own; the rest of a batch is still applied.
  function run(command) {
    try {
      if (!Object.hasOwn(ops, command.op)) throw fail('commandFailed', 'Unknown command');
      ops[command.op](command);
    } catch (error) {
      post({ type: 'error', ...describe(error), op: command.op, selector: command.selector });
    }
  }

  window.dendron = {
    // One command, or a batch of them in one task, so no frame is drawn in between.
    apply(commands) {
      if (Array.isArray(commands)) commands.forEach(run);
      else run(commands);
    },
    // Reads report failure in their result, so every host behaves the same.
    getAttribute(selector, name) {
      try {
        return { value: find(selector).getAttribute(name) };
      } catch (error) {
        return { error: describe(error) };
      }
    },
  };

  const ready = () => {
    // The browser's built-in [hidden] rule covers HTML only, not SVG.
    const style = document.createElement('style');
    style.textContent = 'svg[hidden], svg [hidden] { display: none; }';
    document.head.append(style);
    post({ type: 'ready', version: PROTOCOL });
  };

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', ready);
  else ready();
})();

//# sourceURL=dendron.js
