// Arbor runtime: resolves selectors, executes commands, forwards events.
// Host-neutral: the host defines window.arborHost.post(string).
(() => {
  const listeners = new Map(); // event type -> Set of selectors

  const post = message => window.arborHost.post(JSON.stringify(message));

  function find(selector) {
    const element = document.querySelector(selector);
    if (!element) throw new Error(`No element matches '${selector}'`);
    return element;
  }

  const ops = {
    text:        c => find(c.selector).textContent = c.value,
    html:        c => find(c.selector).innerHTML = c.value,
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
        event: e.type,
        selector,
        id: element.id || null,
        value: e.target.value ?? null,
        checked: e.target.checked ?? null,
        key: e.key ?? null,
        data: { ...element.dataset },
        ctrlKey: !!e.ctrlKey, shiftKey: !!e.shiftKey, altKey: !!e.altKey, metaKey: !!e.metaKey,
      });
    }
  }

  window.arbor = {
    apply(command) {
      try {
        ops[command.op](command);
      } catch (error) {
        post({ type: 'error', message: `${command.op}: ${error.message}` });
      }
    },
    getAttribute: (selector, name) => find(selector).getAttribute(name),
  };

  const ready = () => {
    // The browser's built-in [hidden] rule covers HTML only, not SVG.
    const style = document.createElement('style');
    style.textContent = 'svg[hidden], svg [hidden] { display: none; }';
    document.head.append(style);
    post({ type: 'ready' });
  };

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', ready);
  else ready();
})();
