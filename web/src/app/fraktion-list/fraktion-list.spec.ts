import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { FraktionListe } from './fraktion-list';

describe('FraktionListe', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FraktionListe],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('zeigt Fraktionen mit Sitzen', () => {
    const fixture = TestBed.createComponent(FraktionListe);
    fixture.detectChanges();

    httpMock
      .expectOne((r) => r.url === '/api/fraktionen')
      .flush([{ name: 'SPD', kurzform: 'spd', mitglieder: 125, sitze: 120 }]);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('SPD');
    expect(text).toContain('120');
  });
});
