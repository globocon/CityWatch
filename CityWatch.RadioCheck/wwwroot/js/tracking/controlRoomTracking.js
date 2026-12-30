/* CityWatch.Tracking — control room live layer (feature pack Phase 1, ADD §11 + Command
   Centre plan docs/CONTROL-ROOM-COMMAND-CENTRE-PLAN.md).
   Loaded ONLY when Tracking:Enabled; attaches to the existing map through window.CRM
   ({ map, carLayer, COL }) and never touches controlRoomMap.js internals. If this file
   throws, the existing map keeps working — everything here is additive to carLayer.

   Data path: same-origin authenticated poll of /api/tracking/live every 5 s.
   When a hub URL is configured the SignalR frames take over and the poll drops to a
   30 s consistency sweep.

   Phase 1 invariants:
   - A trail or replay line belongs to ONE session. Session change = new line, always.
   - Stale positions degrade visibly (fresh/soft/hollow/dead) — the map never lies.
   - The map is never covered by marker popups: details live in a docked card
     (bottom sheet on phones), and every control is finger-sized. */

(function () {
    'use strict';

    if (!window.CRM || !window.CRM.map || !window.CRM.carLayer) {
        console.warn('Tracking layer: window.CRM not available; layer disabled.');
        return;
    }

    const POLL_MS = 5000;
    const POLL_WITH_HUB_MS = 30000;
    const map = window.CRM.map;
    const layer = window.CRM.carLayer;      // replay artifacts live here — never toggled off

    /* Phase 4 layers: cars roam free; guards cluster by proximity so sixty people at one
       venue read as one badge, not sixty overlapping avatars. Trails follow their owners
       so the GUARDS toggle removes people and their breadcrumbs together. */
    function guardClusterIcon(cluster) {
        const n = cluster.getChildCount();
        return L.divIcon({
            className: '',
            html: `<div class="trk-gcluster">👮 ${n}</div>`,
            iconSize: [48, 30], iconAnchor: [24, 15]
        });
    }
    const carsGroup = L.layerGroup().addTo(map);
    const carTrailsGroup = L.layerGroup().addTo(map);
    const guardsGroup = (L.markerClusterGroup
        ? L.markerClusterGroup({
            maxClusterRadius: 48, disableClusteringAtZoom: 16,
            spiderfyOnMaxZoom: true, showCoverageOnHover: false,
            iconCreateFunction: guardClusterIcon
        })
        : L.layerGroup()).addTo(map);
    const guardTrailsGroup = L.layerGroup().addTo(map);

    const layerState = { cars: true, guards: true, sites: true, offline: readShowOffline() };
    function readShowOffline() {
        try { return localStorage.getItem('trkShowOffline') === '1'; } catch { return false; }
    }
    function applyLayerState() {
        const pairs = [
            ['cars', [carsGroup, carTrailsGroup]],
            ['guards', [guardsGroup, guardTrailsGroup]],
            ['sites', window.CRM.siteLayer ? [window.CRM.siteLayer] : []]
        ];
        pairs.forEach(([key, groups]) => groups.forEach(g => {
            if (layerState[key] && !map.hasLayer(g)) map.addLayer(g);
            if (!layerState[key] && map.hasLayer(g)) map.removeLayer(g);
        }));
        /* 'offline' is not a layer group — it's a per-unit visibility rule. */
        try { localStorage.setItem('trkShowOffline', layerState.offline ? '1' : '0'); } catch { /* private mode */ }
        refreshOfflineVisibility();
        document.querySelectorAll('[data-trk-layer]').forEach(b =>
            b.classList.toggle('off', !layerState[b.getAttribute('data-trk-layer')]));
    }

    /* Staleness thresholds (ADD §11.3 rule 2): the map must never render an old
       position as current. */
    const FRESH_S = 30, SOFT_S = 120, HOLLOW_S = 300;

    /* Beyond this a unit is yesterday's leftover, not a mid-shift quiet spell: hidden
       from the map by default. The ⚪ Offline chip reveals them, search always lists
       them, and a hidden unit opened from search shows itself while its card is up.
       The server reaper expires truly abandoned sessions; this only tidies the view. */
    const OFFLINE_HIDE_S = 4 * 3600;

    function isHiddenOffline(u) {
        return !layerState.offline && u.unitId !== selectedUnitId && u.ageSeconds > OFFLINE_HIDE_S;
    }
    function applyOfflineVisibility(entry) {
        const hide = isHiddenOffline(entry.data);
        if (hide === !!entry.offlineHidden) return;
        entry.offlineHidden = hide;
        if (hide) {
            entry.markerGroup.removeLayer(entry.marker);
            if (entry.trailCasing) entry.trailGroup.removeLayer(entry.trailCasing);
            entry.trailGroup.removeLayer(entry.trail);
        } else {
            entry.markerGroup.addLayer(entry.marker);
            if (entry.trailCasing) entry.trailGroup.addLayer(entry.trailCasing);   // casing under the line
            entry.trailGroup.addLayer(entry.trail);
        }
    }
    function refreshOfflineVisibility() {
        Object.values(units).forEach(applyOfflineVisibility);
    }

    /* A move this large between consecutive fixes is a data jump (flagged Implausible
       server-side), not driving — snap, never animate the vehicle across the map. */
    const GLIDE_MAX_KM = 3;

    /* ---- confidence (#153 Part 7) ----
       The server flags what it does not trust (LowAccuracy >100m, Implausible speed)
       but stores everything — evidence is never deleted. The MAP is where trust is
       enforced: only trusted fixes move markers or extend lines; an untrusted fix
       anchors the unit at its last trusted position and shows the uncertainty as an
       honest circle instead of fake movement (the Webb Dock star). ONE rule, used by
       live and replay alike, so the two never disagree about the same journey. */
    const FLAG_LOWACC = 2, FLAG_IMPLAUSIBLE = 4;
    const TRUST_MAX_ACC_M = 100;   // mirrors the server's MaxAcceptedAccuracyMetres
    function isTrustedFix(f) {
        if ((((f && f.flags) || 0) & (FLAG_LOWACC | FLAG_IMPLAUSIBLE)) !== 0) return false;
        return f.accuracyM == null || Number(f.accuracyM) <= TRUST_MAX_ACC_M;
    }

    /* The honest circle: "the phone is somewhere in here". Anchored to the marker —
       which holds the last trusted position — never to the scattered fix itself. */
    function approxShow(entry, accM) {
        entry.approxAccM = accM == null ? null : Math.round(Number(accM));
        const anchor = entry.marker.getLatLng();
        const radius = Math.min(Math.max(Number(accM) || 150, 30), 2000);
        if (!entry.approxCircle) {
            entry.approxCircle = L.circle(anchor, {
                radius, color: '#f59e0b', weight: 1.5, dashArray: '6 6',
                fillColor: '#f59e0b', fillOpacity: .08, interactive: false
            }).addTo(entry.trailGroup);
        } else {
            entry.approxCircle.setLatLng(anchor);
            entry.approxCircle.setRadius(radius);
        }
    }
    function approxClear(entry) {
        if (entry.approxCircle) { entry.trailGroup.removeLayer(entry.approxCircle); entry.approxCircle = null; }
        entry.approxAccM = null;
    }

    /* Mode → accent. Colour still means urgency: duress uses the existing alarm red. */
    const MODE = {
        1: { label: 'NORMAL', cls: 'trk-normal', color: '#16a34a' },
        2: { label: 'TRANSIT', cls: 'trk-transit', color: '#2563eb' },
        3: { label: 'LIVE', cls: 'trk-live', color: '#2563eb' },
        4: { label: 'DURESS', cls: 'trk-duress', color: '#dc2626' }
    };

    const units = {};        // unitId -> { marker, trail, data, lastSeenMs }
    const idleUnits = {};    // unitId -> idleMinutes (refreshed by the idle poll)

    function esc(s) {
        return String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    function ageBucket(ageS) {
        if (ageS <= FRESH_S) return 'fresh';
        if (ageS <= SOFT_S) return 'soft';
        if (ageS <= HOLLOW_S) return 'hollow';
        return 'dead';
    }

    /* "301m" reads as metres. Durations are always humanised: 41m, 5h 1m. */
    function fmtMins(min) {
        min = Math.max(0, Math.round(min));
        if (min < 60) return min + 'm';
        return Math.floor(min / 60) + 'h ' + (min % 60) + 'm';
    }
    function fmtAge(s) {
        if (s < 120) return Math.round(s) + 's';
        return fmtMins(s / 60);
    }
    function compass(deg) {
        if (deg == null) return '';
        return ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'][Math.round(((deg % 360) + 360) % 360 / 45) % 8];
    }
    function haversineKm(aLat, aLon, bLat, bLon) {
        const R = 6371, dLa = (bLat - aLat) * Math.PI / 180, dLo = (bLon - aLon) * Math.PI / 180;
        const h = Math.sin(dLa / 2) ** 2 + Math.cos(aLat * Math.PI / 180) * Math.cos(bLat * Math.PI / 180) * Math.sin(dLo / 2) ** 2;
        return 2 * R * Math.asin(Math.sqrt(h));
    }

    /* Identity of a tracked unit — ONE naming system per screen: the radio CALLSIGN the
       officer logged in with ("R3"), because that is the name the control room already
       uses everywhere else. The car from the login Position ("Mobile Patrols (Car) M1"
       -> "M1") is only the fallback when no callsign was entered, then the guard's name.
       Field report 18 Aug: car-name-first put "M1" beside "R1" on the same map and the
       operator could not match markers to the RC screen. The car stays visible in the
       asset card and in search. */
    function shortCar(name) {
        if (!name) return null;
        const m = String(name).match(/\(car\)\s*([A-Z]{0,2}\d+)/i);
        return m ? m[1] : String(name).replace(/mobile patrols\s*/i, '').replace(/[()]/g, '').trim();
    }
    function unitLabel(u) {
        return u.callsign || shortCar(u.patrolCar)
            || (u.kind !== 'guard' ? `PC-${u.unitId}`
                : (u.guardName ? u.guardName.split(' ')[0] : `G-${u.guardId || u.unitId}`));
    }
    function initialsOf(name) {
        return (name || '?').replace(/\[.*?\]/g, '').trim().split(/\s+/)
            .map(w => w[0]).slice(0, 2).join('').toUpperCase() || '?';
    }

    /* Honest status: an idle unit is stopped, whatever the NFC travel state says —
       "in transit + idle 95m" was two truths fighting; stopped-with-context wins.
       Guards get people language (§4.2): moving / stationary, never "in transit". */
    function statusLine(u) {
        const idleMin = idleUnits[u.unitId];
        if (u.kind === 'guard') {
            if (idleMin) return `⏸ Stationary ${fmtMins(idleMin)}${u.currentSite ? ' · ' + esc(u.currentSite) : ''}`;
            if (u.ageSeconds > HOLLOW_S) return `⚪ No recent fix (${fmtAge(u.ageSeconds)} ago)`;
            if (u.speedKph != null && u.speedKph >= 2) return `🚶 Moving${u.currentSite ? ' · ' + esc(u.currentSite) : ''}`;
            return u.currentSite ? `📍 At ${esc(u.currentSite)}` : '🟢 On duty';
        }
        if (idleMin) {
            return `⏸ Stopped ${fmtMins(idleMin)}${u.currentSite ? ' · ' + esc(u.currentSite) : ''}`;
        }
        const mins = u.stateMinutes ? ' ' + fmtMins(u.stateMinutes) : '';
        return u.travelState === 'AtSite' && u.currentSite
            ? `📍 At ${esc(u.currentSite)}${mins}`
            : `🚙 In transit${mins}`;
    }

    /* ================= markers: a car that looks like a car ================= */

    /* Side-view vehicle (field feedback, 12 Aug: "make it look like a car"). One solid
       mode-coloured body, thick white outline, dark glass, two wheels — bold shapes that
       still read as a car at 24 px. Drawn facing RIGHT; westbound headings flip it
       (a side view cannot rotate with heading the way the old top-down sprite did). */
    function carSvg(color) {
        return `<svg viewBox="0 0 48 26" width="44" height="24" aria-hidden="true">
            <path d="M3 16.5 Q3 11.5 8.5 10.5 L13.5 5.8 Q14.8 4.2 17 4.2 L28.5 4.2 Q30.8 4.2 32.4 5.8 L36.8 10.3 Q43.2 11 45 13.4 Q45.7 14.5 45.7 16 L45.7 17 Q45.7 19 43.7 19 L5 19 Q3 19 3 16.5 Z"
                  fill="${color}" stroke="#ffffff" stroke-width="2.2" stroke-linejoin="round"/>
            <path d="M17.2 6 L27.5 6 L27.5 9.8 L15 9.8 Z" fill="#0f172a" opacity=".82"/>
            <path d="M29.5 6 Q30.3 6 30.9 6.6 L34 9.8 L29.5 9.8 Z" fill="#0f172a" opacity=".82"/>
            <circle cx="12.5" cy="19" r="4.6" fill="#1e293b" stroke="#ffffff" stroke-width="1.6"/>
            <circle cx="35.5" cy="19" r="4.6" fill="#1e293b" stroke="#ffffff" stroke-width="1.6"/>
            <circle cx="12.5" cy="19" r="1.7" fill="#cbd5e1"/>
            <circle cx="35.5" cy="19" r="1.7" fill="#cbd5e1"/>
        </svg>`;
    }

    /* The sprite faces right; anything heading west (180–360°) faces left. */
    function facesLeft(headingDeg) {
        if (headingDeg == null) return false;
        return (((headingDeg % 360) + 360) % 360) > 180;
    }

    function unitIcon(u) {
        const mode = MODE[u.mode] || MODE[1];
        const bucket = ageBucket(u.ageSeconds);
        const isCar = u.kind !== 'guard';
        const label = unitLabel(u);
        const idleMin = idleUnits[u.unitId];
        const ageTxt = u.ageSeconds <= FRESH_S ? '' :
            `<span class="trk-age">${fmtAge(u.ageSeconds)}</span>`;
        const idleTxt = idleMin ? `<span class="trk-idle-badge">⏸ ${fmtMins(idleMin)}</span>` : '';
        const sel = selectedUnitId === u.unitId || follow.unitId === u.unitId ? ' trk-sel' : '';

        let body;
        if (isCar) {
            body = `<div class="trk-sprite${facesLeft(u.headingDeg) ? ' trk-flip' : ''}">${carSvg(mode.color)}</div>`;
        } else {
            /* Guards: solid state-coloured circle, white ring, white initials — the
               Google-Maps person-dot idiom. No heading (foot heading is GPS noise). */
            const fill = idleMin ? '#d97706' : mode.color;
            body = `<div class="trk-avatar" style="background:${fill}">${esc(initialsOf(u.guardName))}</div>`;
        }
        return L.divIcon({
            className: 'trk-marker',
            html: `<div class="trk-unit ${isCar ? 'trk-kind-car' : 'trk-kind-guard'} ${mode.cls} trk-${bucket}${sel}">
                     ${body}
                     <span class="trk-id">${esc(label)}</span>${ageTxt}${idleTxt}
                   </div>`,
            iconSize: [56, 68],
            iconAnchor: [28, isCar ? 14 : 26]   /* the sprite's centre — the vehicle, not the label */
        });
    }

    /* Everything that changes the icon's DOM, EXCEPT heading. Heading is applied as a
       class toggle so the sprite flips through its CSS transition; rebuilding innerHTML
       on every poll would snap the flip and churn the DOM for nothing. */
    function iconSig(u) {
        const sel = selectedUnitId === u.unitId || follow.unitId === u.unitId;
        return [u.mode, ageBucket(u.ageSeconds), u.kind, unitLabel(u),
            idleUnits[u.unitId] || 0, sel,
            u.ageSeconds <= FRESH_S ? '' : fmtAge(u.ageSeconds)].join('|');
    }

    function applyIcon(entry, force) {
        const u = entry.data;
        const sig = iconSig(u);
        if (force || entry.iconSig !== sig) {
            entry.marker.setIcon(unitIcon(u));
            entry.iconSig = sig;
        } else if (u.kind !== 'guard' && u.headingDeg != null && entry.marker._icon) {
            const sprite = entry.marker._icon.querySelector('.trk-sprite');
            if (sprite) sprite.classList.toggle('trk-flip', facesLeft(u.headingDeg));
        }
    }

    /* ================= selection, card, follow ================= */

    let selectedUnitId = null;
    let selectedSite = null;       // card shows a SITE (who's here) instead of a unit

    const follow = { unitId: null, suspended: false };

    function followBar() {
        let el = document.getElementById('trkFollowBar');
        if (!el) {
            el = document.createElement('div');
            el.id = 'trkFollowBar';
            el.className = 'trk-follow-bar';
            document.body.appendChild(el);
        }
        return el;
    }

    function renderFollowBar() {
        const el = followBar();
        if (!follow.unitId) { el.style.display = 'none'; return; }
        const u = units[follow.unitId] && units[follow.unitId].data;
        const label = u ? unitLabel(u) : follow.unitId;
        el.style.display = 'flex';
        el.innerHTML = follow.suspended
            ? `<span>⏸ Paused — ${esc(label)}</span>
               <button data-trk-resume="1">RESUME</button>
               <button data-trk-unfollow="1" class="stop">STOP</button>`
            : `<span>◉ FOLLOWING ${esc(label)}</span>
               <button data-trk-unfollow="1" class="stop">STOP</button>`;
    }

    function startFollow(unitId) {
        follow.unitId = unitId;
        follow.suspended = false;
        const entry = units[unitId];
        if (entry) {
            map.flyTo(entry.marker.getLatLng(), Math.max(map.getZoom(), 14), { duration: 1 });
            refreshIcon(entry);
        }
        renderFollowBar();
        renderCard();
    }
    function stopFollow() {
        const prev = follow.unitId;
        follow.unitId = null;
        follow.suspended = false;
        if (prev && units[prev]) refreshIcon(units[prev]);
        renderFollowBar();
        renderCard();
    }

    /* The operator's pan wins: pause following, offer RESUME, never fight the map. */
    map.on('dragstart', () => {
        if (follow.unitId && !follow.suspended) {
            follow.suspended = true;
            renderFollowBar();
        }
    });

    function cardEl() {
        let el = document.getElementById('trkCard');
        if (!el) {
            el = document.createElement('div');
            el.id = 'trkCard';
            el.className = 'trk-card';
            document.body.appendChild(el);
        }
        return el;
    }

    function openCard(unitId) {
        if (selectedUnitId !== unitId) guardIdOpen = false;   // a new card starts folded
        selectedUnitId = unitId;
        selectedSite = null;
        document.body.classList.add('trk-card-open');
        if (units[unitId]) refreshIcon(units[unitId]);
        refreshOfflineVisibility();   // an offline-hidden unit shows itself while its card is up
        renderCard();
    }
    /* The PCAR↔Site↔Guard pivot (§4.7): a site card lists every tracked asset currently
       at that site; tapping one lands on its unit card, one tap from FOLLOW. */
    function openSiteCard(siteName) {
        const prev = selectedUnitId;
        selectedUnitId = null;
        selectedSite = siteName;
        document.body.classList.add('trk-card-open');
        if (prev && units[prev]) refreshIcon(units[prev]);
        renderCard();
    }
    function closeCard() {
        const prev = selectedUnitId;
        selectedUnitId = null;
        selectedSite = null;
        document.body.classList.remove('trk-card-open');
        if (prev && units[prev]) refreshIcon(units[prev]);
        refreshOfflineVisibility();   // card closed: the offline unit hides again
        renderCard();
    }

    /* Street addresses (§2.1): resolved through the server's cached geocoder, cached again
       per ~110 m cell here so an open card costs at most one request per street. The card
       renders without waiting — an address is decoration, never a dependency. */
    const addrCache = {};      // "cellLat:cellLon" -> address string | null (null = known miss)
    const addrPending = {};

    function addrKey(u) {
        return Math.floor(u.lat * 1000) + ':' + Math.floor(u.lon * 1000);
    }

    function addressFor(u) {
        const key = addrKey(u);
        if (key in addrCache) return addrCache[key];
        if (!addrPending[key]) {
            addrPending[key] = true;
            fetch(`/api/tracking/address?lat=${u.lat}&lon=${u.lon}`, { credentials: 'same-origin' })
                .then(r => r.ok ? r.json() : { address: null })
                .then(b => { addrCache[key] = b.address || null; })
                .catch(() => { addrCache[key] = null; })
                .finally(() => {
                    delete addrPending[key];
                    if (selectedUnitId === u.unitId) renderCard();   // repaint once it arrives
                });
        }
        return undefined;      // unknown yet — distinct from a known miss
    }

    /* ================= security intelligence (Phase 5) ================= */

    /* Alert feed: the exceptions surface, so nobody has to stare at the map all day.
       Every rule below runs on data the poll already carries — nothing is invented.
       (Route-DELAY alerts are deliberately absent: planned routes carry no expected
       times, and a made-up threshold would cry wolf. Documented, not faked.) */
    const alerts = [];             // {t, level: 'info'|'warn'|'alarm', msg, unitId}
    let alertsUnseen = 0;
    let alertPanelOpen = false;

    /* Site arrivals are DIFFERENT from the transient alerts above: they come from the
       server's TrackingSiteVisit record, so they survive a refresh, are identical on every
       operator's screen, and include arrivals that happened while no browser was open.
       The transient alerts are this browser's observations; the arrivals are the record. */
    let serverArrivals = [];       // newest first, straight from /api/tracking/arrivals
    let arrivalsUnseen = 0;
    /* Seen-tracking is by EVENT TIME, not row id: one visit produces an "entered" line and
       later a "left" line on the same row — an id watermark would swallow the departure. */
    const ARR_SEEN_KEY = 'trkArrSeenTs';
    function arrSeenTs() { try { return Number(localStorage.getItem(ARR_SEEN_KEY)) || 0; } catch { return 0; } }
    function setArrSeenTs(ts) { try { localStorage.setItem(ARR_SEEN_KEY, String(ts)); } catch { /* private mode */ } }

    /* Server times defensively normalised: datetime2 round-trips without a zone marker,
       and new Date() would silently read that as LOCAL time. */
    function utcDate(v) {
        if (typeof v === 'string' && !/(Z|[+-]\d\d:?\d\d)$/.test(v)) return new Date(v + 'Z');
        return new Date(v);
    }

    function addAlert(level, msg, unitId) {
        const last = alerts[alerts.length - 1];
        if (last && last.msg === msg && Date.now() - last.t < 120000) return;   // burst dedupe
        alerts.push({ t: Date.now(), level, msg, unitId });
        while (alerts.length > 60) alerts.shift();
        alertsUnseen++;
        updateAlertBadge();
        if (alertPanelOpen) renderAlertPanel();
    }

    function updateAlertBadge() {
        const b = document.getElementById('trkBellBadge');
        if (b) {
            const unseen = alertsUnseen + arrivalsUnseen;
            b.textContent = unseen > 9 ? '9+' : String(unseen);
            b.style.display = unseen ? 'flex' : 'none';
        }
    }

    function alertPanelEl() {
        let el = document.getElementById('trkAlerts');
        if (!el) {
            el = document.createElement('div');
            el.id = 'trkAlerts';
            el.className = 'trk-alert-panel';
            document.body.appendChild(el);
        }
        return el;
    }

    function arrivalEvents(a) {
        /* One visit, up to two bell lines: the NFC site scan is "entered the site", the
           in-car dashboard scan is "left the site" — exactly the officer's own actions. */
        const who = esc(a.label || ('Unit ' + a.unitId));
        const guard = a.guardName ? ` · ${esc(a.guardName)}` : '';
        const how = a.source === 'Nfc' ? ' · tagged' : '';
        const events = [{
            t: utcDate(a.confirmedUtc).getTime(),
            level: 'info',
            unitId: a.unitId,
            msg: `📍 <b>${who}</b> entered <b>${esc(a.siteName)}</b>${guard}${how}`
        }];
        if (a.exitedUtc) {
            events.push({
                t: utcDate(a.exitedUtc).getTime(),
                level: 'info',
                unitId: a.unitId,
                msg: `🚗 <b>${who}</b> left <b>${esc(a.siteName)}</b>${guard} · after ${fmtMins(Math.max(1, a.minutesOnSite))}`
            });
        }
        return events;
    }

    function allArrivalEvents() { return serverArrivals.flatMap(arrivalEvents); }

    function toggleAlerts(show) {
        alertPanelOpen = show ?? !alertPanelOpen;
        if (alertPanelOpen) {
            alertsUnseen = 0;
            arrivalsUnseen = 0;
            const evs = allArrivalEvents();
            if (evs.length) setArrSeenTs(Math.max(arrSeenTs(), ...evs.map(e => e.t)));
            updateAlertBadge();
            renderAlertPanel();
        }
        alertPanelEl().classList.toggle('open', alertPanelOpen);
    }

    function renderAlertPanel() {
        const el = alertPanelEl();
        const merged = [...alerts, ...allArrivalEvents()].sort((x, y) => x.t - y.t);
        const rows = merged.reverse().map(a => `
            <div class="trk-alert-row ${a.level}" ${a.unitId && units[a.unitId] ? `data-trk-open="${a.unitId}"` : ''}>
              <span class="t">${new Date(a.t).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</span>
              <span class="m">${a.msg}</span>
            </div>`).join('');
        el.innerHTML = `
            <div class="trk-alert-head"><b>⚠ ATTENTION (${merged.length})</b>
              <button class="trk-card-close" data-trk-alerts-close="1" aria-label="Close">×</button></div>
            <div class="trk-alert-body">${rows || '<div class="trk-alert-empty">Nothing needs attention. 🎉</div>'}</div>`;
    }

    /* The arrivals poll. 30 s is plenty: the dwell window means an arrival is already
       minutes old by the time it is confirmable, and the record is server-side either way. */
    async function pollArrivals() {
        try {
            const res = await fetch('/api/tracking/arrivals', { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            const body = await res.json();
            serverArrivals = body.arrivals || [];
            const seen = arrSeenTs();
            const fresh = allArrivalEvents().filter(e => e.t > seen);
            if (alertPanelOpen) {
                /* Panel is open: the operator is looking at it — new rows appear in place
                   and count as seen. */
                if (fresh.length) setArrSeenTs(Math.max(seen, ...fresh.map(e => e.t)));
                renderAlertPanel();
            } else {
                arrivalsUnseen = fresh.length;
                updateAlertBadge();
            }
        } catch {
            /* keep the last list; the live poll's health pill covers outages */
        } finally {
            setTimeout(pollArrivals, 30000);
        }
    }

    /* Planned vs actual (§5.2): the wand-scan route data the base map already loads,
       refreshed once a minute — no second data model. */
    let pcarPlans = {};            // guardId -> { planned:[{siteId,siteName}], visits:[...], patrolCarName }
    async function pollPlans() {
        try {
            const res = await fetch('/ControlRoomMap?handler=PcarRoutes', { credentials: 'same-origin' });
            if (res.ok) {
                const list = await res.json();
                const m = {};
                (list || []).forEach(r => { if (r && r.guardId != null) m[r.guardId] = r; });
                pcarPlans = m;
            }
        } catch { /* plan panel simply stays empty */ }
        finally { setTimeout(pollPlans, 60000); }
    }
    pollPlans();

    function planHtml(u) {
        const plan = u.kind !== 'guard' && u.guardId ? pcarPlans[u.guardId] : null;
        if (!plan || !plan.planned || !plan.planned.length) return '';
        const visitedIds = new Set((plan.visits || []).map(v => v.siteId));
        const lastVisit = (plan.visits || [])[plan.visits.length - 1];
        const currentIdx = plan.planned.findIndex(p => lastVisit && p.siteId === lastVisit.siteId);
        const rows = plan.planned.map((p, i) => {
            let cls = 'todo', mark = '·';
            if (visitedIds.has(p.siteId)) { cls = 'done'; mark = '✓'; }
            else if (currentIdx >= 0 && i < currentIdx) { cls = 'missed'; mark = '✗'; }
            const cur = lastVisit && p.siteId === lastVisit.siteId ? ' cur' : '';
            return `<div class="trk-plan-row ${cls}${cur}"><span class="mk">${mark}</span>${esc(p.siteName || ('Site ' + p.siteId))}${cls === 'missed' ? '<span class="miss">MISSED</span>' : ''}</div>`;
        });
        const extras = (plan.visits || []).filter(v => !plan.planned.some(p => p.siteId === v.siteId))
            .map(v => `<div class="trk-plan-row extra"><span class="mk">+</span>${esc(v.siteName)}<span class="unexp">UNEXPECTED</span></div>`);
        const done = plan.planned.filter(p => visitedIds.has(p.siteId)).length;
        return `<div class="trk-card-section">PATROL PLAN · ${done}/${plan.planned.length} VISITED</div>
                <div class="trk-plan">${rows.join('')}${extras.join('')}</div>`;
    }

    /* Patrol performance (§5.3): re-read from the existing TrackSegments roll-ups —
       segments close with their sessions, so an in-progress patrol shows what has
       already been rolled up and says so. */
    const perfCache = {};          // unitId -> { t, html }
    function perfFor(u) {
        const hit = perfCache[u.unitId];
        if (hit && Date.now() - hit.t < 60000) return hit.html;
        if (hit && hit.pending) return hit.html || '';
        perfCache[u.unitId] = { t: Date.now(), html: hit ? hit.html : '', pending: true };
        const from = new Date(); from.setHours(0, 0, 0, 0);
        fetch(`/api/tracking/segments?unitId=${u.unitId}&fromUtc=${from.toISOString()}&toUtc=${new Date().toISOString()}`,
            { credentials: 'same-origin' })
            .then(r => r.ok ? r.json() : [])
            .then(segments => {
                let html = '';
                if (segments && segments.length) {
                    const km = segments.reduce((s, x) => s + (x.distanceM || 0), 0) / 1000;
                    const sec = segments.reduce((s, x) => s + (x.durationSec || 0), 0);
                    const scans = segments.reduce((s, x) => s + (x.anchorScanCount || 0), 0);
                    const maxSpeed = Math.max(0, ...segments.map(x => x.maxSpeedKph || 0));
                    html = `<div class="trk-card-section">TODAY (COMPLETED PATROLS)</div>
                        <div class="trk-row">📏 ${km.toFixed(1)} km · ⏱ ${fmtMins(sec / 60)} · 🔝 ${maxSpeed} km/h${scans ? ` · ✓ ${scans} scans` : ''}</div>`;
                }
                perfCache[u.unitId] = { t: Date.now(), html };
                if (selectedUnitId === u.unitId) renderCard();
            })
            .catch(() => { perfCache[u.unitId] = { t: Date.now(), html: '' }; });
        return perfCache[u.unitId].html || '';
    }

    /* Duress intelligence (§5.4): who is closest, right now, with one-tap pivot. */
    function respondersHtml(u) {
        if (u.mode !== 4) return '';
        const nearest = Object.values(units).map(e => e.data)
            .filter(o => o.unitId !== u.unitId && o.ageSeconds <= HOLLOW_S)
            .map(o => ({ o, km: haversineKm(Number(u.lat), Number(u.lon), Number(o.lat), Number(o.lon)) }))
            .sort((a, b) => a.km - b.km)
            .slice(0, 3);
        if (!nearest.length) return '';
        return `<div class="trk-card-section">NEAREST RESPONDERS</div>` + nearest.map(({ o, km }) => `
            <div class="trk-search-row" data-trk-open="${o.unitId}">
              <span class="g">${o.kind !== 'guard' ? '🚓' : '👮'}</span>
              <span class="m"><b>${esc(unitLabel(o))}</b><span>${km < 1 ? Math.round(km * 1000) + ' m' : km.toFixed(1) + ' km'} away</span></span>
              <span class="trk-mode-chip trk-transit">GO ›</span>
            </div>`).join('');
    }

    const liveRequests = {};   // unitId -> epoch ms of an unacknowledged "Track Live" click

    function liveButtonHtml(u) {
        /* Never claim a state the device has not confirmed (§11.3 rule 5):
           requested-but-unacked shows as "requested…", not as LIVE. */
        if (u.mode === 4) return '';                        // duress owns the unit
        if (u.mode === 3)
            return `<button class="trk-btn trk-btn-stop" data-trk-stop="${u.unitId}">⏹ Stop Live</button>`;
        if (liveRequests[u.unitId] && Date.now() - liveRequests[u.unitId] < 90000)
            return `<span class="trk-pending">◉ Live requested…</span>`;
        return `<button class="trk-btn" data-trk-live="${u.unitId}">◉ Track Live</button>`;
    }

    /* The docked asset card: everything the popup used to say, without covering the
       map. Right panel on desktop, bottom sheet on phones (CSS decides). */
    function renderSiteCard() {
        const el = cardEl();
        const here = Object.values(units).map(e => e.data).filter(u => u.currentSite === selectedSite);
        const cars = here.filter(u => u.kind !== 'guard');
        const guards = here.filter(u => u.kind === 'guard');
        const row = u => {
            const mode = MODE[u.mode] || MODE[1];
            return `<div class="trk-search-row" data-trk-open="${u.unitId}">
                      <span class="g">${u.kind !== 'guard' ? '🚓' : `<span class="trk-avatar trk-avatar-sm" style="border-color:${mode.color}">${esc(initialsOf(u.guardName))}</span>`}</span>
                      <span class="m"><b>${esc(unitLabel(u))}</b><span>${statusLine(u)}</span></span>
                      <span class="trk-mode-chip ${mode.cls}">${mode.label}</span>
                    </div>`;
        };
        el.classList.add('open');
        el.innerHTML = `
            <div class="trk-card-head">
              <span class="trk-card-glyph" style="font-size:22px">🏢</span>
              <span class="trk-card-title"><b>${esc(selectedSite)}</b><span>${here.length ? here.length + ' tracked here now' : 'nobody tracked here right now'}</span></span>
              <button class="trk-card-close" data-trk-card-close="1" aria-label="Close">×</button>
            </div>
            <div class="trk-card-body">
              ${cars.length ? `<div class="trk-card-section">PATROL CARS (${cars.length})</div>` + cars.map(row).join('') : ''}
              ${guards.length ? `<div class="trk-card-section">GUARDS (${guards.length})</div>` + guards.map(row).join('') : ''}
              ${!here.length ? '<div class="trk-row dim">Assets appear here while their NFC scans place them at this site.</div>' : ''}
            </div>`;
    }

    /* #153 Part 2: with a hundred Muhammads on the books a truncated first name
       identifies nobody. The card wears the guard's ID the way the guard wears the
       physical one — full name and licence number always in view on a badge strip,
       contact details one tap behind it. (The HR pin is an HR credential, not an
       identity: it never reaches this payload.) */
    let guardIdOpen = false;

    /* The phone's platform beside its app build: Android robot or Apple logo, so the
       control room sees at a glance which store build the guard is running. */
    const PLATFORM_ICONS = {
        android: '<svg class="trk-os-icon" viewBox="0 0 24 24" width="13" height="13" fill="#3DDC84" aria-label="Android" role="img"><title>Android</title><path d="M6 18c0 .55.45 1 1 1h1v3.5c0 .83.67 1.5 1.5 1.5s1.5-.67 1.5-1.5V19h2v3.5c0 .83.67 1.5 1.5 1.5s1.5-.67 1.5-1.5V19h1c.55 0 1-.45 1-1V8H6v10zM3.5 8C2.67 8 2 8.67 2 9.5v7c0 .83.67 1.5 1.5 1.5S5 17.33 5 16.5v-7C5 8.67 4.33 8 3.5 8zm17 0c-.83 0-1.5.67-1.5 1.5v7c0 .83.67 1.5 1.5 1.5s1.5-.67 1.5-1.5v-7c0-.83-.67-1.5-1.5-1.5zm-4.97-5.84l1.3-1.3c.2-.2.2-.51 0-.71-.2-.2-.51-.2-.71 0l-1.48 1.48C13.85 1.23 12.95 1 12 1c-.96 0-1.86.23-2.66.63L7.85.15c-.2-.2-.51-.2-.71 0-.2.2-.2.51 0 .71l1.31 1.31C6.97 3.26 6 5.01 6 7h12c0-1.99-.97-3.75-2.47-4.84zM10 5H9V4h1v1zm5 0h-1V4h1v1z"/></svg>',
        ios: '<svg class="trk-os-icon" viewBox="0 0 24 24" width="13" height="13" fill="currentColor" aria-label="iOS" role="img"><title>iOS</title><path d="M12.152 6.896c-.948 0-2.415-1.078-3.96-1.04-2.04.027-3.91 1.183-4.961 3.014-2.117 3.675-.546 9.103 1.519 12.09 1.013 1.454 2.208 3.09 3.792 3.039 1.52-.065 2.09-.987 3.935-.987 1.831 0 2.35.987 3.96.948 1.637-.026 2.676-1.48 3.676-2.948 1.156-1.688 1.636-3.325 1.662-3.415-.039-.013-3.182-1.221-3.22-4.857-.026-3.04 2.48-4.494 2.597-4.559-1.429-2.09-3.623-2.324-4.39-2.376-2-.156-3.675 1.09-4.61 1.09zM15.53 3.83c.843-1.012 1.4-2.427 1.245-3.83-1.207.052-2.662.805-3.532 1.818-.78.896-1.454 2.338-1.273 3.714 1.338.104 2.715-.688 3.559-1.701"/></svg>'
    };

    /* Icon for the reporting phone's platform; falls back to 📱 when unknown. */
    function platformIcon(platform) {
        const p = String(platform || '').toLowerCase();
        if (p.includes('android')) return PLATFORM_ICONS.android;
        if (p.includes('ios') || p.includes('iphone') || p.includes('ipad') || p.includes('apple')) return PLATFORM_ICONS.ios;
        return '📱';
    }

    function guardIdHtml(u, isCar) {
        if (!u.guardName && !u.guardLicense) return '';
        /* The licence number is the identity: it renders whole, on one line, never
           split (v2.76 field feedback — no state chip crowding it off the badge). */
        const licence = u.guardLicense
            ? `<span class="trk-idbadge-licno">${esc(u.guardLicense)}</span>`
            : '<span class="dim">no licence on file</span>';
        const tel = u.guardMobile ? String(u.guardMobile).replace(/[^+\d]/g, '') : null;
        const missing = what => `<span class="dim">no ${what} on file</span>`;
        /* A guard card's head already headlines the full name (wrapped, never clipped);
           a car card headlines the callsign, so the badge names its officer. */
        const officer = isCar && u.guardName
            ? `<span class="trk-idbadge-name">${esc(u.guardName)}</span>` : '';
        const appVer = u.guardAppVersion
            ? `<span class="trk-id-state">${platformIcon(u.guardAppPlatform)} v${esc(u.guardAppVersion)}</span>` : '';
        return `
            <div class="trk-idbadge">
              <div class="trk-idbadge-main">
                ${officer}
                <span class="trk-idbadge-lic">🆔 ${licence} ${appVer}</span>
              </div>
              <button class="trk-idbadge-more" data-trk-guardid="1" aria-expanded="${guardIdOpen}">${guardIdOpen ? 'Hide ▴' : 'Contact ▾'}</button>
            </div>
            ${guardIdOpen ? `
              <div class="trk-row trk-id-row">📞 ${tel ? `<a class="trk-idlink" href="tel:${esc(tel)}">${esc(u.guardMobile)}</a>` : missing('mobile')}</div>
              <div class="trk-row trk-id-row">✉ ${u.guardEmail ? `<a class="trk-idlink" href="mailto:${esc(u.guardEmail)}">${esc(u.guardEmail)}</a>` : missing('email')}</div>` : ''}`;
    }

    /* Copy button on the guard card: the guard's details as plain text, one per line, so
       nobody has to select them by hand. The contact details are copied even while they
       are folded away on the card; a detail that is not on file is left out. */
    const COPY_ICON = '<svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor" aria-hidden="true"><path d="M14 2H6c-1.1 0-2 .9-2 2v16c0 1.1.9 2 2 2h12c1.1 0 2-.9 2-2V8l-6-6zm2 16H8v-2h8v2zm0-4H8v-2h8v2zm-3-5V3.5L18.5 9H13z"/></svg>';
    const COPIED_ICON = '<svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor" aria-hidden="true"><path d="M9 16.2 4.8 12l-1.4 1.4L9 19 21 7l-1.4-1.4z"/></svg>';
    let copiedUnitId = null;   // shows the tick for a moment; kept here so it survives card re-renders

    function guardCopyText(u) {
        const addr = addressFor(u);
        const location = addr || u.currentSite
            || (addr === null ? `${Number(u.lat).toFixed(5)}, ${Number(u.lon).toFixed(5)}` : '');
        return [
            u.guardName ? initialsOf(u.guardName) : '',
            u.guardName || `Guard ${u.guardId || u.unitId}`,
            u.guardLicense,
            u.guardAppVersion ? `v${u.guardAppVersion}` : '',
            u.guardMobile,
            u.guardEmail ? `✉\n${u.guardEmail}` : '',
            location
        ].map(v => String(v || '').trim()).filter(Boolean).join('\n');
    }

    async function copyText(text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch {
            /* No clipboard API (plain http) or it was refused: use the older way. */
            const ta = document.createElement('textarea');
            ta.value = text;
            ta.style.cssText = 'position:fixed;top:0;left:0;opacity:0;';
            document.body.appendChild(ta);
            ta.select();
            let ok = false;
            try { ok = document.execCommand('copy'); } catch { /* reported by the caller */ }
            ta.remove();
            return ok;
        }
    }

    async function copyGuardDetails(unitId) {
        const entry = units[unitId];
        if (!entry) return;
        if (!await copyText(guardCopyText(entry.data))) {
            notice('Copy failed — the browser blocked access to the clipboard.', 'alarm');
            return;
        }
        copiedUnitId = unitId;
        renderCard();
        setTimeout(() => {
            if (copiedUnitId === unitId) { copiedUnitId = null; renderCard(); }
        }, 2000);
    }

    function copyButtonHtml(u) {
        const copied = copiedUnitId === u.unitId;
        const label = copied ? 'Copied' : 'Copy guard details';
        return `<button class="trk-copy${copied ? ' copied' : ''}" data-trk-copy="${u.unitId}" title="${label}" aria-label="${label}">${copied ? COPIED_ICON : COPY_ICON}</button>`;
    }

    function renderCard() {
        if (selectedSite) { renderSiteCard(); return; }
        const el = cardEl();
        const entry = selectedUnitId && units[selectedUnitId];
        if (!entry) {
            el.classList.remove('open');
            return;
        }
        const u = entry.data;
        const mode = MODE[u.mode] || MODE[1];
        const isCar = u.kind !== 'guard';
        /* Same rule as unitLabel: callsign headlines, the car itself moves to the
           subtitle — the card must answer to the same name as its marker. */
        const title = isCar
            ? (u.callsign || u.patrolCar || `Unit ${u.unitId}`)
            : (u.guardName || `Guard ${u.guardId || u.unitId}`);
        /* Derived speed is approximate and says so; measured speed is plain. */
        const speed = u.speedKph == null ? '—' : `${u.speedDerived ? '~' : ''}${u.speedKph} km/h`;
        const dir = u.headingDeg == null ? '' : ` <span class="dim">${compass(u.headingDeg)} ↗</span>`;
        /* Location line: street address → site name (statusLine) → coordinates. */
        const addr = addressFor(u);
        const locationRow = addr
            ? `<div class="trk-row">📍 ${esc(addr)}</div>`
            : (addr === null && !u.currentSite
                ? `<div class="trk-row dim">📍 ${Number(u.lat).toFixed(5)}, ${Number(u.lon).toFixed(5)}</div>`
                : '');
        const sessionSince = u.sessionStartedUtc
            ? utcDate(u.sessionStartedUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }) : null;
        const following = follow.unitId === u.unitId;

        el.classList.add('open');
        el.innerHTML = `
            <div class="trk-card-head">
              <span class="trk-card-glyph">${isCar ? carSvg(mode.color) : `<div class="trk-avatar trk-avatar-lg" style="border-color:${mode.color}">${esc(initialsOf(u.guardName))}</div>`}</span>
              <span class="trk-card-title">
                <b${isCar ? '' : ' class="trk-title-wrap"'}>${esc(title)}</b>
                <span>${u.callsign && u.patrolCar ? esc(u.patrolCar) + ' · ' : ''}${isCar ? 'Patrol Car' : 'Guard'}</span>
              </span>
              <span class="trk-mode-chip ${mode.cls}">${mode.label}</span>
              <button class="trk-card-close" data-trk-card-close="1" aria-label="Close">×</button>
            </div>
            <div class="trk-card-body">
              ${guardIdHtml(u, isCar)}
              <div class="trk-row trk-row-state">${statusLine(u)}</div>
              ${entry.approxAccM != null ? `<div class="trk-row trk-row-approx">🟡 Approximate location — GPS confidence ±${entry.approxAccM}m · marker holds the last trusted position</div>` : ''}
              ${locationRow}
              ${u.currentSite ? `<button class="trk-sitelink" data-trk-site="${esc(u.currentSite)}">🏢 ${esc(u.currentSite)} — who's here ›</button>` : ''}
              <div class="trk-row">🚀 ${speed}${dir} &nbsp; ${u.accuracyM == null ? '' : `±${u.accuracyM}m`} ${u.batteryPct == null ? '' : `&nbsp; 🔋${u.batteryPct}%`}</div>
              <div class="trk-row dim">Fix ${fmtAge(u.ageSeconds)} ago${sessionSince ? ` · on shift since ${sessionSince}` : ''}</div>
              ${respondersHtml(u)}
              ${planHtml(u)}
              ${perfFor(u)}
            </div>
            <div class="trk-card-actions">
              <button class="trk-btn ${following ? 'trk-btn-on' : ''}" data-trk-follow="${u.unitId}">${following ? '◉ FOLLOWING' : '◉ FOLLOW'}</button>
              <button class="trk-btn trk-btn-replay" data-trk-replay="${u.unitId}">▶ Replay</button>
              ${liveButtonHtml(u)}
              <button class="trk-btn" data-trk-ping="${u.unitId}" title="Ask the phone for a fresh position right now">📳 Ping</button>
              <button class="trk-btn" data-trk-msg="${u.unitId}" title="Send a text message to this unit's phone">✉ Message</button>
              ${isCar ? '' : copyButtonHtml(u)}
            </div>`;
    }

    /* ================= search: find any tracked asset instantly ================= */

    function searchOverlay() {
        let el = document.getElementById('trkSearch');
        if (!el) {
            el = document.createElement('div');
            el.id = 'trkSearch';
            el.className = 'trk-search';
            el.innerHTML = `
                <div class="trk-search-box">
                  <input id="trkSearchInput" type="search" placeholder="Find patrol car, callsign or guard…"
                         autocomplete="off" enterkeyhint="search">
                  <button class="trk-search-close" data-trk-search-close="1" aria-label="Close">×</button>
                </div>
                <div id="trkSearchResults" class="trk-search-results"></div>`;
            document.body.appendChild(el);
            document.getElementById('trkSearchInput').addEventListener('input', renderSearchResults);
            document.getElementById('trkSearchInput').addEventListener('keydown', e => {
                if (e.key === 'Escape') toggleSearch(false);
                if (e.key === 'Enter') {
                    const first = document.querySelector('#trkSearchResults [data-trk-open]');
                    if (first) first.click();
                }
            });
        }
        return el;
    }

    function toggleSearch(show) {
        const el = searchOverlay();
        el.classList.toggle('open', show);
        if (show) {
            document.getElementById('trkSearchInput').value = '';
            renderSearchResults();
            setTimeout(() => document.getElementById('trkSearchInput').focus(), 50);
        }
    }

    function searchRow(u) {
        const mode = MODE[u.mode] || MODE[1];
        const isCar = u.kind !== 'guard';
        const online = u.ageSeconds <= HOLLOW_S;
        /* #153 field feedback: the row must IDENTIFY the person — full name (clipped by
           CSS, never spilling out of the panel), licence, and the app build the phone
           reported. A car keeps its callsign as the title; its officer identifies below. */
        const title = isCar ? unitLabel(u) : (u.guardName || unitLabel(u));
        const idBits = [];
        if (u.guardLicense) idBits.push('🆔 ' + esc(u.guardLicense));
        if (u.guardAppVersion) idBits.push(platformIcon(u.guardAppPlatform) + ' v' + esc(u.guardAppVersion));
        const idText = idBits.length ? ' · ' + idBits.join(' · ') : '';
        return `<div class="trk-search-row" data-trk-open="${u.unitId}">
                  <span class="g">${isCar ? '🚓' : `<span class="trk-avatar trk-avatar-sm" style="border-color:${mode.color}">${esc(initialsOf(u.guardName))}</span>`}</span>
                  <span class="m"><b>${esc(title)}</b><span>${esc(isCar ? (u.guardName || 'Patrol car') : 'Guard')}${idText}${u.currentSite ? ' · ' + esc(u.currentSite) : ''} · ${online ? '' : 'offline '}${fmtAge(u.ageSeconds)} ago</span></span>
                  <span class="trk-mode-chip ${mode.cls}">${mode.label}</span>
                </div>`;
    }

    function renderSearchResults() {
        const q = (document.getElementById('trkSearchInput').value || '').trim().toLowerCase();
        const all = Object.values(units).map(e => e.data);
        const box = document.getElementById('trkSearchResults');

        if (!q) {
            /* Roster mode (the 📱 counter opens here): the WHOLE picture, grouped and
               unabridged — online first (cars before guards, freshest first), then
               whatever is offline. This list is where offline-hidden units stay findable. */
            if (!all.length) {
                box.innerHTML = '<div class="trk-search-empty">No units are tracking right now.</div>';
                return;
            }
            const bySeen = (a, b) => (a.kind !== 'guard' ? 0 : 1) - (b.kind !== 'guard' ? 0 : 1)
                || a.ageSeconds - b.ageSeconds;
            const online = all.filter(u => u.ageSeconds <= HOLLOW_S).sort(bySeen);
            const offline = all.filter(u => u.ageSeconds > HOLLOW_S).sort(bySeen);
            const cars = online.filter(u => u.kind !== 'guard').length;
            box.innerHTML =
                `<div class="trk-search-sect">🟢 ONLINE (${online.length})${online.length ? ` · 🚓 ${cars} · 👮 ${online.length - cars}` : ''}</div>` +
                (online.length ? online.map(searchRow).join('')
                               : '<div class="trk-search-empty">Nobody is online right now.</div>') +
                (offline.length
                    ? `<div class="trk-search-sect">⚪ OFFLINE (${offline.length})</div>` + offline.map(searchRow).join('')
                    : '');
            return;
        }

        const list = all
            .filter(u => [unitLabel(u), u.callsign, u.patrolCar, u.guardName, u.currentSite,
                          u.guardLicense, u.guardAppVersion, initialsOf(u.guardName)]
                .some(v => v && String(v).toLowerCase().includes(q)))
            .sort((a, b) => (b.mode - a.mode) || String(unitLabel(a)).localeCompare(String(unitLabel(b))))
            .slice(0, 12);
        if (!list.length) {
            box.innerHTML = '<div class="trk-search-empty">No tracked asset matches.</div>';
            return;
        }
        box.innerHTML = list.map(searchRow).join('');
    }

    /* ================= compose: operator text to a phone (✉) =================
       Additive layer over the FCM message endpoints. One unit from its asset card, or
       every online unit (all / cars / guards) from the ✉ map control. The counts shown
       are this browser's view; the SERVER re-resolves who is online at send time. */

    const compose = { unitId: null, kind: 'all' };

    function onlineUnitData() {
        return Object.values(units).map(e => e.data).filter(u => u.ageSeconds <= HOLLOW_S);
    }

    function composeOverlay() {
        let el = document.getElementById('trkMsg');
        if (!el) {
            el = document.createElement('div');
            el.id = 'trkMsg';
            el.className = 'trk-msg';
            el.innerHTML = `
                <div class="trk-msg-box">
                  <div class="trk-msg-head">
                    <b id="trkMsgTarget">✉ Message</b>
                    <button class="trk-msg-close" data-trk-msg-close="1" aria-label="Close">×</button>
                  </div>
                  <div id="trkMsgScopes" class="trk-msg-scopes"></div>
                  <textarea id="trkMsgText" maxlength="240" rows="3"
                            placeholder="Type the message the officer's phone should show…"></textarea>
                  <div class="trk-msg-foot">
                    <span id="trkMsgCount" class="trk-msg-count">240</span>
                    <button id="trkMsgSend" class="trk-btn" disabled>✉ Send</button>
                  </div>
                </div>`;
            document.body.appendChild(el);
            const input = document.getElementById('trkMsgText');
            input.addEventListener('input', () => {
                document.getElementById('trkMsgCount').textContent = String(240 - input.value.length);
                document.getElementById('trkMsgSend').disabled = input.value.trim().length === 0;
            });
            input.addEventListener('keydown', e => { if (e.key === 'Escape') closeCompose(); });
        }
        return el;
    }

    function composeScopesHtml() {
        const online = onlineUnitData();
        const cars = online.filter(u => u.kind !== 'guard').length;
        const guards = online.length - cars;
        const btn = (kind, label, n) =>
            `<button class="trk-btn trk-msg-scope${compose.kind === kind ? ' trk-btn-on' : ''}" data-trk-msg-kind="${kind}">${label} (${n})</button>`;
        return btn('all', 'All online', online.length) + btn('car', '🚓 Cars', cars) + btn('guard', '👮 Guards', guards);
    }

    function openCompose(unitId) {
        const el = composeOverlay();
        compose.unitId = unitId ? Number(unitId) : null;
        const target = document.getElementById('trkMsgTarget');
        const scopes = document.getElementById('trkMsgScopes');
        if (compose.unitId) {
            const entry = units[compose.unitId];
            target.textContent = '✉ Message ' + (entry ? unitLabel(entry.data) : 'unit ' + compose.unitId);
            scopes.style.display = 'none';
            scopes.innerHTML = '';
        } else {
            target.textContent = '✉ Message online units';
            scopes.style.display = '';
            scopes.innerHTML = composeScopesHtml();
        }
        const input = document.getElementById('trkMsgText');
        input.value = '';
        document.getElementById('trkMsgCount').textContent = '240';
        document.getElementById('trkMsgSend').disabled = true;
        el.classList.add('open');
        setTimeout(() => input.focus(), 50);
    }

    function closeCompose() {
        const el = document.getElementById('trkMsg');
        if (el) el.classList.remove('open');
    }

    /* ================= zoom / map controls: fingers, not Ctrl+ ================= */

    /* Map modes (§2.4/2.5): Standard for daily work, Satellite for real-world context,
       Tactical Dark for the command-centre wall. Dark re-themes the WHOLE page by
       overriding the base map's CSS variables — one coherent product, not a dark map
       under light widgets. Persisted so a control room keeps its chosen look. */
    const MAP_MODES = ['standard', 'sat', 'dark'];
    const MODE_GLYPH = { standard: '🗺', sat: '🛰', dark: '🌙' };

    function applyMapMode(mode) {
        if (window.CRM.setBase) window.CRM.setBase(mode === 'standard' ? 'light' : mode === 'sat' ? 'sat' : 'dark');
        document.body.classList.toggle('trk-dark', mode === 'dark');
        try { localStorage.setItem('trkMapMode', mode); } catch { /* private mode */ }
        const btn = document.querySelector('[data-trk-ctl="mode"]');
        if (btn) btn.textContent = MODE_GLYPH[mode];
    }

    function currentMapMode() {
        try { return localStorage.getItem('trkMapMode') || 'standard'; } catch { return 'standard'; }
    }

    function buildControls() {
        const el = document.createElement('div');
        el.className = 'trk-controls';
        el.innerHTML = `
            <button data-trk-ctl="alerts" title="Attention feed" aria-label="Attention feed" style="position:relative">🔔<span id="trkBellBadge" class="trk-bellbadge" style="display:none">0</span></button>
            <button data-trk-ctl="search" title="Find a patrol car or guard" aria-label="Search">🔍</button>
            <button data-trk-ctl="replay" title="Replay recorded movement — a site, a guard, a car, or everything" aria-label="Replay">▶</button>
            <button data-trk-ctl="msg" title="Message online units" aria-label="Message online units">✉</button>
            <button data-trk-ctl="in" title="Zoom in" aria-label="Zoom in">+</button>
            <button data-trk-ctl="out" title="Zoom out" aria-label="Zoom out">−</button>
            <button data-trk-ctl="fit" title="Fit all tracked units" aria-label="Fit all">⛶</button>
            <button data-trk-ctl="mode" title="Map style: standard / satellite / tactical dark" aria-label="Map style">${MODE_GLYPH[currentMapMode()]}</button>`;
        document.body.appendChild(el);
        el.addEventListener('click', ev => {
            const b = ev.target.closest('[data-trk-ctl]');
            if (!b) return;
            const what = b.getAttribute('data-trk-ctl');
            if (what === 'in') map.zoomIn();
            else if (what === 'out') map.zoomOut();
            else if (what === 'search') toggleSearch(true);
            else if (what === 'replay') openReplayMenu();
            else if (what === 'msg') openCompose(null);
            else if (what === 'alerts') toggleAlerts();
            else if (what === 'mode') {
                const next = MAP_MODES[(MAP_MODES.indexOf(currentMapMode()) + 1) % MAP_MODES.length];
                applyMapMode(next);
            }
            else if (what === 'fit') {
                const pts = Object.values(units).map(e => e.marker.getLatLng());
                if (pts.length) map.flyToBounds(L.latLngBounds(pts).pad(0.3), { duration: 1 });
            }
        });
        if (currentMapMode() !== 'standard') applyMapMode(currentMapMode());
    }

    /* ================= notices (session takeover etc.) ================= */

    function notice(msg, level) {
        let box = document.getElementById('trkNotices');
        if (!box) {
            box = document.createElement('div');
            box.id = 'trkNotices';
            box.className = 'trk-notices';
            document.body.appendChild(box);
        }
        const n = document.createElement('div');
        n.className = 'trk-notice' + (level === 'alarm' ? ' alarm' : '');
        n.innerHTML = msg;
        box.appendChild(n);
        while (box.children.length > 4) box.removeChild(box.firstChild);
        setTimeout(() => { n.style.opacity = '0'; setTimeout(() => n.remove(), 500); },
            level === 'alarm' ? 15000 : 8000);
    }

    /* ================= replay (Phase 3: professional playback) =================
       Live and replay share the map; replay plays ONE SESSION's audited trail — a window
       holding several sessions offers a picker, and two officers' journeys are never merged
       into one line (the Cochin↔Poonjar rule). The route colours in with TIME as the ghost
       drives it: early = cool blue, late = warm red, un-driven = faint dashes — an
       out-and-back on one road reads unambiguously. */
    const REPLAY_BUCKETS = 14;
    const replay = {
        active: false, playing: false, unitId: null, session: null,
        points: [], stops: [], events: [], idx: 0, speed: 4, timer: null,
        ghost: null, ghostSprite: null, baseLine: null, buckets: [], bucketEnd: [],
        marks: [], truncated: false
    };

    function bucketColor(i) {
        /* hue 210 (blue) → 10 (red) across the session. Colour IS the time axis. */
        return `hsl(${Math.round(210 - 200 * i / Math.max(1, REPLAY_BUCKETS - 1))} 85% 45%)`;
    }
    /* Both through utcDate: p.utc arrives WITHOUT a zone marker, and a raw new Date()
       shows UTC digits on the wall clock — the replay said 02:21 in a room whose clock
       said 12:21 (field report, 18 Aug). Operators read local time, so we render local. */
    function hm(v) { return v ? utcDate(v).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }) : '—'; }
    function dayOf(v) { return v ? utcDate(v).toLocaleDateString([], { day: '2-digit', month: 'short', year: 'numeric' }) : ''; }

    function replayBarHtml(label, s) {
        const t0 = replay.points[0].utc, t1 = replay.points[replay.points.length - 1].utc;
        return `<div class="trk-replay-bar" id="trkReplayBar">
            <div class="trk-replay-head">
              <b>REPLAY · ${esc(label)} · ${dayOf(t0)}${s.guardName ? ' · ' + esc(s.guardName) : ''}</b>
              ${replay.truncated ? '<span class="trk-replay-trunc">⚠ window truncated at 5000 points — oldest not shown</span>' : ''}
              ${replay.hiddenCount ? `<span class="trk-replay-trunc">◌ ${replay.hiddenCount} low-confidence fixes kept in audit, not drawn</span>` : ''}
              ${lastPick && lastPick.rows.length > 1 ? '<button id="trkReplaySessions" title="Choose another session from this selection" aria-label="Choose another session">☰</button>' : ''}
              <button id="trkReplayLive" class="trk-btn">⟳ LIVE</button>
              <button id="trkReplayClose" title="Exit replay" aria-label="Exit replay">✕</button>
            </div>
            <div class="trk-replay-main">
              <button data-trk-rctl="prev" title="Previous event" aria-label="Previous event">⏮</button>
              <button data-trk-rctl="play" id="trkReplayPlay" title="Play / pause" aria-label="Play or pause">⏸</button>
              <button data-trk-rctl="next" title="Next event" aria-label="Next event">⏭</button>
              <span class="trk-replay-speeds">
                <button data-trk-rspeed="1">1×</button><button data-trk-rspeed="2">2×</button>
                <button data-trk-rspeed="4" class="on">4×</button><button data-trk-rspeed="16">16×</button>
              </span>
              <span class="trk-replay-time" id="trkReplayClock">—</span>
            </div>
            <div class="trk-replay-timeline">
              <span>${hm(t0)}</span>
              <input type="range" id="trkReplayPos" min="0" max="${replay.points.length - 1}" value="0" step="1" aria-label="Replay position">
              <span>${hm(t1)}</span>
            </div>
        </div>`;
    }

    function endReplay() {
        if (replay.timer) clearInterval(replay.timer);
        [replay.baseLine, replay.ghost, ...replay.buckets, ...replay.marks]
            .filter(Boolean).forEach(l => layer.removeLayer(l));
        ['trkReplayBar', 'trkSessionPick'].forEach(id => {
            const el = document.getElementById(id);
            if (el) el.remove();
        });
        Object.assign(replay, {
            active: false, playing: false, unitId: null, session: null,
            points: [], stops: [], events: [], idx: 0, timer: null, speed: 4,
            ghost: null, ghostSprite: null, baseLine: null, buckets: [], bucketEnd: [], marks: [],
            truncated: false
        });
    }

    /* Draw the frame for replay.idx: reveal every bucket the clock has passed, part-fill
       the current one, move+turn the ghost, sync clock and slider. Works for any idx, so
       scrubbing backwards is the same code path as playing forwards. */
    function renderProgress() {
        const pts = replay.points;
        const i = replay.idx;
        for (let b = 0; b < replay.buckets.length; b++) {
            const start = b === 0 ? 0 : replay.bucketEnd[b - 1];
            const end = Math.min(replay.bucketEnd[b], Math.max(start, i));
            replay.buckets[b].setLatLngs(i <= start ? [] : pts.slice(start, end + 1).map(p => [p.lat, p.lon]));
        }
        const p = pts[i];
        if (p) {
            replay.ghost.setLatLng([p.lat, p.lon]);
            if (replay.ghostSprite == null && replay.ghost._icon)
                replay.ghostSprite = replay.ghost._icon.querySelector('.trk-sprite');
            if (replay.ghostSprite && p.headingDeg != null)
                replay.ghostSprite.classList.toggle('trk-flip', facesLeft(p.headingDeg));
        }
        const pos = document.getElementById('trkReplayPos');
        const clock = document.getElementById('trkReplayClock');
        const play = document.getElementById('trkReplayPlay');
        if (pos) pos.value = i;
        if (clock && p) clock.textContent = `${dayOf(p.utc)} ${utcDate(p.utc).toLocaleTimeString()}`;
        if (play) play.textContent = replay.playing ? '⏸' : '▶';
    }

    function stopIcon(min) {
        return L.divIcon({
            className: '',
            html: `<div class="trk-stop-mark">⏸ ${fmtMins(min)}</div>`,
            iconSize: [58, 20], iconAnchor: [29, 10]
        });
    }

    function playSession(unitId, session, truncated) {
        /* Name the journey from the SESSION, not only the live table: a signed-off unit
           has no units[unitId] entry, and "Unit 1000418" is no name for Michael Sposato. */
        const label = units[unitId]
            ? unitLabel(units[unitId].data)
            : (session.callsign || session.guardName || session.patrolCar || ('Unit ' + unitId));
        /* #153 P7: the line is drawn through TRUSTED fixes only — the same rule as the
           live map, so replay and live never tell different stories about one journey.
           Untrusted fixes stay in the audit record; the bar says how many were held
           back, because a silent cut would read as "covered everything". */
        const trustedPts = (session.points || []).filter(isTrustedFix);
        const hiddenCount = (session.points || []).length - trustedPts.length;
        if (trustedPts.length < 2) {
            notice(`Every fix in this window is low-confidence GPS (${(session.points || []).length} kept in audit) — nothing trustworthy to draw.`, 'alarm');
            return;
        }
        endReplay();       // one replay at a time: a new session replaces the previous one
        replay.active = true;
        replay.playing = true;
        replay.unitId = unitId;
        replay.session = session;
        replay.points = trustedPts;
        replay.hiddenCount = hiddenCount;
        replay.stops = session.stops || [];
        replay.truncated = !!truncated;
        replay.idx = 0;

        const pts = trustedPts;
        const latlngs = pts.map(p => [p.lat, p.lon]);

        /* The whole journey, faint — what remains to be driven. */
        replay.baseLine = L.polyline(latlngs, { weight: 3, opacity: .35, color: '#94a3b8', dashArray: '4 8' }).addTo(layer);

        /* Time buckets: equal spans of the session, blue → red. Filled by renderProgress. */
        replay.buckets = [];
        replay.bucketEnd = [];
        const t0 = utcDate(pts[0].utc).getTime();
        const t1 = utcDate(pts[pts.length - 1].utc).getTime();
        const span = Math.max(1, t1 - t0);
        let cursor = 0;
        for (let b = 0; b < REPLAY_BUCKETS; b++) {
            const limit = t0 + span * (b + 1) / REPLAY_BUCKETS;
            while (cursor < pts.length - 1 && utcDate(pts[cursor].utc).getTime() <= limit) cursor++;
            replay.bucketEnd.push(cursor);
            replay.buckets.push(L.polyline([], { weight: 5, opacity: .9, color: bucketColor(b), lineJoin: 'round' }).addTo(layer));
        }

        /* Marks: start / end flags, verified NFC touches, stops, duress points. */
        replay.marks = [];
        const mark = m => { replay.marks.push(m.addTo(layer)); };
        mark(L.marker(latlngs[0], { icon: L.divIcon({ className: '', html: '<div class="trk-flag trk-flag-start">START</div>', iconSize: [46, 18], iconAnchor: [23, 9] }), zIndexOffset: 1500 }));
        mark(L.marker(latlngs[latlngs.length - 1], { icon: L.divIcon({ className: '', html: '<div class="trk-flag trk-flag-end">END</div>', iconSize: [40, 18], iconAnchor: [20, 9] }), zIndexOffset: 1500 }));
        /* Source values are TrackPointSource: 1 NfcAnchor · 2 Transit · 3 Live · 4 Duress.
           Live (3) is a sampling rate, not an event — painting it red buried a whole
           night's route under phantom "DURESS" dots (field test, 12 Aug). Only 4 is red. */
        pts.forEach(p => {
            if (p.source === 1)
                mark(L.circleMarker([p.lat, p.lon], { radius: 6, color: '#16a34a', fillColor: '#16a34a', fillOpacity: .9 })
                    .bindTooltip('✓ NFC ' + (p.tag || '') + ' · ' + hm(p.utc)));
            if (p.source === 4)
                mark(L.circleMarker([p.lat, p.lon], { radius: 8, color: '#dc2626', fillColor: '#dc2626', fillOpacity: .8 })
                    .bindTooltip('🚨 DURESS · ' + hm(p.utc)));
        });
        replay.stops.forEach(st => {
            mark(L.marker([st.lat, st.lon], { icon: stopIcon(st.durationMinutes), zIndexOffset: 1400 })
                .bindTooltip(`Stopped ${fmtMins(st.durationMinutes)} · ${hm(st.fromUtc)}–${hm(st.toUtc)}`));
        });

        /* Direction arrows on the faint remainder, every ~12th of the trail. */
        const step = Math.max(1, Math.floor(pts.length / 12));
        for (let i = step; i < pts.length; i += step) {
            const a = pts[i - 1], b = pts[i];
            const ang = Math.atan2(
                Math.sin(((b.lon - a.lon)) * Math.PI / 180) * Math.cos(b.lat * Math.PI / 180),
                Math.cos(a.lat * Math.PI / 180) * Math.sin(b.lat * Math.PI / 180)
                - Math.sin(a.lat * Math.PI / 180) * Math.cos(b.lat * Math.PI / 180) * Math.cos((b.lon - a.lon) * Math.PI / 180)
            ) * 180 / Math.PI;
            mark(L.marker([(Number(a.lat) + Number(b.lat)) / 2, (Number(a.lon) + Number(b.lon)) / 2], {
                icon: L.divIcon({ className: '', html: `<div class="trk-dir" style="transform:rotate(${Math.round(ang)}deg)">➤</div>`, iconSize: [14, 14], iconAnchor: [7, 7] }),
                interactive: false, keyboard: false
            }));
        }

        /* Events for ⏮ / ⏭: start, every stop, every NFC touch, every duress, end. */
        const eventIdx = new Set([0, pts.length - 1]);
        pts.forEach((p, i) => { if (p.source === 1 || p.source === 4) eventIdx.add(i); });
        replay.stops.forEach(st => {
            const t = utcDate(st.fromUtc).getTime();
            let best = 0, bestD = Infinity;
            pts.forEach((p, i) => {
                const d = Math.abs(utcDate(p.utc).getTime() - t);
                if (d < bestD) { bestD = d; best = i; }
            });
            eventIdx.add(best);
        });
        replay.events = [...eventIdx].sort((a, b) => a - b);

        /* The ghost wears the unit's own shape: a car replays as a car, a guard as their
           avatar — never a purple car walking through a house. Purple = "this is the
           recording", and the live marker underneath stays untouched.
           The shape is read from the SESSION, not from units[unitId]: a guard who has
           signed off has no live entry, so keying off the live table alone drew every
           past guard journey as a car (#153 field report, 28 Aug — a foot guard at Mercy
           Werribee replayed as a car driving through the hospital). A car names a callsign
           or a patrol car; anyone else we can name is a guard. */
        const liveEntry = units[unitId];
        const ghostGuardName = session.guardName || (liveEntry ? liveEntry.data.guardName : '') || '';
        const isCarGhost = !!(session.callsign || session.patrolCar)
            || (!!liveEntry && liveEntry.data.kind !== 'guard');
        const ghostHtml = !isCarGhost
            ? `<div class="trk-unit trk-replay-ghost"><div class="trk-avatar" style="background:#7c3aed">${esc(initialsOf(ghostGuardName))}</div></div>`
            : `<div class="trk-unit trk-kind-car trk-replay-ghost"><div class="trk-sprite">${carSvg('#7c3aed')}</div></div>`;
        replay.ghost = L.marker(latlngs[0], {
            icon: L.divIcon({ className: '', html: ghostHtml, iconSize: [56, 68], iconAnchor: [28, !isCarGhost ? 26 : 14] }),
            zIndexOffset: 2000
        }).addTo(layer);
        map.fitBounds(replay.baseLine.getBounds().pad(0.2));

        document.body.insertAdjacentHTML('beforeend', replayBarHtml(label, session));
        renderProgress();

        replay.timer = setInterval(() => {
            if (!replay.active || !replay.playing) return;
            replay.idx = Math.min(replay.idx + replay.speed, replay.points.length - 1);
            renderProgress();
            if (replay.idx >= replay.points.length - 1) { replay.playing = false; renderProgress(); }
        }, 250);
    }

    function sessionPicker(unitId, sessions, truncated) {
        const el = document.createElement('div');
        el.id = 'trkSessionPick';
        el.className = 'trk-session-pick';
        el.innerHTML = `<div class="head"><b>${sessions.length} sessions in this window</b><span>Each officer's journey replays separately</span></div>` +
            sessions.map((s, i) => `
                <div class="row" data-trk-session="${i}">
                  <b>${hm(s.startedUtc || s.points[0].utc)}–${hm(s.endedUtc || s.points[s.points.length - 1].utc)}</b>
                  <span>${esc(s.guardName || 'Unknown officer')}${s.callsign ? ' · ' + esc(s.callsign) : ''}</span>
                  <span class="n">${s.points.length} pts</span>
                </div>`).join('') +
            `<button class="trk-btn cancel" data-trk-session-cancel="1">Cancel</button>`;
        document.body.appendChild(el);
        el.addEventListener('click', ev => {
            if (ev.target.closest('[data-trk-session-cancel]')) { el.remove(); return; }
            const row = ev.target.closest('[data-trk-session]');
            if (!row) return;
            const s = sessions[Number(row.getAttribute('data-trk-session'))];
            el.remove();
            replay.truncated = !!truncated;
            playSession(unitId, s, truncated);
        });
    }

    /* ================= replay selection (#153 Part 11) =================
       Replay is anchored to WHAT the operator asks about — a site, a guard, a patrol
       car, or everything — never only to the unit that happened to be clicked ("Peter
       maybe was not on yesterday"). One light directory call (/replay/sessions) answers
       "who has recorded movement in this window"; the points still come from the audited
       per-unit history endpoint, and the playback engine below is untouched. */
    const rm = { win: null, preset: 'today', rows: null, loading: false, prefillUnitId: null, seq: 0, debounce: null };
    let lastPick = null;      // { rows, win } — powers the bar's ☰ session-switch button

    function rmPresetWindow(kind) {
        const now = new Date();
        if (kind === '8h') return { fromUtc: new Date(now.getTime() - 8 * 3600 * 1000), toUtc: now };
        if (kind === 'today') { const f = new Date(now); f.setHours(0, 0, 0, 0); return { fromUtc: f, toUtc: now }; }
        /* Yesterday via setDate, never fixed 24h maths: a DST transition makes a 23- or
           25-hour day, and an evidence window must not drop or double anyone's hour. */
        const t = new Date(now); t.setHours(0, 0, 0, 0);
        const f2 = new Date(t); f2.setDate(f2.getDate() - 1);
        return { fromUtc: f2, toUtc: t };   // yesterday
    }

    /* The operator's calendar date — toISOString() is the UTC date, which in Australia
       is YESTERDAY until mid-morning, locking "today" out of the date picker. */
    function rmLocalDate(d) {
        const p = n => String(n).padStart(2, '0');
        return d.getFullYear() + '-' + p(d.getMonth() + 1) + '-' + p(d.getDate());
    }
    function rmLocalTime(d) {
        const p = n => String(n).padStart(2, '0');
        return p(d.getHours()) + ':' + p(d.getMinutes());
    }

    function rmInputWindow() {
        const d = document.getElementById('trkRmDate').value;
        const f = document.getElementById('trkRmFrom').value || '00:00';
        const t = document.getElementById('trkRmTo').value || '23:59';
        if (!d) return null;
        const fromUtc = new Date(`${d}T${f}`);
        const toUtc = new Date(`${d}T${t}`);
        return toUtc > fromUtc ? { fromUtc, toUtc } : null;
    }

    /* Directory rows name units the same way the live map does: callsign first for
       cars, the person's name for guards. */
    function rmRowLabel(r) {
        return r.isPatrolCar
            ? (r.callsign || shortCar(r.patrolCar) || ('PC-' + r.unitId))
            : (r.guardName || ('G-' + (r.guardId || r.unitId)));
    }

    function rmClose() {
        const el = document.getElementById('trkReplayMenu');
        if (el) el.remove();
    }

    function openReplayMenu(prefill) {
        rmClose();
        rm.prefillUnitId = prefill && prefill.unitId ? Number(prefill.unitId) : null;
        rm.prefillSiteId = prefill && prefill.siteId ? Number(prefill.siteId) : null;
        /* A caller may bring its own window (the Insights drawer hands over what the
           operator was looking at) — accepted when it fits the replay engine's cap. */
        if (prefill && prefill.fromUtc && prefill.toUtc
            && (prefill.toUtc - prefill.fromUtc) > 0
            && (prefill.toUtc - prefill.fromUtc) <= 26 * 3600 * 1000) {
            rm.preset = null;
            rm.win = { fromUtc: new Date(prefill.fromUtc), toUtc: new Date(prefill.toUtc) };
        } else {
            rm.preset = 'today';
            rm.win = rmPresetWindow('today');
        }
        rm.rows = null;
        /* A card's ▶ lands here pre-aimed at its own unit; the rail's ▶ starts at Site —
           the ask that drove this popup ("show me the whole site's day"). */
        let type = 'site';
        if (prefill && ['site', 'guard', 'car', 'all'].includes(prefill.type))
            type = prefill.type;
        else if (rm.prefillUnitId && units[rm.prefillUnitId])
            type = units[rm.prefillUnitId].data.kind === 'guard' ? 'guard' : 'car';
        const today = rmLocalDate(new Date());
        /* The custom fields must SHOW the window that is active: a handed-over window
           (rm.preset null) fills them, so the form never contradicts the session list —
           and touching a field adjusts that window instead of silently replacing it. */
        const winDate = rm.preset ? today : rmLocalDate(rm.win.fromUtc);
        const winFrom = rm.preset ? '06:00' : rmLocalTime(rm.win.fromUtc);
        const winTo = rm.preset ? '18:00'
            : rmLocalDate(rm.win.toUtc) !== rmLocalDate(rm.win.fromUtc) ? '23:59'
            : rmLocalTime(rm.win.toUtc);
        const el = document.createElement('div');
        el.id = 'trkReplayMenu';
        el.className = 'trk-session-pick trk-replay-menu';
        el.innerHTML = `
            <div class="head trk-rm-head">
              <span class="t"><b>▶ Replay</b><span>Choose what to play back</span></span>
              <button class="trk-rm-close" data-trk-rm-close="1" aria-label="Close">×</button>
            </div>
            <div class="trk-rm-body">
              <label>Replay type
                <select id="trkRmType" aria-label="Replay type">
                  <option value="site">🏢 Site — everyone who worked it</option>
                  <option value="guard">👮 Guard</option>
                  <option value="car">🚓 Patrol car</option>
                  <option value="all">🌐 All activity</option>
                </select></label>
              <label id="trkRmWhoWrap"><span id="trkRmWhoLabel">Site</span>
                <select id="trkRmWho" aria-label="Replay target"></select></label>
              <div class="trk-rm-presets">
                <button data-trk-rm-preset="8h">Last 8 h</button>
                <button data-trk-rm-preset="today"${rm.preset === 'today' ? ' class="on"' : ''}>Today</button>
                <button data-trk-rm-preset="yesterday">Yesterday</button>
              </div>
              <div class="trk-win-custom">
                <input type="date" id="trkRmDate" value="${winDate}" max="${today}" aria-label="Date">
                <input type="time" id="trkRmFrom" value="${winFrom}" aria-label="From">
                <span>→</span>
                <input type="time" id="trkRmTo" value="${winTo}" aria-label="To">
              </div>
              <div class="trk-rm-hint" id="trkRmHint">Loading…</div>
              <div class="trk-rm-actions">
                <button class="trk-btn cancel" data-trk-rm-close="1">Cancel</button>
                <button class="trk-btn" id="trkRmStart" disabled>▶ Start Replay</button>
              </div>
            </div>`;
        document.body.appendChild(el);
        el.querySelector('#trkRmType').value = type;

        el.addEventListener('click', ev => {
            if (ev.target.closest('[data-trk-rm-close]')) { rmClose(); return; }
            const chip = ev.target.closest('[data-trk-rm-preset]');
            if (chip) {
                rm.preset = chip.getAttribute('data-trk-rm-preset');
                rm.win = rmPresetWindow(rm.preset);
                el.querySelectorAll('[data-trk-rm-preset]').forEach(b => b.classList.toggle('on', b === chip));
                rmFetch();
                return;
            }
            if (ev.target.id === 'trkRmStart') rmStart();
        });
        el.addEventListener('change', ev => {
            if (ev.target.id === 'trkRmType') { rm.prefillUnitId = null; rm.prefillSiteId = null; rmRenderWho(); }
            if (ev.target.id === 'trkRmWho') el.querySelector('#trkRmStart').disabled = !ev.target.value;
        });
        /* Touching the custom fields makes them the window; the preset chips light off. */
        el.addEventListener('input', ev => {
            if (!/^trkRm(Date|From|To)$/.test(ev.target.id)) return;
            const win = rmInputWindow();
            if (!win) return;
            rm.preset = null;
            rm.win = win;
            el.querySelectorAll('[data-trk-rm-preset]').forEach(b => b.classList.remove('on'));
            clearTimeout(rm.debounce);
            rm.debounce = setTimeout(rmFetch, 400);
        });
        el.addEventListener('keydown', ev => { if (ev.key === 'Escape') rmClose(); });
        rmFetch();
    }

    async function rmFetch() {
        const seq = ++rm.seq;
        rm.loading = true;
        rm.rows = null;
        rmRenderWho();
        try {
            const res = await fetch(`/api/tracking/replay/sessions?fromUtc=${rm.win.fromUtc.toISOString()}&toUtc=${rm.win.toUtc.toISOString()}`,
                { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            const body = await res.json();
            if (seq !== rm.seq) return;          // a newer window superseded this fetch
            rm.rows = body.sessions || [];
        } catch {
            if (seq !== rm.seq) return;
            rm.rows = null;
        } finally {
            if (seq === rm.seq) { rm.loading = false; rmRenderWho(); }
        }
    }

    function rmWhoChoices(type) {
        const rows = rm.rows || [];
        const m = new Map();
        if (type === 'site') {
            rows.forEach(r => {
                const e = m.get(r.clientSiteId) || { id: r.clientSiteId, label: r.siteName || ('Site ' + r.clientSiteId), n: 0 };
                e.n++; m.set(r.clientSiteId, e);
            });
        } else {
            const wantCar = type === 'car';
            rows.filter(r => !!r.isPatrolCar === wantCar).forEach(r => {
                const e = m.get(r.unitId) || { id: r.unitId, label: rmRowLabel(r), n: 0 };
                e.n++; m.set(r.unitId, e);
            });
        }
        return [...m.values()].sort((a, b) => String(a.label).localeCompare(String(b.label)));
    }

    function rmRenderWho() {
        const el = document.getElementById('trkReplayMenu');
        if (!el) return;
        const type = el.querySelector('#trkRmType').value;
        const wrap = el.querySelector('#trkRmWhoWrap');
        const who = el.querySelector('#trkRmWho');
        const hint = el.querySelector('#trkRmHint');
        const start = el.querySelector('#trkRmStart');
        wrap.style.display = type === 'all' ? 'none' : '';
        el.querySelector('#trkRmWhoLabel').textContent =
            type === 'site' ? 'Site' : type === 'guard' ? 'Guard' : 'Patrol car';

        if (rm.loading) {
            who.innerHTML = '<option value="">Loading…</option>';
            who.disabled = true;
            hint.textContent = 'Checking who has recorded movement in this window…';
            start.disabled = true;
            return;
        }
        if (!rm.rows) {
            who.innerHTML = '<option value="">—</option>';
            who.disabled = true;
            hint.textContent = 'Could not load the replay directory — check the connection and reopen.';
            start.disabled = true;
            return;
        }
        const unitCount = new Set(rm.rows.map(r => r.unitId)).size;
        hint.textContent = rm.rows.length
            ? `${rm.rows.length} session${rm.rows.length === 1 ? '' : 's'} · ${unitCount} unit${unitCount === 1 ? '' : 's'} recorded in this window`
            : 'No recorded movement in this window.';
        if (type === 'all') {
            start.disabled = !rm.rows.length;
            return;
        }
        const choices = rmWhoChoices(type);
        if (!choices.length) {
            who.innerHTML = '<option value="">— none in this window —</option>';
            who.disabled = true;
            start.disabled = true;
            return;
        }
        who.innerHTML = '<option value="">Select…</option>' + choices.map(c =>
            `<option value="${c.id}">${esc(c.label)} · ${c.n} session${c.n === 1 ? '' : 's'}</option>`).join('');
        who.disabled = false;
        if (type === 'site' && rm.prefillSiteId && choices.some(c => c.id === rm.prefillSiteId))
            who.value = String(rm.prefillSiteId);
        else if (type !== 'site' && rm.prefillUnitId && choices.some(c => c.id === rm.prefillUnitId))
            who.value = String(rm.prefillUnitId);
        else if (choices.length === 1)
            who.value = String(choices[0].id);
        start.disabled = !who.value;
    }

    function rmStart() {
        const el = document.getElementById('trkReplayMenu');
        if (!el || !rm.rows || rm.loading) return;
        const type = el.querySelector('#trkRmType').value;
        const whoVal = el.querySelector('#trkRmWho').value;
        let rows;
        if (type === 'all') rows = rm.rows.slice();
        else if (type === 'site') rows = rm.rows.filter(r => String(r.clientSiteId) === whoVal);
        else rows = rm.rows.filter(r => String(r.unitId) === whoVal);
        if (!rows.length) { notice('No recorded movement for that selection in this window.'); return; }
        const win = rm.win;
        rmClose();
        closeCard();
        lastPick = rows.length > 1 ? { rows, win } : null;
        if (rows.length === 1) {
            fetchReplay(rows[0].unitId, win.fromUtc, win.toUtc, rows[0].sessionId);
        } else if (new Set(rows.map(r => r.unitId)).size === 1) {
            /* One unit, several shifts: the existing per-unit picker already handles it. */
            fetchReplay(rows[0].unitId, win.fromUtc, win.toUtc);
        } else {
            indexPicker(rows, win);
        }
    }

    /* The cross-unit session list: a site's whole day, or everything in the window.
       Each row is one officer's one journey — picking it replays that session through
       the unchanged engine, so two journeys are still never merged into one line. */
    function indexPicker(rows, win) {
        const old = document.getElementById('trkSessionPick');
        if (old) old.remove();
        const sorted = rows.slice().sort((a, b) => utcDate(a.startedUtc) - utcDate(b.startedUtc));
        const el = document.createElement('div');
        el.id = 'trkSessionPick';
        el.className = 'trk-session-pick';
        /* Two levels of answer: the FQ target — were the required tags scanned, whoever
           scanned them — sits above, and the journeys that can be replayed sit below.
           The FQ block loads async and removes itself on any failure, so the journeys
           picker below is never blocked or changed. */
        el.innerHTML = `<div class="head"><b>${sorted.length} sessions in this window</b><span>Each journey replays separately</span></div>` +
            `<div class="trk-fq" id="trkFqSummary" hidden></div>` +
            `<div class="trk-sess-cap">JOURNEYS</div>` +
            sorted.map((r, i) => `
                <div class="row" data-trk-isession="${i}">
                  <b>${hm(r.startedUtc)}–${r.endedUtc ? hm(r.endedUtc) : 'now'}</b>
                  <span>${r.isPatrolCar ? '🚓' : '👮'} ${esc(rmRowLabel(r))}${r.isPatrolCar && r.guardName ? ' · ' + esc(r.guardName) : ''}${r.siteName ? ' · ' + esc(r.siteName) : ''}</span>
                </div>`).join('') +
            `<button class="trk-btn cancel" data-trk-session-cancel="1">Cancel</button>`;
        document.body.appendChild(el);
        el.addEventListener('click', ev => {
            if (ev.target.closest('[data-trk-session-cancel]')) { el.remove(); return; }
            const row = ev.target.closest('[data-trk-isession]');
            if (!row) return;
            const r = sorted[Number(row.getAttribute('data-trk-isession'))];
            el.remove();
            fetchReplay(r.unitId, win.fromUtc, win.toUtc, r.sessionId);
        });
        loadFqSummary(rows, win, el);
    }

    /* FQ TARGET scan summary (#153) — guard-independent: a required tag counts as scanned
       no matter which officer's wand touched it. Only meaningful for a single site (the
       whole site's day); for a multi-site selection, or on any error, the block removes
       itself and the journeys picker is exactly as before. */
    async function loadFqSummary(rows, win, el) {
        const box = el.querySelector('#trkFqSummary');
        if (!box) return;
        const siteIds = [...new Set(rows.map(r => r.clientSiteId).filter(Boolean))];
        if (siteIds.length !== 1) { box.remove(); return; }
        const siteId = siteIds[0];
        box.hidden = false;
        box.innerHTML = `<div class="trk-fq-load">Checking FQ tags…</div>`;
        let data;
        try {
            const res = await fetch(`/api/analytics/fq-tags?siteId=${siteId}` +
                `&fromUtc=${win.fromUtc.toISOString()}&toUtc=${win.toUtc.toISOString()}`,
                { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            data = await res.json();
        } catch { box.remove(); return; }
        if (!document.body.contains(box)) return;          // popup dismissed while loading
        const tags = (data && data.tags) || [];
        if (!tags.length) { box.remove(); return; }        // nothing configured — imply no target
        const required = data.required != null ? data.required : tags.length;
        const scanned = data.scanned != null ? data.scanned : tags.filter(t => t.scanned).length;
        const missed = Math.max(0, required - scanned);
        const pct = data.completePct != null ? data.completePct
            : Math.round(scanned / Math.max(1, required) * 100);
        const state = scanned >= required ? 'ok' : (scanned === 0 ? 'bad' : 'warn');
        box.innerHTML =
            `<div class="trk-fq-sum trk-fq-${state}">
               <div class="trk-fq-top"><b>FQ TARGET</b><span class="trk-fq-cnt">${scanned} / ${required} <em>scanned</em></span></div>
               <div class="trk-fq-bar"><i style="width:${Math.max(0, Math.min(100, pct))}%"></i></div>
               <div class="trk-fq-sub"><span class="ok">${scanned} Scanned</span> · <span class="bad">${missed} Not Scanned</span> · ${pct}% Complete</div>
             </div>
             <div class="trk-fq-tags">` +
            tags.map(t => `
                <div class="trk-fq-tag${t.scanned ? '' : ' miss'}">
                  <span class="tg">${esc(t.tagName || ('Tag ' + t.tagId))}</span>
                  <span class="st">${t.scanned ? '✅ ' + hm(t.lastScanUtc) : '❌ Not Scanned'}</span>
                  <span class="wd">${t.scanned && t.wandName ? esc(t.wandName) : ''}</span>
                </div>`).join('') +
            `</div>`;
    }

    /* The Insights drawer's "Open Replay" (analytics A3) enters here — the drawer's ONE
       touch into this layer, invoking the selector exactly the way a user's click would:
       { type, unitId | siteId, fromUtc, toUtc } all optional, all just pre-selection. */
    window.CRM.openReplay = openReplayMenu;

    /* The legacy map (controlRoomMap.js) draws its own green patrol-car markers. Now that
       the pack renders every car as a live tracked unit (R1–R6), that old marker doubled
       each car — one green "old-method" car beside its R-unit (v2.76 field report: Gurditt
       as a green car AND R5). This flag tells the legacy map to leave patrol cars to the
       pack. Set only when the pack is on, so a tracking-off page keeps its green cars —
       there they are the only patrol-car view. */
    window.CRM.tracksPatrolCars = true;

    /* A phone's first fix after login can be a cold-start ghost from a stale A-GPS
       cache, thousands of km from the shift — every 17 Aug replay "started in India"
       and drew a line across the ocean to the real route. A SHORT leading run that
       the next fix abandons at impossible speed is that ghost: drop it before
       anything is drawn, so START, the base line, buckets and events all begin where
       the patrol really began. Jumps deeper inside the route are left alone — there
       they are evidence, and the live-trail rules already refuse to draw across them. */
    const GHOST_RUN_MAX = 3;   // a real route's opening run is longer than this
    function ghostJump(a, b) {
        const km = haversineKm(Number(a.lat), Number(a.lon), Number(b.lat), Number(b.lon));
        if (km > 1000) return true;   // no patrol covers this between two fixes, whatever the gap
        const hours = Math.max(1 / 3600, (utcDate(b.utc) - utcDate(a.utc)) / 3600000);
        return km > GLIDE_MAX_KM && km / hours > 500;   // faster than anything on wheels
    }
    function dropGhostPrefix(points) {
        const pts = points || [];
        let from = 0;
        for (let cluster = 0; cluster < 3; cluster++) {   // tolerate a few ghost fixes, not many
            const limit = Math.min(from + GHOST_RUN_MAX, pts.length - 1);
            let jumpAt = -1;
            for (let i = from; i < limit; i++)
                if (ghostJump(pts[i], pts[i + 1])) { jumpAt = i; break; }
            if (jumpAt < 0) break;
            from = jumpAt + 1;
        }
        return from ? pts.slice(from) : pts;
    }

    async function fetchReplay(unitId, fromUtc, toUtc, sessionId) {
        let body;
        try {
            const res = await fetch(`/api/tracking/history/${unitId}?fromUtc=${fromUtc.toISOString()}&toUtc=${toUtc.toISOString()}`,
                { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            body = await res.json();
        } catch { notice('Replay unavailable.', 'alarm'); return; }

        const sessions = (body.sessions || [])
            .map(s => ({ ...s, points: dropGhostPrefix(s.points) }))
            .filter(s => s.points && s.points.length >= 2);
        if (!sessions.length) { notice(`No trail recorded between ${hm(fromUtc)} and ${hm(toUtc)}.`); return; }
        if (sessionId) {
            /* The selection popup already named the session; play exactly that one. */
            const want = String(sessionId).toLowerCase();
            const s = sessions.find(x => String(x.sessionId).toLowerCase() === want);
            if (!s) { notice(`No trail recorded for that session between ${hm(fromUtc)} and ${hm(toUtc)}.`); return; }
            playSession(unitId, s, body.truncated);
        }
        else if (sessions.length === 1) playSession(unitId, sessions[0], body.truncated);
        else sessionPicker(unitId, sessions, body.truncated);
    }

    function startReplay(unitId) {
        openReplayMenu({ unitId });
    }

    /* ================= delegated clicks ================= */

    document.addEventListener('click', ev => {
        const t = ev.target.closest ? ev.target : null;
        if (!t) return;
        const attr = name => {
            const el = ev.target.closest(`[${name}]`);
            return el ? el.getAttribute(name) : null;
        };
        const rid = attr('data-trk-replay');
        if (rid) { ev.preventDefault(); startReplay(Number(rid)); return; }
        const spd = attr('data-trk-rspeed');
        if (spd && replay.active) {
            replay.speed = Number(spd);
            document.querySelectorAll('[data-trk-rspeed]').forEach(b => b.classList.toggle('on', b.getAttribute('data-trk-rspeed') === spd));
            return;
        }
        const rctl = attr('data-trk-rctl');
        if (rctl && replay.active) {
            if (rctl === 'play') replay.playing = !replay.playing;
            else if (rctl === 'prev') {
                const prev = [...replay.events].reverse().find(i => i < replay.idx);
                replay.idx = prev ?? 0;
            } else if (rctl === 'next') {
                const next = replay.events.find(i => i > replay.idx);
                replay.idx = next ?? replay.points.length - 1;
            }
            renderProgress();
            return;
        }
        if (ev.target.id === 'trkReplaySessions' && lastPick) { indexPicker(lastPick.rows, lastPick.win); return; }
        if (ev.target.id === 'trkReplayLive' || ev.target.id === 'trkReplayClose') { endReplay(); return; }
        const fid = attr('data-trk-follow');
        if (fid) { follow.unitId === Number(fid) ? stopFollow() : startFollow(Number(fid)); return; }
        if (attr('data-trk-unfollow')) { stopFollow(); return; }
        if (attr('data-trk-resume')) {
            follow.suspended = false;
            const entry = units[follow.unitId];
            if (entry) map.flyTo(entry.marker.getLatLng(), Math.max(map.getZoom(), 14), { duration: 1 });
            renderFollowBar();
            return;
        }
        if (attr('data-trk-guardid')) { guardIdOpen = !guardIdOpen; renderCard(); return; }
        const cid = attr('data-trk-copy');
        if (cid) { copyGuardDetails(Number(cid)); return; }
        if (attr('data-trk-card-close')) { closeCard(); return; }
        if (attr('data-trk-search-close')) { toggleSearch(false); return; }
        if (attr('data-trk-alerts-close')) { toggleAlerts(false); return; }
        const siteEl = ev.target.closest && ev.target.closest('[data-trk-site]');
        if (siteEl) { openSiteCard(siteEl.getAttribute('data-trk-site')); return; }
        const oid = attr('data-trk-open');
        if (oid) {
            toggleSearch(false);
            toggleAlerts(false);
            const entry = units[Number(oid)];
            if (entry) {
                map.flyTo(entry.marker.getLatLng(), Math.max(map.getZoom(), 14), { duration: 1 });
                openCard(Number(oid));
            }
            return;
        }
    });
    document.addEventListener('input', ev => {
        if (ev.target.id === 'trkReplayPos' && replay.active) {
            /* Scrubbing pauses playback — the timeline must not fight the finger. */
            replay.playing = false;
            replay.idx = Math.max(0, Math.min(Number(ev.target.value) || 0, replay.points.length - 1));
            renderProgress();
        }
    });

    /* Live Mode commands — delegated so card re-renders keep working. */
    document.addEventListener('click', async ev => {
        const pingEl = ev.target.closest && ev.target.closest('[data-trk-ping]');
        if (pingEl) {
            /* 📳 Ping: FCM is the accelerator, ingest is the guarantee — this button only
               ever claims "asked", never "answered". The answer is the marker moving. */
            ev.preventDefault();
            const pingId = pingEl.getAttribute('data-trk-ping');
            pingEl.disabled = true;
            try {
                const res = await fetch(`/api/tracking/ping/${pingId}`, { method: 'POST', credentials: 'same-origin' });
                if (res.status === 202) {
                    notice('📳 Nudge sent — if the phone is reachable, a fresh position arrives within seconds.');
                } else if (res.status === 409 || res.status === 429) {
                    const body = await res.json().catch(() => null);
                    notice((body && body.error) || 'Ping unavailable for this unit.', 'alarm');
                } else {
                    notice('Ping needs an operator sign-in (read-only view cannot send it).', 'alarm');
                }
            } catch {
                notice('Ping failed — network problem.', 'alarm');
            } finally {
                pingEl.disabled = false;
            }
            return;
        }
        const liveEl = ev.target.closest && ev.target.closest('[data-trk-live]');
        const stopEl = ev.target.closest && ev.target.closest('[data-trk-stop]');
        if (!liveEl && !stopEl) return;
        const liveId = liveEl && liveEl.getAttribute('data-trk-live');
        const stopId = stopEl && stopEl.getAttribute('data-trk-stop');
        ev.preventDefault();
        try {
            if (liveId) {
                const res = await fetch('/api/tracking/command', {
                    method: 'POST', credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ unitId: Number(liveId) })
                });
                if (res.ok) {
                    liveRequests[liveId] = Date.now();
                    notice('◉ Live requested — waiting for the device to confirm…');
                } else if (res.status === 409) {
                    const body = await res.json().catch(() => null);
                    notice((body && body.error) || 'Live tracking unavailable for this unit.', 'alarm');
                } else {
                    /* 403 on the read-only keyed view, 401 after a session timeout — the
                       button must never just do nothing. */
                    notice('Live commands need an operator sign-in (read-only view cannot send them).', 'alarm');
                }
            } else {
                const res = await fetch(`/api/tracking/command/${stopId}`, { method: 'DELETE', credentials: 'same-origin' });
                delete liveRequests[stopId];
                if (res.ok) {
                    notice('⏹ Stop sent — the device returns to normal within a few seconds.');
                } else {
                    notice('Stop could not be sent (operator sign-in required).', 'alarm');
                }
            }
            renderCard();
        } catch {
            notice('Command failed — network problem; the next poll shows the truth.', 'alarm');
        }
    });

    /* ✉ custom messages — a SEPARATE delegated listener so the ping/live handlers above
       stay untouched. 202 means FCM accepted the message, never that anyone read it. */
    document.addEventListener('click', async ev => {
        const msgEl = ev.target.closest && ev.target.closest('[data-trk-msg]');
        if (msgEl) { ev.preventDefault(); openCompose(msgEl.getAttribute('data-trk-msg')); return; }
        if (ev.target.closest && ev.target.closest('[data-trk-msg-close]')) { closeCompose(); return; }
        const scopeEl = ev.target.closest && ev.target.closest('[data-trk-msg-kind]');
        if (scopeEl) {
            compose.kind = scopeEl.getAttribute('data-trk-msg-kind');
            const scopes = document.getElementById('trkMsgScopes');
            if (scopes) scopes.innerHTML = composeScopesHtml();
            return;
        }
        if (ev.target.id !== 'trkMsgSend') return;
        ev.preventDefault();
        const btn = ev.target;
        const message = (document.getElementById('trkMsgText').value || '').trim();
        if (!message) return;
        btn.disabled = true;
        try {
            const res = compose.unitId
                ? await fetch(`/api/tracking/message/${compose.unitId}`, {
                    method: 'POST', credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message })
                })
                : await fetch('/api/tracking/message/broadcast', {
                    method: 'POST', credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message, kind: compose.kind })
                });
            if (res.status === 202) {
                const body = await res.json().catch(() => null);
                closeCompose();
                if (compose.unitId) {
                    const entry = units[compose.unitId];
                    notice(`✉ Message sent to ${esc(entry ? unitLabel(entry.data) : 'unit ' + compose.unitId)} — it shows on the phone within seconds.`);
                } else {
                    const scopeLabel = compose.kind === 'car' ? 'patrol cars' : compose.kind === 'guard' ? 'guards' : 'online units';
                    const skipped = body
                        ? [body.unitsSkippedNoToken ? body.unitsSkippedNoToken + ' no push' : '',
                           body.unitsSkippedCooldown ? body.unitsSkippedCooldown + ' cooldown' : ''].filter(Boolean).join(', ')
                        : '';
                    notice(`✉ Message sent to ${body ? body.unitsSent : '?'} of ${body ? body.unitsTargeted : '?'} online ${scopeLabel}${skipped ? ' (skipped: ' + esc(skipped) + ')' : ''}.`);
                }
            } else if (res.status === 400 || res.status === 403 || res.status === 409 || res.status === 429) {
                /* Refusals keep the compose open — the typed message must not be lost. */
                const body = await res.json().catch(() => null);
                notice(esc((body && body.error) || 'Message could not be sent.'), 'alarm');
            } else {
                notice('Messaging needs an operator sign-in (read-only view cannot send).', 'alarm');
            }
        } catch {
            notice('Message failed — network problem.', 'alarm');
        } finally {
            btn.disabled = false;
        }
    });

    /* ================= live state ================= */

    function refreshIcon(entry) {
        applyIcon(entry, true);
    }

    /* Glide only when the move is plausible driving; a data jump snaps instantly so the
       operator never watches a car "drive" across a city it never crossed.
       Clustered guard markers must be re-added on a real move — the cluster grid does not
       watch setLatLng — but tiny GPS wobble stays in place so clusters don't flicker. */
    function moveMarker(entry, pos) {
        const from = entry.marker.getLatLng();
        const movedKm = haversineKm(from.lat, from.lng, pos[0], pos[1]);
        const clustered = entry.markerGroup === guardsGroup && guardsGroup.removeLayer && L.MarkerClusterGroup
            && guardsGroup instanceof L.MarkerClusterGroup;
        if (clustered) {
            if (movedKm < 0.005) return;              // <5 m: jitter, leave the cluster alone
            guardsGroup.removeLayer(entry.marker);
            entry.marker.setLatLng(pos);
            guardsGroup.addLayer(entry.marker);
            return;
        }
        const icon = entry.marker._icon;
        if (movedKm > GLIDE_MAX_KM && icon) {
            icon.classList.add('trk-nofx');
            entry.marker.setLatLng(pos);
            setTimeout(() => icon.classList.remove('trk-nofx'), 60);
        } else {
            entry.marker.setLatLng(pos);
        }
    }

    /* Session-trail seeding: the breadcrumb used to begin wherever the unit happened to
       be when THIS browser tab opened, so a car that left Poonjar an hour earlier showed
       a trail born mid-route while replay (server history) showed the true start — two
       different answers to "where has it been". Seed each car's trail once from the
       audited history of its CURRENT session so live and replay tell the same story.
       Guards are not seeded: dozens of clustered guards would fan out dozens of history
       reads for breadcrumbs nobody follows. */
    const TRAIL_MAX = 2000;          // seeded session + live appends; a polyline this size is cheap

    /* A trail is TWO lines: white casing under a solid colour core — the Google-Maps
       idiom that keeps a route legible over a busy street map (field feedback 12 Aug:
       3 px at 55% opacity vanished into the OSM base). Core is the source of truth;
       the casing mirrors it through this helper. */
    function setTrailLine(entry, latlngs) {
        entry.trail.setLatLngs(latlngs);
        if (entry.trailCasing) entry.trailCasing.setLatLngs(latlngs);
    }
    function seedTrail(entry) {
        const u = entry.data;
        if (entry.trailSeeded || u.kind === 'guard') return;
        if (!u.sessionId) return;        // partial hub frame — the next full poll seeds
        entry.trailSeeded = true;
        const from = u.sessionStartedUtc ? utcDate(u.sessionStartedUtc)
            : new Date(Date.now() - 8 * 3600 * 1000);
        fetch(`/api/tracking/history/${u.unitId}?fromUtc=${from.toISOString()}&toUtc=${new Date().toISOString()}`,
            { credentials: 'same-origin' })
            .then(r => r.ok ? r.json() : null)
            .then(body => {
                if (!body || units[u.unitId] !== entry) return;      // unit went off shift meanwhile
                const sid = String(u.sessionId).toLowerCase();
                const s = (body.sessions || []).find(x => String(x.sessionId).toLowerCase() === sid);
                if (!s || !s.points || s.points.length < 2) return;
                /* Thin to a drawable size, keeping the start; the trail is a picture,
                   the audit record stays server-side. Trusted fixes only (#153 P7) —
                   the same rule the live append path enforces. */
                let pts = s.points.filter(isTrustedFix);
                if (pts.length < 2) return;
                const budget = TRAIL_MAX - 200;
                if (pts.length > budget) {
                    const step = Math.ceil(pts.length / budget);
                    const lastIdx = pts.length - 1;
                    pts = pts.filter((p, i) => i % step === 0 || i === lastIdx);
                }
                let seed = pts.map(p => L.latLng(Number(p.lat), Number(p.lon)));
                /* Jump-break invariant (same rule as the live append path): a >3 km hop is
                   a data jump, not a road — keep only the contiguous tail so the seeded
                   line never crosses ground nobody covered. */
                let start = 0;
                for (let i = 1; i < seed.length; i++) {
                    if (haversineKm(seed[i - 1].lat, seed[i - 1].lng, seed[i].lat, seed[i].lng) > GLIDE_MAX_KM)
                        start = i;
                }
                seed = seed.slice(start);
                const live = entry.trail.getLatLngs();
                /* If the history tail and the live head don't meet (device offline in
                   between), seeding would draw that same phantom line — keep live only. */
                if (live.length && seed.length &&
                    haversineKm(seed[seed.length - 1].lat, seed[seed.length - 1].lng,
                        live[0].lat, live[0].lng) > GLIDE_MAX_KM) return;
                const merged = seed.concat(live).filter((p, i, a) =>
                    i === 0 || p.lat !== a[i - 1].lat || p.lng !== a[i - 1].lng);
                setTrailLine(entry, merged);
            })
            .catch(() => { /* no seed — the trail still grows live from here */ });
    }

    function upsert(u, nowMs) {
        let entry = units[u.unitId];
        /* Hub frames are partial (no labels, no session): merge over what we know so a
           fast-path update never erases identity fields. */
        if (entry) u = Object.assign({}, entry.data, u);
        const pos = [Number(u.lat), Number(u.lon)];

        if (!entry) {
            const isGuard = u.kind === 'guard';
            const markerGroup = isGuard ? guardsGroup : carsGroup;
            const trailGroup = isGuard ? guardTrailsGroup : carTrailsGroup;
            const marker = L.marker(pos, { icon: unitIcon(u), zIndexOffset: 1000 });
            marker.on('click', () => openCard(u.unitId));
            markerGroup.addLayer(marker);
            /* Breadcrumb: session-local, client-side view; full history lives server-side. */
            const trailCasing = L.polyline([pos], { weight: 9, opacity: .9, color: '#ffffff', lineJoin: 'round', lineCap: 'round' }).addTo(trailGroup);
            const trail = L.polyline([pos], { weight: 5, opacity: .95, color: '#2563eb', lineJoin: 'round', lineCap: 'round' }).addTo(trailGroup);
            entry = units[u.unitId] = { marker, trail, trailCasing, markerGroup, trailGroup, data: u, lastSeenMs: nowMs, iconSig: iconSig(u) };
            seedTrail(entry);      // cars: back-fill this session's route so the start shows
            applyOfflineVisibility(entry);   // yesterday's leftovers arrive hidden
            /* First sighting on an untrusted fix: show the unit (best available beats
               invisible) but say so — circle up until a trusted fix arrives. */
            if (!isTrustedFix(u)) approxShow(entry, u.accuracyM);
        } else {
            /* SESSION BOUNDARY: the unit changed hands. The trail belongs to the previous
               officer — reset it, and tell the operator out loud (§B2/B3). A trail that
               survives a takeover stitches two journeys into one line. */
            if (entry.data.sessionId && u.sessionId && entry.data.sessionId !== u.sessionId) {
                setTrailLine(entry, [pos]);
                entry.trailSeeded = false;      // new session, new seed (covers reconnects too)
                approxClear(entry);             // the old officer's uncertainty is not the new one's
                notice(`⚠ <b>${esc(unitLabel(u))}</b> — session taken over${u.guardName ? ' by ' + esc(u.guardName) : ''}`, 'alarm');
                addAlert('alarm', `⚠ <b>${esc(unitLabel(u))}</b> — session taken over${u.guardName ? ' by ' + esc(u.guardName) : ''}`, u.unitId);
            }
            /* Arrival alerts moved server-side (§5.1): /api/tracking/arrivals now records
               them from GPS geofence + NFC, so they survive refreshes and reach every
               operator. Raising a second, transient copy here would double every arrival. */
            /* Offline (§5.1): crossing the hollow threshold is worth one line, once. */
            if (entry.data.ageSeconds <= HOLLOW_S && u.ageSeconds > HOLLOW_S) {
                addAlert('warn', `⚠ <b>${esc(unitLabel(u))}</b> has not reported for ${fmtAge(u.ageSeconds)}`, u.unitId);
            }
            /* #153 P7: an untrusted fix is evidence, not movement. The marker HOLDS the
               last trusted position, the trail gains nothing, and the uncertainty shows
               as a circle — a stationary guard in a metal shed must never become a
               star of lines shooting over the site boundary. */
            if (isTrustedFix(u)) {
                approxClear(entry);
                moveMarker(entry, pos);
                const pts = entry.trail.getLatLngs();
                const last = pts[pts.length - 1];
                if (last && haversineKm(last.lat, last.lng, pos[0], pos[1]) > GLIDE_MAX_KM) {
                    /* A jump is not a journey: restart the trail rather than draw a line
                       across ground nobody covered (first coarse fix → real fix, etc.). */
                    setTrailLine(entry, [pos]);
                } else if (!last || last.lat !== pos[0] || last.lng !== pos[1]) {
                    pts.push(L.latLng(pos[0], pos[1]));
                    if (pts.length > TRAIL_MAX) pts.shift();   // bounded, but big enough for a whole shift
                    setTrailLine(entry, pts);
                }
            } else {
                approxShow(entry, u.accuracyM);
            }
            entry.data = u;
            applyIcon(entry, false);
            if (!entry.trailSeeded) seedTrail(entry);      // hub-created or post-takeover entries
            entry.lastSeenMs = nowMs;
            applyOfflineVisibility(entry);   // crossing the 4h line hides it; a fresh fix reveals it
        }

        if (u.mode === 4 && !entry.duressAnnounced) {   // duress: centre once, loudly
            entry.duressAnnounced = true;
            addAlert('alarm', `🚨 <b>DURESS — ${esc(unitLabel(u))}</b>${u.guardName ? ' · ' + esc(u.guardName) : ''}${u.currentSite ? ' · ' + esc(u.currentSite) : ''}`, u.unitId);
            map.setView(pos, Math.max(map.getZoom(), 14));
            openCard(u.unitId);
        } else if (u.mode !== 4) {
            entry.duressAnnounced = false;
        }
    }

    /* The base map is locked to Australia. If a tracked unit reports from outside that
       envelope the operator could never pan to it, so release the lock once — an operator
       must always be able to see a unit the system is willing to show. */
    let boundsReleased = false;
    function releaseBoundsIfOutside(list) {
        if (boundsReleased || !list.length) return;
        const b = map.options.maxBounds;
        if (!b) { boundsReleased = true; return; }
        const outside = list.some(u => !b.contains(L.latLng(Number(u.lat), Number(u.lon))));
        if (outside) {
            map.setMaxBounds(null);
            map.setMinZoom(2);
            boundsReleased = true;
            console.info('Tracking: a unit is outside the Australia map bounds; pan lock released.');
        }
    }

    function applySnapshot(list) {
        releaseBoundsIfOutside(list);
        const nowMs = Date.now();
        const seen = {};
        list.forEach(u => {
            seen[u.unitId] = true;
            if (u.mode === 3) delete liveRequests[u.unitId];   // device acked: LIVE is now the truth
            upsert(u, nowMs);
        });
        /* Units gone from the snapshot ended their session: off the map (§13.5). */
        Object.keys(units).forEach(id => {
            if (!seen[id]) {
                addAlert('info', `⚪ <b>${esc(unitLabel(units[id].data))}</b> went off shift`, null);
                if (follow.unitId === Number(id)) {
                    notice(`◉ <b>${esc(unitLabel(units[id].data))}</b> — session ended, follow stopped`);
                    stopFollow();
                }
                if (selectedUnitId === Number(id)) closeCard();
                units[id].markerGroup.removeLayer(units[id].marker);
                units[id].trailGroup.removeLayer(units[id].trail);
                if (units[id].trailCasing) units[id].trailGroup.removeLayer(units[id].trailCasing);
                if (units[id].approxCircle) units[id].trailGroup.removeLayer(units[id].approxCircle);
                delete units[id];
            }
        });
        /* Follow: keep the target centred, unless the operator has panned away. */
        if (follow.unitId && !follow.suspended && units[follow.unitId]) {
            map.panTo(units[follow.unitId].marker.getLatLng(), { animate: true, duration: 0.8 });
        }
        renderCard();
        renderFollowBar();
        setStatus(list.length, true);
    }

    /* ---- 📱 online counter (left, above the layer chips): the one-tap answer to
       "who is out there right now?" — tap it for the full clickable roster, which opens
       in the search window (typing there narrows it, so it IS the search too). ---- */
    let onlineFab = null;
    function renderOnlineFab() {
        if (!onlineFab) {
            onlineFab = document.createElement('button');
            onlineFab.className = 'trk-online-fab';
            onlineFab.title = 'Everyone online right now — tap for the full list';
            onlineFab.addEventListener('click', () => toggleSearch(true));
            document.body.appendChild(onlineFab);
        }
        const online = Object.values(units).map(e => e.data).filter(u => u.ageSeconds <= HOLLOW_S);
        const cars = online.filter(u => u.kind !== 'guard').length;
        onlineFab.innerHTML = `📱 <b>${online.length}</b> online · 🚓 ${cars} · 👮 ${online.length - cars}`;
    }

    /* ---- status pill → live-operation strip (§27): the 5-second answer ---- */
    let statusEl = null;
    function setStatus(count, healthy) {
        if (!statusEl) {
            statusEl = document.createElement('div');
            statusEl.className = 'trk-status';
            statusEl.title = 'Open the attention feed';
            statusEl.addEventListener('click', () => toggleAlerts(true));
            document.body.appendChild(statusEl);
        }
        if (!healthy) {
            statusEl.textContent = '🚓 tracking: reconnecting…';
            statusEl.classList.add('trk-status-bad');
            return;
        }
        statusEl.classList.remove('trk-status-bad');
        const list = Object.values(units).map(e => e.data);
        const cars = list.filter(u => u.kind !== 'guard').length;
        const guards = list.length - cars;
        const moving = list.filter(u => (u.speedKph || 0) >= 2 && u.ageSeconds <= SOFT_S).length;
        const stopped = Object.keys(idleUnits).length;
        const stale = list.filter(u => u.ageSeconds > HOLLOW_S).length;
        statusEl.innerHTML =
            `🚓 ${cars} · 👮 ${guards}` +
            (list.length ? ` · ▶ ${moving}` : '') +
            (stopped ? ` · <span class="warn">⏸ ${stopped}</span>` : '') +
            (stale ? ` · <span class="bad">⚠ ${stale} stale</span>` : '');
        renderOnlineFab();
    }

    /* ---- layer toggle chips (§4.6): CARS | GUARDS | SITES ---- */
    function buildLayerChips() {
        const el = document.createElement('div');
        el.className = 'trk-chipbar';
        el.innerHTML = `
            <button data-trk-layer="cars" title="Show/hide patrol cars">🚓 Cars</button>
            <button data-trk-layer="guards" title="Show/hide guards">👮 Guards</button>
            <button data-trk-layer="sites" title="Show/hide site markers">🏢 Sites</button>
            <button data-trk-layer="offline" class="${layerState.offline ? '' : 'off'}"
                    title="Show/hide units that stopped reporting over 4 hours ago">⚪ Offline</button>`;
        document.body.appendChild(el);
        el.addEventListener('click', ev => {
            const b = ev.target.closest('[data-trk-layer]');
            if (!b) return;
            layerState[b.getAttribute('data-trk-layer')] = !layerState[b.getAttribute('data-trk-layer')];
            applyLayerState();
        });
    }

    /* ---- polling (the Phase-1 data path) ---- */
    let pollMs = POLL_MS;
    let failures = 0;
    async function poll() {
        try {
            const res = await fetch('/api/tracking/live', { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            const body = await res.json();
            failures = 0;
            applySnapshot(body.units || []);
        } catch (err) {
            failures++;
            if (failures >= 2) setStatus(0, false);
        } finally {
            setTimeout(poll, pollMs);
        }
    }

    /* ---- idle units panel: who has been sitting in one spot too long ----
       Collapsed by default to its amber header; expands on tap. It owns a fixed layout
       slot (top-right, below the header) and never overlaps the refresh card again. */
    let idlePanel = null;
    let idleCollapsed = true;
    function renderIdlePanel(list) {
        if (!idlePanel) {
            idlePanel = document.createElement('div');
            idlePanel.className = 'trk-idle-panel';
            document.body.appendChild(idlePanel);
            idlePanel.addEventListener('click', ev => {
                if (ev.target.closest('.trk-idle-head')) {
                    idleCollapsed = !idleCollapsed;
                    idlePanel.classList.toggle('collapsed', idleCollapsed);
                    return;
                }
                const row = ev.target.closest('[data-trk-goto]');
                if (!row) return;
                const [lat, lon] = row.getAttribute('data-trk-goto').split(',').map(Number);
                map.setView([lat, lon], Math.max(map.getZoom(), 15));
                const id = Number(row.getAttribute('data-trk-unit'));
                if (units[id]) openCard(id);
            });
        }
        idlePanel.classList.toggle('collapsed', idleCollapsed);
        if (!list.length) {
            idlePanel.style.display = 'none';
            return;
        }
        idlePanel.style.display = 'block';
        idlePanel.innerHTML = `<div class="trk-idle-head">⏸ IDLE UNITS (${list.length}) <span class="tgl">${idleCollapsed ? '▾' : '▴'}</span></div>` +
            list.map(u => {
                const glyph = u.kind === 'car' ? '🚓' : '👮';
                const name = esc(u.callsign || u.guardName || (u.kind === 'car' ? `Unit ${u.unitId}` : `Guard ${u.guardId}`));
                return `<div class="trk-idle-row" data-trk-goto="${u.lat},${u.lon}" data-trk-unit="${u.unitId}">
                          ${glyph} <b>${name}</b><span class="trk-idle-time">${fmtMins(u.idleMinutes)}</span>
                        </div>`;
            }).join('');
    }

    let prevIdleIds = new Set();
    async function pollIdle() {
        try {
            const res = await fetch('/api/tracking/idle', { credentials: 'same-origin' });
            if (!res.ok) throw new Error('HTTP ' + res.status);
            const body = await res.json();
            const list = body.units || [];
            Object.keys(idleUnits).forEach(k => delete idleUnits[k]);
            list.forEach(u => { idleUnits[u.unitId] = u.idleMinutes; });
            /* Stationary alert fires once per idle spell, when the unit first crosses in. */
            list.forEach(u => {
                if (!prevIdleIds.has(u.unitId)) {
                    const label = units[u.unitId] ? unitLabel(units[u.unitId].data)
                        : (u.callsign || u.guardName || ('Unit ' + u.unitId));
                    addAlert('warn', `⏸ <b>${esc(label)}</b> stationary for ${fmtMins(u.idleMinutes)}`, u.unitId);
                }
            });
            prevIdleIds = new Set(list.map(u => u.unitId));
            renderIdlePanel(list);
        } catch {
            /* leave the last known idle picture; the live poll's health pill covers outages */
        } finally {
            setTimeout(pollIdle, 30000);
        }
    }
    pollIdle();

    /* ---- hub fast path (activates when configured; ADD §10) ---- */
    function connectHub(url) {
        if (!window.signalR) return;
        const connection = new signalR.HubConnectionBuilder()
            .withUrl(url)
            .withAutomaticReconnect()
            .build();
        connection.on('Frame', frame => {
            const nowMs = Date.now();
            (frame.u || []).forEach(c => upsert({
                unitId: c.id, lat: c.la, lon: c.lo, speedKph: c.s,
                headingDeg: c.h, mode: c.m, flags: c.f, ageSeconds: c.a
            }, nowMs));
        });
        connection.start()
            .then(() => connection.invoke('JoinControlRoom'))
            .then(() => { pollMs = POLL_WITH_HUB_MS; })      // hub is live; poll becomes a sweep
            .catch(() => { /* poll remains the data path */ });
        connection.onclose(() => { pollMs = POLL_MS; setStatus(0, false); });
    }

    const hubUrl = document.body.dataset.trackingHubUrl;
    if (hubUrl) connectHub(hubUrl);

    buildControls();
    buildLayerChips();
    renderOnlineFab();      // visible from the first paint, even before the first snapshot
    poll();
    pollArrivals();         // the durable bell: last 12 h of confirmed site arrivals
})();
