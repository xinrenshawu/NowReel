(() => {
  const tidy = s => (s || '').replace(/\s+/g, ' ').trim();
  const list = document.querySelector('#nowplaying');
  if (list) {
    const cities = new Map();
    for (const a of document.querySelectorAll('.city-item[uid]')) {
      const key = a.getAttribute('uid');
      if (/^[a-z0-9_-]+$/i.test(key)) cities.set(key, tidy(a.textContent));
    }
    const movies = new Map();
    for (const el of list.querySelectorAll('[data-subject][data-title]')) {
      const d = el.dataset;
      if (d.category && d.category !== 'nowplaying') continue;
      if (!/^\d+$/.test(d.subject) || !d.title.trim()) continue;
      const img = el.querySelector('img');
      const poster = img && (img.getAttribute('data-original') || img.getAttribute('data-src') || img.src);
      movies.set(d.subject, {
        id: d.subject, title: tidy(d.title), year: d.release, region: tidy(d.region),
        duration: tidy(d.duration), director: tidy(d.director), actors: tidy(d.actors),
        votes: Number(d.votecount) || 0, score: Number(d.score) || 0,
        poster: /^https:\/\/img\d*\.doubanio\.com\//.test(poster) ? poster : ''
      });
    }
    const city = document.querySelector('#location')?.dataset.uid;
    if (movies.size || /暂[无未]|没有正在/.test(list.textContent)) {
      return {kind:'list', city, cities:[...cities], movies:[...movies.values()]};
    }
  }
  const summary = document.querySelector('#link-report .all.hidden, #link-report-intra .all.hidden')
    || document.querySelector('[property="v:summary"]');
  const intro = tidy(summary?.textContent);
  if (intro) {
    return {
      kind:'detail', intro,
      genres: [...document.querySelectorAll('[property="v:genre"]')].map(n => tidy(n.textContent)),
      date: tidy(document.querySelector('[property="v:initialReleaseDate"]')?.textContent)
    };
  }
  if (document.querySelector('#content h1') && location.pathname.startsWith('/subject/'))
    return {kind:'detail', intro:'豆瓣暂未提供剧情简介。', genres:[], date:''};
  return null;
})()
