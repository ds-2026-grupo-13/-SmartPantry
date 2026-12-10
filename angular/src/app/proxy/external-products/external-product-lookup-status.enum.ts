import { mapEnumToOptions } from '@abp/ng.core';

export enum ExternalProductLookupStatus {
  Found = 0,
  NotFound = 1,
  RateLimited = 2,
  ProviderUnavailable = 3,
  /**
   * La búsqueda por texto no encontró ningún producto coincidente.
   * Es un resultado válido y no un error.
   */
  EmptyResults = 4,
}

export const externalProductLookupStatusOptions = mapEnumToOptions(ExternalProductLookupStatus);
