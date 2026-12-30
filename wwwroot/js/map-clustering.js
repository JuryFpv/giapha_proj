// Screen-grid clustering, independent of the map provider. Never jitters individual locations.
(() => {
    'use strict';
    window.giaPhaClusterLocations = (people, zoom) => {
        const groups = new Map();
        const scale = 256 * Math.pow(2, zoom);
        people.forEach(p => {
            if (!Number.isFinite(p.latitude) || !Number.isFinite(p.longitude) || Math.abs(p.latitude) > 90 || Math.abs(p.longitude) > 180) return;
            const lat = Math.max(-85.05112878, Math.min(85.05112878, p.latitude));
            const sin = Math.sin(lat * Math.PI / 180);
            const x = (p.longitude + 180) / 360 * scale;
            const y = (.5 - Math.log((1 + sin) / (1 - sin)) / (4 * Math.PI)) * scale;
            const key = zoom >= 18 ? p.latitude + ',' + p.longitude : Math.floor(x / 64) + ':' + Math.floor(y / 64);
            if (!groups.has(key)) groups.set(key, []);
            groups.get(key).push(p);
        });
        return [...groups.values()];
    };
})();
