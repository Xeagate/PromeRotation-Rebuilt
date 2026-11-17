import {createServer} from 'node:http'
import {readFile} from 'node:fs/promises'
import path from 'node:path'
const root = path.resolve('web')
const port = Number(process.env.PORT ?? 4173)
const mime = new Map([['.html','text/html; charset=utf-8'],['.js','text/javascript; charset=utf-8'],['.css','text/css; charset=utf-8'],['.json','application/json; charset=utf-8']])
createServer(async (req, res) => {
  try {
    const pathname = decodeURIComponent(new URL(req.url, `http://${req.headers.host}`).pathname)
    const relative = pathname === '/' ? 'index.html' : pathname.replace(/^\/+/, '')
    const file = path.resolve(root, relative)
    if (!file.startsWith(root + path.sep)) throw new Error('Forbidden')
    const body = await readFile(file)
    res.writeHead(200, {'content-type': mime.get(path.extname(file)) ?? 'application/octet-stream'})
    res.end(body)
  } catch { res.writeHead(404); res.end('Not found') }
}).listen(port, () => console.log(`Timeline prototype: http://127.0.0.1:${port}`))
