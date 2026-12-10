import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';

export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
  },
  {
    path: 'pantry',
    canActivate: [authGuard],
    loadComponent: () => import('./pantry/pantry.component').then(c => c.PantryComponent),
  },
    {
    path: 'preferences',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./preferences/preferences.component').then(c => c.PreferencesComponent),
  },
    {
    path: 'alerts',
    canActivate: [authGuard],
    loadComponent: () => import('./alerts/alerts.component').then(c => c.AlertsComponent),
  },
  {
    path: 'product-search',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./product-search/product-search.component').then(c => c.ProductSearchComponent),
  },
  {
    path: 'profile',
    canActivate: [authGuard],
    loadComponent: () => import('./profile/profile.component').then(c => c.ProfileComponent),
  },
  {
    path: 'admin/metrics',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'SmartPantry.Metrics' },
    loadComponent: () => import('./admin-metrics/admin-metrics.component').then(c => c.AdminMetricsComponent),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(c => c.createRoutes()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(c => c.createRoutes()),
  },
  {
    path: 'tenant-management',
    loadChildren: () => import('@abp/ng.tenant-management').then(c => c.createRoutes()),
  },
  {
    path: 'setting-management',
    loadChildren: () => import('@abp/ng.setting-management').then(c => c.createRoutes()),
  },
];
