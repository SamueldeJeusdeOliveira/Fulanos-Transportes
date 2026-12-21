// Servidor de demonstração: serve api-tester.html e faz proxy para API/calculadora na mesma origem.
// Uso: node docs/demo/server.js  (porta 9331 por padrão)
const http = require('node:http');
const fs = require('node:fs/promises');
const path = require('node:path');

const PORT = Number(process.env.PORT || 9331);
const API_BASE = process.env.API_BASE_URL || 'http://localhost:5080';
const CALC_BASE = process.env.CALC_BASE_URL || 'http://localhost:8082';
const HTML_FILE = path.join(__dirname, 'api-tester.html');

const HOP_BY_HOP = new Set(['connection', 'content-length', 'content-encoding', 'transfer-encoding', 'keep-alive', 'upgrade']);

const server = http.createServer(async (req, res) => {
  const incoming = new URL(req.url || '/', `http://localhost:${PORT}`);

  if (incoming.pathname === '/' || incoming.pathname === '/api-tester.html') {
    try {
      const html = await fs.readFile(HTML_FILE);
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' });
      res.end(html);
    } catch (error) {
      res.writeHead(500, { 'Content-Type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({ error: 'html_indisponivel', detail: String(error) }));
    }
    return;
  }

  const isCalc = incoming.pathname.startsWith('/calc/');
  const base = isCalc ? CALC_BASE : API_BASE;
  const targetPath = isCalc
    ? incoming.pathname.slice('/calc'.length) + incoming.search
    : incoming.pathname + incoming.search;

  const chunks = [];
  for await (const chunk of req) chunks.push(chunk);
  const body = chunks.length ? Buffer.concat(chunks) : undefined;

  const headers = { ...req.headers };
  delete headers.host;
  if (body && !headers['content-length']) headers['content-length'] = String(body.length);

  try {
    const upstream = await fetch(`${base}${targetPath}`, {
      method: req.method,
      headers,
      body,
      redirect: 'manual'
    });
    const payload = Buffer.from(await upstream.arrayBuffer());
    res.writeHead(upstream.status, Object.fromEntries(
      [...upstream.headers.entries()]
        .filter(([name]) => !HOP_BY_HOP.has(name.toLowerCase()))
        .concat([['content-length', String(payload.length)]])
    ));
    res.end(payload);
  } catch (error) {
    res.writeHead(502, { 'Content-Type': 'application/json; charset=utf-8' });
    res.end(JSON.stringify({
      error: 'proxy_falhou',
      destino: base,
      caminho: targetPath,
      detail: String(error)
    }));
  }
});

server.listen(PORT, () => {
  console.log(`Testador Fulanos: http://localhost:${PORT}/api-tester.html`);
  console.log(`Proxy API: ${API_BASE}`);
  console.log(`Proxy calculadora: ${CALC_BASE} (/calc/*)`);
});
