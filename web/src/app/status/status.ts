import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { zahl } from '../darstellung';
import { Datenstand } from '../datenstand';
import { StatusService } from '../status.service';

/** Zeigt Datenstand und Mengen aus /api/status. */
@Component({
  selector: 'app-status',
  imports: [DatePipe],
  templateUrl: './status.html',
  styleUrl: './status.css',
})
export class DatenstandSeite implements OnInit {
  private readonly service = inject(StatusService);

  readonly wahlperiode = 21;
  readonly datenstand = signal<Datenstand | null>(null);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);
  readonly zahl = zahl;

  ngOnInit(): void {
    this.laedt.set(true);

    this.service.getDatenstand(this.wahlperiode).subscribe({
      next: (datenstand) => {
        this.datenstand.set(datenstand);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set('Der Datenstand konnte nicht geladen werden. Läuft die API auf Port 5080?');
        this.laedt.set(false);
      },
    });
  }
}
