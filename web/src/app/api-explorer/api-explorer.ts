import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../api.service';

interface Endpunkt {
  name: string;
  pfad: string;
  beschreibung: string;
  idNoetig: boolean;
}

/** Zeigt alle Api-Endpunkte und bettet die Json-Antwort in die Seite ein. */
@Component({
  selector: 'app-api-explorer',
  imports: [FormsModule],
  templateUrl: './api-explorer.html',
  styleUrl: './api-explorer.css',
})
export class ApiExplorer {
  private readonly api = inject(ApiService);

  readonly endpunkte: Endpunkt[] = [
    {
      name: 'Personen',
      pfad: '/api/personen',
      beschreibung: 'Abgeordnete der Wahlperiode, optional gefiltert nach Fraktion.',
      idNoetig: false,
    },
    {
      name: 'Person',
      pfad: '/api/personen/{id}',
      beschreibung: 'Stammdaten und Kennzahlen einer Person.',
      idNoetig: true,
    },
    {
      name: 'Stimmen einer Person',
      pfad: '/api/personen/{id}/stimmen',
      beschreibung: 'Abstimmungsverhalten einer Person, neueste zuerst.',
      idNoetig: true,
    },
    {
      name: 'Fraktionen',
      pfad: '/api/fraktionen',
      beschreibung: 'Fraktionen mit Kurzform, Mitgliedern und Sitzen.',
      idNoetig: false,
    },
    {
      name: 'Abstimmungen',
      pfad: '/api/abstimmungen',
      beschreibung: 'Alle namentlichen Abstimmungen, neueste zuerst.',
      idNoetig: false,
    },
    {
      name: 'Abstimmung',
      pfad: '/api/abstimmungen/{id}',
      beschreibung: 'Eine Abstimmung mit Ergebnis je Fraktion und allen Stimmen.',
      idNoetig: true,
    },
    {
      name: 'Status',
      pfad: '/api/status',
      beschreibung: 'Datenstand: letzter Import und Mengen.',
      idNoetig: false,
    },
  ];

  readonly gewaehlt = signal<Endpunkt | null>(null);
  readonly id = signal('1');
  readonly json = signal<string | null>(null);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);

  zeige(endpunkt: Endpunkt): void {
    this.gewaehlt.set(endpunkt);
    this.lade();
  }

  lade(): void {
    const endpunkt = this.gewaehlt();
    if (!endpunkt) {
      return;
    }

    let pfad = endpunkt.pfad;
    if (endpunkt.idNoetig) {
      const id = this.id().trim();
      if (!/^\d+$/.test(id)) {
        this.fehler.set('Bitte eine numerische Id eingeben.');
        this.json.set(null);
        return;
      }
      pfad = pfad.replace('{id}', id);
    }

    this.laedt.set(true);
    this.fehler.set(null);
    this.json.set(null);

    this.api.hole<unknown>(pfad).subscribe({
      next: (antwort) => {
        this.json.set(JSON.stringify(antwort, null, 2));
        this.laedt.set(false);
      },
      error: (fehler: HttpErrorResponse) => {
        this.fehler.set(
          `Die Api antwortete mit ${fehler.status} ${fehler.statusText}. Laeuft sie auf Port 5080?`,
        );
        this.laedt.set(false);
      },
    });
  }
}
