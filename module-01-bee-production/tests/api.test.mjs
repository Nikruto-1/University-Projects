import assert from 'node:assert/strict';
import { after, test as nodeTest } from 'node:test';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { join } from 'node:path';

// Build the two C# projects first, start BeeProductionWeb, then run:
// node --test module-01-bee-production/tests/api.test.mjs
// BEE_BASE_URL also permits the same checks against a deployed module.
const base = (process.env.BEE_BASE_URL || 'http://127.0.0.1:5058').replace(/\/$/, '');
const root = fileURLToPath(new URL('../', import.meta.url));
const dotnet = process.env.BEE_DOTNET || (process.platform === 'win32'
  ? 'C:\\Program Files\\dotnet\\dotnet.exe' : 'dotnet');
const cliDll = process.env.BEE_CLI_DLL || join(root, 'src', 'BeeProduction', 'bin', 'Release', 'net8.0', 'BeeProduction.dll');
const defaults = { sources: 30, iterations: 100, limit: 30, seed: 9,
  resourceMax: 100, hoursMax: 16, fixedCost: 100 };
let requests = 0;
let groups = 0;
const test = (name, body) => nodeTest(name, async () => { groups++; await body(); });

async function request(path, { body, raw, method = body === undefined && raw === undefined ? 'GET' : 'POST' } = {}) {
  requests++;
  const response = await fetch(`${base}${path}`, {
    method,
    ...(method === 'POST' ? { headers: { 'content-type': 'application/json' },
      body: raw === undefined ? JSON.stringify(body) : raw } : {}),
    signal: AbortSignal.timeout(30_000),
  });
  const text = await response.text();
  return { response, text, json: () => JSON.parse(text) };
}

async function json(path, body) {
  const result = await request(path, body === undefined ? {} : { body });
  assert.equal(result.response.status, 200, `${path}: ${result.text.slice(0, 400)}`);
  assert.match(result.response.headers.get('content-type') || '', /application\/json/i);
  return result.json();
}

async function invalid(path, body, raw) {
  const result = await request(path, raw === undefined ? { body } : { raw });
  assert.equal(result.response.status, 400, `${path} accepted ${raw ?? JSON.stringify(body)}: ${result.text.slice(0, 200)}`);
  assert.match(result.response.headers.get('content-type') || '', /application\/json/i);
  const value = result.json();
  assert.equal(typeof value.error, 'string', `Expected a JSON error: ${result.text}`);
  assert.ok(value.error.trim().length > 0);
}

function near(actual, expected, label = 'numeric result', tolerance = 1e-10) {
  assert.ok(Number.isFinite(actual), `${label} must be finite, got ${actual}`);
  assert.ok(Math.abs(actual - expected) <= tolerance * Math.max(1, Math.abs(expected)),
    `${label}: expected ${expected}, got ${actual}`);
}

const profit = (r, t, c) => 10 * r + 40 * t + 0.4 * r * t - 0.1 * r * r - 4 * t * t - c;

// The strictly concave surface can attain its maximum only at the stationary
// point, an edge's stationary point, or a corner. This is independent of ABC.
function reference(settings) {
  const { resourceMax: rMax, hoursMax: tMax, fixedCost: c } = settings;
  const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
  const points = [[10, 1], [10, tMax], [rMax, 1], [rMax, tMax],
    [10, clamp(5.5, 1, tMax)], [rMax, clamp(5 + rMax / 20, 1, tMax)],
    [clamp(52, 10, rMax), 1], [clamp(50 + 2 * tMax, 10, rMax), tMax]];
  if (rMax >= 200 / 3 && tMax >= 25 / 3) points.push([200 / 3, 25 / 3]);
  return points.map(([resources, hours]) => ({ resources, hours, profit: profit(resources, hours, c) }))
    .reduce((a, b) => b.profit > a.profit ? b : a);
}

function checkRun(run, expectedSettings) {
  assert.deepEqual(run.settings, expectedSettings);
  const s = run.settings;
  const oracle = reference(s);
  assert.match(run.model, /10r\+40t\+0\.4rt/);
  assert.equal(typeof run.runtime, 'string');
  assert.match(run.runtime, /\.NET/);
  assert.ok(Number.isFinite(run.elapsedMs) && run.elapsedMs >= 0);
  assert.equal(run.history.length, s.iterations + 1);
  for (const key of ['resources', 'hours', 'profit']) near(run.reference[key], oracle[key], `reference.${key}`);
  const checkPoint = (point, label) => {
    assert.ok(point.resources >= 10 && point.resources <= s.resourceMax, `${label} resources`);
    assert.ok(point.hours >= 1 && point.hours <= s.hoursMax, `${label} hours`);
    near(point.profit, profit(point.resources, point.hours, s.fixedCost), `${label} profit`);
    assert.ok(point.profit <= oracle.profit + 1e-8, `${label} exceeds independent maximum`);
  };
  checkPoint(run.best, 'best');
  checkPoint(run.initialBest, 'initialBest');
  near(run.absoluteGap, Math.max(0, oracle.profit - run.best.profit), 'absoluteGap');
  if (Math.abs(oracle.profit) <= 1e-12) assert.equal(run.relativeGapPct, null);
  else near(run.relativeGapPct, 100 * run.absoluteGap / Math.abs(oracle.profit), 'relativeGapPct');
  assert.equal(run.evaluations, s.sources + 2 * s.sources * s.iterations + run.scoutVisits);
  let priorBest = -Infinity, priorScouts = 0, lastImprovement = 0;
  const cornerMin = Math.min(...[[10, 1], [10, s.hoursMax], [s.resourceMax, 1], [s.resourceMax, s.hoursMax]]
    .map(([r, t]) => profit(r, t, s.fixedCost)));
  for (let i = 0; i < run.history.length; i++) {
    const row = run.history[i];
    assert.equal(row.cycle, i);
    assert.ok(Number.isInteger(row.scoutVisits) && row.scoutVisits >= priorScouts && row.scoutVisits <= s.sources * i);
    assert.equal(row.evaluations, s.sources + 2 * s.sources * i + row.scoutVisits);
    checkPoint({ resources: row.bestResources, hours: row.bestHours, profit: row.bestProfit }, `history[${i}]`);
    assert.ok(Number.isFinite(row.meanProfit) && row.meanProfit >= cornerMin - 1e-8 && row.meanProfit <= oracle.profit + 1e-8);
    assert.ok(row.bestProfit >= priorBest, `best archive regressed at cycle ${i}`);
    if (i > 0 && row.bestProfit > priorBest) lastImprovement = i;
    priorBest = row.bestProfit;
    priorScouts = row.scoutVisits;
  }
  const first = run.history[0], final = run.history.at(-1);
  assert.deepEqual(run.initialBest, { resources: first.bestResources, hours: first.bestHours, profit: first.bestProfit });
  assert.deepEqual(run.best, { resources: final.bestResources, hours: final.bestHours, profit: final.bestProfit });
  assert.equal(run.scoutVisits, final.scoutVisits);
  assert.equal(run.evaluations, final.evaluations);
  assert.equal(run.lastImprovementCycle, lastImprovement);
}

function stable(value) {
  if (Array.isArray(value)) return value.map(stable);
  if (value && typeof value === 'object') return Object.fromEntries(Object.entries(value)
    .filter(([key]) => !['elapsedMs', 'meanElapsedMs', 'runtime'].includes(key))
    .map(([key, item]) => [key, stable(item)]));
  return value;
}

function cli(args) {
  return JSON.parse(execFileSync(dotnet, [cliDll, ...args, '--json'], {
    encoding: 'utf8', timeout: 30_000, maxBuffer: 16 * 1024 * 1024,
    windowsHide: true,
  }).replace(/^\uFEFF/, ''));
}

function checkStudy(study, input) {
  assert.deepEqual(study.resourceCaps, input.caps);
  assert.deepEqual(study.iterationCounts, input.cycles);
  assert.equal(study.repeats, input.repeats);
  assert.equal(study.seedStart, input.seed);
  assert.equal(study.baseSettings.sources, input.sources);
  assert.equal(study.baseSettings.limit, input.limit);
  assert.equal(study.baseSettings.seed, input.seed);
  assert.equal(study.baseSettings.hoursMax, input.hoursMax);
  assert.equal(study.baseSettings.fixedCost, input.fixedCost);
  assert.equal(study.runs.length, input.caps.length * input.cycles.length * input.repeats);
  assert.equal(study.summaries.length, input.caps.length * input.cycles.length);
  const mean = values => values.reduce((a, b) => a + b, 0) / values.length;
  let cursor = 0, summaryCursor = 0;
  for (const cap of input.caps) for (const cycles of input.cycles) {
    const group = study.runs.slice(cursor, cursor += input.repeats);
    group.forEach((run, i) => checkRun(run, { sources: input.sources, iterations: cycles,
      limit: input.limit, seed: input.seed + i, resourceMax: cap, hoursMax: input.hoursMax, fixedCost: input.fixedCost }));
    const summary = study.summaries[summaryCursor++];
    assert.equal(summary.resourceMax, cap);
    assert.equal(summary.iterations, cycles);
    assert.equal(summary.repeats, input.repeats);
    const profits = group.map(run => run.best.profit), average = mean(profits);
    near(summary.meanProfit, average, 'summary.meanProfit');
    near(summary.stdProfit, input.repeats > 1
      ? Math.sqrt(profits.reduce((sum, p) => sum + (p - average) ** 2, 0) / (input.repeats - 1)) : 0, 'sample SD');
    near(summary.bestProfit, Math.max(...profits));
    near(summary.worstProfit, Math.min(...profits));
    for (const [key, runKey] of [['meanElapsedMs', 'elapsedMs'], ['meanAbsoluteGap', 'absoluteGap'],
      ['meanEvaluations', 'evaluations'], ['meanScoutVisits', 'scoutVisits']]) near(summary[key], mean(group.map(run => run[runKey])), key);
    if (group.some(run => run.relativeGapPct === null)) assert.equal(summary.meanRelativeGapPct, null);
    else near(summary.meanRelativeGapPct, mean(group.map(run => run.relativeGapPct)));
  }
}

test('assets, health, and published configuration describe the C# module', async () => {
  const health = await json('/api/health');
  assert.equal(health.status, 'ok');
  assert.equal(health.variant, 9);
  assert.match(health.runtime, /\.NET/);
  const config = await json('/api/config');
  assert.equal(config.variant, 9);
  assert.match(config.implementation, /C#/);
  assert.deepEqual(config.defaultRun, defaults);
  assert.deepEqual(config.defaultStudy, { sources: 20, limit: 30, seed: 0, hoursMax: 16,
    fixedCost: 100, caps: [20, 40, 80], cycles: [5, 25, 100, 300], repeats: 10 });
  assert.equal(config.model.resourceMin, 10);
  assert.equal(config.model.hoursMin, 1);
  assert.match(config.model.formula, /10r\+40t\+0\.4rt/);
  assert.ok(config.model.assumptions.length > 20);
  for (const [key, min, max] of [['sources', 2, 100], ['iterations', 1, 1000],
    ['limit', 1, 10000], ['seed', 0, 1000000000], ['resourceMax', 10, 1000],
    ['hoursMax', 1, 100], ['fixedCost', -1000000, 1000000], ['repeats', 1, 20]]) {
    assert.deepEqual(config.bounds[key], { min, max }, `published bounds.${key}`);
  }
  assert.equal(config.bounds.maxRunWork, 100000);
  assert.equal(config.bounds.maxCompareWork, 500000);
  assert.equal(config.bounds.maxRuns, 120);
  const page = await request('/');
  assert.equal(page.response.status, 200);
  assert.match(page.response.headers.get('content-type') || '', /text\/html/);
  assert.match(page.text, /app\.js/);
  assert.match(page.text, /styles\.css/);
  const script = await request('/app.js');
  assert.equal(script.response.status, 200);
  assert.match(script.text, /api\/(?:run|compare)/);
});

test('default web result equals the original C# CLI, excluding measured timing', async () => {
  const run = await json('/api/run', {});
  checkRun(run, defaults);
  near(run.reference.resources, 200 / 3);
  near(run.reference.hours, 25 / 3);
  near(run.reference.profit, 400);
  assert.deepEqual(stable(run), stable(cli(['run'])));
});

test('resource boundaries, negative profit, and degenerate scouting remain feasible', async () => {
  for (const [resourceMax, r, t, p] of [[20, 20, 6, 204], [40, 40, 7, 336]]) {
    const settings = { ...defaults, resourceMax };
    const run = await json('/api/run', { resourceMax });
    checkRun(run, settings);
    near(run.reference.resources, r); near(run.reference.hours, t); near(run.reference.profit, p);
  }
  const negative = { ...defaults, sources: 8, iterations: 15, fixedCost: 1000000, limit: 2 };
  const negativeRun = await json('/api/run', negative);
  checkRun(negativeRun, negative);
  assert.ok(negativeRun.best.profit < 0);
  assert.ok(negativeRun.scoutVisits > 0);
  const degenerate = { ...defaults, sources: 2, iterations: 4, limit: 1, resourceMax: 10, hoursMax: 1 };
  const degenerateRun = await json('/api/run', degenerate);
  checkRun(degenerateRun, degenerate);
  assert.deepEqual(degenerateRun.best, { resources: 10, hours: 1, profit: 30 });
  assert.equal(degenerateRun.scoutVisits, 8);
  assert.equal(degenerateRun.evaluations, 26);
});

test('same seed repeats exactly and a shorter run is the longer history prefix', async () => {
  const settings = { ...defaults, sources: 8, iterations: 30, limit: 4, seed: 27 };
  const first = await json('/api/run', settings);
  const repeat = await json('/api/run', settings);
  const prefixSettings = { ...settings, iterations: 10 };
  const prefix = await json('/api/run', prefixSettings);
  const otherSettings = { ...settings, seed: 28 };
  const other = await json('/api/run', otherSettings);
  for (const [run, expected] of [[first, settings], [repeat, settings], [prefix, prefixSettings], [other, otherSettings]]) checkRun(run, expected);
  assert.deepEqual(stable(first), stable(repeat));
  assert.deepEqual(first.history.slice(0, 11), prefix.history);
  assert.deepEqual(first.initialBest, prefix.initialBest);
  assert.notDeepEqual(first.history, other.history);
});

test('comparison keeps every history and independently calculated sample statistics', async () => {
  const input = { sources: 6, limit: 2, seed: 17, hoursMax: 16, fixedCost: 100,
    caps: [20, 40], cycles: [2, 7], repeats: 3 };
  const study = await json('/api/compare', input);
  checkStudy(study, input);
  const oracle = cli(['experiment', '--sources', '6', '--limit', '2',
    '--seed-start', '17', '--caps', '20,40', '--cycles', '2,7', '--repeats', '3']);
  // CLI metadata retains its unused default seed=9 in BaseSettings. The web
  // adapter records the requested seedStart there; each actual run is identical.
  oracle.baseSettings.seed = input.seed;
  assert.deepEqual(stable(study), stable(oracle));
  const standard = { sources: 20, limit: 30, seed: 0, hoursMax: 16, fixedCost: 100,
    caps: [20, 40, 80], cycles: [5, 25, 100, 300], repeats: 10 };
  checkStudy(await json('/api/compare', {}), standard);
  const zero = { sources: 2, limit: 1, seed: 0, hoursMax: 1, fixedCost: 130,
    caps: [10], cycles: [1], repeats: 1 };
  const single = await json('/api/compare', zero);
  checkStudy(single, zero);
  assert.equal(single.summaries[0].stdProfit, 0);
  assert.equal(single.summaries[0].meanRelativeGapPct, null);
});

test('web scalar bounds reject invalid inputs with structured errors', async () => {
  for (const body of [{ sources: 1 }, { iterations: 1.5 }, { resourceMax: 9 },
    { hoursMax: 101 }, { fixedCost: 1000001 }, { seed: 1000000001 }, { limit: 10001 }]) {
    await invalid('/api/run', body);
  }
});

test('malformed/unknown JSON and bounded comparison budgets fail before computation', async () => {
  await invalid('/api/run', { accidentalOption: true });
  await invalid('/api/run', null);
  await invalid('/api/run', undefined, '{"sources":');
  await invalid('/api/run', { sources: '30' });
  for (const body of [
    { caps: [] },
    { caps: [20, 20] },
    { caps: [10, 20, 30, 40, 50] },
    { sources: 100, caps: [100], cycles: [1000], repeats: 6 },
    { sources: 2, caps: [10, 20, 30, 40], cycles: [1, 2, 3, 4, 5], repeats: 7 },
    { repeats: 21 },
    { seed: 1000000000, repeats: 2 },
  ]) await invalid('/api/compare', body);
});

after(() => console.log(`Bee API verification: ${groups} groups; ${requests} HTTP requests; base=${base}`));
