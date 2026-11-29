(function () {
    'use strict';

    var container = document.getElementById('toast-container');

    function showToast(type, text) {
        if (!container || !text) return;
        var isError = type === 'error';

        var toast = document.createElement('div');
        toast.className = 'toast align-items-center border-0 ' + (isError ? 'text-bg-danger' : 'text-bg-success');
        toast.setAttribute('role', isError ? 'alert' : 'status');
        toast.setAttribute('aria-live', isError ? 'assertive' : 'polite');
        toast.setAttribute('aria-atomic', 'true');

        var wrap = document.createElement('div');
        wrap.className = 'd-flex';

        var body = document.createElement('div');
        body.className = 'toast-body';
        body.textContent = text;                      

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close btn-close-white me-2 m-auto';
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Закрыть');

        wrap.appendChild(body);
        wrap.appendChild(close);
        toast.appendChild(wrap);
        container.appendChild(toast);

        toast.addEventListener('hidden.bs.toast', function () { toast.remove(); });
        new bootstrap.Toast(toast, { delay: isError ? 8000 : 4500 }).show();
    }

    window.showToast = showToast;

    document.addEventListener('DOMContentLoaded', function () {
        var data = document.getElementById('toast-data');
        if (data) {
            showToast('success', data.dataset.message);
            showToast('error', data.dataset.error);
        }

        document.querySelectorAll('.validation-summary-errors li').forEach(function (li) {
            showToast('error', li.textContent.trim());
        });
    });
})();