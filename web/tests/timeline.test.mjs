import test from 'node:test'
import assert from 'node:assert/strict'
import {readFile} from 'node:fs/promises'
test('timeline editor has import and export paths', async () => {
  const app = await readFile(new URL('../app.js', import.meta.url), 'utf8')
  assert.match(app, /schemaVersion: 1/)
  assert.match(app, /JSON\.parse/)
  assert.match(app, /timeline-draft\.json/)
})
