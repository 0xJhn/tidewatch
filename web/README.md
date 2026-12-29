# TideWatch web

The Angular front end. It only talks to the gateway, through same-origin `/api` and `/hubs` URLs.

```sh
npm install
npm run start:mock   # simulated data, no backend needed, labelled "Demo data"
npm start            # real data, proxied to the gateway on http://localhost:5100
npm test             # runs once
npm run build        # production build in dist/
```

```text
src/app/core/       API services (one per backend service), models from docs/contracts.md, live feed, radar store
src/app/shared/     formatting, small UI parts, charts, motion
src/app/features/   one folder per screen, loaded on demand
src/styles/         design tokens and global styles
src/mock/           the demo backend; only the `mock` build configuration includes it
design/             logo candidates and why one won
```

`RadarStore` decides what the radar shows. It takes pushes from SignalR, polls every 20 seconds while that connection is down, and holds a recorded view while the radar is rewound.
