import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AbstimmungDetail, AbstimmungListItem } from './abstimmung';

/** Liest Abstimmungen aus der Api. */
@Injectable({ providedIn: 'root' })
export class AbstimmungService {
  private readonly http = inject(HttpClient);

  getAbstimmungen(wahlperiode: number): Observable<AbstimmungListItem[]> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<AbstimmungListItem[]>('/api/abstimmungen', { params });
  }

  getAbstimmung(id: number): Observable<AbstimmungDetail> {
    return this.http.get<AbstimmungDetail>(`/api/abstimmungen/${id}`);
  }
}
