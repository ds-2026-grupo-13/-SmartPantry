import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationService } from '@abp/ng.core';
import { CompatibilityStatus, DietaryPreferenceService } from '@proxy/preferences';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { PreferencesComponent } from './preferences.component';

describe('PreferencesComponent', () => {
  let fixture: ComponentFixture<PreferencesComponent>;
  let component: PreferencesComponent;
  let serviceMock: {
    get: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    checkCompatibility: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    serviceMock = {
      get: vi.fn(),
      update: vi.fn(),
      checkCompatibility: vi.fn(() =>
        of({ status: CompatibilityStatus.NoWarnings, matchedTerms: [], showAlertsOnScreen: true })
      ),
    };

    await TestBed.configureTestingModule({
      imports: [PreferencesComponent],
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

  function createComponent(): HTMLElement {
    fixture = TestBed.createComponent(PreferencesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('debe cargar y mostrar los términos guardados del usuario (RF-03)', () => {
    serviceMock.get.mockReturnValue(of({ watchedTerms: ['gluten', 'maní'], showAlertsOnScreen: true }));

    const compiled = createComponent();

    expect(component.isLoading).toBe(false);
    expect(compiled.querySelectorAll('[data-testid="watched-term"]').length).toBe(2);
    expect(compiled.textContent).toContain('maní');
  });

  it('debe mostrar error de carga y permitir reintentar', () => {
    serviceMock.get.mockReturnValueOnce(throwError(() => new Error('Network error')));
    const compiled = createComponent();

    expect(compiled.querySelector('[data-testid="preferences-error"]')).not.toBeNull();

    serviceMock.get.mockReturnValueOnce(of({ watchedTerms: [], showAlertsOnScreen: true }));
    (compiled.querySelector('[data-testid="retry-button"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(serviceMock.get).toHaveBeenCalledTimes(2);
    expect(compiled.querySelector('[data-testid="terms-empty"]')).not.toBeNull();
  });

  it('debe normalizar al agregar y rechazar términos inválidos sin llamar al servidor', () => {
    serviceMock.get.mockReturnValue(of({ watchedTerms: ['gluten'], showAlertsOnScreen: true }));
    createComponent();

    component.addTerm('  SOJA ');
    expect(component.watchedTerms).toEqual(['gluten', 'soja']);

    component.addTerm('Gluten');
    expect(component.termError).toBe('duplicate');

    component.addTerm('   ');
    expect(component.termError).toBe('empty');

    component.addTerm('gluten;leche');
    expect(component.termError).toBe('separator');

    component.addTerm('x'.repeat(51));
    expect(component.termError).toBe('tooLong');

    expect(component.watchedTerms.length).toBe(2);
    expect(serviceMock.update).not.toHaveBeenCalled();
  });

  it('debe guardar la lista y la opción de alertas', () => {
    serviceMock.get.mockReturnValue(of({ watchedTerms: ['gluten', 'leche'], showAlertsOnScreen: true }));
    serviceMock.update.mockReturnValue(of({ watchedTerms: ['leche'], showAlertsOnScreen: false }));
    const compiled = createComponent();

    component.removeTerm('gluten');
    component.showAlertsOnScreen = false;
    component.save();
    fixture.detectChanges();

    expect(serviceMock.update).toHaveBeenCalledWith(
      { watchedTerms: ['leche'], showAlertsOnScreen: false },
      { skipHandleError: true }
    );
    expect(component.saveSuccess).toBe(true);
    expect(compiled.querySelector('[data-testid="save-success"]')).not.toBeNull();
  });

  it('debe mostrar un error si falla el guardado', () => {
    serviceMock.get.mockReturnValue(of({ watchedTerms: ['gluten'], showAlertsOnScreen: true }));
    serviceMock.update.mockReturnValue(throwError(() => new Error('Server error')));
    const compiled = createComponent();

    component.save();
    fixture.detectChanges();

    expect(component.isSaving).toBe(false);
    expect(compiled.querySelector('[data-testid="save-error"]')).not.toBeNull();
  });

  it('debe preparar el producto de prueba y mostrar el badge (RF-12)', () => {
    serviceMock.get.mockReturnValue(of({ watchedTerms: ['leche'], showAlertsOnScreen: true }));
    serviceMock.checkCompatibility.mockReturnValue(
      of({ status: CompatibilityStatus.HasWarnings, matchedTerms: ['leche'], showAlertsOnScreen: true })
    );
    const compiled = createComponent();

    component.testIngredients = '   ';
    component.testAllergensText = 'en:milk, , en:soybeans';
    component.checkProduct();
    fixture.detectChanges();

    expect(component.checkedIngredients).toBeNull();
    expect(component.checkedAllergens).toEqual(['en:milk', 'en:soybeans']);
    expect(serviceMock.checkCompatibility).toHaveBeenCalledWith(
      { ingredients: null, allergens: ['en:milk', 'en:soybeans'] },
      { skipHandleError: true }
    );
    expect(compiled.querySelector('[data-testid="compat-warning"]')).not.toBeNull();
  });
});