import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { AbstimmungDetailSeite } from './abstimmung-detail';

describe('AbstimmungDetailSeite', () => {
  let httpMock: HttpTestingController;

  const detail = {
    id: 96,
    datum: '2026-11-27',
    titel: 'Bundeshaushalt 2027',
    wahlperiode: 21,
    sitzungsnr: 113,
    quelleUrl: 'https://www.abgeordnetenwatch.de/bundestag/abstimmungen/1',
    erklaerung: null,
    themen: ['Steuern und Abgaben'],
    angenommen: true,
    vorgang: null,
    ergebnisJeFraktion: [
      { fraktion: 'SPD', ja: 120, nein: 5, enthaltung: 0, ungueltig: 0, nichtAbgegeben: 0 },
    ],
    stimmen: [
      { personId: 1, vorname: 'Olaf', nachname: 'Scholz', fraktion: 'SPD', ergebnis: 'Ja' },
      { personId: 2, vorname: 'Alice', nachname: 'Weidel', fraktion: 'AfD', ergebnis: 'Nein' },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AbstimmungDetailSeite],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '96' }) } },
        },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('laedt die Abstimmung und filtert Stimmen nach Fraktion', () => {
    const fixture = TestBed.createComponent(AbstimmungDetailSeite);
    fixture.detectChanges();

    httpMock.expectOne('/api/abstimmungen/96').flush(detail);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('h1')?.textContent).toContain(
      'Bundeshaushalt 2027',
    );

    fixture.componentInstance.filterFraktion.set({
      operator: 'gleich',
      wert: 'AfD',
      abrufart: 'haeufigste',
    });
    fixture.detectChanges();
    const zeilen = (fixture.nativeElement as HTMLElement).querySelectorAll(
      '.stimmen-tabelle tbody tr',
    );
    expect(zeilen.length).toBe(1);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('1 von 2 Stimmen');
  });
});
