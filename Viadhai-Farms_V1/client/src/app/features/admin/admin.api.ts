import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { apiBaseUrl } from '../../core/auth/auth.service';

export interface AdminCustomer {
  id: number;
  fullName: string;
  email: string;
  mobile: string | null;
  companyName: string | null;
  country: string | null;
  registeredAt: string;
  isActive: boolean;
  emailConfirmed: boolean;
  marketingConsent: boolean;
  marketingConsentAt: string | null;
}

export interface AdminEnquiry {
  id: number;
  customerId: number;
  customerName: string;
  customerEmail: string;
  productId: number;
  productType: string;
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

export interface AdminPage<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface AdminCustomerFilters {
  search: string;
  country: string;
  registeredFrom: string;
  registeredTo: string;
}

export interface AdminCustomerQuery extends AdminCustomerFilters {
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly adminUrl = `${apiBaseUrl}/admin`;

  listCustomers(query: AdminCustomerQuery): Observable<AdminPage<AdminCustomer>> {
    return this.http.get<AdminPage<AdminCustomer>>(`${this.adminUrl}/customers`, {
      params: this.customerParams(query),
    });
  }

  customerCountries(): Observable<string[]> {
    return this.http.get<string[]>(`${this.adminUrl}/customers/countries`);
  }

  customerEnquiries(
    customerId: number,
    page: number,
    pageSize: number,
  ): Observable<AdminPage<AdminEnquiry>> {
    return this.http.get<AdminPage<AdminEnquiry>>(
      `${this.adminUrl}/customers/${customerId}/enquiries`,
      { params: new HttpParams().set('page', page).set('pageSize', pageSize) },
    );
  }

  enquiries(page: number, pageSize: number): Observable<AdminPage<AdminEnquiry>> {
    return this.http.get<AdminPage<AdminEnquiry>>(`${this.adminUrl}/enquiries`, {
      params: new HttpParams().set('page', page).set('pageSize', pageSize),
    });
  }

  exportCustomers(filters: AdminCustomerFilters): Observable<Blob> {
    return this.http.get(`${this.adminUrl}/customers/export.xlsx`, {
      params: this.customerParams(filters),
      responseType: 'blob',
    });
  }

  private customerParams(filters: AdminCustomerFilters | AdminCustomerQuery): HttpParams {
    let params = new HttpParams();
    if (filters.search.trim()) {
      params = params.set('search', filters.search.trim());
    }
    if (filters.country) {
      params = params.set('country', filters.country);
    }
    if (filters.registeredFrom) {
      params = params.set('registeredFrom', filters.registeredFrom);
    }
    if (filters.registeredTo) {
      params = params.set('registeredTo', filters.registeredTo);
    }
    if ('page' in filters) {
      params = params.set('page', filters.page).set('pageSize', filters.pageSize);
    }
    return params;
  }
}
