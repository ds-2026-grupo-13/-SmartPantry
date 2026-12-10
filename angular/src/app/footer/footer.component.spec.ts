import { LocalizationService } from '@abp/ng.core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { FooterComponent } from './footer.component';

describe('FooterComponent', () => {
  let fixture: ComponentFixture<FooterComponent>;

  beforeEach(async () => {
    const localizationServiceMock = {
      instant: vi.fn((key: string) => key),
      get: vi.fn((key: string) => of(key)),
      languageChange$: new Subject<string>(),
    };

    await TestBed.configureTestingModule({
      imports: [FooterComponent],
      providers: [{ provide: LocalizationService, useValue: localizationServiceMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();
  });

  it('debe mostrar de forma permanente el aviso ético y de origen de datos Open Food Facts (RN-01)', () => {
    const el = fixture.nativeElement as HTMLElement;
    const notice = el.querySelector('[data-testid="ethical-notice-footer"]');

    expect(notice).not.toBeNull();
    expect(notice?.textContent).toContain('::EthicalNotice:DataSource');
    expect(notice?.textContent).toContain('::EthicalNotice:MedicalDisclaimer');
  });
});
