import {
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  computed,
  inject,
  input,
  model,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  ABRUFARTEN,
  Abrufart,
  FilterKriterium,
  FilterOperator,
  FilterTyp,
  OPERATOREN,
  enthaelt,
} from '../filter';

interface Vorschlag {
  wert: string;
  anzahl: number;
}

/** Aufklappbarer Spaltenfilter mit Operator, Wertesuche und Abrufart. */
@Component({
  selector: 'app-spalten-filter',
  imports: [FormsModule],
  templateUrl: './spalten-filter.html',
  styleUrl: './spalten-filter.css',
})
export class SpaltenFilter implements OnDestroy {
  private readonly element = inject(ElementRef<HTMLElement>);
  private anwendenTimer?: ReturnType<typeof setTimeout>;

  readonly titel = input.required<string>();
  readonly typ = input<FilterTyp>('text');
  readonly werte = input<string[]>([]);
  readonly rechts = input(false);
  readonly kriterium = model<FilterKriterium | null>(null);

  readonly offen = signal(false);
  readonly entwurfWert = signal('');
  readonly entwurfOperator = signal<FilterOperator>('enthaelt');
  readonly entwurfAbrufart = signal<Abrufart>('alle');

  readonly operatoren = computed(() => OPERATOREN[this.typ()]);
  readonly abrufarten = ABRUFARTEN;
  readonly aktiv = computed(() => (this.kriterium()?.wert ?? '').trim() !== '');

  readonly vorschlaege = computed<Vorschlag[]>(() => {
    const zaehler = new Map<string, number>();

    for (const wert of this.werte()) {
      if (wert === '') {
        continue;
      }
      zaehler.set(wert, (zaehler.get(wert) ?? 0) + 1);
    }

    let eintraege = [...zaehler.entries()].map(([wert, anzahl]) => ({ wert, anzahl }));

    switch (this.entwurfAbrufart()) {
      case 'haeufigste':
        eintraege = eintraege
          .sort((a, b) => b.anzahl - a.anzahl || a.wert.localeCompare(b.wert, 'de'))
          .slice(0, 20);
        break;
      case 'anomalien':
        eintraege = eintraege
          .filter((e) => e.anzahl === 1)
          .sort((a, b) => a.wert.localeCompare(b.wert, 'de'))
          .slice(0, 20);
        break;
      default:
        eintraege = eintraege.sort((a, b) => a.wert.localeCompare(b.wert, 'de', { numeric: true }));
    }

    return eintraege.filter((e) => enthaelt(e.wert, this.entwurfWert())).slice(0, 50);
  });

  @HostListener('document:click', ['$event'])
  aufDokumentKlick(ereignis: MouseEvent): void {
    if (this.offen() && !this.element.nativeElement.contains(ereignis.target as Node)) {
      this.schliessen();
    }
  }

  ngOnDestroy(): void {
    this.timerLoeschen();
  }

  umschalten(): void {
    if (this.offen()) {
      this.schliessen();
      return;
    }

    const kriterium = this.kriterium();
    this.entwurfWert.set(kriterium?.wert ?? '');
    this.entwurfOperator.set(kriterium?.operator ?? this.operatoren()[0].wert);
    this.entwurfAbrufart.set(kriterium?.abrufart ?? 'alle');
    this.offen.set(true);
  }

  wertGeaendert(wert: string): void {
    this.entwurfWert.set(wert);
    this.timerLoeschen();
    this.anwendenTimer = setTimeout(() => {
      this.anwendenTimer = undefined;
      this.uebernehmen();
    }, 300);
  }

  operatorGeaendert(operator: FilterOperator): void {
    this.entwurfOperator.set(operator);
    this.anwenden();
  }

  abrufartGeaendert(abrufart: Abrufart): void {
    this.entwurfAbrufart.set(abrufart);
    this.anwenden();
  }

  anwenden(): void {
    this.timerLoeschen();
    this.uebernehmen();
  }

  leeren(): void {
    this.timerLoeschen();
    this.entwurfWert.set('');
    this.entwurfAbrufart.set('alle');
    this.entwurfOperator.set(this.operatoren()[0].wert);
    this.kriterium.set(null);
  }

  vorschlagUebernehmen(wert: string): void {
    this.entwurfWert.set(wert);
    this.anwenden();
  }

  private uebernehmen(): void {
    const wert = this.entwurfWert().trim();

    this.kriterium.set(
      wert === ''
        ? null
        : {
            operator: this.entwurfOperator(),
            wert,
            abrufart: this.entwurfAbrufart(),
          },
    );
  }

  private schliessen(): void {
    this.offen.set(false);
    this.anwenden();
  }

  private timerLoeschen(): void {
    if (this.anwendenTimer !== undefined) {
      clearTimeout(this.anwendenTimer);
      this.anwendenTimer = undefined;
    }
  }
}
