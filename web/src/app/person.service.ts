import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Person, PersonDetail, PersonStimme } from './person';

/** Liest Personen und ihr Abstimmungsverhalten aus der Api. */
@Injectable({ providedIn: 'root' })
export class PersonService {
  private readonly http = inject(HttpClient);

  getPersonen(wahlperiode: number): Observable<Person[]> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<Person[]>('/api/personen', { params });
  }

  getPerson(id: number, wahlperiode: number): Observable<PersonDetail> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<PersonDetail>(`/api/personen/${id}`, { params });
  }

  getStimmen(id: number, wahlperiode: number): Observable<PersonStimme[]> {
    const params = new HttpParams().set('wahlperiode', wahlperiode);
    return this.http.get<PersonStimme[]>(`/api/personen/${id}/stimmen`, { params });
  }
}
