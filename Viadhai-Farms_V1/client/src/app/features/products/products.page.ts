import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Product, ProductsApi } from './products.api';

@Component({
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <section class="catalog-page">
      <header class="page-heading">
        <span class="eyebrow">VIADHAI FARMS COLLECTION</span>
        <h1>Turmeric products</h1>
        <p>Explore our turmeric types, prepared with care for international buyers.</p>
      </header>

      @if (loading()) {
        <p class="page-message">Loading products…</p>
      } @else if (errorMessage()) {
        <p class="page-message error" role="alert">{{ errorMessage() }}</p>
      } @else if (products().length === 0) {
        <p class="page-message">There are no products available right now.</p>
      } @else {
        @if (imageError()) {
          <p class="image-warning" role="alert">One or more product images could not be loaded.</p>
        }
        <div class="product-grid">
          @for (product of products(); track product.id) {
            <a class="product-card" [routerLink]="['/products', product.id]">
              @if (imageUrls()[product.id]; as imageUrl) {
                <img [src]="imageUrl" [alt]="product.images[0]?.altText || product.type" />
              } @else {
                <img src="/turmeric-hero.svg" [alt]="product.type" />
              }
              <div class="card-copy">
                <span class="eyebrow">TURMERIC</span>
                <h2>{{ product.type }}</h2>
                <p>{{ product.shortDescription }}</p>
                <span class="product-price">{{ product.price | currency: product.currency : 'code' : '1.2-2' }} / {{ product.unit }}</span>
                <span class="card-link">View product details <span aria-hidden="true">→</span></span>
              </div>
            </a>
          }
        </div>
      }
    </section>
  `,
  styles: `
    .catalog-page { margin: 0 auto; max-width: 1240px; min-height: 55vh; padding: clamp(42px, 7vw, 82px) clamp(20px, 6vw, 70px); }
    .page-heading { margin-bottom: 34px; }
    h1 { font: 500 clamp(36px, 5vw, 56px)/1.1 var(--font-display); margin: 12px 0; }
    .page-heading p, .card-copy p { color: var(--color-muted); font-size: 14px; line-height: 1.7; }
    .product-grid { display: grid; gap: 24px; grid-template-columns: repeat(3, minmax(0, 1fr)); }
    .product-card { background: #fff; color: var(--color-green); display: flex; flex-direction: column; text-decoration: none; }
    .product-card > img { aspect-ratio: 1.35; background: var(--color-cream); object-fit: cover; width: 100%; }
    .card-copy { flex: 1; padding: 22px; }
    .card-copy h2 { font: 500 25px var(--font-display); margin: 8px 0; }
    .card-copy p { min-height: 48px; }
    .product-price { display: block; font-size: 13px; font-weight: 600; margin: 20px 0 12px; }
    .card-link { color: var(--color-gold-dark); font-size: 12px; font-weight: 700; }
    .page-message { color: var(--color-muted); }
    .page-message.error { color: #9c3d2e; }
    .image-warning { color: #9c3d2e; font-size: 12px; margin-bottom: 14px; }
    @media (max-width: 850px) { .product-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 560px) { .catalog-page { padding-left: 7%; padding-right: 7%; } .product-grid { grid-template-columns: 1fr; } }
  `,
})
export class ProductsPage implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(ProductsApi);
  protected readonly products = signal<Product[]>([]);
  protected readonly imageUrls = signal<Record<number, string>>({});
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');
  protected readonly imageError = signal(false);
  private readonly objectUrls = new Set<string>();

  ngOnInit(): void {
    this.api.list().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (products) => {
        this.products.set(products);
        this.loading.set(false);
        for (const product of products) {
          const image = product.images[0];
          if (image) {
            this.api.loadImage(image.imageUrl).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
              next: (blob) => {
                const url = URL.createObjectURL(blob);
                this.objectUrls.add(url);
                this.imageUrls.update((current) => ({ ...current, [product.id]: url }));
              },
              error: () => this.imageError.set(true),
            });
          }
        }
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(
          error.status === 0
            ? 'The product catalogue is temporarily unavailable.'
            : 'We could not load the product catalogue. Please try again later.',
        );
        this.loading.set(false);
      },
    });
  }

  ngOnDestroy(): void {
    for (const url of this.objectUrls) {
      URL.revokeObjectURL(url);
    }
  }
}
