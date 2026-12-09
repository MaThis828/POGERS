import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Datenstand } from './datenstand';
import { StatusService } from './status.service';

@Component({
  selector: 'app-root',
  imports: [DatePipe, FormsModule, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  private readonly statusService = inject(StatusService);
  private readonly router = inject(Router);

  readonly wahlperiode = 21;
  readonly jahr = new Date().getFullYear();
  readonly suche = signal('');
  readonly dunkel = signal(false);
  readonly datenstand = signal<Datenstand | null>(null);

  constructor() {
    const gespeichert = this.leseGespeichertesTheme();
    const dunkel =
      gespeichert === null
        ? typeof window !== 'undefined' &&
          typeof window.matchMedia === 'function' &&
          window.matchMedia('(prefers-color-scheme: dark)').matches
        : gespeichert === 'dark';

    this.dunkel.set(dunkel);
    this.wendeThemeAn(dunkel);
  }

  ngOnInit(): void {
    this.statusService.getDatenstand(this.wahlperiode).subscribe({
      next: (datenstand) => this.datenstand.set(datenstand),
      error: () => this.datenstand.set(null),
    });
  }

  suchen(): void {
    const begriff = this.suche().trim();
    this.router.navigate(['/abstimmungen'], {
      queryParams: begriff === '' ? {} : { suche: begriff },
    });
  }

  umschalten(): void {
    const dunkel = !this.dunkel();
    this.dunkel.set(dunkel);
    this.wendeThemeAn(dunkel);

    try {
      localStorage.setItem('pogers-theme', dunkel ? 'dark' : 'light');
    } catch {
      // Ohne Speicher gilt die Einstellung nur für diese Sitzung.
    }
  }

  private leseGespeichertesTheme(): string | null {
    try {
      return localStorage.getItem('pogers-theme');
    } catch {
      return null;
    }
  }

  private wendeThemeAn(dunkel: boolean): void {
    if (typeof document !== 'undefined') {
      document.documentElement.dataset['theme'] = dunkel ? 'dark' : 'hell';
    }
  }
}
