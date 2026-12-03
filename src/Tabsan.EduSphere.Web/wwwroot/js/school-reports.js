// Plan M20.1: writing school reports — how many students are finished, sentences to use again, the AI tidying a comment, and a
// question before leaving with changes that are not saved.
(function () {
    'use strict';
    var form = document.querySelector('[data-report-form]');
    if (!form) return;
    function t(text, values) { return window.t ? window.t(text, values) : text; }
    function post(url, values) {
        var data = new FormData();
        Object.keys(values).forEach(function (k) { data.append(k, values[k]); });
        data.append('__RequestVerificationToken', form.querySelector('input[name="__RequestVerificationToken"]').value);
        return fetch(url, { method: 'POST', body: data, credentials: 'same-origin' })
            .then(function (r) { return r.json().catch(function () { return {}; }).then(function (j) { return { ok: r.ok, j: j }; }); })
            .catch(function () { return { ok: false, j: {} }; });
    }

    // ── How many are finished ──
    var progress = form.querySelector('[data-report-progress]');
    var changed = false;
    function count() {
        if (!progress) return;
        var ratings = progress.hasAttribute('data-ratings');
        var done = Array.prototype.filter.call(form.querySelectorAll('[data-report-student]'), function (card) {
            return card.querySelector('[data-comment]').value.trim() && (!ratings || Array.prototype.every.call(card.querySelectorAll('select[name]'), function (s) { return s.value; }));
        }).length;
        progress.textContent = t('{0} of {1} finished', [done, progress.getAttribute('data-total')]);
    }
    form.addEventListener('input', function (e) { if (e.target.name) { changed = true; count(); } });
    form.addEventListener('change', function (e) { if (e.target.name) { changed = true; count(); } });
    form.addEventListener('submit', function (e) { if (!e.defaultPrevented) changed = false; });
    window.addEventListener('beforeunload', function (e) { if (changed) { e.preventDefault(); e.returnValue = ''; } });

    // ── Sentences to use again ──
    var box = document.querySelector('[data-phrases]');
    var list = box && box.querySelector('[data-phrase-list]');
    function phrases() { return list ? Array.prototype.map.call(list.children, function (li) { return li.querySelector('span').textContent; }) : []; }
    function refill() {
        var all = phrases();
        form.querySelectorAll('[data-phrase-picker]').forEach(function (s) {
            s.hidden = all.length === 0;
            while (s.options.length > 1) s.remove(1);
            all.forEach(function (p) { s.add(new Option(p.replace(/\{name\}/gi, s.getAttribute('data-name')), p)); });
        });
    }
    function show(items) {
        list.textContent = '';
        items.forEach(function (p) {
            var li = document.createElement('li'), text = document.createElement('span'), b = document.createElement('button');
            li.className = 'list-group-item d-flex justify-content-between align-items-center gap-2 px-0';
            li.setAttribute('data-phrase', p.id);
            text.dir = 'auto';
            text.textContent = p.text;
            b.type = 'button';
            b.className = 'btn btn-sm btn-outline-danger';
            b.setAttribute('data-remove-phrase', '');
            b.textContent = t('Remove');
            li.appendChild(text); li.appendChild(b);
            list.appendChild(li);
        });
        refill();
    }
    if (box) {
        var error = box.querySelector('[data-phrase-error]');
        var send = function (values, after) {
            error.textContent = '';
            post('/Portal/SaveReportPhrase', values).then(function (r) {
                if (r.ok) { show(r.j); if (after) after(); }
                else error.textContent = t(r.j.message || 'That could not be saved.');
            });
        };
        box.querySelector('[data-add-phrase]').addEventListener('submit', function (e) {
            e.preventDefault();
            var input = e.target.elements.text;
            send({ text: input.value }, function () { input.value = ''; input.focus(); });
        });
        list.addEventListener('click', function (e) {
            if (e.target.closest('[data-remove-phrase]')) send({ removeId: e.target.closest('[data-phrase]').getAttribute('data-phrase') });
        });
    }

    // ── Under each comment ──
    form.querySelectorAll('[data-comment]').forEach(function (area) {
        var card = area.closest('[data-report-student]');
        var name = card.getAttribute('data-first-name') || '';
        var label = form.querySelector('label[for="' + area.id + '"]');
        var row = document.createElement('div');
        row.className = 'd-flex flex-wrap align-items-center gap-2 mt-1';
        function changedNow() { area.dispatchEvent(new Event('input', { bubbles: true })); }

        if (box) {
            var picker = document.createElement('select');
            picker.className = 'form-select form-select-sm';
            picker.style.maxWidth = '18rem';
            picker.setAttribute('data-phrase-picker', '');
            picker.setAttribute('data-name', name);
            picker.setAttribute('aria-label', t('Put in a sentence') + ': ' + card.getAttribute('data-report-student'));
            picker.add(new Option(t('Put in a sentence'), ''));
            picker.addEventListener('change', function (e) {
                e.stopPropagation();
                if (!picker.value) return;
                var text = picker.value.replace(/\{name\}/gi, name);
                area.value = (area.value.trim() ? area.value.trim() + ' ' : '') + text;
                picker.value = '';
                changedNow();
                area.focus();
            });
            row.appendChild(picker);
        }
        if (form.hasAttribute('data-ai')) {
            var ai = document.createElement('button'), said = document.createElement('span');
            ai.type = 'button';
            ai.className = 'btn btn-sm btn-outline-secondary';
            ai.textContent = t('Tidy with AI');
            ai.setAttribute('aria-label', t('Tidy with AI') + ': ' + card.getAttribute('data-report-student') + (label ? ', ' + label.textContent : ''));
            said.className = 'small';
            said.setAttribute('role', 'status');
            ai.addEventListener('click', function () {
                var before = area.value;
                if (!before.trim()) { said.textContent = t('Write something first.'); return; }
                // The AI does not need to know who it is about.
                var first = name.length > 1 ? new RegExp('(^|[^\\p{L}])' + name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + '(?![\\p{L}])', 'gu') : null;
                var holder = document.createElement('p');
                holder.textContent = first ? before.replace(first, '$1Sam') : before;
                ai.disabled = true;
                said.textContent = t('The AI is working on it…');
                post('/Portal/AiRewrite', { html: holder.outerHTML, action: 'report-comment' }).then(function (r) {
                    ai.disabled = false;
                    if (!r.ok || !r.j.html) { said.textContent = t((r.j && r.j.message) || 'The AI could not do that just now. Try again.'); return; }
                    if (area.value !== before) { said.textContent = t('You changed the comment meanwhile, so it was left as it is.'); return; }
                    var parsed = new DOMParser().parseFromString(r.j.html, 'text/html');
                    var text = (parsed.body.textContent || '').replace(/\s+/g, ' ').trim();
                    if (first) text = text.replace(/(^|[^\p{L}])Sam(?![\p{L}])/gu, function (m, lead) { return lead + name; });
                    if (!text) { said.textContent = t('The AI could not do that just now. Try again.'); return; }
                    area.value = text.slice(0, area.maxLength > 0 ? area.maxLength : undefined);
                    changedNow();
                    said.textContent = t('Changed by the AI. Read it before you save.') + ' ';
                    var back = document.createElement('button');
                    back.type = 'button';
                    back.className = 'btn btn-link btn-sm p-0 align-baseline';
                    back.textContent = t('Put the old text back');
                    back.addEventListener('click', function () { area.value = before; changedNow(); said.textContent = t('The old text is back.'); });
                    said.appendChild(back);
                });
            });
            row.appendChild(ai);
            row.appendChild(said);
        }
        if (row.children.length) area.insertAdjacentElement('afterend', row);
    });
    refill();
})();
