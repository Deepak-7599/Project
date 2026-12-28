import { describe, expect, it } from 'vitest';
import { resolveApiAssetUrl } from './api-url';

describe('resolveApiAssetUrl', () => {
  it('resolves API image paths against the current site origin', () => {
    expect(resolveApiAssetUrl('/api/products/images/turmeric.jpg')).toBe(
      `${location.origin}/api/products/images/turmeric.jpg`,
    );
  });

  it('preserves absolute image URLs', () => {
    expect(resolveApiAssetUrl('https://cdn.example.test/turmeric.jpg')).toBe(
      'https://cdn.example.test/turmeric.jpg',
    );
  });
});
