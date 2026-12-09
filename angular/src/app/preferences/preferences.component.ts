import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LocalizationPipe } from '@abp/ng.core';
import { DietaryPreferenceService } from '@proxy/preferences';
import { finalize } from 'rxjs/operators';
import { CompatibilityBadgeComponent } from '../shared/compatibility-badge/compatibility-badge.component';

// Mismos límites que DietaryPreferenceConsts en el backend
export const MAX_TERM_LENGTH = 50;
export const MAX_TERMS_COUNT = 30;

export const SUGGESTED_TERMS = [
  'gluten', 'leche', 'huevo', 'maní', 'soja', 'frutos secos', 'pescado', 'mariscos', 'sésamo',
];

export type TermError = 'empty' | 'tooLong' | 'separator' | 'duplicate' | 'tooMany' | null;

/** Igual que el backend: sin espacios en los extremos y en minúsculas. */
export function normalizeTerm(term: string | null | undefined): string {
  return (term ?? '').trim().toLowerCase();
}

@Component({
  selector: 'app-preferences',
  standalone: true,
  templateUrl: './preferences.component.html',
  imports: [FormsModule, LocalizationPipe, CompatibilityBadgeComponent],
})
export class PreferencesComponent implements OnInit {
  private readonly preferenceService = inject(DietaryPreferenceService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly suggestedTerms = SUGGESTED_TERMS;

  // Datos de las preferencias (RF-03)
  watchedTerms: string[] = [];
  showAlertsOnScreen = true;
  newTerm = '';
  termError: TermError = null;

  // Estados de la pantalla
  isLoading = true;
  hasError = false;
  isSaving = false;
  saveSuccess = false;
  saveError = false;

  // Sección "Probar un producto" (RF-12)
  testIngredients = '';
  testAllergensText = '';
  checkedIngredients: string | null = null;
  checkedAllergens: string[] = [];
  hasCheckedProduct = false;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading = true;
    this.hasError = false;

    this.preferenceService.get({ skipHandleError: true }).subscribe({
      next: dto => {
        this.watchedTerms = [...(dto?.watchedTerms ?? [])];
        this.showAlertsOnScreen = dto?.showAlertsOnScreen ?? true;
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.isLoading = false;
        this.hasError = true;
        this.cdr.markForCheck();
      },
    });
  }

  addTerm(term: string = this.newTerm): void {
    this.termError = this.validateTerm(term);
    if (this.termError) {
      return; // No se agrega nada y no se llama al servidor
    }

    this.watchedTerms = [...this.watchedTerms, normalizeTerm(term)];
    this.newTerm = '';
    this.saveSuccess = false;
  }

  removeTerm(term: string): void {
    this.watchedTerms = this.watchedTerms.filter(t => t !== term);
    this.saveSuccess = false;
  }

  isWatched(term: string): boolean {
    return this.watchedTerms.includes(normalizeTerm(term));
  }

  validateTerm(term: string): TermError {
    const value = normalizeTerm(term);
    if (!value) return 'empty';
    if (value.length > MAX_TERM_LENGTH) return 'tooLong';
    if (value.includes(';')) return 'separator';
    if (this.watchedTerms.includes(value)) return 'duplicate';
    if (this.watchedTerms.length >= MAX_TERMS_COUNT) return 'tooMany';
    return null;
  }

  save(): void {
    this.isSaving = true;
    this.saveSuccess = false;
    this.saveError = false;

    this.preferenceService
      .update(
        { watchedTerms: this.watchedTerms, showAlertsOnScreen: this.showAlertsOnScreen },
        { skipHandleError: true }
      )
      .pipe(
        finalize(() => {
          this.isSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: dto => {
          // Se muestra lo que realmente quedó guardado (ya normalizado por el servidor)
          this.watchedTerms = [...(dto?.watchedTerms ?? [])];
          this.showAlertsOnScreen = dto?.showAlertsOnScreen ?? true;
          this.saveSuccess = true;
        },
        error: () => {
          this.saveError = true;
        },
      });
  }

   /** Arma los datos del producto de prueba y se los pasa al badge, que consulta al servidor. */
  checkProduct(): void {
    this.checkedIngredients = this.testIngredients.trim() || null;
    this.checkedAllergens = this.testAllergensText
      .split(',')
      .map(a => a.trim())
      .filter(a => a.length > 0);
    this.hasCheckedProduct = true;
    this.cdr.markForCheck(); // Avisa a Angular que redibuje para mostrar el badge
  }
}