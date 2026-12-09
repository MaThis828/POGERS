import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

/** Holt beliebige Api-Antworten fuer den Endpunkt-Explorer. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  hole<T>(pfad: string): Observable<T> {
    return this.http.get<T>(pfad);
  }
}
