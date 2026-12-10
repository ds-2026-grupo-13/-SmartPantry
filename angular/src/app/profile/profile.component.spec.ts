import { LocalizationService } from '@abp/ng.core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { UserProfileDto, UserProfileService } from '@proxy/profile';
import { Subject, of } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ProfileComponent } from './profile.component';

describe('ProfileComponent', () => {
  let component: ProfileComponent;
  let fixture: ComponentFixture<ProfileComponent>;

  let profileServiceMock: {
    get: ReturnType<typeof vi.fn>;
    updateProfilePhoto: ReturnType<typeof vi.fn>;
  };

  const sampleProfile: UserProfileDto = {
    userName: 'akeem',
    email: 'akeem@smartpantry.local',
    name: 'Akeem',
    surname: 'Silva',
    profilePhotoUrl: null,
  };

  beforeEach(async () => {
    profileServiceMock = {
      get: vi.fn().mockReturnValue(of(sampleProfile)),
      updateProfilePhoto: vi.fn(),
    };

    const localizationServiceMock = {
      instant: vi.fn((key: string) => key),
      get: vi.fn((key: string) => of(key)),
      languageChange$: new Subject<string>(),
    };

    await TestBed.configureTestingModule({
      imports: [ProfileComponent],
      providers: [
        { provide: UserProfileService, useValue: profileServiceMock },
        { provide: LocalizationService, useValue: localizationServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ProfileComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('debe mostrar las iniciales cuando el usuario no tiene foto configurada', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[data-testid="profile-avatar-fallback"]')?.textContent?.trim()).toBe('AS');
  });

  it('debe validar una URL inválida y no llamar al servicio', () => {
    component.form.patchValue({ profilePhotoUrl: 'ftp://invalid-url' });
    component.savePhoto();
    fixture.detectChanges();

    expect(profileServiceMock.updateProfilePhoto).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('[data-testid="profile-photo-validation-error"]')).not.toBeNull();
  });

  it('debe guardar una URL válida y mostrar mensaje de éxito', () => {
    const newUrl = 'https://cdn.example.com/avatar.png';
    profileServiceMock.updateProfilePhoto.mockReturnValue(
      of({ ...sampleProfile, profilePhotoUrl: newUrl }),
    );

    component.form.patchValue({ profilePhotoUrl: newUrl });
    component.savePhoto();
    fixture.detectChanges();

    expect(profileServiceMock.updateProfilePhoto).toHaveBeenCalledWith(
      { profilePhotoUrl: newUrl },
      { skipHandleError: true },
    );
    expect(component.saveSuccess).toBe(true);
    expect(fixture.nativeElement.querySelector('[data-testid="profile-save-success"]')).not.toBeNull();
  });

  it('debe navegar a la gestión de cuenta de ABP para editar nombre visible y correo (RF-02)', () => {
    const router = TestBed.inject(Router);
    const navSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const btn = (fixture.nativeElement as HTMLElement).querySelector(
      '[data-testid="profile-manage-account-button"]'
    ) as HTMLButtonElement;
    expect(btn).not.toBeNull();
    btn.click();

    expect(navSpy).toHaveBeenCalledWith(['/account/manage']);
  });
});
