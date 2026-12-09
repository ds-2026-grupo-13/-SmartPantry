import { LocalizationPipe } from '@abp/ng.core';
import { CommonModule, DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  ExternalApiCallOutcome,
  ExternalApiQueryType,
  IntegrationMetricsService,
  IntegrationMetricsSummaryDto,
} from '@proxy/metrics';
import { EthicalNoticeBannerComponent } from '../shared/ethical-notice-banner.component';

@Component({
  selector: 'app-admin-metrics',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe, DecimalPipe, LocalizationPipe, EthicalNoticeBannerComponent],
  templateUrl: './admin-metrics.component.html',
  styleUrls: ['./admin-metrics.component.scss'],
})
export class AdminMetricsComponent implements OnInit {
  private readonly metricsService = inject(IntegrationMetricsService);
  private readonly cdr = inject(ChangeDetectorRef);

  readonly ExternalApiQueryType = ExternalApiQueryType;
  readonly ExternalApiCallOutcome = ExternalApiCallOutcome;

  summary: IntegrationMetricsSummaryDto | null = null;
  isLoading = false;
  hasError = false;

  selectedQueryType: ExternalApiQueryType | '' = '';
  selectedOutcome: ExternalApiCallOutcome | '' = '';

  ngOnInit(): void {
    this.loadMetrics();
  }

  loadMetrics(): void {
    this.isLoading = true;
    this.hasError = false;

    this.metricsService
      .getSummary(
        {
          queryType: this.selectedQueryType === '' ? undefined : this.selectedQueryType,
          outcome: this.selectedOutcome === '' ? undefined : this.selectedOutcome,
          recentLimit: 25,
        },
        { skipHandleError: true },
      )
      .subscribe({
        next: result => {
          this.summary = result;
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

  onFilterChange(): void {
    this.loadMetrics();
  }

  getQueryTypeKey(queryType: ExternalApiQueryType): string {
    return queryType === ExternalApiQueryType.Barcode
      ? '::Metrics:QueryType:Barcode'
      : '::Metrics:QueryType:TextSearch';
  }

  getOutcomeKey(outcome: ExternalApiCallOutcome): string {
    switch (outcome) {
      case ExternalApiCallOutcome.Success:
        return '::Metrics:Outcome:Success';
      case ExternalApiCallOutcome.NotFound:
        return '::Metrics:Outcome:NotFound';
      default:
        return '::Metrics:Outcome:Error';
    }
  }

  getOutcomeBadgeClass(outcome: ExternalApiCallOutcome): string {
    switch (outcome) {
      case ExternalApiCallOutcome.Success:
        return 'bg-success';
      case ExternalApiCallOutcome.NotFound:
        return 'bg-secondary';
      default:
        return 'bg-danger';
    }
  }
}
