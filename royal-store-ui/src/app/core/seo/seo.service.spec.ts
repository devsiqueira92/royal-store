import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DOCUMENT } from '@angular/common';
import { Router, provideRouter } from '@angular/router';
import { Title } from '@angular/platform-browser';
import { TranslateService, provideTranslateService } from '@ngx-translate/core';
import { SeoService } from './seo.service';

@Component({ template: '' })
class BlankComponent {}

describe('SeoService', () => {
  let router: Router;
  let document: Document;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService({ lang: 'pt' }),
        provideRouter([
          {
            path: 'lancamento',
            component: BlankComponent,
            data: { seo: { title: 'launch.meta.title', description: 'launch.meta.description' } },
          },
          { path: 'products', component: BlankComponent },
        ]),
      ],
    });
    TestBed.inject(TranslateService).setTranslation('pt', {
      launch: { meta: { title: 'Lançamento', description: 'Condições especiais' } },
    });
    router = TestBed.inject(Router);
    document = TestBed.inject(DOCUMENT);
    TestBed.inject(SeoService).init();
  });

  const content = (selector: string) => document.head.querySelector<HTMLMetaElement>(selector)?.content;
  const canonical = () => document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');

  it('describes a public page, without the query string in its canonical link', async () => {
    await router.navigateByUrl('/lancamento?utm_source=instagram');

    expect(TestBed.inject(Title).getTitle()).toBe('Lançamento');
    expect(content('meta[name="description"]')).toBe('Condições especiais');
    expect(content('meta[name="robots"]')).toBe('index, follow');
    expect(content('meta[property="og:url"]')).toBe('https://axius-store.com.br/lancamento');
    expect(canonical()?.getAttribute('href')).toBe('https://axius-store.com.br/lancamento');
  });

  it('keeps a private page out of search results', async () => {
    await router.navigateByUrl('/lancamento');
    await router.navigateByUrl('/products');

    expect(content('meta[name="robots"]')).toBe('noindex, nofollow');
    expect(canonical()).toBeNull();
  });
});
