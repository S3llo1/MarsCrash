# Authority office reference data

`za-authority-offices.json` is the national list of **district / metro municipalities** and **SAPS stations and
metro police / traffic offices** used to route crash reports (CR1 Rule 6). It is embedded in
`MarsCrash.Persistence` and upserted by code on every start by `AuthorityOfficeImporter`:

- municipalities and offices are matched by `code`; existing rows keep their ids, so old reports stay linked;
- names, types and positions are refreshed from the file;
- offices added or deactivated by administrators (Admin › Stations) are never deleted or re-activated by the import.

## Source and licence

Built from **OpenStreetMap** (`amenity=police`, grouped by `admin_level=6` municipality via the Overpass API).

> Data © OpenStreetMap contributors, available under the **Open Database Licence (ODbL) 1.0** —
> https://www.openstreetmap.org/copyright

Show the attribution wherever the data or maps appear (the mobile map already does). If a modified copy of the
database is distributed publicly, ODbL's share-alike terms apply; internal use by the department does not trigger them.

OpenStreetMap is community-maintained: expect a few missing, misplaced or misnamed stations. Correct them in
Admin › Stations (and, ideally, in OpenStreetMap itself), or replace this file with an official SAPS list.

## Refreshing the list

1. For each province code `EC FS GP KZN LP MP NC NW WC`, run the query in `build-authority-offices.js` against
   https://overpass-api.de (or your own Overpass instance) and save the JSON as `<CODE>.json` in a folder.
   Run them one at a time — the public server is shared and rate-limited.
2. `node build-authority-offices.js <that folder>` rewrites `za-authority-offices.json` and prints counts per province.
3. Review the diff, commit, deploy. The next API start applies it.

## Precinct boundaries (recommended)

Nearest-station matching is only a suggestion: a crash belongs to the station **whose precinct it is in**, which is
not always the closest one. When you obtain the official SAPS precinct boundaries (SAPS / Stats SA, shapefile):

1. Convert to GeoJSON in WGS84, e.g. `ogr2ogr -f GeoJSON -t_srs EPSG:4326 saps-precincts.geojson <shapefile>.shp`.
2. Put it at `src/MarsCrash.Api/App_Data/reference/saps-precincts.geojson` (deployed with the API).
3. Each feature needs the station in one of these properties: `station_code`, `StationCode`, `code`, `station`,
   `COMPNT_NM`, `name`, `NAME`. Codes match `AuthorityOffice.StationCode`; names match ignoring "SAPS" / "Police Station".

On start the API logs `Loaded N SAPS precinct boundaries`; `/api/jurisdictions/at` then returns `method: "Precinct"`
for points inside a precinct, and falls back to `"Nearest"` elsewhere.
