// Build the static site into ./dist.
//   SITE_URL=https://example.com/ node src/build.mjs
// Fetches every feed, merges with the stories from the previous deploy (so nothing vanishes
// when a feed is briefly down), scores, clusters, detects trending topics and writes the pages.
import { mkdir, writeFile, readFile, rm, cp } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { fetchFeed } from './feed.mjs';
import { CATEGORIES, REGIONS, categorize, score, trending, slugify } from './analyze.mjs';
import { makeCtx, page, grid, card, esc, itemListLd, topicChips, ago } from './templates.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..');
const DIST = join(ROOT, 'dist');
const HOUR = 3600e3;

const site = JSON.parse(await readFile(join(ROOT, 'site.config.json'), 'utf8'));
const feeds = JSON.parse(await readFile(join(ROOT, 'feeds.json'), 'utf8'));
site.url = (process.env.SITE_URL || site.url || 'http://localhost:8080/').replace(/\/?$/, '/');
site.googleSiteVerification = process.env.GOOGLE_SITE_VERIFICATION || site.googleSiteVerification || '';
site.bingSiteVerification = process.env.BING_SITE_VERIFICATION || site.bingSiteVerification || '';

const now = new Date();
const log = (...a) => console.log('[build]', ...a);

// ---------- 1. Collect ----------
const results = await Promise.allSettled(feeds.map((f) => fetchFeed(f)));
let fresh = [];
const feedStatus = [];
results.forEach((r, i) => {
  const f = feeds[i];
  if (r.status === 'fulfilled') { fresh.push(...r.value); feedStatus.push({ ...f, ok: true, count: r.value.length }); }
  else { feedStatus.push({ ...f, ok: false, count: 0, error: String(r.reason?.message || r.reason) }); }
});
for (const s of feedStatus) log(s.ok ? 'ok  ' : 'FAIL', String(s.count).padStart(3), s.name, s.error || '');

let previous = [];
if (process.env.PREVIOUS_DATA !== 'off') {
  const prevUrl = process.env.PREVIOUS_DATA || new URL('api/stories.json', site.url).toString();
  try {
    if (/^https?:/.test(prevUrl)) {
      const res = await fetch(prevUrl, { signal: AbortSignal.timeout(15000) });
      if (res.ok) previous = (await res.json()).stories || [];
    } else if (existsSync(prevUrl)) {
      previous = JSON.parse(await readFile(prevUrl, 'utf8')).stories || [];
    }
    log(`merged ${previous.length} stories from previous build`);
  } catch (e) { log('no previous data:', e.message); }
}

// ---------- 2. Normalise & merge ----------
const maxAge = (site.storyMaxAgeHours || 72) * HOUR;
const byKey = new Map();
const titleKey = (t) => t.toLowerCase().replace(/[^\p{L}\p{N}]+/gu, ' ').trim();
for (const s of [...previous, ...fresh]) {
  // Undated items (some RDF feeds) are assumed a few hours old so they can't crowd the top;
  // future dates are clamped to now. A story seen before keeps its earliest date.
  if (!s.published) s.published = new Date(now - 6 * HOUR).toISOString();
  else if (new Date(s.published) > now) s.published = now.toISOString();
  const k = titleKey(s.title);
  const old = byKey.get(k);
  if (old) {
    s.published = old.published < s.published ? old.published : s.published;
    if (!s.image && old.image) s.image = old.image;
    if (!s.excerpt && old.excerpt) s.excerpt = old.excerpt;
    // Prefer the publisher's own copy over an aggregator copy.
    if (/Google News/.test(s.feed) && old.feed && !/Google News/.test(old.feed)) continue;
  }
  byKey.set(k, s);
}
let stories = [...byKey.values()].filter((s) => now - new Date(s.published) < maxAge && s.title.length > 12);
const TECH_ONLY = /\b(tech\w*|a\.?i\.?|artificial intelligence|chips?|semiconductors?|software|smartphones?|iphone|android|apps?|internet|online|digital|cyber\w*|hack\w*|data cent(?:er|re)s?|cloud|robot\w*|electric vehicles?|evs?|batter(?:y|ies)|startups?|crypto\w*|bitcoin|fintech|satellites?|space|rockets?|5g|6g|telecom\w*|nvidia|tsmc|samsung|sony|apple|google|microsoft|amazon|meta|alibaba|tencent|baidu|huawei|xiaomi|byd|softbank|openai|gaming|games?|quantum|drones?|gadgets?|laptops?|pcs?|smartwatch\w*|phones?|galaxy|pixel|oneplus|oppo|vivo|redmi|realme|motorola|nothing|honor|ios|macos|windows|linux|mac|macbook|ipad|airpods|intel|amd|qualcomm|snapdragon|gpus?|cpus?|processors?|whatsapp|instagram|tiktok|youtube|netflix|spotify|x|twitter|chatgpt|gemini|claude|anthropic|copilot|grok|deepseek|tesla|spacex|starlink|nasa|playstation|ps5|xbox|nintendo|switch|steam|specs|leaks?|camera|launch(?:es|ed)?|price in india|features?|update|beta|developers?|code|coding|privacy|scam|fraud|ransomware|malware|breach|telecom|jio|airtel|vodafone|broadband|wi-?fi|bluetooth|tv|streaming|console|vr|headset)\b/i;
const feedByName = Object.fromEntries(feeds.map((f) => [f.name, f]));
stories = stories.filter((s) => !(feedByName[s.feed]?.techOnly || feedByName[s.feed]?.aggregator) || TECH_ONLY.test(s.title));
for (const s of stories) Object.assign(s, categorize(s));
score(stories, now);
stories.sort((a, b) => b.hot - a.hot);
stories = stories.slice(0, site.maxStories || 900);
log(`${fresh.length} fresh + ${previous.length} previous → ${stories.length} stories`);
if (stories.length < 20 && !process.env.ALLOW_EMPTY) {
  console.error('[build] Too few stories — refusing to publish a near-empty site.');
  process.exit(1);
}

const byDate = [...stories].sort((a, b) => new Date(b.published) - new Date(a.published));
const leaders = stories.filter((s) => s.leader);
const byId = new Map(stories.map((s) => [s.id, s]));

// ---------- 3. Trending ----------
let topics = trending(stories, now);
const usedSlugs = new Set(['', 'trending']);
topics = topics.map((t) => {
  let slug = t.slug; let n = 2;
  while (usedSlugs.has(slug)) slug = `${t.slug}-${n++}`;
  usedSlugs.add(slug);
  const list = t.ids.map((id) => byId.get(id)).filter(Boolean).sort((a, b) => b.hot - a.hot);
  return { ...t, slug, stories: list, count: list.length };
}).filter((t) => t.count >= 3);
log('trending:', topics.map((t) => `${t.name}(${t.count})`).join(', '));

// ---------- 4. Write ----------
const assetVersion = createHash('sha1').update(await readFile(join(ROOT, 'src/assets/styles.css')) + await readFile(join(ROOT, 'src/assets/app.js'))).digest('hex').slice(0, 8);
const ctx = makeCtx(site, now, assetVersion);
await rm(DIST, { recursive: true, force: true });
await mkdir(DIST, { recursive: true });
await cp(join(ROOT, 'src/assets'), join(DIST, 'assets'), { recursive: true });
await cp(join(ROOT, 'static'), DIST, { recursive: true });

const sitemap = [];
async function out(path, html, { priority = 0.6, changefreq = 'hourly', index = true } = {}) {
  const file = join(DIST, path.endsWith('/') || path === '' ? join(path, 'index.html') : path);
  await mkdir(dirname(file), { recursive: true });
  await writeFile(file, html);
  if (index) sitemap.push({ loc: ctx.abs(path), priority, changefreq });
}

const outlets = new Set(stories.map((s) => s.source)).size;
const countTxt = (list) => `${list.length} stor${list.length === 1 ? 'y' : 'ies'} from ${new Set(list.map((s) => s.source)).size} outlets`;
const topicNames = (ts, n = 5) => ts.slice(0, n).map((t) => t.name).join(', ');

function section(title, href, list, more = 'More') {
  if (!list.length) return '';
  return `<section class="sec"><div class="sec-h"><h2>${href ? `<a href="${ctx.href(href)}">${esc(title)}</a>` : esc(title)}</h2>${href ? `<a class="more" href="${ctx.href(href)}">${esc(more)} →</a>` : ''}</div>${grid(ctx, list)}</section>`;
}

// Home
{
  // Lead with the hottest story that has a picture, then the next four.
  const pool = leaders.slice(0, 12);
  const hero = pool.find((s) => /^https:/.test(s.image || '')) || pool[0];
  const top = hero ? [hero, ...pool.filter((s) => s !== hero).slice(0, 4)] : [];
  const latest = byDate.filter((s) => !top.includes(s)).slice(0, site.homeLatestCount || 24);
  const shown = new Set([...top, ...latest].map((s) => s.id));
  const catSections = CATEGORIES.map((c) => {
    const list = leaders.filter((s) => s.category === c.slug && !shown.has(s.id)).slice(0, 4);
    list.forEach((s) => shown.add(s.id));
    return section(`${c.name}`, `category/${c.slug}/`, list, `All ${c.name} news`);
  }).join('\n');
  const body = `
<h1 class="vh">${esc(site.name)}: worldwide tech news and trending topics</h1>
<section class="lead">
${top[0] ? card(ctx, top[0], { size: 'hero', eager: true }) : ''}
<div class="lead-side">${top.slice(1).map((s) => card(ctx, s, { size: 'compact' })).join('')}</div>
</section>
${topics.length ? `<section class="sec"><div class="sec-h"><h2><a href="${ctx.href('trending/')}">Trending now</a></h2><a class="more" href="${ctx.href('trending/')}">All trending topics →</a></div>${topicChips(ctx, topics.slice(0, 16))}</section>` : ''}
${section('Latest tech news', '', latest)}
${catSections}
<section class="sec"><div class="sec-h"><h2>Tech news by region</h2></div><ul class="chips">${REGIONS.map((r) => `<li><a href="${ctx.href(`region/${r.slug}/`)}">${esc(r.name)} <span>${stories.filter((s) => s.region === r.slug).length}</span></a></li>`).join('')}</ul></section>
<section class="sec intro"><h2>About ${esc(site.name)}</h2><p>${esc(site.description)} Right now we are tracking ${countTxt(stories)} published in the last ${site.storyMaxAgeHours || 72} hours${topics.length ? `, and the most talked-about topics are ${esc(topicNames(topics))}` : ''}.</p></section>`;
  const jsonld = [
    { '@context': 'https://schema.org', '@type': 'WebSite', name: site.name, alternateName: site.shortName, url: ctx.abs(''), description: site.description, inLanguage: site.language,
      potentialAction: { '@type': 'SearchAction', target: { '@type': 'EntryPoint', urlTemplate: ctx.abs('search/') + '?q={search_term_string}' }, 'query-input': 'required name=search_term_string' } },
    { '@context': 'https://schema.org', '@type': 'Organization', name: site.name, url: ctx.abs(''), logo: ctx.abs('icon-512.png') },
    itemListLd(ctx, `${site.name} — top tech stories`, [...top, ...latest], ''),
  ];
  await out('', page(ctx, { path: '', title: site.name, description: `${site.tagline}. ${topics.length ? `Trending now: ${topicNames(topics, 4)}.` : ''} AI, gadgets, mobile, security, startups and more from ${outlets}+ outlets worldwide.`.slice(0, 300), jsonld }, body, topics), { priority: 1.0, changefreq: 'hourly' });
}

// Category pages
for (const c of CATEGORIES) {
  const list = leaders.filter((s) => s.category === c.slug || (s.tags || []).includes(c.slug) && s.category !== c.slug && s.hot > 0.3);
  list.sort((a, b) => b.hot - a.hot);
  const pageList = list.slice(0, 60);
  const ctopics = topics.filter((t) => t.stories.some((s) => s.category === c.slug)).slice(0, 10);
  const path = `category/${c.slug}/`;
  const body = `<header class="ph-h"><h1>${esc(c.title)}</h1><p>${esc(c.blurb)}</p><p class="stat">${countTxt(list)} in the last ${site.storyMaxAgeHours || 72} hours · updated <time datetime="${now.toISOString()}">${ago(now.toISOString(), now)}</time></p>
${ctopics.length ? `<div class="sub-trend"><strong>Trending in ${esc(c.name)}:</strong>${topicChips(ctx, ctopics, 'small')}</div>` : ''}</header>
${pageList.length ? grid(ctx, pageList, { eager: true }) : '<p class="empty">No stories in this category right now — check back within the hour.</p>'}`;
  await out(path, page(ctx, {
    path, title: `${c.title} Today — Latest ${c.name} Headlines`,
    description: `${c.blurb} ${ctopics.length ? `Trending: ${topicNames(ctopics, 3)}.` : ''} Updated hourly.`.slice(0, 300),
    breadcrumbs: [[c.name, path]], jsonld: [itemListLd(ctx, c.title, pageList, path)],
  }, body, topics), { priority: 0.9 });
}

// Region pages
for (const r of REGIONS) {
  const list = leaders.filter((s) => s.region === r.slug).sort((a, b) => b.hot - a.hot).slice(0, 60);
  const path = `region/${r.slug}/`;
  const srcs = [...new Set(list.map((s) => s.source))].slice(0, 8);
  const body = `<header class="ph-h"><h1>${esc(r.title)}</h1><p>${esc(r.blurb)}</p><p class="stat">${countTxt(list)}${srcs.length ? ` including ${esc(srcs.join(', '))}` : ''}.</p></header>
${list.length ? grid(ctx, list, { eager: true }) : '<p class="empty">No stories from this region right now — check back soon.</p>'}`;
  await out(path, page(ctx, {
    path, title: `${r.title} — Latest Headlines Today`, description: `${r.blurb} Updated every hour.`,
    breadcrumbs: [[r.name, path]], jsonld: [itemListLd(ctx, r.title, list, path)],
  }, body, topics), { priority: 0.8 });
}

// Trending index + topic pages
{
  const path = 'trending/';
  const body = `<header class="ph-h"><h1>Trending Tech Topics Right Now</h1><p>The companies, products and people that the most tech outlets around the world are writing about in the last 48 hours. Rankings are recalculated every hour from ${outlets} news sources.</p></header>
${topics.length ? `<ol class="trend-list">${topics.map((t, i) => `<li><span class="rank">${i + 1}</span><div><h2><a href="${ctx.href(`topic/${t.slug}/`)}">${esc(t.name)}</a></h2><p class="stat">${t.count} stories · ${t.sourceCount} outlets</p><p><a href="${esc(t.stories[0].link)}" target="_blank" rel="noopener">${esc(t.stories[0].title)}</a> <span class="src">— ${esc(t.stories[0].source)}</span></p></div></li>`).join('')}</ol>` : '<p class="empty">Not enough overlapping coverage to call any trends yet.</p>'}`;
  await out(path, page(ctx, {
    path, title: 'Trending Tech Topics Today', description: `What's trending in technology right now${topics.length ? `: ${topicNames(topics, 6)}` : ''}. Updated every hour from ${outlets} outlets worldwide.`.slice(0, 300),
    breadcrumbs: [['Trending', path]],
    jsonld: [{ '@context': 'https://schema.org', '@type': 'ItemList', name: 'Trending tech topics', itemListElement: topics.map((t, i) => ({ '@type': 'ListItem', position: i + 1, name: t.name, url: ctx.abs(`topic/${t.slug}/`) })) }],
  }, body, topics), { priority: 0.9 });

  for (const t of topics) {
    const tp = `topic/${t.slug}/`;
    const list = t.stories.slice(0, 60);
    const cats = [...new Set(list.map((s) => s.category))].map((c) => CATEGORIES.find((x) => x.slug === c)?.name).filter(Boolean);
    const others = topics.filter((o) => o !== t).slice(0, 10);
    const first = [...list].sort((a, b) => new Date(a.published) - new Date(b.published))[0];
    const body = `<header class="ph-h"><h1>${esc(t.name)}: Latest News &amp; Updates</h1>
<p>${esc(t.name)} is trending: ${t.sourceCount} outlets including ${esc([...new Set(list.map((s) => s.source))].slice(0, 5).join(', '))} have published ${t.count} stories about it, most of them in ${esc(cats.slice(0, 3).join(', ') || 'tech')} coverage. The earliest story here appeared ${ago(first.published, now)}. Below is every headline, sorted by how much attention it is getting.</p>
<p class="stat">Updated <time datetime="${now.toISOString()}">${ago(now.toISOString(), now)}</time></p></header>
${grid(ctx, list, { eager: true })}
${others.length ? `<section class="sec"><div class="sec-h"><h2>More trending topics</h2></div>${topicChips(ctx, others)}</section>` : ''}`;
    await out(tp, page(ctx, {
      path: tp, title: `${t.name} News Today — Latest ${t.name} Headlines`,
      description: `Latest ${t.name} news: ${list[0].title}. ${t.count} stories from ${t.sourceCount} outlets, updated hourly.`.slice(0, 300),
      image: list.find((s) => s.image)?.image,
      breadcrumbs: [['Trending', 'trending/'], [t.name, tp]], jsonld: [itemListLd(ctx, `${t.name} news`, list, tp)],
    }, body, topics), { priority: 0.7 });
  }
}

// Sources
{
  const path = 'sources/';
  const body = `<header class="ph-h"><h1>Our News Sources</h1><p>${esc(site.name)} reads the public RSS and Atom feeds of these publishers every hour. Each headline links straight to the original article.</p></header>
<table class="src-table"><thead><tr><th>Publisher</th><th>Region</th><th>Stories now</th><th>Status</th></tr></thead><tbody>
${feedStatus.map((f) => `<tr><td><a href="${esc(f.site)}" target="_blank" rel="noopener">${esc(f.name)}</a></td><td>${esc(REGIONS.find((r) => r.slug === f.region)?.name || f.region)}</td><td>${stories.filter((s) => s.feed === f.name).length}</td><td>${f.ok ? '✓' : '⚠ temporarily unavailable'}</td></tr>`).join('')}
</tbody></table>`;
  await out(path, page(ctx, { path, title: 'Sources', description: `The ${feeds.length} worldwide technology publishers whose headlines ${site.name} tracks.`, breadcrumbs: [['Sources', path]] }, body, topics), { priority: 0.3, changefreq: 'daily' });
}

// Static text pages
const staticPages = [
  ['about/', 'About', `About ${site.name}: how we gather worldwide tech news and detect trending topics.`, `<header class="ph-h"><h1>About ${esc(site.name)}</h1></header><div class="prose">
<p>${esc(site.description)}</p>
<h2>How it works</h2>
<p>Every hour our robot reads the public feeds of <a href="${ctx.href('sources/')}">${feeds.length} technology publishers</a> from North America, Europe, India, Asia, Africa and Oceania. Stories are sorted into categories such as <a href="${ctx.href('category/ai/')}">AI</a>, <a href="${ctx.href('category/security/')}">cybersecurity</a> and <a href="${ctx.href('category/mobile/')}">mobile</a>, and reports of the same event from different outlets are grouped together.</p>
<h2>How trending topics are chosen</h2>
<p>A topic is <a href="${ctx.href('trending/')}">trending</a> when at least three different outlets mention it in their headlines in the last 48 hours. Newer stories and stories covered by more outlets count for more, so the list changes through the day.</p>
<h2>Copyright</h2>
<p>We only show headlines, short excerpts and thumbnails as provided in publishers' feeds, and every story links to the original article. All trademarks and content belong to their owners. Publishers who would like to be removed can open an issue in this site's repository.</p></div>`],
  ['privacy/', 'Privacy Policy', `${site.name} privacy policy.`, `<header class="ph-h"><h1>Privacy Policy</h1></header><div class="prose">
<p>${esc(site.name)} is a static website. We do not use cookies, accounts, or analytics trackers, and we do not collect personal data.</p>
<p>Thumbnail images are loaded directly from the publishers' servers, which may see your IP address, as with any website. When you click a headline you leave this site and the publisher's own privacy policy applies.</p>
<p>The site is hosted on GitHub Pages; see GitHub's privacy statement for the data their servers process.</p></div>`],
];
for (const [p, title, desc, body] of staticPages) {
  await out(p, page(ctx, { path: p, title, description: desc, breadcrumbs: [[title, p]] }, body, topics), { priority: 0.2, changefreq: 'monthly' });
}

// Search (client-side; not indexed)
await out('search/', page(ctx, { path: 'search/', title: 'Search tech news', description: `Search the latest tech headlines on ${site.name}.`, noindex: true, breadcrumbs: [['Search', 'search/']] },
  `<header class="ph-h"><h1>Search tech news</h1><form class="search" role="search" onsubmit="return false"><label class="vh" for="q">Search</label><input id="q" name="q" type="search" placeholder="Try “OpenAI”, “iPhone”, “ransomware”…" autocomplete="off" autofocus></form></header><div id="results" class="grid"></div><p id="noresults" class="empty" hidden>No matching stories in the last ${site.storyMaxAgeHours || 72} hours.</p>`, topics), { index: false });

// 404
await out('404.html', page(ctx, { path: '404.html', title: 'Page not found', description: 'This page does not exist or the topic is no longer trending.', noindex: true },
  `<header class="ph-h"><h1>Page not found</h1><p>This page may have been a trending topic that has cooled down. Here's what's hot right now:</p></header>${topicChips(ctx, topics.slice(0, 12))}${grid(ctx, leaders.slice(0, 8))}`, topics), { index: false });

// ---------- 5. Machine-readable outputs ----------
const pub = (s) => ({ id: s.id, title: s.title, link: s.link, excerpt: s.excerpt, image: s.image, source: s.source, sourceSite: s.sourceSite, feed: s.feed, region: s.region, feedCategory: s.feedCategory, category: s.category, author: s.author, comments: s.comments, points: s.points, published: s.published, weight: s.weight });
await mkdir(join(DIST, 'api'), { recursive: true });
await writeFile(join(DIST, 'api/stories.json'), JSON.stringify({ generated: now.toISOString(), stories: stories.map(pub) }));
await writeFile(join(DIST, 'api/meta.json'), JSON.stringify({ generated: now.toISOString(), stories: stories.length, topics: topics.map((t) => ({ name: t.name, slug: t.slug, count: t.count })) }));

const xmlEsc = (s = '') => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
await writeFile(join(DIST, 'feed.xml'), `<?xml version="1.0" encoding="UTF-8"?>
<rss version="2.0" xmlns:atom="http://www.w3.org/2005/Atom">
<channel>
<title>${xmlEsc(site.name)}</title>
<link>${xmlEsc(ctx.abs(''))}</link>
<atom:link href="${xmlEsc(ctx.abs('feed.xml'))}" rel="self" type="application/rss+xml"/>
<description>${xmlEsc(site.tagline)}</description>
<language>${xmlEsc(site.language)}</language>
<lastBuildDate>${now.toUTCString()}</lastBuildDate>
<ttl>60</ttl>
${leaders.slice(0, 50).map((s) => `<item><title>${xmlEsc(s.title)}</title><link>${xmlEsc(s.link)}</link><guid isPermaLink="false">${s.id}</guid><pubDate>${new Date(s.published).toUTCString()}</pubDate><source url="${xmlEsc(s.sourceSite || s.link)}">${xmlEsc(s.source)}</source><category>${xmlEsc(CATEGORIES.find((c) => c.slug === s.category)?.name || '')}</category>${s.excerpt ? `<description>${xmlEsc(s.excerpt)}</description>` : ''}</item>`).join('\n')}
</channel>
</rss>
`);

await writeFile(join(DIST, 'sitemap.xml'), `<?xml version="1.0" encoding="UTF-8"?>
<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
${sitemap.map((u) => `<url><loc>${xmlEsc(u.loc)}</loc><lastmod>${now.toISOString()}</lastmod><changefreq>${u.changefreq}</changefreq><priority>${u.priority.toFixed(1)}</priority></url>`).join('\n')}
</urlset>
`);

await writeFile(join(DIST, 'robots.txt'), `User-agent: *
Allow: /
Disallow: ${ctx.href('search/')}

Sitemap: ${ctx.abs('sitemap.xml')}
`);

await writeFile(join(DIST, 'manifest.webmanifest'), JSON.stringify({
  name: site.name, short_name: site.shortName, description: site.tagline, start_url: ctx.href(''), scope: ctx.href(''),
  display: 'standalone', background_color: '#ffffff', theme_color: site.themeColor,
  icons: [{ src: ctx.href('icon-192.png'), sizes: '192x192', type: 'image/png' }, { src: ctx.href('icon-512.png'), sizes: '512x512', type: 'image/png' }, { src: ctx.href('favicon.svg'), sizes: 'any', type: 'image/svg+xml' }],
}, null, 2));

if (process.env.CNAME) await writeFile(join(DIST, 'CNAME'), process.env.CNAME.trim() + '\n');
await writeFile(join(DIST, '.nojekyll'), '');

log(`wrote ${sitemap.length} indexable pages + ${topics.length} topics to dist/ for ${site.url}`);
const failed = feedStatus.filter((f) => !f.ok).length;
if (failed) log(`${failed}/${feeds.length} feeds failed this run (their older stories were kept).`);
