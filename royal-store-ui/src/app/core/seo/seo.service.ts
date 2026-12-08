import { DOCUMENT } from '@angular/common';
import { DestroyRef, inject, Injectable } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRouteSnapshot, NavigationEnd, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { filter, map, of, switchMap } from 'rxjs';

/** Public address of the site: canonical links and social previews always point here. */
export const SITE_URL = 'https://axius-store.com.br';

const BRAND = 'Axius Store';

/**
 * Translation keys of a public page's title and description, set in the route's `data.seo`.
 * A route without it is private: search engines are told not to index it.
 */
export interface PageSeo {
  title: string;
  description: string;
}

/**
 * Keeps the head of the document in step with the current route: title, description, canonical link, robots and
 * the Open Graph / Twitter tags. The deploy writes the same tags into the public pages' HTML (scripts/seo-pages.mjs),
 * for crawlers and link previews that do not run JavaScript.
 */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly destroyRef = inject(DestroyRef);

  init(): void {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        map(() => ({ seo: this.seoOf(this.router.routerState.snapshot.root), path: this.currentPath() })),
        switchMap(({ seo, path }) =>
          seo
            ? this.translate
                .stream([seo.title, seo.description])
                .pipe(map((texts: Record<string, string>) => ({ path, title: texts[seo.title], description: texts[seo.description] })))
            : of(null),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((page) => (page ? this.applyPublic(page) : this.applyPrivate()));
  }

  private applyPublic({ path, title, description }: { path: string; title: string; description: string }): void {
    const url = `${SITE_URL}${path}`;
    this.title.setTitle(title);
    this.meta.updateTag({ name: 'robots', content: 'index, follow' });
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:url', content: url });
    this.meta.updateTag({ name: 'twitter:title', content: title });
    this.meta.updateTag({ name: 'twitter:description', content: description });
    this.canonical().setAttribute('href', url);
  }

  /** The app behind the login: nothing there is for search results. */
  private applyPrivate(): void {
    this.title.setTitle(BRAND);
    this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
    this.document.head.querySelector('link[rel="canonical"]')?.remove();
  }

  private canonical(): HTMLLinkElement {
    let link = this.document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!link) {
      link = this.document.createElement('link');
      link.rel = 'canonical';
      this.document.head.appendChild(link);
    }
    return link;
  }

  /** The deepest route's `data.seo`, which is where a page declares it. */
  private seoOf(route: ActivatedRouteSnapshot): PageSeo | null {
    let seo: PageSeo | null = null;
    for (let current: ActivatedRouteSnapshot | null = route; current; current = current.firstChild) {
      seo = (current.data['seo'] as PageSeo | undefined) ?? seo;
    }
    return seo;
  }

  /** Path without query or fragment: `?utm_source=…` must not make a second page. */
  private currentPath(): string {
    const tree = this.router.parseUrl(this.router.url);
    tree.queryParams = {};
    tree.fragment = null;
    return this.router.serializeUrl(tree);
  }
}
