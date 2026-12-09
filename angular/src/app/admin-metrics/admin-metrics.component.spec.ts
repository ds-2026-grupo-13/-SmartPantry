import { LocalizationService } from '@abp/ng.core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  ExternalApiCallOutcome,
  ExternalApiQueryType,
  IntegrationMetricsService,
  IntegrationMetricsSummaryDto,
} from '@proxy/metrics';
import { Subject, of, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { AdminMetricsComponent } from './admin-metrics.component';

describe('AdminMetricsComponent', () => {
  let component: AdminMetricsComponent;
  let fixture: ComponentFixture<AdminMetricsComponent>;

  let metricsServiceMock: {
    getSummary: ReturnType<typeof vi.fn>;
  };

  let localizationServiceMock: {
    instant: ReturnType<typeof vi.fn>;
    get: ReturnType<typeof vi.fn>;
    languageChange$: Subject<string>;
  };

  const sampleSummary: IntegrationMetricsSummaryDto = {
    totalCalls: 12,
    successCount: 8,
    notFoundCount: 2,
    errorCount: 2,
    errorRatePercent: 16.67,
    averageDurationMs: 245.5,
    barcodeCallsCount: 9,
    textSearchCallsCount: 3,
    recentEvents: [
      {
        id: '1',
        occurredAtUtc: '2026-12-03T18:00:00Z',
        provider: 'OpenFoodFacts',
        queryType: ExternalApiQueryType.Barcode,
        durationMs: 210,
        outcome: ExternalApiCallOutcome.Success,
        httpStatusCode: 200,
        errorCategory: null,
      },
      {
        id: '2',
        occurredAtUtc: '2026-12-03T17:55:00Z',
        provider: 'OpenFoodFacts',
        queryType: ExternalApiQueryType.TextSearch,
        durationMs: 480,
        outcome: ExternalApiCallOutcome.Error,
        httpStatusCode: 429,
        errorCategory: 'RateLimited',
      },
    ],
  };

  beforeEach(async () => {
    metricsServiceMock = {
      getSummary: vi.fn(),
    };

    localizationServiceMock = {
      instant: vi.fn((key: string) => key),
      get: vi.fn((key: string) => of(key)),
      languageChange$: new Subject<string>(),
    };

    await TestBed.configureTestingModule({
      imports: [AdminMetricsComponent],
      providers: [
        { provide: IntegrationMetricsService, useValue: metricsServiceMock },
        { provide: LocalizationService, useValue: localizationServiceMock },
      ],
    }).compileComponents();
  });

  it('debe mostrar estado de carga mientras la consulta está pendiente', () => {
    const pending$ = new Subject<IntegrationMetricsSummaryDto>();
    metricsServiceMock.getSummary.mockReturnValue(pending$.asObservable());

    fixture = TestBed.createComponent(AdminMetricsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(true);
    expect(el.querySelector('[data-testid="metrics-loading"]')).not.toBeNull();
    expect(el.querySelector('[data-testid="metrics-summary-cards"]')).toBeNull();
  });

  it('debe renderizar tarjetas de resumen, tabla de eventos y aviso ético al recibir métricas', () => {
    metricsServiceMock.getSummary.mockReturnValue(of(sampleSummary));

    fixture = TestBed.createComponent(AdminMetricsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(component.isLoading).toBe(false);
    expect(el.querySelector('[data-testid="metric-total-calls"]')?.textContent?.trim()).toBe('12');
    expect(el.querySelector('[data-testid="metric-query-breakdown"]')?.textContent?.trim()).toBe('9 / 3');
    expect(el.querySelector('[data-testid="metrics-events-table"]')).not.toBeNull();
    expect(el.querySelector('[data-testid="ethical-notice-banner"]')).not.toBeNull();
  });

  it('debe mostrar error y permitir reintentar cuando falla el servicio', () => {
    metricsServiceMock.getSummary.mockReturnValueOnce(throwError(() => new Error('Forbidden')));

    fixture = TestBed.createComponent(AdminMetricsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(component.hasError).toBe(true);
    expect(el.querySelector('[data-testid="metrics-error"]')).not.toBeNull();

    metricsServiceMock.getSummary.mockReturnValueOnce(
      of({ ...sampleSummary, totalCalls: 0, recentEvents: [] }),
    );
    const retryBtn = el.querySelector('[data-testid="metrics-retry"]') as HTMLButtonElement;
    retryBtn.click();
    fixture.detectChanges();

    expect(metricsServiceMock.getSummary).toHaveBeenCalledTimes(2);
    expect(component.hasError).toBe(false);
    expect(el.querySelector('[data-testid="metrics-empty"]')).not.toBeNull();
  });
});
