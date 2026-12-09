import type { EntityDto } from '@abp/ng.core';

export interface ExpirationAlertDto extends EntityDto<string> {
  pantryItemId?: string;
  productName?: string;
  productBrand?: string;
  expirationDate?: string | null;
  daysUntilExpiration?: number | null;
  isExpired?: boolean;
  message?: string | null;
  lastEvaluatedAt?: string;
}
