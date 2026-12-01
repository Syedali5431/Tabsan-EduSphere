// In-video questions: the player stops at each question's moment until the student answers (for an embedded video,
// whose playback the page cannot control, each question is answered under the video). The answer goes to
// /Portal/AnswerVideoQuestion, which says whether it was right and why.
(function () {
    'use strict';
    var t = window.t || function (s) { return s; };
    var data = document.getElementById('video-questions');
    var extras = document.querySelector('[data-video-extras]');
    if (!data || !extras) return;
    var questions = [];
    try { questions = JSON.parse(data.textContent || '[]'); } catch (e) { return; }
    var player = document.querySelector('video[data-video-player]');
    var panel = extras.querySelector('[data-video-question-panel]');
    var token = (document.querySelector('input[name="__RequestVerificationToken"]') || {}).value || '';
    var asked = {};

    // withQuestion: the pop-up panel shows the question; the list under an embedded video already prints it.
    function render(q, into, onDone, withQuestion) {
        into.innerHTML = '';
        if (withQuestion) {
            var legend = document.createElement('p');
            legend.className = 'fw-semibold mb-2';
            legend.textContent = q.question;
            into.appendChild(legend);
        }
        var row = document.createElement('div');
        row.className = 'd-flex flex-wrap gap-2';
        q.choices.forEach(function (c) {
            var b = document.createElement('button');
            b.type = 'button';
            b.className = 'btn btn-sm btn-outline-primary';
            b.textContent = c.text;
            b.addEventListener('click', function () { answer(q, c.index, into, onDone); });
            row.appendChild(b);
        });
        into.appendChild(row);
    }

    function answer(q, choice, into, onDone) {
        var body = new URLSearchParams();
        body.append('questionId', q.id);
        body.append('choice', String(choice));
        body.append('__RequestVerificationToken', token);
        into.querySelectorAll('button').forEach(function (b) { b.disabled = true; });
        fetch('/Portal/AnswerVideoQuestion', { method: 'POST', body: body, credentials: 'same-origin' })
            .then(function (r) { return r.json().then(function (j) { return { ok: r.ok, j: j }; }); })
            .then(function (res) {
                into.innerHTML = '';
                var p = document.createElement('p');
                p.className = 'mb-2 ' + (res.ok && res.j.correct ? 'text-success' : 'text-danger');
                p.setAttribute('data-video-answer', res.ok && res.j.correct ? 'right' : 'wrong');
                p.textContent = !res.ok ? (res.j.message ? t(res.j.message) : t('The answer could not be saved.'))
                    : res.j.correct ? t('Right!') : t('Not quite. The right answer is: {0}', [q.choices[res.j.correctChoice] ? q.choices[res.j.correctChoice].text : '']);
                into.appendChild(p);
                if (res.ok && res.j.explanation) { var why = document.createElement('p'); why.className = 'small mb-2'; why.textContent = res.j.explanation; into.appendChild(why); }
                q.answered = true;
                if (onDone) {
                    var go = document.createElement('button');
                    go.type = 'button';
                    go.className = 'btn btn-sm btn-primary';
                    go.textContent = t('Continue the video');
                    go.addEventListener('click', onDone);
                    into.appendChild(go);
                    go.focus();
                }
            })
            .catch(function () { into.textContent = t('The answer could not be saved.'); });
    }

    if (player && panel) {
        // Stop at each unanswered question once per viewing.
        player.addEventListener('timeupdate', function () {
            var now = player.currentTime;
            for (var i = 0; i < questions.length; i++) {
                var q = questions[i];
                if (q.answered || asked[q.id] || now < q.at || now > q.at + 2) continue;
                asked[q.id] = true;
                player.pause();
                panel.hidden = false;
                render(q, panel, function () { panel.hidden = true; player.play(); }, true);
                var first = panel.querySelector('button');
                if (first) first.focus();
                break;
            }
        });
    } else {
        // Embedded video: answer each question under the video.
        questions.forEach(function (q) {
            var into = extras.querySelector('[data-video-question-answers="' + q.id + '"]');
            if (into) render(q, into, null, false);
        });
    }
})();
