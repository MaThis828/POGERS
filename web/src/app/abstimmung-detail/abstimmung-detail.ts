import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AbstimmungDetail } from '../abstimmung';
import { AbstimmungService } from '../abstimmung.service';
import { FilterKriterium, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { ergebnisText } from '../person';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

/** Abstimmungsseite mit Ergebnis je Fraktion und allen Einzelstimmen. */
@Component({
  selector: 'app-abstimmung-detail',
  imports: [DatePipe, FormsModule, RouterLink, SpaltenFilter],
  templateUrl: './abstimmung-detail.html',
  styleUrl: './abstimmung-detail.css',
})
export class AbstimmungDetailSeite implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(AbstimmungService);

  readonly abstimmung = signal<AbstimmungDetail | null>(null);
  readonly stimmen = computed(() => this.abstimmung()?.stimmen ?? []);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);

  readonly suche = signal('');
  readonly filterNachname = signal<FilterKriterium | null>(null);
  readonly filterVorname = signal<FilterKriterium | null>(null);
  readonly filterFraktion = signal<FilterKriterium | null>(null);
  readonly filterStimme = signal<FilterKriterium | null>(null);

  readonly nachnameWerte = spaltenwerte(this.stimmen, (s) => s.nachname);
  readonly vornameWerte = spaltenwerte(this.stimmen, (s) => s.vorname);
  readonly fraktionWerte = spaltenwerte(this.stimmen, (s) => s.fraktion);
  readonly stimmeWerte = spaltenwerte(this.stimmen, (s) => ergebnisText(s.ergebnis));
  readonly ergebnisText = ergebnisText;

  readonly sichtbareStimmen = computed(() => {
    const suche = this.suche();

    return this.stimmen().filter(
      (s) =>
        (suche.trim() === '' ||
          [s.nachname, s.vorname, s.fraktion, ergebnisText(s.ergebnis)].some((w) =>
            enthaelt(w, suche),
          )) &&
        passtKriterium(s.nachname, this.filterNachname(), 'text') &&
        passtKriterium(s.vorname, this.filterVorname(), 'text') &&
        passtKriterium(s.fraktion, this.filterFraktion(), 'text') &&
        passtKriterium(ergebnisText(s.ergebnis), this.filterStimme(), 'text'),
    );
  });

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.fehler.set('Ungültige Abstimmungs-ID.');
      return;
    }

    this.laedt.set(true);
    this.service.getAbstimmung(id).subscribe({
      next: (abstimmung) => {
        this.abstimmung.set(abstimmung);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set('Die Abstimmung konnte nicht geladen werden. Läuft die API auf Port 5080?');
        this.laedt.set(false);
      },
    });
  }
}
