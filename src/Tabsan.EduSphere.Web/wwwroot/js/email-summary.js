// Plan M19.6 — the email summary card: sends the browser's time zone with the form and greys out the day unless "Weekly".
(function () {
    var form = document.querySelector('[data-digest-form]');
    if (!form) return;
    var zone = '';
    try { zone = Intl.DateTimeFormat().resolvedOptions().timeZone || ''; } catch (e) { zone = ''; }
    var field = form.querySelector('[data-digest-zone]');
    if (zone && field) field.value = zone;
    var shown = document.querySelector('[data-digest-zone-name]');
    if (zone && shown) shown.textContent = zone;
    var day = form.querySelector('#digest-day');
    var hour = form.querySelector('#digest-hour');
    function sync() {
        var checked = form.querySelector('input[name="frequency"]:checked');
        var value = checked ? checked.value : 'Off';
        if (day) day.disabled = value !== 'Weekly';
        if (hour) hour.disabled = value === 'Off';
    }
    form.addEventListener('change', sync);
    // Disabled fields are not sent: switch them back on so the saved day and hour are kept.
    form.addEventListener('submit', function () { if (day) day.disabled = false; if (hour) hour.disabled = false; });
    sync();
})();
