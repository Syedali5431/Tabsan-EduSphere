// Plan M19.9 — the class builder's board: drag a student to another class (or use Change on the card), keep them there, give
// them a group, and decide requests. Each change is saved at once and the server answers with the board again.
(function () {
    'use strict';
    var board = document.querySelector('[data-class-board]');
    if (!board) return;
    var errorBox = document.querySelector('[data-class-error]');
    var dragged = null;
    var busy = false;

    function token() { return (document.querySelector('input[name="__RequestVerificationToken"]') || {}).value || ''; }

    function fail(message) {
        if (!errorBox) return;
        errorBox.textContent = message || t('That could not be saved. Reload the page and try again.');
        errorBox.classList.remove('d-none');
    }

    function save(url, values, focus) {
        if (busy) return;
        busy = true;
        board.setAttribute('aria-busy', 'true');
        var body = new URLSearchParams({ id: board.dataset.plan });
        Object.keys(values).forEach(function (k) { if (values[k] !== null && values[k] !== undefined) body.append(k, values[k]); });
        // A change that fails puts the board back as it was.
        var before = board.innerHTML;
        fetch(url, { method: 'POST', credentials: 'same-origin', headers: { 'RequestVerificationToken': token() }, body: body })
            .then(function (r) {
                if (r.ok && !r.redirected) return r.text();
                return r.json().catch(function () { return {}; }).then(function (x) { throw new Error(x.message || ''); });
            })
            .then(function (html) {
                if (errorBox) errorBox.classList.add('d-none');
                board.innerHTML = html;
                var el = focus && board.querySelector(focus);
                if (el) { el.focus({ preventScroll: true }); el.scrollIntoView({ block: 'nearest' }); }
            })
            .catch(function (e) { board.innerHTML = before; fail(e.message); })
            .finally(function () { busy = false; board.removeAttribute('aria-busy'); });
    }

    function cardOf(el) { return el.closest ? el.closest('[data-student]') : null; }
    function summaryOf(id) { return '[data-student="' + id + '"] summary'; }

    function move(card, to) {
        if ((card.dataset.class || '') === (to || '')) return;
        save(board.dataset.placeUrl, { studentProfileId: card.dataset.student, classId: to || null }, summaryOf(card.dataset.student));
    }

    board.addEventListener('dragstart', function (e) {
        var card = cardOf(e.target);
        if (!card || card.getAttribute('draggable') !== 'true') return;
        dragged = card;
        card.classList.add('class-card-dragged');
        e.dataTransfer.effectAllowed = 'move';
        e.dataTransfer.setData('text/plain', card.dataset.student);
    });
    board.addEventListener('dragend', function () {
        if (dragged) dragged.classList.remove('class-card-dragged');
        dragged = null;
        board.querySelectorAll('.class-column-over').forEach(function (c) { c.classList.remove('class-column-over'); });
    });
    board.addEventListener('dragover', function (e) {
        var column = dragged && e.target.closest('[data-class-column]');
        if (!column) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = 'move';
        if (column.classList.contains('class-column-over')) return;
        board.querySelectorAll('.class-column-over').forEach(function (c) { c.classList.remove('class-column-over'); });
        column.classList.add('class-column-over');
    });
    board.addEventListener('drop', function (e) {
        var column = dragged && e.target.closest('[data-class-column]');
        if (!column) return;
        e.preventDefault();
        column.classList.remove('class-column-over');
        move(dragged, column.dataset.classColumn);
    });

    board.addEventListener('change', function (e) {
        var el = e.target;
        var card = cardOf(el);
        if (card && el.matches('[data-move]')) { move(card, el.value); return; }
        if (card && el.matches('[data-label], [data-lock]')) {
            var lock = card.querySelector('[data-lock]');
            save(board.dataset.studentUrl, { studentProfileId: card.dataset.student, locked: !!(lock && lock.checked), label: card.querySelector('[data-label]').value }, summaryOf(card.dataset.student));
            return;
        }
        var row = el.closest('[data-class-request]');
        if (row && el.matches('[data-request-must], [data-request-declined], [data-request-other]')) {
            var other = row.querySelector('[data-request-other]');
            save(board.dataset.requestUrl, {
                requestId: row.dataset.classRequest,
                must: row.querySelector('[data-request-must]').checked,
                declined: row.querySelector('[data-request-declined]').checked,
                otherStudentProfileId: other && other.value ? other.value : null
            }, '[data-class-request="' + row.dataset.classRequest + '"] [data-request-must]');
        }
    });
})();
