// Which browsers are told that they clear a house after a week: node --test tools/offline/forgets.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';

const plugin = fs.readFileSync(new URL('../../unity/Assets/Plugins/WebGL/GaliosDenKeep.jslib', import.meta.url), 'utf8');
const body = /forgets: function \(\) \{[\s\S]*?\n    \},/.exec(plugin)[0].replace(/^forgets: /, '').replace(/,$/, '');
const forgets = (userAgent, maxTouchPoints = 0, standalone = undefined, home = false) =>
  vm.runInNewContext(`(${body})()`, { navigator: { userAgent, maxTouchPoints, standalone }, window: { matchMedia: () => ({ matches: home }) } });

const MAC = 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/';
const PHONE = 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_2 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) ';

test('Safari and every browser on an iPhone or iPad are told', () => {
  assert.equal(forgets(MAC + '605.1.15 (KHTML, like Gecko) Version/18.2 Safari/605.1.15'), true, 'Safari on a Mac');
  assert.equal(forgets(MAC + '605.1.15 (KHTML, like Gecko) Version/18.2 Safari/605.1.15', 5), true, 'an iPad that calls itself a Mac');
  assert.equal(forgets(PHONE + 'Version/18.2 Mobile/15E148 Safari/604.1', 5), true, 'Safari on an iPhone');
  assert.equal(forgets(PHONE + 'CriOS/131.0.0.0 Mobile/15E148 Safari/604.1', 5), true, 'Chrome on an iPhone');
  assert.equal(forgets(MAC + '605.1.15 (KHTML, like Gecko) CriOS/131 Version/18.2 Safari/605.1.15', 5), true, 'Chrome on an iPad');
});

test('nobody else is', () => {
  assert.equal(forgets(MAC + '537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36'), false, 'Chrome on a Mac');
  assert.equal(forgets(MAC + '537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36', 5), false, 'Chrome with touch');
  assert.equal(forgets(MAC + '537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0'), false, 'Edge');
  assert.equal(forgets('Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 (KHTML, like Gecko) Version/4.0 Chrome/131.0 Mobile Safari/537.36', 5), false, 'Android');
  assert.equal(forgets('Mozilla/5.0 (Macintosh; Intel Mac OS X 10.15; rv:133.0) Gecko/20100101 Firefox/133.0'), false, 'Firefox');
});

test('a game on the home screen keeps its own', () => {
  assert.equal(forgets(PHONE + 'Mobile/15E148', 5, true), false);
  assert.equal(forgets(PHONE + 'Version/18.2 Mobile/15E148 Safari/604.1', 5, false, true), false);
});
