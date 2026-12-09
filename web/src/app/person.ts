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
