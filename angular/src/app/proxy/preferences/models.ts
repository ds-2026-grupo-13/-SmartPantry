import type { CompatibilityStatus } from './compatibility-status.enum';

export interface CheckCompatibilityInput {
  ingredients?: string | null;
  allergens?: string[] | null;
}

export interface CompatibilityCheckResultDto {
  status?: CompatibilityStatus;
  matchedTerms?: string[];
  showAlertsOnScreen?: boolean;
}

export interface DietaryPreferenceDto {
  watchedTerms?: string[];
  showAlertsOnScreen?: boolean;
}

export interface UpdateDietaryPreferenceDto {
  watchedTerms: string[];
  showAlertsOnScreen?: boolean;
}
