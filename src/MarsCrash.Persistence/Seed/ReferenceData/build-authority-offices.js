// Builds za-authority-offices.json from OpenStreetMap exports (one Overpass JSON file per province).
//
// 1. For each province code P in EC FS GP KZN LP MP NC NW WC, save the result of this Overpass query as P.json:
//      [out:json][timeout:170];
//      area["ISO3166-2"="ZA-<P>"]["admin_level"="4"]->.prov;
//      rel(area.prov)["boundary"="administrative"]["admin_level"="6"];map_to_area->.ds;
//      foreach.ds->.d(.d out tags; (node(area.d)["amenity"="police"];way(area.d)["amenity"="police"];); out center tags;);
// 2. node build-authority-offices.js <folder with the P.json files>
//
// Data © OpenStreetMap contributors, ODbL 1.0 (https://www.openstreetmap.org/copyright).
const fs = require('fs'), path = require('path');
const dir = process.argv[2] ?? '.';

// OSM ISO code → our province code (CR1 / Province.Code)
const PROVINCES = { EC: 'EC', FS: 'FS', GP: 'GP', KZN: 'KZN', LP: 'LM', MP: 'MP', NC: 'NC', NW: 'NW', WC: 'WC' };

const isMetroOrTraffic = t => /\b(metro|metropolitan|traffic|jmpd|tmpd|empd|mpd|municipal police|law enforcement)\b/i
  .test(`${t.name ?? ''} ${t.operator ?? ''} ${t['operator:short'] ?? ''}`);
// Not a station that takes crash reports: forums, unions, specialised units, offices and facilities.
const isNotAStation = t => /\b(cpf|community police|police forum|sector \d|neighbourhood watch|security|private|museum|training|academy|college|forensic|vip protection|head ?office|headquarters|provincial office|cluster office|evidence|alcohol|crime scene|k9|dog unit|flying squad|tactical|task force|border|hostel|barracks|mess|accounts|supply|garage|workshop|mortuary|detention|holding cells|court|union|popcru|sapu)\b/i
  .test(`${t.name ?? ''} ${t.operator ?? ''}`)
  // An address typed into the name field ("165 Prince St, South Beach, Durban, 4001")
  || /^\d+\s|,.*,|\b\d{4}$/.test((t.name ?? '').trim());

// Metro / traffic offices named only by their function: add the municipality so officers can tell them apart.
const isGenericMmtName = n => /^(metro police( branch| station| department)?|metropolitan police( department)?|traffic( department| office| police| station)?|provincial traffic( department| office)?|law enforcement)$/i.test(n.trim());

function cleanSapsName(name) {
  let n = name.replace(/\s+/g, ' ').trim()
    .replace(/^(saps|south african police service)\s+/i, '')
    .replace(/\s*[-–(]?\s*(saps|south african police service)\s*\)?$/i, '')
    .replace(/\s+police station$/i, '')
    .replace(/\s+police$/i, '')
    .trim();
  if (!n || n.replace(/[^A-Za-z]/g, '').length < 3) return null;   // fragments such as "SA"
  n = n.replace(/\b([a-z])/g, (m, c, i) => (i === 0 || n[i - 1] === ' ' || n[i - 1] === '-') ? c.toUpperCase() : m);
  return `${n} SAPS`;
}

const slug = s => s.toUpperCase().replace(/\b(SAPS|POLICE STATION|POLICE|STATION|METRO|METROPOLITAN|DEPARTMENT)\b/g, '')
  .replace(/[^A-Z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 18).replace(/-$/, '');
const km = (a, b) => {
  const R = 6371, dLat = (b.lat - a.lat) * Math.PI / 180, dLon = (b.lng - a.lng) * Math.PI / 180;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.lat * Math.PI / 180) * Math.cos(b.lat * Math.PI / 180) * Math.sin(dLon / 2) ** 2;
  return 2 * R * Math.asin(Math.sqrt(h));
};

const districts = [], offices = [], seenDistrict = new Set(), codes = new Set();
const stats = {};

for (const [iso, prov] of Object.entries(PROVINCES)) {
  const file = path.join(dir, `${iso}.json`);
  if (!fs.existsSync(file)) { console.warn(`missing ${iso}.json`); continue; }
  let elements;
  try { elements = JSON.parse(fs.readFileSync(file, 'utf8')).elements ?? []; }
  catch { console.warn(`${iso}.json is not Overpass JSON (failed download?) — skipped`); continue; }
  let district = null; const s = stats[prov] = { districts: 0, saps: 0, mmt: 0, dropped: 0 };

  for (const e of elements) {
    if (e.type === 'area') {
      const ref = (e.tags.ref ?? e.tags['ref:za:mdb'] ?? '').toUpperCase().replace(/\s+/g, '');
      if (!ref) { district = null; continue; }
      const code = `${prov}-${ref}`;
      district = code;
      if (!seenDistrict.has(code)) {
        seenDistrict.add(code);
        districts.push({ code, name: e.tags.name.replace(/\s+District Municipality$/i, ' District').replace(/\s+Metropolitan Municipality$/i, ' Metro'), provinceCode: prov });
        s.districts++;
      }
      continue;
    }
    if (!district) continue;
    const t = e.tags ?? {}, lat = e.lat ?? e.center?.lat, lng = e.lon ?? e.center?.lon;
    if (!t.name || lat == null || lng == null || isNotAStation(t)) { s.dropped++; continue; }

    const type = isMetroOrTraffic(t) ? 'Mmt' : 'Saps';
    const raw = t.name.replace(/\s+/g, ' ').trim();
    const districtName = districts.find(d => d.code === district)?.name;
    const name = type === 'Saps' ? cleanSapsName(raw) : isGenericMmtName(raw) && districtName ? `${raw} – ${districtName}` : raw;
    if (!name) { s.dropped++; continue; }

    // The same station mapped twice (node + building outline) within 300 m: keep one.
    if (offices.some(o => o.type === type && o.name.toLowerCase() === name.toLowerCase() && km(o, { lat, lng }) < 0.3)) { s.dropped++; continue; }

    let code = `${type === 'Saps' ? 'SAPS' : 'MMT'}-${prov}-${slug(name) || 'OFFICE'}`;
    for (let i = 2; codes.has(code); i++) code = `${code.replace(/-\d+$/, '')}-${i}`;
    codes.add(code);
    offices.push({ code, name, type, districtCode: district, lat: +lat.toFixed(6), lng: +lng.toFixed(6), osmId: `${e.type}/${e.id}` });
    type === 'Saps' ? s.saps++ : s.mmt++;
  }
}

offices.sort((a, b) => a.code.localeCompare(b.code));
districts.sort((a, b) => a.code.localeCompare(b.code));
// Codes published before but gone now are listed as retired, so the importer deactivates them in existing databases
// (it never deletes: old reports may point at them).
const outFile = path.join(__dirname, 'za-authority-offices.json');
let previous = { offices: [], retiredCodes: [] };
try { previous = JSON.parse(fs.readFileSync(outFile, 'utf8')); } catch { /* first build */ }
const current = new Set(offices.map(o => o.code));
const retiredCodes = [...new Set([...(previous.retiredCodes ?? []), ...(previous.offices ?? []).map(o => o.code)])]
  .filter(c => !current.has(c)).sort();

const out = {
  version: new Date().toISOString().slice(0, 10),
  source: 'OpenStreetMap amenity=police, grouped by district / metro municipality (admin_level 6) via Overpass API',
  licence: 'Data © OpenStreetMap contributors, Open Database Licence (ODbL) 1.0 — https://www.openstreetmap.org/copyright',
  districts,
  offices: offices.map(({ osmId, ...o }) => ({ ...o, osmId })),
  retiredCodes,
};
if (retiredCodes.length) console.log(`retired (deactivated on import): ${retiredCodes.join(', ')}`);
fs.writeFileSync(path.join(__dirname, 'za-authority-offices.json'), JSON.stringify(out, null, 1) + '\n');
console.table(stats);
console.log(`${districts.length} municipalities, ${offices.filter(o => o.type === 'Saps').length} SAPS, ${offices.filter(o => o.type === 'Mmt').length} metro/traffic`);
