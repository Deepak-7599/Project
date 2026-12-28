import { CommonModule, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AdminApi, AdminEnquiry } from './admin.api';

@Component({
  imports: [CommonModule, DatePipe, RouterLink],
  standalone: true,
  template: `
    <section class="admin-page">
      <header class="page-heading">
        <div>
          <span class="eyebrow">BUYER REQUESTS</span>
          <h1>All enquiries</h1>
          <p>Review and follow up on product enquiries from every customer.</p>
        </div>
      </header>

      @if (errorMessage()) {
        <div class="form-error" role="alert">{{ errorMessage() }}</div>
      }

      <section class="table-card" aria-label="All customer enquiries">
        @if (loading()) {
          <p class="empty-state">Loading enquiries…</p>
        } @else if (enquiries().length === 0) {
          <p class="empty-state">No enquiries have been submitted yet.</p>
        } @else {
          <div class="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>Received</th>
                  <th>Customer</th>
                  <th>Product</th>
                  <th>Buyer request</th>
                  <th>Quantity</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                @for (enquiry of enquiries(); track enquiry.id) {
                  <tr>
                    <td>{{ enquiry.createdAt | date: 'medium' }}</td>
                    <td>
                      <strong>{{ enquiry.customerName }}</strong>
                      <small>{{ enquiry.customerEmail }}</small>
                      <a
                        class="table-link"
                        [routerLink]="['/admin/customers', enquiry.customerId, 'enquiries']"
                      >
                        Customer history
                      </a>
                    </td>
                    <td>
                      <strong>{{ enquiry.productType }}</strong>
                      <small>Product #{{ enquiry.productId }}</small>
                    </td>
                    <td>
                      <strong>{{ enquiry.buyerCompanyName || '—' }}</strong>
                      <small
                        >{{ enquiry.buyerContactName || '—' }} · {{ enquiry.buyerEmail }}</small
                      >
                      <small
                        >{{ enquiry.buyerCountry || 'Country not supplied' }} ·
                        {{ enquiry.buyerMobile || 'No mobile' }}</small
                      >
                      <p>{{ enquiry.message }}</p>
                    </td>
                    <td>
                      {{
                        enquiry.quantityRequired === null
                          ? '—'
                          : enquiry.quantityRequired + ' ' + (enquiry.quantityUnit || '')
                      }}
                    </td>
                    <td>
                      <span class="status">{{ enquiry.status }}</span>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <footer class="pagination">
          <span>{{ totalCount() }} entr{{ totalCount() === 1 ? 'y' : 'ies' }}</span>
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
    .table-card {
      background: #fff;
      border: 1px solid var(--color-line);
    }
    .table-scroll {
      overflow-x: auto;
    }
    table {
      border-collapse: collapse;
      min-width: 1150px;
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
      max-width: 380px;
    }
    td strong,
    td small,
    td a {
      display: block;
    }
    td small {
      color: var(--color-muted);
      font-size: 11px;
      margin-top: 5px;
    }
    td p {
      line-height: 1.55;
      margin: 9px 0 0;
      overflow-wrap: anywhere;
      white-space: pre-wrap;
    }
    .table-link {
      color: var(--color-gold-dark);
      font-size: 11px;
      margin-top: 7px;
    }
    .status {
      background: #f3ead4;
      color: var(--color-gold-dark);
      display: inline-block;
      font-size: 11px;
      padding: 6px 9px;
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
    .page-button {
      background: transparent;
      border: 1px solid var(--color-line);
      color: var(--color-green);
      cursor: pointer;
      min-height: 38px;
      padding: 8px 12px;
    }
    .page-button:disabled {
      cursor: not-allowed;
      opacity: 0.45;
    }
    .empty-state {
      margin: 0;
      padding: 32px 18px;
    }
    @media (max-width: 600px) {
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
export class AdminEnquiriesPage implements OnInit {
  private readonly api = inject(AdminApi);

  protected readonly enquiries = signal<AdminEnquiry[]>([]);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = 25;
  protected readonly totalCount = signal(0);
  protected readonly pageCount = signal(1);

  ngOnInit(): void {
    this.loadPage(1);
  }

  protected loadPage(page: number): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.api
      .enquiries(page, this.pageSize)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.enquiries.set(result.items);
          this.page.set(result.page);
          this.totalCount.set(result.totalCount);
          this.pageCount.set(Math.max(1, Math.ceil(result.totalCount / result.pageSize)));
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(
            error.status === 403
              ? 'Your account is not permitted to view enquiries.'
              : 'Enquiries could not be loaded. Please try again.',
          );
        },
      });
  }
}
