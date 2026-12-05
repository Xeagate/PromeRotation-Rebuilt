import {spawn} from 'node:child_process'
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {tmpdir} from 'node:os'
import {fileURLToPath} from 'node:url'

test('local timeline server is loopback-only and serves hardened read-only responses', async t => {
  const entry = fileURLToPath(new URL('../server.mjs', import.meta.url))
  const child = spawn(process.execPath, [entry], {
    cwd: tmpdir(),
    env: {...process.env, PORT: '0'},
    stdio: ['ignore', 'pipe', 'pipe']
  })

  let output = ''
  let errors = ''
  child.stdout.setEncoding('utf8')
  child.stderr.setEncoding('utf8')
  child.stdout.on('data', chunk => { output += chunk })
  child.stderr.on('data', chunk => { errors += chunk })

  t.after(() => {
    if (!child.killed) child.kill()
  })

  const baseUrl = await new Promise((resolve, reject) => {
    const timeout = setTimeout(() => reject(new Error(`Server did not start. ${errors}`)), 10000)
    const inspect = () => {
      const match = output.match(/http:\/\/127\.0\.0\.1:(\d+)/)
      if (match) {
        clearTimeout(timeout)
        resolve(`http://127.0.0.1:${match[1]}`)
      }
    }
    child.stdout.on('data', inspect)
    child.once('error', error => {
      clearTimeout(timeout)
      reject(error)
    })
    child.once('exit', code => {
      clearTimeout(timeout)
      reject(new Error(`Server exited before readiness (code ${code}). ${errors}`))
    })
    inspect()
  })

  const page = await fetch(baseUrl)
  assert.equal(page.status, 200)
  assert.match(page.headers.get('content-type'), /text\/html/)
  assert.equal(page.headers.get('x-content-type-options'), 'nosniff')
  assert.equal(page.headers.get('referrer-policy'), 'no-referrer')
  assert.match(page.headers.get('content-security-policy'), /default-src 'self'/)

  const ptl = await fetch(`${baseUrl}/ptl.html`)
  assert.equal(ptl.status, 200)
  assert.match(await ptl.text(), /Xaiver 時間軸編輯器/)

  const head = await fetch(baseUrl, {method: 'HEAD'})
  assert.equal(head.status, 200)
  assert.equal(await head.text(), '')

  const post = await fetch(baseUrl, {method: 'POST'})
  assert.equal(post.status, 405)
  assert.equal(post.headers.get('allow'), 'GET, HEAD')

  const traversal = await fetch(`${baseUrl}/%2e%2e%2fREADME.md`)
  assert.equal(traversal.status, 404)
})
