// Run with Node.js 18+ without installing dependencies.
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const script = new vm.Script(fs.readFileSync(require.resolve('../src/extract.js'), 'utf8'));
function extract(single = {}, many = {}) {
  const document = {
    querySelector: key => single[key] || null,
    querySelectorAll: key => many[key] || []
  };
  return script.runInNewContext({ document, location: { pathname: '/subject/1/' } });
}

test('only current films, reject bad IDs, deduplicate, keep unrated entries', () => {
  const entry = (subject, category) => ({
    dataset: { subject, category, title:'  测试  片  ', score:'暂无评分' },
    querySelector: () => ({ getAttribute: () => null, src:'https://other.invalid/a.jpg' })
  });
  const list = { querySelectorAll: () => [entry('9'), entry('9'), entry('3','upcoming'), entry('1?')] };
  const city = {getAttribute: () => 'shanghai', textContent: '上海'};
  const result = extract({'#nowplaying':list, '#location':{dataset:{uid:'shanghai'}}},
    {'.city-item[uid]':[city,city]});
  assert.equal(result.movies.length,1);
  assert.equal(result.movies[0].score,0);
  assert.equal(result.movies[0].title,'测试 片');
  assert.equal(result.movies[0].poster,'');
  assert.equal(result.city,'shanghai');
  assert.equal(result.cities.length,1);
});

test('verification page or unexpected list markup does not replace valid cache', () => {
  assert.equal(extract(),null);
  assert.equal(extract({'#nowplaying':{querySelectorAll:()=>[],textContent:'异常'}}),null);
});

test('prefer unabridged synopsis over the public preview', () => {
  const result = extract({
    '#link-report .all.hidden, #link-report-intra .all.hidden':{textContent:'完整\n剧情'},
    '[property="v:summary"]':{textContent:'片段'}
  });
  assert.equal(result.intro,'完整 剧情');
});
