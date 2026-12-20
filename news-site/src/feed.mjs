// Fetching and parsing RSS 2.0 / Atom feeds without dependencies.
import { createHash } from 'node:crypto';

const UA = 'Mozilla/5.0 (compatible; TechPulseBot/1.0; +https://github.com/)';

const NAMED = {
  amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", nbsp: ' ', ndash: '–', mdash: '—',
  lsquo: '‘', rsquo: '’', ldquo: '“', rdquo: '”', hellip: '…', bull: '•', middot: '·',
  copy: '©', reg: '®', trade: '™', euro: '€', pound: '£', yen: '¥', times: '×', laquo: '«', raquo: '»',
  eacute: 'é', egrave: 'è', aacute: 'á', agrave: 'à', oacute: 'ó', uacute: 'ú', iacute: 'í',
  ntilde: 'ñ', ccedil: 'ç', uuml: 'ü', ouml: 'ö', auml: 'ä', szlig: 'ß', deg: '°', zwj: '', zwnj: '', shy: '',
};

export function decodeEntities(s = '') {
  return s.replace(/&(#x[0-9a-f]+|#\d+|[a-z]+\d*);/gi, (m, e) => {
    if (e[0] === '#') {
      const code = e[1] === 'x' || e[1] === 'X' ? parseInt(e.slice(2), 16) : parseInt(e.slice(1), 10);
      try { return String.fromCodePoint(code); } catch { return ''; }
    }
    const v = NAMED[e.toLowerCase()];
    return v === undefined ? m : v;
  });
}

const unCdata = (s) => s.replace(/<!\[CDATA\[([\s\S]*?)\]\]>/g, '$1');

export function stripHtml(html = '') {
  return decodeEntities(
    html
      .replace(/<(script|style|figure|figcaption)[\s\S]*?<\/\1>/gi, ' ')
      .replace(/<br\s*\/?>|<\/p>|<\/li>/gi, ' ')
      .replace(/<[^>]+>/g, ' ')
  ).replace(/\s+/g, ' ').trim();
}

function escRe(s) { return s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'); }

/** Inner text of the first <name>…</name> in block (CDATA unwrapped, raw HTML kept). */
function tag(block, name) {
  const re = new RegExp(`<${escRe(name)}(?:\\s[^>]*)?>([\\s\\S]*?)</${escRe(name)}>`, 'i');
  const m = block.match(re);
  return m ? unCdata(m[1]).trim() : '';
}

/** Attributes of every <name …> open tag in block. */
function tagAttrs(block, name) {
  const re = new RegExp(`<${escRe(name)}(\\s[^>]*?)?\\/?>`, 'gi');
  const out = [];
  for (const m of block.matchAll(re)) {
    const attrs = {};
    for (const a of (m[1] || '').matchAll(/([\w:-]+)\s*=\s*("([^"]*)"|'([^']*)')/g)) {
      attrs[a[1].toLowerCase()] = decodeEntities(a[3] ?? a[4] ?? '');
    }
    out.push(attrs);
  }
  return out;
}

function firstImage(...htmls) {
  for (const h of htmls) {
    if (!h) continue;
    const m = decodeEntities(h).match(/<img[^>]+src\s*=\s*["']([^"']+)["']/i);
    if (m && !/feeds\.feedburner|pixel|tracking|1x1|gravatar|emoji/i.test(m[1])) return m[1];
  }
  return '';
}

function cleanUrl(u = '') {
  u = decodeEntities(u.trim());
  if (!/^https?:\/\//i.test(u)) return '';
  try {
    const url = new URL(u);
    for (const p of [...url.searchParams.keys()]) {
      if (/^(utm_|mc_|fbclid|gclid|ref$|cmpid|source$|ncid)/i.test(p)) url.searchParams.delete(p);
    }
    return url.toString();
  } catch { return ''; }
}

function parseDate(s) {
  if (!s) return null;
  const d = new Date(s.trim());
  return Number.isNaN(d.getTime()) ? null : d;
}

export function storyId(link, title) {
  return createHash('sha1').update((link || '') + '|' + (title || '').toLowerCase()).digest('hex').slice(0, 12);
}

export function parseFeed(xml, feed) {
  xml = xml.replace(/<!--[\s\S]*?-->/g, '');
  const isAtom = /<feed[\s>]/i.test(xml) && !/<rss[\s>]/i.test(xml);
  const blocks = [...xml.matchAll(isAtom ? /<entry[\s>][\s\S]*?<\/entry>/gi : /<item[\s>][\s\S]*?<\/item>/gi)].map((m) => m[0]);
  const items = [];
  for (const b of blocks.slice(0, feed.limit || 30)) {
    let title = stripHtml(tag(b, 'title'));
    let link = '';
    if (isAtom) {
      const links = tagAttrs(b, 'link');
      link = (links.find((l) => !l.rel || l.rel === 'alternate') || links[0] || {}).href || '';
    } else {
      link = stripHtml(tag(b, 'link')) || tag(b, 'guid');
    }
    link = cleanUrl(link);
    if (!title || !link) continue;

    const descHtml = tag(b, 'description') || tag(b, 'summary') || tag(b, 'media:description');
    const contentHtml = tag(b, 'content:encoded') || tag(b, 'content');
    let excerpt = stripHtml(descHtml || contentHtml);

    let source = feed.name;
    let sourceSite = feed.site;
    if (feed.aggregator) {
      // Google News: "Headline - Publisher" with <source url="…">Publisher</source>
      const src = stripHtml(tag(b, 'source'));
      const srcAttr = tagAttrs(b, 'source')[0] || {};
      if (src) {
        source = src;
        sourceSite = srcAttr.url || sourceSite;
        const cut = title.lastIndexOf(' - ');
        if (cut > 0 && title.slice(cut + 3).toLowerCase().includes(src.toLowerCase().slice(0, 8))) title = title.slice(0, cut).trim();
      }
      excerpt = ''; // Google News descriptions are just link lists
    }

    let comments = '';
    let points = 0;
    if (/hnrss/.test(feed.url)) {
      comments = cleanUrl(tag(b, 'comments'));
      const pm = excerpt.match(/Points:\s*(\d+)/i);
      points = pm ? Number(pm[1]) : 0;
      excerpt = '';
    }

    excerpt = excerpt
      .replace(/\b(The post|The article) .{0,160}? (appeared first on|was originally published) .*$/i, '')
      .replace(/\s*(Continue reading|Read more|Read full article|\[…\]|\[\.\.\.\])[\s\S]*$/i, '')
      .trim();
    if (excerpt.toLowerCase().startsWith(title.toLowerCase())) excerpt = excerpt.slice(title.length).trim();
    if (excerpt.length > 260) excerpt = excerpt.slice(0, 257).replace(/\s+\S*$/, '') + '…';

    const media = [
      ...tagAttrs(b, 'media:content'), ...tagAttrs(b, 'media:thumbnail'), ...tagAttrs(b, 'enclosure'),
    ].filter((a) => a.url && (!a.type || /^image/.test(a.type)) && (!a.medium || a.medium === 'image'));
    media.sort((a, c) => (Number(c.width) || 0) - (Number(a.width) || 0));
    let image = cleanUrl((media[0] || {}).url || '') || cleanUrl(firstImage(contentHtml, descHtml));

    const date = parseDate(tag(b, 'pubDate') || tag(b, 'published') || tag(b, 'updated') || tag(b, 'dc:date'));
    const author = stripHtml(tag(b, 'dc:creator') || tag(tag(b, 'author'), 'name') || '');

    items.push({
      id: storyId(link, title),
      title,
      link,
      excerpt,
      image,
      source,
      sourceSite,
      feed: feed.name,
      region: feed.region,
      feedCategory: feed.category || '',
      author: author.length < 80 ? author : '',
      comments,
      points,
      published: date ? date.toISOString() : null,
      weight: feed.weight || 1,
    });
  }
  return items;
}

export async function fetchFeed(feed, timeoutMs = 20000) {
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), timeoutMs);
  try {
    const res = await fetch(feed.url, {
      signal: ctrl.signal,
      redirect: 'follow',
      headers: { 'User-Agent': UA, Accept: 'application/rss+xml, application/atom+xml, application/xml, text/xml, */*' },
    });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const text = await res.text();
    if (text.length > 6_000_000) throw new Error('feed too large');
    const items = parseFeed(text, feed);
    if (!items.length) throw new Error(/<html/i.test(text.slice(0, 500)) ? 'got an HTML page, not a feed' : 'no items');
    return items;
  } finally {
    clearTimeout(timer);
  }
}
