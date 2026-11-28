// The content editor. Every <textarea data-rich-editor> becomes a formatting editor: headings, bold and italic, lists,
// alignment, links, pictures (uploaded to the portal, with a description), tables with a header row, maths typed as
// LaTeX (shown as MathML by the browser), undo, and an accessibility check. The textarea keeps the HTML that is sent;
// the server cleans it again through its allow-list. Plain text already in the box is turned into paragraphs.
(function () {
    'use strict';
    var t = window.t || function (s, v) { return v ? s.replace(/\{(\d+)\}/g, function (m, i) { return v[i]; }) : s; };

    // ── LaTeX → MathML (the common school subset) ───────────────────────────
    var SYMBOLS = {
        alpha: 'α', beta: 'β', gamma: 'γ', delta: 'δ', epsilon: 'ε', varepsilon: 'ε', zeta: 'ζ', eta: 'η', theta: 'θ', iota: 'ι', kappa: 'κ',
        lambda: 'λ', mu: 'μ', nu: 'ν', xi: 'ξ', pi: 'π', rho: 'ρ', sigma: 'σ', tau: 'τ', upsilon: 'υ', phi: 'φ', varphi: 'φ', chi: 'χ', psi: 'ψ',
        omega: 'ω', Gamma: 'Γ', Delta: 'Δ', Theta: 'Θ', Lambda: 'Λ', Xi: 'Ξ', Pi: 'Π', Sigma: 'Σ', Phi: 'Φ', Psi: 'Ψ', Omega: 'Ω'
    };
    var OPERATORS = {
        times: '×', div: '÷', pm: '±', mp: '∓', cdot: '·', le: '≤', leq: '≤', ge: '≥', geq: '≥', ne: '≠', neq: '≠', approx: '≈', equiv: '≡',
        sim: '∼', propto: '∝', infty: '∞', to: '→', rightarrow: '→', leftarrow: '←', Rightarrow: '⇒', Leftrightarrow: '⇔', sum: '∑', prod: '∏',
        int: '∫', partial: '∂', nabla: '∇', in: '∈', notin: '∉', subset: '⊂', subseteq: '⊆', cup: '∪', cap: '∩', forall: '∀', exists: '∃',
        angle: '∠', perp: '⊥', parallel: '∥', degree: '°', circ: '∘', ldots: '…', cdots: '⋯', therefore: '∴', because: '∵', neg: '¬',
        wedge: '∧', vee: '∨', '%': '%', '{': '{', '}': '}', ',': ' ', ';': ' ', quad: ' ', qquad: '  '
    };
    var FUNCTIONS = ['sin', 'cos', 'tan', 'sec', 'csc', 'cot', 'log', 'ln', 'exp', 'lim', 'max', 'min', 'det', 'gcd'];
    var ACCENTS = { vec: '→', bar: '‾', overline: '‾', hat: '^', dot: '˙', tilde: '~' };

    function esc(s) { return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }

    function latexToMathml(src) {
        var i = 0;
        function peek() { return src[i]; }
        function skip() { while (i < src.length && /\s/.test(src[i])) i++; }
        function command() {
            var start = ++i;
            if (i < src.length && !/[a-zA-Z]/.test(src[i])) { i++; return src[start]; }
            while (i < src.length && /[a-zA-Z]/.test(src[i])) i++;
            return src.slice(start, i);
        }
        function group() {
            skip();
            if (peek() !== '{') return atom();
            i++;
            var inner = sequence('}');
            if (peek() !== '}') throw new Error(t('A "{" is not closed.'));
            i++;
            return '<mrow>' + inner + '</mrow>';
        }
        function atom() {
            skip();
            var c = peek();
            if (c === undefined) throw new Error(t('Something is missing at the end.'));
            if (c === '{') return group();
            if (/[0-9.]/.test(c)) { var s = i; while (i < src.length && /[0-9.]/.test(src[i])) i++; return '<mn>' + src.slice(s, i) + '</mn>'; }
            if (/[a-zA-Z]/.test(c)) { i++; return '<mi>' + c + '</mi>'; }
            if (c === '\\') {
                var name = command();
                if (name === 'frac' || name === 'dfrac') return '<mfrac>' + group() + group() + '</mfrac>';
                if (name === 'sqrt') {
                    skip();
                    if (peek() === '[') { i++; var index = sequence(']'); i++; return '<mroot>' + group() + '<mrow>' + index + '</mrow></mroot>'; }
                    return '<msqrt>' + group() + '</msqrt>';
                }
                if (name === 'text' || name === 'mathrm') {
                    skip();
                    if (peek() !== '{') throw new Error(t('Write the words in braces, for example {0}.', ['\\text{area}']));
                    var end = src.indexOf('}', i);
                    if (end < 0) throw new Error(t('A "{" is not closed.'));
                    var text = src.slice(i + 1, end);
                    i = end + 1;
                    return '<mtext>' + esc(text) + '</mtext>';
                }
                if (name === 'left' || name === 'right') {
                    skip();
                    var f = peek() === '\\' ? OPERATORS[command()] || '' : src[i++];
                    return f === '.' ? '' : '<mo fence="true">' + esc(f) + '</mo>';
                }
                if (ACCENTS[name]) return '<mover accent="true">' + group() + '<mo>' + ACCENTS[name] + '</mo></mover>';
                if (SYMBOLS[name]) return '<mi>' + SYMBOLS[name] + '</mi>';
                if (OPERATORS[name] !== undefined) return name === ',' || name === ';' || name === 'quad' || name === 'qquad' ? '<mspace width="0.5em"></mspace>' : '<mo>' + esc(OPERATORS[name]) + '</mo>';
                if (FUNCTIONS.indexOf(name) >= 0) return '<mi>' + name + '</mi>';
                throw new Error(t('Unknown command {0}.', ['\\' + name]));
            }
            i++;
            if ('+-=<>()[]|,/!\':;*'.indexOf(c) >= 0) return '<mo>' + esc(c === '-' ? '−' : c === '*' ? '×' : c) + '</mo>';
            throw new Error(t('"{0}" cannot be used here.', [c]));
        }
        function withScripts() {
            var base = atom(), sub = null, sup = null;
            for (;;) {
                skip();
                if (peek() === '_' && sub === null) { i++; sub = group(); continue; }
                if (peek() === '^' && sup === null) { i++; sup = group(); continue; }
                break;
            }
            if (sub !== null && sup !== null) return '<msubsup>' + base + sub + sup + '</msubsup>';
            if (sub !== null) return '<msub>' + base + sub + '</msub>';
            if (sup !== null) return '<msup>' + base + sup + '</msup>';
            return base;
        }
        function sequence(stop) {
            var out = '';
            for (;;) {
                skip();
                if (i >= src.length || peek() === stop || (peek() === '}' && stop !== '}')) break;
                out += withScripts();
            }
            return out;
        }
        var body = sequence(null);
        if (i < src.length) throw new Error(t('There is an extra "{0}".', [src[i]]));
        if (!body) throw new Error(t('Type the maths first.'));
        return '<math display="inline"><semantics><mrow>' + body + '</mrow><annotation encoding="application/x-tex">' + esc(src) + '</annotation></semantics></math>';
    }
    window.latexToMathml = latexToMathml;

    // ── Accessibility check ──────────────────────────────────────────────────
    var VAGUE = ['click here', 'here', 'link', 'read more', 'more', 'this', 'this link'];
    function checkAccessibility(area) {
        var problems = [];
        area.querySelectorAll('img').forEach(function (img) {
            if (!img.hasAttribute('alt')) problems.push(t('A picture has no description. Describe it for people who cannot see it.'));
            else if (!img.getAttribute('alt').trim()) problems.push(t('A picture is marked as decoration (no description). If it shows something important, describe it.'));
        });
        area.querySelectorAll('table').forEach(function (table) {
            if (!table.querySelector('th')) problems.push(t('A table has no header row. Screen readers use it to read each cell.'));
        });
        var last = 1;
        area.querySelectorAll('h1, h2, h3, h4, h5, h6').forEach(function (h) {
            var level = +h.tagName[1];
            if (!h.textContent.trim()) problems.push(t('A heading is empty.'));
            if (level > last + 1) problems.push(t('A heading skips a level ({0} after {1}). Use the next level down.', ['H' + level, 'H' + last]));
            last = level;
        });
        area.querySelectorAll('a').forEach(function (a) {
            var text = a.textContent.trim().toLowerCase();
            if (!text) problems.push(t('A link has no text.'));
            else if (VAGUE.indexOf(text) >= 0) problems.push(t('The link "{0}" does not say where it goes. Use words that describe the page.', [a.textContent.trim()]));
            else if (/^https?:\/\//.test(text)) problems.push(t('A link shows its address. Use words that describe the page instead.'));
        });
        area.querySelectorAll('p').forEach(function (p) {
            var text = p.textContent.trim();
            var strong = p.querySelector('strong, b');
            if (text && text.length < 60 && strong && strong.textContent.trim() === text && p.children.length === 1)
                problems.push(t('"{0}" looks like a heading. Use a heading so it can be found and read as one.', [text]));
        });
        return problems;
    }
    window.checkRichAccessibility = checkAccessibility;

    // ── Pasting: keep structure, drop styles and anything unsafe ─────────────
    var KEEP = /^(P|BR|H[1-6]|STRONG|B|EM|I|U|S|SUB|SUP|UL|OL|LI|A|IMG|TABLE|THEAD|TBODY|TR|TH|TD|CAPTION|BLOCKQUOTE|PRE|CODE)$/;
    function cleanPaste(html) {
        var doc = new DOMParser().parseFromString(html, 'text/html');
        function walk(node, into) {
            node.childNodes.forEach(function (child) {
                if (child.nodeType === 3) { into.appendChild(document.createTextNode(child.textContent)); return; }
                if (child.nodeType !== 1) return;
                var tag = child.tagName;
                if (/^(SCRIPT|STYLE|META|LINK|TITLE|IFRAME|OBJECT|SVG)$/.test(tag)) return;
                if (!KEEP.test(tag)) { walk(child, into); return; }
                var el = document.createElement(tag.toLowerCase());
                if (tag === 'A' && /^(https?:|mailto:)/i.test(child.getAttribute('href') || '')) el.setAttribute('href', child.getAttribute('href'));
                if (tag === 'IMG') {
                    var src = child.getAttribute('src') || '';
                    if (!/^https:\/\//i.test(src) && src.indexOf('/Portal/EditorImage/') !== 0) return;
                    el.setAttribute('src', src);
                    el.setAttribute('alt', child.getAttribute('alt') || '');
                }
                walk(child, el);
                into.appendChild(el);
            });
        }
        var out = document.createElement('div');
        walk(doc.body, out);
        return out.innerHTML;
    }

    // ── The editor ───────────────────────────────────────────────────────────
    function textToHtml(text) {
        return text.replace(/\r\n/g, '\n').trim().split(/\n{2,}/).map(function (p) { return '<p>' + esc(p).replace(/\n/g, '<br>') + '</p>'; }).join('');
    }

    function button(label, icon, onClick) {
        var b = document.createElement('button');
        b.type = 'button';
        b.className = 'rt-btn';
        b.title = label;
        b.setAttribute('aria-label', label);
        b.innerHTML = icon;
        b.addEventListener('mousedown', function (e) { e.preventDefault(); });
        b.addEventListener('click', onClick);
        return b;
    }

    // AI help (editors marked data-rich-ai, for staff): asked once per page whether AI is set up.
    var aiStatus = null;
    function aiAvailable() {
        if (!aiStatus) aiStatus = fetch('/Portal/AiStatus', { credentials: 'same-origin' })
            .then(function (r) { return r.ok ? r.json() : { available: false }; })
            .then(function (j) { return !!(j && j.available); })
            .catch(function () { return false; });
        return aiStatus;
    }

    function enhance(textarea) {
        if (textarea.dataset.richReady) return;
        textarea.dataset.richReady = '1';
        var form = textarea.form;
        var required = textarea.required;
        textarea.required = false;

        var wrap = document.createElement('div');
        wrap.className = 'rt-editor';
        var toolbar = document.createElement('div');
        toolbar.className = 'rt-toolbar';
        toolbar.setAttribute('role', 'toolbar');
        toolbar.setAttribute('aria-label', t('Formatting'));
        var area = document.createElement('div');
        area.className = 'rt-area rich-content';
        area.contentEditable = 'true';
        area.setAttribute('role', 'textbox');
        area.setAttribute('aria-multiline', 'true');
        var label = textarea.id ? document.querySelector('label[for="' + textarea.id + '"]') : null;
        area.setAttribute('aria-label', label ? label.textContent.trim() : (textarea.getAttribute('aria-label') || t('Text')));
        if (textarea.placeholder) area.dataset.placeholder = textarea.placeholder;
        var report = document.createElement('div');
        report.className = 'rt-report small';
        report.setAttribute('role', 'status');
        report.setAttribute('aria-live', 'polite');
        var fileInput = document.createElement('input');
        fileInput.type = 'file';
        fileInput.accept = 'image/png,image/jpeg,image/gif,image/webp';
        fileInput.hidden = true;

        function load() {
            var v = textarea.value || '';
            area.innerHTML = /^\s*</.test(v) ? v : (v.trim() ? textToHtml(v) : '');
        }
        function isBlock(n) { return n.nodeType === 1 && /^(P|DIV|H[1-6]|UL|OL|TABLE|BLOCKQUOTE|PRE|FIGURE|HR)$/.test(n.tagName); }
        // Typing in an empty editor starts a paragraph (not loose text).
        area.addEventListener('focus', function () {
            if (area.innerHTML.trim() !== '' && area.innerHTML !== '<br>') return;
            area.innerHTML = '<p><br></p>';
            var r = document.createRange();
            r.setStart(area.firstChild, 0);
            r.collapse(true);
            var sel = window.getSelection();
            sel.removeAllRanges();
            sel.addRange(r);
        });
        function save() {
            var html = area.innerHTML.trim();
            var empty = !area.textContent.trim() && !area.querySelector('img, math, table');
            textarea.value = empty ? '' : html;
        }
        // The place in the text to come back to after a question below the toolbar takes the focus.
        var saved = null;
        function keepPlace() {
            var sel = window.getSelection();
            saved = sel && sel.rangeCount && area.contains(sel.getRangeAt(0).commonAncestorContainer) ? sel.getRangeAt(0).cloneRange() : null;
        }
        function backToPlace() {
            area.focus();
            if (!saved) return;
            var sel = window.getSelection();
            sel.removeAllRanges();
            sel.addRange(saved);
        }
        function exec(cmd, value) { area.focus(); document.execCommand(cmd, false, value || null); save(); }
        // Inserted through the DOM, not execCommand('insertHTML'), which breaks MathML apart and copies computed styles.
        // Tables and other blocks go after the paragraph the cursor is in.
        function insert(html) {
            backToPlace();
            var sel = window.getSelection();
            if (!sel.rangeCount || !area.contains(sel.getRangeAt(0).commonAncestorContainer)) {
                var end = document.createRange();
                end.selectNodeContents(area);
                end.collapse(false);
                sel.removeAllRanges();
                sel.addRange(end);
            }
            var tpl = document.createElement('template');
            tpl.innerHTML = html;
            var fragment = tpl.content;
            var last = fragment.lastChild;
            if (/^\s*<(table|h[1-6]|ul|ol|blockquote)\b/i.test(html)) {
                var node = sel.getRangeAt(0).startContainer;
                while (node && node.parentNode !== area) node = node.parentNode;
                if (node && node !== area) {
                    // A line of loose text and formulas stays together: the block goes after all of it.
                    while (node.nextSibling && !isBlock(node.nextSibling)) node = node.nextSibling;
                    area.insertBefore(fragment, node.nextSibling);
                }
                else area.appendChild(fragment);
            } else {
                var range = sel.getRangeAt(0);
                range.deleteContents();
                range.insertNode(fragment);
            }
            if (last) {
                var after = document.createRange();
                after.setStartAfter(last);
                after.collapse(true);
                sel.removeAllRanges();
                sel.addRange(after);
            }
            save();
        }

        // A question asked in a small panel under the toolbar (not a browser pop-up): Enter answers, Escape cancels.
        var panel = document.createElement('div');
        panel.className = 'rt-panel';
        panel.hidden = true;
        function ask(question, value, hint, onAnswer) {
            keepPlace();
            panel.innerHTML = '';
            var id = 'rt-ask-' + Math.random().toString(36).slice(2);
            var label = document.createElement('label');
            label.className = 'form-label small mb-1';
            label.htmlFor = id;
            label.textContent = question;
            var row = document.createElement('div');
            row.className = 'd-flex flex-wrap gap-2';
            var input = document.createElement('input');
            input.className = 'form-control form-control-sm';
            input.id = id;
            input.value = value || '';
            input.style.maxWidth = '32rem';
            var ok = document.createElement('button');
            ok.type = 'button';
            ok.className = 'btn btn-sm btn-primary';
            ok.textContent = t('Insert');
            var cancel = document.createElement('button');
            cancel.type = 'button';
            cancel.className = 'btn btn-sm btn-outline-secondary';
            cancel.textContent = t('Cancel');
            row.appendChild(input);
            row.appendChild(ok);
            row.appendChild(cancel);
            panel.appendChild(label);
            panel.appendChild(row);
            if (hint) {
                var help = document.createElement('div');
                help.className = 'form-text';
                help.textContent = hint;
                panel.appendChild(help);
            }
            function close() { panel.hidden = true; panel.innerHTML = ''; }
            function answer() { var v = input.value; close(); onAnswer(v); }
            ok.addEventListener('click', answer);
            cancel.addEventListener('click', function () { close(); backToPlace(); });
            input.addEventListener('keydown', function (e) {
                if (e.key === 'Enter') { e.preventDefault(); answer(); }
                else if (e.key === 'Escape') { e.preventDefault(); close(); backToPlace(); }
            });
            panel.hidden = false;
            input.focus();
            input.select();
        }
        function block() {
            var sel = window.getSelection();
            var node = sel && sel.rangeCount ? sel.getRangeAt(0).startContainer : null;
            while (node && node !== area) {
                if (node.nodeType === 1 && /^(P|H[1-6]|LI|BLOCKQUOTE|DIV|TD|TH)$/.test(node.tagName)) return node;
                node = node.parentNode;
            }
            return null;
        }
        function align(cls) {
            var b = block();
            if (!b) { exec('formatBlock', 'p'); b = block(); }
            if (!b) return;
            b.classList.remove('text-start', 'text-center', 'text-end');
            if (cls) b.classList.add(cls);
            save();
        }
        function upload(file) {
            if (!file) return;
            if (file.size > 5 * 1024 * 1024) { report.textContent = t('A picture can be up to 5 MB.'); return; }
            ask(t('Describe the picture for people who cannot see it (leave empty only if it is decoration):'), '', null, function (alt) { send(file, alt); });
        }
        function send(file, alt) {
            var data = new FormData();
            data.append('file', file);
            var token = (form && form.querySelector('input[name="__RequestVerificationToken"]')) || document.querySelector('input[name="__RequestVerificationToken"]');
            if (token) data.append('__RequestVerificationToken', token.value);
            report.textContent = t('Adding the picture…');
            fetch('/Portal/UploadEditorImage', { method: 'POST', body: data, credentials: 'same-origin' })
                .then(function (r) { return r.json().then(function (j) { return { ok: r.ok, j: j }; }); })
                .then(function (res) {
                    if (!res.ok || !res.j.url) { report.textContent = (res.j && res.j.message) || t('The picture could not be added.'); return; }
                    report.textContent = '';
                    insert('<img src="' + esc(res.j.url) + '" alt="' + esc(alt.trim()) + '" class="rt-img-medium">');
                })
                .catch(function () { report.textContent = t('The picture could not be added.'); });
        }

        var style = document.createElement('select');
        style.className = 'form-select form-select-sm rt-style';
        style.setAttribute('aria-label', t('Text style'));
        [['p', t('Normal text')], ['h2', t('Heading')], ['h3', t('Subheading')], ['h4', t('Small heading')], ['blockquote', t('Quote')]].forEach(function (o) {
            var opt = document.createElement('option');
            opt.value = o[0];
            opt.textContent = o[1];
            style.appendChild(opt);
        });
        style.addEventListener('change', function () { exec('formatBlock', style.value); });

        var tools = [
            button(t('Bold'), '<b>B</b>', function () { exec('bold'); }),
            button(t('Italic'), '<i>I</i>', function () { exec('italic'); }),
            button(t('Underline'), '<u>U</u>', function () { exec('underline'); }),
            button(t('Subscript'), 'x<sub>2</sub>', function () { exec('subscript'); }),
            button(t('Superscript'), 'x<sup>2</sup>', function () { exec('superscript'); }),
            'sep',
            button(t('Bulleted list'), '•≡', function () { exec('insertUnorderedList'); }),
            button(t('Numbered list'), '1≡', function () { exec('insertOrderedList'); }),
            button(t('Align left'), '⫷', function () { align(null); }),
            button(t('Centre'), '≡', function () { align('text-center'); }),
            button(t('Align right'), '⫸', function () { align('text-end'); }),
            'sep',
            button(t('Link'), '🔗', function () {
                var sel = window.getSelection();
                var chosen = sel && area.contains(sel.anchorNode) ? sel.toString().trim() : '';
                ask(t('Link address (https://…):'), 'https://', null, function (url) {
                    url = (url || '').trim();
                    if (!url || url === 'https://') { backToPlace(); return; }
                    if (!/^(https?:\/\/|mailto:)/i.test(url)) { report.textContent = t('Use an address that starts with https:// or mailto:.'); backToPlace(); return; }
                    if (chosen) { backToPlace(); document.execCommand('createLink', false, url); save(); }
                    else insert('<a href="' + esc(url) + '">' + esc(url) + '</a>');
                });
            }),
            button(t('Remove link'), '⛓', function () { exec('unlink'); }),
            button(t('Picture'), '🖼', function () { fileInput.click(); }),
            button(t('Table'), '▦', function () {
                ask(t('Rows and columns, for example 3x4 (the first row is the header):'), '3x3', null, function (size) {
                    var m = /^\s*(\d{1,2})\s*[x×*,]\s*(\d{1,2})\s*$/.exec(size || '');
                    if (!m) { backToPlace(); return; }
                    var rows = Math.max(2, Math.min(+m[1], 30)), cols = Math.max(1, Math.min(+m[2], 10));
                    var html = '<table class="rt-table"><thead><tr>';
                    for (var c = 0; c < cols; c++) html += '<th scope="col">' + t('Heading') + ' ' + (c + 1) + '</th>';
                    html += '</tr></thead><tbody>';
                    for (var r = 1; r < rows; r++) { html += '<tr>'; for (var d = 0; d < cols; d++) html += '<td><br></td>'; html += '</tr>'; }
                    insert(html + '</tbody></table><p><br></p>');
                });
            }),
            button(t('Maths'), '∑', function () {
                ask(t('Type the maths in LaTeX, for example {0} or {1}:', ['\\frac{1}{2} + x^2', '\\sqrt{a^2+b^2}']), '', null, function (latex) {
                    if (!latex || !latex.trim()) { backToPlace(); return; }
                    try { insert(latexToMathml(latex.trim()) + '&nbsp;'); report.textContent = ''; }
                    catch (e) { report.textContent = t('The maths could not be read: {0}', [e.message]); backToPlace(); }
                });
            }),
            'sep',
            button(t('Undo'), '↶', function () { exec('undo'); }),
            button(t('Redo'), '↷', function () { exec('redo'); }),
            button(t('Clear formatting'), '⌫', function () { exec('removeFormat'); }),
            button(t('Check accessibility'), '✓♿', function () {
                var problems = checkAccessibility(area);
                report.innerHTML = '';
                if (!problems.length) { report.textContent = t('No accessibility problems found.'); return; }
                var list = document.createElement('ul');
                list.className = 'mb-0';
                problems.forEach(function (p) { var li = document.createElement('li'); li.textContent = p; list.appendChild(li); });
                var head = document.createElement('div');
                head.className = 'fw-semibold';
                head.textContent = t('Accessibility check: {0} thing(s) to fix', [problems.length]);
                report.appendChild(head);
                report.appendChild(list);
            })
        ];
        // AI: simplify, summarise, translate or add questions, for the chosen text or all of it. The old text can be put back.
        function antiforgery() {
            var token = (form && form.querySelector('input[name="__RequestVerificationToken"]')) || document.querySelector('input[name="__RequestVerificationToken"]');
            return token ? token.value : '';
        }
        function aiPanel() {
            keepPlace();
            var selected = saved && !saved.collapsed ? saved.cloneRange() : null;
            panel.innerHTML = '';
            var id = 'rt-ai-' + Math.random().toString(36).slice(2);
            var label = document.createElement('label');
            label.className = 'form-label small mb-1';
            label.htmlFor = id;
            label.textContent = selected ? t('What should the AI do with the chosen text?') : t('What should the AI do with all of the text?');
            var row = document.createElement('div');
            row.className = 'd-flex flex-wrap gap-2';
            var choice = document.createElement('select');
            choice.className = 'form-select form-select-sm';
            choice.id = id;
            choice.style.maxWidth = '20rem';
            [['simplify', t('Make it simpler')], ['summarise', t('Summarise it')], ['questions', t('Add questions that check understanding')],
             ['translate-en', t('Translate into English')], ['translate-ur', t('Translate into Urdu')], ['translate-ar', t('Translate into Arabic')]].forEach(function (o) {
                var opt = document.createElement('option');
                opt.value = o[0];
                opt.textContent = o[1];
                choice.appendChild(opt);
            });
            var ok = document.createElement('button');
            ok.type = 'button';
            ok.className = 'btn btn-sm btn-primary';
            ok.textContent = t('Go');
            var cancel = document.createElement('button');
            cancel.type = 'button';
            cancel.className = 'btn btn-sm btn-outline-secondary';
            cancel.textContent = t('Cancel');
            row.appendChild(choice);
            row.appendChild(ok);
            row.appendChild(cancel);
            panel.appendChild(label);
            panel.appendChild(row);
            var help = document.createElement('div');
            help.className = 'form-text';
            help.textContent = t('The AI can make mistakes: read the result before you save.');
            panel.appendChild(help);
            function close() { panel.hidden = true; panel.innerHTML = ''; }
            cancel.addEventListener('click', function () { close(); backToPlace(); });
            choice.addEventListener('keydown', function (e) { if (e.key === 'Escape') { e.preventDefault(); close(); backToPlace(); } });
            ok.addEventListener('click', function () { var action = choice.value; close(); rewrite(action, selected); });
            panel.hidden = false;
            choice.focus();
        }
        function rewrite(action, selected) {
            var before = area.innerHTML;
            var html = before;
            if (selected) { var holder = document.createElement('div'); holder.appendChild(selected.cloneContents()); html = holder.innerHTML; }
            if (!html.replace(/<[^>]*>/g, '').trim()) { report.textContent = t('Write or choose some text first.'); return; }
            var data = new FormData();
            data.append('html', html);
            data.append('action', action);
            data.append('__RequestVerificationToken', antiforgery());
            report.textContent = t('The AI is working on it…');
            area.setAttribute('aria-busy', 'true');
            fetch('/Portal/AiRewrite', { method: 'POST', body: data, credentials: 'same-origin' })
                .then(function (r) { return r.json().catch(function () { return {}; }).then(function (j) { return { ok: r.ok, j: j }; }); })
                .then(function (res) {
                    area.removeAttribute('aria-busy');
                    if (!res.ok || !res.j.html) { report.textContent = (res.j && res.j.message) ? t(res.j.message) : t('The AI could not do that just now. Try again.'); return; }
                    if (selected && area.innerHTML === before) {
                        var tpl = document.createElement('template');
                        tpl.innerHTML = res.j.html;
                        selected.deleteContents();
                        selected.insertNode(tpl.content);
                    } else area.innerHTML = res.j.html;
                    save();
                    report.innerHTML = '';
                    var note = document.createElement('span');
                    note.textContent = t('Changed by the AI. Read it before you save.') + ' ';
                    var back = document.createElement('button');
                    back.type = 'button';
                    back.className = 'btn btn-link btn-sm p-0 align-baseline';
                    back.textContent = t('Put the old text back');
                    back.addEventListener('click', function () { area.innerHTML = before; save(); report.textContent = t('The old text is back.'); });
                    report.appendChild(note);
                    report.appendChild(back);
                })
                .catch(function () { area.removeAttribute('aria-busy'); report.textContent = t('The AI could not do that just now. Try again.'); });
        }
        if (textarea.hasAttribute('data-rich-ai')) {
            var aiButton = button(t('AI help'), '✨AI', aiPanel);
            aiButton.hidden = true;
            var aiSep = document.createElement('span');
            aiSep.className = 'rt-sep';
            aiSep.setAttribute('aria-hidden', 'true');
            aiSep.hidden = true;
            tools.push(aiSep, aiButton);
            aiAvailable().then(function (yes) { aiButton.hidden = !yes; aiSep.hidden = !yes; });
        }
        toolbar.appendChild(style);
        tools.forEach(function (b) {
            if (b === 'sep') { var s = document.createElement('span'); s.className = 'rt-sep'; s.setAttribute('aria-hidden', 'true'); toolbar.appendChild(s); }
            else toolbar.appendChild(b);
        });
        fileInput.addEventListener('change', function () { upload(fileInput.files[0]); fileInput.value = ''; });

        area.addEventListener('input', save);
        area.addEventListener('blur', save);
        area.addEventListener('paste', function (e) {
            var cd = e.clipboardData;
            if (!cd) return;
            var file = Array.prototype.slice.call(cd.files || []).filter(function (f) { return /^image\//.test(f.type); })[0];
            if (file) { e.preventDefault(); upload(file); return; }
            var html = cd.getData('text/html');
            e.preventDefault();
            if (html) insert(cleanPaste(html));
            else insert(textToHtml(cd.getData('text/plain') || ''));
        });
        area.addEventListener('drop', function (e) {
            var file = e.dataTransfer && Array.prototype.slice.call(e.dataTransfer.files || []).filter(function (f) { return /^image\//.test(f.type); })[0];
            if (file) { e.preventDefault(); upload(file); }
        });
        area.addEventListener('keydown', function (e) {
            if (e.key === 'Tab' && e.target === area && !e.shiftKey && block() && block().tagName === 'LI') { e.preventDefault(); exec('indent'); }
        });
        if (form) form.addEventListener('submit', function (e) {
            save();
            if (required && !textarea.value) {
                e.preventDefault();
                report.textContent = t('Write something first.');
                area.focus();
            }
        });
        // Values set by a script (for example an edit dialog) are loaded again.
        textarea.addEventListener('rich-editor:refresh', load);

        textarea.hidden = true;
        textarea.parentNode.insertBefore(wrap, textarea);
        wrap.appendChild(toolbar);
        wrap.appendChild(panel);
        wrap.appendChild(area);
        wrap.appendChild(report);
        wrap.appendChild(fileInput);
        wrap.appendChild(textarea);
        load();
    }

    // New lines are paragraphs (<p>), not <div>s.
    try { document.execCommand('defaultParagraphSeparator', false, 'p'); } catch (e) { /* older browsers */ }

    function enhanceAll(root) { (root || document).querySelectorAll('textarea[data-rich-editor]').forEach(enhance); }
    window.enhanceRichEditors = enhanceAll;
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', function () { enhanceAll(); });
    else enhanceAll();
})();
