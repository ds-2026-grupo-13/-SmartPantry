import { LocalizationPipe } from '@abp/ng.core';
import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-ethical-notice-banner',
  standalone: true,
  imports: [LocalizationPipe],
  template: `
    <div class="alert alert-info d-flex align-items-start gap-2 mb-3" role="note" data-testid="ethical-notice-banner">
      <i class="fas fa-shield-alt mt-1" aria-hidden="true"></i>
      <div class="small">
        <div class="fw-semibold">{{ '::EthicalNotice:Title' | abpLocalization }}</div>
        <div>{{ '::EthicalNotice:DataSource' | abpLocalization }}</div>
        <div class="fw-medium">{{ '::EthicalNotice:MedicalDisclaimer' | abpLocalization }}</div>
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EthicalNoticeBannerComponent {}
