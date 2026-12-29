import game from "../../Builds/parts.json";
const types = new Map([
  ["web.loader.js", "text/javascript; charset=utf-8"],
  ["web.framework.js.unityweb", "text/javascript; charset=utf-8"],
  ["web.data.unityweb", "application/octet-stream"],
  ["web.wasm.unityweb", "application/wasm"]
]);

export default {
  async fetch(request, env) {
    const { pathname } = new URL(request.url);
    const head = request.method === "HEAD";
    if (!head && request.method !== "GET") {
      return new Response(null, { status: 405, headers: { Allow: "GET, HEAD" } });
    }
    const index = pathname === "/" || pathname === "/index.html";
    const asset = /^\/v\/([0-9]+-[0-9]+)\/Build\/([^/]+)$/.exec(pathname);
    if (!index && (!asset || !types.has(asset[2]))) return new Response(null, { status: 404 });

    if (!index && asset[1] !== game.release) return new Response(null, { status: 404 });
    const name = index ? "game.bin" : asset[2];
    const headers = new Headers({
      "Content-Type": index ? "text/html; charset=utf-8" : types.get(name),
      "Cache-Control": index ? "no-store" : "public, max-age=31536000, immutable",
      "X-Content-Type-Options": "nosniff"
    });
    if (name.endsWith(".unityweb")) headers.set("Content-Encoding", "gzip");
    if (head) return new Response(null, { headers, encodeBody: "manual" });
    const part = async i => {
      const path = game.release + "." + (index ? name : name + "." + i + ".bin");
      const response = await env.ASSETS.fetch(new URL("/" + path, request.url).href);
      if (!response.ok) throw new Error("Missing static file " + path);
      return response.body;
    };
    let body = await part(0);
    if (!index && game.counts[name] > 1) {
      const stream = new TransformStream();
      const first = body;
      // Preserve the original gzip byte stream without buffering the whole game.
      const join = async () => {
        for (let i = 0; i < game.counts[name]; i++) {
          const input = i === 0 ? first : await part(i);
          await input.pipeTo(stream.writable, { preventClose: i+1 < game.counts[name] });
        }
      };
      join().catch(error => stream.writable.abort(error));
      body = stream.readable;
    }
    return new Response(body, { headers, encodeBody: "manual" });
  }
};
