import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { apiBaseUrl } from '../../core/auth/auth.service';

export interface ProductImage {
  id: number;
  imageUrl: string;
  altText: string | null;
  displayOrder: number;
  isPrimary: boolean;
}

export interface Product {
  id: number;
  type: string;
  price: number;
  currency: string;
  unit: string;
  shortDescription: string;
  specification: string;
  uses: string;
  createdAt: string;
  updatedAt: string;
  images: ProductImage[];
}

export interface ProductRequest {
  type: string;
  price: number;
  currency: string;
  unit: string;
  shortDescription: string;
  specification: string;
  uses: string;
}

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private readonly http = inject(HttpClient);
  private readonly productsUrl = `${apiBaseUrl}/products`;
  private readonly adminProductsUrl = `${apiBaseUrl}/admin/products`;

  list(): Observable<Product[]> {
    return this.http.get<Product[]>(this.productsUrl);
  }

  create(product: ProductRequest): Observable<Product> {
    return this.http.post<Product>(this.adminProductsUrl, product);
  }

  update(id: number, product: ProductRequest): Observable<Product> {
    return this.http.put<Product>(`${this.adminProductsUrl}/${id}`, product);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.adminProductsUrl}/${id}`);
  }

  uploadImages(id: number, images: readonly File[]): Observable<ProductImage[]> {
    const form = new FormData();
    for (const image of images) {
      form.append('images', image, image.name);
    }
    return this.http.post<ProductImage[]>(`${this.adminProductsUrl}/${id}/images`, form);
  }

  deleteImage(productId: number, imageId: number): Observable<void> {
    return this.http.delete<void>(`${this.adminProductsUrl}/${productId}/images/${imageId}`);
  }

  loadImage(imageUrl: string): Observable<Blob> {
    const absoluteUrl = new URL(imageUrl, `${apiBaseUrl}/`).toString();
    return this.http.get(absoluteUrl, { responseType: 'blob' });
  }
}
