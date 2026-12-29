// Gabalio's Den player counter: POST /count adds to a daily total in D1.
// Bindings: PLAYERS (D1), LIMIT (rate limit, optional).
// To live inside another Worker: if (url.pathname === "/count") return count(request, env);
const ORIGIN = "https://egecan33.github.io";
const EVENTS = ["open", "new", "ready", "fail", "player", "minutes"];
const SOURCES = ["linkedin", "github", "google", "x", "reddit", "youtube", "whatsapp", "instagram", "cv", "itch", "other", "direct"];
const ADD = `INSERT INTO counts (day, event, src, device, country, age, n) VALUES (?, ?, ?, ?, ?, ?, ?)
  ON CONFLICT (day, event, src, device, country, age) DO UPDATE SET n = n + excluded.n`;

const whole = (v, min, max) => Number.isInteger(v) && v >= min && v <= max;

export async function count(request, env) {
  const headers = { "Access-Control-Allow-Origin": ORIGIN, "Cache-Control": "no-store" };
  const answer = (status) => new Response(null, { status, headers });
  if (request.method !== "POST") return answer(405);
  if (request.headers.get("Origin") !== ORIGIN) return answer(403);
  if (env.LIMIT) {
    // The address is only the limiter's key; it is never written down.
    const { success } = await env.LIMIT.limit({ key: request.headers.get("CF-Connecting-IP") || "none" });
    if (!success) return answer(429);
  }
  const text = await request.text();
  if (text.length > 200) return answer(413);
  let b;
  try { b = JSON.parse(text); } catch { return answer(400); }
  if (!b || !EVENTS.includes(b.e)) return answer(400);
  const age = b.e === "player" ? b.age : 0;
  const n = b.e === "minutes" ? b.n : 1;
  if (!whole(age, 0, 3650) || !whole(n, 1, 10)) return answer(400);
  const day = new Date(Date.now() + 3 * 3600e3).toISOString().slice(0, 10);
  const country = /^[A-Z]{2}$/.test(request.cf?.country || "") ? request.cf.country : "XX";
  await env.PLAYERS.prepare(ADD)
    .bind(day, b.e, SOURCES.includes(b.src) ? b.src : "other", b.dev === "phone" ? "phone" : "desktop", country, age, n)
    .run();
  return answer(204);
}

export default {
  fetch(request, env) {
    return new URL(request.url).pathname === "/count" ? count(request, env) : new Response("Not found", { status: 404 });
  }
};
