import test, { before, after } from 'node:test';
import assert from 'node:assert/strict';

// Start PavilionPlanner before running this suite. The base URL can also include
// the deployed /apps/ant-colony-pavilion/ prefix. No external packages are needed.
const base = (process.env.PAVILION_BASE_URL || 'http://localhost:5057/').replace(/\/?$/, '/');
const settings = {
  ants: 8, iterations: 12, alpha: 1, beta: 3, rho: .35, q: 100,
  tauMin: .001, tauMax: 5, seed: 9, repeats: 3, returnToStart: true
};
let requests = 0;
let config;
const cached = new Map();
const layouts = new Map();

const near = (actual, expected, tolerance = 1e-7) => assert.ok(
  Number.isFinite(actual) && Number.isFinite(expected) && Math.abs(actual - expected) <= tolerance,
  `${actual} does not equal ${expected} within ${tolerance}`
);
const mean = values => values.reduce((sum, value) => sum + value, 0) / values.length;
const sd = values => values.length < 2 ? 0 : Math.sqrt(
  values.reduce((sum, value) => sum + (value - mean(values)) ** 2, 0) / (values.length - 1)
);
const distance = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);

async function request(path, body, expectedStatus = 200, rawBody) {
  requests++;
  const response = await fetch(new URL(path, base), {
    ...(body === undefined && rawBody === undefined ? {} : {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: rawBody === undefined ? JSON.stringify(body) : rawBody
    }),
    signal: AbortSignal.timeout(30_000)
  });
  if (response.status !== expectedStatus) {
    assert.fail(`${path}: expected HTTP ${expectedStatus}, received ${response.status}: ${(await response.text()).slice(0, 1000)}`);
  }
  return response;
}

async function json(path, body) {
  return (await request(path, body)).json();
}

function inspectPoints(points) {
  assert.ok(Array.isArray(points) && points.length >= 3 && points.length <= 40);
  points.forEach((point, index) => {
    assert.equal(point.id, index, 'Point IDs are route indices; point zero is the fixed start');
    assert.ok(typeof point.name === 'string' && point.name.trim().length > 0 && point.name.length <= 40);
    assert.ok(Number.isFinite(point.x) && point.x >= 0 && point.x <= 100);
    assert.ok(Number.isFinite(point.y) && point.y >= 0 && point.y <= 70);
    points.slice(0, index).forEach(other => assert.ok(distance(point, other) >= .1 - 1e-10));
  });
}

function routeLength(route, points, closed) {
  assert.equal(route.length, points.length + (closed ? 1 : 0));
  assert.equal(route[0], 0);
  if (closed) assert.equal(route.at(-1), 0);
  const visits = closed ? route.slice(0, -1) : route;
  assert.deepEqual([...visits].sort((a, b) => a - b), points.map((_, i) => i));
  return route.slice(1).reduce((sum, id, i) => sum + distance(points[route[i]], points[id]), 0);
}

function nearestNeighborLength(points, closed) {
  const remaining = new Set(points.slice(1).map(point => point.id));
  const route = [0];
  while (remaining.size) {
    let next;
    let best = Infinity;
    for (const id of remaining) {
      const d = distance(points[route.at(-1)], points[id]);
      if (d < best) { next = id; best = d; }
    }
    route.push(next);
    remaining.delete(next);
  }
  if (closed) route.push(0);
  return routeLength(route, points, closed);
}

// Independent exhaustive enumeration is used only for a six-point fixture.
// It does not duplicate the server's Held–Karp dynamic program.
function exactByEnumeration(points, closed) {
  let optimum = Infinity;
  function visit(prefix, remaining, length) {
    if (remaining.length === 0) {
      optimum = Math.min(optimum, length + (closed ? distance(points[prefix.at(-1)], points[0]) : 0));
      return;
    }
    remaining.forEach((id, index) => visit(
      [...prefix, id], remaining.filter((_, i) => i !== index),
      length + distance(points[prefix.at(-1)], points[id])
    ));
  }
  visit([0], points.slice(1).map(point => point.id), 0);
  return optimum;
}

function inspectRun(run, payload) {
  const expected = { ...config.defaults, ...payload };
  const points = payload.points || config.points;
  assert.equal(run.algorithm, expected.algorithm);
  assert.equal(run.seed, expected.seed);
  assert.equal(run.source, 'csharp');
  assert.deepEqual(run.points, points, 'The requested layout must be the layout being optimized');
  inspectPoints(run.points);
  for (const key of ['ants', 'iterations', 'alpha', 'beta', 'rho', 'q', 'tauMin', 'tauMax', 'returnToStart']) {
    assert.equal(run.settings[key], expected[key], `Unexpected ${key} in returned settings`);
  }
  near(routeLength(run.route, points, expected.returnToStart), run.bestLength);
  assert.equal(run.history.length, expected.iterations + 1);
  near(run.history[0], run.initialLength);
  let lastImprovement = 0;
  run.history.forEach((value, index) => {
    assert.ok(Number.isFinite(value) && value > 0);
    if (index) {
      assert.ok(value <= run.history[index - 1] + 1e-10, 'The archived best length cannot increase');
      if (value < run.history[index - 1]) lastImprovement = index;
    }
  });
  near(run.history.at(-1), run.bestLength);
  assert.equal(run.lastImprovementIteration, lastImprovement);
  assert.equal(run.evaluations, expected.ants * expected.iterations + 1);
  assert.ok(Number.isFinite(run.elapsedMs) && run.elapsedMs >= 0);
  assert.ok(Number.isSafeInteger(run.allocatedBytes) && run.allocatedBytes >= 0);

  // This is the documented payload of the live algorithm arrays, excluding CLR
  // headers, API output and the exact-reference calculation. It is not peak RAM.
  // AS: distance/tau/delta plus two routes, visited, roulette and history.
  // MMAS: distance/tau plus three routes, visited, roulette and history.
  const n = points.length;
  const expectedPayload = (expected.algorithm === 'as' ? 24 * n * n + 17 * n : 16 * n * n + 21 * n)
    + 8 * (expected.iterations + 1);
  assert.equal(run.workingArrayBytes, expectedPayload);
  assert.equal(run.pheromone.length, n);
  const offDiagonal = [];
  run.pheromone.forEach((row, i) => {
    assert.equal(row.length, n);
    row.forEach((value, j) => {
      assert.ok(Number.isFinite(value) && value >= 0);
      near(value, run.pheromone[j][i]);
      if (i === j) return;
      offDiagonal.push(value);
      if (expected.algorithm === 'mmas') {
        assert.ok(value >= expected.tauMin - 1e-10 && value <= expected.tauMax + 1e-10);
      }
    });
  });
  near(run.pheromoneMin, Math.min(...offDiagonal));
  near(run.pheromoneMax, Math.max(...offDiagonal));
  near(run.reference.nearestNeighborLength, nearestNeighborLength(points, expected.returnToStart));
  if (n <= 14) {
    assert.ok(Number.isFinite(run.reference.exactLength) && run.reference.exactLength > 0);
    near(routeLength(run.reference.exactRoute, points, expected.returnToStart), run.reference.exactLength);
    assert.ok(run.bestLength >= run.reference.exactLength - 1e-7);
    assert.ok(run.reference.nearestNeighborLength >= run.reference.exactLength - 1e-7);
    near(run.gapPct, 100 * (run.bestLength - run.reference.exactLength) / run.reference.exactLength);
  } else {
    assert.equal(run.reference.exactLength, null);
    assert.equal(run.reference.exactRoute, null);
    assert.equal(run.gapPct, null);
  }
}

function inspectComparison(result, payload) {
  assert.equal(result.source, 'csharp');
  assert.equal(result.repeats, payload.repeats);
  assert.deepEqual(result.points, payload.points || config.points);
  assert.deepEqual([...result.algorithms.map(a => a.algorithm)].sort(), ['as', 'mmas']);
  for (const summary of result.algorithms) {
    assert.equal(summary.runs.length, payload.repeats);
    summary.runs.forEach((run, i) => inspectRun(run, {
      ...payload, algorithm: summary.algorithm, seed: payload.seed + i
    }));
    const lengths = summary.runs.map(run => run.bestLength);
    assert.deepEqual(summary.lengths, lengths);
    near(summary.meanLength, mean(lengths));
    near(summary.stdLength, sd(lengths));
    near(summary.bestLength, Math.min(...lengths));
    near(summary.worstLength, Math.max(...lengths));
    for (const [key, runKey] of [
      ['meanElapsedMs', 'elapsedMs'], ['meanAllocatedBytes', 'allocatedBytes'],
      ['meanWorkingArrayBytes', 'workingArrayBytes'],
      ['meanLastImprovementIteration', 'lastImprovementIteration'], ['meanEvaluations', 'evaluations']
    ]) near(summary[key], mean(summary.runs.map(run => run[runKey])));
    assert.equal(summary.meanHistory.length, payload.iterations + 1);
    summary.meanHistory.forEach((value, i) => near(value, mean(summary.runs.map(run => run.history[i]))));
    near(summary.meanHistory.at(-1), summary.meanLength);
    if (result.points.length <= 14) near(summary.meanGapPct, mean(summary.runs.map(run => run.gapPct)));
    else assert.equal(summary.meanGapPct, null);
    assert.deepEqual(summary.runs[0].reference, result.reference);
  }
}

before(async () => { config = await json('api/config'); });

test('configuration and complete local browser assets are served', async () => {
  assert.equal(config.variant, 9);
  assert.match(config.implementation, /C#/);
  assert.deepEqual(config.pavilion, { width: 100, height: 70, unit: 'm' });
  assert.equal(config.points.length, 12);
  inspectPoints(config.points);
  for (const [path, type] of [['', /text\/html/], ['app.js', /javascript/], ['styles.css', /text\/css/]]) {
    const response = await request(path);
    assert.match(response.headers.get('content-type') || '', type);
    assert.ok((await response.text()).length > 300, `Missing browser asset ${path || 'index.html'}`);
  }
});

for (const algorithm of ['as', 'mmas']) {
  test(`${algorithm}: valid complete route, pheromone, resources and reproducible seed`, async () => {
    const payload = { ...settings, algorithm };
    const first = await json('api/run', payload);
    const repeated = await json('api/run', payload);
    inspectRun(first, payload);
    inspectRun(repeated, payload);
    for (const key of ['route', 'bestLength', 'initialLength', 'history', 'lastImprovementIteration', 'pheromone', 'reference', 'gapPct']) {
      assert.deepEqual(repeated[key], first[key], `Seed did not reproduce ${key}`);
    }
    cached.set(algorithm, first);
  });
}

const fixture = [[8, 8], [11, 12], [23, 9], [25, 24], [16, 31], [4, 22]]
  .map(([x, y], id) => ({ id, name: `P${id}`, x, y }));

test('closed and open exact references agree with independent exhaustive enumeration', async () => {
  for (const returnToStart of [true, false]) {
    const optimum = exactByEnumeration(fixture, returnToStart);
    for (const algorithm of ['as', 'mmas']) {
      const payload = { ...settings, algorithm, points: fixture, returnToStart, seed: 12 };
      const run = await json('api/run', payload);
      inspectRun(run, payload);
      near(run.reference.exactLength, optimum);
    }
  }
});

test('comparison statistics, sample SD and mean histories reflect every independent run', async () => {
  const payload = { ...settings, algorithm: 'as', repeats: 3 };
  const result = await json('api/compare', payload);
  inspectComparison(result, payload);
  for (const summary of result.algorithms) {
    assert.deepEqual(summary.runs[0].route, cached.get(summary.algorithm).route);
    assert.deepEqual(summary.runs[0].history, cached.get(summary.algorithm).history);
  }
  const one = { ...payload, repeats: 1 };
  inspectComparison(await json('api/compare', one), one);
});

test('generated layouts are reproducible and memory payload scales with actual arrays', async () => {
  const first = await json('api/layout?count=20&seed=9');
  const repeat = await json('api/layout?count=20&seed=9');
  assert.deepEqual(repeat, first);
  const large = await json('api/layout?count=32&seed=9');
  for (const [count, layout] of [[20, first], [32, large]]) {
    assert.equal(layout.points.length, count);
    inspectPoints(layout.points);
    layouts.set(count, layout.points);
    for (const algorithm of ['as', 'mmas']) {
      const payload = { ...settings, algorithm, points: layout.points, ants: 6, iterations: 6 };
      const run = await json('api/run', payload);
      inspectRun(run, payload);
      assert.ok(run.workingArrayBytes > cached.get(algorithm).workingArrayBytes);
    }
  }
});

test('collinear points and zero heuristic exponents produce finite valid routes', async () => {
  const points = Array.from({ length: 6 }, (_, id) => ({ id, name: `C${id}`, x: 10 + id * 10, y: 20 }));
  for (const algorithm of ['as', 'mmas']) {
    const payload = { ...settings, algorithm, points, alpha: 0, beta: 0, returnToStart: algorithm === 'as' };
    inspectRun(await json('api/run', payload), payload);
  }
});

test('invalid settings, point data and seed ranges are rejected with HTTP 400', async () => {
  const valid = { ...settings, algorithm: 'as' };
  const badPoints = update => fixture.map((point, i) => i === 1 ? { ...point, ...update } : { ...point });
  const invalid = [
    ['api/run', { algorithm: 'other' }], ['api/run', { ants: 4 }], ['api/run', { ants: 101 }],
    ['api/run', { iterations: 4 }], ['api/run', { iterations: 251 }],
    ['api/run', { alpha: -1 }], ['api/run', { alpha: 5.1 }], ['api/run', { beta: 8.1 }],
    ['api/run', { rho: 0 }], ['api/run', { rho: 1 }], ['api/run', { q: 0 }],
    ['api/run', { tauMin: 0 }], ['api/run', { tauMin: 2, tauMax: 2 }], ['api/run', { seed: -1 }],
    ['api/compare', { repeats: 0 }], ['api/compare', { seed: 1_000_000, repeats: 2 }],
    ['api/run', { points: fixture.slice(0, 2) }], ['api/run', { points: badPoints({ id: 0 }) }],
    ['api/run', { points: badPoints({ x: fixture[0].x, y: fixture[0].y }) }],
    ['api/run', { points: badPoints({ x: 101 }) }], ['api/run', { points: badPoints({ name: '' }) }],
    ['api/run', { points: badPoints({ y: 71 }) }]
  ];
  for (const [path, patch] of invalid) await request(path, { ...valid, ...patch }, 400);
  for (const raw of ['{"ants":NaN}', '{broken}', 'null']) await request('api/run', undefined, 400, raw);
  await request('api/layout?count=2&seed=9', undefined, 400);
  await request('api/layout?count=41&seed=9', undefined, 400);
});

after(() => {
  assert.ok(requests <= 50, `The suite unexpectedly made ${requests} HTTP requests`);
  console.log(`Verified PavilionPlanner with ${requests} bounded HTTP requests.`);
});
