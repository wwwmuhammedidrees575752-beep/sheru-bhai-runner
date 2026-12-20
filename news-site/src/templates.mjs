// HTML templates. Every value that reaches the page goes through esc().
import { CATEGORIES, REGIONS } from './analyze.mjs';

export const esc = (s = '') => String(s)
  .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
  .replace(/"/g, '&quot;').replace(/'/g, '&#39;');

const catBySlug = Object.fromEntries(CATEGORIES.map((c) => [c.slug, c]));

export function makeCtx(site, buildTime, assetVersion) {
  const url = new URL(site.url);
  const base = url.pathname.endsWith('/') ? url.pathname : url.pathname + '/';
  const origin = url.origin;
  return {
    site, buildTime, assetVersion,
    href: (p = '') => base + p.replace(/^\//, ''),
    abs: (p = '') => origin + base + p.replace(/^\//, ''),
  };
}

export function ago(iso, now) {
  const m = Math.max(0, Math.round((now - new Date(iso)) / 60000));
  if (m < 1) return 'just now';
  if (m < 60) return `${m} min ago`;
  const h = Math.round(m / 60);
  if (h < 24) return `${h}h ago`;
  const d = Math.round(h / 24);
  return `${d}d ago`;
}

const fmtDate = (iso) => new Date(iso).toUTCString().replace(/:\d\d GMT$/, ' UTC');

function img(src, alt, cls = '', eager = false) {
  if (!src || !/^https:\/\//.test(src)) return `<div class="ph ${cls}" aria-hidden="true"></div>`;
  return `<img class="${cls}" src="${esc(src)}" alt="${esc(alt)}" width="640" height="360" ${eager ? 'fetchpriority="high"' : 'loading="lazy"'} decoding="async" referrerpolicy="no-referrer" onerror="this.replaceWith(Object.assign(document.createElement('div'),{className:'ph ${cls}'}))">`;
}

export function card(ctx, s, { size = '', eager = false, showImage: showImageOpt = true } = {}) {
  let showImage = showImageOpt;
  const now = ctx.buildTime;
  const cat = catBySlug[s.category];
  const related = s.related && s.related.length
    ? `<details class="also"><summary>Also covered by ${s.related.length} more outlet${s.related.length > 1 ? 's' : ''}</summary><ul>${s.related.map((r) => `<li><a href="${esc(r.link)}" target="_blank" rel="noopener">${esc(r.title)}</a> <span>— ${esc(r.source)}</span></li>`).join('')}</ul></details>`
    : '';
  const hn = s.comments ? ` · <a class="hn" href="${esc(s.comments)}" target="_blank" rel="noopener">${s.points ? `${s.points} pts · ` : ''}discuss</a>` : '';
  const hasImg = /^https:\/\//.test(s.image || '');
  if (!hasImg && size !== 'hero') showImage = false;
  return `<article class="card ${size}${showImage ? '' : ' noimg'}" data-cat="${esc(s.category)}">
${showImage ? `<a class="thumb" href="${esc(s.link)}" target="_blank" rel="noopener" tabindex="-1" aria-hidden="true">${img(s.image, '', '', eager)}</a>` : ''}
<div class="body">
<div class="meta">${cat ? `<a class="tag" href="${ctx.href(`category/${cat.slug}/`)}">${esc(cat.name)}</a>` : ''}<span class="src">${esc(s.source)}</span><time datetime="${esc(s.published)}" title="${esc(fmtDate(s.published))}">${ago(s.published, now)}</time></div>
<h3><a href="${esc(s.link)}" target="_blank" rel="noopener">${esc(s.title)}</a></h3>
${s.excerpt && size !== 'compact' ? `<p>${esc(s.excerpt)}</p>` : ''}
${hn ? `<div class="meta sub">${hn.slice(3)}</div>` : ''}
${related}
</div>
</article>`;
}

export function grid(ctx, list, opts = {}) {
  return `<div class="grid ${opts.cls || ''}">${list.map((s, i) => card(ctx, s, { ...opts, eager: opts.eager && i < 2 })).join('\n')}</div>`;
}

function nav(ctx, active) {
  const items = [['', 'Top'], ['trending/', 'Trending'], ...CATEGORIES.map((c) => [`category/${c.slug}/`, c.name])];
  return items.map(([p, n]) => `<a href="${ctx.href(p)}"${active === p ? ' aria-current="page"' : ''}>${esc(n)}</a>`).join('');
}

function trendBar(ctx, topics) {
  if (!topics || !topics.length) return '';
  return `<div class="trendbar" aria-label="Trending topics"><div class="wrap"><strong>Trending</strong>${topics.slice(0, 12).map((t) => `<a href="${ctx.href(`topic/${t.slug}/`)}">${esc(t.name)}</a>`).join('')}</div></div>`;
}

function footer(ctx) {
  return `<footer class="foot"><div class="wrap cols">
<div><a class="logo" href="${ctx.href()}"><span class="dot"></span>${esc(ctx.site.name)}</a><p>${esc(ctx.site.tagline)}. Headlines link to the original publishers; all content belongs to its owners.</p>
<p class="upd">Last updated <time datetime="${ctx.buildTime.toISOString()}" data-abs>${fmtDate(ctx.buildTime.toISOString())}</time></p></div>
<nav aria-label="Categories"><h4>Categories</h4>${CATEGORIES.map((c) => `<a href="${ctx.href(`category/${c.slug}/`)}">${esc(c.name)}</a>`).join('')}</nav>
<nav aria-label="Regions"><h4>Regions</h4>${REGIONS.map((r) => `<a href="${ctx.href(`region/${r.slug}/`)}">${esc(r.name)}</a>`).join('')}</nav>
<nav aria-label="Site"><h4>Site</h4><a href="${ctx.href('trending/')}">Trending topics</a><a href="${ctx.href('search/')}">Search</a><a href="${ctx.href('sources/')}">Sources</a><a href="${ctx.href('about/')}">About</a><a href="${ctx.href('privacy/')}">Privacy</a><a href="${ctx.href('feed.xml')}">RSS feed</a></nav>
</div></footer>`;
}

/**
 * Full page. meta: {path, title, description, h1?, jsonld:[], noindex, type, image, breadcrumbs:[[name,path]]}
 */
export function page(ctx, meta, body, topics) {
  const { site } = ctx;
  const canonical = ctx.abs(meta.path);
  const title = meta.path === '' ? `${site.name} — ${site.tagline}` : `${meta.title} | ${site.name}`;
  const ogImage = meta.image && /^https:/.test(meta.image) ? meta.image : ctx.abs('og-image.png');
  const ld = [...(meta.jsonld || [])];
  if (meta.breadcrumbs) {
    ld.push({
      '@context': 'https://schema.org', '@type': 'BreadcrumbList',
      itemListElement: [['Home', ''], ...meta.breadcrumbs].map(([name, p], i) => ({ '@type': 'ListItem', position: i + 1, name, item: ctx.abs(p) })),
    });
  }
  return `<!DOCTYPE html>
<html lang="${esc(site.language)}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${esc(title)}</title>
<meta name="description" content="${esc(meta.description)}">
<link rel="canonical" href="${esc(canonical)}">
<meta name="robots" content="${meta.noindex ? 'noindex, follow' : 'index, follow, max-image-preview:large, max-snippet:-1, max-video-preview:-1'}">
<meta name="theme-color" content="${esc(site.themeColor)}">
<meta property="og:site_name" content="${esc(site.name)}">
<meta property="og:type" content="${meta.type || 'website'}">
<meta property="og:title" content="${esc(meta.title || site.name)}">
<meta property="og:description" content="${esc(meta.description)}">
<meta property="og:url" content="${esc(canonical)}">
<meta property="og:image" content="${esc(ogImage)}">
<meta property="og:locale" content="${esc(site.locale)}">
<meta property="og:updated_time" content="${ctx.buildTime.toISOString()}">
<meta name="twitter:card" content="summary_large_image">
${site.twitter ? `<meta name="twitter:site" content="${esc(site.twitter)}">` : ''}
<meta name="twitter:title" content="${esc(meta.title || site.name)}">
<meta name="twitter:description" content="${esc(meta.description)}">
<meta name="twitter:image" content="${esc(ogImage)}">
${site.googleSiteVerification ? `<meta name="google-site-verification" content="${esc(site.googleSiteVerification)}">` : ''}
${site.bingSiteVerification ? `<meta name="msvalidate.01" content="${esc(site.bingSiteVerification)}">` : ''}
<link rel="icon" href="${ctx.href('favicon.svg')}" type="image/svg+xml">
<link rel="apple-touch-icon" href="${ctx.href('icon-192.png')}">
<link rel="manifest" href="${ctx.href('manifest.webmanifest')}">
<link rel="alternate" type="application/rss+xml" title="${esc(site.name)} — Latest tech news" href="${ctx.abs('feed.xml')}">
<link rel="stylesheet" href="${ctx.href(`assets/styles.css?v=${ctx.assetVersion}`)}">
${ld.map((o) => `<script type="application/ld+json">${JSON.stringify(o).replace(/</g, '\\u003c')}</script>`).join('\n')}
</head>
<body data-base="${esc(ctx.href())}" data-build="${ctx.buildTime.toISOString()}">
<a class="skip" href="#main">Skip to content</a>
<header class="top">
<div class="wrap bar"><a class="logo" href="${ctx.href()}" aria-label="${esc(site.name)} home"><span class="dot"></span>${esc(site.name)}</a>
<span class="live" title="This site refreshes itself automatically"><i></i>Live · updated <time datetime="${ctx.buildTime.toISOString()}">${ago(ctx.buildTime.toISOString(), ctx.buildTime)}</time></span>
<a class="search-link" href="${ctx.href('search/')}" aria-label="Search">Search</a></div>
<nav class="wrap nav" aria-label="Main">${nav(ctx, meta.path)}</nav>
</header>
${trendBar(ctx, topics)}
<div id="fresh" class="fresh" hidden><div class="wrap">New stories are available. <button type="button" onclick="location.reload()">Refresh</button></div></div>
<main id="main" class="wrap">
${meta.breadcrumbs ? `<nav class="crumbs" aria-label="Breadcrumb"><a href="${ctx.href()}">Home</a>${meta.breadcrumbs.map(([n, p], i) => i === meta.breadcrumbs.length - 1 ? ` › <span aria-current="page">${esc(n)}</span>` : ` › <a href="${ctx.href(p)}">${esc(n)}</a>`).join('')}</nav>` : ''}
${body}
</main>
${footer(ctx)}
<script src="${ctx.href(`assets/app.js?v=${ctx.assetVersion}`)}" defer></script>
</body>
</html>
`;
}

export function itemListLd(ctx, name, list, path) {
  return {
    '@context': 'https://schema.org', '@type': 'CollectionPage', name, url: ctx.abs(path),
    dateModified: ctx.buildTime.toISOString(),
    isPartOf: { '@type': 'WebSite', name: ctx.site.name, url: ctx.abs('') },
    mainEntity: {
      '@type': 'ItemList', numberOfItems: list.length,
      itemListElement: list.slice(0, 30).map((s, i) => ({
        '@type': 'ListItem', position: i + 1,
        item: {
          '@type': 'NewsArticle', headline: s.title.slice(0, 110), url: s.link,
          datePublished: s.published, ...(s.image && /^https:/.test(s.image) ? { image: s.image } : {}),
          publisher: { '@type': 'Organization', name: s.source },
          ...(s.author ? { author: { '@type': 'Person', name: s.author } } : {}),
        },
      })),
    },
  };
}

export function topicChips(ctx, topics, cls = '') {
  return `<ul class="chips ${cls}">${topics.map((t) => `<li><a href="${ctx.href(`topic/${t.slug}/`)}">${esc(t.name)} <span>${t.count}</span></a></li>`).join('')}</ul>`;
}
