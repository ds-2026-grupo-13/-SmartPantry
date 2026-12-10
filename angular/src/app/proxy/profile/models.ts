export interface UserProfileDto {
  userName: string;
  email?: string | null;
  name?: string | null;
  surname?: string | null;
  profilePhotoUrl?: string | null;
}

export interface UpdateProfilePhotoInput {
  profilePhotoUrl?: string | null;
}
