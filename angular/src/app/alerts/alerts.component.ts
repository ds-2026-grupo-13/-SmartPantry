import { DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import { ExpirationAlertDto, ExpirationAlertService } from '@proxy/alerts';
import { EthicalNoticeBannerComponent } from '../shared/ethical-notice-banner.component';

export type AlertUrgency = 'expired' | 'today' | 'tomorrow' | 'soon';

/** Clasifica una alerta según cuánto falta para que venza. */
export function getUrgency(alert: ExpirationAlertDto): AlertUrgency {
  if (alert.isExpired) return 'expired';
  const days = alert.daysUntilExpiration ?? 0;
  if (days <= 0) return 'today';
  if (days === 1) return 'tomorrow';
  return 'soon';
}

/**
 * "Mis alertas" (RF-13 / HU-04): alertas de vencimiento activas que genera el worker
 * para la despensa del usuario actual. El servidor ya las devuelve ordenadas por urgencia.
 */
@Component({
  selector: 'app-alerts',
  standalone: true,
  templateUrl: './alerts.component.html',
  imports: [DatePipe, RouterLink, LocalizationPipe, EthicalNoticeBannerComponent],
})
export class AlertsComponent implements OnInit {
  private readonly alertService = inject(ExpirationAlertService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly getUrgency = getUrgency;

  alerts: ExpirationAlertDto[] = [];
  isLoading = true;
  hasError = false;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading = true;
    this.hasError = false;
    this.cdr.markForCheck();

    this.alertService.getList({ skipHandleError: true }).subscribe({
      next: response => {
        this.alerts = response?.items ?? [];
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.alerts = [];
        this.isLoading = false;
        this.hasError = true;
        this.cdr.markForCheck();
      },
    });
  }
}