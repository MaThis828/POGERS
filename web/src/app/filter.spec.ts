import { FilterKriterium, datumDeutsch, passtKriterium } from './filter';

function kriterium(operator: FilterKriterium['operator'], wert: string): FilterKriterium {
  return { operator, wert, abrufart: 'haeufigste' };
}

describe('passtKriterium', () => {
  it('laesst ohne Kriterium alles durch', () => {
    expect(passtKriterium('Scholz', null, 'text')).toBe(true);
    expect(passtKriterium('Scholz', kriterium('enthaelt', ''), 'text')).toBe(true);
  });

  it('vergleicht Text ohne Beachtung der Grossschreibung', () => {
    expect(passtKriterium('Scholz', kriterium('enthaelt', 'SCH'), 'text')).toBe(true);
    expect(passtKriterium('Scholz', kriterium('gleich', 'scholz'), 'text')).toBe(true);
    expect(passtKriterium('Scholz', kriterium('ungleich', 'Merz'), 'text')).toBe(true);
    expect(passtKriterium('Scholz', kriterium('beginnt', 'sch'), 'text')).toBe(true);
    expect(passtKriterium('Scholz', kriterium('endet', 'olz'), 'text')).toBe(true);
  });

  it('vergleicht Zahlen numerisch', () => {
    expect(passtKriterium(316, kriterium('groesser', '300'), 'zahl')).toBe(true);
    expect(passtKriterium(316, kriterium('kleiner', '300'), 'zahl')).toBe(false);
    expect(passtKriterium(316, kriterium('groesserGleich', '316'), 'zahl')).toBe(true);
    expect(passtKriterium(316, kriterium('kleinerGleich', '316'), 'zahl')).toBe(true);
    expect(passtKriterium(316, kriterium('gleich', '316'), 'zahl')).toBe(true);
    expect(passtKriterium(316, kriterium('enthaelt', '1'), 'zahl')).toBe(true);
    expect(passtKriterium(null, kriterium('gleich', '0'), 'zahl')).toBe(false);
  });

  it('vergleicht Daten auch in deutscher Schreibweise', () => {
    expect(passtKriterium('2026-11-27', kriterium('am', '27.11.2026'), 'datum')).toBe(true);
    expect(passtKriterium('2026-11-27', kriterium('vor', '28.11.2026'), 'datum')).toBe(true);
    expect(passtKriterium('2026-11-27', kriterium('nach', '28.11.2026'), 'datum')).toBe(false);
    expect(passtKriterium('2026-11-27', kriterium('enthaelt', '27.11.'), 'datum')).toBe(true);
  });

  it('formatiert Iso-Daten deutsch', () => {
    expect(datumDeutsch('2026-11-27')).toBe('27.11.2026');
  });
});
