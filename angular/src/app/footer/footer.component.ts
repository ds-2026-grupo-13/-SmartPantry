import { LocalizationPipe } from '@abp/ng.core';
import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'abp-footer',
  standalone: true,
  imports: [LocalizationPipe],
  template: `
    <div class="lpx-footbar-container end-0">
      <div class="lpx-footbar flex-column align-items-stretch gap-2 py-2">
        <div
          class="alert alert-light border mb-0 py-2 px-3 small text-muted"
          role="note"
          data-testid="ethical-notice-footer"
        >
          <strong class="text-body">
            <i class="fas fa-info-circle me-1" aria-hidden="true"></i>
            {{ '::EthicalNotice:Title' | abpLocalization }}:
          </strong>
          <span>{{ '::EthicalNotice:DataSource' | abpLocalization }}</span>
          <span class="ms-1 fw-semibold text-body">{{ '::EthicalNotice:MedicalDisclaimer' | abpLocalization }}</span>
        </div>
        <div class="d-flex flex-wrap justify-content-between align-items-center gap-2">
          <div class="lpx-footbar-copyright">
            <span>{{ currentYear }}© SmartPantry — Open Food Facts</span>
          </div>
          <div class="lpx-footbar-solo-links">
            <a href="https://world.openfoodfacts.org/" target="_blank" rel="noopener noreferrer">Open Food Facts</a>
          </div>
        </div>
      </div>
    </div>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FooterComponent {
  currentYear = new Date().getFullYear();
}
