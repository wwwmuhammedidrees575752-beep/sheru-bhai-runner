// Categorisation, story clustering, hotness scoring and trending-topic detection.

export const CATEGORIES = [
  { slug: 'ai', name: 'AI', title: 'Artificial Intelligence News',
    blurb: 'The latest on artificial intelligence: generative AI, large language models, chatbots, AI chips, research breakthroughs and AI regulation.',
    re: /\b(a\.?i\.?|artificial intelligence|machine learning|deep learning|neural|llms?|gpt[-\s]?\d*|chatgpt|openai|anthropic|claude|gemini|copilot|deepmind|mistral|llama|grok|xai|perplexity|generative|genai|chatbots?|agents?|agentic|superintelligence|agi|hugging ?face|diffusion|deepseek|qwen|sora|midjourney)\b/i },
  { slug: 'security', name: 'Cybersecurity', title: 'Cybersecurity News',
    blurb: 'Breaking cybersecurity news: data breaches, ransomware, vulnerabilities, zero-days, hacking groups, privacy and online safety.',
    re: /\b(hack(?:ers?|ed|ing)?|breach(?:es|ed)?|ransomware|malware|vulnerabilit(?:y|ies)|zero[- ]day|exploits?|phishing|cyber\w*|spyware|botnet|ddos|cve-\d+|data leak|leaked|patch(?:es|ed)?|backdoor|infostealer|scam(?:s|mers)?|fraud|encryption|passwords?|privacy)\b/i },
  { slug: 'mobile', name: 'Mobile', title: 'Smartphone & Mobile News',
    blurb: 'Smartphone and mobile news: iPhone, Android, Samsung Galaxy, Pixel, OnePlus, Xiaomi, iOS updates, apps and mobile networks.',
    re: /\b(iphone|ipad|ios\s?\d*|android|smartphones?|phones?|galaxy|pixel|oneplus|xiaomi|redmi|oppo|vivo|realme|motorola|nothing phone|huawei|honor|5g|6g|apps?|app store|play store|whatsapp|telegram|carrier|jio|airtel|t-mobile|verizon)\b/i },
  { slug: 'gadgets', name: 'Gadgets', title: 'Gadgets, Laptops & Consumer Tech',
    blurb: 'Gadget news and launches: laptops, PCs, wearables, smart home, TVs, headphones, cameras, chips and consumer electronics.',
    re: /\b(laptops?|macbook|pcs?|chromebook|tablets?|wearables?|smartwatch(?:es)?|apple watch|earbuds|airpods|headphones|tvs?|oled|monitors?|cameras?|drones?|smart home|alexa|echo|vision pro|vr|ar|headsets?|quest|chips?|processors?|cpus?|gpus?|nvidia|amd|intel|qualcomm|snapdragon|arm|m\d (?:pro|max|chip)|ssd|gadgets?|kindle|e-readers?|robot vacuum|deals?)\b/i },
  { slug: 'startups', name: 'Startups & Business', title: 'Startup, Funding & Big Tech Business News',
    blurb: 'Startup funding rounds, IPOs, acquisitions, layoffs, earnings and the business of Big Tech around the world.',
    re: /\b(startups?|funding|raises?|raised|series [a-f]|seed round|venture|vcs?|valuation|unicorn|ipo|acquisitions?|acquires?|acquired|merger|layoffs?|lays off|earnings|revenue|profits?|shares|stocks?|investors?|ceo|founders?|billion|market cap|antitrust|deal)\b/i },
  { slug: 'software', name: 'Software & Dev', title: 'Software, Cloud & Developer News',
    blurb: 'News for developers and IT: programming languages, open source, cloud, Windows, Linux, macOS, browsers, databases and DevOps.',
    re: /\b(software|open[- ]source|github|gitlab|linux|windows|macos|microsoft 365|browsers?|chrome|firefox|safari|edge|rust|python|javascript|typescript|java|golang|kotlin|swift|programming|developers?|devops|kubernetes|docker|cloud|aws|azure|google cloud|databases?|postgres|sql|api|sdk|compiler|framework|ubuntu|kernel|outage)\b/i },
  { slug: 'science', name: 'Science & Space', title: 'Science, Space & Future Tech News',
    blurb: 'Science and space technology: NASA, SpaceX, rockets, satellites, quantum computing, climate tech, energy, batteries and biotech.',
    re: /\b(space|nasa|spacex|starship|rockets?|satellites?|starlink|orbit|moon|lunar|mars|asteroid|telescope|astronom\w*|quantum|physics|scientists?|research(?:ers)?|study|climate|carbon|solar|batter(?:y|ies)|nuclear|fusion|energy|biotech|genetic|crispr|medical|health|brain)\b/i },
  { slug: 'transport', name: 'EVs & Mobility', title: 'Electric Vehicles & Mobility News',
    blurb: 'Electric vehicles, self-driving cars, robotaxis, e-bikes, aviation and transport technology from Tesla, BYD, Waymo and more.',
    re: /\b(evs?|electric vehicles?|electric cars?|tesla|byd|rivian|lucid|waymo|robotaxis?|self-driving|autonomous|cruise|uber|lyft|e-?bikes?|scooters?|charging|cars?|automakers?|vehicles?|aviation|airlines?|flying taxi|evtol)\b/i },
  { slug: 'gaming', name: 'Gaming', title: 'Video Game & Gaming Tech News',
    blurb: 'Gaming news: PlayStation, Xbox, Nintendo Switch, PC gaming, Steam, esports and game industry business.',
    re: /\b(gam(?:e|es|ing|er|ers)|playstation|ps5|ps6|xbox|nintendo|switch 2|steam|valve|epic games|esports?|fortnite|minecraft|roblox|gta|call of duty|ubisoft|ea sports|activision|twitch|console)\b/i },
  { slug: 'crypto', name: 'Crypto & Fintech', title: 'Crypto, Blockchain & Fintech News',
    blurb: 'Cryptocurrency, blockchain and fintech news: Bitcoin, Ethereum, stablecoins, digital payments, UPI, banking apps and regulation.',
    re: /\b(crypto\w*|bitcoin|btc|ethereum|eth|blockchain|stablecoins?|tokens?|nfts?|web3|defi|binance|coinbase|fintech|payments?|upi|paypal|stripe|neobank|digital wallet|cbdc)\b/i },
  { slug: 'policy', name: 'Policy & Society', title: 'Tech Policy, Regulation & Society',
    blurb: 'How technology meets government and society: regulation, lawsuits, the EU DMA, antitrust, censorship, social media and digital rights.',
    re: /\b(regulat\w*|law(?:s|suit|suits|makers)?|court|judge|sued|sues|ban(?:s|ned)?|government|congress|senate|parliament|eu|european commission|dma|dsa|gdpr|ftc|doj|fcc|ofcom|antitrust|tariffs?|sanctions|export controls?|elections?|misinformation|censorship|social media|tiktok|meta|facebook|instagram|x\.com|twitter|youtube|child safety|online safety)\b/i },
];

export const REGIONS = [
  { slug: 'global', name: 'Global', title: 'Global Tech News', blurb: 'Technology stories from global and international outlets covering the whole world.' },
  { slug: 'north-america', name: 'North America', title: 'US & North America Tech News', blurb: 'Tech news from the United States and Canada: Silicon Valley, Big Tech, startups and policy.' },
  { slug: 'europe', name: 'Europe', title: 'UK & Europe Tech News', blurb: 'Tech news from the UK and Europe: startups, EU regulation, telecoms and innovation.' },
  { slug: 'india', name: 'India', title: 'India Tech News', blurb: 'Tech news from India: smartphones, startups, UPI and fintech, telecom and government tech policy.' },
  { slug: 'asia', name: 'Asia', title: 'Asia Tech News', blurb: 'Tech news from China, Japan, Southeast Asia and the rest of Asia: chips, startups, gadgets and policy.' },
  { slug: 'africa', name: 'Africa', title: 'Africa Tech News', blurb: 'Tech news from across Africa: startups, fintech, mobile money, telecoms and funding.' },
  { slug: 'oceania', name: 'Oceania', title: 'Australia & New Zealand Tech News', blurb: 'Tech news from Australia and New Zealand: IT, government, security and business technology.' },
];

const STOP = new Set(`a about above after again against all also am an and any are as at be because been before being below between both but by can could did do does doing down during each few for from further had has have having he her here hers herself him himself his how i if in into is it its itself just me more most my myself no nor not now of off on once only or other our ours out over own same she should so some such than that the their theirs them then there these they this those through to too under until up very was we were what when where which while who whom why will with would you your yours
new news now get gets got getting make makes made say says said report reports reportedly could would might may will just first last next one two three four five six seven eight nine ten year years day days week weeks month months today yesterday tomorrow time times people world way ways thing things here heres what whats why how its it's you're dont don't can't wont won't isn't
best top big biggest more most less vs via amid after before over under against still yet back off out up down set sets use uses using used want wants need needs take takes look looks looking see sees seen come comes going go goes know find finds found show shows shown launch launches launched launching release releases released announce announces announced update updates updated updating review reviews hands test tests tested deal deals sale sale price prices pricing buy buying sell selling free cheap off save saving savings
latest early late live breaking exclusive official officially report watch read here's lets let's really actually could finally soon now available coming arrives arriving expected plans plan planning tries trying try help helps helped start starts starting started end ends ending own like likes many much every company companies firm firms users user tech technology technologies says said told tells
inc ltd co corp us uk ceo boss chief head new-look million billion trillion percent per cent former major key good bad better worse high low full long short small large biggest largest smallest one's best-selling everything anything something nothing nobody everyone someone
january february march april may june july august september october november december monday tuesday wednesday thursday friday saturday sunday 2024 2025 2026 2027 
gets get got make made says said report could would should will new news first latest top best`.split(/\s+/));

const GENERIC = new Set(['app', 'apps', 'phone', 'phones', 'data', 'feature', 'features', 'model', 'models', 'service', 'services', 'platform', 'system', 'device', 'devices', 'video', 'videos', 'online', 'internet', 'digital', 'software', 'hardware', 'support', 'version', 'market', 'business', 'industry', 'government', 'security', 'privacy', 'research', 'study', 'team', 'game', 'games', 'tool', 'tools', 'chip', 'chips', 'smartphone', 'smartphones', 'laptop', 'laptops', 'review', 'company', 'startup', 'startups', 'funding', 'deal', 'deals', 'sale', 'state', 'states', 'country', 'city', 'users', 'customers', 'workers', 'jobs', 'job', 'money', 'cost', 'costs', 'power', 'way', 'part', 'home', 'work', 'life', 'future', 'plan', 'case', 'issue', 'issues', 'problem', 'problems', 'change', 'changes', 'rules', 'law', 'court', 'show', 'series', 'edition', 'pro', 'max', 'plus', 'ultra', 'mini', 'lite', 'gen', 'news', 'tech', 'technology', 'artificial', 'intelligence', 'cars', 'car', 'week', 'weekend', 'night', 'morning', 'percent', 'record', 'growth', 'launch', 'launches', 'access', 'experts', 'report', 'warns', 'warning', 'claims', 'calls', 'call', 'move', 'moves', 'wins', 'win', 'hit', 'hits', 'cut', 'cuts', 'raise', 'raises', 'boost', 'push', 'pushes', 'faces', 'face', 'gives', 'give', 'adds', 'add', 'brings', 'bring', 'making', 'turns', 'turn', 'keeps', 'keep', 'lets', 'world\'s', 'global', 'light', 'fun', 'play', 'search', 'store', 'messages', 'air', 'camera', 'code', 'duo', 'wallet', 'gadgets', 'watch', 'smart', 'vision', 'agent', 'agents', 'chatbot', 'chatbots', 'robot', 'robots', 'music', 'photos', 'maps', 'mail', 'display', 'screen', 'design', 'beta', 'preview', 'event', 'sales', 'scam', 'scams', 'hack', 'breach', 'ban', 'bill', 'act', 'policy', 'rule', 'christmas', 'holiday', 'holidays', 'gift', 'gifts', 'local', 'national', 'international', 'online', 'social', 'media']);

// Well-known names that are safe to trend even when only seen in Title Case headlines.
const KNOWN = new Set('apple google microsoft amazon meta nvidia openai anthropic tesla samsung intel amd qualcomm huawei xiaomi oneplus netflix spotify uber tiktok youtube instagram whatsapp facebook twitter bluesky threads reddit discord telegram signal android iphone ipad macbook windows linux chrome firefox gemini claude chatgpt copilot grok deepseek mistral perplexity spacex starlink starship nasa playstation xbox nintendo steam valve epic roblox fortnite minecraft bitcoin ethereum binance coinbase stripe paypal byd waymo rivian tsmc asml arm sony lg dell lenovo asus acer garmin fitbit pixel galaxy siri alexa broadcom oracle salesforce ibm cisco adobe shopify zoom slack github cloudflare crowdstrike palantir alibaba tencent baidu bytedance jio airtel infosys tcs wipro flipkart paytm zomato swiggy'.split(' '));

const ACRONYM_OK = /^(ai|eu|us|uk|5g|6g|ev|evs|vr|ar|xr|ios|gpu|cpu|ipo|ftc|doj|fcc|nasa|byd|amd|arm|aws|tsmc|asml|sec|upi|ibm|hp|lg|tcl|dji|x)$/;

function tokens(title) {
  return title
    .replace(/[’‘]/g, "'")
    .replace(/['’]s\b/g, '')
    .split(/[^\p{L}\p{N}+#.\-']+/u)
    .map((t) => t.replace(/^[.\-']+|[.\-']+$/g, ''))
    .filter(Boolean);
}

function isStop(w) { return STOP.has(w) || /^\d+$/.test(w) || (w.length < 3 && !ACRONYM_OK.test(w)); }

/** Significant lower-cased keywords of a title (for clustering). */
export function keywords(title) {
  return new Set(tokens(title).map((t) => t.toLowerCase()).filter((w) => !isStop(w) && !GENERIC.has(w)));
}

export function categorize(story) {
  const text = `${story.title} ${story.title} ${story.excerpt}`;
  let best = null;
  let bestScore = 0;
  const tags = [];
  for (const c of CATEGORIES) {
    const m = text.match(new RegExp(c.re.source, 'gi'));
    let score = m ? m.length : 0;
    if (story.feedCategory === c.slug) score += 1.5;
    if (score > 0) tags.push(c.slug);
    if (score > bestScore) { bestScore = score; best = c.slug; }
  }
  return { category: best || story.feedCategory || 'software', tags };
}

const HOUR = 3600e3;

export function recency(published, now) {
  const age = Math.max(0, (now - new Date(published).getTime()) / HOUR);
  return Math.pow(0.5, age / 10); // half-life of 10h
}

/** Group near-duplicate stories from different outlets. Mutates stories with cluster info. */
export function cluster(stories) {
  const kws = stories.map((s) => keywords(s.title));
  const parent = stories.map((_, i) => i);
  const find = (i) => (parent[i] === i ? i : (parent[i] = find(parent[i])));
  const index = new Map();
  kws.forEach((set, i) => set.forEach((w) => { if (!index.has(w)) index.set(w, []); index.get(w).push(i); }));
  for (let i = 0; i < stories.length; i++) {
    const cand = new Map();
    for (const w of kws[i]) for (const j of index.get(w)) if (j > i) cand.set(j, (cand.get(j) || 0) + 1);
    for (const [j, shared] of cand) {
      if (shared < 2) continue;
      const a = kws[i]; const b = kws[j];
      const jac = shared / (a.size + b.size - shared);
      const dt = Math.abs(new Date(stories[i].published) - new Date(stories[j].published)) / HOUR;
      if (jac >= 0.34 && dt < 48 && stories[i].source !== stories[j].source) parent[find(i)] = find(j);
    }
  }
  const groups = new Map();
  stories.forEach((s, i) => { const r = find(i); if (!groups.has(r)) groups.set(r, []); groups.get(r).push(s); });
  return [...groups.values()];
}

export function score(stories, now) {
  const groups = cluster(stories);
  for (const g of groups) {
    const sources = new Set(g.map((s) => s.source));
    for (const s of g) {
      const hn = s.points ? Math.min(0.6, Math.log10(1 + s.points) / 5) : 0;
      s.coverage = sources.size;
      s.hot = recency(s.published, now) * s.weight * (1 + 0.55 * (sources.size - 1) + hn) * (s.image ? 1.15 : 1);
      s.related = g.filter((o) => o !== s && o.source !== s.source)
        .sort((a, b) => b.weight - a.weight).slice(0, 4)
        .map((o) => ({ title: o.title, link: o.link, source: o.source }));
    }
  }
  // Keep only the best representative of each cluster in "top" lists.
  const leaders = new Set(groups.map((g) => g.reduce((a, b) => (b.hot > a.hot ? b : a)).id));
  for (const s of stories) s.leader = leaders.has(s.id);
  return stories;
}

export function slugify(s) {
  return s.toLowerCase().normalize('NFKD').replace(/[\u0300-\u036f]/g, '')
    .replace(/\+/g, '-plus').replace(/#/g, '-sharp')
    .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 60) || 'topic';
}

/** True when a headline is written in Title Case (so capital letters carry no meaning). */
function isTitleCase(toks) {
  const words = toks.slice(1).filter((t) => t.length > 3 && /^\p{L}/u.test(t));
  if (words.length < 3) return true;
  return words.filter((t) => /^\p{Lu}/u.test(t)).length / words.length > 0.6;
}

// Looks like a name or product even in Title Case: OpenAI, iPhone, GPT-5, TSMC, Pixel 10.
const NAMEY = /^(?:\p{Ll}+\p{Lu}|\p{Lu}{2,}|\p{Lu}\p{Ll}+\p{Lu})|\p{N}/u;

/** Detect trending topics: names/phrases covered by many distinct outlets recently. */
export function trending(stories, now, { minSources = 3, limit = 24 } = {}) {
  const terms = new Map(); // key -> {sources:Map(source->weight), forms:Map, cap, lower, ids:Set, namey}
  const recent = stories.filter((s) => now - new Date(s.published) < 48 * HOUR);
  for (const s of recent) {
    const toks = tokens(s.title);
    const tc = isTitleCase(toks);
    const w = recency(s.published, now) * s.weight;
    const seen = new Set();
    const add = (key, form, capInfo, namey) => {
      if (seen.has(key)) return;
      seen.add(key);
      let t = terms.get(key);
      if (!t) terms.set(key, (t = { key, sources: new Map(), forms: new Map(), cap: 0, lower: 0, ids: new Set(), namey: 0 }));
      t.sources.set(s.source, Math.max(t.sources.get(s.source) || 0, w));
      t.forms.set(form, (t.forms.get(form) || 0) + 1);
      t.ids.add(s.id);
      if (capInfo === true) t.cap++; else if (capInfo === false) t.lower++;
      if (namey) t.namey++;
    };
    for (let i = 0; i < toks.length; i++) {
      const t = toks[i];
      const lw = t.toLowerCase();
      const cap = /^[\p{Lu}\p{N}]/u.test(t) || NAMEY.test(t);
      // Capitalisation only tells us something mid-sentence in a sentence-case headline.
      const capInfo = tc || i === 0 ? null : cap;
      if (!isStop(lw) && !GENERIC.has(lw) && /\p{L}/u.test(lw)) add(lw, t, capInfo, NAMEY.test(t));
      const n = toks[i + 1];
      if (n) {
        const ln = n.toLowerCase();
        const capN = /^[\p{Lu}\p{N}]/u.test(n) || NAMEY.test(n);
        if (!isStop(lw) && !isStop(ln) && !(GENERIC.has(lw) && GENERIC.has(ln)) && cap && capN) {
          add(`${lw} ${ln}`, `${t} ${n}`, tc ? null : true, NAMEY.test(t) || NAMEY.test(n) || !tc);
        }
      }
    }
  }
  let list = [...terms.values()]
    // A real name is capitalised whenever it appears mid-sentence; ordinary words are not.
    .filter((t) => t.sources.size >= minSources && t.lower <= t.cap * 0.25 && (t.cap >= 2 || t.namey >= 2 || KNOWN.has(t.key)))
    .map((t) => {
      const forms = [...t.forms.entries()].sort((a, b) => b[1] - a[1]);
      const name = forms.find(([f]) => /\p{Lu}/u.test(f))?.[0] || forms[0][0];
      const s = [...t.sources.values()].reduce((a, b) => a + b, 0) * (t.key.includes(' ') ? 1.25 : 1);
      return { key: t.key, name, score: s, sourceCount: t.sources.size, ids: t.ids };
    })
    .sort((a, b) => b.score - a.score);

  // Remove unigrams absorbed by a strong bigram, and near-duplicate topics (same stories).
  const out = [];
  for (const t of list) {
    const dup = out.find((o) => {
      const inter = [...t.ids].filter((id) => o.ids.has(id)).length;
      return inter / Math.min(t.ids.size, o.ids.size) > 0.7;
    });
    if (dup) continue;
    out.push(t);
    if (out.length >= limit) break;
  }
  return out.map((t) => ({ ...t, slug: slugify(t.name), ids: [...t.ids] }));
}
