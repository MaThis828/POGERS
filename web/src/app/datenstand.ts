/** Entspricht Datenstand im Backend. */
export interface Datenstand {
  letzterImport: string | null;
  abstimmungen: number;
  stimmen: number;
  abgeordnete: number;
}
