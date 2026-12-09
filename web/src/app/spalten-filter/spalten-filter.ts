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
  readonly entwurfAbrufart = signal<Abrufart>('haeufigste');
  readonly panelStil = signal<Record<string, string>>({});

  private listenerAktiv = false;

  private readonly positionAktualisieren = (): void => {
    if (this.offen()) {
      this.positionieren();
    }
  };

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

    const eintraege = [...zaehler.entries()]
      .map(([wert, anzahl]) => ({ wert, anzahl }))
      .filter((e) => enthaelt(e.wert, this.entwurfWert()));

    const richtung = this.entwurfAbrufart() === 'haeufigste' ? -1 : 1;

    return eintraege
      .sort(
        (a, b) =>
          richtung * (a.anzahl - b.anzahl) || a.wert.localeCompare(b.wert, 'de', { numeric: true }),
      )
      .slice(0, 20);
  });

  @HostListener('document:click', ['$event'])
  aufDokumentKlick(ereignis: MouseEvent): void {
    if (this.offen() && !this.element.nativeElement.contains(ereignis.target as Node)) {
      this.schliessen();
    }
  }

  ngOnDestroy(): void {
    this.timerLoeschen();
    this.listenerStoppen();
  }

  umschalten(): void {
    if (this.offen()) {
      this.schliessen();
      return;
    }

    const kriterium = this.kriterium();
    this.entwurfWert.set(kriterium?.wert ?? '');
    this.entwurfOperator.set(kriterium?.operator ?? this.operatoren()[0].wert);
    this.entwurfAbrufart.set(kriterium?.abrufart ?? 'haeufigste');
    this.positionieren();
    this.offen.set(true);
    this.listenerStarten();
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
    this.entwurfAbrufart.set('haeufigste');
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
    this.listenerStoppen();
    this.anwenden();
  }

  private timerLoeschen(): void {
    if (this.anwendenTimer !== undefined) {
      clearTimeout(this.anwendenTimer);
      this.anwendenTimer = undefined;
    }
  }

  /** Positioniert das Panel am Viewport, damit es nicht vom Tabellen-Scrollbereich abgeschnitten wird. */
  private positionieren(): void {
    if (typeof window === 'undefined') {
      return;
    }

    const rahmen = this.element.nativeElement.getBoundingClientRect();
    const schriftgroesse = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
    const abstand = 8;
    const abstandOben = 4;
    const breite = Math.min(19 * schriftgroesse, window.innerWidth - abstand * 2);
    const rechtsKante = rahmen.right - breite;
    // Bei breiten Spalten unter dem Icon rechts ausrichten, sonst an der linken Spaltenkante.
    let links = this.rechts() || rechtsKante >= abstand ? rechtsKante : rahmen.left;
    links = Math.min(Math.max(abstand, links), window.innerWidth - breite - abstand);

    this.panelStil.set({
      top: `${rahmen.bottom + abstandOben}px`,
      left: `${links}px`,
      width: `${breite}px`,
    });
  }

  private listenerStarten(): void {
    if (this.listenerAktiv || typeof window === 'undefined') {
      return;
    }

    document.addEventListener('scroll', this.positionAktualisieren, true);
    window.addEventListener('resize', this.positionAktualisieren);
    this.listenerAktiv = true;
  }

  private listenerStoppen(): void {
    if (!this.listenerAktiv || typeof window === 'undefined') {
      return;
    }

    document.removeEventListener('scroll', this.positionAktualisieren, true);
    window.removeEventListener('resize', this.positionAktualisieren);
    this.listenerAktiv = false;
  }
}
