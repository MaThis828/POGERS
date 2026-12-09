import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { catchError, forkJoin, of, switchMap } from 'rxjs';
import { AbstimmungDetail, AbstimmungListItem } from '../abstimmung';
import { AbstimmungService } from '../abstimmung.service';
import {
  datumKurz,
  datumLang,
  parteifarbe,
  parteikurz,
  prozent,
  zahl,
} from '../darstellung';
import { Datenstand } from '../datenstand';
import { Fraktion } from '../fraktion';
import { FraktionService } from '../fraktion.service';
import { StatusService } from '../status.service';

interface Monatspunkt {
  label: string;
  anzahl: number;
  x: number;
  y: number;
}

interface Zeitverlauf {
  punkte: Monatspunkt[];
  linie: string;
  flaeche: string;
  raster: { y: number; label: string }[];
  max: number;
}

/** Startseite mit Kennzahlen, aktueller Abstimmung und Einstiegen in die Daten. */
@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  private readonly statusService = inject(StatusService);
  private readonly abstimmungService = inject(AbstimmungService);
  private readonly fraktionService = inject(FraktionService);
  private readonly router = inject(Router);

  readonly wahlperiode = 21;
  readonly datenstand = signal<Datenstand | null>(null);
  readonly abstimmungen = signal<AbstimmungListItem[]>([]);
  readonly fraktionen = signal<Fraktion[]>([]);
  readonly aktuell = signal<AbstimmungListItem | null>(null);
  readonly detail = signal<AbstimmungDetail | null>(null);
  readonly laedt = signal(true);
  readonly fehler = signal<string | null>(null);

  readonly suche = signal('');
  readonly thema = signal('');
  readonly jahr = signal('');

  readonly zahl = zahl;
  readonly datumLang = datumLang;
  readonly datumKurz = datumKurz;
  readonly parteifarbe = parteifarbe;
  readonly parteikurz = parteikurz;

  readonly themen = computed(() => {
    const zaehler = new Map<string, number>();

    for (const abstimmung of this.abstimmungen()) {
      for (const thema of abstimmung.themen) {
        zaehler.set(thema, (zaehler.get(thema) ?? 0) + 1);
      }
    }

    const hoechster = Math.max(1, ...zaehler.values());

    return [...zaehler.entries()]
      .map(([name, anzahl]) => ({
        name,
        anzahl,
        anteil: Math.round((anzahl / hoechster) * 100),
      }))
      .sort((a, b) => b.anzahl - a.anzahl || a.name.localeCompare(b.name, 'de'));
  });

  readonly jahre = computed(() => {
    const jahre = new Set(this.abstimmungen().map((a) => a.datum.slice(0, 4)));
    return [...jahre].sort().reverse();
  });

  readonly themenTop = computed(() => this.themen().slice(0, 6));

  readonly sitzverteilung = computed(() => {
    const gesamt = this.fraktionen().reduce((summe, f) => summe + f.sitze, 0) || 1;

    return this.fraktionen().map((fraktion) => ({
      ...fraktion,
      kurz: parteikurz(fraktion.name),
      farbe: parteifarbe(fraktion.name),
      anteil: (fraktion.sitze / gesamt) * 100,
    }));
  });

  readonly sitzGesamt = computed(() =>
    this.fraktionen().reduce((summe, fraktion) => summe + fraktion.sitze, 0),
  );

  readonly gauge = computed(() => {
    const abstimmung = this.aktuell();
    const radius = 82;
    const umfang = 2 * Math.PI * radius;
    const bogen = umfang * (250 / 360);
    const luecke = 4;
    const gesamt =
      (abstimmung?.ja ?? 0) +
        (abstimmung?.nein ?? 0) +
        (abstimmung?.enthaltung ?? 0) +
        (abstimmung?.nichtAbgegeben ?? 0) || 1;

    const roh = [
      { name: 'Ja', wert: abstimmung?.ja ?? 0, farbe: '#15803d' },
      { name: 'Nein', wert: abstimmung?.nein ?? 0, farbe: '#dc2626' },
      { name: 'Enthaltung', wert: abstimmung?.enthaltung ?? 0, farbe: '#94a3b8' },
      { name: 'Nicht abgegeben', wert: abstimmung?.nichtAbgegeben ?? 0, farbe: '#cbd5e1' },
    ].filter((segment) => segment.wert > 0);

    let kumuliert = 0;
    const segmente = roh.map((segment) => {
      const anteil = (segment.wert / gesamt) * bogen;
      const laenge = Math.max(anteil - luecke, 2);
      const eintrag = { ...segment, laenge, offset: -kumuliert };
      kumuliert += anteil;
      return eintrag;
    });

    return { radius, umfang, bogen, segmente };
  });

  readonly abgegeben = computed(() => {
    const abstimmung = this.aktuell();
    return (abstimmung?.ja ?? 0) + (abstimmung?.nein ?? 0) + (abstimmung?.enthaltung ?? 0);
  });

  readonly fraktionsbalken = computed(() => {
    const detail = this.detail();
    const ergebnisse = detail?.ergebnisJeFraktion ?? [];

    return ergebnisse.map((ergebnis) => {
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
    });
  });

  readonly zeitverlauf = computed<Zeitverlauf>(() => {
    const abstimmungen = this.abstimmungen();
    const neueste = abstimmungen[0]?.datum;
    const anker = neueste ? new Date(neueste) : new Date();
    const monate: { label: string; anzahl: number }[] = [];

    for (let i = 11; i >= 0; i--) {
      const datum = new Date(anker.getFullYear(), anker.getMonth() - i, 1);
      const anzahl = abstimmungen.filter((a) => {
        const d = new Date(a.datum);
        return d.getFullYear() === datum.getFullYear() && d.getMonth() === datum.getMonth();
      }).length;

      monate.push({
        label: new Intl.DateTimeFormat('de-DE', { month: 'short' })
          .format(datum)
          .replace('.', ''),
        anzahl,
      });
    }

    const maxRoh = Math.max(1, ...monate.map((m) => m.anzahl));
    const max = Math.max(5, Math.ceil(maxRoh / 5) * 5);
    const links = 34;
    const rechts = 8;
    const oben = 12;
    const unten = 26;
    const breite = 340;
    const hoehe = 150;
    const schritt = (breite - links - rechts) / Math.max(1, monate.length - 1);

    const punkte = monate.map((monat, index) => ({
      ...monat,
      x: links + index * schritt,
      y: oben + (1 - monat.anzahl / max) * (hoehe - oben - unten),
    }));

    const linie = punkte.map((p, i) => `${i === 0 ? 'M' : 'L'}${p.x} ${p.y}`).join(' ');
    const basis = hoehe - unten;
    const flaeche = `${linie} L${punkte[punkte.length - 1]?.x ?? links} ${basis} L${punkte[0]?.x ?? links} ${basis} Z`;

    return {
      punkte,
      linie,
      flaeche,
      max,
      raster: [
        { y: oben, label: String(max) },
        { y: oben + (hoehe - oben - unten) / 2, label: String(Math.round(max / 2)) },
        { y: basis, label: '0' },
      ],
    };
  });

  readonly knappste = computed(() =>
    this.abstimmungen()
      .filter((abstimmung) => abstimmung.ja + abstimmung.nein > 0)
      .map((abstimmung) => ({
        ...abstimmung,
        unterschied: Math.abs(abstimmung.ja - abstimmung.nein),
        abgegeben: abstimmung.ja + abstimmung.nein + abstimmung.enthaltung,
      }))
      .sort((a, b) => a.unterschied - b.unterschied || b.abgegeben - a.abgegeben)
      .slice(0, 5),
  );

  ngOnInit(): void {
    forkJoin({
      status: this.statusService.getDatenstand(this.wahlperiode),
      abstimmungen: this.abstimmungService.getAbstimmungen(this.wahlperiode),
      fraktionen: this.fraktionService.getFraktionen(this.wahlperiode),
    })
      .pipe(
        switchMap(({ status, abstimmungen, fraktionen }) => {
          this.datenstand.set(status);
          this.abstimmungen.set(abstimmungen);
          this.fraktionen.set(fraktionen);

          const neueste = abstimmungen[0];
          if (!neueste) {
            return of(null);
          }

          this.aktuell.set(neueste);
          return this.abstimmungService
            .getAbstimmung(neueste.id)
            .pipe(catchError(() => of(null)));
        }),
      )
      .subscribe({
        next: (detail) => {
          if (detail) {
            this.detail.set(detail);
          }
          this.laedt.set(false);
        },
        error: () => {
          this.fehler.set(
            'Die Daten konnten nicht geladen werden. Läuft die API auf Port 5080?',
          );
          this.laedt.set(false);
        },
      });
  }

  suchen(): void {
    const queryParams: Record<string, string> = {};

    if (this.suche().trim() !== '') {
      queryParams['suche'] = this.suche().trim();
    }
    if (this.thema() !== '') {
      queryParams['thema'] = this.thema();
    }
    if (this.jahr() !== '') {
      queryParams['jahr'] = this.jahr();
    }

    this.router.navigate(['/abstimmungen'], { queryParams });
  }

  ergebnisText(abstimmung: AbstimmungListItem): string {
    return abstimmung.angenommen === null
      ? 'Unbekannt'
      : abstimmung.angenommen
        ? 'Angenommen'
        : 'Abgelehnt';
  }

  ergebnisKlasse(abstimmung: AbstimmungListItem): string {
    return abstimmung.angenommen === null
      ? 'neutral'
      : abstimmung.angenommen
        ? 'erfolg'
        : 'fehler';
  }

  jaAnteil(abstimmung: AbstimmungListItem): number {
    return prozent(abstimmung.ja, abstimmung.ja + abstimmung.nein + abstimmung.enthaltung);
  }
}
