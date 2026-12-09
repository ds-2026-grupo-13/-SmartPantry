import type { ExpirationAlertDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import type { ListResultDto } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ExpirationAlertService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  getList = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ListResultDto<ExpirationAlertDto>>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/expiration-alert',
    },
    { apiName: this.apiName,...config });
}