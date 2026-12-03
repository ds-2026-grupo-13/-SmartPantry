import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationService } from '@abp/ng.core';
import { CompatibilityStatus, DietaryPreferenceService } from '@proxy/preferences';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CompatibilityBadgeComponent } from './compatibility-badge.component';

describe('CompatibilityBadgeComponent', () => {
  let fixture: ComponentFixture<CompatibilityBadgeComponent>;
  let serviceMock: { checkCompatibility: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    serviceMock = { checkCompatibility: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [CompatibilityBadgeComponent],
      providers: [
        { provide: DietaryPreferenceService, useValue: serviceMock },
        {
          provide: LocalizationService,
          useValue: {
            instant: vi.fn((key: string) => key),
            get: vi.fn((key: string) => of(key)),
            languageChange$: new Subject<string>(),
          },
        },
      ],
    }).compileComponents();
  });

  function render(ingredients: string | null, allergens: string[]): HTMLElement {
    fixture = TestBed.createComponent(CompatibilityBadgeComponent);
    fixture.componentRef.setInput('ingredients', ingredients);
    fixture.componentRef.setInput('allergens', allergens);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('debe mostrar los términos detectados cuando hay advertencias (RF-12)', () => {
    serviceMock.checkCompatibility.mockReturnValue(
      of({ status: CompatibilityStatus.HasWarnings, matchedTerms: ['gluten', 'maní'], showAlertsOnScreen: true })
    );

    const compiled = render('harina de trigo, maní', []);

    expect(serviceMock.checkCompatibility).toHaveBeenCalledWith(
      { ingredients: 'harina de trigo, maní', allergens: [] },
      { skipHandleError: true }
    );
    expect(compiled.querySelector('[data-testid="compat-warning"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="compat-matched-terms"]')?.textContent).toContain('gluten, maní');
  });

  it('debe mostrar "No verificable" cuando el producto no tiene datos (RN-02)', () => {
    serviceMock.checkCompatibility.mockReturnValue(
      of({ status: CompatibilityStatus.Unverifiable, matchedTerms: [], showAlertsOnScreen: true })
    );

    const compiled = render(null, []);

    expect(compiled.querySelector('[data-testid="compat-unverifiable"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="compat-ok"]')).toBeNull();
  });

  it('no debe mostrar el badge si el usuario desactivó las alertas en pantalla', () => {
    serviceMock.checkCompatibility.mockReturnValue(
      of({ status: CompatibilityStatus.HasWarnings, matchedTerms: ['leche'], showAlertsOnScreen: false })
    );

    const compiled = render(null, ['en:milk']);

    expect(compiled.querySelector('[data-testid="compat-warning"]')).toBeNull();
  });

  it('debe mostrar un estado de error si falla la verificación', () => {
    serviceMock.checkCompatibility.mockReturnValue(throwError(() => new Error('Network error')));

    const compiled = render('arroz', []);

    expect(compiled.querySelector('[data-testid="compat-error"]')).not.toBeNull();
  });
});