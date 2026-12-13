// Connects the playground to the graph view in its frame, through the view's documented scripting contract
// (window.graphView and its "graphView" messages; see docs/VISUALIZATION.md).
window.playground = (() => {
  let app = null;
  let desired = { view: "structure", from: null, to: null };
  let applied = null;

  const frame = () => document.getElementById("graph-view");
  const viewApi = () => {
    try { return frame()?.contentWindow?.graphView ?? null; } catch { return null; }
  };

  function apply() {
    const api = viewApi();
    if (!api) return false;
    applied = { ...desired };
    if (!api.lens(desired.view)) api.lens("structure");
    api.select(desired.from === null ? -1 : api.indexOf(desired.from));
    if (desired.to !== null) api.route(api.indexOf(desired.to));
    return true;
  }

  // The frame reloads whenever the graph text changes; apply the wanted state once the new view is ready.
  function applyWhenReady(attempt = 0) {
    if (apply() || attempt > 50) return;
    setTimeout(() => applyWhenReady(attempt + 1), 60);
  }

  window.addEventListener("message", event => {
    const message = event.data;
    if (!app || !message || message.type !== "graphView" || event.source !== frame()?.contentWindow) return;
    // Ignore the echoes of our own calls: the view reports the selection, then the route, after apply().
    if (applied && message.from === applied.from && (message.to === applied.to || message.to === null)) return;
    applied = null;
    app.invokeMethodAsync("OnViewSelection", message.from, message.to);
  });

  return {
    init(reference) {
      app = reference;
      frame()?.addEventListener("load", () => applyWhenReady());
    },
    show(view, from, to) {
      desired = { view, from: from ?? null, to: to ?? null };
      applyWhenReady();
    },
    setQuery(query) {
      try { history.replaceState(null, "", location.pathname + query); } catch { /* not allowed here; the link button still works */ }
    },
    download(name, text) {
      const url = URL.createObjectURL(new Blob([text], { type: "text/plain" }));
      const link = Object.assign(document.createElement("a"), { href: url, download: name });
      document.body.append(link);
      link.click();
      link.remove();
      URL.revokeObjectURL(url);
    },
  };
})();
