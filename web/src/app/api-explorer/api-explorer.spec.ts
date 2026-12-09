import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { By } from '@angular/platform-browser';
import { ApiExplorer } from './api-explorer';

describe('ApiExplorer', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApiExplorer],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('bettet die Json-Antwort in die Seite ein', () => {
    const fixture = TestBed.createComponent(ApiExplorer);
    fixture.detectChanges();

    const knopf = fixture.debugElement.queryAll(By.css('.endpunkte button'))[0];
    knopf.nativeElement.click();

    httpMock
      .expectOne('/api/personen')
      .flush([{ id: 1, vorname: 'Olaf', nachname: 'Scholz', titel: null, fraktion: 'SPD' }]);
    fixture.detectChanges();

    const json = (fixture.nativeElement as HTMLElement).querySelector('.json')?.textContent;
    expect(json).toContain('"vorname": "Olaf"');
  });

  it('setzt die Id in den Pfad ein', () => {
    const fixture = TestBed.createComponent(ApiExplorer);
    fixture.detectChanges();

    fixture.componentInstance.id.set('42');
    fixture.componentInstance.zeige(fixture.componentInstance.endpunkte[1]);

    httpMock.expectOne('/api/personen/42').flush({ id: 42, vorname: 'Test', nachname: 'Person' });
  });
});
