import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ListService, LocalizationService, PagedResultDto } from '@abp/ng.core';
import { Confirmation, ConfirmationService } from '@abp/ng.theme.shared';
import { ExternalProductLookupStatus, ExternalProductService } from '@proxy/external-products';
import { PantryItemDto, PantryItemStatus, PantryService } from '@proxy/pantry';
import { CompatibilityStatus, DietaryPreferenceService } from '@proxy/preferences';
import { ProductService } from '@proxy/products';
import { Observable, Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { PantryComponent } from './pantry.component';

class FakeListService {
  private callback?: (query: any) => Observable<any>;

  hookToQuery(streamCreatorCallback: (query: any) => Observable<any>): Observable<any> {
    this.callback = streamCreatorCallback;
    return this.callback({ skipCount: 0, maxResultCount: 10 });
  }

  get(): void {
    if (this.callback) {
      this.callback({ skipCount: 0, maxResultCount: 10 }).subscribe();
    }
  }
}

describe('PantryComponent', () => {
  let component: PantryComponent;
  let fixture: ComponentFixture<PantryComponent>;

  let pantryServiceMock: {
    getList: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    markAsConsumed: ReturnType<typeof vi.fn>;
    delete: ReturnType<typeof vi.fn>;
  };

  let productServiceMock: {
    create: ReturnType<typeof vi.fn>;
  };

  let externalProductServiceMock: {
    getByBarcode: ReturnType<typeof vi.fn>;
  };

  let confirmationServiceMock: {
    warn: ReturnType<typeof vi.fn>;
  };

  let localizationServiceMock: {
    instant: ReturnType<typeof vi.fn>;
    get: ReturnType<typeof vi.fn>;
    languageChange$: Subject<string>;
  };

  beforeEach(async () => {
    pantryServiceMock = {
      getList: vi.fn(),
      create: vi.fn(),
      update: vi.fn(),
      markAsConsumed: vi.fn(),
      delete: vi.fn(),
    };

    productServiceMock = { create: vi.fn() };
    externalProductServiceMock = { getByBarcode: vi.fn() };

    confirmationServiceMock = {
      warn: vi.fn(),
    };

    localizationServiceMock = {
      instant: vi.fn((key: string) => key),
      get: vi.fn((key: string) => of(key)),
      languageChange$: new Subject<string>(),
    };

    await TestBed.configureTestingModule({
      imports: [PantryComponent],
      providers: [
        { provide: PantryService, useValue: pantryServiceMock },
        { provide: ProductService, useValue: productServiceMock },
        { provide: ExternalProductService, useValue: externalProductServiceMock },
        { provide: ConfirmationService, useValue: confirmationServiceMock },
        { provide: LocalizationService, useValue: localizationServiceMock },
        {
          provide: DietaryPreferenceService,
          useValue: {
            checkCompatibility: vi.fn(() =>
              of({
                status: CompatibilityStatus.NoWarnings,
                matchedTerms: [],
                showAlertsOnScreen: true,
              })
            ),
          },
        },
      ],
    })
      .overrideComponent(PantryComponent, {
        set: {
          providers: [{ provide: ListService, useClass: FakeListService }],
        },
      })
      .compileComponents();
  });

  it('debe mostrar el estado de carga mientras la respuesta está pendiente y no mostrar lista vacía', () => {
    const pendingSubject = new Subject<PagedResultDto<PantryItemDto>>();
    pantryServiceMock.getList.mockReturnValue(pendingSubject.asObservable());

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(true);
    expect(compiled.querySelector('[data-testid="pantry-loading"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="pantry-empty"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="pantry-results"]')).toBeNull();
  });

  it('debe mostrar el estado de error cuando falla el servicio y permitir reintentar', () => {
    pantryServiceMock.getList.mockReturnValueOnce(throwError(() => new Error('Network error')));

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(false);
    expect(component.hasError).toBe(true);
    expect(compiled.querySelector('[data-testid="pantry-error"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="pantry-empty"]')).toBeNull();

    // Al reintentar, el servicio responde con lista vacía
    pantryServiceMock.getList.mockReturnValueOnce(of({ items: [], totalCount: 0 }));
    const retryBtn = compiled.querySelector('[data-testid="retry-button"]') as HTMLButtonElement;
    retryBtn.click();
    fixture.detectChanges();

    expect(pantryServiceMock.getList).toHaveBeenCalledTimes(2);
    expect(component.hasError).toBe(false);
    expect(compiled.querySelector('[data-testid="pantry-empty"]')).not.toBeNull();
  });

  it('debe mostrar el estado de lista vacía cuando el usuario no tiene ítems', () => {
    pantryServiceMock.getList.mockReturnValue(of({ items: [], totalCount: 0 }));

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(false);
    expect(component.hasError).toBe(false);
    expect(compiled.querySelector('[data-testid="pantry-empty"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="pantry-loading"]')).toBeNull();
  });

  it('debe mostrar el estado con resultados e indicar textos localizados para datos faltantes (RF-09)', () => {
    const mockItems: PantryItemDto[] = [
      {
        id: 'item-1',
        productId: 'prod-1',
        productName: 'Leche Entera',
        productBrand: 'La Serenísima',
        quantity: 2,
        unit: 'L',
        expirationDate: '2026-11-10T00:00:00Z',
        status: PantryItemStatus.Active,
        isExpiringSoon: true,
      },
      {
        id: 'item-2',
        productId: 'prod-2',
        productName: 'Sal Fina',
        productBrand: 'Dos Anclas',
        quantity: null,
        unit: null,
        expirationDate: null,
        status: PantryItemStatus.Active,
        isExpiringSoon: false,
      },
    ];

    pantryServiceMock.getList.mockReturnValue(of({ items: mockItems, totalCount: 2 }));

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const rows = compiled.querySelectorAll('[data-testid="pantry-item-row"]');
    expect(rows.length).toBe(2);
    expect(compiled.textContent).toContain('Leche Entera');
    expect(compiled.textContent).toContain('Sal Fina');
    expect(compiled.querySelector('[data-testid="missing-quantity"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-unit"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-expiration"]')).not.toBeNull();
  });

  it('no debe invocar al servidor al editar con cantidad negativa o fecha inválida', () => {
    const item: PantryItemDto = {
      id: 'item-1',
      productId: 'prod-1',
      productName: 'Yogur Frutilla',
      productBrand: 'SanCor',
      quantity: 1,
      unit: 'u',
      expirationDate: '2026-11-20T00:00:00Z',
      status: PantryItemStatus.Active,
    };

    pantryServiceMock.getList.mockReturnValue(of({ items: [item], totalCount: 1 }));

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    component.openEdit(item);
    fixture.detectChanges();

    // 1. Cantidad negativa
    component.editForm.patchValue({
      quantity: -3,
      unit: 'u',
      expirationDate: '2026-11-20',
    });

    component.saveEdit();
    fixture.detectChanges();

    expect(component.editForm.invalid).toBe(true);
    expect(pantryServiceMock.update).not.toHaveBeenCalled();
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[data-testid="error-quantity-min"]')
    ).not.toBeNull();

    // 2. Fecha inválida
    component.editForm.patchValue({
      quantity: 2,
      unit: 'u',
      expirationDate: '1990-02-31',
    });

    component.saveEdit();
    fixture.detectChanges();

    expect(component.editForm.invalid).toBe(true);
    expect(pantryServiceMock.update).not.toHaveBeenCalled();
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[data-testid="error-invalid-date"]')
    ).not.toBeNull();
  });

  it('debe pedir confirmación previa antes de eliminar y cancelar sin llamar al servidor si el usuario rechaza', () => {
    const item: PantryItemDto = {
      id: 'item-delete-1',
      productId: 'prod-1',
      productName: 'Arroz Largo Fino',
      productBrand: 'Gallo',
      quantity: 1,
      unit: 'kg',
      expirationDate: null,
      status: PantryItemStatus.Active,
    };

    pantryServiceMock.getList.mockReturnValue(of({ items: [item], totalCount: 1 }));

    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    // Caso 1: Usuario cancela la confirmación -> NO se llama a delete
    confirmationServiceMock.warn.mockReturnValueOnce(of(Confirmation.Status.reject));
    component.deleteItem(item);

    expect(confirmationServiceMock.warn).toHaveBeenCalledTimes(1);
    expect(pantryServiceMock.delete).not.toHaveBeenCalled();

    // Caso 2: Usuario confirma la eliminación -> SE llama a delete
    confirmationServiceMock.warn.mockReturnValueOnce(of(Confirmation.Status.confirm));
    pantryServiceMock.delete.mockReturnValueOnce(of(undefined));
    component.deleteItem(item);

    expect(confirmationServiceMock.warn).toHaveBeenCalledTimes(2);
    expect(pantryServiceMock.delete).toHaveBeenCalledWith('item-delete-1', {
      skipHandleError: true,
    });
  });

  describe('Guardar y agregar a la despensa (RF-08 + RF-10)', () => {
    function createComponentWithEmptyList(): HTMLElement {
      pantryServiceMock.getList.mockReturnValue(of({ items: [], totalCount: 0 }));
      fixture = TestBed.createComponent(PantryComponent);
      component = fixture.componentInstance;
      fixture.detectChanges();
      return fixture.nativeElement as HTMLElement;
    }

    it('debe abrir el formulario de alta con el boton "Agregar"', () => {
      const compiled = createComponentWithEmptyList();
      expect(compiled.querySelector('[data-testid="create-panel"]')).toBeNull();

      (compiled.querySelector('[data-testid="add-button"]') as HTMLButtonElement).click();
      fixture.detectChanges();

      expect(component.isCreating).toBe(true);
      expect(compiled.querySelector('[data-testid="create-panel"]')).not.toBeNull();
    });

    it('no debe invocar al servidor si faltan datos obligatorios o la nota es demasiado larga', () => {
      const compiled = createComponentWithEmptyList();
      component.openCreate();
      fixture.detectChanges();

      component.saveCreate();
      fixture.detectChanges();

      expect(component.createForm.invalid).toBe(true);
      expect(productServiceMock.create).not.toHaveBeenCalled();
      expect(compiled.querySelector('[data-testid="error-barcode-required"]')).not.toBeNull();
      expect(compiled.querySelector('[data-testid="error-name-required"]')).not.toBeNull();
      expect(compiled.querySelector('[data-testid="error-brand-required"]')).not.toBeNull();

      component.createForm.patchValue({
        barcode: '7790001234567',
        name: 'Arroz',
        brand: 'Gallo',
        notes: 'a'.repeat(501),
      });
      component.saveCreate();
      fixture.detectChanges();

      expect(component.createForm.get('notes')?.hasError('maxlength')).toBe(true);
      expect(productServiceMock.create).not.toHaveBeenCalled();
      expect(pantryServiceMock.create).not.toHaveBeenCalled();
    });

    it('debe guardar el producto y luego agregarlo a la despensa con cantidad, unidad, vencimiento y nota', () => {
      createComponentWithEmptyList();
      productServiceMock.create.mockReturnValue(of({ id: 'prod-1', name: 'Arroz', brand: 'Gallo' }));
      pantryServiceMock.create.mockReturnValue(of({ id: 'item-1' }));

      component.openCreate();
      component.createForm.patchValue({
        barcode: ' 7790001234567 ',
        name: ' Arroz ',
        brand: ' Gallo ',
        quantity: 2,
        unit: ' kg ',
        expirationDate: '2027-05-10',
        notes: ' Para el domingo ',
      });
      component.saveCreate();

      expect(productServiceMock.create).toHaveBeenCalledWith(
        { barcode: '7790001234567', name: 'Arroz', brand: 'Gallo' },
        { skipHandleError: true }
      );
      expect(pantryServiceMock.create).toHaveBeenCalledWith(
        {
          productId: 'prod-1',
          quantity: 2,
          unit: 'kg',
          expirationDate: '2027-05-10T00:00:00Z',
          notes: 'Para el domingo',
        },
        { skipHandleError: true }
      );
      expect(component.isCreating).toBe(false);
      // Recarga el listado luego de agregar
      expect(pantryServiceMock.getList).toHaveBeenCalledTimes(2);
    });

    it('debe enviar los campos opcionales como null cuando se dejan vacios', () => {
      createComponentWithEmptyList();
      productServiceMock.create.mockReturnValue(of({ id: 'prod-2' }));
      pantryServiceMock.create.mockReturnValue(of({ id: 'item-2' }));

      component.openCreate();
      component.createForm.patchValue({ barcode: '123', name: 'Sal', brand: 'Celusal' });
      component.saveCreate();

      expect(pantryServiceMock.create).toHaveBeenCalledWith(
        { productId: 'prod-2', quantity: null, unit: null, expirationDate: null, notes: null },
        { skipHandleError: true }
      );
    });

    it('debe mostrar un error y mantener el formulario abierto si falla el guardado', () => {
      const compiled = createComponentWithEmptyList();
      productServiceMock.create.mockReturnValue(throwError(() => new Error('boom')));

      component.openCreate();
      component.createForm.patchValue({ barcode: '123', name: 'Sal', brand: 'Celusal' });
      component.saveCreate();
      fixture.detectChanges();

      expect(pantryServiceMock.create).not.toHaveBeenCalled();
      expect(component.isCreating).toBe(true);
      expect(component.isCreatingSaving).toBe(false);
      expect(compiled.querySelector('[data-testid="create-server-error"]')).not.toBeNull();
    });

    it('debe precargar nombre y marca desde el catalogo externo sin inventar datos faltantes', () => {
      createComponentWithEmptyList();
      externalProductServiceMock.getByBarcode.mockReturnValue(
        of({ status: ExternalProductLookupStatus.Found, barcode: '123', name: 'Leche', brand: null })
      );

      component.openCreate();
      component.createForm.patchValue({ barcode: '123' });
      component.lookupBarcode();

      expect(component.barcodeLookupState).toBe('found');
      expect(component.createForm.get('name')?.value).toBe('Leche');
      expect(component.createForm.get('brand')?.value).toBe('');

      externalProductServiceMock.getByBarcode.mockReturnValue(
        of({ status: ExternalProductLookupStatus.NotFound, barcode: '999' })
      );
      component.createForm.patchValue({ barcode: '999' });
      component.lookupBarcode();
      expect(component.barcodeLookupState).toBe('notFound');

      externalProductServiceMock.getByBarcode.mockReturnValue(throwError(() => new Error('down')));
      component.lookupBarcode();
      expect(component.barcodeLookupState).toBe('error');
    });

    it('debe persistir los metadatos del catalogo externo al guardar tras lookupBarcode (RF-08)', () => {
      createComponentWithEmptyList();
      externalProductServiceMock.getByBarcode.mockReturnValue(
        of({
          status: ExternalProductLookupStatus.Found,
          barcode: '3017620422003',
          name: 'Nutella',
          brand: 'Ferrero',
          categories: ['Breakfasts', 'Spreads'],
          ingredientsText: 'Azucar, aceite de palma, avellanas',
          allergens: ['milk', 'nuts'],
          imageUrl: 'https://images.openfoodfacts.org/nutella.jpg',
          nutriScore: 'e',
          novaGroup: 4,
        })
      );
      productServiceMock.create.mockReturnValue(of({ id: 'prod-nutella' }));
      pantryServiceMock.create.mockReturnValue(of({ id: 'item-nutella' }));

      component.openCreate();
      component.createForm.patchValue({ barcode: '3017620422003' });
      component.lookupBarcode();
      component.saveCreate();

      expect(productServiceMock.create).toHaveBeenCalledWith(
        {
          barcode: '3017620422003',
          name: 'Nutella',
          brand: 'Ferrero',
          categories: 'Breakfasts, Spreads',
          ingredientsText: 'Azucar, aceite de palma, avellanas',
          allergens: ['milk', 'nuts'],
          imageUrl: 'https://images.openfoodfacts.org/nutella.jpg',
          nutriScore: 'E',
          novaGroup: 4,
        },
        { skipHandleError: true }
      );
    });

    it('no debe llamar a pantryService.create si el producto devuelto no trae id', () => {
      const compiled = createComponentWithEmptyList();
      productServiceMock.create.mockReturnValue(of({ name: 'Sin ID' }));

      component.openCreate();
      component.createForm.patchValue({ barcode: '7790001', name: 'Agua', brand: 'Villavicencio' });
      component.saveCreate();
      fixture.detectChanges();

      expect(pantryServiceMock.create).not.toHaveBeenCalled();
      expect(component.createServerError).toBe(true);
      expect(compiled.querySelector('[data-testid="create-server-error"]')).not.toBeNull();
    });

    it('al reintentar con el mismo codigo tras fallo al crear el item, reutiliza el mismo productId sin crear items duplicados (RN-04)', () => {
      createComponentWithEmptyList();
      // El backend devuelve el mismo producto existente para el mismo codigo de barras
      productServiceMock.create.mockReturnValue(
        of({ id: 'prod-reutilizado', barcode: '7790895000997', name: 'Coca-Cola', brand: 'Coca-Cola' })
      );
      pantryServiceMock.create
        .mockReturnValueOnce(throwError(() => new Error('temporary failure')))
        .mockReturnValueOnce(of({ id: 'item-ok', productId: 'prod-reutilizado' }));

      component.openCreate();
      component.createForm.patchValue({
        barcode: '7790895000997',
        name: 'Coca-Cola',
        brand: 'Coca-Cola',
        quantity: 1,
      });

      // Primer intento: falla el paso 2, el modal sigue abierto para reintentar
      component.saveCreate();
      expect(component.createServerError).toBe(true);
      expect(component.isCreating).toBe(true);

      // Reintento: vuelve a recibir 'prod-reutilizado' y completa el alta con un unico item exitoso
      component.saveCreate();
      expect(productServiceMock.create).toHaveBeenCalledTimes(2);
      expect(pantryServiceMock.create).toHaveBeenCalledTimes(2);
      expect(pantryServiceMock.create).toHaveBeenNthCalledWith(
        1,
        expect.objectContaining({ productId: 'prod-reutilizado' }),
        { skipHandleError: true }
      );
      expect(pantryServiceMock.create).toHaveBeenNthCalledWith(
        2,
        expect.objectContaining({ productId: 'prod-reutilizado' }),
        { skipHandleError: true }
      );
      expect(component.isCreating).toBe(false);
    });

    it('debe mostrar el badge de compatibilidad (RF-12) al precargar un producto desde la busqueda o por codigo', () => {
      const compiled = createComponentWithEmptyList();

      component.openCreateWithProduct({
        status: ExternalProductLookupStatus.Found,
        barcode: '3017620422003',
        name: 'Nutella',
        brand: 'Ferrero',
        ingredientsText: 'Azucar, avellanas, leche',
        allergens: ['milk', 'nuts'],
      });
      fixture.detectChanges();

      expect(component.isCreating).toBe(true);
      expect(component.createForm.get('barcode')?.value).toBe('3017620422003');
      expect(component.createForm.get('name')?.value).toBe('Nutella');
      expect(component.activeLookedUpProduct?.barcode).toBe('3017620422003');
      expect(compiled.querySelector('[data-testid="create-compatibility"]')).not.toBeNull();
    });
  });

  describe('Notas privadas (RF-14)', () => {
    const itemWithNote: PantryItemDto = {
      id: 'item-note-1',
      productId: 'prod-1',
      productName: 'Lentejas',
      productBrand: 'Marolio',
      quantity: 1,
      unit: 'paquete',
      expirationDate: null,
      notes: 'Comprar mas',
      status: PantryItemStatus.Active,
    };

    beforeEach(() => {
      pantryServiceMock.getList.mockReturnValue(
        of({
          items: [itemWithNote, { ...itemWithNote, id: 'item-note-2', notes: null }],
          totalCount: 2,
        })
      );
      fixture = TestBed.createComponent(PantryComponent);
      component = fixture.componentInstance;
      fixture.detectChanges();
    });

    it('debe mostrar la nota solo en los items que la tienen', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const notes = compiled.querySelectorAll('[data-testid="item-notes"]');
      expect(notes.length).toBe(1);
      expect(notes[0].textContent).toContain('Comprar mas');
    });

    it('debe precargar la nota al editar y enviarla actualizada', () => {
      pantryServiceMock.update.mockReturnValue(of({}));

      component.openEdit(itemWithNote);
      expect(component.editForm.get('notes')?.value).toBe('Comprar mas');

      component.editForm.patchValue({ notes: '  Nota nueva  ' });
      component.saveEdit();

      expect(pantryServiceMock.update).toHaveBeenCalledWith(
        'item-note-1',
        expect.objectContaining({ notes: 'Nota nueva' }),
        { skipHandleError: true }
      );
    });

    it('debe permitir borrar la nota enviando null', () => {
      pantryServiceMock.update.mockReturnValue(of({}));

      component.openEdit(itemWithNote);
      component.editForm.patchValue({ notes: '   ' });
      component.saveEdit();

      expect(pantryServiceMock.update).toHaveBeenCalledWith(
        'item-note-1',
        expect.objectContaining({ notes: null }),
        { skipHandleError: true }
      );
    });

    it('no debe invocar al servidor si la nota supera los 500 caracteres', () => {
      component.openEdit(itemWithNote);
      component.editForm.patchValue({ notes: 'a'.repeat(501) });
      component.saveEdit();
      fixture.detectChanges();

      expect(component.editForm.get('notes')?.hasError('maxlength')).toBe(true);
      expect(pantryServiceMock.update).not.toHaveBeenCalled();
      expect(
        (fixture.nativeElement as HTMLElement).querySelector('[data-testid="error-notes-maxlength"]')
      ).not.toBeNull();
    });
  });});
