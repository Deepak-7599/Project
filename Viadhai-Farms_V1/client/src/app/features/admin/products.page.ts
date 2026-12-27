import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, OnDestroy, OnInit, signal, ViewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, map, of, switchMap, tap } from 'rxjs';
import { Product, ProductImage, ProductRequest, ProductsApi } from '../products/products.api';

@Component({
  imports: [CommonModule, ReactiveFormsModule],
  standalone: true,
  template: `
    <section class="manage-products">
      <header class="page-heading">
        <div>
          <span class="eyebrow">PRODUCT CATALOGUE</span>
          <h1>Manage products</h1>
          <p>Maintain turmeric grades, export pricing, specifications, uses, and product images.</p>
        </div>
        <button class="button secondary-button" type="button" (click)="startNewProduct()">Add product</button>
      </header>

      @if (errorMessage()) {
        <div class="form-error" role="alert">{{ errorMessage() }}</div>
      }
      @if (successMessage()) {
        <div class="form-success" role="status">{{ successMessage() }}</div>
      }

      <div class="products-layout">
        <section class="product-list" aria-label="Product list">
          <h2>Turmeric products <span>{{ products().length }}</span></h2>
          @if (loading()) {
            <p class="empty-state">Loading products…</p>
          } @else if (products().length === 0) {
            <p class="empty-state">No products yet. Add your first turmeric grade.</p>
          } @else {
            @for (product of products(); track product.id) {
              <article class="product-card" [class.selected]="editingId() === product.id">
                <button class="product-summary" type="button" (click)="editProduct(product)">
                  @if (imageUrls()[product.id]?.[0]; as imageUrl) {
                    <img [src]="imageUrl" [alt]="product.images[0].altText || product.type" />
                  } @else {
                    <span class="image-placeholder" aria-hidden="true">V</span>
                  }
                  <span class="product-summary-copy">
                    <strong>{{ product.type }}</strong>
                    <small>{{ product.price | number: '1.2-2' }} {{ product.currency }} / {{ product.unit }}</small>
                  </span>
                </button>
                <div class="product-actions">
                  <button type="button" (click)="editProduct(product)">Edit</button>
                  <button class="delete-action" type="button" (click)="deleteProduct(product)">Delete</button>
                </div>
                @if (product.images.length > 0) {
                  <div class="image-strip">
                    @for (image of product.images; track image.id) {
                      <figure>
                        @if (imageUrls()[product.id]?.[product.images.indexOf(image)]; as imageUrl) {
                          <img [src]="imageUrl" [alt]="image.altText || product.type" />
                        }
                        <button
                          type="button"
                          [attr.aria-label]="'Remove image ' + (image.altText || product.type)"
                          (click)="deleteImage(product, image)"
                        >×</button>
                      </figure>
                    }
                  </div>
                }
              </article>
            }
          }
        </section>

        <form class="product-form" [formGroup]="form" (ngSubmit)="saveProduct()">
          <span class="eyebrow">{{ editingId() === null ? 'NEW LISTING' : 'EDIT LISTING' }}</span>
          <h2>{{ editingId() === null ? 'Add a product' : 'Update product' }}</h2>

          <label class="form-field">
            Turmeric type
            <input formControlName="type" maxlength="120" placeholder="Erode Special" required />
            @if (invalid('type')) { <span class="field-error">Enter a turmeric type.</span> }
          </label>

          <div class="field-row">
            <label class="form-field">
              Price
              <input type="number" formControlName="price" min="0.01" max="9999999999999999" step="0.01" required />
              @if (invalid('price')) { <span class="field-error">Price must be greater than zero.</span> }
            </label>
            <label class="form-field">
              Currency
              <input formControlName="currency" maxlength="3" placeholder="INR" required />
              @if (invalid('currency')) { <span class="field-error">Use a 3-letter currency code, e.g. INR.</span> }
            </label>
          </div>

          <label class="form-field">
            Unit
            <input formControlName="unit" maxlength="40" placeholder="kg" required />
            @if (invalid('unit')) { <span class="field-error">Enter a unit such as kg or tonne.</span> }
          </label>

          <label class="form-field">
            Short description
            <textarea formControlName="shortDescription" maxlength="500" rows="2" required></textarea>
            @if (invalid('shortDescription')) { <span class="field-error">Enter a short description (up to 500 characters).</span> }
          </label>

          <label class="form-field">
            Specification
            <textarea formControlName="specification" maxlength="2000" rows="4" required></textarea>
            @if (invalid('specification')) { <span class="field-error">Enter the product specification (up to 2,000 characters).</span> }
          </label>

          <label class="form-field">
            Uses
            <textarea formControlName="uses" maxlength="1000" rows="3" required></textarea>
            @if (invalid('uses')) { <span class="field-error">Enter product uses (up to 1,000 characters).</span> }
          </label>

          <label class="form-field">
            Product images
            <input
              #imageInput
              type="file"
              accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
              multiple
              (change)="selectImages($event)"
            />
            <span class="field-hint">JPEG, PNG, or WebP; up to 5 MiB each and 10 images per product.</span>
          </label>
          @if (pendingImages().length > 0) {
            <ul class="pending-images">
              @for (image of pendingImages(); track image.name + image.lastModified) {
                <li>{{ image.name }} <small>{{ image.size / 1024 / 1024 | number: '1.1-1' }} MiB</small></li>
              }
            </ul>
          }

          <div class="form-actions">
            <button class="button" type="submit" [disabled]="form.invalid || saving()">
              {{ saving() ? 'Saving…' : editingId() === null ? 'Create product' : 'Save changes' }}
            </button>
            @if (editingId() !== null) {
              <button class="cancel-button" type="button" (click)="startNewProduct()">Cancel</button>
            }
          </div>
        </form>
      </div>
    </section>
  `,
  styles: `
    .manage-products { margin: 0 auto; max-width: 1280px; padding: 48px clamp(20px, 5vw, 72px) 90px; }
    .page-heading { align-items: center; display: flex; justify-content: space-between; gap: 20px; margin-bottom: 30px; }
    h1, h2 { color: var(--color-green); font-family: var(--font-display); font-weight: 500; }
    h1 { font-size: clamp(36px, 5vw, 52px); margin: 8px 0; }
    h2 { font-size: 24px; margin: 0 0 20px; }
    .page-heading p, .empty-state, .field-hint { color: var(--color-muted); font-size: 13px; line-height: 1.65; }
    .products-layout { align-items: start; display: grid; gap: 28px; grid-template-columns: minmax(0, 1fr) minmax(340px, .9fr); }
    .product-list, .product-form { background: white; border: 1px solid var(--color-line); padding: 24px; }
    .product-list h2 span { color: var(--color-muted); font: 13px var(--font-body); margin-left: 8px; }
    .product-card { border: 1px solid var(--color-line); margin-top: 12px; padding: 12px; }
    .product-card.selected { border-color: var(--color-gold); }
    .product-summary { align-items: center; background: none; border: 0; color: inherit; cursor: pointer; display: flex; gap: 14px; padding: 0; text-align: left; width: 100%; }
    .product-summary img, .image-placeholder { align-items: center; background: #f2efe5; color: var(--color-green); display: flex; height: 66px; justify-content: center; object-fit: cover; width: 78px; }
    .product-summary-copy { display: grid; gap: 6px; }
    .product-summary-copy strong { color: var(--color-green); }
    .product-summary-copy small { color: var(--color-muted); }
    .product-actions { display: flex; gap: 14px; justify-content: flex-end; margin-top: 8px; }
    .product-actions button, .cancel-button { background: none; border: 0; color: var(--color-green); cursor: pointer; font: inherit; font-size: 12px; text-decoration: underline; }
    .product-actions .delete-action { color: #9a3e2e; }
    .image-strip { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
    .image-strip figure { height: 62px; margin: 0; position: relative; width: 68px; }
    .image-strip img { height: 100%; object-fit: cover; width: 100%; }
    .image-strip button { background: #193b2ddd; border: 0; border-radius: 50%; color: white; cursor: pointer; height: 22px; position: absolute; right: 3px; top: 3px; width: 22px; }
    .product-form h2 { margin: 6px 0 20px; }
    .field-row { display: grid; gap: 14px; grid-template-columns: 1fr 1fr; }
    .field-hint { display: block; font-size: 11px; }
    .pending-images { color: var(--color-green); font-size: 12px; padding-left: 20px; }
    .pending-images small { color: var(--color-muted); }
    .form-actions { align-items: center; display: flex; gap: 18px; margin-top: 20px; }
    .secondary-button { white-space: nowrap; }
    .form-success { background: #edf5e9; color: var(--color-green); font-size: 13px; margin-bottom: 18px; padding: 12px; }
    @media (max-width: 850px) { .products-layout { grid-template-columns: 1fr; } }
    @media (max-width: 520px) { .page-heading { align-items: flex-start; flex-direction: column; } .field-row { grid-template-columns: 1fr; gap: 0; } }
  `,
})
export class ManageProductsPage implements OnInit, OnDestroy {
  private readonly formBuilder = inject(FormBuilder);
  private readonly api = inject(ProductsApi);
  private readonly imageObjectUrls = new Set<string>();

  @ViewChild('imageInput') private imageInput?: ElementRef<HTMLInputElement>;
  protected readonly products = signal<Product[]>([]);
  protected readonly imageUrls = signal<Record<number, string[]>>({});
  protected readonly pendingImages = signal<File[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly successMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group({
    type: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(120)]],
    price: [100, [Validators.required, Validators.min(0.01), Validators.max(9999999999999999)]],
    currency: ['INR', [Validators.required, Validators.pattern(/^[A-Z]{3}$/)]],
    unit: ['kg', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(40)]],
    shortDescription: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(500)]],
    specification: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(2000)]],
    uses: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(1000)]],
  });

  ngOnInit(): void {
    this.refresh();
  }

  ngOnDestroy(): void {
    for (const url of this.imageObjectUrls) {
      URL.revokeObjectURL(url);
    }
  }

  protected invalid(field: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[field];
    return control.touched && control.invalid;
  }

  protected startNewProduct(): void {
    this.editingId.set(null);
    this.pendingImages.set([]);
    if (this.imageInput) {
      this.imageInput.nativeElement.value = '';
    }
    this.form.reset({
      type: '',
      price: 100,
      currency: 'INR',
      unit: 'kg',
      shortDescription: '',
      specification: '',
      uses: '',
    });
    this.successMessage.set('');
    this.errorMessage.set('');
  }

  protected editProduct(product: Product): void {
    this.editingId.set(product.id);
    this.pendingImages.set([]);
    this.form.reset({
      type: product.type,
      price: product.price,
      currency: product.currency,
      unit: product.unit,
      shortDescription: product.shortDescription,
      specification: product.specification,
      uses: product.uses,
    });
    this.successMessage.set('');
    this.errorMessage.set('');
  }

  protected selectImages(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    const existingCount = this.products().find(item => item.id === this.editingId())?.images.length ?? 0;
    if (files.length + existingCount > 10) {
      this.errorMessage.set('A product can have at most 10 images.');
      input.value = '';
      return;
    }

    const invalidFile = files.find(file =>
      file.size <= 0 ||
      file.size > 5 * 1024 * 1024 ||
      !/\.(jpe?g|png|webp)$/i.test(file.name),
    );
    if (invalidFile) {
      this.errorMessage.set('Choose JPEG, PNG, or WebP images no larger than 5 MiB each.');
      input.value = '';
      return;
    }

    this.pendingImages.set(files);
    this.errorMessage.set('');
  }

  protected saveProduct(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    const id = this.editingId();
    const request: ProductRequest = {
      ...this.form.getRawValue(),
      type: this.form.controls.type.value.trim(),
      currency: this.form.controls.currency.value.trim().toUpperCase(),
      unit: this.form.controls.unit.value.trim(),
      shortDescription: this.form.controls.shortDescription.value.trim(),
      specification: this.form.controls.specification.value.trim(),
      uses: this.form.controls.uses.value.trim(),
    };
    const images = this.pendingImages();
    let productSaved = false;
    this.saving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    const saveRequest = id === null ? this.api.create(request) : this.api.update(id, request);
    saveRequest.pipe(
      tap(() => { productSaved = true; }),
      switchMap(product => images.length > 0
        ? this.api.uploadImages(product.id, images).pipe(map(() => product))
        : of(product)),
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: product => {
        this.pendingImages.set([]);
        if (this.imageInput) {
          this.imageInput.nativeElement.value = '';
        }
        this.successMessage.set(`${product.type} ${id === null ? 'created' : 'updated'} successfully.`);
        this.refresh();
        this.editingId.set(product.id);
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(productSaved
          ? 'The product was saved, but its images were rejected. Edit the product and try different images.'
          : error.status === 400
            ? 'Please review the product fields and image file requirements.'
            : error.status === 403
              ? 'Your account is not permitted to manage products.'
              : 'The product could not be saved. Please try again.');
      },
    });
  }

  protected deleteProduct(product: Product): void {
    if (!confirm(`Soft-delete ${product.type}? Existing enquiries will be retained.`)) {
      return;
    }

    this.api.delete(product.id).subscribe({
      next: () => {
        if (this.editingId() === product.id) {
          this.startNewProduct();
        }
        this.successMessage.set(`${product.type} was soft-deleted.`);
        this.refresh();
      },
      error: () => this.errorMessage.set('The product could not be deleted. Please try again.'),
    });
  }

  protected deleteImage(product: Product, image: ProductImage): void {
    this.api.deleteImage(product.id, image.id).subscribe({
      next: () => {
        this.successMessage.set('Product image removed.');
        this.refresh();
      },
      error: () => this.errorMessage.set('The product image could not be removed. Please try again.'),
    });
  }

  private refresh(): void {
    this.loading.set(true);
    this.api.list().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: products => {
        this.products.set(products);
        for (const product of products) {
          product.images.forEach((image, index) => {
            this.api.loadImage(image.imageUrl).subscribe({
              next: blob => {
                const url = URL.createObjectURL(blob);
                this.imageObjectUrls.add(url);
                this.imageUrls.update(current => {
                  const urls = current[product.id] ? [...current[product.id]] : [];
                  urls[index] = url;
                  return { ...current, [product.id]: urls };
                });
              },
              error: () => this.errorMessage.set(`An image for ${product.type} could not be loaded.`),
            });
          });
        }
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(error.status === 403
          ? 'Your account is not permitted to view products.'
          : 'Products could not be loaded. Please try again.');
      },
    });
  }
}
