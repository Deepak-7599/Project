export function resolveApiAssetUrl(assetUrl: string): string {
  return new URL(assetUrl, globalThis.location.origin).toString();
}
