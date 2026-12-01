// webkern: Tastaturbefehle (Static Web Asset, CSP-konform: keine Inline-Skripte, kein eval, Texte nur über textContent).
//
// Daten liefert die Komponente <WebkernKuerzel /> als JSON im Attribut data-webkern von #webkern-daten (nur erlaubte Befehle).
//   - Alt+1 … Alt+9, Alt+0 und weitere Befehlskürzel öffnen die festgelegten Ansichten.
//   - Das Kürzel der Alles-Suche (z. B. Strg+K, /) springt ins Suchfeld.
//   - „?“ zeigt die Übersicht aller Kürzel.
// Solange der Fokus in einem Eingabefeld liegt, greift nur das Suchkürzel, und auch das nur mit Strg oder Alt (ein „/“ wird geschrieben).
// AltGr (deutsche Tastatur: Strg+Alt) löst nie ein Alt-Kürzel aus.
//
// Schnittstelle: window.webkern.ausfuehren(aktionOderZiel), window.webkern.aktion(name, fn), window.webkern.uebersicht(),
// window.webkern.sucheFokussieren().
(() => {
    'use strict';
    if (window.webkern) { return; }

    const leer = { suche: null, befehle: [], zeilen: [] };
    let roh = null;
    let daten = leer;
    const aktionen = Object.create(null);

    const lesen = () => {
        const el = document.getElementById('webkern-daten');
        const text = el ? el.getAttribute('data-webkern') : null;
        if (text !== roh) {
            roh = text;
            try { daten = text ? { ...leer, ...JSON.parse(text) } : leer; } catch { daten = leer; }
        }
        return daten;
    };

    // „Strg+Umschalt+K“ → { strg, alt, umschalt, taste }
    const zerlegen = (kuerzel) => {
        const teile = kuerzel === '+' ? ['+'] : kuerzel.endsWith('++') ? [...kuerzel.slice(0, -2).split('+'), '+'] : kuerzel.split('+');
        const taste = teile.pop();
        const z = teile.map((t) => t.toLowerCase());
        return { strg: z.includes('strg'), alt: z.includes('alt'), umschalt: z.includes('umschalt'), taste };
    };

    const passt = (e, kuerzel) => {
        const k = zerlegen(kuerzel);
        if (e.altKey !== k.alt || (e.ctrlKey || e.metaKey) !== k.strg) { return false; }
        if (k.alt && e.getModifierState && e.getModifierState('AltGraph')) { return false; }
        if (/^[0-9]$/.test(k.taste)) { return e.shiftKey === k.umschalt && e.code === 'Digit' + k.taste; }
        if (/^[A-Z]$/.test(k.taste)) { return e.shiftKey === k.umschalt && (e.code === 'Key' + k.taste || (!k.alt && e.key.toUpperCase() === k.taste)); }
        if (/^F[0-9]{1,2}$/.test(k.taste)) { return e.shiftKey === k.umschalt && e.key === k.taste; }
        return e.key === k.taste;  // Zeichen wie / oder ?: Umschalt gehört zum Zeichen
    };

    const schreibt = () => {
        const el = document.activeElement;
        if (!el) { return false; }
        if (el.isContentEditable) { return true; }
        if (el.tagName === 'TEXTAREA' || el.tagName === 'SELECT') { return true; }
        if (el.tagName !== 'INPUT') { return false; }
        return !['button', 'submit', 'reset', 'checkbox', 'radio', 'range', 'color', 'file', 'image'].includes((el.type || '').toLowerCase());
    };

    const navigieren = (ziel) => {
        const url = new URL(ziel, document.baseURI).href;
        if (window.Blazor && typeof window.Blazor.navigateTo === 'function') { window.Blazor.navigateTo(url); } else { window.location.assign(url); }
    };

    const sucheFokussieren = () => {
        const s = lesen().suche;
        const feld = s ? document.querySelector(s.selektor) : null;
        if (!feld) { return false; }
        feld.focus();
        if (typeof feld.select === 'function') { feld.select(); }
        return true;
    };

    // Übersicht als <dialog>; aufgebaut mit DOM-Methoden, damit keine fremden Texte als HTML gelten
    let dialog = null;
    const uebersicht = () => {
        if (dialog && dialog.open) { dialog.close(); return; }
        if (!dialog) {
            dialog = document.createElement('dialog');
            dialog.className = 'webkern-dialog';
            dialog.setAttribute('aria-labelledby', 'webkern-dialog-titel');
            dialog.addEventListener('click', (e) => { if (e.target === dialog) { dialog.close(); } });
            document.body.appendChild(dialog);
        }
        dialog.replaceChildren();
        const titel = document.createElement('h2');
        titel.id = 'webkern-dialog-titel';
        titel.textContent = 'Tastenkürzel';
        dialog.appendChild(titel);
        const tabelle = document.createElement('table');
        const kopf = tabelle.createTHead().insertRow();
        for (const t of ['Kürzel', 'Wirkung']) { const th = document.createElement('th'); th.scope = 'col'; th.textContent = t; kopf.appendChild(th); }
        const rumpf = tabelle.createTBody();
        let bereich = null;
        for (const z of lesen().zeilen) {
            if (z.bereich !== bereich) {
                bereich = z.bereich;
                const zeile = rumpf.insertRow();
                zeile.className = 'webkern-dialog-bereich';
                const zelle = zeile.insertCell();
                zelle.colSpan = 2;
                zelle.textContent = bereich || '';
            }
            const zeile = rumpf.insertRow();
            const k = zeile.insertCell();
            z.kuerzel.split(' oder ').forEach((teil, i) => {
                if (i > 0) { k.appendChild(document.createTextNode(' oder ')); }
                zerlegenAnzeige(teil).forEach((taste, j) => {
                    if (j > 0) { k.appendChild(document.createTextNode('+')); }
                    const kbd = document.createElement('kbd');
                    kbd.textContent = taste;
                    k.appendChild(kbd);
                });
            });
            zeile.insertCell().textContent = z.beschreibung;
        }
        dialog.appendChild(tabelle);
        const fuss = document.createElement('p');
        fuss.className = 'webkern-dialog-fuss';
        fuss.textContent = 'Alt-Kürzel greifen nicht, solange ein Eingabefeld den Fokus hat. Esc schließt.';
        dialog.appendChild(fuss);
        const knopf = document.createElement('button');
        knopf.type = 'button';
        knopf.className = 'webkern-dialog-schliessen';
        knopf.textContent = 'Schließen';
        knopf.addEventListener('click', () => dialog.close());
        dialog.appendChild(knopf);
        dialog.showModal();
        knopf.focus();
    };
    const zerlegenAnzeige = (kuerzel) => { const k = zerlegen(kuerzel); return [...(k.strg ? ['Strg'] : []), ...(k.alt ? ['Alt'] : []), ...(k.umschalt ? ['Umschalt'] : []), k.taste]; };

    aktionen['webkern:kuerzel'] = uebersicht;
    aktionen['webkern:suche'] = sucheFokussieren;

    const ausfuehren = (befehl) => {
        if (typeof befehl === 'string') {
            if (aktionen[befehl]) { aktionen[befehl](); } else { navigieren(befehl); }
            return;
        }
        if (befehl.aktion) { const fn = aktionen[befehl.aktion]; if (fn) { fn(); } } else if (befehl.ziel !== null && befehl.ziel !== undefined) { navigieren(befehl.ziel); }
    };

    document.addEventListener('keydown', (e) => {
        if (e.defaultPrevented || e.isComposing || e.repeat) { return; }
        const d = lesen();
        const tippt = schreibt();

        // Alles-Suche: mit Strg/Alt auch aus einem Eingabefeld heraus
        if (d.suche) {
            for (const k of d.suche.kuerzel) {
                const z = zerlegen(k);
                if ((tippt && !z.strg && !z.alt) || !passt(e, k)) { continue; }
                if (sucheFokussieren()) { e.preventDefault(); }
                return;
            }
        }

        if (tippt || (dialog && dialog.open && e.key !== '?')) { return; }

        if (passt(e, '?')) { e.preventDefault(); uebersicht(); return; }

        for (const b of d.befehle) {
            if (passt(e, b.kuerzel)) { e.preventDefault(); ausfuehren(b); return; }
        }
    });

    window.webkern = Object.freeze({
        ausfuehren,
        aktion: (name, fn) => { aktionen[name] = fn; },
        uebersicht,
        sucheFokussieren,
    });
})();
