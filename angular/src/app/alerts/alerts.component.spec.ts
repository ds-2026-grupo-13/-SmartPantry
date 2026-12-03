import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ListResultDto, LocalizationService } from '@abp/ng.core';
import { ExpirationAlertDto, ExpirationAlertService } from '@proxy/alerts';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AlertsComponent, getUrgency } from './alerts.component';

describe('AlertsComponent', () => {
  let fixture: ComponentFixture<AlertsComponent>;
  let component: AlertsComponent;
  let serviceMock: { getList: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    serviceMock = { getList: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AlertsComponent],
      providers: [
        provideRouter([]), // necesario por el routerLink a /pantry
        { provide: ExpirationAlertService, useValue: serviceMock },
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
    fixture = TestBed.createComponent(AlertsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('debe mostrar el estado de carga mientras la respuesta está pendiente', () => {
    serviceMock.getList.mockReturnValue(new Subject<ListResultDto<ExpirationAlertDto>>().asObservable());

    const compiled = createComponent();

    expect(compiled.querySelector('[data-testid="alerts-loading"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="alerts-empty"]')).toBeNull();
  });

  it('debe mostrar error y permitir reintentar', () => {
    serviceMock.getList.mockReturnValueOnce(throwError(() => new Error('Network error')));
    const compiled = createComponent();

    expect(compiled.querySelector('[data-testid="alerts-error"]')).not.toBeNull();

    serviceMock.getList.mockReturnValueOnce(of({ items: [] }));
    (compiled.querySelector('[data-testid="retry-button"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(serviceMock.getList).toHaveBeenCalledTimes(2);
    expect(compiled.querySelector('[data-testid="alerts-empty"]')).not.toBeNull();
  });

  it('debe mostrar las alertas del usuario con la etiqueta de urgencia correspondiente (RF-13)', () => {
    serviceMock.getList.mockReturnValue(
      of({
        items: [
          { id: 'a1', productName: 'Crema', productBrand: 'SanCor', expirationDate: '2026-12-01T00:00:00Z', daysUntilExpiration: -1, isExpired: true },
          { id: 'a2', productName: 'Yogur', productBrand: 'La Serenísima', expirationDate: '2026-12-02T00:00:00Z', daysUntilExpiration: 0, isExpired: false },
          { id: 'a3', productName: 'Jamón', productBrand: 'Paladini', expirationDate: '2026-12-04T00:00:00Z', daysUntilExpiration: 2, isExpired: false },
        ],
      })
    );

    const compiled = createComponent();

    expect(compiled.querySelectorAll('[data-testid="alert-row"]').length).toBe(3);
    expect(compiled.querySelector('[data-testid="alert-expired"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="alert-today"]')).not.toBeNull();
    expect(compiled.querySelector('[data-testid="alert-soon"]')).not.toBeNull();
    expect(compiled.textContent).toContain('Crema');
    expect(compiled.textContent).toContain('Jamón');
    // La fecha se muestra en UTC: no se corre al día anterior por la zona horaria
    expect(compiled.textContent).toContain('04/12/2026');
  });

  it('debe clasificar la urgencia según los días restantes', () => {
    expect(getUrgency({ isExpired: true, daysUntilExpiration: -3 })).toBe('expired');
    expect(getUrgency({ isExpired: false, daysUntilExpiration: 0 })).toBe('today');
    expect(getUrgency({ isExpired: false, daysUntilExpiration: 1 })).toBe('tomorrow');
    expect(getUrgency({ isExpired: false, daysUntilExpiration: 3 })).toBe('soon');
  });
});