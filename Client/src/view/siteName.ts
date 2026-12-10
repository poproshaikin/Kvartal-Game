import { uk } from '../i18n/uk';
import type { SiteSnapshot } from '../net/snapshot';

export function nameOf(site: SiteSnapshot) {
  return uk.kinds[site.kind] ?? uk.site;
}
