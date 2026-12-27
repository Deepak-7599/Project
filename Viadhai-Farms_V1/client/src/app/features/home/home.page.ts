import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { PublicProduct, ProductsApi } from '../products/products.api';

@Component({
  imports: [CommonModule, RouterLink],
  standalone: true,
  template: `
    <section class="home-hero">
      <div class="hero-copy">
        <span class="eyebrow">PURE. NATURAL. TRACEABLE.</span>
        <h1>Goodness that<br /><em>grows from the earth.</em></h1>
        <p>
          Discover carefully sourced turmeric from Viadhai Farms, grown with care
          and prepared for buyers around the world.
        </p>
        @if (auth.activeUser) {
          <a class="button" routerLink="/products">Explore our turmeric <span aria-hidden="true">→</span></a>
        } @else {
          <a class="button" routerLink="/register">Create a buyer account <span aria-hidden="true">→</span></a>
        }
      </div>
      <div class="hero-photo" role="img" aria-label="Golden turmeric roots and powder"></div>
      <div class="farm-stamp">FROM FARM<br />TO THE WORLD <span aria-hidden="true">✳</span></div>
    </section>

    <section class="showcase">
      <header>
        <span class="eyebrow">OUR HARVEST</span>
        <h2>Turmeric, thoughtfully sourced.</h2>
        <p>Explore a selection of turmeric types from Viadhai Farms.</p>
      </header>

      @if (loading()) {
        <p class="showcase-message">Loading our products…</p>
      } @else if (errorMessage()) {
        <p class="showcase-message error" role="alert">{{ errorMessage() }}</p>
      } @else if (products().length === 0) {
        <p class="showcase-message">Our product collection will be available here soon.</p>
      } @else {
        <div class="product-grid">
          @for (product of products(); track product.id) {
            @if (auth.activeUser) {
              <a class="teaser-card" [routerLink]="['/products', product.id]">
                <ng-container *ngTemplateOutlet="productCard; context: { $implicit: product }" />
              </a>
            } @else {
              <a
                class="teaser-card"
                routerLink="/login"
                [queryParams]="{ returnUrl: '/products/' + product.id }"
              >
                <ng-container *ngTemplateOutlet="productCard; context: { $implicit: product }" />
              </a>
            }
          }
        </div>
      }
    </section>

    <ng-template #productCard let-product>
      @if (product.images[0]; as image) {
        <img
          class="teaser-image"
          [src]="productsApi.resolveImageUrl(image.imageUrl)"
          [alt]="image.altText || product.type"
        />
      } @else {
        <img class="teaser-image" src="/turmeric-hero.svg" [alt]="product.type" />
      }
      <div class="teaser-copy">
        <span class="eyebrow">VIADHAI FARMS</span>
        <h3>{{ product.type }}</h3>
        <p>{{ product.shortDescription }}</p>
        <span class="teaser-link">{{ auth.activeUser ? 'View product' : 'Log in to explore' }} <span aria-hidden="true">→</span></span>
      </div>
    </ng-template>
  `,
  styles: `
    .home-hero {
      align-items: center;
      display: grid;
      gap: clamp(30px, 6vw, 90px);
      grid-template-columns: minmax(0, .9fr) minmax(0, 1.1fr);
      margin: 0 auto;
      max-width: 1440px;
      min-height: min(680px, calc(100vh - 150px));
      padding: clamp(48px, 7vw, 100px) clamp(24px, 9vw, 140px);
      position: relative;
    }

    .hero-copy { max-width: 510px; }
    h1 {
      font-family: var(--font-display);
      font-size: clamp(43px, 5.2vw, 72px);
      font-weight: 500;
      letter-spacing: -1.5px;
      line-height: 1.08;
      margin: 18px 0;
    }
    h1 em { color: var(--color-gold); font-style: normal; }
    p { color: var(--color-muted); font-size: 15px; line-height: 1.8; margin: 0 0 28px; max-width: 420px; }
    .button { gap: 24px; }
    .hero-photo {
      background: #e5e0d1 url('/turmeric-hero.svg') center / cover no-repeat;
      min-height: 390px;
      height: 100%;
      max-height: 510px;
    }
    .farm-stamp {
      background: var(--color-cream);
      bottom: 52px;
      font-size: 9px;
      letter-spacing: 1.5px;
      line-height: 1.7;
      padding: 13px 15px;
      position: absolute;
      right: 45%;
    }
    .farm-stamp span { color: var(--color-gold); font-size: 17px; margin-left: 9px; }
    .showcase { background: #f4f2e9; padding: clamp(50px, 7vw, 90px) clamp(24px, 9vw, 140px); }
    .showcase > header { margin: 0 auto 32px; max-width: 1160px; }
    .showcase h2 { font-family: var(--font-display); font-size: clamp(30px, 4vw, 48px); font-weight: 500; margin: 12px 0; }
    .showcase header p, .teaser-copy p { color: var(--color-muted); font-size: 14px; line-height: 1.7; }
    .product-grid { display: grid; gap: 22px; grid-template-columns: repeat(3, minmax(0, 1fr)); margin: 0 auto; max-width: 1160px; }
    .teaser-card { background: var(--color-paper); color: var(--color-green); display: block; text-decoration: none; }
    .teaser-image { aspect-ratio: 1.35; background: #e8e4d8; display: block; object-fit: cover; width: 100%; }
    .teaser-copy { padding: 20px; }
    .teaser-copy h3 { font-family: var(--font-display); font-size: 24px; font-weight: 500; margin: 8px 0; }
    .teaser-copy p { margin: 0 0 18px; }
    .teaser-link { color: var(--color-gold-dark); font-size: 12px; font-weight: 700; }
    .showcase-message { color: var(--color-muted); margin: 0 auto; max-width: 1160px; }
    .showcase-message.error { color: #9c3d2e; }
    @media (max-width: 760px) {
      .home-hero { grid-template-columns: 1fr; min-height: 0; padding: 50px 7% 60px; }
      .hero-photo { min-height: 300px; }
      .farm-stamp { bottom: 45px; right: 10%; }
      .showcase { padding: 50px 7%; }
      .product-grid { grid-template-columns: 1fr; }
    }
    @media (min-width: 540px) and (max-width: 900px) {
      .product-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
  `,
})
export class HomePage implements OnInit {
  protected readonly auth = inject(AuthService);
  protected readonly productsApi = inject(ProductsApi);
  protected readonly products = signal<PublicProduct[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');

  ngOnInit(): void {
    this.productsApi.publicList().subscribe({
      next: (products) => {
        this.products.set(products);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(
          error.status === 0
            ? 'The product showcase is temporarily unavailable.'
            : 'We could not load the product showcase. Please try again later.',
        );
        this.loading.set(false);
      },
    });
  }
}
