import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Datenstand } from './datenstand';

/** Liest den Datenstand fuer Startseite und Fusszeile. */
@Injectable({ providedIn: 'root' })
export class StatusService {
  private readonly http = inject(HttpClient);

  getDatenstand(wahlperiode: number): Observable<Datenstand> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<Datenstand>('/api/status', { params });
  }
}
