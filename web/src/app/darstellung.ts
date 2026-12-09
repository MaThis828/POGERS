/** Farben und Kurzformen, die mehrere Ansichten gemeinsam nutzen. */
import { VoteResult } from './person';

const PARTEI_FARBEN: Record<string, string> = {
  'CDU/CSU': '#1f2937',
  SPD: '#dc2626',
  'BÜNDNIS 90/DIE GRÜNEN': '#15803d',
  AfD: '#2563eb',
  'DIE LINKE': '#be185d',
  BSW: '#7c3aed',
  Fraktionslos: '#94a3b8',
};

const PARTEI_KURZFORMEN: Record<string, string> = {
  'CDU/CSU': 'CDU/CSU',
  'BÜNDNIS 90/DIE GRÜNEN': 'GRÜNE',
  'DIE LINKE': 'LINKE',
  Fraktionslos: 'Fraktionslos',
};

export const ERGEBNIS_FARBEN: Record<VoteResult, string> = {
  Ja: '#15803d',
  Nein: '#dc2626',
  Enthaltung: '#94a3b8',
  Ungueltig: '#cbd5e1',
  NichtAbgegeben: '#e2e8f0',
};

/** Liefert die Farbe einer Fraktion, auch bei unbekannten Namen. */
export function parteifarbe(fraktion: string | null | undefined): string {
  return PARTEI_FARBEN[fraktion ?? ''] ?? '#64748b';
}

/** Kürzt lange Fraktionsnamen für enge Stellen. */
export function parteikurz(fraktion: string | null | undefined): string {
  if (!fraktion) {
    return 'Fraktionslos';
  }
  return PARTEI_KURZFORMEN[fraktion] ?? fraktion;
}

/** Formatiert ganze Zahlen mit deutschem Tausenderpunkt. */
export function zahl(wert: number | null | undefined): string {
  return new Intl.NumberFormat('de-DE').format(wert ?? 0);
}

/** Prozentwert mit hoechstens einer Nachkommastelle. */
export function prozent(teil: number, gesamt: number): number {
  return gesamt === 0 ? 0 : Math.round((teil / gesamt) * 1000) / 10;
}

/** Zwei Buchstaben für den Avatar. */
export function initialen(vorname: string, nachname: string): string {
  return `${vorname.charAt(0)}${nachname.charAt(0)}`.toUpperCase();
}

/** Formatiert ein Iso-Datum als 27. November 2026. */
export function datumLang(iso: string): string {
  const [jahr, monat, tag] = iso.split('-').map(Number);
  return new Intl.DateTimeFormat('de-DE', {
    day: '2-digit',
    month: 'long',
    year: 'numeric',
  }).format(new Date(jahr, monat - 1, tag));
}

/** Formatiert ein Iso-Datum als 27.11.2026. */
export function datumKurz(iso: string): string {
  const [jahr, monat, tag] = iso.split('-');
  return jahr && monat && tag ? `${tag}.${monat}.${jahr}` : iso;
}
