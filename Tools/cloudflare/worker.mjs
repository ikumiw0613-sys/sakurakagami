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

    const key = index ? `v/${env.RELEASE}/index.html` : pathname.slice(1);
    const obj = await (head ? env.GAME.head(key) : env.GAME.get(key));
    if (!obj) return new Response(null, { status: 404 });
    const headers = new Headers({
      "Content-Type": index ? "text/html; charset=utf-8" : types.get(asset[2]),
      "Cache-Control": index ? "no-store" : "public, max-age=31536000, immutable",
      "X-Content-Type-Options": "nosniff"
    });
    if (index) {
      // Keep the launch URL stable and pin all relative Unity URLs to this release.
      const html = head ? null : (await obj.text()).replace("<head>", `<head><base href="/v/${env.RELEASE}/">`);
      return new Response(html, { headers });
    }
    if (key.endsWith(".unityweb")) headers.set("Content-Encoding", "gzip");
    return new Response(head ? null : obj.body, { headers, encodeBody: "manual" });
  }
};
