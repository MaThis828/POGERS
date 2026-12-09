/** Entspricht PersonListItem im Backend, Eigenschaften in camelCase. */
export interface Person {
  id: number;
  vorname: string;
  nachname: string;
  titel: string | null;
  fraktion: string | null;
}

/** Entspricht PersonDetail im Backend. */
export interface PersonDetail {
  id: number;
  vorname: string;
  nachname: string;
  titel: string | null;
  fraktion: string | null;
  abstimmungen: number;
  teilgenommen: number;
  anwesenheitProzent: number | null;
  abweichungen: number;
  ja: number;
  nein: number;
  enthaltung: number;
}

/** Entspricht VoteResult im Backend, wird als String serialisiert. */
export type VoteResult = 'Ja' | 'Nein' | 'Enthaltung' | 'Ungueltig' | 'NichtAbgegeben';

const ERGEBNIS_TEXTE: Record<VoteResult, string> = {
  Ja: 'Ja',
  Nein: 'Nein',
  Enthaltung: 'Enthaltung',
  Ungueltig: 'Ungültig',
  NichtAbgegeben: 'Nicht abgegeben',
};

/** Formatiert ein Ergebnis für die Anzeige; der API-Wert bleibt unverändert. */
export function ergebnisText(ergebnis: VoteResult | null | undefined): string {
  return ergebnis ? ERGEBNIS_TEXTE[ergebnis] : '';
}

/** Entspricht PersonStimmeItem im Backend. */
export interface PersonStimme {
  abstimmungId: number;
  datum: string;
  titel: string;
  ergebnis: VoteResult;
  fraktion: string | null;
  fraktionsmehrheit: VoteResult | null;
  abweichend: boolean;
}
