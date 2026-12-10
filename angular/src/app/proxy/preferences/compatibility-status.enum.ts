import { mapEnumToOptions } from '@abp/ng.core';

export enum CompatibilityStatus {
  NoWarnings = 1,
  HasWarnings = 2,
  Unverifiable = 3,
}

export const compatibilityStatusOptions = mapEnumToOptions(CompatibilityStatus);
