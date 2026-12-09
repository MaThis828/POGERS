import { Signal, computed } from '@angular/core';

export type FilterTyp = 'text' | 'zahl' | 'datum';

export type FilterOperator =
  | 'enthaelt'
  | 'gleich'
  | 'ungleich'
  | 'beginnt'
  | 'endet'
  | 'groesser'
  | 'kleiner'
  | 'groesserGleich'
  | 'kleinerGleich'
  | 'am'
  | 'vor'
  | 'nach';

export type Abrufart = 'alle' | 'haeufigste' | 'anomalien';

/** Ein gesetzter Filter einer Tabellenspalte. */
export interface FilterKriterium {
  operator: FilterOperator;
  wert: string;
  abrufart: Abrufart;
}

export interface OperatorOption {
  wert: FilterOperator;
  label: string;
}

export interface AbrufartOption {
  wert: Abrufart;
  label: string;
}

export const OPERATOREN: Record<FilterTyp, OperatorOption[]> = {
  text: [
    { wert: 'enthaelt', label: 'Enthaelt' },
    { wert: 'gleich', label: 'Ist gleich' },
    { wert: 'ungleich', label: 'Ist ungleich' },
    { wert: 'beginnt', label: 'Beginnt mit' },
    { wert: 'endet', label: 'Endet mit' },
  ],
  zahl: [
    { wert: 'enthaelt', label: 'Enthaelt' },
    { wert: 'gleich', label: 'Ist gleich' },
    { wert: 'ungleich', label: 'Ist ungleich' },
    { wert: 'groesser', label: 'Groesser als' },
    { wert: 'kleiner', label: 'Kleiner als' },
    { wert: 'groesserGleich', label: 'Mindestens' },
    { wert: 'kleinerGleich', label: 'Hoechstens' },
  ],
  datum: [
    { wert: 'enthaelt', label: 'Enthaelt' },
    { wert: 'am', label: 'Am' },
    { wert: 'vor', label: 'Vor' },
    { wert: 'nach', label: 'Nach' },
  ],
};

export const ABRUFARTEN: AbrufartOption[] = [
  { wert: 'alle', label: 'Alle Werte' },
  { wert: 'haeufigste', label: 'Haeufigste Werte' },
  { wert: 'anomalien', label: 'Anomalien' },
];

/** Vergleicht Text ohne Beachtung der Gross-/Kleinschreibung. Ein leerer Filter passt immer. */
export function enthaelt(wert: string | number | null | undefined, filter: string): boolean {
  const gesucht = normalisiere(filter);
  return gesucht === '' || normalisiere(wert).includes(gesucht);
}

/** Formatiert ein Iso-Datum (2026-11-27) als 27.11.2026. */
export function datumDeutsch(iso: string): string {
  const [jahr, monat, tag] = iso.split('-');
  return jahr && monat && tag ? `${tag}.${monat}.${jahr}` : iso;
}

/** Liefert die Werte einer Spalte als Text, damit der Filter sie als Vorschlaege nutzen kann. */
export function spaltenwerte<T>(
  quelle: Signal<readonly T[]>,
  waehler: (eintrag: T) => string | number | null | undefined,
) {
  return computed(() =>
    quelle().map((eintrag) => {
      const wert = waehler(eintrag);
      return wert === null || wert === undefined ? '' : String(wert);
    }),
  );
}

/** Prueft einen Zellwert gegen ein Filterkriterium. */
export function passtKriterium(
  wert: string | number | null | undefined,
  kriterium: FilterKriterium | null,
  typ: FilterTyp,
): boolean {
  if (!kriterium || kriterium.wert.trim() === '') {
    return true;
  }

  if (wert === null || wert === undefined || String(wert).trim() === '') {
    return false;
  }

  const links = normalisiere(wert);
  const rechts = normalisiere(kriterium.wert);

  if (typ === 'zahl') {
    const a = zahl(wert);
    const b = zahl(kriterium.wert);

    switch (kriterium.operator) {
      case 'gleich':
        return a === b;
      case 'ungleich':
        return a !== b;
      case 'groesser':
        return a > b;
      case 'kleiner':
        return a < b;
      case 'groesserGleich':
        return a >= b;
      case 'kleinerGleich':
        return a <= b;
      default:
        break;
    }
  }

  if (typ === 'datum') {
    const a = datumIso(wert);
    const b = datumIso(kriterium.wert);

    switch (kriterium.operator) {
      case 'am':
        return a === b;
      case 'vor':
        return a < b;
      case 'nach':
        return a > b;
      case 'enthaelt':
        return normalisiere(a).includes(rechts) || normalisiere(datumDeutsch(a)).includes(rechts);
      default:
        break;
    }
  }

  switch (kriterium.operator) {
    case 'gleich':
      return links === rechts;
    case 'ungleich':
      return links !== rechts;
    case 'beginnt':
      return links.startsWith(rechts);
    case 'endet':
      return links.endsWith(rechts);
    default:
      return links.includes(rechts);
  }
}

function normalisiere(wert: string | number | null | undefined): string {
  return String(wert ?? '')
    .trim()
    .toLocaleLowerCase('de');
}

function zahl(wert: string | number | null | undefined): number {
  return Number(
    String(wert ?? '')
      .replace(/\s/g, '')
      .replace(',', '.'),
  );
}

/** Wandelt ein Iso- oder deutsches Datum in YYYY-MM-DD um; sonst unveraendert. */
function datumIso(wert: string | number | null | undefined): string {
  const text = String(wert ?? '').trim();
  const deutsch = /^(\d{1,2})\.(\d{1,2})\.(\d{4})$/.exec(text);

  if (deutsch) {
    return `${deutsch[3]}-${deutsch[2].padStart(2, '0')}-${deutsch[1].padStart(2, '0')}`;
  }

  return text;
}
