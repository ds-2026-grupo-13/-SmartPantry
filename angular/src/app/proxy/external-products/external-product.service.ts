import type {
  ExternalProductLookupResultDto,
  ExternalProductSearchResultDto,
  GetExternalProductInput,
  GetExternalProductSearchInput,
} from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ExternalProductService {
  private restService = inject(RestService);
  apiName = 'Default';

  /** RF-05: consulta un producto por su código de barras. */
  getByBarcode = (input: GetExternalProductInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalProductLookupResultDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/external-product/by-barcode',
      params: { barcode: input.barcode },
    },
    { apiName: this.apiName, ...config });

  /** RF-06: busca productos por texto libre con paginación. */
  getByText = (input: GetExternalProductSearchInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ExternalProductSearchResultDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/external-product/by-text',
      params: { text: input.text, page: input.page, pageSize: input.pageSize },
    },
    { apiName: this.apiName, ...config });
}
