import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { LocalizationService } from '@abp/ng.core';
import {
  ExternalProductLookupResultDto,
  ExternalProductLookupStatus,
  ExternalProductSearchResultDto,
  ExternalProductService,
} from '@proxy/external-products';
import { CompatibilityStatus, DietaryPreferenceService } from '@proxy/preferences';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ProductSearchComponent } from './product-search.component';

describe('ProductSearchComponent', () => {
  let component: ProductSearchComponent;
  let fixture: ComponentFixture<ProductSearchComponent>;

  let externalProductServiceMock: {
    getByBarcode: ReturnType<typeof vi.fn>;
    getByText: ReturnType<typeof vi.fn>;
  };

  let localizationServiceMock: {
    instant: ReturnType<typeof vi.fn>;
    get: ReturnType<typeof vi.fn>;
    languageChange$: Subject<string>;
  };

  beforeEach(async () => {
    externalProductServiceMock = {
      getByBarcode: vi.fn(),
      getByText: vi.fn(),
    };

    localizationServiceMock = {
      instant: vi.fn((key: string) => key),
      get: vi.fn((key: string) => of(key)),
      languageChange$: new Subject<string>(),
    };

    await TestBed.configureTestingModule({
      imports: [ProductSearchComponent],
      providers: [
        { provide: ExternalProductService, useValue: externalProductServiceMock },
        { provide: LocalizationService, useValue: localizationServiceMock },
        {
          provide: DietaryPreferenceService,
          useValue: {
            checkCompatibility: vi.fn(() =>
              of({
                status: CompatibilityStatus.NoWarnings,
                matchedTerms: [],
                showAlertsOnScreen: true,
              }),
            ),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProductSearchComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('debe iniciar en modo código de barras y permitir alternar a texto (RF-05/RF-06)', () => {
    expect(component.mode).toBe('barcode');

    component.switchMode('text');
    fixture.detectChanges();

    expect(component.mode).toBe('text');
  });

  it('debe mostrar el estado de carga mientras la consulta al catálogo está pendiente', () => {
    const pendingSubject = new Subject<ExternalProductLookupResultDto>();
    externalProductServiceMock.getByBarcode.mockReturnValue(pendingSubject.asObservable());

    component.query = '3017620422003';
    component.search();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(true);
    expect(compiled.querySelector('[data-testid="search-loading"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="product-detail"]')).toBeNull();
  });

  it('debe mostrar el estado de error y permitir reintentar cuando falla la red', () => {
    externalProductServiceMock.getByBarcode.mockReturnValueOnce(
      throwError(() => new Error('Network error'))
    );

    component.query = '3017620422003';
    component.search();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(false);
    expect(component.hasError).toBe(true);
    expect(compiled.querySelector('[data-testid="search-error"]')).not.toBeNull();

    // Al reintentar, el servicio responde correctamente
    externalProductServiceMock.getByBarcode.mockReturnValueOnce(
      of({
        status: ExternalProductLookupStatus.Found,
        barcode: '3017620422003',
        name: 'Nutella',
      })
    );

    const retryBtn = compiled.querySelector('[data-testid="retry-button"]') as HTMLButtonElement;
    retryBtn.click();
    fixture.detectChanges();

    expect(externalProductServiceMock.getByBarcode).toHaveBeenCalledTimes(2);
    expect(component.hasError).toBe(false);
    expect(compiled.querySelector('[data-testid="product-detail"]')).not.toBeNull();
  });

  it('debe comunicar como estado de información cuando el proveedor no encuentra el código (RF-05/RF-09)', () => {
    externalProductServiceMock.getByBarcode.mockReturnValue(
      of({
        status: ExternalProductLookupStatus.NotFound,
        barcode: '0000000000000',
      })
    );

    component.query = '0000000000000';
    component.search();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.hasError).toBe(false);
    expect(compiled.querySelector('[data-testid="search-status"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="product-detail"]')).toBeNull();
  });

  it('debe buscar por texto libre, mostrar la lista paginada y navegar entre páginas (RF-06)', () => {
    component.switchMode('text');
    component.query = 'nutella';

    const mockResponse: ExternalProductSearchResultDto = {
      status: ExternalProductLookupStatus.Found,
      text: 'nutella',
      page: 1,
      pageSize: 10,
      pageCount: 3,
      totalCount: 25,
      items: [
        { barcode: '111', name: 'Nutella 400g', brand: 'Ferrero' },
        { barcode: '222', name: 'Nutella Biscuits', brand: 'Ferrero' },
      ],
    };

    externalProductServiceMock.getByText.mockReturnValue(of(mockResponse));
    component.search();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const rows = compiled.querySelectorAll('[data-testid="search-result-row"]');
    expect(rows.length).toBe(2);
    expect(compiled.textContent).toContain('Nutella 400g');
    expect(compiled.textContent).toContain('Nutella Biscuits');

    // Navegar a la página siguiente
    externalProductServiceMock.getByText.mockReturnValue(
      of({ ...mockResponse, page: 2, items: [{ barcode: '333', name: 'Nutella B-ready' }] })
    );

    const nextBtn = compiled.querySelector('[data-testid="page-next"]') as HTMLButtonElement;
    nextBtn.click();
    fixture.detectChanges();

    expect(externalProductServiceMock.getByText).toHaveBeenCalledWith(
      { text: 'nutella', page: 2, pageSize: 10 },
      expect.anything()
    );
  });

  it('debe mostrar el estado vacío cuando la búsqueda por texto no tiene coincidencias (RF-06/RF-09)', () => {
    component.switchMode('text');
    component.query = 'zzzznoexiste';

    externalProductServiceMock.getByText.mockReturnValue(
      of({
        status: ExternalProductLookupStatus.EmptyResults,
        text: 'zzzznoexiste',
        page: 1,
        pageSize: 10,
        pageCount: 0,
        totalCount: 0,
        items: [],
      })
    );

    component.search();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="search-empty"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="search-results"]')).toBeNull();
  });

  it('no debe mostrar el vacío ni estados al cambiar a modo texto sin haber buscado', () => {
    component.switchMode('text');
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.mode).toBe('text');
    expect(component.searchStatus).toBeNull();
    expect(compiled.querySelector('[data-testid="search-empty"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="search-status"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="search-results"]')).toBeNull();
    expect(externalProductServiceMock.getByText).not.toHaveBeenCalled();
  });

  /** Ejecuta una búsqueda por texto cuya respuesta del backend tiene el estado indicado (RF-09). */
  function searchTextWithStatus(status: ExternalProductLookupStatus): void {
    component.switchMode('text');
    component.query = 'nutella';

    externalProductServiceMock.getByText.mockReturnValue(
      of({
        status,
        text: 'nutella',
        page: 1,
        pageSize: 10,
        pageCount: 0,
        totalCount: 0,
        items: [],
      })
    );

    component.search();
    fixture.detectChanges();
  }

  it('debe mostrar el mensaje del proveedor cuando no está disponible y no el vacío (RF-09)', () => {
    searchTextWithStatus(ExternalProductLookupStatus.ProviderUnavailable);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.searchStatus).toBe(ExternalProductLookupStatus.ProviderUnavailable);
    expect(compiled.querySelector('[data-testid="search-status"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="search-empty"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="search-results"]')).toBeNull();
    expect(compiled.textContent).toContain(
      component.statusMessageKey(ExternalProductLookupStatus.ProviderUnavailable)
    );
  });

  it('debe mostrar el mensaje de límite de consultas y no el vacío (RF-09)', () => {
    searchTextWithStatus(ExternalProductLookupStatus.RateLimited);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.searchStatus).toBe(ExternalProductLookupStatus.RateLimited);
    expect(compiled.querySelector('[data-testid="search-status"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="search-empty"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="search-results"]')).toBeNull();
    expect(compiled.textContent).toContain(
      component.statusMessageKey(ExternalProductLookupStatus.RateLimited)
    );
  });

  it('debe abrir la ficha de detalle (RF-07) e indicar textos de datos faltantes sin inventar (RF-09)', () => {
    component.switchMode('text');
    component.query = 'nutella';

    externalProductServiceMock.getByText.mockReturnValue(
      of({
        status: ExternalProductLookupStatus.Found,
        totalCount: 1,
        pageCount: 1,
        items: [
          {
            barcode: '3017620422003',
            name: 'Nutella',
            brand: null,
            imageUrl: null,
            categories: [],
            ingredientsText: null,
            allergens: [],
            nutriScore: null,
            novaGroup: null,
          },
        ],
      })
    );

    component.search();
    fixture.detectChanges();

    // Abrir detalle haciendo click en el ítem
    const row = fixture.nativeElement.querySelector(
      '[data-testid="search-result-row"]'
    ) as HTMLElement;
    row.click();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="product-detail"]')).not.toBeNull();
    expect(compiled.textContent).toContain('3017620422003');

    // RF-09: cada dato faltante tiene su indicador explícito
    expect(compiled.querySelector('[data-testid="missing-Brand"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-Image"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-Categories"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-Ingredients"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-Allergens"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-NutriScore"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="missing-NovaGroup"]')).not.toBeNull();
  });

  it('debe cerrar la ficha de detalle al pulsar Cerrar (RF-07)', () => {
    component.detail = {
      status: ExternalProductLookupStatus.Found,
      barcode: '12345678',
      name: 'Producto Test',
    };
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="product-detail"]')).not.toBeNull();

    const closeBtn = compiled.querySelector('[data-testid="detail-close"]') as HTMLButtonElement;
    closeBtn.click();
    fixture.detectChanges();

    expect(component.detail).toBeNull();
    expect(compiled.querySelector('[data-testid="product-detail"]')).toBeNull();
  });

  it('no debe invocar al servicio si el texto tiene menos de 2 caracteres en modo texto', () => {
    component.switchMode('text');
    component.query = 'a';
    component.search();
    fixture.detectChanges();

    expect(externalProductServiceMock.getByText).not.toHaveBeenCalled();
  });

  it('debe permitir enviar el producto del detalle directo al alta de Mi despensa (HU-03)', () => {
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const detailProduct: ExternalProductLookupResultDto = {
      status: ExternalProductLookupStatus.Found,
      barcode: '3017620422003',
      name: 'Nutella',
      brand: 'Ferrero',
    };
    component.detail = detailProduct;
    fixture.detectChanges();

    const addBtn = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="detail-add-to-pantry"]'
    ) as HTMLButtonElement;
    expect(addBtn).not.toBeNull();
    addBtn.click();

    expect(navSpy).toHaveBeenCalledWith(['/pantry'], {
      state: { prefillProduct: detailProduct },
    });
  });
});
