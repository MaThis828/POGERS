import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { parteifarbe, zahl } from '../darstellung';
import { FilterKriterium, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { Fraktion } from '../fraktion';
import { FraktionService } from '../fraktion.service';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

/** Fraktionen mit Mitgliedern, Sitzen und Verweis auf die gefilterte Personenliste. */
@Component({
  selector: 'app-fraktion-list',
  imports: [FormsModule, RouterLink, SpaltenFilter],
  templateUrl: './fraktion-list.html',
  styleUrl: './fraktion-list.css',
})
export class FraktionListe implements OnInit {
  private readonly service = inject(FraktionService);

  readonly wahlperiode = 21;
  readonly fraktionen = signal<Fraktion[]>([]);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);

  readonly suche = signal('');
  readonly filterName = signal<FilterKriterium | null>(null);
  readonly filterKurzform = signal<FilterKriterium | null>(null);
  readonly filterMitglieder = signal<FilterKriterium | null>(null);
  readonly filterSitze = signal<FilterKriterium | null>(null);

  readonly nameWerte = spaltenwerte(this.fraktionen, (f) => f.name);
  readonly kurzformWerte = spaltenwerte(this.fraktionen, (f) => f.kurzform);
  readonly mitgliederWerte = spaltenwerte(this.fraktionen, (f) => f.mitglieder);
  readonly sitzeWerte = spaltenwerte(this.fraktionen, (f) => f.sitze);

  readonly zahl = zahl;
  readonly parteifarbe = parteifarbe;

  readonly sitzGesamt = computed(() =>
    this.fraktionen().reduce((summe, fraktion) => summe + fraktion.sitze, 0),
  );

  readonly sitzverteilung = computed(() => {
    const gesamt = this.sitzGesamt() || 1;

    return this.fraktionen().map((fraktion) => ({
      ...fraktion,
      farbe: parteifarbe(fraktion.name),
      anteil: (fraktion.sitze / gesamt) * 100,
    }));
  });

  readonly sichtbareFraktionen = computed(() => {
    const suche = this.suche();

    return this.fraktionen().filter(
      (f) =>
        (suche.trim() === '' ||
          [f.name, f.kurzform, f.mitglieder, f.sitze].some((w) => enthaelt(w, suche))) &&
        passtKriterium(f.name, this.filterName(), 'text') &&
        passtKriterium(f.kurzform, this.filterKurzform(), 'text') &&
        passtKriterium(f.mitglieder, this.filterMitglieder(), 'zahl') &&
        passtKriterium(f.sitze, this.filterSitze(), 'zahl'),
    );
  });

  ngOnInit(): void {
    this.laedt.set(true);

    this.service.getFraktionen(this.wahlperiode).subscribe({
      next: (fraktionen) => {
        this.fraktionen.set(fraktionen);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set(
          'Die Fraktionen konnten nicht geladen werden. Läuft die API auf Port 5080?',
        );
        this.laedt.set(false);
      },
    });
  }
}
