import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  imports: [RouterLink],
  standalone: true,
  template: `
    <section class="placeholder">
      <span class="eyebrow">VIADHAI FARMS</span>
      <h1>{{ title }}</h1>
      <p>This module will be added in a later approved project step.</p>
      <a routerLink="/">Return home</a>
    </section>
  `,
  styles: `
    .placeholder { margin: 0 auto; max-width: 760px; padding: 100px 24px; text-align: center; }
    h1 { font-family: var(--font-display); font-size: clamp(36px, 6vw, 56px); font-weight: 500; margin: 12px 0; }
    p { color: var(--color-muted); line-height: 1.7; }
    a { color: var(--color-gold-dark); }
  `,
})
export class FeaturePlaceholderPage {
  private readonly route = inject(ActivatedRoute);
  protected readonly title = this.route.snapshot.data['title'] as string;
}
