import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AboutApi, AboutContent, AboutContentRequest } from '../about/about.api';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <section class="manage-about">
      <header class="page-heading">
        <div>
          <span class="eyebrow">SITE CONTENT</span>
          <h1>Manage About Us</h1>
          <p>Create and maintain the story sections shown to Customers and Admins.</p>
        </div>
        <button class="button secondary-button" type="button" (click)="startNew()">Add section</button>
      </header>

      @if (errorMessage()) { <p class="form-error" role="alert">{{ errorMessage() }}</p> }
      @if (successMessage()) { <p class="form-success" role="status">{{ successMessage() }}</p> }

      <div class="manage-layout">
        <section class="section-list" aria-label="About Us sections">
          <h2>Content sections <span>{{ sections().length }}</span></h2>
          @if (loading()) {
            <p class="empty-state">Loading sections…</p>
          } @else if (sections().length === 0) {
            <p class="empty-state">No About Us content yet. Add the first section.</p>
          } @else {
            @for (section of sections(); track section.id) {
              <article class="section-card" [class.selected]="editingId() === section.id">
                <button class="section-select" type="button" (click)="edit(section)">
                  <span>
                    <strong>{{ section.title }}</strong>
                    <small>{{ section.sectionKey }} · order {{ section.displayOrder }}</small>
                  </span>
                  <span class="status" [class.unpublished]="!section.isPublished">
                    {{ section.isPublished ? 'Published' : 'Draft' }}
                  </span>
                </button>
                <button class="delete-action" type="button" (click)="delete(section)">Delete</button>
              </article>
            }
          }
        </section>

        <form class="content-form" [formGroup]="form" (ngSubmit)="save()">
          <span class="eyebrow">{{ editingId() === null ? 'NEW SECTION' : 'EDIT SECTION' }}</span>
          <h2>{{ editingId() === null ? 'Add About Us content' : 'Update section' }}</h2>

          <label class="form-field">
            Section key
            <input formControlName="sectionKey" maxlength="100" placeholder="our-story" required />
            <small>Lowercase letters, numbers and hyphens only.</small>
            @if (invalid('sectionKey')) { <span class="field-error">Enter a unique key such as “our-story”.</span> }
          </label>

          <label class="form-field">
            Title
            <input formControlName="title" maxlength="200" required />
            @if (invalid('title')) { <span class="field-error">Enter a title (up to 200 characters).</span> }
          </label>

          <label class="form-field">
            Content
            <textarea formControlName="body" maxlength="20000" rows="8" required></textarea>
            @if (invalid('body')) { <span class="field-error">Enter content (up to 20,000 characters).</span> }
          </label>

          <label class="form-field">
            Image URL (optional)
            <input formControlName="imageUrl" maxlength="2048" placeholder="https://… or /images/farm.jpg" />
            <small>Use an HTTPS URL or a path on this website.</small>
            @if (invalid('imageUrl')) { <span class="field-error">Use an HTTPS URL or a site-relative path.</span> }
          </label>

          <div class="form-options">
            <label class="form-field">
              Display order
              <input type="number" formControlName="displayOrder" min="0" max="10000" required />
              @if (invalid('displayOrder')) { <span class="field-error">Choose a number from 0 to 10,000.</span> }
            </label>
            <label class="publish-option">
              <input type="checkbox" formControlName="isPublished" />
              Published
            </label>
          </div>

          <div class="form-actions">
            <button class="button" type="submit" [disabled]="saving()">
              {{ saving() ? 'Saving…' : editingId() === null ? 'Create section' : 'Save changes' }}
            </button>
            @if (editingId() !== null) {
              <button class="cancel-button" type="button" (click)="startNew()">Cancel edit</button>
            }
          </div>
        </form>
      </div>
    </section>
  `,
  styles: `
    .manage-about { margin: 0 auto; max-width: 1280px; min-height: 65vh; padding: 48px clamp(20px, 6vw, 70px) 80px; }
    .page-heading { align-items: center; display: flex; justify-content: space-between; gap: 20px; margin-bottom: 28px; }
    .page-heading h1 { font: 500 clamp(35px, 4vw, 48px) var(--font-display); margin: 10px 0; }
    .page-heading p { color: var(--color-muted); font-size: 13px; }
    .secondary-button { background: transparent; border: 1px solid var(--color-green); color: var(--color-green); }
    .manage-layout { align-items: start; display: grid; gap: 28px; grid-template-columns: minmax(240px, .85fr) minmax(340px, 1.15fr); }
    .section-list, .content-form { background: #fff; padding: clamp(20px, 3vw, 30px); }
    .section-list h2, .content-form h2 { font: 500 24px var(--font-display); margin: 0 0 18px; }
    .section-list h2 span { color: var(--color-muted); font: 12px var(--font-body); }
    .section-card { border-bottom: 1px solid var(--color-line); padding: 12px 0; }
    .section-card.selected { border-left: 3px solid var(--color-gold); padding-left: 10px; }
    .section-select { align-items: center; background: transparent; border: 0; color: var(--color-green); cursor: pointer; display: flex; gap: 10px; justify-content: space-between; padding: 0; text-align: left; width: 100%; }
    .section-select strong, .section-select small { display: block; }
    .section-select small { color: var(--color-muted); font-size: 11px; margin-top: 4px; }
    .status { color: var(--color-green-soft); font-size: 10px; white-space: nowrap; }
    .status.unpublished { color: var(--color-gold-dark); }
    .delete-action, .cancel-button { background: none; border: 0; color: #9c3d2e; cursor: pointer; font: inherit; font-size: 12px; margin-top: 9px; padding: 4px 0; }
    .content-form { min-width: 0; }
    .content-form h2 { margin: 8px 0 22px; }
    .form-field { display: block; font-size: 12px; margin-bottom: 16px; }
    .form-field input, .form-field textarea { background: #fff; border: 1px solid #dcdacf; color: var(--color-green); display: block; font: inherit; margin-top: 7px; min-height: 42px; padding: 10px 12px; width: 100%; }
    .form-field textarea { line-height: 1.6; resize: vertical; }
    .form-field small { color: var(--color-muted); display: block; font-size: 10px; margin-top: 5px; }
    .form-options { align-items: center; display: flex; gap: 20px; }
    .publish-option { align-items: center; display: flex; font-size: 12px; gap: 8px; padding-bottom: 14px; }
    .form-actions { align-items: center; display: flex; gap: 18px; }
    .form-actions .cancel-button { color: var(--color-muted); margin: 0; }
    .form-error { margin-bottom: 18px; }
    .form-success { color: var(--color-green); font-size: 13px; margin-bottom: 18px; }
    .empty-state { color: var(--color-muted); font-size: 13px; }
    @media (max-width: 800px) { .manage-layout { grid-template-columns: 1fr; } }
    @media (max-width: 520px) { .manage-about { padding-left: 7%; padding-right: 7%; } .page-heading { align-items: flex-start; flex-direction: column; } }
  `,
})
export class ManageAboutPage implements OnInit {
  private readonly api = inject(AboutApi);
  private readonly fb = inject(FormBuilder);
  protected readonly sections = signal<AboutContent[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly successMessage = signal('');
  protected readonly form = this.fb.nonNullable.group({
    sectionKey: ['', [Validators.required, Validators.maxLength(100), Validators.pattern(/^[a-z0-9]+(?:-[a-z0-9]+)*$/)]],
    title: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
    body: ['', [Validators.required, Validators.maxLength(20000), Validators.pattern(/[\s\S]*\S[\s\S]*/)]],
    imageUrl: ['', [Validators.maxLength(2048), Validators.pattern(/^(?:https:\/\/[^\s]+|\/(?!\/)[^\s]*)?$/)]],
    displayOrder: [0, [Validators.required, Validators.min(0), Validators.max(10000)]],
    isPublished: [false],
  });

  ngOnInit(): void {
    this.refresh();
  }

  protected invalid(controlName: string): boolean {
    const control = this.form.get(controlName);
    return Boolean(control?.invalid && control.touched);
  }

  protected startNew(): void {
    this.editingId.set(null);
    this.form.reset({
      sectionKey: '',
      title: '',
      body: '',
      imageUrl: '',
      displayOrder: 0,
      isPublished: false,
    });
    this.errorMessage.set('');
    this.successMessage.set('');
  }

  protected edit(section: AboutContent): void {
    this.editingId.set(section.id);
    this.form.reset({
      sectionKey: section.sectionKey,
      title: section.title,
      body: section.body,
      imageUrl: section.imageUrl ?? '',
      displayOrder: section.displayOrder,
      isPublished: section.isPublished,
    });
    this.errorMessage.set('');
    this.successMessage.set('');
  }

  protected save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    const value = this.form.getRawValue();
    const key = value.sectionKey.toLowerCase();
    if (this.sections().some((section) =>
      section.sectionKey.toLowerCase() === key && section.id !== this.editingId())) {
      this.form.controls.sectionKey.setErrors({ duplicate: true });
      this.form.controls.sectionKey.markAsTouched();
      return;
    }

    const request: AboutContentRequest = {
      ...value,
      imageUrl: value.imageUrl.trim() || null,
      displayOrder: Number(value.displayOrder),
    };
    const id = this.editingId();
    this.saving.set(true);
    this.errorMessage.set('');
    const operation = id === null ? this.api.create(request) : this.api.update(id, request);
    operation.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.successMessage.set('About Us section saved.');
        this.editingId.set(saved.id);
        this.refresh();
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.errorMessage.set(this.describeError(error, 'We could not save this section.'));
      },
    });
  }

  protected delete(section: AboutContent): void {
    if (!window.confirm(`Delete the “${section.title}” section?`)) {
      return;
    }

    this.errorMessage.set('');
    this.successMessage.set('');
    this.api.delete(section.id).subscribe({
      next: () => {
        if (this.editingId() === section.id) {
          this.startNew();
        }
        this.successMessage.set('About Us section deleted.');
        this.refresh();
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(this.describeError(error, 'We could not delete this section.'));
      },
    });
  }

  private refresh(): void {
    this.loading.set(true);
    this.api.getAll().subscribe({
      next: (sections) => {
        this.sections.set(sections);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(this.describeError(error, 'We could not load About Us content.'));
      },
    });
  }

  private describeError(error: HttpErrorResponse, fallback: string): string {
    if (error.status === 0) {
      return 'The server is unavailable. Please try again later.';
    }
    const problem = error.error as { detail?: string; title?: string } | null;
    return problem?.detail || problem?.title || fallback;
  }
}
