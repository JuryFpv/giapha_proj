/* ============================================================
   Cây Phả Hệ - D3.js tree với zoom/pan, thu gọn nhánh,
   tìm kiếm focus và modal tiểu sử.
   ============================================================ */
(function () {
    'use strict';

    var dataEl = document.getElementById('family-tree-data');
    var svgEl = document.getElementById('family-tree-svg');
    var boardEl = document.getElementById('family-tree-board');
    if (!dataEl || !svgEl || !boardEl) return;

    var statusEl = document.getElementById('ft-search-status');
    var zoomInfoEl = document.getElementById('ft-zoom-info');
    var emptyEl = document.getElementById('ft-empty');
    var searchForm = document.getElementById('ft-search-form');
    var searchInput = document.getElementById('ft-search-input');
    var datalistEl = document.getElementById('ft-person-list');
    var modalEl = document.getElementById('personDetailModal');
    var modalBody = document.getElementById('personDetailBody');

    var treeData = {};
    try {
        treeData = JSON.parse(dataEl.textContent || '{}');
    } catch (e) {
        console.error('Không đọc được dữ liệu cây phả hệ', e);
        return;
    }

    var roots = Array.isArray(treeData.roots) ? treeData.roots : [];
    if (roots.length === 0) {
        if (emptyEl) emptyEl.classList.remove('d-none');
        return;
    }

    if (typeof d3 === 'undefined') {
        if (emptyEl) {
            emptyEl.textContent = 'Không tải được thư viện D3.js. Vui lòng kiểm tra tệp wwwroot/lib/d3/d3.v7.min.js.';
            emptyEl.classList.remove('d-none');
        }
        return;
    }

    var config = window.familyTreeConfig || {};
    var detailsUrl = config.detailsUrl || '/FamilyTree?handler=Details';

    // Kích thước thẻ (px) - phải khớp CSS .ft-card
    var CARD_W = 240;
    var CARD_H = 132;
    var NODE_GAP_X = 268;
    var NODE_GAP_Y = 196;
    var DURATION = 350;

    // ---------- Khởi tạo cây phân cấp D3 ----------
    var rootData = roots.length === 1
        ? roots[0]
        : { id: 0, fullName: '', virtual: true, children: roots };

    var hierarchyRoot = d3.hierarchy(rootData, function (d) { return d.children || []; });
    var treeLayout = d3.tree().nodeSize([NODE_GAP_X, NODE_GAP_Y]);
    treeLayout(hierarchyRoot);

    var svg = d3.select(svgEl);
    var viewport = svg.append('g').attr('class', 'ft-viewport');
    var linkLayer = viewport.append('g').attr('class', 'ft-links');
    var nodeLayer = viewport.append('g').attr('class', 'ft-nodes');
    var linkGenerator = d3.linkVertical()
        .x(function (d) { return d.x; })
        .y(function (d) { return d.y; });

    var currentTransform = d3.zoomIdentity;
    var layoutNodes = [];
    var userZoomed = false;

    var zoom = d3.zoom()
        .scaleExtent([0.25, 2.5])
        .on('zoom', function (event) {
            // Có sourceEvent nghĩa là người dùng tự lăn chuột / kéo pan
            if (event.sourceEvent) userZoomed = true;
            currentTransform = event.transform;
            viewport.attr('transform', event.transform);
            if (zoomInfoEl) zoomInfoEl.textContent = Math.round(event.transform.k * 100) + '%';
        });

    svg.call(zoom);
    svg.on('dblclick.zoom', null);

    // ---------- Tiện ích ----------
    function escapeHtml(value) {
        return String(value == null ? '' : value).replace(/[&<>"']/g, function (ch) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch];
        });
    }

    function normalizeText(value) {
        return String(value || '')
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/đ/g, 'd')
            .replace(/Đ/g, 'D')
            .toLowerCase()
            .replace(/\s+/g, ' ')
            .trim();
    }

    function getInitials(fullName) {
        var parts = String(fullName || '').trim().split(/\s+/).filter(Boolean);
        if (!parts.length) return '?';
        return parts[parts.length - 1].charAt(0).toUpperCase();
    }

    function formatYears(person) {
        var birth = person.birthYear != null ? person.birthYear : null;
        var death = person.deathYear != null ? person.deathYear : null;
        if (person.isAlive) {
            return birth != null ? birth + ' – nay' : 'Chưa rõ năm sinh';
        }
        if (birth != null && death != null) return birth + ' – ' + death;
        if (death != null) return 'Mất năm ' + death;
        if (birth != null) return birth + ' – ?';
        return 'Chưa rõ năm sinh/mất';
    }

    function formatDate(iso) {
        if (!iso) return '';
        var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(iso));
        return m ? m[3] + '/' + m[2] + '/' + m[1] : String(iso);
    }

    function isSafeImageUrl(url) {
        return typeof url === 'string' && url.startsWith('/') && !url.startsWith('//') && !/[\\\x00-\x1f\x7f]/.test(url);
    }

    function countDescendants(nodes) {
        var total = 0;
        (nodes || []).forEach(function (n) {
            total += 1;
            if (n.children) total += countDescendants(n.children);
            else if (n._children) total += countDescendants(n._children);
        });
        return total;
    }

    // ---------- Nội dung thẻ ----------
    function cardHtml(d) {
        var p = d.data;
        var deceased = !p.isAlive;
        var kids = d.children || d._children;
        var hasChildren = !!(kids && kids.length);
        var collapsed = !d.children && !!d._children;
        var hiddenCount = collapsed ? countDescendants(d._children) : 0;

        var toggleHtml = '';
        if (hasChildren) {
            toggleHtml = '<button type="button" class="ft-toggle" title="' +
                (collapsed ? 'Mở rộng nhánh (' + hiddenCount + ' thành viên)' : 'Thu gọn nhánh') +
                '" aria-label="' + (collapsed ? 'Mở rộng nhánh' : 'Thu gọn nhánh') + '">' +
                (collapsed ? '+' + hiddenCount : '−') + '</button>';
        }

        var avatarUrl = isSafeImageUrl(p.avatarUrl) ? p.avatarUrl : '/images/avatar-default.svg';
        var avatarInner = '<img data-person-avatar src="' + escapeHtml(avatarUrl) + '" alt="Ảnh đại diện của ' + escapeHtml(p.fullName) + '" loading="lazy" />';

        var spouseHtml = '';
        if (p.spouses && p.spouses.length) {
            var spouseText = p.spouses.map(function (s) {
                var role = s.gender === 'Nữ' ? 'Vợ' : (s.gender === 'Nam' ? 'Chồng' : 'Bạn đời');
                return role + ': ' + s.fullName + (s.isAlive ? '' : ' (đã mất)');
            }).join(' · ');
            spouseHtml = '<div class="ft-spouse" title="' + escapeHtml(spouseText) + '">' + escapeHtml(spouseText) + '</div>';
        }

        return '' +
            '<div class="ft-card ' + (deceased ? 'is-deceased' : 'is-alive') + '" role="button" tabindex="0" data-id="' + escapeHtml(p.id) + '" aria-label="Xem tiểu sử của ' + escapeHtml(p.fullName) + '">' +
                '<button type="button" class="ft-avatar person-photo" data-image-src="' + escapeHtml(avatarUrl) + '" data-image-name="' + escapeHtml(p.fullName) + '" aria-label="Xem ảnh đại diện của ' + escapeHtml(p.fullName) + '">' + avatarInner + '</button>' +
                '<div class="ft-info">' +
                    '<div class="ft-name" title="' + escapeHtml(p.fullName) + '">' + escapeHtml(p.fullName) + '</div>' +
                    '<div class="ft-meta">' +
                        '<span class="ft-gen">Đời thứ ' + escapeHtml(p.generation) + '</span>' +
                        '<span class="ft-years">' + escapeHtml(formatYears(p)) + '</span>' +
                    '</div>' +
                    spouseHtml +
                '</div>' +
                toggleHtml +
            '</div>';
    }

    // ---------- Render cây ----------
    function linkPath(link) {
        return linkGenerator({
            source: { x: link.source.x, y: link.source.y + CARD_H / 2 },
            target: { x: link.target.x, y: link.target.y - CARD_H / 2 }
        });
    }

    function render(animate) {
        treeLayout(hierarchyRoot);

        var allNodes = hierarchyRoot.descendants().filter(function (d) { return !d.data.virtual; });
        var links = hierarchyRoot.links().filter(function (l) {
            return !l.source.data.virtual && !l.target.data.virtual;
        });
        layoutNodes = allNodes;
        var dur = animate ? DURATION : 0;

        // Đường nối
        var linkSel = linkLayer.selectAll('path.ft-link')
            .data(links, function (d) { return d.target.data.id; });

        linkSel.exit()
            .transition().duration(dur ? 200 : 0)
            .attr('opacity', 0)
            .remove();

        linkSel.enter()
            .append('path')
            .attr('class', 'ft-link')
            .attr('d', linkPath)
            .attr('opacity', 0)
            .merge(linkSel)
            .transition().duration(dur)
            .attr('d', linkPath)
            .attr('opacity', 1);

        // Thẻ thành viên
        var nodeSel = nodeLayer.selectAll('g.ft-node')
            .data(allNodes, function (d) { return d.data.id; });

        nodeSel.exit()
            .transition().duration(dur ? 200 : 0)
            .attr('opacity', 0)
            .remove();

        var nodeEnter = nodeSel.enter()
            .append('g')
            .attr('class', 'ft-node')
            .attr('transform', function (d) { return 'translate(' + d.x + ',' + d.y + ')'; })
            .attr('opacity', 0)
            .on('click', function (event, d) {
                if (event.target.closest && event.target.closest('.person-photo')) return;
                if (event.target.closest && event.target.closest('.ft-toggle')) {
                    event.stopPropagation();
                    toggleNode(d);
                    return;
                }
                openDetails(d.data.id);
            })
            .on('keydown', function (event, d) {
                if (event.target.closest && event.target.closest('.person-photo')) return;
                if (event.key !== 'Enter' && event.key !== ' ') return;
                if (event.target.closest && event.target.closest('.ft-toggle')) return;
                event.preventDefault();
                openDetails(d.data.id);
            })
            .on('mousedown', function (event) {
                if (event.target.closest && event.target.closest('.ft-toggle, .person-photo')) {
                    event.stopPropagation();
                }
            });

        nodeEnter.append('foreignObject')
            .attr('x', -CARD_W / 2)
            .attr('y', -CARD_H / 2)
            .attr('width', CARD_W)
            .attr('height', CARD_H)
            .append('xhtml:div')
            .attr('class', 'ft-card-host');

        var merged = nodeEnter.merge(nodeSel);
        merged.select('.ft-card-host').html(function (d) { return cardHtml(d); });

        merged.transition().duration(dur)
            .attr('transform', function (d) { return 'translate(' + d.x + ',' + d.y + ')'; })
            .attr('opacity', 1);
    }

    // ---------- Thu gọn / mở rộng nhánh ----------
    function toggleNode(d) {
        if (d.children) {
            d._children = d.children;
            d.children = null;
        } else if (d._children) {
            d.children = d._children;
            d._children = null;
        } else {
            return;
        }
        render(true);
    }

    function collapseAll() {
        hierarchyRoot.descendants().forEach(function (d) {
            if (!d.data.virtual && d.children && d.children.length) {
                d._children = d.children;
                d.children = null;
            }
        });
        render(true);
        window.setTimeout(function () { fitToView(true); }, DURATION + 80);
    }

    function expandAll() {
        (function walk(node) {
            if (node._children) {
                node.children = node._children;
                node._children = null;
            }
            (node.children || []).forEach(walk);
        })(hierarchyRoot);
        render(true);
        window.setTimeout(function () { fitToView(true); }, DURATION + 80);
    }

    // ---------- Zoom / Fit ----------
    function fitToView(animate) {
        if (!layoutNodes.length) return;
        userZoomed = false;

        var xs = layoutNodes.map(function (d) { return d.x; });
        var ys = layoutNodes.map(function (d) { return d.y; });
        var pad = 44;
        var minX = Math.min.apply(null, xs) - CARD_W / 2 - pad;
        var maxX = Math.max.apply(null, xs) + CARD_W / 2 + pad;
        var minY = Math.min.apply(null, ys) - CARD_H / 2 - pad;
        var maxY = Math.max.apply(null, ys) + CARD_H / 2 + pad;
        var contentW = Math.max(maxX - minX, 1);
        var contentH = Math.max(maxY - minY, 1);

        var rect = boardEl.getBoundingClientRect();
        var boardW = rect.width || 800;
        var boardH = rect.height || 600;
        var scale = Math.min(1.05, Math.max(0.3, Math.min((boardW - 20) / contentW, (boardH - 20) / contentH)));
        var tx = boardW / 2 - ((minX + maxX) / 2) * scale;
        var ty = boardH / 2 - ((minY + maxY) / 2) * scale;
        var transform = d3.zoomIdentity.translate(tx, ty).scale(scale);

        if (animate) {
            svg.transition().duration(450).call(zoom.transform, transform);
        } else {
            svg.call(zoom.transform, transform);
        }
    }

    // ---------- Tìm kiếm & focus ----------
    var searchIndex = [];
    function collect(node) {
        searchIndex.push({ nodeId: node.id, name: node.fullName || '' });
        (node.spouses || []).forEach(function (sp) {
            if (sp && sp.fullName) searchIndex.push({ nodeId: node.id, name: sp.fullName });
        });
        (node.children || []).forEach(collect);
    }
    roots.forEach(collect);

    var seenNames = {};
    searchIndex.forEach(function (item) {
        if (!item.name || seenNames[item.name] || !datalistEl) return;
        seenNames[item.name] = true;
        var opt = document.createElement('option');
        opt.value = item.name;
        datalistEl.appendChild(opt);
    });

    function findHierarchyNode(nodeId) {
        var stack = [hierarchyRoot];
        while (stack.length) {
            var node = stack.pop();
            if (node.data.id === nodeId && !node.data.virtual) return node;
            if (node.children) stack.push.apply(stack, node.children);
            if (node._children) stack.push.apply(stack, node._children);
        }
        return null;
    }

    function expandAncestors(target) {
        var changed = false;
        var current = target.parent;
        while (current) {
            if (current._children) {
                current.children = current._children;
                current._children = null;
                changed = true;
            }
            current = current.parent;
        }
        return changed;
    }

    function focusNodeById(nodeId) {
        var target = findHierarchyNode(nodeId);
        if (!target) return;

        var changed = expandAncestors(target);
        if (changed) render(true);

        var doFocus = function () {
            var laidOut = layoutNodes.filter(function (d) { return d.data.id === nodeId; })[0];
            if (!laidOut) return;

            var rect = boardEl.getBoundingClientRect();
            var boardW = rect.width || 800;
            var boardH = rect.height || 600;
            var scale = Math.max(currentTransform.k, 1);
            var transform = d3.zoomIdentity
                .translate(boardW / 2 - laidOut.x * scale, boardH / 2 - laidOut.y * scale)
                .scale(scale);
            svg.transition().duration(550).call(zoom.transform, transform);

            nodeLayer.selectAll('.ft-search-hit').classed('ft-search-hit', false);
            var cardNode = nodeLayer.selectAll('g.ft-node')
                .filter(function (d) { return d.data.id === nodeId; })
                .select('.ft-card')
                .node();
            if (cardNode) {
                cardNode.classList.add('ft-search-hit');
                window.setTimeout(function () { cardNode.classList.remove('ft-search-hit'); }, 3600);
            }
        };

        if (changed) {
            window.setTimeout(doFocus, DURATION + 30);
        } else {
            doFocus();
        }
    }

    function setStatus(message, isError) {
        if (!statusEl) return;
        statusEl.textContent = message || '';
        statusEl.classList.toggle('is-error', !!isError);
    }

    function handleSearch(query) {
        var trimmed = String(query || '').trim();
        var q = normalizeText(trimmed);
        if (!q) {
            setStatus('Vui lòng nhập tên thành viên cần tìm.', true);
            return;
        }

        var starts = [];
        var contains = [];
        searchIndex.forEach(function (item) {
            var idx = normalizeText(item.name).indexOf(q);
            if (idx === 0) starts.push(item);
            else if (idx > 0) contains.push(item);
        });
        var matches = starts.concat(contains);

        if (!matches.length) {
            setStatus('Không tìm thấy thành viên nào có tên chứa "' + trimmed + '".', true);
            return;
        }

        var hit = matches[0];
        setStatus('Đã tìm thấy: ' + hit.name + (matches.length > 1 ? ' (và ' + (matches.length - 1) + ' kết quả khác)' : ''), false);
        if (boardEl.scrollIntoView) boardEl.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
        focusNodeById(hit.nodeId);
    }

    if (searchForm) {
        searchForm.addEventListener('submit', function (event) {
            event.preventDefault();
            handleSearch(searchInput ? searchInput.value : '');
        });
    }

    // ---------- Nút công cụ ----------
    var zoomInBtn = document.getElementById('ft-zoom-in');
    var zoomOutBtn = document.getElementById('ft-zoom-out');
    var zoomResetBtn = document.getElementById('ft-zoom-reset');
    var expandAllBtn = document.getElementById('ft-expand-all');
    var collapseAllBtn = document.getElementById('ft-collapse-all');

    if (zoomInBtn) zoomInBtn.addEventListener('click', function () {
        userZoomed = true;
        svg.transition().duration(250).call(zoom.scaleBy, 1.25);
    });
    if (zoomOutBtn) zoomOutBtn.addEventListener('click', function () {
        userZoomed = true;
        svg.transition().duration(250).call(zoom.scaleBy, 0.8);
    });
    if (zoomResetBtn) zoomResetBtn.addEventListener('click', function () { fitToView(true); });
    if (expandAllBtn) expandAllBtn.addEventListener('click', expandAll);
    if (collapseAllBtn) collapseAllBtn.addEventListener('click', collapseAll);

    // Tự căn lại khung khi cửa sổ đổi kích thước, nếu người dùng chưa tự thu phóng
    var resizeTimer = null;
    window.addEventListener('resize', function () {
        if (userZoomed) return;
        window.clearTimeout(resizeTimer);
        resizeTimer = window.setTimeout(function () { fitToView(false); }, 180);
    });

    // ---------- Modal tiểu sử ----------
    var detailModal = null;
    var detailRequestId = 0;

    function getModal() {
        if (!modalEl || !modalBody || typeof bootstrap === 'undefined') return null;
        if (!detailModal) detailModal = new bootstrap.Modal(modalEl);
        return detailModal;
    }

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined && text !== null) node.textContent = String(text);
        return node;
    }

    function addInfoRow(container, label, value, options) {
        options = options || {};
        var row = el('div', 'ft-info-row');
        row.appendChild(el('div', 'ft-info-label', label));
        row.appendChild(el('div', 'ft-info-value' + (options.muted ? ' is-muted' : ''),
            value == null || value === '' ? '—' : value));
        container.appendChild(row);
    }

    function renderDetail(body, person) {
        body.innerHTML = '';
        if (!person) {
            body.appendChild(el('div', 'alert alert-warning', 'Không tìm thấy thông tin thành viên.'));
            return;
        }

        // Đầu modal
        var header = el('div', 'ft-detail-header');
        var avatar = el('button', 'ft-detail-avatar person-photo');
        avatar.type = 'button';
        avatar.dataset.imageSrc = isSafeImageUrl(person.avatarUrl) ? person.avatarUrl : '/images/avatar-default.svg';
        avatar.dataset.imageName = person.fullName;
        avatar.setAttribute('aria-label', 'Xem ảnh đại diện của ' + person.fullName);
        var img = document.createElement('img');
        img.src = avatar.dataset.imageSrc;
        img.alt = 'Ảnh đại diện của ' + person.fullName;
        img.setAttribute('data-person-avatar', '');
        avatar.appendChild(img);
        header.appendChild(avatar);

        var headInfo = el('div', 'ft-detail-headinfo');
        headInfo.appendChild(el('h3', 'ft-detail-name', person.fullName));
        if (person.otherName) headInfo.appendChild(el('div', 'ft-detail-othername', 'Tên tự / hiệu: ' + person.otherName));

        var badges = el('div', 'ft-detail-badges');
        badges.appendChild(el('span', 'ft-badge ft-badge-gen', 'Đời thứ ' + person.generation));
        badges.appendChild(el('span', 'ft-badge', person.gender));
        badges.appendChild(el('span', 'ft-badge ' + (person.isAlive ? 'ft-badge-alive' : 'ft-badge-deceased'),
            person.isAlive ? 'Còn sống' : 'Đã mất'));
        headInfo.appendChild(badges);
        headInfo.appendChild(el('div', 'ft-detail-years', formatYears(person)));
        header.appendChild(headInfo);
        body.appendChild(header);

        if (person.sensitiveInfoHidden) {
            var alert = el('div', 'ft-privacy-alert');
            alert.appendChild(el('strong', '', 'Thông tin được bảo vệ: '));
            alert.appendChild(document.createTextNode('Ngày sinh chi tiết, số điện thoại, địa chỉ và ghi chú riêng tư của người còn sống chỉ hiển thị với thành viên đã đăng nhập (Member/Admin).'));
            body.appendChild(alert);
        }

        // Thông tin cá nhân
        var sectionInfo = el('section', 'ft-detail-section');
        sectionInfo.appendChild(el('h4', 'ft-detail-section-title', 'Thông tin cá nhân'));
        var grid = el('div', 'ft-info-grid');

        var birthValue;
        if (person.birthDate) birthValue = formatDate(person.birthDate);
        else if (person.sensitiveInfoHidden && person.birthYear != null) birthValue = 'Năm sinh ' + person.birthYear + ' (ngày sinh chi tiết được bảo vệ)';
        else if (person.birthYear != null) birthValue = 'Năm sinh ' + person.birthYear;
        else birthValue = '';
        addInfoRow(grid, 'Ngày sinh', birthValue, { muted: !person.birthDate });

        addInfoRow(grid, 'Ngày mất (Dương lịch)', person.deathDateSolar ? formatDate(person.deathDateSolar) : '');
        var lunar = (person.deathDateLunarDay && person.deathDateLunarMonth)
            ? person.deathDateLunarDay + '/' + person.deathDateLunarMonth + ' Âm lịch' + (person.isLeapMonth ? ' (tháng nhuận)' : '')
            : '';
        addInfoRow(grid, 'Ngày giỗ (Âm lịch)', lunar);
        addInfoRow(grid, 'Nơi an nghỉ', person.burialPlace || '');

        if (person.sensitiveInfoHidden) {
            addInfoRow(grid, 'Điện thoại', 'Được bảo vệ', { muted: true });
            addInfoRow(grid, 'Địa chỉ', 'Được bảo vệ', { muted: true });
        } else {
            addInfoRow(grid, 'Điện thoại', person.phone || '');
            addInfoRow(grid, 'Địa chỉ', person.address || '');
        }
        sectionInfo.appendChild(grid);
        body.appendChild(sectionInfo);

        // Tiểu sử
        var sectionBio = el('section', 'ft-detail-section');
        sectionBio.appendChild(el('h4', 'ft-detail-section-title', 'Tiểu sử'));
        sectionBio.appendChild(el('p', 'ft-detail-bio', person.biography || 'Chưa có tiểu sử.'));
        if (!person.sensitiveInfoHidden && person.privateNotes) {
            sectionBio.appendChild(el('div', 'ft-private-notes-label', 'Ghi chú riêng tư'));
            sectionBio.appendChild(el('p', 'ft-private-notes', person.privateNotes));
        }
        body.appendChild(sectionBio);

        // Hôn nhân
        var sectionSpouse = el('section', 'ft-detail-section');
        sectionSpouse.appendChild(el('h4', 'ft-detail-section-title', 'Hôn nhân'));
        if (person.spouses && person.spouses.length) {
            var spouseList = el('ul', 'ft-relation-list');
            person.spouses.forEach(function (sp) {
                var li = el('li', 'ft-relation-item');
                var btn = el('button', 'ft-person-link', sp.fullName);
                btn.type = 'button';
                btn.setAttribute('data-person-id', sp.id);
                li.appendChild(btn);
                var role = sp.gender === 'Nữ' ? 'Vợ' : (sp.gender === 'Nam' ? 'Chồng' : 'Bạn đời');
                var meta = ' • ' + role + ' • ' + formatYears(sp);
                if (sp.marriageOrder) meta += ' • Lần kết hôn thứ ' + sp.marriageOrder;
                if (sp.note) meta += ' • ' + sp.note;
                li.appendChild(el('span', 'ft-relation-meta', meta));
                spouseList.appendChild(li);
            });
            sectionSpouse.appendChild(spouseList);
        } else {
            sectionSpouse.appendChild(el('p', 'ft-muted', 'Chưa có thông tin hôn nhân.'));
        }
        body.appendChild(sectionSpouse);

        // Con cái
        var sectionChildren = el('section', 'ft-detail-section');
        sectionChildren.appendChild(el('h4', 'ft-detail-section-title', 'Con cái'));
        if (person.children && person.children.length) {
            var childList = el('ul', 'ft-relation-list');
            person.children.forEach(function (ch) {
                var li = el('li', 'ft-relation-item');
                var btn = el('button', 'ft-person-link', ch.fullName);
                btn.type = 'button';
                btn.setAttribute('data-person-id', ch.id);
                li.appendChild(btn);
                var meta = ' • ' + formatYears(ch);
                if (ch.birthOrder) meta += ' • Con thứ ' + ch.birthOrder;
                if (ch.relationType) meta += ' • ' + ch.relationType;
                li.appendChild(el('span', 'ft-relation-meta', meta));
                childList.appendChild(li);
            });
            sectionChildren.appendChild(childList);
        } else {
            sectionChildren.appendChild(el('p', 'ft-muted', 'Chưa có thông tin con cái.'));
        }
        body.appendChild(sectionChildren);
    }

    function openDetails(personId) {
        var modal = getModal();
        if (!modal) return;

        var requestId = ++detailRequestId;
        modalBody.innerHTML = '<div class="ft-detail-loading">' +
            '<div class="spinner-border text-secondary" role="status" aria-hidden="true"></div>' +
            '<p class="mb-0">Đang tải thông tin...</p></div>';
        modal.show();

        fetch(detailsUrl + '&id=' + encodeURIComponent(personId), { headers: { 'Accept': 'application/json' } })
            .then(function (res) {
                if (!res.ok) throw new Error('HTTP ' + res.status);
                return res.json();
            })
            .then(function (data) {
                if (requestId !== detailRequestId) return;
                renderDetail(modalBody, data);
            })
            .catch(function (err) {
                if (requestId !== detailRequestId) return;
                console.error('Lỗi tải chi tiết thành viên:', err);
                modalBody.innerHTML = '';
                modalBody.appendChild(el('div', 'alert alert-danger', 'Không thể tải thông tin thành viên. Vui lòng thử lại sau.'));
            });
    }

    if (modalBody) {
        modalBody.addEventListener('click', function (event) {
            var link = event.target.closest ? event.target.closest('.ft-person-link') : null;
            if (!link) return;
            var id = parseInt(link.getAttribute('data-person-id'), 10);
            if (!isNaN(id)) openDetails(id);
        });
    }

    // ---------- Chạy lần đầu ----------
    render(false);
    fitToView(false);
})();
