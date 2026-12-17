/*
 * P9 Issue 33 (steps 4-5) - Allowances on a roster shift.
 *
 * Shared by the Booking "Add/Edit Shift" popup (Pages/roster/Booking.cshtml) and the Guard Roster
 * popup's copy of it (Pages/Guard/_GuardRosterModal.cshtml).
 *
 *  - "Allowances" in the popup footer opens a panel under it: pick allowances from the list
 *    (Admin > Settings > HR Settings > Allowances). Any number can be added, but each one only once.
 *  - The panel shows Value / Release / Total per allowance. Per hr = rate x shift hours, anything
 *    else = rate once. A "Per week" allowance is paid once for the week even though it is shown on
 *    each Mon-Fri shift of the guard (the server tags those shifts and pays only one).
 *  - Allowances are an ADDITION: the shift's pay rate is never changed.
 *  - Saved with the shift: postData() adds allowanceIds + allowancesSubmitted to the AddShift post.
 *
 * Cards: ShiftAllowances.cardHtml(shift.allowances, rateType) - "Allowance: $22" under the shift pay.
 * Callers only show it while the $ (financial) toggle is on.
 */
var ShiftAllowances = (function ($) {
    'use strict';

    var catalogue = null;
    var catalogueRequest = null;

    function loadCatalogue() {
        if (catalogue) return $.Deferred().resolve(catalogue).promise();
        if (!catalogueRequest) {
            catalogueRequest = $.ajax({ url: '/roster/Booking?handler=SearchAllowances', type: 'GET', dataType: 'json' })
                .then(function (res) {
                    catalogue = (res && res.results) || [];
                    return catalogue;
                }, function () {
                    catalogueRequest = null; // try again next time
                    return [];
                });
        }
        return catalogueRequest;
    }

    function esc(text) {
        return $('<div>').text(text == null ? '' : String(text)).html();
    }

    function money(v) {
        var n = parseFloat(v) || 0;
        return '$' + n.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function normFq(fq) { return (fq || '').trim().toLowerCase(); }
    function isPerHour(fq) { return normFq(fq) === 'per hr'; }
    function isWeekly(fq) { return normFq(fq) === 'per week'; }

    // Shift hours from two "HH:mm" values, rounded UP to the quarter hour like the roster cards
    // (DateTimeHelper.CalculateDisplayDuration). End before start = runs past midnight.
    function shiftHours(start, end) {
        if (!start || !end) return 0;
        var s = start.split(':'), e = end.split(':');
        var startMin = parseInt(s[0], 10) * 60 + parseInt(s[1], 10);
        var endMin = parseInt(e[0], 10) * 60 + parseInt(e[1], 10);
        if (isNaN(startMin) || isNaN(endMin)) return 0;
        if (endMin <= startMin) endMin += 24 * 60;
        return Math.ceil(((endMin - startMin) / 60) * 4) / 4;
    }

    function lineTotal(item, hours) {
        var rate = parseFloat(item.rate) || 0;
        return isPerHour(item.fq) ? rate * hours : rate;
    }

    /**
     * Wires the picker into one Add/Edit Shift popup.
     * opts.button      - the footer "Allowances" button (jQuery or selector)
     * opts.panel       - empty container the picker is drawn in
     * opts.startInput  - shift start <input type="time">
     * opts.endInput    - shift end <input type="time">
     * opts.showValues  - function () => bool; false hides every $ figure (e.g. Base role)
     */
    function create(opts) {
        var $btn = $(opts.button);
        var $panel = $(opts.panel);
        var $start = $(opts.startInput);
        var $end = $(opts.endInput);
        var showValues = opts.showValues || function () { return true; };
        var selected = [];   // [{ id, description, fq, rate, sellRate }]
        var loadToken = 0;   // ignores a late answer for a shift that is no longer open

        function setOpen(open) {
            $panel.toggle(open);
            $btn.find('i').toggleClass('fa-plus-circle', !open).toggleClass('fa-minus-circle', open);
        }

        function render() {
            var values = showValues();
            var hours = shiftHours($start.val(), $end.val());
            var chosenIds = selected.map(function (a) { return a.id; });

            var html = '<div class="d-flex align-items-center mb-2">' +
                '<span class="font-weight-bold mr-2" style="font-size: 0.85rem;">Allowances</span>' +
                '<select class="form-control form-control-sm shift-allowance-add" style="max-width: 260px;">' +
                '<option value="">+ Add allowance...</option>';
            (catalogue || []).forEach(function (a) {
                if (chosenIds.indexOf(a.id) !== -1) return; // each allowance only once
                html += '<option value="' + a.id + '">' + esc(a.description) + (a.fq ? ' (' + esc(a.fq) + ')' : '') + '</option>';
            });
            html += '</select>' +
                (catalogue === null ? '<i class="fa fa-spinner fa-spin text-muted ml-2"></i>' : '') +
                '</div>';

            if (selected.length === 0) {
                html += '<div class="text-muted small font-italic">No allowances on this shift.</div>';
            } else {
                html += '<table class="table table-sm table-bordered mb-0 shift-allowance-table" style="font-size: 0.8rem;">' +
                    '<thead class="thead-light"><tr>' +
                    '<th>Allowance</th>' +
                    (values ? '<th class="text-right">Value</th>' : '') +
                    '<th>Release</th>' +
                    (values ? '<th class="text-right">Total</th>' : '') +
                    '<th style="width: 80px;"></th>' +
                    '</tr></thead><tbody>';
                var grand = 0;
                selected.forEach(function (a) {
                    var total = lineTotal(a, hours);
                    grand += total;
                    html += '<tr>' +
                        '<td class="font-weight-bold">' + esc(a.description) + '</td>' +
                        (values ? '<td class="text-right">' + money(a.rate) + '</td>' : '') +
                        '<td>' + esc(a.fq || '-') +
                            (isPerHour(a.fq) ? ' <span class="text-muted">(' + hours + 'h)</span>' : '') +
                            (isWeekly(a.fq) ? ' <span class="text-muted" title="Shown on each Mon-Fri shift of the guard this week, paid once.">(paid once a week)</span>' : '') +
                        '</td>' +
                        (values ? '<td class="text-right font-weight-bold" style="color: #ff3d00;">' + money(total) + '</td>' : '') +
                        '<td class="text-center"><button type="button" class="btn btn-outline-danger btn-sm py-0 px-2 shift-allowance-remove" data-id="' + a.id + '" ' +
                            'title="Delete this allowance from the shift (saved when you click Save Shift)' + (isWeekly(a.fq) ? ' - also takes it off the guard\'s other shifts this week' : '') + '">' +
                            '<i class="fa fa-trash mr-1"></i>Delete</button></td>' +
                        '</tr>';
                });
                html += '</tbody>';
                if (values && selected.length > 1) {
                    html += '<tfoot><tr class="font-weight-bold"><td colspan="3" class="text-right">Allowances total</td>' +
                        '<td class="text-right" style="color: #ff3d00;">' + money(grand) + '</td><td></td></tr></tfoot>';
                }
                html += '</table>';
            }
            html += '<div class="text-muted mt-1" style="font-size: 0.7rem;">Paid on top of the shift pay rate (the pay rate is not changed). ' +
                'Adding or deleting an allowance is saved when you click <b>Save Shift</b>.</div>';
            $panel.html(html);
        }

        // Opens the list and scrolls to it. It only closes again when nothing is picked, so a click
        // never hides allowances already on the shift.
        $btn.on('click', function () {
            if ($panel.is(':visible') && selected.length === 0) {
                setOpen(false);
                return;
            }
            setOpen(true);
            render();
            loadCatalogue().always(render);
            if ($panel[0] && $panel[0].scrollIntoView) $panel[0].scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        });

        $panel.on('change', '.shift-allowance-add', function () {
            var id = parseInt($(this).val(), 10);
            if (!id) return;
            var item = (catalogue || []).find(function (a) { return a.id === id; });
            if (item && !selected.some(function (a) { return a.id === id; })) {
                selected.push($.extend({}, item));
            }
            render();
        });

        $panel.on('click', '.shift-allowance-remove', function () {
            var id = parseInt($(this).data('id'), 10);
            selected = selected.filter(function (a) { return a.id !== id; });
            render();
        });

        $start.add($end).on('change input', function () {
            if ($panel.is(':visible')) render();
        });

        return {
            /** New shift: nothing picked, panel closed. */
            reset: function () {
                loadToken++;
                selected = [];
                setOpen(false);
                render();
            },
            /** Edit shift: load what is saved on it; opens the panel when it has any. */
            loadForShift: function (shiftId) {
                var token = ++loadToken;
                selected = [];
                setOpen(false);
                render();
                if (!shiftId) return;
                $.when(loadCatalogue(), $.ajax({ url: '/roster/Booking?handler=ShiftAllowances', type: 'GET', dataType: 'json', data: { shiftId: shiftId } }))
                    .done(function (cat, shiftRes) {
                        if (token !== loadToken) return;
                        var res = shiftRes && shiftRes[0];
                        selected = (res && res.results) || [];
                        if (selected.length > 0) setOpen(true);
                        render();
                    });
            },
            /** Redraw, e.g. after the $ visibility changed. */
            refresh: render,
            ids: function () { return selected.map(function (a) { return a.id; }); },
            /** Fields to add to the AddShift POST. */
            postData: function () {
                return { allowanceIds: selected.map(function (a) { return a.id; }).join(','), allowancesSubmitted: true };
            }
        };
    }

    /**
     * "Allowance: $22" line for a roster card. allowances = shift.allowances from the server
     * (RosterAllowanceHelper). rateType 'sell' shows the client sell amount, otherwise guard pay.
     * Empty string when the shift has no allowances.
     */
    function cardHtml(allowances, rateType) {
        if (!allowances || allowances.length === 0) return '';
        var useSell = rateType === 'sell';
        var total = 0;
        var anyRepeat = false;
        var tips = [];
        allowances.forEach(function (a) {
            var amount = useSell ? (a.sellAmount || 0) : (a.amount || 0);
            total += amount;
            var tip = a.description + ' (' + (a.fq || '-') + '): ' + money(amount);
            if (a.isRepeat) {
                anyRepeat = true;
                tip += ' - already paid on an earlier shift (' + (/week/i.test(a.fq || '') ? 'once a week' : 'once a day') + ')';
            }
            tips.push(tip);
        });
        // Nothing to pay here because it was paid on an earlier shift (e.g. weekly): say "incl." rather than "$0.00".
        // "$ 12.00" - space after $, same as the shift pay line ("$ 240.00").
        var label = (total === 0 && anyRepeat) ? 'incl.' : money(total).replace('$', '$ ');
        return '<div class="shift-allowance-line" title="' + esc(tips.join('\n')) + '" ' +
            'style="font-weight: 800; color: #ff3d00; font-size: 13px; margin-top: 2px; text-shadow: 0 0 1px rgba(0,0,0,0.1);">Allowance: ' + label + '</div>';
    }

    /** Sum of the allowance amounts of one shift (guard pay, or sell when rateType = 'sell'). */
    function total(allowances, rateType) {
        return (allowances || []).reduce(function (sum, a) {
            return sum + ((rateType === 'sell' ? a.sellAmount : a.amount) || 0);
        }, 0);
    }

    return {
        create: create,
        cardHtml: cardHtml,
        total: total,
        money: money,
        escape: esc
    };
})(jQuery);
