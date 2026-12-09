import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Fraktion } from './fraktion';

/** Liest Fraktionen mit Mitgliedern und Sitzen aus der Api. */
@Injectable({ providedIn: 'root' })
export class FraktionService {
  private readonly http = inject(HttpClient);

  getFraktionen(wahlperiode: number): Observable<Fraktion[]> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<Fraktion[]>('/api/fraktionen', { params });
  }
}
