const assert = require('node:assert/strict');
const test = require('node:test');
const withWindowsCodegen = require('./withWindowsCodegen');

test('Windows native path configuration survives repeated prebuilds without duplicating Gradle blocks', async () => {
  for (const mod of ['projectBuildGradle', 'appBuildGradle']) {
    const apply = async (contents) => {
      const config = withWindowsCodegen({ name: 'Test', slug: 'test' });
      const result = await config.mods.android[mod]({
        ...config,
        modResults: { contents, language: 'groovy' },
        modRequest: { platform: 'android', modName: mod },
      });
      return result.modResults.contents;
    };
    const original = 'allprojects { repositories { google() } }\n';
    const once = await apply(original);
    const twice = await apply(once);

    assert.ok(once.startsWith(original), 'Existing project configuration must be preserved.');
    assert.notEqual(once, original);
    assert.equal(twice, once);
  }
});
