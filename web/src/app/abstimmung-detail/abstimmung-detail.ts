import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AbstimmungDetail } from '../abstimmung';
import { AbstimmungService } from '../abstimmung.service';
import { FilterKriterium, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { datumLang, initialen, parteifarbe, parteikurz, zahl } from '../darstellung';
import { ergebnisText } from '../person';
import { VoteResult } from '../person';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

/** Abstimmungsseite mit Ergebnis je Fraktion und allen Einzelstimmen. */
@Component({
  selector: 'app-abstimmung-detail',
  imports: [FormsModule, RouterLink, SpaltenFilter],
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
  readonly datumLang = datumLang;
  readonly parteifarbe = parteifarbe;
  readonly parteikurz = parteikurz;
  readonly initialen = initialen;
  readonly zahl = zahl;

  readonly gesamt = computed(() => {
    const a = this.abstimmung();
    return (
      (a?.ergebnisJeFraktion.reduce((summe, f) => summe + f.ja + f.nein + f.enthaltung + f.nichtAbgegeben, 0) ??
        0) || 0
    );
  });

  readonly gesamtJa = computed(() =>
    (this.abstimmung()?.ergebnisJeFraktion ?? []).reduce((summe, f) => summe + f.ja, 0),
  );
  readonly gesamtNein = computed(() =>
    (this.abstimmung()?.ergebnisJeFraktion ?? []).reduce((summe, f) => summe + f.nein, 0),
  );
  readonly gesamtEnthaltung = computed(() =>
    (this.abstimmung()?.ergebnisJeFraktion ?? []).reduce((summe, f) => summe + f.enthaltung, 0),
  );
  readonly gesamtNichtAbgegeben = computed(() =>
    (this.abstimmung()?.ergebnisJeFraktion ?? []).reduce(
      (summe, f) => summe + f.nichtAbgegeben,
      0,
    ),
  );

  readonly fraktionsbalken = computed(() =>
    (this.abstimmung()?.ergebnisJeFraktion ?? []).map((ergebnis) => {
      const gesamt =
        ergebnis.ja + ergebnis.nein + ergebnis.enthaltung + ergebnis.nichtAbgegeben || 1;
      const segmente = [
        { name: 'Ja', wert: ergebnis.ja, farbe: '#15803d' },
        { name: 'Nein', wert: ergebnis.nein, farbe: '#dc2626' },
        { name: 'Enthaltung', wert: ergebnis.enthaltung, farbe: '#94a3b8' },
        { name: 'Nicht abgegeben', wert: ergebnis.nichtAbgegeben, farbe: '#e2e8f0' },
      ]
        .filter((segment) => segment.wert > 0)
        .map((segment) => ({ ...segment, anteil: (segment.wert / gesamt) * 100 }));

      return {
        ...ergebnis,
        kurz: parteikurz(ergebnis.fraktion),
        farbe: parteifarbe(ergebnis.fraktion),
        gesamt,
        segmente,
      };
    }),
  );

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

  anteil(wert: number, gesamt: number): number {
    return gesamt === 0 ? 0 : (wert / gesamt) * 100;
  }

  ergebnisKlasse(abstimmung: AbstimmungDetail): string {
    return abstimmung.angenommen === null
      ? 'neutral'
      : abstimmung.angenommen
        ? 'erfolg'
        : 'fehler';
  }

  ergebnisBeschriftung(abstimmung: AbstimmungDetail): string {
    return abstimmung.angenommen === null
      ? 'Ergebnis unbekannt'
      : abstimmung.angenommen
        ? 'Angenommen'
        : 'Abgelehnt';
  }

  stimmKlasse(ergebnis: string): string {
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

  stimmKurz(ergebnis: VoteResult): string {
    switch (ergebnis) {
      case 'NichtAbgegeben':
        return 'n. abg.';
      case 'Ungueltig':
        return 'ungültig';
      default:
        return ergebnisText(ergebnis);
    }
  }
}
