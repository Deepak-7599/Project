import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  ElementRef,
  inject,
  OnDestroy,
  OnInit,
  signal,
  ViewChild,
} from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, map, of, switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { CreateEnquiryRequest, EnquiriesApi } from '../enquiries/enquiries.api';
import { Product, ProductsApi } from './products.api';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <section class="detail-page">
      <a class="back-link" routerLink="/products">← All turmeric products</a>
      @if (loading()) {
        <p class="page-message">Loading product details…</p>
      } @else if (errorMessage()) {
        <p class="page-message error" role="alert">{{ errorMessage() }}</p>
      } @else if (product(); as item) {
        <div class="product-detail">
          <div class="gallery" aria-label="Product images">
            @if (imageUrls().length > 0) {
              @for (imageUrl of imageUrls(); track imageUrl) {
                <img [src]="imageUrl" [alt]="item.type" />
              }
            } @else {
              <img src="/turmeric-hero.svg" [alt]="item.type" />
            }
            @if (imageError()) {
              <p class="image-warning" role="alert">Some product images could not be loaded.</p>
            }
          </div>
          <article class="detail-copy">
            <span class="eyebrow">VIADHAI FARMS · TURMERIC</span>
            <h1>{{ item.type }}</h1>
            <p class="description">{{ item.shortDescription }}</p>
            <p class="price">{{ item.price | currency: item.currency : 'code' : '1.2-2' }} <span>/ {{ item.unit }}</span></p>
            <section>
              <h2>Specification</h2>
              <p>{{ item.specification }}</p>
            </section>
            <section>
              <h2>Uses</h2>
              <p>{{ item.uses }}</p>
            </section>
            @if (auth.activeUser?.role === 'Customer') {
              <button class="button enquiry-button" type="button" (click)="openEnquiry()">
                Enquiry
              </button>
            }
          </article>
        </div>
      }
      <dialog
        #enquiryDialog
        class="enquiry-dialog"
        aria-labelledby="enquiry-title"
        (cancel)="preventCancel($event)"
        (close)="onDialogClosed()"
      >
        <div class="dialog-content">
          <header class="dialog-heading">
            <div>
              <span class="eyebrow">PRODUCT ENQUIRY</span>
              <h2 id="enquiry-title">Tell us what you need</h2>
              @if (product(); as item) {
                <p>{{ item.type }}</p>
              }
            </div>
            <button
              class="close-button"
              type="button"
              aria-label="Close enquiry form"
              [disabled]="submitting()"
              (click)="closeEnquiry()"
            >×</button>
          </header>

          @if (successMessage()) {
            <div class="success-panel" role="status">
              <h3>Enquiry received</h3>
              <p>{{ successMessage() }}</p>
              <button class="button" type="button" (click)="closeEnquiry()">Done</button>
            </div>
          } @else {
            @if (submitError()) {
              <p class="form-error" role="alert">{{ submitError() }}</p>
            }
            <form [formGroup]="enquiryForm" (ngSubmit)="submitEnquiry()">
              <div class="form-grid">
                <label class="form-field">
                  Company name
                  <input formControlName="buyerCompanyName" maxlength="200" autocomplete="organization" required />
                  @if (invalid('buyerCompanyName')) { <span class="field-error">Enter your company name.</span> }
                </label>
                <label class="form-field">
                  Contact person
                  <input formControlName="buyerContactName" maxlength="120" autocomplete="name" required />
                  @if (invalid('buyerContactName')) { <span class="field-error">Enter a contact name.</span> }
                </label>
                <label class="form-field">
                  Email
                  <input type="email" formControlName="buyerEmail" maxlength="320" autocomplete="email" required />
                  @if (invalid('buyerEmail')) { <span class="field-error">Enter a valid email address.</span> }
                </label>
                <label class="form-field">
                  Mobile
                  <input type="tel" formControlName="buyerMobile" maxlength="16" autocomplete="tel" placeholder="+14155550123" required />
                  @if (invalid('buyerMobile')) { <span class="field-error">Use an international number, e.g. +14155550123.</span> }
                </label>
                <label class="form-field">
                  Country
                  <input formControlName="buyerCountry" maxlength="100" autocomplete="country-name" required />
                  @if (invalid('buyerCountry')) { <span class="field-error">Enter your country.</span> }
                </label>
                <div class="quantity-fields">
                  <label class="form-field">
                    Quantity required
                    <input type="number" formControlName="quantityRequired" min="0.001" max="999999999999999.999" step="0.001" required />
                    @if (invalid('quantityRequired')) { <span class="field-error">Enter a quantity greater than zero.</span> }
                  </label>
                  <label class="form-field">
                    Unit
                    <input formControlName="quantityUnit" maxlength="40" placeholder="kg" required />
                    @if (invalid('quantityUnit')) { <span class="field-error">Enter a quantity unit.</span> }
                  </label>
                </div>
              </div>
              <label class="form-field">
                Message
                <textarea formControlName="message" maxlength="4000" rows="4" required></textarea>
                @if (invalid('message')) { <span class="field-error">Add a message for your enquiry.</span> }
              </label>
              <div class="dialog-actions">
                <button class="cancel-button" type="button" [disabled]="submitting()" (click)="closeEnquiry()">Cancel</button>
                <button class="button" type="submit" [disabled]="submitting()">
                  {{ submitting() ? 'Sending…' : 'Submit enquiry' }}
                </button>
              </div>
            </form>
          }
        </div>
      </dialog>
    </section>
  `,
  styles: `
    .detail-page { margin: 0 auto; max-width: 1240px; min-height: 55vh; padding: clamp(30px, 5vw, 58px) clamp(20px, 6vw, 70px) 80px; }
    .back-link { color: var(--color-green); font-size: 13px; text-decoration: none; }
    .product-detail { align-items: start; display: grid; gap: clamp(30px, 7vw, 90px); grid-template-columns: minmax(0, 1fr) minmax(300px, .85fr); margin-top: 35px; }
    .gallery { display: grid; gap: 12px; grid-template-columns: repeat(2, minmax(0, 1fr)); }
    .gallery img { aspect-ratio: 1; background: var(--color-cream); object-fit: cover; width: 100%; }
    .gallery img:only-child { grid-column: 1 / -1; }
    .detail-copy h1 { font: 500 clamp(36px, 5vw, 56px)/1.1 var(--font-display); margin: 12px 0; }
    .description, .detail-copy section p { color: var(--color-muted); font-size: 14px; line-height: 1.8; white-space: pre-line; }
    .price { color: var(--color-green); font-size: 18px; font-weight: 600; margin: 22px 0 28px; }
    .price span { font-size: 13px; font-weight: 400; }
    .detail-copy section { border-top: 1px solid var(--color-line); padding: 16px 0; }
    .detail-copy h2 { font: 500 22px var(--font-display); margin: 0; }
    .enquiry-button { margin-top: 12px; }
    .page-message { color: var(--color-muted); }
    .page-message.error { color: #9c3d2e; }
    .image-warning { color: #9c3d2e; font-size: 12px; grid-column: 1 / -1; }
    .enquiry-dialog { border: 0; box-shadow: 0 20px 80px #17251e40; color: var(--color-green); max-height: 92vh; max-width: 680px; padding: 0; width: calc(100% - 28px); }
    .enquiry-dialog::backdrop { background: #16251dcc; }
    .dialog-content { max-height: 92vh; overflow-y: auto; padding: clamp(20px, 5vw, 36px); }
    .dialog-heading { align-items: flex-start; display: flex; justify-content: space-between; margin-bottom: 22px; }
    .dialog-heading h2 { font: 500 29px var(--font-display); margin: 8px 0 4px; }
    .dialog-heading p { color: var(--color-muted); font-size: 13px; margin: 0; }
    .close-button { background: transparent; border: 0; color: var(--color-green); cursor: pointer; font-size: 28px; line-height: 1; padding: 0 4px; }
    .close-button:disabled { cursor: not-allowed; opacity: .5; }
    .form-grid { display: grid; gap: 0 16px; grid-template-columns: 1fr 1fr; }
    .form-field { display: block; font-size: 12px; margin: 0 0 14px; }
    .form-field input, .form-field textarea { background: #fff; border: 1px solid #dcdacf; color: var(--color-green); display: block; font: inherit; margin-top: 7px; min-height: 42px; padding: 10px 12px; width: 100%; }
    .form-field textarea { line-height: 1.6; resize: vertical; }
    .quantity-fields { display: grid; gap: 12px; grid-template-columns: 1fr 1fr; }
    .form-error { background: #fff0eb; border: 1px solid #edc9bc; color: #9c3d2e; font-size: 12px; margin: 0 0 14px; padding: 10px 12px; }
    .field-error { color: #9c3d2e; display: block; font-size: 11px; line-height: 1.4; margin-top: 5px; }
    .dialog-actions { align-items: center; display: flex; gap: 18px; justify-content: flex-end; margin-top: 20px; }
    .cancel-button { background: transparent; border: 0; color: var(--color-muted); cursor: pointer; font: inherit; font-size: 13px; }
    .cancel-button:disabled { cursor: not-allowed; opacity: .5; }
    .success-panel { background: #f4f2e9; padding: 24px; }
    .success-panel h3 { font: 500 25px var(--font-display); margin: 0 0 8px; }
    .success-panel p { color: var(--color-muted); font-size: 14px; line-height: 1.6; }
    .success-panel .button { margin-top: 10px; }
    @media (max-width: 760px) { .product-detail { grid-template-columns: 1fr; } .gallery { grid-template-columns: 1fr 1fr; } }
    @media (max-width: 540px) { .gallery { grid-template-columns: 1fr; } .form-grid { grid-template-columns: 1fr; } }
  `,
})
export class ProductDetailPage implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ProductsApi);
  protected readonly auth = inject(AuthService);
  private readonly enquiriesApi = inject(EnquiriesApi);
  private readonly formBuilder = inject(FormBuilder);
  @ViewChild('enquiryDialog', { static: true })
  private readonly enquiryDialog!: ElementRef<HTMLDialogElement>;
  protected readonly product = signal<Product | null>(null);
  protected readonly imageUrls = signal<string[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly imageError = signal(false);
  protected readonly submitting = signal(false);
  protected readonly submitError = signal('');
  protected readonly successMessage = signal('');
  protected readonly enquiryForm = this.formBuilder.nonNullable.group({
    buyerCompanyName: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
    buyerContactName: ['', [Validators.required, Validators.maxLength(120), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
    buyerEmail: ['', [Validators.required, Validators.email, Validators.maxLength(320)]],
    buyerMobile: ['', [Validators.required, Validators.pattern(/^\+[1-9]\d{7,14}$/)]],
    buyerCountry: ['', [Validators.required, Validators.maxLength(100), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
    quantityRequired: this.formBuilder.control<number | null>(null, [
      Validators.required,
      Validators.min(0.001),
      Validators.max(999999999999999.999),
    ]),
    quantityUnit: ['', [Validators.required, Validators.maxLength(40), Validators.pattern(/.*\S.*/)]],
    message: ['', [Validators.required, Validators.maxLength(4000), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
  });
  private readonly objectUrls = new Set<string>();

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        switchMap((id) => {
          this.releaseImages();
          this.product.set(null);
          this.imageUrls.set([]);
          this.imageError.set(false);
          this.errorMessage.set('');
          this.loading.set(true);
          if (!Number.isInteger(id) || id <= 0) {
            this.errorMessage.set('This product could not be found.');
            this.loading.set(false);
            return of(null);
          }
          return this.api.get(id).pipe(
            catchError((error: HttpErrorResponse) => {
              this.errorMessage.set(
                error.status === 404
                  ? 'This product is no longer available.'
                  : 'We could not load this product. Please try again later.',
              );
              this.loading.set(false);
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (product) => {
          if (!product) {
            return;
          }
          this.product.set(product);
          this.loading.set(false);
          for (const [index, image] of product.images.entries()) {
            this.api.loadImage(image.imageUrl).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
              next: (blob) => {
                const url = URL.createObjectURL(blob);
                this.objectUrls.add(url);
                this.imageUrls.update((images) => {
                  const next = [...images];
                  next[index] = url;
                  return next.filter(Boolean);
                });
              },
              error: () => this.imageError.set(true),
            });
          }
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage.set(
            error.status === 404
              ? 'This product is no longer available.'
              : 'We could not load this product. Please try again later.',
          );
          this.loading.set(false);
        },
      });
  }

  ngOnDestroy(): void {
    this.releaseImages();
  }

  protected invalid(controlName: string): boolean {
    const control = this.enquiryForm.get(controlName);
    return Boolean(control?.invalid && control.touched);
  }

  protected openEnquiry(): void {
    const user = this.auth.activeUser;
    if (user?.role !== 'Customer') {
      return;
    }

    this.enquiryForm.reset({
      buyerCompanyName: user.companyName ?? '',
      buyerContactName: user.fullName,
      buyerEmail: user.email,
      buyerMobile: user.mobile ?? '',
      buyerCountry: user.country ?? '',
      quantityRequired: null,
      quantityUnit: this.product()?.unit ?? '',
      message: '',
    });
    this.submitError.set('');
    this.successMessage.set('');
    this.enquiryDialog.nativeElement.showModal();
  }

  protected closeEnquiry(): void {
    if (!this.submitting()) {
      this.enquiryDialog.nativeElement.close();
    }
  }

  protected preventCancel(event: Event): void {
    if (this.submitting()) {
      event.preventDefault();
    }
  }

  protected onDialogClosed(): void {
    this.submitError.set('');
    this.successMessage.set('');
  }

  protected submitEnquiry(): void {
    this.enquiryForm.markAllAsTouched();
    const product = this.product();
    const user = this.auth.activeUser;
    if (this.enquiryForm.invalid || !product || user?.role !== 'Customer' || this.submitting()) {
      return;
    }

    const value = this.enquiryForm.getRawValue();
    const quantityRequired = value.quantityRequired;
    if (quantityRequired === null) {
      return;
    }
    const request: CreateEnquiryRequest = {
      ...value,
      productId: product.id,
      quantityRequired,
    };
    this.submitting.set(true);
    this.submitError.set('');
    this.enquiriesApi.create(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.submitting.set(false);
        this.successMessage.set('Your enquiry has been saved. Our team will contact you soon.');
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.submitError.set(
          error.status === 429
            ? 'Too many enquiries were submitted recently. Please wait a few minutes and try again.'
            : error.status === 404
              ? 'This product is no longer available.'
              : 'We could not submit your enquiry. Please try again.',
        );
      },
    });
  }

  private releaseImages(): void {
    for (const url of this.objectUrls) {
      URL.revokeObjectURL(url);
    }
    this.objectUrls.clear();
  }
}
