import type { UpdateProfilePhotoInput, UserProfileDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class UserProfileService {
  private restService = inject(RestService);
  apiName = 'Default';

  get = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, UserProfileDto>(
      {
        method: 'GET',
        headers: { Accept: 'application/json' },
        url: '/api/app/user-profile',
      },
      { apiName: this.apiName, ...config },
    );

  updateProfilePhoto = (input: UpdateProfilePhotoInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, UserProfileDto>(
      {
        method: 'PUT',
        headers: { Accept: 'application/json' },
        url: '/api/app/user-profile/profile-photo',
        body: input,
      },
      { apiName: this.apiName, ...config },
    );
}
