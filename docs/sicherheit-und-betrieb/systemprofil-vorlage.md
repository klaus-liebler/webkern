# Vorlage: Sicherheit und Betrieb im System

Jedes System, das webkern nutzt, hat genau eine Seite `docs/sicherheit-und-betrieb.md` nach dieser Vorlage. Sie wiederholt das
[Zielbild](zielbild.md) nicht, sondern verweist darauf und enthält nur zwei Dinge: das **Systemprofil** (was in diesem System
anders ist) und den **Ist-Stand** je [Anforderung](anforderungen.md).

```markdown
# <System> – Sicherheit und Betrieb

> Zielbild, Anforderungen und Präsentation für alle Systeme stehen in webkern:
> [Zielbild](https://github.com/klaus-liebler/webkern/blob/main/docs/sicherheit-und-betrieb/zielbild.md) ·
> [Anforderungen](https://github.com/klaus-liebler/webkern/blob/main/docs/sicherheit-und-betrieb/anforderungen.md) ·
> [Präsentation (PDF)](https://github.com/klaus-liebler/webkern/blob/main/docs/praesentation/sicherheit-datenschutz-betrieb/sicherheit-datenschutz-betrieb.pdf)
> Diese Seite nennt nur, was in <System> anders ist, und wie weit das Zielbild umgesetzt ist.

## Systemprofil

| Punkt | In <System> |
|---|---|
| Öffentliche Teile | … (bleiben bei Netzbeschränkung erreichbar, WK-106) |
| Typischer Identitätsdienst | … |
| Privilegierte Rollen (zweiter Faktor Pflicht, WK-308) | … |
| Vier-Augen-Schritte (WK-314) | … |
| Mandanten (WK-402) | … (Instanz/Datenbank je Mandant oder Row-Level Security) |
| Besonders schutzbedürftige Daten (WK-401, WK-403) | … |
| Löschfristen nach (WK-409) | … (Fach- und Landesrecht) |
| Freigeschaltete Fremddienste (WK-107) | … oder „keine“ |

## Ist-Stand

Stand: <Datum>, abgeglichen mit Code und Konfiguration im Repository (nicht mit einem laufenden Server).
✅ umgesetzt · ⚠️ teilweise · ❌ nicht umgesetzt

### 1. Infrastruktur
| Nr. | Stand | Umsetzung / offen |
|---|---|---|
| WK-101 | ✅ | … |

### 2. Webschutz … 6. Audit (gleiche Tabelle)

## Lücken

Offene Punkte stehen als Anforderungen in der Spezifikation (Nummer, Verweis auf die WK-Nummer).
```

Regeln:

- Keine Hostnamen, Server oder Installationen einzelner Betreiber; der Ist-Stand beschreibt Code und Konfiguration im Repository.
- Jede WK-Nummer erscheint genau einmal. Was für das System nicht gilt, steht mit „entfällt“ und Begründung da.
- Systemeigene Zusatzmaßnahmen (z. B. Gerätezertifikate, Signaturen) stehen im Ist-Stand am Ende des passenden Abschnitts als
  eigene Zeile ohne WK-Nummer.
