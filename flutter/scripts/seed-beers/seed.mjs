// Vult Firestore met de vaste BeerDex-dataset (beers + breweries), zoals seed-profiles in de Match Maker-workshop.
// Gebruik: node scripts/seed-beers/seed.mjs jouw-firebase-project-id [--dry-run]
import { readFile } from 'node:fs/promises';

async function loadData() {
  const raw = await readFile(new URL('./beers.json', import.meta.url), 'utf8');
  const { beers, breweries } = JSON.parse(raw);
  const ids = new Set(breweries.map(b => b.id));
  for (const beer of beers) {
    if (!/^[a-z0-9_]+$/.test(beer.id)) throw new Error('Ongeldig bier-id: ' + beer.id);
    if (beer.breweryId && !ids.has(beer.breweryId)) throw new Error('Onbekende brouwerij bij ' + beer.id);
  }
  return { beers, breweries };
}

async function main() {
  const [projectId, option] = process.argv.slice(2);
  if (!/^[a-z][a-z0-9-]{4,28}[a-z0-9]$/.test(projectId ?? '') ||
      (option !== undefined && option !== '--dry-run')) {
    throw new Error('Gebruik: node seed.mjs jouw-firebase-project-id [--dry-run]');
  }
  const { beers, breweries } = await loadData();
  console.log(`Doelproject: ${projectId}; ${beers.length} bieren en ${breweries.length} brouwerijen.`);
  if (option === '--dry-run') {
    console.log('Dataset geldig. Dry-run: geen netwerkverkeer en geen wijzigingen.');
    return;
  }
  const { applicationDefault, initializeApp, deleteApp } = await import('firebase-admin/app');
  const { getFirestore } = await import('firebase-admin/firestore');
  const app = initializeApp({ credential: applicationDefault(), projectId });
  const db = getFirestore(app);
  try {
    const batch = db.batch();
    for (const { id, ...brewery } of breweries) {
      batch.set(db.collection('breweries').doc(id), brewery);
    }
    for (const { id, ...beer } of beers) {
      batch.set(db.collection('beers').doc(id), { imageUrl: '', ...beer });
    }
    await batch.commit();
    console.log('Klaar. Opnieuw uitvoeren werkt dezelfde documenten bij, zonder duplicaten.');
  } finally {
    await db.terminate();
    await deleteApp(app);
  }
}

main().catch(error => {
  console.error('Seeden mislukt: ' + error.message);
  process.exitCode = 1;
});
