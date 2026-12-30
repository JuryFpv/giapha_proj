(function () {
    'use strict';

    // Trình soạn thảo văn bản giàu định dạng tự viết (contenteditable + execCommand),
    // không phụ thuộc CDN. Nội dung được đồng bộ về <textarea hidden> để gửi lên server,
    // và luôn được HtmlSanitizer làm sạch lại ở phía server trước khi lưu/hiển thị.

    var editors = Array.prototype.slice.call(document.querySelectorAll('[data-rte]'));
    if (editors.length === 0) return;

    function isSafeUrl(url) {
        return /^(https?:\/\/|mailto:|tel:|#|\/(?!\/))/i.test(url);
    }

    function normalizeUrl(raw) {
        var url = String(raw || '').trim();
        if (!url) return '';
        // Người dùng gõ "example.com" → tự thêm https://
        if (!/^[a-z][a-z0-9+.-]*:/i.test(url) && url.indexOf('/') !== 0 && url.indexOf('#') !== 0) {
            url = 'https://' + url;
        }
        return isSafeUrl(url) ? url : '';
    }

    function isBlank(surface) {
        return surface.textContent.replace(/\u00a0/g, ' ').trim() === '' &&
            !surface.querySelector('img,hr');
    }

    // Khi nội dung rỗng, trình duyệt thường để lại <br> hoặc <p><br></p>.
    // Xóa sạch để placeholder (:empty::before) hiển thị lại và không lưu thẻ rác.
    function cleanEmpty(surface, source) {
        if (!isBlank(surface)) return;
        if (surface.innerHTML !== '') {
            surface.innerHTML = '';
        }
        if (source) {
            source.value = '';
        }
    }

    function sync(surface, source) {
        if (!source) return;
        source.value = isBlank(surface) ? '' : surface.innerHTML;
    }

    function commandState(cmd) {
        try {
            return document.queryCommandState(cmd);
        } catch (e) {
            return false;
        }
    }

    function escapeText(value) {
        return String(value == null ? '' : value);
    }

    editors.forEach(function (root) {
        var surface = root.querySelector('[data-editor-surface]');
        if (!surface) return;

        var sourceId = surface.getAttribute('data-source-id');
        var source = sourceId ? document.getElementById(sourceId) : null;
        var toolbar = root.querySelector('.ch-toolbar');
        var tools = Array.prototype.slice.call(root.querySelectorAll('.ch-tool'));
        var form = root.closest ? root.closest('form') : null;

        // Mặc định xuống dòng tạo thẻ <p> thay vì <div>
        try { document.execCommand('defaultParagraphSeparator', false, 'p'); } catch (e) { /* bỏ qua */ }
        cleanEmpty(surface, source);

        function focusSurface() {
            if (document.activeElement !== surface) {
                surface.focus();
            }
        }

        function setPressed(cmd, state) {
            tools.forEach(function (tool) {
                if (tool.getAttribute('data-command') !== cmd) return;
                tool.classList.toggle('is-active', !!state);
                tool.setAttribute('aria-pressed', state ? 'true' : 'false');
            });
        }

        function updateToolbarState() {
            var sel = window.getSelection();
            if (!sel || sel.rangeCount === 0) return;
            if (!surface.contains(sel.getRangeAt(0).commonAncestorContainer)) return;

            setPressed('bold', commandState('bold'));
            setPressed('italic', commandState('italic'));
            setPressed('underline', commandState('underline'));
            setPressed('strikeThrough', commandState('strikeThrough'));
            setPressed('insertUnorderedList', commandState('insertUnorderedList'));
            setPressed('insertOrderedList', commandState('insertOrderedList'));
        }

        function insertLink(url) {
            var sel = window.getSelection();
            var hasSelection = sel && sel.rangeCount > 0 && !sel.isCollapsed &&
                surface.contains(sel.getRangeAt(0).commonAncestorContainer);

            if (hasSelection) {
                try {
                    document.execCommand('createLink', false, url);

                    var node = sel.anchorNode;
                    var link = node && (node.nodeType === 1 ? node : node.parentNode);
                    if (link && link.closest) {
                        link = link.closest('a');
                        if (link && surface.contains(link)) {
                            link.setAttribute('href', url);
                            link.setAttribute('target', '_blank');
                            link.setAttribute('rel', 'noopener noreferrer');
                        }
                    }
                } catch (e) { /* bỏ qua */ }
                return;
            }

            // Không có vùng chọn: chèn liên kết với chữ hiển thị là địa chỉ
            focusSurface();
            var a = document.createElement('a');
            a.setAttribute('href', url);
            a.setAttribute('target', '_blank');
            a.setAttribute('rel', 'noopener noreferrer');
            a.textContent = url.replace(/^mailto:/i, '').replace(/^tel:/i, '');

            sel = window.getSelection();
            if (sel && sel.rangeCount > 0) {
                var range = sel.getRangeAt(0);
                if (surface.contains(range.commonAncestorContainer)) {
                    range.deleteContents();
                    range.insertNode(a);
                    range.setStartAfter(a);
                    range.collapse(true);
                    sel.removeAllRanges();
                    sel.addRange(range);
                    return;
                }
            }
            surface.appendChild(a);
        }

        function handleCommand(tool) {
            var cmd = tool.getAttribute('data-command');
            if (!cmd) return;

            var value = tool.getAttribute('data-value');
            focusSurface();

            if (cmd === 'createLink') {
                var input = window.prompt(
                    'Nhập địa chỉ liên kết (https://..., mailto:..., tel:... hoặc đường dẫn trong website):',
                    'https://');
                if (input === null) return;

                var url = normalizeUrl(input);
                if (!url) {
                    window.alert('Địa chỉ liên kết không hợp lệ. Chỉ chấp nhận https://, http://, mailto:, tel: hoặc đường dẫn bắt đầu bằng /.');
                    return;
                }

                insertLink(url);
                sync(surface, source);
                updateToolbarState();
                return;
            }

            if (cmd === 'formatBlock') {
                if (!value) return;
                try {
                    document.execCommand('formatBlock', false, '<' + value + '>');
                } catch (e) { /* bỏ qua */ }
                sync(surface, source);
                updateToolbarState();
                return;
            }

            try {
                document.execCommand(cmd, false, value || null);
            } catch (e) { /* bỏ qua */ }

            sync(surface, source);
            updateToolbarState();
        }

        // Giữ vùng chọn trong vùng soạn thảo khi bấm nút công cụ (không để nút cướp focus)
        if (toolbar) {
            toolbar.addEventListener('mousedown', function (event) {
                var target = event.target;
                if (target && target.closest && target.closest('.ch-tool')) {
                    event.preventDefault();
                }
            });
        }

        tools.forEach(function (tool) {
            tool.addEventListener('click', function (event) {
                event.preventDefault();
                handleCommand(tool);
            });
        });

        // Đồng bộ về textarea + dọn nội dung rỗng
        surface.addEventListener('input', function () {
            cleanEmpty(surface, source);
            updateToolbarState();
        });

        surface.addEventListener('blur', function () {
            sync(surface, source);
        });

        // Chỉ dán văn bản thường, tránh mang định dạng rác từ Word/website vào
        surface.addEventListener('paste', function (event) {
            if (!event.clipboardData) return;
            var text = event.clipboardData.getData('text/plain');
            event.preventDefault();
            if (!text) return;

            var inserted = false;
            try {
                inserted = document.execCommand('insertText', false, text);
            } catch (e) {
                inserted = false;
            }

            if (!inserted) {
                var sel = window.getSelection();
                if (sel && sel.rangeCount > 0) {
                    var range = sel.getRangeAt(0);
                    if (surface.contains(range.commonAncestorContainer)) {
                        range.deleteContents();
                        range.insertNode(document.createTextNode(text));
                        range.collapse(false);
                        sel.removeAllRanges();
                        sel.addRange(range);
                    }
                }
            }

            sync(surface, source);
            updateToolbarState();
        });

        // Không cho kéo thả ảnh/HTML từ bên ngoài vào vùng soạn thảo
        surface.addEventListener('drop', function (event) {
            event.preventDefault();
        });

        document.addEventListener('selectionchange', function () {
            if (document.activeElement === surface) {
                updateToolbarState();
            }
        });

        if (form) {
            form.addEventListener('submit', function () {
                sync(surface, source);
            });
        }

        // Khởi tạo trạng thái nút bật/tắt
        ['bold', 'italic', 'underline', 'strikeThrough', 'insertUnorderedList', 'insertOrderedList'].forEach(function (cmd) {
            setPressed(cmd, false);
        });
    });

    // Tránh bấm "Lưu nội dung" 2 lần
    var editForm = document.getElementById('clanEditForm');
    if (editForm) {
        editForm.addEventListener('submit', function () {
            var saveBtn = document.getElementById('clanSaveBtn');
            if (!saveBtn) return;
            window.setTimeout(function () {
                saveBtn.disabled = true;
                saveBtn.textContent = 'Đang lưu...';
            }, 0);
        });
    }
})();
