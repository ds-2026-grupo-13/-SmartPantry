import { ChangeDetectorRef, Component, Input, OnChanges, OnDestroy, inject } from '@angular/core';
import { LocalizationPipe } from '@abp/ng.core';
import {
  CompatibilityCheckResultDto,
  CompatibilityStatus,
  DietaryPreferenceService,
} from '@proxy/preferences';
import { Subscription } from 'rxjs';

/**
 * Badge reutilizable de compatibilidad (RF-12 / RN-02).
 * Uso: <app-compatibility-badge [ingredients]="texto" [allergens]="['en:milk']"></app-compatibility-badge>
 * Compara los datos del producto con las preferencias GUARDADAS del usuario actual.
 */
@Component({
  selector: 'app-compatibility-badge',
  standalone: true,
  templateUrl: './compatibility-badge.component.html',
  imports: [LocalizationPipe],
})
export class CompatibilityBadgeComponent implements OnChanges, OnDestroy {
  @Input() ingredients: string | null | undefined = null;
  @Input() allergens: string[] | null | undefined = null;

  private readonly preferenceService = inject(DietaryPreferenceService);
  private readonly cdr = inject(ChangeDetectorRef);
  private subscription?: Subscription;

  readonly CompatibilityStatus = CompatibilityStatus;

  result: CompatibilityCheckResultDto | null = null;
  isLoading = false;
  hasError = false;

  /** Respeta la preferencia del usuario de ver (o no) las advertencias en pantalla. */
  get isVisible(): boolean {
    return !!this.result && this.result.showAlertsOnScreen !== false;
  }

  // Se ejecuta cada vez que cambian los datos del producto recibidos
  ngOnChanges(): void {
    this.evaluate();
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
  }

  private evaluate(): void {
    // Si llega un producto nuevo antes de que responda el anterior, se cancela el pedido viejo
    this.subscription?.unsubscribe();

    this.isLoading = true;
    this.hasError = false;
    this.result = null;

    this.subscription = this.preferenceService
      .checkCompatibility(
        { ingredients: this.ingredients ?? null, allergens: this.allergens ?? [] },
        { skipHandleError: true }
      )
      .subscribe({
        next: result => {
          this.result = result;
          this.isLoading = false;
          this.cdr.markForCheck();
        },
        error: () => {
          this.hasError = true;
          this.isLoading = false;
          this.cdr.markForCheck();
        },
      });
  }
}