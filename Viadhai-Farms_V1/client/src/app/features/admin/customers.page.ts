import { CommonModule, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AdminApi, AdminCustomer, AdminCustomerFilters, AdminPage } from './admin.api';

@Component({
  imports: [CommonModule, DatePipe, ReactiveFormsModule, RouterLink],
  standalone: true,
  template: `
    <section class="admin-page">
      <header class="page-heading">
        <div>
          <span class="eyebrow">CUSTOMER DIRECTORY</span>
          <h1>Customers</h1>
          <p>Review buyer profiles, consent, and enquiry history.</p>
        </div>
        <button class="button" type="button" [disabled]="exporting()" (click)="exportCustomers()">
          {{ exporting() ? 'Preparing Excel…' : 'Export filtered customers' }}
        </button>
      </header>

      @if (errorMessage()) {
        <div class="form-error" role="alert">{{ errorMessage() }}</div>
      }

      <form class="filters" [formGroup]="filterForm" (ngSubmit)="applyFilters()">
        <label class="filter-field">
          Search
          <input
            formControlName="search"
            maxlength="200"
            placeholder="Name, email, company, phone"
          />
        </label>
        <label class="filter-field">
          Country
          <select formControlName="country">
            <option value="">All countries</option>
            @for (country of countries(); track country) {
              <option [value]="country">{{ country }}</option>
            }
          </select>
        </label>
        <label class="filter-field">
          Registered from (UTC)
          <input type="date" formControlName="registeredFrom" />
        </label>
        <label class="filter-field">
          Registered to (UTC)
          <input type="date" formControlName="registeredTo" />
        </label>
        <div class="filter-actions">
          <button class="button" type="submit">Apply filters</button>
          <button class="text-button" type="button" (click)="clearFilters()">Clear</button>
        </div>
      </form>

      <section class="table-card" aria-label="Customer results">
        @if (loading()) {
          <p class="empty-state">Loading customers…</p>
        } @else if (customers().length === 0) {
          <p class="empty-state">No customers match these filters.</p>
        } @else {
          <div class="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Customer</th>
                  <th>Company</th>
                  <th>Country</th>
                  <th>Mobile</th>
                  <th>Registered</th>
                  <th>Account</th>
                  <th>Marketing consent</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (customer of customers(); track customer.id) {
                  <tr>
                    <td>{{ customer.id }}</td>
                    <td>
                      <strong>{{ customer.fullName }}</strong>
                      <small>{{ customer.email }}</small>
                      <small>{{
                        customer.emailConfirmed ? 'Email confirmed' : 'Email not confirmed'
                      }}</small>
                    </td>
                    <td>{{ customer.companyName || '—' }}</td>
                    <td>{{ customer.country || '—' }}</td>
                    <td>{{ customer.mobile || '—' }}</td>
                    <td>{{ customer.registeredAt | date: 'medium' }}</td>
                    <td>{{ customer.isActive ? 'Active' : 'Inactive' }}</td>
                    <td>
                      <strong>{{ customer.marketingConsent ? 'Yes' : 'No' }}</strong>
                      @if (customer.marketingConsentAt) {
                        <small>{{ customer.marketingConsentAt | date: 'medium' }}</small>
                      }
                    </td>
                    <td>
                      <a class="table-link" [routerLink]="[customer.id, 'enquiries']"
                        >View enquiries</a
                      >
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <footer class="pagination">
          <span>{{ totalCount() }} customer{{ totalCount() === 1 ? '' : 's' }}</span>
          <div>
            <button
              type="button"
              class="page-button"
              [disabled]="page() <= 1 || loading()"
              (click)="loadPage(page() - 1)"
            >
              Previous
            </button>
            <span>Page {{ page() }} of {{ pageCount() }}</span>
            <button
              type="button"
              class="page-button"
              [disabled]="page() >= pageCount() || loading()"
              (click)="loadPage(page() + 1)"
            >
              Next
            </button>
          </div>
        </footer>
      </section>
    </section>
  `,
  styles: `
    .admin-page {
      margin: 0 auto;
      max-width: 1440px;
      padding: 48px clamp(20px, 5vw, 72px) 90px;
    }
    .page-heading {
      align-items: center;
      display: flex;
      justify-content: space-between;
      gap: 20px;
      margin-bottom: 28px;
    }
    h1 {
      color: var(--color-green);
      font-family: var(--font-display);
      font-size: clamp(36px, 5vw, 52px);
      font-weight: 500;
      margin: 8px 0;
    }
    .page-heading p,
    .empty-state {
      color: var(--color-muted);
      font-size: 13px;
      line-height: 1.65;
    }
    .filters {
      align-items: end;
      background: #fff;
      border: 1px solid var(--color-line);
      display: grid;
      gap: 14px;
      grid-template-columns: minmax(210px, 2fr) repeat(3, minmax(145px, 1fr)) auto;
      margin-bottom: 20px;
      padding: 18px;
    }
    .filter-field {
      display: grid;
      font-size: 11px;
      gap: 6px;
    }
    .filter-field input,
    .filter-field select {
      background: #fff;
      border: 1px solid #dcdacf;
      color: var(--color-green);
      min-height: 42px;
      padding: 9px 10px;
      width: 100%;
    }
    .filter-actions {
      align-items: center;
      display: flex;
      gap: 12px;
    }
    .filter-actions .button {
      min-height: 42px;
      padding: 10px 14px;
    }
    .text-button,
    .page-button {
      background: transparent;
      border: 1px solid var(--color-line);
      color: var(--color-green);
      cursor: pointer;
      min-height: 38px;
      padding: 8px 12px;
    }
    .table-card {
      background: #fff;
      border: 1px solid var(--color-line);
    }
    .table-scroll {
      overflow-x: auto;
    }
    table {
      border-collapse: collapse;
      min-width: 1050px;
      width: 100%;
    }
    th,
    td {
      border-bottom: 1px solid var(--color-line);
      padding: 13px 14px;
      text-align: left;
      vertical-align: top;
    }
    th {
      background: #f5f3ec;
      color: var(--color-green);
      font-size: 10px;
      letter-spacing: 0.7px;
      text-transform: uppercase;
    }
    td {
      color: var(--color-green);
      font-size: 12px;
    }
    td strong,
    td small {
      display: block;
    }
    td small {
      color: var(--color-muted);
      font-size: 11px;
      margin-top: 4px;
    }
    .table-link {
      color: var(--color-gold-dark);
      font-size: 12px;
      font-weight: 600;
      white-space: nowrap;
    }
    .pagination {
      align-items: center;
      color: var(--color-muted);
      display: flex;
      font-size: 12px;
      justify-content: space-between;
      padding: 14px 18px;
    }
    .pagination > div {
      align-items: center;
      display: flex;
      gap: 12px;
    }
    .page-button:disabled {
      cursor: not-allowed;
      opacity: 0.45;
    }
    .empty-state {
      margin: 0;
      padding: 32px 18px;
    }
    @media (max-width: 1000px) {
      .filters {
        grid-template-columns: repeat(2, minmax(160px, 1fr));
      }
    }
    @media (max-width: 600px) {
      .page-heading {
        align-items: flex-start;
        flex-direction: column;
      }
      .filters {
        grid-template-columns: 1fr;
      }
      .pagination {
        align-items: flex-start;
        flex-direction: column;
        gap: 12px;
      }
      .pagination > div {
        gap: 8px;
      }
    }
  `,
})
export class AdminCustomersPage implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly api = inject(AdminApi);

  protected readonly customers = signal<AdminCustomer[]>([]);
  protected readonly countries = signal<string[]>([]);
  protected readonly loading = signal(false);
  protected readonly exporting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 25;
  protected readonly totalCount = signal(0);
  protected readonly pageCount = signal(1);
  protected readonly filterForm = this.formBuilder.nonNullable.group({
    search: '',
    country: '',
    registeredFrom: '',
    registeredTo: '',
  });

  ngOnInit(): void {
    this.api.customerCountries().subscribe({
      next: (countries) => this.countries.set(countries),
      error: () => this.errorMessage.set('Customer countries could not be loaded.'),
    });
    this.loadPage(1);
  }

  protected applyFilters(): void {
    if (!this.validateFilterDates()) {
      return;
    }

    this.loadPage(1);
  }

  protected clearFilters(): void {
    this.filterForm.reset({
      search: '',
      country: '',
      registeredFrom: '',
      registeredTo: '',
    });
    this.loadPage(1);
  }

  protected loadPage(page: number): void {
    const filters = this.currentFilters();
    this.loading.set(true);
    this.errorMessage.set('');
    this.api
      .listCustomers({ ...filters, page, pageSize: this.pageSize })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result: AdminPage<AdminCustomer>) => {
          this.customers.set(result.items);
          this.page.set(result.page);
          this.totalCount.set(result.totalCount);
          this.pageCount.set(Math.max(1, Math.ceil(result.totalCount / result.pageSize)));
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(
            error.status === 403
              ? 'Your account is not permitted to view customers.'
              : error.status === 400
                ? 'The customer filters are invalid.'
                : 'Customers could not be loaded. Please try again.',
          );
        },
      });
  }

  protected exportCustomers(): void {
    if (!this.validateFilterDates()) {
      return;
    }

    this.exporting.set(true);
    this.errorMessage.set('');
    this.api
      .exportCustomers(this.currentFilters())
      .pipe(finalize(() => this.exporting.set(false)))
      .subscribe({
        next: (file) => {
          const url = URL.createObjectURL(file);
          const link = document.createElement('a');
          link.href = url;
          link.download = `viadhai-customers-${new Date().toISOString().slice(0, 10)}.xlsx`;
          link.click();
          URL.revokeObjectURL(url);
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(
            error.status === 403
              ? 'Your account is not permitted to export customers.'
              : 'The customer export could not be created. Please try again.',
          );
        },
      });
  }

  private currentFilters(): AdminCustomerFilters {
    const value = this.filterForm.getRawValue();
    return {
      search: value.search,
      country: value.country,
      registeredFrom: value.registeredFrom,
      registeredTo: value.registeredTo,
    };
  }

  private validateFilterDates(): boolean {
    const { registeredFrom, registeredTo } = this.filterForm.getRawValue();
    if (registeredFrom && registeredTo && registeredFrom > registeredTo) {
      this.errorMessage.set('The end date must be on or after the start date.');
      return false;
    }

    this.errorMessage.set('');
    return true;
  }
}
