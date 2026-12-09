import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AbstimmungListItem } from '../abstimmung';
import { AbstimmungService } from '../abstimmung.service';
import { datumDeutsch, enthaelt, passtKriterium, spaltenwerte } from '../filter';
import { FilterKriterium } from '../filter';
import { SpaltenFilter } from '../spalten-filter/spalten-filter';

/** Liste aller namentlichen Abstimmungen. */
@Component({
  selector: 'app-abstimmung-list',
  imports: [DatePipe, FormsModule, RouterLink, SpaltenFilter],
  templateUrl: './abstimmung-list.html',
  styleUrl: './abstimmung-list.css',
})
export class AbstimmungListe implements OnInit {
  private readonly service = inject(AbstimmungService);
  private readonly route = inject(ActivatedRoute);

  readonly wahlperiode = 21;
  readonly abstimmungen = signal<AbstimmungListItem[]>([]);
  readonly laedt = signal(false);
  readonly fehler = signal<string | null>(null);

  readonly suche = signal('');
  readonly themaFilter = signal('');
  readonly jahrFilter = signal('');
  readonly filterDatum = signal<FilterKriterium | null>(null);
  readonly filterSitzung = signal<FilterKriterium | null>(null);
  readonly filterTitel = signal<FilterKriterium | null>(null);
  readonly filterAngenommen = signal<FilterKriterium | null>(null);
  readonly filterJa = signal<FilterKriterium | null>(null);
  readonly filterNein = signal<FilterKriterium | null>(null);
  readonly filterEnthaltung = signal<FilterKriterium | null>(null);

  readonly datumWerte = spaltenwerte(this.abstimmungen, (a) => datumDeutsch(a.datum));
  readonly sitzungWerte = spaltenwerte(this.abstimmungen, (a) => a.sitzungsnr);
  readonly titelWerte = spaltenwerte(this.abstimmungen, (a) => a.titel);
  readonly angenommenWerte = spaltenwerte(this.abstimmungen, (a) => this.angenommenText(a));
  readonly jaWerte = spaltenwerte(this.abstimmungen, (a) => a.ja);
  readonly neinWerte = spaltenwerte(this.abstimmungen, (a) => a.nein);
  readonly enthaltungWerte = spaltenwerte(this.abstimmungen, (a) => a.enthaltung);

  readonly themen = computed(() => {
    const alle = new Set<string>();
    for (const abstimmung of this.abstimmungen()) {
      for (const thema of abstimmung.themen) {
        alle.add(thema);
      }
    }
    return [...alle].sort((a, b) => a.localeCompare(b, 'de'));
  });

  readonly jahre = computed(() => {
    const alle = new Set(this.abstimmungen().map((a) => a.datum.slice(0, 4)));
    return [...alle].sort().reverse();
  });

  readonly sichtbareAbstimmungen = computed(() => {
    const suche = this.suche();
    const thema = this.themaFilter();
    const jahr = this.jahrFilter();

    return this.abstimmungen().filter((a) => {
      const angenommenText = this.angenommenText(a);
      const datum = datumDeutsch(a.datum);

      return (
        (suche.trim() === '' ||
          [a.titel, datum, a.datum, a.themen.join(' '), a.sitzungsnr, angenommenText].some((w) =>
            enthaelt(w, suche),
          )) &&
        (thema === '' || a.themen.includes(thema)) &&
        (jahr === '' || a.datum.startsWith(jahr)) &&
        passtKriterium(a.datum, this.filterDatum(), 'datum') &&
        passtKriterium(a.sitzungsnr, this.filterSitzung(), 'zahl') &&
        passtKriterium(a.titel, this.filterTitel(), 'text') &&
        passtKriterium(angenommenText, this.filterAngenommen(), 'text') &&
        passtKriterium(a.ja, this.filterJa(), 'zahl') &&
        passtKriterium(a.nein, this.filterNein(), 'zahl') &&
        passtKriterium(a.enthaltung, this.filterEnthaltung(), 'zahl')
      );
    });
  });

  ngOnInit(): void {
    const suche = this.route.snapshot.queryParamMap.get('suche');
    const thema = this.route.snapshot.queryParamMap.get('thema');
    const jahr = this.route.snapshot.queryParamMap.get('jahr');

    if (suche) {
      this.suche.set(suche);
    }
    if (thema) {
      this.themaFilter.set(thema);
    }
    if (jahr) {
      this.jahrFilter.set(jahr);
    }

    this.laedt.set(true);

    this.service.getAbstimmungen(this.wahlperiode).subscribe({
      next: (abstimmungen) => {
        this.abstimmungen.set(abstimmungen);
        this.laedt.set(false);
      },
      error: () => {
        this.fehler.set(
          'Die Abstimmungen konnten nicht geladen werden. Läuft die API auf Port 5080?',
        );
        this.laedt.set(false);
      },
    });
  }

  angenommenText(abstimmung: AbstimmungListItem): string {
    return abstimmung.angenommen === null
      ? 'Unbekannt'
      : abstimmung.angenommen
        ? 'Angenommen'
        : 'Abgelehnt';
  }

  angenommenKlasse(abstimmung: AbstimmungListItem): string {
    return abstimmung.angenommen === null
      ? 'neutral'
      : abstimmung.angenommen
        ? 'erfolg'
        : 'fehler';
  }
}
