// Report builder: each filter row offers only the conditions that fit its column's type, and hides the value box when
// the condition needs none (such as "is empty" or "is yes").
(function () {
    'use strict';

    function sync(row, keepChoice) {
        var column = row.querySelector('[data-filter-column]');
        var op = row.querySelector('[data-filter-op]');
        var value = row.querySelector('[data-filter-value]');
        if (!column || !op || !value) return;
        var chosen = column.options[column.selectedIndex];
        var type = chosen ? chosen.getAttribute('data-type') : null;
        var firstVisible = null;
        var selectedVisible = false;
        Array.prototype.forEach.call(op.options, function (o) {
            var fits = !!type && o.getAttribute('data-type') === type;
            o.hidden = !fits;
            o.disabled = !fits;
            if (fits && !firstVisible) firstVisible = o;
            if (fits && o.selected) selectedVisible = true;
        });
        if (!type) {
            op.disabled = true;
            value.disabled = true;
            return;
        }
        op.disabled = false;
        if (!(keepChoice && selectedVisible) && firstVisible) firstVisible.selected = true;
        var current = op.options[op.selectedIndex];
        var needsValue = !current || current.getAttribute('data-needs-value') !== 'false';
        value.disabled = !needsValue;
        value.closest('div').hidden = !needsValue;
        value.type = type === 'Date' && current && current.value !== 'lastdays' ? 'date' : type === 'Number' || (current && current.value === 'lastdays') ? 'number' : 'text';
        if (value.type === 'number') value.step = 'any';
    }

    document.querySelectorAll('[data-report-builder] [data-filter-row]').forEach(function (row) {
        sync(row, true);
        row.querySelector('[data-filter-column]').addEventListener('change', function () { sync(row, false); });
        row.querySelector('[data-filter-op]').addEventListener('change', function () { sync(row, true); });
    });

    var preview = document.getElementById('report-preview');
    if (preview && preview.scrollIntoView) preview.scrollIntoView({ block: 'start' });
})();
