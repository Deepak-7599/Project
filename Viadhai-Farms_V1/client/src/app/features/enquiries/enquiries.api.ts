import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { apiBaseUrl } from '../../core/auth/auth.service';

export interface CreateEnquiryRequest {
  productId: number;
  buyerCompanyName: string;
  buyerContactName: string;
  buyerEmail: string;
  buyerMobile: string;
  buyerCountry: string;
  quantityRequired: number;
  quantityUnit: string;
  message: string;
}

export interface Enquiry {
  id: number;
  customerId: number;
  productId: number;
  buyerCompanyName: string | null;
  buyerContactName: string | null;
  buyerEmail: string;
  buyerCountry: string | null;
  buyerMobile: string | null;
  quantityRequired: number | null;
  quantityUnit: string | null;
  message: string;
  status: string;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class EnquiriesApi {
  private readonly http = inject(HttpClient);
  private readonly enquiriesUrl = `${apiBaseUrl}/enquiries`;

  create(request: CreateEnquiryRequest): Observable<Enquiry> {
    return this.http.post<Enquiry>(this.enquiriesUrl, request);
  }

  get(id: number): Observable<Enquiry> {
    return this.http.get<Enquiry>(`${this.enquiriesUrl}/${id}`);
  }
}
