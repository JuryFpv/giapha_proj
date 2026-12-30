(() => {
    'use strict';
    let apiPromise;
    let markerRequest;
    const authMessage = 'Google Maps không xác thực được. Admin hãy kiểm tra API key, billing, quyền Maps JavaScript API và tên miền được phép.';
    const loadGoogle = key => {
        if (window.google?.maps?.importLibrary) return Promise.resolve();
        if (apiPromise) return apiPromise;
        apiPromise = new Promise((resolve, reject) => {
            const script = document.createElement('script');
            let done = false;
            const finish = error => {
                if (done) return;
                done = true; clearTimeout(timer);
                if (error) { script.remove(); apiPromise = null; reject(error); } else resolve();
            };
            const timer = setTimeout(() => finish(new Error('Google Maps không phản hồi. Kiểm tra Internet rồi thử lại.')), 20000);
            window.__giaPhaGoogleMapsReady = () => finish();
            window.gm_authFailure = () => {
                document.querySelectorAll('.map-status').forEach(s => { s.textContent = authMessage; });
                finish(new Error(authMessage));
            };
            script.src = 'https://maps.googleapis.com/maps/api/js?' + new URLSearchParams({ key, v: 'weekly', loading: 'async', language: 'vi', region: 'VN', callback: '__giaPhaGoogleMapsReady' });
            script.async = true;
            script.onerror = () => finish(new Error('Không tải được Google Maps. Kiểm tra kết nối Internet.'));
            document.head.append(script);
        });
        return apiPromise;
    };
    const makeList = people => {
        const list = document.createElement('ul');
        list.className = 'map-popup-list';
        people.forEach(p => {
            const li = document.createElement('li');
            const link = document.createElement('a');
            link.href = '/Persons/Details/' + encodeURIComponent(p.personId);
            link.textContent = p.name;
            li.append(link, document.createTextNode(' — ' + p.area)); list.append(li);
        });
        return list;
    };
    document.querySelectorAll('.settlement-map-panel').forEach(panel => {
        const button = panel.querySelector('.map-start');
        const status = panel.querySelector('.map-status');
        let listed = false;
        const getPeople = async () => {
            markerRequest ??= fetch(panel.dataset.markersUrl, { cache: 'no-store', credentials: 'same-origin' }).then(r => {
                if (!r.ok) throw new Error('Không có quyền xem vị trí hoặc phiên đăng nhập đã hết hạn.');
                return r.json();
            }).catch(error => { markerRequest = null; throw error; });
            const people = await markerRequest;
            if (!listed) {
                panel.querySelector('.map-members').replaceChildren(...makeList(people).children);
                listed = true;
            }
            return people;
        };
        panel.querySelector('.map-member-details')?.addEventListener('toggle', async event => {
            if (!event.target.open || listed) return;
            try { const p = await getPeople(); status.textContent = p.length ? 'Đã tải ' + p.length + ' vị trí đại diện.' : 'Chưa có vị trí được xác nhận.'; }
            catch (error) { status.textContent = error.message; }
        });
        button?.addEventListener('click', async () => {
            button.disabled = true;
            status.textContent = 'Đang tải Google Maps và vị trí được phép xem…';
            try {
                const people = await getPeople();
                await loadGoogle(panel.dataset.apiKey);
                const [{ Map: GoogleMap, InfoWindow, LatLngBounds }, { AdvancedMarkerElement }] = await Promise.all([google.maps.importLibrary('maps'), google.maps.importLibrary('marker')]);
                const container = panel.querySelector('.settlement-map');
                container.hidden = false;
                const map = new GoogleMap(container, { center: { lat: 16, lng: 108 }, zoom: 5, maxZoom: 18, minZoom: 2, mapId: panel.dataset.mapId, streetViewControl: false, mapTypeControl: false, gestureHandling: 'cooperative' });
                const popup = new InfoWindow();
                let markers = [];
                let lastZoom;
                map.addListener('idle', () => {
                    const zoom = Math.floor(map.getZoom() ?? 5);
                    if (lastZoom === zoom) return;
                    lastZoom = zoom;
                    markers.forEach(marker => { marker.map = null; });
                    markers = window.giaPhaClusterLocations(people, zoom).map(group => {
                        const position = { lat: group.reduce((sum, p) => sum + p.latitude, 0) / group.length, lng: group.reduce((sum, p) => sum + p.longitude, 0) / group.length };
                        const dot = document.createElement('div');
                        dot.className = group.length > 1 ? 'google-map-cluster' : 'google-map-dot';
                        if (group.length > 1) { const size = Math.min(70, 30 + Math.log2(group.length + 1) * 6); dot.style.width = dot.style.height = size + 'px'; dot.textContent = String(group.length); }
                        const marker = new AdvancedMarkerElement({ map, position, content: dot, title: group.length > 1 ? group.length + ' thành viên — bấm để phóng to hoặc xem danh sách' : group[0].name });
                        marker.addListener('click', () => {
                            const coincident = group.every(p => p.latitude === group[0].latitude && p.longitude === group[0].longitude);
                            if (group.length === 1 || coincident || zoom >= 18) {
                                popup.setContent(makeList(group)); popup.open({ map, anchor: marker });
                            } else {
                                const bounds = new LatLngBounds();
                                group.forEach(p => bounds.extend({ lat: p.latitude, lng: p.longitude }));
                                map.fitBounds(bounds, 65);
                            }
                        });
                        return marker;
                    });
                });
                status.textContent = people.length ? 'Đã tải ' + people.length + ' vị trí. Dùng + / − để thay đổi mức gom cụm.' : 'Chưa có vị trí được xác nhận. Admin có thể bổ sung trong hồ sơ thành viên.';
                button.hidden = true;
                const cover = panel.querySelector('.home-map-cover');
                if (cover) cover.hidden = true;
            } catch (error) {
                status.textContent = error.message || 'Không mở được bản đồ. Danh sách vị trí vẫn có thể xem.';
                button.disabled = false;
            }
        });
    });
})();
