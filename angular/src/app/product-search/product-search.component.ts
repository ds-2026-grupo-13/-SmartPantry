import { ChangeDetectorRef, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import {
  ExternalProductLookupResultDto,
  ExternalProductLookupStatus,
  ExternalProductSearchItemDto,
  ExternalProductService,
} from '@proxy/external-products';
import { EMPTY } from 'rxjs';
import { catchError, finalize, tap } from 'rxjs/operators';
import { CompatibilityBadgeComponent } from '../shared/compatibility-badge/compatibility-badge.component';

/** Forma en la que el usuario busca: por código de barras (RF-05) o por texto libre (RF-06). */
type SearchMode = 'barcode' | 'text';

@Component({
  selector: 'app-product-search',
  standalone: true,
  templateUrl: './product-search.component.html',
  styleUrls: ['./product-search.component.scss'],
  imports: [CommonModule, FormsModule, LocalizationPipe, CompatibilityBadgeComponent],
})
export class ProductSearchComponent {
  private readonly externalProductService = inject(ExternalProductService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  /** Expuesto al template para poder comparar estados en la vista. */
  readonly ExternalProductLookupStatus = ExternalProductLookupStatus;

  mode: SearchMode = 'barcode';

  /** Texto ingresado por el usuario. Se interpreta según el modo activo. */
  query = '';

  page = 1;
  readonly pageSize = 10;

  isLoading = false;
  hasError = false;

  /** Resultado de la búsqueda por código de barras (RF-05/RF-07). */
  lookupResult: ExternalProductLookupResultDto | null = null;

  /** Resultados de la búsqueda por texto libre (RF-06). */
  items: ExternalProductSearchItemDto[] = [];
  totalCount = 0;
  pageCount = 0;

  /**
   * Estado devuelto por la última búsqueda por texto (RF-09).
   * `null` significa que todavía no se buscó en este modo, por lo que la vista
   * no debe mostrar ni resultados vacíos ni mensajes de estado.
   */
  searchStatus: ExternalProductLookupStatus | null = null;

  /** Ficha de detalle visible (RF-07). */
  detail: ExternalProductLookupResultDto | null = null;

  get hasSearched(): boolean {
    return this.mode === 'barcode'
      ? this.lookupResult !== null
      : this.totalCount > 0 || this.pageCount > 0;
  }

  get canGoPrevious(): boolean {
    return this.page > 1;
  }

  get canGoNext(): boolean {
    return this.page < this.pageCount;
  }

  switchMode(mode: SearchMode): void {
    if (this.mode === mode) {
      return;
    }

    this.mode = mode;
    this.resetResults();
    this.cdr.markForCheck();
  }

  search(): void {
    const value = this.query.trim();
    this.resetResults();

    if (this.mode === 'barcode') {
      if (!value) {
        return;
      }
      this.searchByBarcode(value);
      return;
    }

    // RF-06: el backend rechaza textos de menos de 2 caracteres.
    if (value.length < 2) {
      return;
    }

    this.page = 1;
    this.searchByText(value);
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.pageCount || page === this.page) {
      return;
    }

    const value = this.query.trim();
    if (value.length < 2) {
      return;
    }

    this.page = page;
    this.searchByText(value);
  }

  /** RF-07: abre la ficha de detalle de un resultado de la búsqueda por texto. */
  openDetail(item: ExternalProductSearchItemDto): void {
    this.detail = {
      status: ExternalProductLookupStatus.Found,
      barcode: item.barcode,
      name: item.name ?? null,
      brand: item.brand ?? null,
      // Search-a-licious no indexa la cantidad: queda en null y la vista lo comunica (RF-09).
      quantity: null,
      imageUrl: item.imageUrl ?? null,
      categories: item.categories ?? [],
      ingredientsText: item.ingredientsText ?? null,
      allergens: item.allergens ?? [],
      nutriScore: item.nutriScore ?? null,
      novaGroup: item.novaGroup ?? null,
    };
    this.cdr.markForCheck();
  }

  /** RF-07: cierra la ficha de detalle. */
  closeDetail(): void {
    this.detail = null;
    this.cdr.markForCheck();
  }

  /** HU-03 / RF-08 / RF-10: navega a Mi despensa precargando el producto seleccionado en el alta. */
  addToPantry(product: ExternalProductLookupResultDto): void {
    this.router.navigate(['/pantry'], {
      state: { prefillProduct: product },
    });
  }

  retry(): void {
    const value = this.query.trim();
    this.resetResults();

    if (this.mode === 'barcode') {
      if (value) {
        this.searchByBarcode(value);
      }
      return;
    }

    if (value.length >= 2) {
      this.searchByText(value);
    }
  }

  /** Une una lista separada por comas para mostrarla en la ficha de detalle. */
  joinList(values?: string[] | null): string {
    return values && values.length > 0 ? values.join(', ') : '';
  }

  private resetResults(): void {
    this.isLoading = false;
    this.hasError = false;
    this.lookupResult = null;
    this.items = [];
    this.totalCount = 0;
    this.pageCount = 0;
    this.searchStatus = null;
    this.detail = null;
  }

  private searchByBarcode(barcode: string): void {
    this.isLoading = true;
    this.hasError = false;
    this.cdr.markForCheck();

    this.externalProductService
      .getByBarcode({ barcode }, { skipHandleError: true })
      .pipe(
        tap(result => {
          this.lookupResult = result;
          // Cuando el producto existe, la ficha queda visible directamente (RF-07).
          if (result?.status === ExternalProductLookupStatus.Found) {
            this.detail = result;
          }
          this.isLoading = false;
          this.cdr.markForCheck();
        }),
        catchError(() => {
          // Fallo de red o del servidor propio: estado de error con reintento.
          this.isLoading = false;
          this.hasError = true;
          this.cdr.markForCheck();
          return EMPTY;
        }),
        finalize(() => {
          this.isLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe();
  }

  private searchByText(text: string): void {
    this.isLoading = true;
    this.hasError = false;
    this.cdr.markForCheck();

    this.externalProductService
      .getByText({ text, page: this.page, pageSize: this.pageSize }, { skipHandleError: true })
      .pipe(
        tap(result => {
          // RF-09: se conserva el estado del proveedor (RateLimited, ProviderUnavailable,
          // EmptyResults, Found, ...) para que la vista muestre el mensaje correcto.
          this.searchStatus = result?.status ?? null;
          this.items = result?.items ?? [];
          this.totalCount = result?.totalCount ?? 0;
          this.pageCount = result?.pageCount ?? 0;
          this.isLoading = false;
          this.cdr.markForCheck();
        }),
        catchError(() => {
          this.isLoading = false;
          this.hasError = true;
          this.items = [];
          this.totalCount = 0;
          this.pageCount = 0;
          this.searchStatus = null;
          this.cdr.markForCheck();
          return EMPTY;
        }),
        finalize(() => {
          this.isLoading = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe();
  }

  /** RF-09: convierte el estado devuelto por el backend en la clave de localización a mostrar. */
  statusMessageKey(status?: ExternalProductLookupStatus): string {
    switch (status) {
      case ExternalProductLookupStatus.NotFound:
        return '::ProductSearch:Status:NotFound';
      case ExternalProductLookupStatus.RateLimited:
        return '::ProductSearch:Status:RateLimited';
      case ExternalProductLookupStatus.ProviderUnavailable:
        return '::ProductSearch:Status:ProviderUnavailable';
      case ExternalProductLookupStatus.EmptyResults:
        return '::ProductSearch:Status:EmptyResults';
      default:
        return '::ProductSearch:Status:Unknown';
    }
  }

  /** RF-09: clave de localización para comunicar que un dato no fue informado. */
  missingKey(field: string): string {
    return `::ProductSearch:Missing:${field}`;
  }
}
