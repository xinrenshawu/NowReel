'use strict';
const $ = id => document.getElementById(id);
const send = command => window.chrome.webview.postMessage(command);
const join = parts => parts.filter(Boolean).join('  ·  ');
const element = (type, text, className) => {
  const el = document.createElement(type);
  if (text) el.textContent = text;
  if (className) el.className = className;
  return el;
};
let cities = [['beijing','北京'],['shanghai','上海'],['guangzhou','广州'],['shenzhen','深圳'],
  ['chengdu','成都'],['hangzhou','杭州'],['wuhan','武汉'],['xian','西安'],['nanjing','南京'],['chongqing','重庆']];
let city = cities[0], films = [], selected, sortRated = false, loading = false;
const rating = film => film.score ? '★ ' + film.score.toFixed(1) : '暂无评分';

const images = new Map();
function poster(film) {
  const box = element('div', '', 'poster');
  if (film.poster) {
    const img = new Image();
    img.loading = 'lazy';
    img.alt = '';
    img.onerror = () => img.remove();
    const name = film.poster.split('/').pop();
    img.dataset.poster = name;
    if (images.has(name)) img.src = images.get(name);
    else send('poster:' + film.poster);
    box.append(img);
  }
  return box;
}

function render() {
  const q = $('search').value.trim().toLowerCase();
  const filtered = films.filter(f => [f.title,f.director,f.actors].some(s => (s||'').toLowerCase().includes(q)));
  if (sortRated) filtered.sort((a,b) => b.score - a.score);
  $('normal').classList.toggle('active', !sortRated);
  $('rated').classList.toggle('active', sortRated);
  $('count').textContent = filtered.length + ' 部';
  $('count').hidden = loading && !films.length;
  const grid = $('grid');
  grid.replaceChildren();
  if (!filtered.length) {
    const message = loading ? '正在读取' + city[1] + '的热映影片…' :
      films.length ? '没有匹配的影片，试试其他关键词' : '暂无可显示的影片，请刷新或切换城市';
    grid.append(element('p', message, 'empty'));
  }
  for (const f of filtered) {
    const card = element('button', '', 'film');
    card.title = f.title;
    const image = poster(f);
    image.append(element('span',rating(f),f.score ? 'badge rating' : 'badge muted'));
    card.append(image, element('strong', f.title), element('small', join([f.region,f.duration]) || f.year));
    card.onclick = () => showFilm(f);
    grid.append(card);
  }
}

function loadCity(next, refresh = false) {
  if (next[0] !== city[0]) {
    films = [];
    $('search').value = '';
  }
  city = next;
  $('current').textContent = city[1];
  $('warning').hidden = true;
  $('refresh').classList.add('busy');
  $('refresh').disabled = loading = true;
  $('info').textContent = '豆瓣电影  ·  正在更新';
  render();
  window.scrollTo(0,0);
  send('list:' + city[0] + (refresh ? '!' : ''));
}

function loadIntro(force) {
  $('problem').hidden = true;
  $('intro').textContent = '正在加载简介…';
  send('detail:' + selected.id + (force ? '!' : ''));
}
function showFilm(f) {
  if (loading) return;
  selected = f;
  $('art').replaceChildren(poster(f));
  $('name').textContent = f.title;
  $('meta').textContent = join([f.year,f.region,f.duration]);
  $('score').textContent = rating(f);
  $('votes').textContent = f.votes ? f.votes.toLocaleString('zh-CN') + ' 人评价' : '';
  $('credits').textContent = '导演　' + (f.director || '暂无') + '\n主演　' + (f.actors || '暂无');
  $('detail').showModal();
  $('detail').scrollTop = 0;
  loadIntro(false);
}
function warn(el, status, retry) {
  el.hidden = !['waiting','failed'].includes(status);
  if (el.hidden) return;
  el.textContent = status === 'waiting' ? '豆瓣响应较慢或需要验证。' : '未能读取豆瓣页面，请检查网络或稍后重试。';
  const view = element('button','查看原页');
  view.onclick = () => send('view');
  const again = element('button','重试');
  again.onclick = retry;
  el.append(view,again);
}

window.chrome.webview.addEventListener('message', ({data: msg}) => {
  if (msg.image) {
    images.set(msg.image, msg.src);
    for (const img of document.images) if (img.dataset.poster === msg.image) img.src = msg.src;
    return;
  }
  const {key, data, status, time} = msg;
  if (key === 'list:' + city[0]) {
    $('refresh').classList.remove('busy');
    $('refresh').disabled = loading = false;
    warn($('warning'),status,() => loadCity(city,true));
    if (data) {
      if (data.cities.length) cities = data.cities;
      films = data.movies;
      $('info').textContent = join(['豆瓣电影', city[1], (status==='live' ? '更新于 ' : '本地缓存 ') + time]);
    } else {
      $('info').textContent = films.length ? '豆瓣电影  ·  保留上次列表' : '豆瓣电影  ·  暂未获取数据';
    }
    render();
  } else if (selected && key === 'detail:' + selected.id) {
    warn($('problem'),status,() => loadIntro(true));
    $('intro').textContent = data?.intro || '暂时无法加载简介，可在豆瓣查看。';
    if (data) $('meta').textContent = join([data.date || selected.year,selected.region,selected.duration,...data.genres]);
  }
});
function renderCities() {
  const term = $('citySearch').value.trim().toLowerCase();
  const results = cities.filter(([key,name]) => key.includes(term) || name.includes(term));
  $('cityCount').textContent = results.length ? results.length + ' 个城市' : '未找到城市';
  $('places').replaceChildren();
  for (const pair of results) {
    const button = element('button',pair[1],pair[0] === city[0] ? 'active' : '');
    button.title = pair[1];
    button.onclick = () => {
      $('locations').close();
      if (pair[0] !== city[0]) loadCity(pair);
    };
    $('places').append(button);
  }
  $('places').scrollTop = 0;
}
$('city').onclick = () => {
  $('citySearch').value = '';
  renderCities();
  $('locations').showModal();
};
$('citySearch').oninput = renderCities;
$('citySearch').onkeydown = e => { if (e.key==='Enter') $('places').firstElementChild?.click(); };
$('refresh').onclick = () => loadCity(city,true);
$('search').oninput = render;
$('normal').onclick = () => { sortRated = false; render(); };
$('rated').onclick = () => { sortRated = true; render(); };
$('open').onclick = () => send('open:' + selected.id);
$('detail').onclose = () => { selected = null; send('cancel'); };
document.querySelectorAll('.close').forEach(b => b.onclick = () => b.closest('dialog').close());
document.addEventListener('keydown', e => {
  if (e.ctrlKey && e.key === 'f' && !document.querySelector('dialog[open]')) {
    e.preventDefault();
    $('search').focus();
  }
});
loadCity(city);
