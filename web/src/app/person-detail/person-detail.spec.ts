import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { PersonDetailSeite } from './person-detail';

describe('PersonDetailSeite', () => {
  let httpMock: HttpTestingController;
  let routeId: string;

  const routeStub = {
    get snapshot() {
      return { paramMap: convertToParamMap({ id: routeId }) };
    },
  };

  beforeEach(async () => {
    routeId = '1';

    await TestBed.configureTestingModule({
      imports: [PersonDetailSeite],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: routeStub },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('laedt Person und Stimmen und zeigt den Namen', () => {
    const fixture = TestBed.createComponent(PersonDetailSeite);
    fixture.detectChanges();

    httpMock
      .expectOne((r) => r.url === '/api/personen/1')
      .flush({
        id: 1,
        vorname: 'Olaf',
        nachname: 'Scholz',
        titel: null,
        fraktion: 'SPD',
        abstimmungen: 96,
        teilgenommen: 90,
        anwesenheitProzent: 93.8,
        abweichungen: 2,
        ja: 60,
        nein: 20,
        enthaltung: 10,
      });
    httpMock.expectOne((r) => r.url === '/api/personen/1/stimmen').flush([]);
    fixture.detectChanges();

    const ueberschrift = (fixture.nativeElement as HTMLElement).querySelector('h1')?.textContent;
    expect(ueberschrift).toContain('Olaf Scholz');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('93.8 %');
  });

  it('zeigt einen Fehler bei ungueltiger Id', () => {
    routeId = 'abc';

    const fixture = TestBed.createComponent(PersonDetailSeite);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.fehler')?.textContent).toContain(
      'Ungueltige Personen-Id',
    );
  });
});
