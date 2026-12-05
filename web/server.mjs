import {createServer} from 'node:http'
import {readFile} from 'node:fs/promises'
import path from 'node:path'
import {fileURLToPath} from 'node:url'

const root = path.dirname(fileURLToPath(import.meta.url))
const port = Number(process.env.PORT ?? 4173)
if (!Number.isInteger(port) || port < 0 || port > 65535) {
  throw new Error('PORT must be an integer between 0 and 65535.')
}

const mime = new Map([
  ['.html', 'text/html; charset=utf-8'],
  ['.js', 'text/javascript; charset=utf-8'],
  ['.css', 'text/css; charset=utf-8'],
  ['.json', 'application/json; charset=utf-8']
])

const server = createServer(async (req, res) => {
  res.setHeader('X-Content-Type-Options', 'nosniff')
  res.setHeader('Referrer-Policy', 'no-referrer')
  res.setHeader('Content-Security-Policy', "default-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'")

  if (req.method !== 'GET' && req.method !== 'HEAD') {
    res.writeHead(405, {allow: 'GET, HEAD'})
    res.end('Method not allowed')
    return
  }

  try {
    const pathname = decodeURIComponent(new URL(req.url, 'http://127.0.0.1').pathname)
    const relative = pathname === '/' ? 'index.html' : pathname.slice(1)
    const file = path.resolve(root, relative)
    if (!file.startsWith(root + path.sep)) throw new Error('Forbidden')
    const body = await readFile(file)
    res.writeHead(200, {'content-type': mime.get(path.extname(file)) ?? 'application/octet-stream'})
    res.end(req.method === 'HEAD' ? undefined : body)
  } catch {
    res.writeHead(404)
    res.end('Not found')
  }
})

server.listen(port, '127.0.0.1', () => {
  const address = server.address()
  console.log(`XaiverRotation timeline editor: http://127.0.0.1:${address.port}`)
})
