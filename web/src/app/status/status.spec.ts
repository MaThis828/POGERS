import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DatenstandSeite } from './status';

describe('DatenstandSeite', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DatenstandSeite],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('zeigt Mengen und letzten Import', () => {
    const fixture = TestBed.createComponent(DatenstandSeite);
    fixture.detectChanges();

    httpMock
      .expectOne((r) => r.url === '/api/status')
      .flush({
        letzterImport: '2026-12-04T15:09:32Z',
        abstimmungen: 96,
        stimmen: 60475,
        abgeordnete: 639,
      });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('96');
    expect(text).toContain('60.475');
    expect(text).toContain('639');
  });
});
