// Plan M19.14 — signing in with a card. The QR code opens /Login/Card#CODE; the code after # is never sent to a server by
// opening the address. It is filled in here and taken out of the address; the student taps Sign in. Where the browser can read
// QR codes, the card can also be scanned on this page.
(function () {
    'use strict';
    var form = document.querySelector('[data-card-form]');
    if (!form) return;
    var input = form.elements.code;

    function codeOf(text) {
        var s = String(text || ''), at = s.indexOf('#');
        s = (at >= 0 ? s.slice(at + 1) : s).toUpperCase().replace(/[^A-Z0-9]/g, '');
        return s.length === 12 ? s : '';
    }
    function scanned(code) {
        input.value = code.replace(/(.{4})(?=.)/g, '$1-');
        document.querySelector('[data-card-scanned]').hidden = false;
        document.querySelector('[data-card-typed]').hidden = true;
        var app = document.querySelector('[data-card-app]');
        // Phones and tablets: the app, when it is there.
        if (/Android|iPhone|iPad/i.test(navigator.userAgent)) { app.href = app.getAttribute('data-card-app') + '://card?code=' + encodeURIComponent(code); app.hidden = false; }
        form.querySelector('[data-card-submit]').focus();
    }

    var fromAddress = codeOf(location.hash);
    if (location.hash) history.replaceState(null, '', location.pathname);
    if (fromAddress) scanned(fromAddress); else input.focus();
    form.addEventListener('submit', function () { form.querySelector('[data-card-submit]').disabled = true; });

    var button = document.querySelector('[data-card-camera]'), video = document.querySelector('[data-card-video]');
    if (!('BarcodeDetector' in window) || !navigator.mediaDevices) return;
    window.BarcodeDetector.getSupportedFormats().then(function (formats) { button.hidden = fromAddress !== '' || formats.indexOf('qr_code') < 0; }).catch(function () { });
    button.addEventListener('click', function () {
        navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } }).then(function (stream) {
            var detector = new window.BarcodeDetector({ formats: ['qr_code'] });
            button.hidden = true; video.hidden = false; video.srcObject = stream;
            function stop() { stream.getTracks().forEach(function (t) { t.stop(); }); video.hidden = true; }
            function look() {
                detector.detect(video).then(function (found) {
                    var code = found.map(function (f) { return codeOf(f.rawValue); }).filter(Boolean)[0];
                    if (code) { stop(); scanned(code); } else window.setTimeout(look, 250);
                }).catch(function () { window.setTimeout(look, 500); });
            }
            video.play().then(look);
        }).catch(function () { button.hidden = true; input.focus(); });
    });
})();
