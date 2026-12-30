(() => {
    'use strict';
    let markerRequest;
    const makeLink = person => {
        const link = document.createElement('a');
        link.href = '/Persons/Details/' + encodeURIComponent(person.personId);
        link.textContent = person.name;
        return link;
    };
    const peopleList = people => {
        const list = document.createElement('ul');
        list.className = 'map-popup-list';
        people.forEach(p => { const li = document.createElement('li'); li.append(makeLink(p), document.createTextNode(' — ' + p.area)); list.append(li); });
        return list;
    };
    document.querySelectorAll('.settlement-map-panel').forEach(panel => {
        const button = panel.querySelector('.map-start');
        const status = panel.querySelector('.map-status');
        button.addEventListener('click', async () => {
            button.disabled = true;
            status.textContent = 'Đang tải vị trí được phép xem…';
            try {
                if (!window.L || !L.markerClusterGroup) throw new Error('Thư viện bản đồ chưa tải được.');
                markerRequest ??= fetch('/?handler=Markers', { cache: 'no-store', credentials: 'same-origin' }).then(r => {
                    if (!r.ok) throw new Error('Phiên đăng nhập không có quyền xem vị trí. Hãy đăng nhập lại.');
                    return r.json();
                }).catch(e => { markerRequest = null; throw e; });
                const people = await markerRequest;
                const container = panel.querySelector('.settlement-map');
                container.hidden = false;
                const map = L.map(container, { maxZoom: 18, scrollWheelZoom: false }).setView([16, 108], 5);
                L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
                    maxZoom: 18, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                }).on('tileerror', () => { status.textContent = 'Không tải được một số ô nền. Kiểm tra Internet; vị trí và danh sách vẫn có thể xem.'; }).addTo(map);
                const clusters = L.markerClusterGroup({
                    spiderfyOnMaxZoom: false, showCoverageOnHover: false, zoomToBoundsOnClick: false,
                    iconCreateFunction(cluster) {
                        const count = cluster.getChildCount();
                        const size = Math.min(70, 30 + Math.log2(count + 1) * 6);
                        return L.divIcon({ html: String(count), className: 'map-cluster', iconSize: [size, size] });
                    }
                });
                people.forEach(p => {
                    const marker = L.marker([p.latitude, p.longitude], { title: p.name, icon: L.divIcon({ className: 'map-dot', iconSize: [12, 12] }) });
                    marker.person = p;
                    marker.bindPopup(peopleList([p]));
                    clusters.addLayer(marker);
                });
                clusters.on('clusterclick', e => {
                    const points = e.layer.getAllChildMarkers();
                    const first = points[0].getLatLng();
                    const coincident = points.every(p => p.getLatLng().equals(first));
                    if (coincident || map.getZoom() >= 18) {
                        L.popup().setLatLng(e.latlng).setContent(peopleList(points.map(p => p.person))).openOn(map);
                    } else e.layer.zoomToBounds();
                });
                map.addLayer(clusters);
                const list = panel.querySelector('.map-members');
                people.forEach(p => { const li = document.createElement('li'); li.append(makeLink(p), document.createTextNode(' — ' + p.area)); list.append(li); });
                status.textContent = people.length ? 'Đã tải ' + people.length + ' vị trí đại diện. Dùng nút + / − để thay đổi mức gom cụm.' : 'Chưa có vị trí được xác nhận. Admin có thể bổ sung trong hồ sơ thành viên.';
                button.hidden = true;
            } catch (error) {
                status.textContent = error.message || 'Không tải được bản đồ. Vui lòng thử lại.';
                button.disabled = false;
            }
        });
    });
})();
