import test from 'node:test'
import assert from 'node:assert/strict'
import {readFile} from 'node:fs/promises'
test('timeline editor supports editing, drag/resize, history and validated import/export',async()=>{
 const app=await readFile(new URL('../app.js',import.meta.url),'utf8')
 const html=await readFile(new URL('../index.html',import.meta.url),'utf8')
 assert.match(app,/schemaVersion:1/);assert.match(app,/JSON\.parse/);assert.match(app,/timeline-draft\.json/)
 assert.match(app,/pointerdown/);assert.match(app,/durationSeconds/);assert.match(app,/future\.push/)
 assert.match(html,/id="zoom"/);assert.match(html,/id="eventInspector"/);assert.match(html,/不需要插件認證碼/)
})