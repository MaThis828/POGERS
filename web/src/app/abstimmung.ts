import { VoteResult } from './person';

/** Entspricht AbstimmungListItem im Backend. */
export interface AbstimmungListItem {
  id: number;
  datum: string;
  titel: string;
  wahlperiode: number;
  sitzungsnr: number | null;
  themen: string[];
  angenommen: boolean | null;
  ja: number;
  nein: number;
  enthaltung: number;
  ungueltig: number;
  nichtAbgegeben: number;
}

/** Entspricht AbstimmungDetail im Backend. */
export interface AbstimmungDetail {
  id: number;
  datum: string;
  titel: string;
  wahlperiode: number;
  sitzungsnr: number | null;
  quelleUrl: string | null;
  erklaerung: string | null;
  themen: string[];
  angenommen: boolean | null;
  vorgang: VorgangVerweis | null;
  ergebnisJeFraktion: FraktionsErgebnis[];
  stimmen: StimmeItem[];
}

/** Entspricht VorgangVerweis im Backend. */
export interface VorgangVerweis {
  id: number;
  titel: string;
  dipUrl: string;
}

/** Entspricht FraktionsErgebnis im Backend. */
export interface FraktionsErgebnis {
  fraktion: string;
  ja: number;
  nein: number;
  enthaltung: number;
  ungueltig: number;
  nichtAbgegeben: number;
}

/** Entspricht StimmeItem im Backend. Fraktion ist die zum Zeitpunkt der Abstimmung. */
export interface StimmeItem {
  personId: number;
  vorname: string;
  nachname: string;
  fraktion: string | null;
  ergebnis: VoteResult;
}
