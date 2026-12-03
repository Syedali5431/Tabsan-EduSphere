// Plan M19.10–M19.14: booking a room from the day's chart; message groups that follow a course or class; rows of a list that
// grow; questions before something is deleted; selects that save at once; printing sign-in cards.
(function () {
    'use strict';

    // ── Questions first ──
    document.addEventListener('submit', function (e) {
        var ask = (e.submitter && e.submitter.getAttribute('data-confirm-button')) || e.target.getAttribute('data-confirm');
        if (ask && !window.confirm(ask)) e.preventDefault();
    });

    // ── Saved as soon as it is chosen; the page comes back where it was ──
    var key = 'scroll:' + location.pathname + location.search;
    document.querySelectorAll('[data-submit-on-change]').forEach(function (el) {
        el.addEventListener('change', function () {
            try { sessionStorage.setItem(key, String(window.scrollY)); } catch (err) { /* private mode */ }
            el.form.submit();
        });
    });
    try {
        var y = sessionStorage.getItem(key);
        if (y !== null) { sessionStorage.removeItem(key); window.scrollTo(0, Number(y)); }
    } catch (err) { /* private mode */ }

    // ── A list with one more row ──
    document.querySelectorAll('[data-add-row]').forEach(function (button) {
        button.addEventListener('click', function () {
            var body = button.closest('form').querySelector('[data-rows] tbody');
            var row = body.rows[body.rows.length - 1].cloneNode(true);
            row.querySelectorAll('input').forEach(function (i) { i.value = ''; });
            body.appendChild(row);
            row.querySelector('input:not([type="hidden"])').focus();
        });
    });

    // ── Message groups: only the fields of the chosen kind ──
    var groupKind = document.querySelector('[data-group-kind]');
    if (groupKind) {
        var show = function () {
            document.querySelectorAll('[data-group-for]').forEach(function (el) { el.hidden = el.getAttribute('data-group-for').split(' ').indexOf(groupKind.value) < 0; });
        };
        groupKind.addEventListener('change', show);
        show();
    }

    // ── New message: a template fills the subject and the text ──
    var template = document.querySelector('[data-message-template]');
    if (template) {
        template.addEventListener('change', function () {
            var o = template.selectedOptions[0];
            if (!o || !o.value) return;
            var subject = document.getElementById('message-subject'), body = document.getElementById('message-body');
            if (body.value.trim() && !window.confirm(template.getAttribute('data-replace'))) { template.value = ''; return; }
            subject.value = o.getAttribute('data-subject');
            body.value = o.getAttribute('data-body');
            body.focus();
        });
    }

    // ── Printing ──
    var print = document.querySelector('[data-print]');
    if (print) print.addEventListener('click', function () { window.print(); });

    // ── Booking a room ──
    var dialog = document.getElementById('book-room');
    if (!dialog || !window.bootstrap) return;
    var form = dialog.querySelector('[data-book-form]');
    function pad(n) { return (n < 10 ? '0' : '') + n; }
    function open(button, minute) {
        form.elements.resourceId.value = button.getAttribute('data-book');
        dialog.querySelector('[data-book-name]').textContent = button.getAttribute('data-name');
        dialog.querySelector('[data-book-approval]').hidden = button.getAttribute('data-approval') !== 'true';
        if (form.elements.quantity) form.elements.quantity.max = button.getAttribute('data-quantity');
        if (minute !== undefined) {
            form.elements.start.value = pad(Math.floor(minute / 60)) + ':' + pad(minute % 60);
            var end = Math.min(minute + 60, 23 * 60 + 59);
            form.elements.end.value = pad(Math.floor(end / 60)) + ':' + pad(end % 60);
        }
        window.bootstrap.Modal.getOrCreateInstance(dialog).show();
    }
    dialog.addEventListener('shown.bs.modal', function () { form.elements.purpose.focus(); });
    document.querySelectorAll('[data-room-day] [data-room]').forEach(function (row) {
        var button = row.querySelector('[data-book]');
        button.addEventListener('click', function () { open(button); });
        row.querySelector('[data-line]').addEventListener('click', function (e) {
            if (e.target.closest('.room-use')) return;
            var line = e.currentTarget, box = line.getBoundingClientRect();
            var first = Number(line.getAttribute('data-first')) * 60, last = Number(line.getAttribute('data-last')) * 60;
            // The half hour that was touched.
            open(button, Math.floor((first + (e.clientX - box.left) / box.width * (last - first)) / 30) * 30);
        });
    });
})();
