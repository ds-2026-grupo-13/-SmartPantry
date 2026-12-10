import { LocalizationPipe } from '@abp/ng.core';
import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { UserProfileDto, UserProfileService } from '@proxy/profile';

function optionalHttpUrlValidator(control: AbstractControl): ValidationErrors | null {
  const value = (control.value ?? '').trim();
  if (!value) {
    return null;
  }

  try {
    const parsed = new URL(value);
    if (parsed.protocol === 'http:' || parsed.protocol === 'https:') {
      return null;
    }
  } catch {
    // URL inválida
  }

  return { invalidUrl: true };
}

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, LocalizationPipe],
  templateUrl: './profile.component.html',
  styleUrls: ['./profile.component.scss'],
})
export class ProfileComponent implements OnInit {
  private readonly profileService = inject(UserProfileService);
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  profile: UserProfileDto | null = null;
  isLoading = false;
  hasError = false;
  isSaving = false;
  saveSuccess = false;
  saveError = false;
  previewImageError = false;

  readonly form = this.fb.group({
    profilePhotoUrl: ['', [Validators.maxLength(512), optionalHttpUrlValidator]],
  });

  ngOnInit(): void {
    this.loadProfile();
  }

  loadProfile(): void {
    this.isLoading = true;
    this.hasError = false;
    this.saveSuccess = false;
    this.saveError = false;

    this.profileService.get({ skipHandleError: true }).subscribe({
      next: result => {
        this.profile = result;
        this.previewImageError = false;
        this.form.patchValue({ profilePhotoUrl: result.profilePhotoUrl ?? '' });
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: () => {
        this.hasError = true;
        this.isLoading = false;
        this.cdr.markForCheck();
      },
    });
  }

  savePhoto(): void {
    this.saveSuccess = false;
    this.saveError = false;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const rawUrl = (this.form.value.profilePhotoUrl ?? '').trim();
    this.persistPhoto(rawUrl || null);
  }

  removePhoto(): void {
    this.saveSuccess = false;
    this.saveError = false;
    this.form.patchValue({ profilePhotoUrl: '' });
    this.persistPhoto(null);
  }

  onPhotoPreviewError(): void {
    this.previewImageError = true;
  }

  /** RF-02: redirige a la pantalla nativa de cuenta de ABP para actualizar nombre visible, correo y contraseña. */
  goToAccountManage(): void {
    this.router.navigate(['/account/manage']);
  }

  get initials(): string {
    const base = [this.profile?.name, this.profile?.surname].filter(Boolean).join(' ') || this.profile?.userName || 'U';
    return base
      .split(/\s+/)
      .slice(0, 2)
      .map(part => part.charAt(0).toUpperCase())
      .join('');
  }

  get activePreviewUrl(): string | null {
    const candidate = (this.form.value.profilePhotoUrl ?? '').trim();
    if (!candidate || this.form.controls.profilePhotoUrl.invalid || this.previewImageError) {
      return null;
    }
    return candidate;
  }

  private persistPhoto(photoUrl: string | null): void {
    this.isSaving = true;
    this.profileService
      .updateProfilePhoto({ profilePhotoUrl: photoUrl }, { skipHandleError: true })
      .subscribe({
        next: updated => {
          this.profile = updated;
          this.previewImageError = false;
          this.form.patchValue({ profilePhotoUrl: updated.profilePhotoUrl ?? '' });
          this.isSaving = false;
          this.saveSuccess = true;
          this.cdr.markForCheck();
        },
        error: () => {
          this.isSaving = false;
          this.saveError = true;
          this.cdr.markForCheck();
        },
      });
  }
}
