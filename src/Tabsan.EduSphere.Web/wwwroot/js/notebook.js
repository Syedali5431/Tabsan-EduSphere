// Plan M19.13 — the Notes button on a course's pages: the student's notes next to what they read. Loaded when first opened,
// saved without leaving the page; a note that is not saved yet is kept for this tab.
(function () {
    'use strict';
    var pane = document.getElementById('notebook-pane');
    if (!pane) return;
    var body = pane.querySelector('[data-notebook-body]');
    var path = location.pathname + location.search;
    var draftKey = 'note-draft:' + path;
    var loaded = false;

    function heading() {
        var h = document.querySelector('main h1, main h2, main h3');
        return ((h && h.textContent) || document.title).replace(/\s+/g, ' ').trim().slice(0, 200);
    }
    function query() {
        var q = new URLSearchParams({ pagePath: path, pageTitle: heading() });
        if (pane.dataset.offering) q.append('offeringId', pane.dataset.offering);
        return q.toString();
    }
    function draft(value) {
        try {
            if (value === undefined) return sessionStorage.getItem(draftKey) || '';
            if (value) sessionStorage.setItem(draftKey, value); else sessionStorage.removeItem(draftKey);
        } catch (e) { /* private mode */ }
        return '';
    }
    function show(html) {
        body.innerHTML = html;
        var text = body.querySelector('[data-note-body]');
        if (text) { text.value = draft(); text.addEventListener('input', function () { draft(text.value); }); }
    }
    function answer(r) {
        if (r.ok && !r.redirected) return r.text();
        return r.json().catch(function () { return {}; }).then(function (x) { throw new Error(x.message || pane.dataset.error); });
    }

    pane.addEventListener('show.bs.offcanvas', function () {
        if (loaded) return;
        fetch(pane.dataset.url + '?' + query(), { credentials: 'same-origin' }).then(answer)
            .then(function (html) { loaded = true; show(html); })
            .catch(function (e) { body.textContent = e.message; });
    });
    pane.addEventListener('shown.bs.offcanvas', function () { var t = body.querySelector('[data-note-body]'); if (t) t.focus(); });

    body.addEventListener('submit', function (e) {
        var form = e.target.closest('[data-note-form]');
        if (!form) return;
        e.preventDefault();
        var button = form.querySelector('button');
        button.disabled = true;
        fetch(form.action, { method: 'POST', credentials: 'same-origin', body: new FormData(form) }).then(answer)
            .then(function (html) { draft(''); show(html); var t = body.querySelector('[data-note-body]'); if (t) t.focus(); })
            .catch(function (x) { var error = form.querySelector('[data-note-error]'); error.textContent = x.message; error.hidden = false; button.disabled = false; });
    });
})();
