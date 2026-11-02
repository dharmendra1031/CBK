/* ===========================
   GLOBAL STATE
=========================== */

const Payment = {
    scale: 1000,
    sum: 0,
    change: 0,
    balance: 0,
    modalActive: false,
    fields: ['Cash', 'Knet', 'Visa', 'Master', 'Amex', 'Coupon']
};

/* ===========================
   HELPERS
=========================== */

const $f = name => $(`#txt${name}`);
const val = name => parseFloat($f(name).val() || 0);
const toInt = v => Math.round(v * Payment.scale);
const isValid = v => toInt(v) % 5 === 0;

function ensureZero() {
    Payment.fields.forEach(f => {
        if ($f(f).val() === '') $f(f).val(0);
    });
}

/* ===========================
   AMOUNT FORMATTER
=========================== */

function formatAmount(id) {
    let v = $('#' + id).val();
    if (!v) return;

    if (v.includes('.')) {
        v = Math.round(parseFloat(v) * Payment.scale);
    }

    v = v.toString().replace(/^0+/, '');
    if (!v) v = '0';

    $('#' + id).val((v / Payment.scale).toFixed(3));
}

/* ===========================
   CORE CALCULATION
=========================== */

function calculatePayment(scaleMode = false) {
    ensureZero();

    let subtotal = val('PayTotal');
    let sum = 0;

    Payment.fields.forEach(f => {
        let v = val(f);
        sum += scaleMode ? toInt(v) : v;
    });

    Payment.sum = sum;

    let base = scaleMode ? subtotal * Payment.scale : subtotal;
    Payment.change = ((sum - base) / (scaleMode ? Payment.scale : 1)).toFixed(3);
    Payment.balance = ((base - sum) / (scaleMode ? Payment.scale : 1)).toFixed(3);
}

/* ===========================
   UI UPDATE
=========================== */

function updateResult() {
    let subtotal = val('PayTotal');

    if (Payment.sum >= subtotal) {
        $('#lblPayChange').text('Change :');
        $('#txtPayChange').val(Payment.change);
    } else {
        $('#lblPayChange').text('Balance :');
        $('#txtPayChange').val(Payment.balance);
    }
}

/* ===========================
   RESET HELPERS
=========================== */

function resetFrom(field) {
    let index = Payment.fields.indexOf(field);
    for (let i = index; i < Payment.fields.length; i++) {
        $f(Payment.fields[i]).val(0);
    }
    $f(field).focus().select();
}

/* ===========================
   GENERIC FIELD HANDLER
=========================== */

function handleField(field, next) {
    formatAmount(`txt${field}`);
    let value = val(field);

    if (!isValid(value)) {
        $f(field).focus().select();
        return;
    }

    calculatePayment(true);
    updateResult();

    if (Payment.sum >= val('PayTotal') * Payment.scale) {
        $('#iconButtonPay').click();
    } else if (next) {
        resetFrom(next);
    }
}

/* ===========================
   KEYBOARD SHORTCUTS
=========================== */

document.addEventListener('keyup', e => {
    if (!Payment.modalActive) return;

    const map = {
        KeyK: ['Knet', 'Visa'],
        KeyG: ['Visa', 'Master'],
        KeyH: ['Master', 'Amex']
    };

    if (!map[e.code]) return;

    let [field, next] = map[e.code];
    handleField(field, next);
});

/* ===========================
   CASH EVENTS
=========================== */

$f('Cash')
    .on('blur', () => formatAmount('txtCash'))
    .on('keydown', e => {
        if (e.key === 'Enter') handleField('Cash', 'Knet');
        if (e.key === 'ArrowDown') handleField('Cash', 'Knet');
        if (e.key === 'ArrowUp') handleField('Cash');
    })
    .on('input', () => {
        calculatePayment();
        updateResult();
    });

/* ===========================
   GENERIC BIND FOR OTHERS
=========================== */

['Knet', 'Visa', 'Master', 'Amex', 'Coupon'].forEach((f, i) => {
    let next = Payment.fields[i + 1];

    $f(f)
        .on('blur', () => formatAmount(`txt${f}`))
        .on('keydown', e => {
            if (e.key === 'Enter') handleField(f, next);
            if (e.key === 'ArrowUp') handleField(Payment.fields[i - 1]);
            if (e.key === 'ArrowDown' && next) handleField(f, next);
        })
        .on('input', () => {
            calculatePayment();
            updateResult();
        });
});
