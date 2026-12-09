import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { initialen, parteifarbe } from '../darstellung';
import { FilterKriterium, datumDeutsch, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { PersonDetail, PersonStimme, VoteResult, ergebnisText } from '../person';
import { PersonService } from '../person.service';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

/** Personenseite mit Stammdaten und Abstimmungsverhalten. */
@Component({
  selector: 'app-person-detail',
  imports: [DatePipe, FormsModule, RouterLink, SpaltenFilter],
  templateUrl: './person-detail.html',
  styleUrl: './person-detail.css',
})
export class PersonDetailSeite implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(PersonService);

  readonly wahlperiode = 21;
  readonly person = signal<PersonDetail | null>(null);
  readonly stimmen = signal<PersonStimme[]>([]);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);

  readonly suche = signal('');
  readonly filterDatum = signal<FilterKriterium | null>(null);
  readonly filterTitel = signal<FilterKriterium | null>(null);
  readonly filterStimme = signal<FilterKriterium | null>(null);
  readonly filterMehrheit = signal<FilterKriterium | null>(null);
  readonly filterAbweichend = signal<FilterKriterium | null>(null);

  readonly datumWerte = spaltenwerte(this.stimmen, (s) => datumDeutsch(s.datum));
  readonly titelWerte = spaltenwerte(this.stimmen, (s) => s.titel);
  readonly stimmeWerte = spaltenwerte(this.stimmen, (s) => ergebnisText(s.ergebnis));
  readonly mehrheitWerte = spaltenwerte(this.stimmen, (s) => ergebnisText(s.fraktionsmehrheit));
  readonly ergebnisText = ergebnisText;
  readonly abweichendWerte = spaltenwerte(this.stimmen, (s) => (s.abweichend ? 'ja' : 'nein'));

  readonly sichtbareStimmen = computed(() => {
    const suche = this.suche();

    return this.stimmen().filter((stimme) => {
      const datum = datumDeutsch(stimme.datum);
      const abweichend = stimme.abweichend ? 'ja' : 'nein';

      return (
        (suche.trim() === '' ||
          [
            stimme.titel,
            datum,
            ergebnisText(stimme.ergebnis),
            ergebnisText(stimme.fraktionsmehrheit),
            abweichend,
          ].some((w) => enthaelt(w, suche))) &&
        passtKriterium(stimme.datum, this.filterDatum(), 'datum') &&
        passtKriterium(stimme.titel, this.filterTitel(), 'text') &&
        passtKriterium(ergebnisText(stimme.ergebnis), this.filterStimme(), 'text') &&
        passtKriterium(ergebnisText(stimme.fraktionsmehrheit), this.filterMehrheit(), 'text') &&
        passtKriterium(abweichend, this.filterAbweichend(), 'text')
      );
    });
  });

  readonly teilnahmeAnteil = computed(() => this.person()?.anwesenheitProzent ?? 0);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.fehler.set('Ungültige Personen-ID.');
      return;
    }

    this.laedt.set(true);
    forkJoin({
      person: this.service.getPerson(id, this.wahlperiode),
      stimmen: this.service.getStimmen(id, this.wahlperiode),
    }).subscribe({
      next: ({ person, stimmen }) => {
        this.person.set(person);
        this.stimmen.set(stimmen);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set('Die Person konnte nicht geladen werden. Läuft die API auf Port 5080?');
        this.laedt.set(false);
      },
    });
  }

  farbe(fraktion: string | null): string {
    return parteifarbe(fraktion);
  }

  initialen(person: PersonDetail): string {
    return initialen(person.vorname, person.nachname);
  }

  stimmKlasse(ergebnis: VoteResult | null): string {
    switch (ergebnis) {
      case 'Ja':
        return 'ja';
      case 'Nein':
        return 'nein';
      case 'Enthaltung':
        return 'enthaltung';
      default:
        return 'neutral';
    }
  }

  stimmKurz(ergebnis: VoteResult | null): string {
    if (ergebnis === 'NichtAbgegeben') {
      return 'n. abg.';
    }
    if (ergebnis === 'Ungueltig') {
      return 'ungültig';
    }
    return ergebnisText(ergebnis);
  }

  abweichendText(abweichend: boolean): string {
    return abweichend ? 'Ja' : 'Nein';
  }
}
