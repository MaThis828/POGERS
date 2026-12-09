import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { AbstimmungListe } from './abstimmung-list';

describe('AbstimmungListe', () => {
  let httpMock: HttpTestingController;

  const abstimmung = {
    id: 96,
    datum: '2026-11-27',
    titel: 'Bundeshaushalt 2027',
    wahlperiode: 21,
    sitzungsnr: 113,
    themen: ['Steuern und Abgaben'],
    angenommen: true,
    ja: 316,
    nein: 260,
    enthaltung: 2,
    ungueltig: 0,
    nichtAbgegeben: 52,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AbstimmungListe],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('fragt die Abstimmungen an und verlinkt den Titel', () => {
    const fixture = TestBed.createComponent(AbstimmungListe);
    fixture.detectChanges();

    const anfrage = httpMock.expectOne((r) => r.url === '/api/abstimmungen');
    expect(anfrage.request.params.get('wahlperiode')).toBe('21');
    anfrage.flush([abstimmung]);
    fixture.detectChanges();

    const link = (fixture.nativeElement as HTMLElement).querySelector('tbody a');
    expect(link?.textContent).toContain('Bundeshaushalt 2027');
    expect(link?.getAttribute('href')).toBe('/abstimmungen/96');
  });

  it('filtert spaltenbezogen nach Titel', () => {
    const fixture = TestBed.createComponent(AbstimmungListe);
    fixture.detectChanges();
    httpMock.expectOne((r) => r.url === '/api/abstimmungen').flush([abstimmung]);

    fixture.componentInstance.filterTitel.set({
      operator: 'enthaelt',
      wert: 'haushalt',
      abrufart: 'haeufigste',
    });

    expect(fixture.componentInstance.sichtbareAbstimmungen()).toEqual([abstimmung]);
  });

  it('filtert nach angenommen', () => {
    const fixture = TestBed.createComponent(AbstimmungListe);
    fixture.detectChanges();
    httpMock.expectOne((r) => r.url === '/api/abstimmungen').flush([abstimmung]);

    fixture.componentInstance.filterAngenommen.set({
      operator: 'gleich',
      wert: 'nein',
      abrufart: 'haeufigste',
    });

    expect(fixture.componentInstance.sichtbareAbstimmungen()).toEqual([]);
  });

  it('zeigt einen Fehler, wenn die API nicht erreichbar ist', () => {
    const fixture = TestBed.createComponent(AbstimmungListe);
    fixture.detectChanges();

    httpMock.expectOne((r) => r.url === '/api/abstimmungen').error(new ProgressEvent('error'));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.fehler')?.textContent).toContain(
      'Port 5080',
    );
  });
});
