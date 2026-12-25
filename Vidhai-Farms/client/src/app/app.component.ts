import { CommonModule } from '@angular/common';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';

interface Product {
  id: number;
  type: string;
  price: number;
  specification: string;
  imageUrl: string;
}

interface Enquiry {
  id: number;
  productType: string;
  companyName: string;
  email: string;
  mobile: string;
  message: string;
  createdAt: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <header class="topbar">
      <a class="brand" href="#" (click)="showStore(); $event.preventDefault()">
        <span class="brand-mark">V</span><span>VIDHAI <b>FARMS</b><small>ROOTED IN GOODNESS</small></span>
      </a>
      <nav>
        <a href="#products" (click)="showStore()">Our turmeric</a>
        <button class="nav-button" (click)="adminMode ? logout() : openLogin()">{{ adminMode ? 'Sign out' : 'Admin' }}</button>
      </nav>
    </header>

    <main>
      <div class="notice" *ngIf="notice" [class.error]="isError">{{ notice }}</div>
      <section class="hero" *ngIf="!adminMode && !selected">
        <div class="hero-copy">
          <span class="eyebrow">PURE. NATURAL. TRACEABLE.</span>
          <h1>Goodness that<br><em>grows from the earth.</em></h1>
          <p>Carefully sourced turmeric, grown with care and brought to your table with its goodness intact.</p>
          <a class="button" href="#products">Explore our turmeric <span>↓</span></a>
        </div>
        <div class="hero-image"><img src="https://images.unsplash.com/photo-1615485500704-8e990f9900f5?auto=format&fit=crop&w=1000&q=85" alt="Fresh turmeric roots and turmeric powder"></div>
        <div class="hero-tag">FROM FARM<br>TO YOU <span>✳</span></div>
      </section>

      <section id="products" class="catalog" *ngIf="!adminMode && !selected">
        <div class="section-heading"><div><span class="eyebrow">OUR HARVEST</span><h2>Turmeric, thoughtfully grown</h2></div><p>Discover our selection, prepared with care from farm to you.</p></div>
        <div class="product-grid">
          <article class="product-card" *ngFor="let product of products">
            <button class="product-image" (click)="selectProduct(product)" [attr.aria-label]="'View ' + product.type">
              <img [src]="product.imageUrl" [alt]="product.type">
            </button>
            <div class="product-info"><div><h3>{{ product.type }}</h3><span class="price">{{ product.price | currency:'INR':'symbol':'1.0-2' }}</span></div><button class="text-link" (click)="selectProduct(product)">Discover <span>↗</span></button></div>
            <p class="product-spec">{{ product.specification }}</p>
            <button class="edit-link" *ngIf="adminMode" (click)="editProduct(product)">Edit product</button>
          </article>
          <p class="empty" *ngIf="products.length === 0">Our harvest is being prepared. Please check back soon.</p>
        </div>
      </section>

      <section class="detail" *ngIf="!adminMode && selected">
        <button class="back-link" (click)="selected = null">← All turmeric</button>
        <div class="detail-layout">
          <img class="detail-image" [src]="selected.imageUrl" [alt]="selected.type">
          <div class="detail-copy"><span class="eyebrow">VIDHAI FARMS HARVEST</span><h1>{{ selected.type }}</h1><p class="detail-price">{{ selected.price | currency:'INR':'symbol':'1.0-2' }}</p><p>{{ selected.specification }}</p>
            <form class="form-card" (ngSubmit)="sendEnquiry()" #enquiryForm="ngForm">
              <h2>Enquire about this product</h2>
              <label>Company name<input name="companyName" [(ngModel)]="enquiry.companyName" required maxlength="200"></label>
              <div class="form-row"><label>Email<input name="email" type="email" [(ngModel)]="enquiry.email" required maxlength="320"></label><label>Mobile<input name="mobile" type="tel" [(ngModel)]="enquiry.mobile" required maxlength="40"></label></div>
              <label>Message<textarea name="message" [(ngModel)]="enquiry.message" required maxlength="4000" rows="3"></textarea></label>
              <button class="button" type="submit" [disabled]="enquiryForm.invalid || busy">{{ busy ? 'Sending…' : 'Send enquiry' }} <span>→</span></button>
            </form>
          </div>
        </div>
      </section>

      <section class="admin-page" *ngIf="adminMode">
        <div class="section-heading"><div><span class="eyebrow">VIDHAI FARMS</span><h2>Admin dashboard</h2></div><button class="button" (click)="newProduct()">Add turmeric</button></div>
        <div class="admin-columns">
          <div class="admin-panel"><h3>{{ editingId ? 'Update turmeric' : 'Add turmeric' }}</h3>
            <form (ngSubmit)="saveProduct()" #productForm="ngForm">
              <label>Turmeric type<input name="type" [(ngModel)]="productDraft.type" required maxlength="120"></label>
              <label>Price (₹)<input name="price" type="number" min="0" step="0.01" [(ngModel)]="productDraft.price" required></label>
              <label>Specification<textarea name="specification" [(ngModel)]="productDraft.specification" required maxlength="2000" rows="3"></textarea></label>
              <label>Image URL<input name="imageUrl" type="url" [(ngModel)]="productDraft.imageUrl" required></label>
              <div class="actions"><button class="button" [disabled]="productForm.invalid || busy">{{ editingId ? 'Save changes' : 'Add product' }}</button><button type="button" class="secondary" *ngIf="editingId" (click)="newProduct()">Cancel</button></div>
            </form>
            <h3 class="subheading">Products</h3>
            <div class="admin-product" *ngFor="let product of products"><span>{{ product.type }} <small>{{ product.price | currency:'INR':'symbol':'1.0-2' }}</small></span><div><button class="text-link" (click)="editProduct(product)">Edit</button><button class="delete-link" (click)="deleteProduct(product)">Delete</button></div></div>
            <p class="empty" *ngIf="products.length === 0">No products yet.</p>
          </div>
          <div class="admin-panel enquiries"><h3>Customer enquiries</h3>
            <article class="enquiry" *ngFor="let item of enquiries"><div class="enquiry-head"><b>{{ item.companyName }}</b><time>{{ item.createdAt | date:'mediumDate' }}</time></div><p>{{ item.productType }} · {{ item.mobile }}</p><a [href]="'mailto:' + item.email">{{ item.email }}</a><p>{{ item.message }}</p></article>
            <p class="empty" *ngIf="enquiries.length === 0">No enquiries received yet.</p>
          </div>
        </div>
      </section>

      <section class="login-panel" *ngIf="loginMode">
        <button class="back-link" (click)="loginMode = false">← Back to store</button><form class="form-card" (ngSubmit)="login()" #loginForm="ngForm">
          <span class="eyebrow">ADMIN ACCESS</span><h2>Welcome back</h2>
          <label>Email<input name="email" type="email" [(ngModel)]="credentials.email" required></label>
          <label>Password<input name="password" type="password" [(ngModel)]="credentials.password" required></label>
          <button class="button" [disabled]="loginForm.invalid || busy">Sign in <span>→</span></button>
        </form>
      </section>
    </main>
    <footer><span>VIDHAI FARMS</span><span>Grown with care. Shared with goodness.</span><span>© {{ year }} Vidhai Farms</span></footer>
  `
})
export class AppComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly api = 'http://localhost:5050/api';
  products: Product[] = [];
  enquiries: Enquiry[] = [];
  selected: Product | null = null;
  adminMode = false;
  loginMode = false;
  busy = false;
  notice = '';
  isError = false;
  year = new Date().getFullYear();
  editingId: number | null = null;
  token = sessionStorage.getItem('vidhai-admin-token') ?? '';
  credentials = { email: '', password: '' };
  productDraft = { type: '', price: 0, specification: '', imageUrl: '' };
  enquiry = { companyName: '', email: '', mobile: '', message: '' };

  ngOnInit(): void {
    this.loadProducts();
    if (this.token) {
      this.adminMode = true;
      this.loadEnquiries();
    }
  }

  private headers(): HttpHeaders {
    return new HttpHeaders({ Authorization: `Bearer ${this.token}` });
  }

  private report(message: string, error = false): void {
    this.notice = message;
    this.isError = error;
    if (!error) window.setTimeout(() => this.notice = '', 4000);
  }

  private loadProducts(): void {
    this.http.get<Product[]>(`${this.api}/products`).subscribe({
      next: items => this.products = items,
      error: () => this.report('Could not load products. Check that the API is running.', true)
    });
  }

  private loadEnquiries(): void {
    this.http.get<Enquiry[]>(`${this.api}/enquiries`, { headers: this.headers() }).subscribe({
      next: items => this.enquiries = items,
      error: () => this.report('Could not load enquiries.', true)
    });
  }

  showStore(): void {
    this.adminMode = false;
    this.loginMode = false;
    this.selected = null;
  }

  openLogin(): void {
    this.loginMode = true;
    this.notice = '';
  }

  selectProduct(product: Product): void {
    this.selected = product;
    this.enquiry = { companyName: '', email: '', mobile: '', message: '' };
    this.notice = '';
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  login(): void {
    this.busy = true;
    this.http.post<{ token: string }>(`${this.api}/auth/login`, this.credentials).subscribe({
      next: result => {
        this.token = result.token;
        sessionStorage.setItem('vidhai-admin-token', result.token);
        this.adminMode = true;
        this.loginMode = false;
        this.busy = false;
        this.loadEnquiries();
      },
      error: () => {
        this.busy = false;
        this.report('Sign-in failed. Check your email and password.', true);
      }
    });
  }

  logout(): void {
    this.token = '';
    sessionStorage.removeItem('vidhai-admin-token');
    this.adminMode = false;
    this.showStore();
  }

  newProduct(): void {
    this.editingId = null;
    this.productDraft = { type: '', price: 0, specification: '', imageUrl: '' };
  }

  editProduct(product: Product): void {
    this.editingId = product.id;
    this.productDraft = { type: product.type, price: product.price, specification: product.specification, imageUrl: product.imageUrl };
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  saveProduct(): void {
    this.busy = true;
    const request = this.editingId === null
      ? this.http.post<Product>(`${this.api}/products`, this.productDraft, { headers: this.headers() })
      : this.http.put<Product>(`${this.api}/products/${this.editingId}`, this.productDraft, { headers: this.headers() });
    request.subscribe({
      next: () => {
        this.busy = false;
        this.report(this.editingId === null ? 'Turmeric product added.' : 'Product updated.');
        this.newProduct();
        this.loadProducts();
      },
      error: () => {
        this.busy = false;
        this.report('Could not save product. Check the form and API.', true);
      }
    });
  }

  deleteProduct(product: Product): void {
    if (!window.confirm(`Delete ${product.type}?`)) return;
    this.http.delete(`${this.api}/products/${product.id}`, { headers: this.headers() }).subscribe({
      next: () => {
        this.report('Product deleted.');
        this.loadProducts();
      },
      error: () => this.report('Could not delete product. It may have an enquiry attached.', true)
    });
  }

  sendEnquiry(): void {
    if (!this.selected) return;
    this.busy = true;
    this.http.post(`${this.api}/enquiries`, { ...this.enquiry, productId: this.selected.id }).subscribe({
      next: () => {
        this.busy = false;
        this.report('Thank you. Your enquiry has been sent.');
        this.selected = null;
      },
      error: error => {
        this.busy = false;
        this.report(error.status === 502
          ? 'Your enquiry was saved, but email delivery failed. Please contact Vidhai Farms.'
          : 'Your enquiry could not be saved. Please try again.', true);
      }
    });
  }
}
