import { ergebnisText } from './person';

describe('ergebnisText', () => {
  it('übersetzt die API-Werte in Anzeigetexte', () => {
    expect(ergebnisText('Ungueltig')).toBe('Ungültig');
    expect(ergebnisText('NichtAbgegeben')).toBe('Nicht abgegeben');
    expect(ergebnisText(null)).toBe('');
  });
});
