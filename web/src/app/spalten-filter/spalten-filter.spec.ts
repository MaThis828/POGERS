import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { SpaltenFilter } from './spalten-filter';

describe('SpaltenFilter', () => {
  it('sortiert die haeufigsten Werte', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Fraktion');
    fixture.componentRef.setInput('werte', ['SPD', 'SPD', 'AfD', 'AfD', 'AfD', 'Linke']);
    fixture.detectChanges();

    fixture.componentInstance.entwurfAbrufart.set('haeufigste');

    const vorschlaege = fixture.componentInstance.vorschlaege();
    expect(vorschlaege[0].wert).toBe('AfD');
    expect(vorschlaege[0].anzahl).toBe(3);
  });

  it('zeigt die seltensten Werte zuerst', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Fraktion');
    fixture.componentRef.setInput('werte', ['SPD', 'SPD', 'AfD', 'Linke']);
    fixture.detectChanges();

    fixture.componentInstance.entwurfAbrufart.set('seltenste');

    expect(fixture.componentInstance.vorschlaege().map((v) => v.wert)).toEqual([
      'AfD',
      'Linke',
      'SPD',
    ]);
  });

  it('setzt ein Kriterium und leert es wieder', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Nachname');
    fixture.detectChanges();

    fixture.componentInstance.entwurfWert.set('Scholz');
    fixture.componentInstance.entwurfOperator.set('gleich');
    fixture.componentInstance.anwenden();

    expect(fixture.componentInstance.kriterium()).toEqual({
      operator: 'gleich',
      wert: 'Scholz',
      abrufart: 'haeufigste',
    });

    fixture.componentInstance.leeren();

    expect(fixture.componentInstance.kriterium()).toBeNull();
  });

  it('nutzt Enthält als Standardfilter', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Sitzung');
    fixture.componentRef.setInput('typ', 'zahl');
    fixture.detectChanges();

    fixture.componentInstance.umschalten();

    expect(fixture.componentInstance.entwurfOperator()).toBe('enthaelt');
  });

  it('zeigt Abrufart und Leeren im Panel', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Titel');
    fixture.detectChanges();

    fixture.componentInstance.umschalten();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Abrufart');
    expect(text).toContain('Häufigste Werte');
    expect(text).toContain('Seltenste Werte');
    expect(text).not.toContain('Alle Werte');
    expect(text).toContain('Leeren');
    expect(text).not.toContain('Anwenden');
    expect(text).not.toContain('Schliessen');
  });

  it('findet gesuchte Werte auch ausserhalb der haeufigsten', () => {
    const fixture = TestBed.createComponent(SpaltenFilter);
    fixture.componentRef.setInput('titel', 'Wert');
    fixture.componentRef.setInput(
      'werte',
      Array.from({ length: 25 }, (_, i) => `Wert ${i}`),
    );
    fixture.detectChanges();

    fixture.componentInstance.entwurfWert.set('Wert 24');

    expect(fixture.componentInstance.vorschlaege().map((v) => v.wert)).toEqual(['Wert 24']);
  });

  it('wendet Eingaben nach kurzer Pause automatisch an, ohne das Panel zu schliessen', () => {
    vi.useFakeTimers();

    try {
      const fixture = TestBed.createComponent(SpaltenFilter);
      fixture.componentRef.setInput('titel', 'Nachname');
      fixture.detectChanges();

      fixture.componentInstance.umschalten();
      fixture.componentInstance.wertGeaendert('Scholz');

      expect(fixture.componentInstance.kriterium()).toBeNull();

      vi.advanceTimersByTime(300);

      expect(fixture.componentInstance.kriterium()).toEqual({
        operator: 'enthaelt',
        wert: 'Scholz',
        abrufart: 'haeufigste',
      });
      expect(fixture.componentInstance.offen()).toBe(true);
    } finally {
      vi.useRealTimers();
    }
  });
});
