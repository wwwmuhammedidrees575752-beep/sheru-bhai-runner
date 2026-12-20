# TechPulse World: self-updating tech news site

A fast, static, SEO-optimised website with **worldwide technology news and trending topics**.
It rebuilds itself **every hour** on GitHub Actions and publishes to GitHub Pages for free. There is no server,
no database and no npm dependencies (only Node 20+).

## What it does

- Reads about 30 RSS/Atom feeds from North America, Europe, India, Asia, Africa and Oceania (`feeds.json`).
- Sorts stories into 11 categories: AI, Cybersecurity, Mobile, Gadgets, Startups & Business, Software & Dev,
  Science & Space, EVs & Mobility, Gaming, Crypto & Fintech, and Policy & Society.
- Groups the same story from different outlets ("Also covered by 3 more outlets") and ranks by freshness + coverage.
- Detects **trending topics** (names covered by 3+ outlets in 48h) and gives each one its own page.
- Keeps stories from the previous deploy (72h window), so a feed that is briefly down doesn't empty the site.
- In the browser: live "x min ago" times, a "New stories available" banner when a newer build is out, and search.

## SEO included

Unique `<title>` and meta description per page · canonical URLs · Open Graph + Twitter cards (with a share image) ·
JSON-LD (`WebSite`, `Organization`, `CollectionPage` + `ItemList` of `NewsArticle`, `BreadcrumbList`) ·
`sitemap.xml` with hourly `lastmod` · `robots.txt` · RSS feed (`feed.xml`) · web manifest + icons · semantic HTML,
breadcrumbs, internal links between categories, regions and topics · `noindex` on search/404 ·
no render-blocking JS, tiny CSS, lazy-loaded images, dark mode, and accessible markup.
Search Console / Bing verification tags come from repo variables (see below).

## Go live (one time)

1. Merge this into your default branch (`main`). GitHub only runs **scheduled** workflows from the default branch.
2. Repo **Settings > Pages > Source: GitHub Actions**.
3. **Actions > News site > Run workflow** for the first deploy. After that it runs every hour by itself.
4. Your site: `https://<user>.github.io/<repo>/`.

Optional, under **Settings > Secrets and variables > Actions > Variables**:

| Variable | Example | Purpose |
|---|---|---|
| `SITE_URL` | `https://technews.example.com/` | Public URL used for canonicals and the sitemap |
| `CNAME` | `technews.example.com` | Custom domain (also set it in Settings > Pages) |
| `GOOGLE_SITE_VERIFICATION` | `abc123…` | Google Search Console meta-tag value |
| `BING_SITE_VERIFICATION` | `XYZ…` | Bing Webmaster meta-tag value |

Then submit `https://your-site/sitemap.xml` in Google Search Console and Bing Webmaster Tools.

> **Tip:** use a custom domain (or a repo named `<user>.github.io`). Crawlers only read `robots.txt` at the
> root of a domain, and a dedicated domain ranks better than a sub-folder.

## Run locally

```bash
cd news-site
npm run dev            # build + preview at http://localhost:8080/
```

## Customise

- `site.config.json`: name, tagline, description, colours, how many hours of news to keep.
- `feeds.json`: add or remove sources (`region`, `weight`, optional `category`, `limit`, `techOnly`).
- `src/analyze.mjs`: category keywords and trending rules. `src/templates.mjs`: HTML. `src/assets/`: CSS/JS.

## Notes

- Only headlines, short excerpts and thumbnails from public feeds are shown, and every story links to the publisher.
- GitHub disables scheduled workflows after 60 days with no repository activity. If that happens, re-enable the workflow on the Actions tab, or push any commit.
