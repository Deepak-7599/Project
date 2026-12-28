import { CommonModule, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AdminApi, AdminEnquiry } from './admin.api';

@Component({
  imports: [CommonModule, DatePipe, RouterLink],
  standalone: true,
  template: `
    <section class="admin-page">
      <a class="back-link" routerLink="/admin/customers">← Back to customers</a>
      <header class="page-heading">
        <div>
          <span class="eyebrow">CUSTOMER HISTORY</span>
          <h1>Customer enquiries</h1>
          <p>
            Customer ID {{ customerId() }} · {{ totalCount() }}
            {{ totalCount() === 1 ? 'enquiry' : 'enquiries' }}
          </p>
        </div>
      </header>

      @if (errorMessage()) {
        <div class="form-error" role="alert">{{ errorMessage() }}</div>
      }

      <section class="enquiry-list" aria-label="Customer enquiries">
        @if (loading()) {
          <p class="empty-state">Loading enquiries…</p>
        } @else if (enquiries().length === 0) {
          <p class="empty-state">This customer has not submitted any enquiries.</p>
        } @else {
          @for (enquiry of enquiries(); track enquiry.id) {
            <article class="enquiry-card">
              <header>
                <div>
                  <span class="eyebrow">ENQUIRY #{{ enquiry.id }}</span>
                  <h2>{{ enquiry.productType }}</h2>
                </div>
                <span class="status">{{ enquiry.status }}</span>
              </header>
              <div class="enquiry-meta">
                <span>{{ enquiry.createdAt | date: 'medium' }}</span>
                <span>{{ enquiry.buyerCompanyName || enquiry.customerName }}</span>
                <span>{{ enquiry.buyerEmail }}</span>
                <span>{{ enquiry.buyerCountry || 'Country not supplied' }}</span>
                @if (enquiry.quantityRequired !== null) {
                  <span>Quantity: {{ enquiry.quantityRequired }} {{ enquiry.quantityUnit }}</span>
                }
              </div>
              <p class="message">{{ enquiry.message }}</p>
            </article>
          }
        }
      </section>

      <footer class="pagination">
        <button
          class="page-button"
          type="button"
          [disabled]="page() <= 1 || loading()"
          (click)="loadPage(page() - 1)"
        >
          Previous
        </button>
        <span>Page {{ page() }} of {{ pageCount() }}</span>
        <button
          class="page-button"
          type="button"
          [disabled]="page() >= pageCount() || loading()"
          (click)="loadPage(page() + 1)"
        >
          Next
        </button>
      </footer>
    </section>
  `,
  styles: `
    .admin-page {
      margin: 0 auto;
      max-width: 1100px;
      padding: 48px clamp(20px, 5vw, 72px) 90px;
    }
    .back-link {
      color: var(--color-gold-dark);
      font-size: 12px;
    }
    .page-heading {
      margin: 28px 0;
    }
    h1,
    h2 {
      color: var(--color-green);
      font-family: var(--font-display);
      font-weight: 500;
    }
    h1 {
      font-size: clamp(36px, 5vw, 52px);
      margin: 8px 0;
    }
    h2 {
      font-size: 23px;
      margin: 7px 0 0;
    }
    .page-heading p,
    .empty-state {
      color: var(--color-muted);
      font-size: 13px;
    }
    .enquiry-list {
      display: grid;
      gap: 14px;
    }
    .enquiry-card {
      background: white;
      border: 1px solid var(--color-line);
      padding: 22px;
    }
    .enquiry-card header {
      align-items: flex-start;
      display: flex;
      justify-content: space-between;
      gap: 16px;
    }
    .status {
      background: #f3ead4;
      color: var(--color-gold-dark);
      font-size: 11px;
      padding: 6px 9px;
    }
    .enquiry-meta {
      color: var(--color-muted);
      display: flex;
      flex-wrap: wrap;
      font-size: 11px;
      gap: 8px 18px;
      margin-top: 16px;
    }
    .message {
      border-left: 2px solid var(--color-gold);
      line-height: 1.65;
      margin: 18px 0 0;
      padding-left: 12px;
      white-space: pre-wrap;
      overflow-wrap: anywhere;
    }
    .pagination {
      align-items: center;
      color: var(--color-muted);
      display: flex;
      font-size: 12px;
      justify-content: center;
      gap: 14px;
      margin-top: 20px;
    }
    .page-button {
      background: #fff;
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
      background: white;
      border: 1px solid var(--color-line);
      margin: 0;
      padding: 28px;
    }
  `,
})
export class AdminCustomerEnquiriesPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(AdminApi);

  protected readonly enquiries = signal<AdminEnquiry[]>([]);
  protected readonly customerId = signal(0);
  protected readonly totalCount = signal(0);
  protected readonly page = signal(1);
  protected readonly pageCount = signal(1);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal('');
  private readonly pageSize = 25;

  ngOnInit(): void {
    const customerId = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isSafeInteger(customerId) || customerId < 1) {
      this.errorMessage.set('The customer ID is invalid.');
      return;
    }

    this.customerId.set(customerId);
    this.loadPage(1);
  }

  protected loadPage(page: number): void {
    this.loading.set(true);
    this.errorMessage.set('');
    this.api
      .customerEnquiries(this.customerId(), page, this.pageSize)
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
            error.status === 404
              ? 'The customer could not be found.'
              : error.status === 403
                ? 'Your account is not permitted to view enquiries.'
                : 'Customer enquiries could not be loaded. Please try again.',
          );
        },
      });
  }
}
