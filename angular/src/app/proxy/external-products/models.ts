import type { ExternalProductLookupStatus } from './external-product-lookup-status.enum';

export interface ExternalProductLookupResultDto {
  status?: ExternalProductLookupStatus;
  barcode?: string;
  name?: string | null;
  brand?: string | null;
  quantity?: string | null;
  imageUrl?: string | null;
  /** RF-07: categorías del producto. Vacío si el proveedor no las informa. */
  categories?: string[];
  /** RF-07: lista de ingredientes. Null si el proveedor no la informa. */
  ingredientsText?: string | null;
  /** RF-07: alérgenos detectados. Vacío si el proveedor no los informa. */
  allergens?: string[];
  /** RF-07: letra del Nutri-Score (A-E). Null si el proveedor no lo informa. */
  nutriScore?: string | null;
  /** RF-07: grupo NOVA (1-4). Null si el proveedor no lo informa. */
  novaGroup?: number | null;
}

export interface GetExternalProductInput {
  barcode: string;
}

export interface ExternalProductSearchItemDto {
  barcode: string;
  name?: string | null;
  brand?: string | null;
  imageUrl?: string | null;
  categories?: string[];
  ingredientsText?: string | null;
  allergens?: string[];
  nutriScore?: string | null;
  novaGroup?: number | null;
}

export interface ExternalProductSearchResultDto {
  status?: ExternalProductLookupStatus;
  text?: string;
  page?: number;
  pageSize?: number;
  pageCount?: number;
  totalCount?: number;
  items?: ExternalProductSearchItemDto[];
}

export interface GetExternalProductSearchInput {
  text: string;
  page?: number;
  pageSize?: number;
}
