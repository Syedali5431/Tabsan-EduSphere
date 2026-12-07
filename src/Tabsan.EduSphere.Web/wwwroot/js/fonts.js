// The web fonts (Inter, and Noto for Urdu and Arabic) come from the internet. A stylesheet in the page would hold everything up until
// it arrives: on a school network without internet, or with a slow one, every page stayed blank. Added by a script they never do;
// until they are there, or without them, the computer's own fonts are used.
(function () {
    'use strict';
    var here = document.currentScript;
    (here.getAttribute('data-fonts') || '').split(' ').filter(Boolean).forEach(function (url) {
        var link = document.createElement('link');
        link.rel = 'stylesheet';
        link.href = url;
        document.head.appendChild(link);
    });
})();
