import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  imports: [RouterLink],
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
        <a class="button" routerLink="/register">Create a buyer account <span aria-hidden="true">→</span></a>
      </div>
      <div class="hero-photo" role="img" aria-label="Golden turmeric roots and powder"></div>
      <div class="farm-stamp">FROM FARM<br />TO THE WORLD <span aria-hidden="true">✳</span></div>
    </section>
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
    @media (max-width: 760px) {
      .home-hero { grid-template-columns: 1fr; min-height: 0; padding: 50px 7% 60px; }
      .hero-photo { min-height: 300px; }
      .farm-stamp { bottom: 45px; right: 10%; }
    }
  `,
})
export class HomePage {}
