{
const films = window.FILMS, byId = Object.fromEntries(films.map(f => [f.id, f]));
const view = document.getElementById("view");
const esc = s => String(s).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);
const load = (k, d) => { try { return JSON.parse(localStorage.getItem(k)) ?? d; } catch { return d; } };
const save = (k, v) => { try { localStorage.setItem(k, JSON.stringify(v)); } catch {} };

// Saved on this device only: the list is film ids, progress is {id: {t, d, at}}.
let list = load("sheru.list", []).filter(id => byId[id]);
let progress = load("sheru.progress", {});

const ico = {
  play: '<svg viewBox="0 0 24 24"><path d="M7 4l13 8-13 8z"/></svg>',
  save: '<svg viewBox="0 0 24 24"><path d="M6 4h12v16l-6-4.5L6 20z"/></svg>',
  back: '<svg viewBox="0 0 24 24"><path d="M15 5l-7 7 7 7"/></svg>',
};
const time = m => m < 60 ? `${m} min` : `${Math.floor(m / 60)} h ${m % 60} min`;
const pic = (f, lazy = true) => `<img src="img/${f.id}.jpg" alt="" style="object-position:${f.focus} 50%"${lazy ? ' loading="lazy"' : ""}>`;
const card = f => `<a class="card" href="#/film/${f.id}">${pic(f)}<div><h3>${esc(f.title)}</h3><span>${f.year}, ${time(f.mins)}</span></div></a>`;
const resume = f => `<a class="card wide" href="#/play/${f.id}" aria-label="Resume ${esc(f.title)}">${pic(f)}<div><h3>${esc(f.title)}</h3><span>${Math.max(1, Math.round((progress[f.id].d - progress[f.id].t) / 60))} min left</span></div><i class="bar" style="width:${progress[f.id].t / progress[f.id].d * 100}%"></i></a>`;
const row = (name, items, make = card) => items.length ? `<section><h2>${esc(name)}</h2><div class="scroll row">${items.map(make).join("")}</div></section>` : "";
const saveBtn = f => `<button class="btn" data-save="${f.id}" aria-pressed="${list.includes(f.id)}">${ico.save}<span>${list.includes(f.id) ? "In my list" : "My list"}</span></button>`;
const genres = [...new Set(films.flatMap(f => f.genres))].sort();
const chips = on => `<div class="scroll">${["All", ...genres].map(g => `<a class="chip" href="#/${g === "All" ? "search" : "genre/" + encodeURIComponent(g)}"${g === on ? ' aria-current="true"' : ""}>${g}</a>`).join("")}</div>`;
const grid = items => `<div class="grid">${items.map(card).join("")}</div>`;

const hero = (f, more) => `<div class="hero">${pic(f, false)}<div><h1>${esc(f.title)}</h1>
  <p class="meta">${f.year}, ${time(f.mins)}, ${f.genres.join(" / ")}</p><p>${esc(f.about)}</p>
  <div class="acts"><a class="btn go" href="#/play/${f.id}">${ico.play}${progress[f.id] ? "Resume" : "Play"}</a>${saveBtn(f)}${more ? `<a class="btn" href="#/film/${f.id}">Details</a>` : ""}</div></div></div>`;

const pages = {
  home() {
    // A different film leads each day.
    const lead = byId[window.HEROES[new Date().getDate() % window.HEROES.length]];
    const going = Object.keys(progress).filter(id => byId[id]).sort((a, b) => progress[b].at - progress[a].at).map(id => byId[id]);
    return hero(lead, true) + chips() + row("Keep watching", going, resume) +
      window.ROWS.map(([name, ids]) => row(name, ids.map(id => byId[id]).filter(Boolean))).join("");
  },
  search: () => `<div class="page"><h1>Search</h1><label class="field"><input id="q" type="search" placeholder="Title, genre, director or year" aria-label="Search films" autocomplete="off"></label>${chips("All")}<div id="hits" aria-live="polite">${grid(films)}</div></div>`,
  genre(g) {
    return genres.includes(g) ? `<div class="page"><h1>${esc(g)}</h1>${chips(g)}${grid(films.filter(f => f.genres.includes(g)))}</div>` : pages.missing();
  },
  list: () => `<div class="page"><h1>My list</h1>${list.length ? grid(list.map(id => byId[id])) : `<div class="empty"><p>Nothing saved yet. Tap My list on any film and it will wait for you here, on this device.</p><a class="btn go" href="#/search">Browse films</a></div>`}</div>`,
  film(id) {
    const f = byId[id];
    if (!f) return pages.missing();
    const like = films.filter(x => x !== f && x.genres.some(g => f.genres.includes(g)))
      .sort((a, b) => b.genres.filter(g => f.genres.includes(g)).length - a.genres.filter(g => f.genres.includes(g)).length).slice(0, 8);
    const src = f.file.startsWith(IA) ? `<p>Source: <a href="https://archive.org/details/${f.file.slice(IA.length).split("/")[0]}" target="_blank" rel="noopener">Internet Archive</a></p>` : "";
    return hero(f) + `<div class="facts"><p>Credit: ${esc(f.credit)}</p><p>Licence: <a href="${f.license[1]}" target="_blank" rel="noopener">${f.license[0]}</a></p>${src}</div>` + row("More like this", like);
  },
  missing: () => `<div class="page"><h1>Not found</h1><div class="empty"><p>That page isn't here.</p><a class="btn go" href="#/">Go home</a></div></div>`,
};

let player = null;
function closePlayer() {
  if (!player) return;
  const p = player; player = null;
  p.store(); p.video.pause(); p.video.removeAttribute("src"); p.video.load(); p.box.remove();
}
function openPlayer(f) {
  const box = document.createElement("dialog");
  box.className = "player";
  box.setAttribute("aria-label", f.title);
  box.innerHTML = `<button class="btn x" aria-label="Close player">${ico.back}</button><video controls autoplay playsinline preload="metadata" poster="img/${f.id}.jpg"></video><div class="err" hidden><p>This video didn't load. Check your connection and try again.</p><button class="btn go">Try again</button></div>`;
  const video = box.querySelector("video"), err = box.querySelector(".err");
  let last = progress[f.id]?.t || 0, stamp = 0;
  const store = () => {
    // Not started, still loading, or failed: keep whatever was saved before.
    if (!video.duration || video.currentTime < 5) return;
    last = video.currentTime;
    if (video.ended || last / video.duration > .96) delete progress[f.id];
    else progress[f.id] = { t: last, d: video.duration, at: Date.now() };
    save("sheru.progress", progress);
  };
  const start = () => { err.hidden = true; video.src = encodeURI(f.file); video.play().catch(() => {}); };
  video.onloadedmetadata = () => { if (last && last < video.duration) video.currentTime = last; };
  video.ontimeupdate = () => { if (Date.now() - stamp > 5000) { stamp = Date.now(); store(); } };
  video.onpause = store;
  video.onerror = () => { if (player) err.hidden = false; };
  const leave = () => { location.hash = "#/film/" + f.id; };
  box.querySelector(".x").onclick = leave;
  box.oncancel = e => { e.preventDefault(); leave(); };
  err.querySelector("button").onclick = start;
  document.body.append(box);
  box.showModal();
  player = { box, video, store };
  start();
}

function route() {
  const [, name = "", arg = ""] = location.hash.split("/");
  let a = arg; try { a = decodeURIComponent(arg); } catch {}
  closePlayer();
  const film = name === "play" && byId[a];
  const page = film ? "film" : name || "home";
  view.innerHTML = (Object.hasOwn(pages, page) ? pages[page] : pages.missing)(a);
  document.title = (page === "film" && byId[a] ? byId[a].title + " | " : "") + "Sheru Play";
  const tab = page === "genre" ? "search" : page;
  for (const t of document.querySelectorAll("[data-tab]")) t.dataset.tab === tab ? t.setAttribute("aria-current", "page") : t.removeAttribute("aria-current");
  view.querySelector(".chip[aria-current]")?.scrollIntoView({ block: "nearest", inline: "center" });
  scrollTo(0, 0);
  if (film) openPlayer(film);
}

view.addEventListener("click", e => {
  const b = e.target.closest("[data-save]");
  if (!b) return;
  const id = b.dataset.save, had = list.includes(id);
  list = had ? list.filter(x => x !== id) : [id, ...list];
  save("sheru.list", list);
  b.setAttribute("aria-pressed", !had);
  b.querySelector("span").textContent = had ? "My list" : "In my list";
});
view.addEventListener("input", e => {
  if (e.target.id !== "q") return;
  const words = e.target.value.toLowerCase().split(/\s+/).filter(Boolean);
  const hits = films.filter(f => { const t = [f.title, f.year, f.credit, f.about, ...f.genres].join(" ").toLowerCase(); return words.every(w => t.includes(w)); });
  document.getElementById("hits").innerHTML = hits.length ? grid(hits) : `<p class="empty">No films match "${esc(e.target.value)}". Try a genre or part of a title.</p>`;
});
addEventListener("hashchange", route);
addEventListener("pagehide", () => player?.store());
route();
}
