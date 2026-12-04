import type { EntityDto } from '@abp/ng.core';

export interface CreateProductDto {
  name?: string;
  brand?: string;
  barcode?: string;
  categories?: string | null;
  ingredientsText?: string | null;
  allergens?: string[] | null;
  imageUrl?: string | null;
  nutriScore?: string | null;
  novaGroup?: number | null;
}

export interface ProductDto extends EntityDto<string> {
  name?: string;
  brand?: string;
  barcode?: string;
  categories?: string | null;
  ingredientsText?: string | null;
  allergens?: string[];
  imageUrl?: string | null;
  nutriScore?: string | null;
  novaGroup?: number | null;
}

export interface UpdateProductDto {
  name: string;
  brand: string;
  barcode: string;
  categories?: string | null;
  ingredientsText?: string | null;
  allergens?: string[] | null;
  imageUrl?: string | null;
  nutriScore?: string | null;
  novaGroup?: number | null;
}
