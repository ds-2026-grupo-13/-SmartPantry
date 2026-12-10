import { CommonModule, DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ListService, LocalizationPipe, PagedResultDto } from '@abp/ng.core';
import { Confirmation, ConfirmationService } from '@abp/ng.theme.shared';
import {
  ExternalProductLookupResultDto,
  ExternalProductLookupStatus,
  ExternalProductService,
} from '@proxy/external-products';
import {
  CreatePantryItemDto,
  PantryItemDto,
  PantryItemStatus,
  PantryService,
  UpdatePantryItemDto,
} from '@proxy/pantry';
import { CreateProductDto, ProductService } from '@proxy/products';
import { EMPTY, throwError } from 'rxjs';
import { catchError, finalize, switchMap, tap } from 'rxjs/operators';
import { CompatibilityBadgeComponent } from '../shared/compatibility-badge/compatibility-badge.component';

export const NOTES_MAX_LENGTH = 500;

export type BarcodeLookupState = 'idle' | 'loading' | 'found' | 'notFound' | 'error';

function toNullableText(value: unknown): string | null {
  if (value === null || value === undefined) {
    return null;
  }
  const text = String(value).trim();
  return text.length > 0 ? text : null;
}

function toNullableNumber(value: unknown): number | null {
  if (value === '' || value === null || value === undefined) {
    return null;
  }
  return Number(value);
}

function toUtcDate(value: unknown): string | null {
  const text = toNullableText(value);
  return text ? `${text}T00:00:00Z` : null;
}

function buildCreateProductDto(
  barcode: string,
  name: string,
  brand: string,
  external: ExternalProductLookupResultDto | null
): CreateProductDto {
  if (!external) {
    return { barcode, name, brand };
  }

  const categories =
    external.categories && external.categories.length > 0
      ? external.categories
          .map(c => c.trim())
          .filter(c => c.length > 0)
          .join(', ')
          .slice(0, 512) || null
      : null;

  const ingredientsText = toNullableText(external.ingredientsText)?.slice(0, 4000) ?? null;

  const allergens =
    external.allergens && external.allergens.length > 0
      ? external.allergens
          .map(a => a.trim())
          .filter(a => a.length > 0 && a.length <= 64 && !a.includes(','))
      : [];

  const rawImageUrl = toNullableText(external.imageUrl);
  const imageUrl = rawImageUrl && rawImageUrl.length <= 1024 ? rawImageUrl : null;

  const rawNutriScore = toNullableText(external.nutriScore);
  const nutriScore =
    rawNutriScore && /^[A-Ea-e]$/.test(rawNutriScore) ? rawNutriScore.toUpperCase() : null;

  const novaGroup =
    typeof external.novaGroup === 'number' && external.novaGroup >= 1 && external.novaGroup <= 4
      ? external.novaGroup
      : null;

  return {
    barcode,
    name,
    brand,
    categories,
    ingredientsText,
    allergens: allergens.length > 0 ? allergens : null,
    imageUrl,
    nutriScore,
    novaGroup,
  };
}

export function validExpirationDateValidator(control: AbstractControl): ValidationErrors | null {
  const value = control.value;
  if (value === null || value === undefined || value === '') {
    return null;
  }

  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return { invalidDate: true };
  }

  const [yearStr, monthStr, dayStr] = value.split('-');
  const year = Number(yearStr);
  const month = Number(monthStr);
  const day = Number(dayStr);

  if (year < 2000 || year > 2100 || month < 1 || month > 12 || day < 1 || day > 31) {
    return { invalidDate: true };
  }

  const parsed = new Date(Date.UTC(year, month - 1, day));
  if (
    isNaN(parsed.getTime()) ||
    parsed.getUTCFullYear() !== year ||
    parsed.getUTCMonth() + 1 !== month ||
    parsed.getUTCDate() !== day
  ) {
    return { invalidDate: true };
  }

  return null;
}

@Component({
  selector: 'app-pantry',
  standalone: true,
  templateUrl: './pantry.component.html',
  styleUrls: ['./pantry.component.scss'],
  providers: [ListService],
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    LocalizationPipe,
    DatePipe,
    CompatibilityBadgeComponent,
  ],
})
export class PantryComponent implements OnInit {
  readonly list = inject(ListService);
  private readonly pantryService = inject(PantryService);
  private readonly productService = inject(ProductService);
  private readonly externalProductService = inject(ExternalProductService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly fb = inject(FormBuilder);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly PantryItemStatus = PantryItemStatus;
  readonly notesMaxLength = NOTES_MAX_LENGTH;

  data: PagedResultDto<PantryItemDto> = { items: [], totalCount: 0 };
  isLoading = true;
  hasError = false;
  actionError = false;

  statusFilter: PantryItemStatus | null = null;

  editingItem: PantryItemDto | null = null;
  editForm: FormGroup;
  isSaving = false;
  editServerError = false;

  // RF-08 + RF-10: guardar producto y agregarlo a la despensa
  isCreating = false;
  createForm: FormGroup;
  isCreatingSaving = false;
  createServerError = false;
  barcodeLookupState: BarcodeLookupState = 'idle';
  private lookedUpExternal: { barcode: string; data: ExternalProductLookupResultDto } | null = null;

  get items(): PantryItemDto[] {
    return this.data.items ?? [];
  }

  /** Producto externo activo correspondiente al código de barras actualmente escrito en el alta (RF-12). */
  get activeLookedUpProduct(): ExternalProductLookupResultDto | null {
    const currentBarcode = toNullableText(this.createForm?.get('barcode')?.value);
    if (!currentBarcode || !this.lookedUpExternal || this.lookedUpExternal.barcode !== currentBarcode) {
      return null;
    }
    return this.lookedUpExternal.data;
  }

  constructor() {
    this.editForm = this.fb.group({
      quantity: [null, [Validators.min(0)]],
      unit: ['', [Validators.maxLength(32)]],
      expirationDate: ['', [validExpirationDateValidator]],
      notes: ['', [Validators.maxLength(NOTES_MAX_LENGTH)]],
    });

    this.createForm = this.fb.group({
      barcode: ['', [Validators.required, Validators.maxLength(50), Validators.pattern(/\S/)]],
      name: ['', [Validators.required, Validators.maxLength(128), Validators.pattern(/\S/)]],
      brand: ['', [Validators.required, Validators.maxLength(64), Validators.pattern(/\S/)]],
      quantity: [null, [Validators.min(0)]],
      unit: ['', [Validators.maxLength(32)]],
      expirationDate: ['', [validExpirationDateValidator]],
      notes: ['', [Validators.maxLength(NOTES_MAX_LENGTH)]],
    });
  }

  ngOnInit(): void {
    const streamCreator = (query: any) => {
      this.isLoading = true;
      this.hasError = false;
      this.actionError = false;
      this.cdr.markForCheck();

      return this.pantryService
        .getList(
          {
            ...query,
            status: this.statusFilter,
          },
          { skipHandleError: true }
        )
        .pipe(
          tap(response => {
            this.data = response ?? { items: [], totalCount: 0 };
            this.isLoading = false;
            this.hasError = false;
            this.cdr.markForCheck();
          }),
          catchError(() => {
            this.isLoading = false;
            this.hasError = true;
            this.data = { items: [], totalCount: 0 };
            this.cdr.markForCheck();
            return EMPTY;
          })
        );
    };

    this.list.hookToQuery(streamCreator).subscribe();

    const prefill =
      typeof history !== 'undefined' && history.state ? history.state.prefillProduct : null;
    if (prefill?.barcode) {
      this.openCreateWithProduct(prefill);
      if (typeof history !== 'undefined' && typeof history.replaceState === 'function') {
        const nextState = { ...history.state };
        delete nextState.prefillProduct;
        history.replaceState(nextState, '');
      }
    }
  }

  retry(): void {
    this.list.get();
  }

  onFilterChange(status: PantryItemStatus | null): void {
    this.statusFilter = status;
    this.list.get();
  }

  openEdit(item: PantryItemDto): void {
    this.editingItem = item;
    this.editServerError = false;
    this.isSaving = false;

    const formattedDate = item.expirationDate ? item.expirationDate.substring(0, 10) : '';

    this.editForm.reset({
      quantity: item.quantity ?? null,
      unit: item.unit ?? '',
      expirationDate: formattedDate,
      notes: item.notes ?? '',
    });
  }

  cancelEdit(): void {
    if (this.isSaving) {
      return;
    }
    this.editingItem = null;
    this.editServerError = false;
    this.editForm.reset();
  }

  saveEdit(): void {
    if (!this.editingItem || !this.editingItem.id) {
      return;
    }

    this.editForm.markAllAsTouched();
    if (this.editForm.invalid) {
      return;
    }

    const raw = this.editForm.getRawValue();
    const dto: UpdatePantryItemDto = {
      quantity: toNullableNumber(raw.quantity),
      unit: toNullableText(raw.unit),
      expirationDate: toUtcDate(raw.expirationDate),
      notes: toNullableText(raw.notes),
    };

    this.isSaving = true;
    this.editServerError = false;

    this.pantryService
      .update(this.editingItem.id, dto, { skipHandleError: true })
      .pipe(
        finalize(() => {
          this.isSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: () => {
          this.editingItem = null;
          this.editForm.reset();
          this.list.get();
        },
        error: () => {
          this.editServerError = true;
          this.cdr.markForCheck();
        },
      });
  }

  openCreate(): void {
    this.isCreating = true;
    this.isCreatingSaving = false;
    this.createServerError = false;
    this.barcodeLookupState = 'idle';
    this.lookedUpExternal = null;
    this.createForm.reset({
      barcode: '',
      name: '',
      brand: '',
      quantity: null,
      unit: '',
      expirationDate: '',
      notes: '',
    });
  }

  /** Abre el modal de alta precargando un producto seleccionado desde la búsqueda de catálogo (HU-03). */
  openCreateWithProduct(product: ExternalProductLookupResultDto): void {
    this.openCreate();
    const barcode = toNullableText(product.barcode);
    if (!barcode) {
      return;
    }

    this.barcodeLookupState = 'found';
    this.lookedUpExternal = { barcode, data: product };
    this.createForm.patchValue({
      barcode,
      name: product.name ?? '',
      brand: product.brand ?? '',
    });
    this.cdr.markForCheck();
  }

  cancelCreate(): void {
    if (this.isCreatingSaving) {
      return;
    }
    this.isCreating = false;
    this.createServerError = false;
    this.barcodeLookupState = 'idle';
    this.lookedUpExternal = null;
    this.createForm.reset();
  }

  /** Consulta opcional al catálogo externo para precargar nombre y marca (sin inventar datos). */
  lookupBarcode(): void {
    const barcodeControl = this.createForm.get('barcode');
    const barcode = toNullableText(barcodeControl?.value);
    if (!barcode) {
      barcodeControl?.markAsTouched();
      return;
    }

    this.barcodeLookupState = 'loading';
    this.lookedUpExternal = null;
    this.externalProductService
      .getByBarcode({ barcode }, { skipHandleError: true })
      .pipe(
        finalize(() => {
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: result => {
          if (result?.status === ExternalProductLookupStatus.Found) {
            this.barcodeLookupState = 'found';
            this.lookedUpExternal = { barcode, data: result };
            const patch: Record<string, string> = {};
            if (result.name) {
              patch['name'] = result.name;
            }
            if (result.brand) {
              patch['brand'] = result.brand;
            }
            this.createForm.patchValue(patch);
          } else if (result?.status === ExternalProductLookupStatus.NotFound) {
            this.barcodeLookupState = 'notFound';
          } else {
            this.barcodeLookupState = 'error';
          }
          this.cdr.markForCheck();
        },
        error: () => {
          this.barcodeLookupState = 'error';
          this.lookedUpExternal = null;
          this.cdr.markForCheck();
        },
      });
  }

  /**
   * RF-08 + RF-10: guarda el producto en la base interna (el backend reutiliza el existente si el
   * código de barras ya está registrado) y lo agrega a la despensa del usuario.
   */
  saveCreate(): void {
    this.createForm.markAllAsTouched();
    if (this.createForm.invalid || this.isCreatingSaving) {
      return;
    }

    const raw = this.createForm.getRawValue();
    const barcode = String(raw.barcode).trim();
    const name = String(raw.name).trim();
    const brand = String(raw.brand).trim();
    const externalForBarcode =
      this.lookedUpExternal && this.lookedUpExternal.barcode === barcode
        ? this.lookedUpExternal.data
        : null;
    const productDto = buildCreateProductDto(barcode, name, brand, externalForBarcode);

    this.isCreatingSaving = true;
    this.createServerError = false;

    this.productService
      .create(productDto, { skipHandleError: true })
      .pipe(
        switchMap(product => {
          if (!product?.id) {
            return throwError(() => new Error('Product id was not returned.'));
          }
          const dto: CreatePantryItemDto = {
            productId: product.id,
            quantity: toNullableNumber(raw.quantity),
            unit: toNullableText(raw.unit),
            expirationDate: toUtcDate(raw.expirationDate),
            notes: toNullableText(raw.notes),
          };
          return this.pantryService.create(dto, { skipHandleError: true });
        }),
        finalize(() => {
          this.isCreatingSaving = false;
          this.cdr.markForCheck();
        })
      )
      .subscribe({
        next: () => {
          this.isCreating = false;
          this.barcodeLookupState = 'idle';
          this.lookedUpExternal = null;
          this.createForm.reset();
          this.list.get();
        },
        error: () => {
          this.createServerError = true;
          this.cdr.markForCheck();
        },
      });
  }

  markAsConsumed(item: PantryItemDto): void {
    if (!item.id || item.status === PantryItemStatus.Consumed) {
      return;
    }

    this.actionError = false;
    this.pantryService.markAsConsumed(item.id, { skipHandleError: true }).subscribe({
      next: () => {
        this.list.get();
      },
      error: () => {
        this.actionError = true;
        this.cdr.markForCheck();
      },
    });
  }

  deleteItem(item: PantryItemDto): void {
    if (!item.id) {
      return;
    }

    this.actionError = false;
    this.confirmation
      .warn('::Pantry:DeleteConfirmMessage', '::Pantry:DeleteConfirmTitle', {
        messageLocalizationParams: [item.productName || ''],
      })
      .subscribe((status: Confirmation.Status) => {
        if (status === Confirmation.Status.confirm && item.id) {
          this.pantryService.delete(item.id, { skipHandleError: true }).subscribe({
            next: () => {
              this.list.get();
            },
            error: () => {
              this.actionError = true;
              this.cdr.markForCheck();
            },
          });
        }
      });
  }
}
