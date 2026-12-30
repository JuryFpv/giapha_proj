(function () {
    'use strict';

    // ------------------------------------------------------------
    // 1. Xem trước ảnh / video trong modal
    // ------------------------------------------------------------
    var previewModal = document.getElementById('mediaPreviewModal');
    if (previewModal) {
        var previewBody = document.getElementById('mediaPreviewBody');
        var previewTitle = document.getElementById('mediaPreviewTitle');

        previewModal.addEventListener('show.bs.modal', function (event) {
            var trigger = event.relatedTarget;
            if (!trigger || !previewBody) return;

            var type = trigger.getAttribute('data-preview-type') || '';
            var url = trigger.getAttribute('data-preview-url') || '';
            var title = trigger.getAttribute('data-preview-title') || '';

            // Chỉ cho phép tệp nằm trong thư mục uploads của ứng dụng
            if (url.indexOf('/uploads/') !== 0) {
                previewBody.textContent = '';
                return;
            }

            if (previewTitle) previewTitle.textContent = title;
            previewBody.textContent = '';

            var media = null;
            if (type === 'image') {
                media = document.createElement('img');
                media.className = 'ml-modal-media';
                media.alt = title;
                media.decoding = 'async';
                media.src = url;
            } else if (type === 'video') {
                media = document.createElement('video');
                media.className = 'ml-modal-media';
                media.controls = true;
                media.autoplay = true;
                media.playsInline = true;
                media.preload = 'metadata';
                media.src = url;
            }

            if (media) {
                previewBody.appendChild(media);
            }
        });

        previewModal.addEventListener('hidden.bs.modal', function () {
            if (!previewBody) return;
            var video = previewBody.querySelector('video');
            if (video) {
                try { video.pause(); } catch (e) { /* bỏ qua */ }
                video.removeAttribute('src');
                try { video.load(); } catch (e) { /* bỏ qua */ }
            }
            previewBody.textContent = '';
            if (previewTitle) previewTitle.textContent = '';
        });
    }

    // ------------------------------------------------------------
    // 2. Form tải tư liệu lên kho
    // ------------------------------------------------------------
    var form = document.getElementById('uploadForm');
    if (!form) return;

    var fileInput = document.getElementById('uploadFile');
    var hint = document.getElementById('fileHint');
    var submitBtn = document.getElementById('uploadSubmit');
    var titleInput = form.querySelector('[name="Upload.Title"]');

    var typeMeta = {
        '.jpg': { key: 'image', label: 'Hình ảnh' },
        '.jpeg': { key: 'image', label: 'Hình ảnh' },
        '.png': { key: 'image', label: 'Hình ảnh' },
        '.webp': { key: 'image', label: 'Hình ảnh' },
        '.mp3': { key: 'audio', label: 'Ghi âm' },
        '.wav': { key: 'audio', label: 'Ghi âm' },
        '.mp4': { key: 'video', label: 'Video' },
        '.pdf': { key: 'document', label: 'Tài liệu PDF' }
    };

    function getLimitMb(key) {
        if (!fileInput) return 0;
        var value = parseFloat(fileInput.getAttribute('data-max-' + key));
        return isNaN(value) || value <= 0 ? 0 : value;
    }

    function formatSize(bytes) {
        var mb = bytes / (1024 * 1024);
        if (mb >= 1) {
            return mb.toFixed(2).replace(/\.?0+$/, '') + ' MB';
        }
        return Math.max(1, Math.round(bytes / 1024)) + ' KB';
    }

    function setHint(kind, message) {
        if (!hint) return;
        hint.className = 'ml-file-hint' + (kind ? ' is-' + kind : '');
        hint.textContent = message || '';
    }

    function clearHint() {
        if (!hint) return;
        hint.className = 'ml-file-hint';
        hint.textContent = '';
    }

    function validateSelectedFile() {
        if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
            clearHint();
            return true;
        }

        var file = fileInput.files[0];
        var name = (file.name || '').toLowerCase();
        var dot = name.lastIndexOf('.');
        var ext = dot >= 0 ? name.slice(dot) : '';
        var meta = typeMeta[ext];

        if (!meta) {
            setHint('error', 'Định dạng tệp không được hỗ trợ. Chỉ nhận ảnh (JPG, PNG, WebP), ghi âm (MP3, WAV), video (MP4) hoặc tài liệu PDF.');
            return false;
        }

        var maxMb = getLimitMb(meta.key);
        if (maxMb > 0 && file.size > maxMb * 1024 * 1024) {
            setHint('error', 'Tệp ' + file.name + ' (' + formatSize(file.size) + ') vượt quá giới hạn ' + maxMb + ' MB cho ' + meta.label.toLowerCase() + '. Vui lòng chọn tệp nhỏ hơn.');
            return false;
        }

        setHint('ok', 'Đã chọn: ' + file.name + ' (' + formatSize(file.size) + ') · ' + meta.label + '.');
        return true;
    }

    function suggestTitle(fileName) {
        if (!titleInput) return;

        // Chỉ tự điền khi tiêu đề đang trống hoặc đang là gợi ý tự động trước đó
        var autoFilled = titleInput.getAttribute('data-autofill') === '1';
        if (!autoFilled && titleInput.value.trim() !== '') return;

        var base = String(fileName || '').replace(/\.[^.]+$/, '');
        var title = base.replace(/[_-]+/g, ' ').replace(/\s+/g, ' ').trim();
        if (title.length > 200) title = title.slice(0, 200);

        titleInput.value = title;
        titleInput.setAttribute('data-autofill', title ? '1' : '');
    }

    if (titleInput) {
        // Người dùng tự sửa tiêu đề thì không tự động ghi đè nữa
        titleInput.addEventListener('input', function () {
            titleInput.setAttribute('data-autofill', '');
        });
    }

    if (fileInput) {
        fileInput.addEventListener('change', function () {
            if (!validateSelectedFile()) {
                // Tệp không hợp lệ: bỏ chọn để tránh vô tình tải lên (giữ nguyên thông báo lỗi)
                var hasError = hint && hint.classList.contains('is-error') ? hint.textContent : '';
                fileInput.value = '';
                if (hasError) setHint('error', hasError);
                return;
            }

            if (fileInput.files && fileInput.files.length > 0) {
                suggestTitle(fileInput.files[0].name || '');
            }
        });
    }

    form.addEventListener('submit', function (event) {
        if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
            event.preventDefault();
            setHint('error', 'Vui lòng chọn tệp tư liệu cần tải lên (ảnh, ghi âm, video hoặc PDF).');
            if (fileInput) fileInput.focus();
            return;
        }

        if (!validateSelectedFile()) {
            event.preventDefault();
            var message = hint ? hint.textContent : '';
            fileInput.value = '';
            if (message) setHint('error', message);
            fileInput.focus();
            return;
        }

        if (submitBtn) {
            // Đổi trạng thái sau khi form đã bắt đầu gửi để tránh bấm gửi 2 lần
            window.setTimeout(function () {
                submitBtn.disabled = true;
                submitBtn.textContent = 'Đang tải lên...';
            }, 0);
        }
    });
})();
