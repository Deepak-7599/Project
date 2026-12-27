import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { AboutApi, AboutContent } from './about.api';

@Component({
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="about-page">
      <header class="about-heading">
        <span class="eyebrow">OUR STORY</span>
        <h1>About Viadhai Farms</h1>
        <p>Rooted in care, growing connections with buyers around the world.</p>
      </header>
      @if (loading()) {
        <p class="page-message">Loading our story…</p>
      } @else if (errorMessage()) {
        <p class="page-message error" role="alert">{{ errorMessage() }}</p>
      } @else if (sections().length === 0) {
        <p class="page-message">Our story is being prepared. Please visit again soon.</p>
      } @else {
        <div class="story-sections">
          @for (section of sections(); track section.id) {
            <article class="story-section" [class.with-image]="section.imageUrl">
              @if (section.imageUrl) {
                <img [src]="api.resolveImageUrl(section.imageUrl)" [alt]="section.title" />
              }
              <div class="story-copy">
                <span class="eyebrow">VIADHAI FARMS</span>
                <h2>{{ section.title }}</h2>
                <p>{{ section.body }}</p>
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
  styles: `
    .about-page { margin: 0 auto; max-width: 1160px; min-height: 55vh; padding: clamp(44px, 7vw, 84px) clamp(20px, 6vw, 70px); }
    .about-heading { margin-bottom: 42px; text-align: center; }
    h1 { font: 500 clamp(38px, 5vw, 58px)/1.1 var(--font-display); margin: 12px 0; }
    .about-heading p, .story-copy p { color: var(--color-muted); font-size: 15px; line-height: 1.9; }
    .story-sections { display: grid; gap: 38px; }
    .story-section { background: #f4f2e9; display: grid; grid-template-columns: 1fr; }
    .story-section.with-image { grid-template-columns: minmax(220px, .9fr) 1.1fr; }
    .story-section > img { height: 100%; min-height: 300px; object-fit: cover; width: 100%; }
    .story-copy { align-self: center; padding: clamp(24px, 5vw, 58px); }
    .story-copy h2 { font: 500 clamp(27px, 3vw, 38px)/1.2 var(--font-display); margin: 10px 0; }
    .story-copy p { margin-bottom: 0; white-space: pre-line; }
    .page-message { color: var(--color-muted); text-align: center; }
    .page-message.error { color: #9c3d2e; }
    @media (max-width: 700px) { .story-section.with-image { grid-template-columns: 1fr; } .story-section > img { max-height: 280px; min-height: 0; } }
  `,
})
export class AboutPage implements OnInit {
  protected readonly api = inject(AboutApi);
  protected readonly sections = signal<AboutContent[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal('');

  ngOnInit(): void {
    this.api.getPublished().subscribe({
      next: (sections) => {
        this.sections.set(sections);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(
          error.status === 0
            ? 'The About Us page is temporarily unavailable.'
            : 'We could not load the About Us content. Please try again later.',
        );
        this.loading.set(false);
      },
    });
  }
}
