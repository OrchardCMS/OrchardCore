const $ = (selector, root = document) => root.querySelector(selector);
const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
const store = {
  get: (key) => { try { return localStorage.getItem(key); } catch { return null; } },
  set: (key, value) => { try { localStorage.setItem(key, value); } catch { /* Storage is blocked: the choice only lasts for this page. */ } },
};

// ---------- Theme ----------
$('[data-theme-toggle]').addEventListener('click', () => {
  const theme = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
  document.documentElement.dataset.theme = theme;
  store.set('oc-theme', theme);
});

// ---------- Tabs: a choice is made in every group with the same tabs, on every page ----------
const groupOf = (labels) => (labels.includes('Liquid') ? 'template-language' : labels.map((label) => label.toLowerCase().replace(/[^a-z0-9]+/g, '-')).sort().join('_'));
const groups = $$('.aside--tabs').map((element, index) => {
  const panels = $$(':scope > .aside__content > .aside--tab', element);
  const labels = panels.map((panel) => panel.getAttribute('aria-label'));
  const list = document.createElement('div');
  list.className = 'tablist';
  list.setAttribute('role', 'tablist');
  const tabs = panels.map((panel, position) => {
    const tab = document.createElement('button');
    tab.type = 'button';
    tab.id = `tab-${index}-${position}`;
    tab.textContent = labels[position];
    tab.setAttribute('role', 'tab');
    tab.setAttribute('aria-controls', `panel-${index}-${position}`);
    panel.id = `panel-${index}-${position}`;
    panel.setAttribute('role', 'tabpanel');
    panel.setAttribute('aria-labelledby', tab.id);
    panel.removeAttribute('aria-label');
    tab.addEventListener('click', () => choose(tab, labels[position]));
    list.append(tab);
    return tab;
  });
  list.addEventListener('keydown', (event) => {
    const step = {ArrowRight: 1, ArrowLeft: -1}[event.key];
    if (step) {
      const next = tabs[(tabs.indexOf(document.activeElement) + step + tabs.length) % tabs.length];
      next.focus();
      next.click();
    }
  });
  $(':scope > .aside__title', element).remove();
  element.removeAttribute('aria-label');
  element.prepend(list);
  const group = {key: groupOf(labels), labels, tabs, panels};
  show(group, store.get(`oc-tab-${group.key}`) ?? labels[0]);
  return group;
});

function show({labels, tabs, panels}, label) {
  const selected = labels.includes(label) ? labels.indexOf(label) : 0;
  tabs.forEach((tab, index) => {
    tab.setAttribute('aria-selected', index === selected);
    tab.tabIndex = index === selected ? 0 : -1;
    panels[index].hidden = index !== selected;
  });
}

function choose(tab, label) {
  const top = tab.getBoundingClientRect().top;
  const {key} = groups.find(({tabs}) => tabs.includes(tab));
  store.set(`oc-tab-${key}`, label);
  groups.filter((group) => group.key === key && group.labels.includes(label)).forEach((group) => show(group, label));
  scrollBy({top: tab.getBoundingClientRect().top - top, behavior: 'instant'});
}

// ---------- Code and tables ----------
document.addEventListener('click', async (event) => {
  const button = event.target.closest('.code button');
  if (button) {
    await navigator.clipboard.writeText(button.dataset.code?.replaceAll('\u007f', '\n') ?? $('code', button.closest('.code')).innerText);
    button.classList.add('is-copied');
    setTimeout(() => button.classList.remove('is-copied'), 1500);
  }
});
const scrollers = new ResizeObserver((entries) => {
  for (const {target} of entries) {
    if (target.scrollWidth > target.clientWidth + 1) {
      target.tabIndex = 0;
      if (target.matches('.table')) {
        target.setAttribute('role', 'group');
        target.setAttribute('aria-label', 'Table, scrolls sideways');
      }
    } else {
      target.removeAttribute('tabindex');
    }
  }
});
$$('.prose .table, .prose pre').forEach((element) => scrollers.observe(element));

// ---------- Menus ----------
const menu = $('[data-menu]');
const sidebar = $('#sidebar');
const toggleMenu = (open) => {
  sidebar?.classList.toggle('is-open', open);
  document.body.classList.toggle('has-menu', open);
  menu.setAttribute('aria-expanded', open);
};
menu.addEventListener('click', () => toggleMenu(menu.getAttribute('aria-expanded') !== 'true'));
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    if (menu.getAttribute('aria-expanded') === 'true') {
      toggleMenu(false);
      menu.focus();
    }
    const open = $('[data-dropdown][open]');
    if (open) {
      open.open = false;
      $('summary', open).focus();
    }
  } else if ((event.key === '/' || (event.key === 'k' && (event.ctrlKey || event.metaKey))) && !event.target.closest('input, textarea')) {
    event.preventDefault();
    openSearch();
  }
});
document.addEventListener('click', (event) => {
  const open = $('[data-dropdown][open]');
  if (open && !open.contains(event.target)) open.open = false;
});
const active = $('.sidebar [aria-current="page"]');
if (active && sidebar.scrollHeight > sidebar.clientHeight) sidebar.scrollTop = active.getBoundingClientRect().top - sidebar.getBoundingClientRect().top - sidebar.clientHeight / 2;

// ---------- Table of contents ----------
const links = new Map($$('.toc a').map((link) => [decodeURIComponent(link.hash.slice(1)), link]));
if (links.size > 0) {
  const headings = [...links.keys()].map((id) => document.getElementById(id)).filter(Boolean);
  const mark = () => {
    const current = headings.filter((heading) => heading.getBoundingClientRect().top < 140).at(-1) ?? headings[0];
    links.forEach((link, id) => link.toggleAttribute('data-active', id === current.id));
  };
  addEventListener('scroll', () => requestAnimationFrame(mark), {passive: true});
  mark();
}

// ---------- Search ----------
const dialog = $('[data-search-dialog]');
const input = $('[data-search-input]');
const results = $('[data-search-results]');
const status = $('[data-search-status]');
const manuals = $$('[data-search-manual]');
const base = `/search/${document.body.dataset.version}/`;
let engine;
$('[data-search]').addEventListener('click', openSearch);
input.addEventListener('input', search);
manuals.forEach((manual) => manual.addEventListener('change', search));

async function openSearch() {
  dialog.showModal();
  engine ??= await import(`${base}search.js`).then(() => window.DouzeSearch.load(base));
  search();
}

function search() {
  const query = input.value.trim();
  results.replaceChildren();
  status.textContent = '';
  if (!engine || !query) return;
  const chosen = manuals.filter((manual) => manual.checked).map((manual) => manual.value);
  const pages = engine.search(query, {maxResults: 20, filter: ({manual}) => manuals.length === 0 || chosen.includes(manual)});
  status.textContent = pages.length === 0 ? `No results for "${query}".` : `${pages.length} ${pages.length === 1 ? 'page' : 'pages'}`;
  for (const {url, title, excerpt, topExcerpt, subResults} of pages) {
    const item = document.createElement('li');
    item.append(anchor(url, title), text(excerpt ?? topExcerpt));
    for (const section of subResults) item.append(anchor(section.url, section.heading, 'search__section'));
    results.append(item);
  }
}

function anchor(url, label, className = '') {
  const link = document.createElement('a');
  link.href = url;
  link.textContent = label;
  link.className = className;
  return link;
}

function text(segments = []) {
  const paragraph = document.createElement('p');
  for (const segment of segments) {
    const part = document.createElement(segment.match ? 'mark' : 'span');
    part.textContent = segment.text;
    paragraph.append(part);
  }
  return paragraph;
}
