import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { initialen, parteifarbe } from '../darstellung';
import { FilterKriterium, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { Person } from '../person';
import { PersonService } from '../person.service';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

@Component({
  selector: 'app-person-list',
  imports: [FormsModule, RouterLink, SpaltenFilter],
  templateUrl: './person-list.html',
  styleUrl: './person-list.css',
})
export class PersonList implements OnInit {
  private readonly service = inject(PersonService);
  private readonly route = inject(ActivatedRoute);

  readonly wahlperiode = 21;
  readonly personen = signal<Person[]>([]);
  readonly fehler = signal<string | null>(null);
  readonly laedt = signal(false);

  readonly suche = signal('');
  readonly fraktionAuswahl = signal('');
  readonly filterNachname = signal<FilterKriterium | null>(null);
  readonly filterVorname = signal<FilterKriterium | null>(null);
  readonly filterTitel = signal<FilterKriterium | null>(null);
  readonly filterFraktion = signal<FilterKriterium | null>(null);

  readonly nachnameWerte = spaltenwerte(this.personen, (p) => p.nachname);
  readonly vornameWerte = spaltenwerte(this.personen, (p) => p.vorname);
  readonly titelWerte = spaltenwerte(this.personen, (p) => p.titel);

  // Fraktionen aus den geladenen Daten statt fester Liste
  readonly fraktionen = computed(() =>
    [
      ...new Set(
        this.personen()
          .map((p) => p.fraktion)
          .filter((f): f is string => f !== null),
      ),
    ].sort(),
  );

  // Gefiltert wird im Browser, die Liste ist mit rund 600 Personen klein genug
  readonly sichtbarePersonen = computed(() => {
    const suche = this.suche();
    const fraktion = this.fraktionAuswahl();

    return this.personen().filter(
      (p) =>
        (suche.trim() === '' ||
          [p.nachname, p.vorname, p.titel, p.fraktion].some((w) => enthaelt(w, suche))) &&
        (fraktion === '' || p.fraktion === fraktion) &&
        passtKriterium(p.nachname, this.filterNachname(), 'text') &&
        passtKriterium(p.vorname, this.filterVorname(), 'text') &&
        passtKriterium(p.titel, this.filterTitel(), 'text') &&
        passtKriterium(p.fraktion, this.filterFraktion(), 'text'),
    );
  });

  ngOnInit(): void {
    // Link aus der Fraktionsliste kann die Auswahl vorgeben
    const fraktion = this.route.snapshot.queryParamMap.get('fraktion');
    if (fraktion) {
      this.fraktionAuswahl.set(fraktion);
      this.filterFraktion.set({ operator: 'gleich', wert: fraktion, abrufart: 'haeufigste' });
    }

    this.laedt.set(true);

    this.service.getPersonen(this.wahlperiode).subscribe({
      next: (personen) => {
        this.personen.set(personen);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set('Die Personen konnten nicht geladen werden. Läuft die API auf Port 5080?');
        this.laedt.set(false);
      },
    });
  }

  farbe(fraktion: string | null): string {
    return parteifarbe(fraktion);
  }

  initialen(person: Person): string {
    return initialen(person.vorname, person.nachname);
  }
}
