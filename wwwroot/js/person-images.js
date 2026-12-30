(() => {
    'use strict';
    const fallback = '/images/avatar-default.svg';
    const safe = value => typeof value === 'string' && value.startsWith('/') && !value.startsWith('//') && !/[\\\x00-\x1f\x7f]/.test(value) ? value : fallback;
    const viewer = document.getElementById('person-image-viewer');
    const image = document.getElementById('person-image-full');
    const title = document.getElementById('person-image-title');
    // Keep Bootstrap's underlying biography modal from stealing focus from the top-layer dialog.
    document.addEventListener('focusin', event => {
        if (viewer?.open && viewer.contains(event.target)) event.stopImmediatePropagation();
    }, true);
    document.addEventListener('error', event => {
        const target = event.target;
        if (target instanceof HTMLImageElement && target.hasAttribute('data-person-avatar') && !target.src.endsWith(fallback)) target.src = fallback;
    }, true);
    document.addEventListener('click', event => {
        const button = event.target.closest('.person-photo');
        if (!button || !viewer) return;
        event.preventDefault();
        title.textContent = 'Ảnh đại diện — ' + (button.dataset.imageName || 'Thành viên');
        image.alt = title.textContent;
        image.src = safe(button.dataset.imageSrc);
        if (!viewer.open) viewer.showModal();
    });
    viewer?.querySelector('.person-image-close').addEventListener('click', () => viewer.close());
    viewer?.addEventListener('click', event => { if (event.target === viewer) { const r = viewer.getBoundingClientRect(); if (event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom) viewer.close(); } });
})();
