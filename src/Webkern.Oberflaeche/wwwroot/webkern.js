// webkern: Tastaturbefehle (Static Web Asset, CSP-konform: keine Inline-Skripte, kein eval, Texte nur über textContent).
//
// Daten liefert die Komponente <WebkernKuerzel /> als JSON im Attribut data-webkern von #webkern-daten (nur erlaubte Befehle).
//   - Alt+Nummer: Alt gedrückt halten, Nummer auf der oberen Ziffernreihe tippen (Digit0–9, nicht der Ziffernblock), Alt loslassen –
//     dann öffnet sich die Ansicht mit dieser festen Nummer. Erst beim Loslassen wird ausgewertet, also ist Alt+1 2 eindeutig Nr. 12.
//     Während Alt gehalten wird, zeigt eine kleine Anzeige „Ansicht 12: Kalender“ bzw. „Keine Ansicht 12“; Esc bricht ab.
//   - Weitere Befehlskürzel (z. B. Strg+Umschalt+N) öffnen ihre Ansicht sofort.
//   - Das Kürzel der Alles-Suche (z. B. Strg+K, /) springt ins Suchfeld.
//   - „?“ zeigt die Übersicht aller Kürzel.
// Solange der Fokus in einem Eingabefeld liegt, greift nur das Suchkürzel, und auch das nur mit Strg oder Alt (ein „/“ wird geschrieben).
// AltGr (deutsche Tastatur: Strg+Alt) löst nie ein Alt-Kürzel aus.
//
// Schnittstelle: window.webkern.ausfuehren(aktionOderZiel), window.webkern.aktion(name, fn), window.webkern.uebersicht(),
// window.webkern.sucheFokussieren(), window.webkern.texteLaden(adresse), window.webkern.t(deutscherText, ...werte).
(() => {
    'use strict';
    if (window.webkern) { return; }

    const leer = { suche: null, befehle: [], nummern: [], zeilen: [], texte: {} };
    // Deutsche Texte, falls die Daten keine Übersetzung mitbringen (ältere Server, Oberflächen ohne Daten)
    const deutsch = {
        titel: 'Tastenkürzel', kuerzel: 'Kürzel', wirkung: 'Wirkung', oder: ' oder ', schliessen: 'Schließen',
        fuss: 'Alt-Kürzel greifen nicht, solange ein Eingabefeld den Fokus hat. Esc schließt.',
        ansicht: 'Ansicht {0}: {1}', keineAnsicht: 'Keine Ansicht {0}', Strg: 'Strg', Alt: 'Alt', Umschalt: 'Umschalt',
    };
    const text = (name, ...werte) => {
        const t = (lesen().texte || {})[name] || deutsch[name] || name;
        return t.replace(/\{(\d+)\}/g, (m, i) => (werte[i] === undefined ? m : String(werte[i])));
    };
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
        const url = new URL(ziel, document.baseURI);
        // Ziele mit Anker (z. B. Hash-Routen einer anderen Oberfläche) lädt der Browser selbst; sonst Blazor-Navigation
        if (!url.hash && window.Blazor && typeof window.Blazor.navigateTo === 'function') { window.Blazor.navigateTo(url.href); } else { window.location.assign(url.href); }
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
        titel.textContent = text('titel');
        dialog.appendChild(titel);
        const tabelle = document.createElement('table');
        const kopf = tabelle.createTHead().insertRow();
        for (const t of [text('kuerzel'), text('wirkung')]) { const th = document.createElement('th'); th.scope = 'col'; th.textContent = t; kopf.appendChild(th); }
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
                if (i > 0) { k.appendChild(document.createTextNode(text('oder'))); }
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
        fuss.textContent = text('fuss');
        dialog.appendChild(fuss);
        const knopf = document.createElement('button');
        knopf.type = 'button';
        knopf.className = 'webkern-dialog-schliessen';
        knopf.textContent = text('schliessen');
        knopf.addEventListener('click', () => dialog.close());
        dialog.appendChild(knopf);
        dialog.showModal();
        knopf.focus();
    };
    const zerlegenAnzeige = (kuerzel) => { const k = zerlegen(kuerzel); return [...(k.strg ? [text('Strg')] : []), ...(k.alt ? [text('Alt')] : []), ...(k.umschalt ? [text('Umschalt')] : []), k.taste]; };

    aktionen['webkern:kuerzel'] = uebersicht;
    aktionen['webkern:suche'] = sucheFokussieren;

    const ausfuehren = (befehl) => {
        if (typeof befehl === 'string') {
            if (aktionen[befehl]) { aktionen[befehl](); } else { navigieren(befehl); }
            return;
        }
        if (befehl.aktion) { const fn = aktionen[befehl.aktion]; if (fn) { fn(); } } else if (befehl.ziel !== null && befehl.ziel !== undefined) { navigieren(befehl.ziel); }
    };

    // Alt+Nummer: Ziffern sammeln, solange Alt gehalten wird
    let ziffern = '';
    let altVerbraucht = false;   // Alt-Druck hat Ziffern oder Esc gesehen: Loslassen nicht an den Browser weitergeben (Menüleiste)
    let anzeige = null;
    let letzteZiffer = 0;
    let anzeigeZeit = 0;
    const anzeigen = (text) => {
        if (!anzeige) {
            anzeige = document.createElement('div');
            anzeige.className = 'webkern-nummer';
            anzeige.setAttribute('role', 'status');
            anzeige.setAttribute('aria-live', 'polite');
            document.body.appendChild(anzeige);
        }
        clearTimeout(anzeigeZeit);
        anzeige.textContent = text;
        anzeige.hidden = false;
    };
    const verbergen = (nachMs) => {
        clearTimeout(anzeigeZeit);
        if (!anzeige) { return; }
        if (nachMs) { anzeigeZeit = setTimeout(() => { anzeige.hidden = true; }, nachMs); } else { anzeige.hidden = true; }
    };
    const nummerBefehl = (n) => lesen().nummern.find((b) => b.nummer === n);
    const nummerText = (text) => {
        const n = parseInt(text, 10);
        const b = nummerBefehl(n);
        return b ? text('ansicht', n, b.titel) : text('keineAnsicht', n);
    };
    const zuruecksetzen = () => { ziffern = ''; verbergen(); };
    const istAltZiffer = (e) => e.altKey && !e.ctrlKey && !e.metaKey && !e.shiftKey
        && !(e.getModifierState && e.getModifierState('AltGraph')) && /^Digit[0-9]$/.test(e.code);

    document.addEventListener('keyup', (e) => {
        if (e.key !== 'Alt') { return; }
        if (altVerbraucht) { e.preventDefault(); }
        altVerbraucht = false;
        if (!ziffern) { return; }
        const n = parseInt(ziffern, 10);
        ziffern = '';
        const b = nummerBefehl(n);
        if (b) { verbergen(); ausfuehren(b); } else { anzeigen(text('keineAnsicht', n)); verbergen(1500); }
    });
    window.addEventListener('blur', () => { altVerbraucht = false; zuruecksetzen(); });

    document.addEventListener('keydown', (e) => {
        if (ziffern && e.key === 'Escape') { e.preventDefault(); altVerbraucht = true; zuruecksetzen(); return; }
        if (e.defaultPrevented || e.isComposing) { return; }
        // Ohne Daten (z. B. Spiel- oder Gastansicht einer Single-Page-App) greift kein Kürzel, auch „?“ nicht
        if (!document.getElementById('webkern-daten')) { return; }
        const d = lesen();
        const tippt = schreibt();

        if (e.key === 'Alt' && !e.repeat) { zuruecksetzen(); return; }   // neuer Alt-Druck: neue Nummer
        if (istAltZiffer(e) && !tippt && !(dialog && dialog.open) && d.nummern.length > 0) {
            e.preventDefault();
            altVerbraucht = true;
            if (e.repeat) { return; }
            // Rest einer früheren Eingabe ohne Loslassen (Fokuswechsel, Fernsteuerung) nicht weiterführen
            if (Date.now() - letzteZiffer > 2000) { ziffern = ''; }
            letzteZiffer = Date.now();
            ziffern = (ziffern + e.code.slice(5)).slice(0, 4);
            anzeigen(nummerText(ziffern));
            return;
        }
        if (e.repeat) { return; }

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

    // Sprachwähler und andere Formulare: Auswahl schickt das Formular ab (ohne Inline-Skript)
    document.addEventListener('change', (e) => {
        const el = e.target;
        if (el instanceof HTMLSelectElement && el.hasAttribute('data-webkern-absenden') && el.form) { el.form.requestSubmit(); }
    });

    // Oberflächen ohne Blazor: Texte der aktuellen Sprache (MapWebkernSprachen, GET …/texte) laden und nachschlagen
    let katalog = null;
    const texteLaden = async (adresse = 'webkern/sprache/texte') => {
        const antwort = await fetch(adresse, { credentials: 'same-origin' });
        katalog = await antwort.json();
        document.documentElement.lang = katalog.sprache;
        document.documentElement.dir = katalog.richtung;
        return katalog;
    };
    const t = (deutscherText, ...werte) => {
        const formen = katalog && katalog.texte ? katalog.texte[deutscherText] : null;
        const roh = formen && formen[0] ? formen[0] : deutscherText;
        return roh.replace(/\{(\d+)\}/g, (m, i) => (werte[i] === undefined ? m : String(werte[i])));
    };

    window.webkern = Object.freeze({
        texteLaden,
        t,
        ausfuehren,
        aktion: (name, fn) => { aktionen[name] = fn; },
        uebersicht,
        sucheFokussieren,
    });
})();
