// What may stand on a board. Mirrors docs/LEADERBOARDS.md ("Score bounds") and the game's OnlineRules.
export const CLASSES = ['Knight', 'Duelist', 'Brute', 'Alchemist', 'Bard'];
export const BOARDS = ['daily', 'class_day', 'class_all', 'week', 'season'];
const EPOCH = Date.UTC(2026, 0, 5); // LiveCalendar.Epoch, a Monday
export const DAY = 86400000;
export const liveDay = (now = Date.now()) => Math.floor((now - EPOCH) / DAY);

export const isGuid = (s) => typeof s === 'string' && /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/.test(s);
export const isInt = (n, low, high) => Number.isSafeInteger(n) && n >= low && n <= high;

export async function hash(text) {
  const bytes = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text)));
  return Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('');
}

export function boardOk(board, cls) {
  return BOARDS.includes(board) && (board.startsWith('class_') ? CLASSES.includes(cls) : cls === '');
}

// Today's period and yesterday's: a run may end just after midnight UTC, or wait in the device's retry queue.
export function periodOk(board, period, day = liveDay()) {
  if (!Number.isSafeInteger(period)) return false;
  const length = { daily: 1, class_day: 1, week: 7, season: 28 }[board];
  if (!length) return board === 'class_all' && period === 0;
  return period === Math.floor(day / length) || period === Math.floor((day - 1) / length);
}

const maxGold = (floor) => (3500 * 1.3 ** (Math.floor(floor / 9) + 1) * floor * (floor + 1)) / 2;

export function maxScore(board, floor, blight) {
  if (board === 'daily') return maxGold(floor);
  const guardians = Math.min(5, Math.floor(floor / 3)) + (floor >= 18 ? 1 : 0);
  return (100 * floor + 300 * guardians + maxGold(floor) / 2) * (1 + 0.1 * blight) * (board === 'week' ? 1.15 : 1) + 1;
}

export function scoreOk(board, { score, floor, blight, escaped }) {
  if (!isInt(floor, 1, 99) || !isInt(blight, 0, 50) || !isInt(score, 0, Number.MAX_SAFE_INTEGER) || typeof escaped !== 'boolean') return false;
  if (board === 'daily' && (blight !== 0 || (!escaped && score !== 0))) return false;
  return score <= maxScore(board, floor, blight);
}

const LETTERS = 'A-Za-zÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖØÙÚÛÜÝÞßàáâãäåæçèéêëìíîïðñòóôõöøùúûüýþÿ'
  + 'ĀāĂăĄąĆćČčĎďĐđĒēĖėĘęĚěĞğĢģĪīĮįİıĶķĹĺĻļĽľŁłŃńŅņŇňŌōŐőŒœŔŕŖŗŘřŚśŞşŠšŢţŤťŪūŮůŰűŲųŴŵŶŷŸŹźŻżŽžȘșȚțẀẁẂẃẄẅỲỳ';
const HOUSE = new RegExp(`^House [${LETTERS}]+([ '-][${LETTERS}]+)*$`);
export const houseOk = (house) => typeof house === 'string' && house.length >= 8 && house.length <= 22 && HOUSE.test(house);

const BLOCKED = ('fuck fuk shit cunt cock dick penis vagina pussy whore slut bitch bastard wank twat porn rape rapist nazi hitler kkk nigger nigga '
  + 'negro faggot fag dyke tranny retard spastic chink gook kike spic wetback paki coon jihad isis pedo paedo incest cum anal anus '
  + 'sik siktir amk orospu pic yarrak yarak got ibne kahpe pezevenk gavat puta puto mierda cabron maricon scheisse hure fotze wichser '
  + 'putain merde salope connard enculer cazzo stronzo troia kurwa pizda chuj blyat suka').split(' ');

// A blocked word as a whole word, or, from four letters on, anywhere with the gaps taken out.
export function houseBlocked(house) {
  const plain = house.slice(6).replace(/ı/g, 'i').replace(/ł/gi, 'l').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  const words = plain.split(/[ '-]+/), joined = words.join('');
  return BLOCKED.some((w) => words.includes(w) || (w.length >= 4 && joined.includes(w)));
}

// Sixteen letters of Crockford's alphabet (80 random bits), however the player typed the gaps, case, O, I and L.
export function houseKey(text) {
  if (typeof text !== 'string' || text.length > 40) return null;
  const key = text.toUpperCase().replace(/[\s-]+/g, '').replace(/O/g, '0').replace(/[IL]/g, '1');
  return /^[0-9A-HJKMNP-TV-Z]{16}$/.test(key) ? key : null;
}

export const LONGEST_CODE = 400000;
export const codeOk = (code) => typeof code === 'string' && code.length <= LONGEST_CODE && /^GABALIO\d+-[\x21-\x7e]+$/.test(code);
