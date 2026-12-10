import { uk } from '../i18n/uk';
import type { SiteSnapshot } from '../net/snapshot';

export function nameOf(site: SiteSnapshot) {
  if (site.headquarters) return uk.headquarters;
  if (site.residents !== null) return uk.yard;
  return site.produces.includes('water') ? uk.pump : uk.site;
}
